using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Mcp.Invocation;

/// <summary>Reads MCP projections with per-request resource visibility checks.</summary>
/// <remarks>
/// Resolve the reader from the active request's service scope so its visibility gate and other
/// scoped dependencies follow the request lifetime. Enable DI scope validation in custom hosts
/// to catch root-provider or singleton resolution of this reader.
/// </remarks>
public sealed class FrontComposerMcpProjectionReader(
    FrontComposerMcpDescriptorRegistry registry,
    IFrontComposerMcpAgentContextAccessor agentContextAccessor,
    IServiceProvider services,
    IOptions<FrontComposerMcpOptions> options,
    IFrontComposerMcpProjectionRenderer? renderer = null,
    ILogger<FrontComposerMcpProjectionReader>? logger = null) {
    private static readonly IFrontComposerMcpProjectionRenderer DefaultRenderer = new DefaultFrontComposerMcpProjectionRenderer();

    public async Task<FrontComposerMcpResult> ReadAsync(string uri, CancellationToken cancellationToken = default) {
        if (IsMalformedResourceUri(uri)) {
            return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.MalformedRequest);
        }

        // R2-P5: resolve the epoch provider and visibility gate once at entry. Per-call DI
        // resolution would yield up to four different instances under scoped/transient
        // registrations, defeating monotonic counters and gate-side per-read caches. The
        // captured references are passed to all downstream sampling/validation calls.
        IFrontComposerMcpDescriptorEpochProvider? epochProvider =
            services.GetService<IFrontComposerMcpDescriptorEpochProvider>();
        IFrontComposerMcpResourceVisibilityGate visibilityGate =
            services.GetRequiredService<IFrontComposerMcpResourceVisibilityGate>();

        try {
            cancellationToken.ThrowIfCancellationRequested();

            // P-1: sample the descriptor epoch BEFORE the descriptor lookup and verify it has not
            // advanced after the lookup; otherwise the snapshot would stamp a fresh epoch onto a
            // stale descriptor, defeating the revalidation contract. P-4: keep registry access
            // inside the try so a non-trivial registry implementation cannot leak raw exceptions.
            McpDescriptorEpochs preLookupEpochs = CurrentEpochs(epochProvider);
            if (!registry.TryGetResource(uri, out McpResourceDescriptor? descriptor)) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.UnknownResource);
            }

            McpDescriptorEpochs postLookupEpochs = CurrentEpochs(epochProvider);
            if (preLookupEpochs.DescriptorEpoch != postLookupEpochs.DescriptorEpoch
                || preLookupEpochs.CatalogEpoch != postLookupEpochs.CatalogEpoch) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.StaleDescriptor);
            }

            FrontComposerMcpAgentContext context = agentContextAccessor.GetContext();
            ValidateContext(context);

            if (!await IsResourceVisibleAsync(visibilityGate, descriptor, context, cancellationToken).ConfigureAwait(false)) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.UnknownResource);
            }

            McpSchemaNegotiationResult? schema = SchemaNegotiationRuntimeGate.EvaluateResource(descriptor, agentContextAccessor, services);
            if (schema is not null && !schema.AllowsSideEffects) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(schema.FailureCategory);
            }

            FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(descriptor, postLookupEpochs, cancellationToken);
            FrontComposerMcpFailureCategory? preQueryFailure = await ValidateSnapshotAsync(snapshot, context, epochProvider, visibilityGate, cancellationToken).ConfigureAwait(false);
            if (preQueryFailure is not null) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(preQueryFailure.Value);
            }

            Type projectionType = ResolveType(snapshot.Descriptor.ProjectionTypeName);
            IQueryService queryService = services.GetRequiredService<IQueryService>();
            int take = Math.Max(1, Math.Min(options.Value.DefaultResourceTake, options.Value.MaxResourceTake));
            QueryRequest request = QueryRequest.Create(
                new ProjectionQuery(snapshot.Descriptor.ProjectionTypeName, Take: take),
                context.TenantId);
            MethodInfo? method = typeof(IQueryService).GetMethod(nameof(IQueryService.QueryAsync)) ?? throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.UnsupportedSchema);
            object? resultTask;
            try {
                resultTask = method.MakeGenericMethod(projectionType).Invoke(queryService, [request, cancellationToken]);
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null) {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }

            object queryResult = await AwaitDynamic(resultTask).ConfigureAwait(false);
            FrontComposerMcpFailureCategory? preRenderFailure = await ValidateSnapshotAsync(snapshot, context, epochProvider, visibilityGate, cancellationToken).ConfigureAwait(false);
            if (preRenderFailure is not null) {
                return FrontComposerMcpProjectionFailureMapper.ToResult(preRenderFailure.Value);
            }

            McpProjectionRenderRequest renderRequest = await BuildRenderRequestAsync(
                snapshot,
                queryResult,
                cancellationToken).ConfigureAwait(false);
            return RenderProjection(renderRequest, cancellationToken);
        }
        catch (OperationCanceledException) {
            // DN-5 / DW-1337: single exception-to-Canceled boundary for all pre-render stages
            // (visibility gates, query dispatch/await, row materialization, suggestion lookup)
            // and custom renderers that throw OperationCanceledException instead of returning
            // McpProjectionRenderResult.Failure(Canceled). DefaultFrontComposerMcpProjectionRenderer
            // maps cancellation to Failure(Canceled) internally for direct callers and converges on
            // the same mapper inside RenderProjection. Linked-CTS timeouts surface here too;
            // explicit timeouts must throw TimeoutException to differentiate.
            return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.Canceled);
        }
        catch (TimeoutException) {
            return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.Timeout);
        }
        catch (FrontComposerMcpException ex) {
            return FrontComposerMcpProjectionFailureMapper.ToResult(ex.Category);
        }
        catch (Exception ex) {
            FrontComposerMcpLog.ProjectionReaderFailedClosed(
                logger,
                FrontComposerMcpFailureCategory.DownstreamFailed,
                ex.GetType().FullName ?? "Exception");
            return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.DownstreamFailed);
        }
    }

    private static bool IsMalformedResourceUri(string uri) {
        if (string.IsNullOrWhiteSpace(uri)) {
            return true;
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed)) {
            return true;
        }

        if (!string.Equals(parsed.Scheme, "frontcomposer", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(parsed.Host)) {
            return true;
        }

        return McpUnicodeSafety.ContainsUnsafeUriCharacters(uri);
    }

    private static void ValidateContext(FrontComposerMcpAgentContext context) {
        if (string.IsNullOrWhiteSpace(context.TenantId)) {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.TenantMissing);
        }

        // P-2: null-check Principal before dereferencing Identity. A null Principal indicates
        // a misconfigured accessor; classify as AuthFailed rather than letting NullReferenceException
        // collapse to DownstreamFailed and lose the auth signal.
        if (string.IsNullOrWhiteSpace(context.UserId)
            || context.Principal is null
            || context.Principal.Identity is null
            || !context.Principal.Identity.IsAuthenticated) {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.AuthFailed);
        }
    }

    private static FrontComposerMcpProjectionReadSnapshot CreateSnapshot(
        McpResourceDescriptor descriptor,
        McpDescriptorEpochs epochs,
        CancellationToken cancellationToken) {
        // P-20: keep the snapshot to the safe immutable subset needed for query/render
        // handoff. Mutable registry handles and service instances never cross the admission
        // boundary; field metadata is copied with collection values detached below.
        var descriptorSnapshot =
            FrontComposerMcpProjectionDescriptorSnapshot.FromDescriptor(descriptor);
        return new FrontComposerMcpProjectionReadSnapshot(
            ProjectionKey: descriptorSnapshot.Name,
            ProtocolUriCategory: "frontcomposer_projection",
            RenderStrategy: descriptorSnapshot.RenderStrategy,
            BoundedContext: descriptorSnapshot.BoundedContext,
            DescriptorEpoch: epochs.DescriptorEpoch,
            CatalogEpoch: epochs.CatalogEpoch,
            QueryShapeCategory: "take",
            RequestId: Guid.NewGuid().ToString("n"),
            Descriptor: descriptorSnapshot,
            CancellationToken: cancellationToken);
    }

    private McpDescriptorEpochs CurrentEpochs(IFrontComposerMcpDescriptorEpochProvider? provider)
        => provider?.GetEpochs() ?? registry.GetEpochs();

    private FrontComposerMcpResult RenderProjection(
        McpProjectionRenderRequest renderRequest,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        McpProjectionRenderResult render = (renderer ?? DefaultRenderer).Render(
            renderRequest,
            options.Value,
            cancellationToken);

        if (!render.IsSuccess)
        {
            return FrontComposerMcpProjectionFailureMapper.ToResult(render.Category);
        }

        if (render.Document is null)
        {
            return FrontComposerMcpProjectionFailureMapper.ToResult(FrontComposerMcpFailureCategory.DownstreamFailed);
        }

        // Reject documents produced after cancellation was signaled (for example, by a custom
        // renderer that ignores CancellationToken).
        cancellationToken.ThrowIfCancellationRequested();

        return FrontComposerMcpResult.Success(
            render.Document.Text,
            new JsonObject
            {
                ["contentType"] = string.IsNullOrWhiteSpace(render.ContentType)
                    ? "text/markdown"
                    : render.ContentType,
            });
    }

    private async ValueTask<FrontComposerMcpFailureCategory?> ValidateSnapshotAsync(
        FrontComposerMcpProjectionReadSnapshot snapshot,
        FrontComposerMcpAgentContext context,
        IFrontComposerMcpDescriptorEpochProvider? epochProvider,
        IFrontComposerMcpResourceVisibilityGate visibilityGate,
        CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();

        McpDescriptorEpochs current = CurrentEpochs(epochProvider);
        if (current.DescriptorEpoch != snapshot.DescriptorEpoch
            || current.CatalogEpoch != snapshot.CatalogEpoch) {
            return FrontComposerMcpFailureCategory.StaleDescriptor;
        }

        McpResourceDescriptor descriptor = snapshot.Descriptor.ToDescriptor();
        bool isVisible = await IsResourceVisibleAsync(visibilityGate, descriptor, context, cancellationToken).ConfigureAwait(false);
        if (!isVisible) {
            return FrontComposerMcpFailureCategory.UnknownResource;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return null;
        // C-2-new (chunk 2 re-review): the schema gate is no longer re-evaluated here. The
        // initial admission-time `EvaluateResource` call in `ReadAsync` is sufficient — the
        // descriptor is immutable for the lifetime of the host (DN-3) and the cached
        // `ClientFingerprintHint` on `HttpContext.Items` would re-emit the same negotiation
        // decision and a duplicate structured-log entry. Visibility re-check above guards
        // against tenant/policy changes mid-flight; schema drift between admission and render
        // is not a real scenario the gate can observe.
    }

    private static ValueTask<bool> IsResourceVisibleAsync(
        IFrontComposerMcpResourceVisibilityGate gate,
        McpResourceDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
        // P-3 / R2-P5: visibility revalidation is a security contract; the gate is resolved once
        // per ReadAsync via GetRequiredService at the entry point so all three call sites (admission,
        // pre-query, pre-render) target the same instance. Hosts must register a real gate (or
        // AllowAllResourceVisibilityGate explicitly for sample/dev). The startup probe in
        // AddFrontComposerMcp enforces registration so misconfigured hosts fail at registration time
        // rather than silently shipping unrestricted reads.
        => gate.IsVisibleAsync(descriptor, context, cancellationToken);

    /// <summary>
    /// Awaits a dynamically typed <see cref="Task{TResult}"/> or <see cref="ValueTask{TResult}"/>
    /// and returns its non-null result, failing closed with <see cref="FrontComposerMcpFailureCategory.DownstreamFailed"/>
    /// for null, non-generic, unsupported, or null-producing awaitables.
    /// </summary>
    /// <param name="taskObject">The dynamically invoked query return value.</param>
    /// <returns>The non-null unwrapped result produced by the awaitable.</returns>
    internal static async Task<object> AwaitDynamic(object? taskObject)
    {
        if (taskObject is null)
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed);
        }

        Task task = taskObject switch
        {
            Task existingTask => existingTask,
            _ when IsGenericValueTask(taskObject.GetType()) => ConvertValueTaskToTask(taskObject),
            _ => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed),
        };

        if (!TryGetTaskResultProperty(task.GetType(), out PropertyInfo? resultProperty) || resultProperty is null)
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed);
        }

        await task.ConfigureAwait(false);
        return resultProperty.GetValue(task)
            ?? throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed);
    }

    private static bool IsGenericValueTask(Type type)
        => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);

    private static Task ConvertValueTaskToTask(object valueTaskObject)
    {
        MethodInfo? asTaskMethod = valueTaskObject.GetType().GetMethod(
            nameof(ValueTask<object>.AsTask),
            BindingFlags.Instance | BindingFlags.Public,
            Type.EmptyTypes);
        if (asTaskMethod is null)
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed);
        }

        object? converted;
        try
        {
            converted = asTaskMethod.Invoke(valueTaskObject, null);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }

        return converted as Task
            ?? throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.DownstreamFailed);
    }

    private static bool TryGetTaskResultProperty(Type taskType, out PropertyInfo? resultProperty)
    {
        for (Type? current = taskType; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Task<>))
            {
                Type resultType = current.GetGenericArguments()[0];
                if (IsVoidTaskResult(resultType))
                {
                    resultProperty = null;
                    return false;
                }

                resultProperty = current.GetProperty(
                    nameof(Task<object>.Result),
                    BindingFlags.Instance | BindingFlags.Public);
                return resultProperty is not null;
            }
        }

        resultProperty = null;
        return false;
    }

    private static bool IsVoidTaskResult(Type type)
        => type.Assembly == typeof(Task).Assembly
            && string.Equals(type.FullName, "System.Threading.Tasks.VoidTaskResult", StringComparison.Ordinal);

    /// <summary>
    /// Materializes a projection query result into a <see cref="McpProjectionRenderRequest"/>,
    /// completing synchronously when rows are non-empty or when empty-state suggestions complete synchronously.
    /// </summary>
    /// <param name="snapshot">The immutable projection read snapshot captured at admission.</param>
    /// <param name="queryResult">The query result object returned by <see cref="IQueryService"/>.</param>
    /// <param name="cancellationToken">Cancellation token for row materialization and suggestion evaluation.</param>
    /// <returns>A value task resolving to the render request.</returns>
    internal ValueTask<McpProjectionRenderRequest> BuildRenderRequestAsync(
        FrontComposerMcpProjectionReadSnapshot snapshot,
        object queryResult,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled<McpProjectionRenderRequest>(cancellationToken);
        }

        McpResourceDescriptor descriptor = snapshot.Descriptor.ToDescriptor();
        Type resultType = queryResult.GetType();
        object? itemsValue = resultType.GetProperty("Items")?.GetValue(queryResult);
        long totalCount = ReadTotalCount(resultType, queryResult);

        // Use non-generic IEnumerable so value-type projections (e.g. struct records) are not
        // silently rendered as zero rows by an IEnumerable<object> covariance miss.
        // P-10: count raw entries (including nulls) so IsTruncated reflects the underlying query
        // page rather than the post-null-filter count, otherwise a complete page with one null
        // entry would mark IsTruncated=true.
        List<object> items = [];
        long rawCount = 0;
        if (itemsValue is IEnumerable raw)
        {
            IEnumerator enumerator = raw.GetEnumerator();
            try
            {
                while (!cancellationToken.IsCancellationRequested && enumerator.MoveNext())
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    rawCount++;
                    if (enumerator.Current is { } item)
                    {
                        items.Add(item);
                    }
                }
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled<McpProjectionRenderRequest>(cancellationToken);
        }

        if (items.Count > 0)
        {
            return ValueTask.FromResult(CreateRenderRequest(
                descriptor,
                items,
                totalCount,
                rawCount,
                snapshot.RequestId,
                suggestionPairs: null));
        }

        ValueTask<IReadOnlyList<McpCommandSuggestion>?> suggestionsTask = BuildSafeSuggestionsAsync(
            descriptor,
            cancellationToken);
        if (suggestionsTask.IsCompletedSuccessfully)
        {
            IReadOnlyList<McpCommandSuggestion>? suggestionPairs = suggestionsTask.Result;
            return cancellationToken.IsCancellationRequested
                ? ValueTask.FromCanceled<McpProjectionRenderRequest>(cancellationToken)
                : ValueTask.FromResult(CreateRenderRequest(
                    descriptor,
                    items,
                    totalCount,
                    rawCount,
                    snapshot.RequestId,
                    suggestionPairs));
        }

        return CompleteBuildRenderRequestAsync(
            descriptor,
            items,
            totalCount,
            rawCount,
            snapshot.RequestId,
            suggestionsTask,
            cancellationToken);
    }

    private static async ValueTask<McpProjectionRenderRequest> CompleteBuildRenderRequestAsync(
        McpResourceDescriptor descriptor,
        List<object> items,
        long totalCount,
        long rawCount,
        string requestId,
        ValueTask<IReadOnlyList<McpCommandSuggestion>?> suggestionsTask,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs = await suggestionsTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return CreateRenderRequest(
            descriptor,
            items,
            totalCount,
            rawCount,
            requestId,
            suggestionPairs);
    }

    private static McpProjectionRenderRequest CreateRenderRequest(
        McpResourceDescriptor descriptor,
        List<object> items,
        long totalCount,
        long rawCount,
        string requestId,
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs)
    {
        IReadOnlyList<string>? suggestions = suggestionPairs is null
            ? null
            : [.. suggestionPairs.Select(FormatSuggestionText)];

        return new McpProjectionRenderRequest(
            descriptor,
            items,
            totalCount,
            IsTruncated: totalCount > rawCount,
            RequestId: requestId,
            SafeCommandSuggestions: suggestions)
        {
            SafeCommandSuggestionPairs = suggestionPairs,
        };
    }

    private async ValueTask<IReadOnlyList<McpCommandSuggestion>?> BuildSafeSuggestionsAsync(
        McpResourceDescriptor descriptor,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(descriptor.EmptyStateCtaCommandName))
        {
            return null;
        }

        int max = options.Value.MaxProjectionSuggestions;
        if (max <= 0)
        {
            return null;
        }

        IFrontComposerMcpVisibleToolCatalogProvider? admission =
            services.GetService<IFrontComposerMcpVisibleToolCatalogProvider>()
            ?? services.GetService<FrontComposerMcpToolAdmissionService>();
        if (admission is null)
        {
            return null;
        }

        McpVisibleToolCatalog catalog = await admission.BuildVisibleCatalogAsync(cancellationToken).ConfigureAwait(false);
        string cta = descriptor.EmptyStateCtaCommandName!;
        McpCommandSuggestion[] suggestions = [.. catalog.Tools
            .Where(t => MatchesEmptyStateCta(t.Descriptor, descriptor.BoundedContext, cta))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ThenBy(t => t.Descriptor.ProtocolName, StringComparer.Ordinal)
            .Select(ToCommandSuggestion)
            .Where(s => s is not null)
            .Cast<McpCommandSuggestion>()
            .Take(max)];
        return suggestions.Length == 0 ? null : suggestions;
    }

    private static McpCommandSuggestion? ToCommandSuggestion(McpVisibleToolCatalogEntry entry)
    {
        string protocolName = !string.IsNullOrWhiteSpace(entry.Name)
            ? entry.Name.Trim()
            : entry.Descriptor.ProtocolName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(protocolName))
        {
            return null;
        }

        string title = string.IsNullOrWhiteSpace(entry.Title) ? string.Empty : entry.Title.Trim();
        return new McpCommandSuggestion(title, protocolName);
    }

    private static string FormatSuggestionText(McpCommandSuggestion suggestion)
        => string.IsNullOrWhiteSpace(suggestion.Title)
            || string.Equals(suggestion.Title, suggestion.ProtocolName, StringComparison.Ordinal)
                ? suggestion.ProtocolName
                : $"{suggestion.Title} ({suggestion.ProtocolName})";

    private static bool MatchesEmptyStateCta(McpCommandDescriptor descriptor, string boundedContext, string cta) {
        // Anchor on full namespace-segment equality so "Create" cannot match
        // "Other.Foo.CreateInvoiceCommand". Cross-bounded-context bleed is rejected unless
        // the descriptor advertises the same bounded context as the projection.
        // P-5: fail-closed when the projection has no bounded context — without an anchor we
        // cannot verify cross-context isolation, so suggestions are suppressed entirely.
        if (string.IsNullOrWhiteSpace(boundedContext)
            || !string.Equals(descriptor.BoundedContext, boundedContext, StringComparison.Ordinal)) {
            return false;
        }

        return SegmentMatches(descriptor.CommandTypeName, cta)
            || SegmentMatches(descriptor.ProtocolName, cta);
    }

    private static bool SegmentMatches(string fullName, string cta) {
        // R2-P3: anchor on the last dotted segment (the type / protocol name) instead of any
        // segment. A CTA like "Create" must not match `Other.Create.IrrelevantCommand` simply
        // because `Create` happens to be a namespace-internal segment. The full-string equality
        // check below preserves the case where `fullName` is itself the unqualified name.
        if (string.Equals(fullName, cta, StringComparison.Ordinal)) {
            return true;
        }

        int lastDot = fullName.LastIndexOf('.');
        if (lastDot < 0 || lastDot == fullName.Length - 1) {
            return false;
        }

        ReadOnlySpan<char> lastSegment = fullName.AsSpan(lastDot + 1);
        return lastSegment.Equals(cta.AsSpan(), StringComparison.Ordinal);
    }

    private static long ReadTotalCount(Type resultType, object queryResult) {
        object? raw = resultType.GetProperty("TotalCount")?.GetValue(queryResult);
        return raw is null ? 0L : Convert.ToInt64(raw, CultureInfo.InvariantCulture);
    }

    private Type ResolveType(string typeName) {
        // See FrontComposerMcpCommandInvoker.ResolveType for the bounded-then-fallback rationale.
        var direct = Type.GetType(typeName);
        if (direct is not null) {
            return direct;
        }

        foreach (Assembly assembly in options.Value.ManifestAssemblies) {
            Type? hit = assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
            if (hit is not null) {
                return hit;
            }
        }

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
            Type? hit = assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
            if (hit is not null) {
                return hit;
            }
        }

        throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.UnsupportedSchema);
    }
}
