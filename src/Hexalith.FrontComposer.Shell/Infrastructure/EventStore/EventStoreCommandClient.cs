using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Services;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

/// <summary>
/// Default EventStore-backed command service. Story 5-2 routes every non-202 response
/// through <see cref="EventStoreResponseClassifier"/> so generated forms see a typed
/// exception (<see cref="CommandValidationException"/>, <see cref="CommandWarningException"/>,
/// <see cref="AuthRedirectRequiredException"/>, <see cref="CommandRejectedException"/>) instead
/// of a stringly-typed <see cref="HttpRequestException"/>.
/// Story 7-3 Pass 4 DN-7-3-4-2: authorization is enforced via
/// <c>AuthorizingCommandServiceDecorator</c> at the DI seam; this concrete impl no longer takes a
/// gate parameter so test factories cannot silently bypass authorization by constructing the impl
/// without the gate.
/// </summary>
public sealed class EventStoreCommandClient(
    IFrontComposerTenantContextAccessor? tenantContextAccessor,
    IHttpClientFactory httpClientFactory,
    IOptions<EventStoreOptions> options,
    IUlidFactory ulidFactory,
    IUserContextAccessor userContextAccessor,
    EventStoreResponseClassifier classifier,
    ILogger<EventStoreCommandClient> logger,
    IOptions<FcShellOptions>? shellOptions = null,
    TimeProvider? timeProvider = null) : ICommandServiceWithLifecycle, ICommandServiceWithLifecycleObservations {
    internal const string HttpClientName = "Hexalith.FrontComposer.EventStore.Commands";

    // Correlation recovery has a fixed budget independent of the configured query limit.
    private const int MaxAcceptedCorrelationBodyBytes = EventStoreOptions.DefaultMaxResponseBytes;

    private readonly IFrontComposerTenantContextAccessor _tenantContextAccessor = tenantContextAccessor
        ?? new FrontComposerTenantContextAccessor(userContextAccessor, () => shellOptions?.Value ?? new FcShellOptions(), logger);

    /// <summary>Initializes the EventStore command client with an explicit clock.</summary>
    public EventStoreCommandClient(
        IHttpClientFactory httpClientFactory,
        IOptions<EventStoreOptions> options,
        IUlidFactory ulidFactory,
        IUserContextAccessor userContextAccessor,
        EventStoreResponseClassifier classifier,
        ILogger<EventStoreCommandClient> logger,
        IOptions<FcShellOptions>? shellOptions = null,
        TimeProvider? timeProvider = null)
        : this(null, httpClientFactory, options, ulidFactory, userContextAccessor, classifier, logger, shellOptions, timeProvider) {
    }

    /// <summary>Initializes the EventStore command client using the system clock.</summary>
    public EventStoreCommandClient(
        IHttpClientFactory httpClientFactory,
        IOptions<EventStoreOptions> options,
        IUlidFactory ulidFactory,
        IUserContextAccessor userContextAccessor,
        EventStoreResponseClassifier classifier,
        ILogger<EventStoreCommandClient> logger,
        IOptions<FcShellOptions>? shellOptions)
        : this(httpClientFactory, options, ulidFactory, userContextAccessor, classifier, logger, shellOptions, null) {
    }

    public Task<CommandResult> DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : class
        => DispatchWithObservationsAsync(command, null, cancellationToken);

    public async Task<CommandResult> DispatchAsync<TCommand>(
        TCommand command,
        Action<CommandLifecycleState, string?>? onLifecycleChange,
        CancellationToken cancellationToken = default)
        where TCommand : class {
        return await DispatchWithObservationsAsync(
            command,
            observation => onLifecycleChange?.Invoke(observation.State, observation.MessageId),
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    Task<CommandResult> ICommandServiceWithLifecycleObservations.DispatchAsync<TCommand>(
        TCommand command,
        Action<CommandLifecycleObservation>? onLifecycleObservation,
        CancellationToken cancellationToken)
        where TCommand : class =>
        DispatchWithObservationsAsync(command, onLifecycleObservation, cancellationToken);

    private async Task<CommandResult> DispatchWithObservationsAsync<TCommand>(
        TCommand command,
        Action<CommandLifecycleObservation>? onLifecycleObservation,
        CancellationToken cancellationToken)
        where TCommand : class {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        EventStoreOptions current = options.Value;
        FcShellOptions currentShellOptions = shellOptions?.Value ?? new FcShellOptions();
        string messageId = ulidFactory.NewUlid();
        string commandTypeName = typeof(TCommand).FullName ?? typeof(TCommand).Name;
        long startedAt = Stopwatch.GetTimestamp();
        using Activity? activity = FrontComposerTelemetry.StartCommandDispatch(
            commandTypeName, messageId, FrontComposerTelemetry.TenantMarker(null));
        TenantContextResult tenantResult = _tenantContextAccessor
            .TryGetContext(ReadStringProperty(command, "TenantId"), "command-dispatch");
        if (!tenantResult.Succeeded || tenantResult.Context is null) {
            FrontComposerTelemetry.SetOutcome(activity, "blocked");
            FrontComposerTelemetry.SetFailure(activity, tenantResult.FailureCategory.ToString());
            FrontComposerTelemetry.SetCorrelation(activity, tenantResult.CorrelationId);
            FrontComposerTelemetry.SetElapsed(activity, Stopwatch.GetElapsedTime(startedAt));
        }

        TenantContextSnapshot tenantContext = tenantResult.EnsureSuccess();
        (string tenant, _) = EventStoreIdentity.RequireUserContext(tenantContext);
        _ = activity?.SetTag(FrontComposerTelemetry.TenantMarkerTag, FrontComposerTelemetry.TenantMarker(tenant));
        string domain = EventStoreIdentity.GetDomain(typeof(TCommand));
        string aggregateId = EventStoreIdentity.GetAggregateId(command);

        try {
            JsonElement payload = SerializeCommandPayload(command);
            HttpClient client = httpClientFactory.CreateClient(HttpClientName);
            // Before transport acceptance, retrying a POST could duplicate an operation. Send
            // once; only an acknowledged operation may use the same MessageId for one retry.
            using HttpRequestMessage request = new(HttpMethod.Post, current.CommandEndpointPath);
            await EventStoreHttp.ApplyAuthorizationAsync(request, current, cancellationToken).ConfigureAwait(false);
            request.Content = EventStoreRequestContent.Create(
                new SubmitCommandRequest(messageId, tenant, domain, aggregateId, commandTypeName, payload),
                current.MaxRequestBytes);
            cancellationToken.ThrowIfCancellationRequested();
            HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested && response.StatusCode != HttpStatusCode.Accepted) {
                response.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            FrontComposerTelemetry.SetHttpStatus(activity, (int)response.StatusCode);
            using (response) {
                EventStoreCommandClassification classification = await classifier
                    .ClassifyCommandAsync(response, cancellationToken)
                    .ConfigureAwait(false);

                if (!classification.IsAccepted) {
                    string failureCategory = classification.Failure?.GetType().Name ?? "UnexpectedStatus";
                    FrontComposerTelemetry.SetOutcome(activity, "rejected");
                    FrontComposerTelemetry.SetFailure(activity, failureCategory);
                    // F13 — emit only LocationPresent boolean; the Location header path can carry
                    // raw aggregate IDs / route values derived from tenant/user input which AC5
                    // forbids. Operators have CommandType + MessageId + FailureCategory to find
                    // the command end-to-end.
                    // F09 — sanitize messageId at the log boundary so trace tags and log fields
                    // share the same bounded format.
                    FrontComposerLog.CommandUnexpectedStatus(
                        logger,
                        (int)response.StatusCode,
                        commandTypeName,
                        FrontComposerTelemetry.SafeIdentifierOrAbsent(messageId),
                        failureCategory,
                        response.Headers.Location is not null,
                        Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
                    if (IsRetryablePreAcceptFailure(classification.Failure)) {
                        throw CreatePreAcceptWarning();
                    }

                    throw classification.Failure!;
                }

                // Acceptance is established by the headers. Keep this anchor even if the
                // optional response body stalls or cannot be read.
                DateTimeOffset? observedAt;
                Exception? lifecycleObservationFailure = null;
                try {
                    observedAt = (timeProvider ?? TimeProvider.System).GetUtcNow();
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    lifecycleObservationFailure = ex;
                    observedAt = null;
                }

                // Admission must be observable before optional correlation recovery starts.
                // Consumers use this original header anchor for the 10s/120s budgets.
                try {
                    onLifecycleObservation?.Invoke(new CommandLifecycleObservation(
                        CommandLifecycleState.Syncing,
                        messageId,
                        CommandMateriality.Unknown,
                        observedAt));
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    lifecycleObservationFailure = lifecycleObservationFailure is null
                        ? ex
                        : new AggregateException(lifecycleObservationFailure, ex);
                }

                if (lifecycleObservationFailure is not null) {
                    FrontComposerWarningLog.EventStoreLifecycleCallbackFailed(
                        logger,
                        messageId,
                        lifecycleObservationFailure);
                }

                string? responseCorrelationId = NormalizeCorrelation(classification.CorrelationId);
                if (responseCorrelationId is null) {
                    TimeProvider recoveryTime = observedAt is null ? TimeProvider.System : timeProvider ?? TimeProvider.System;
                    DateTimeOffset recoveryDeadline = (observedAt ?? recoveryTime.GetUtcNow()) + TimeSpan.FromSeconds(2);
                    try {
                        responseCorrelationId = await ReadAcceptedCorrelationIdAsync(response, logger, commandTypeName, messageId, recoveryTime, recoveryDeadline, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)
                        && !cancellationToken.IsCancellationRequested
                        && currentShellOptions.CommandDispatchRetryAttempts > 0) {
                        responseCorrelationId = await RetryAcceptedCorrelationAsync(
                            client, current, currentShellOptions, messageId, tenant, domain, aggregateId,
                            commandTypeName, payload, recoveryDeadline, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                        // The headers prove acceptance; an unreadable optional body only leaves
                        // correlation unknown. Polling still starts with the original MessageId.
                        responseCorrelationId = null;
                    }
                }
                FrontComposerTelemetry.SetCorrelation(activity, responseCorrelationId);

                CommandResult result = new(
                    messageId,
                    CommandResultStatus.Accepted,
                    responseCorrelationId,
                    classification.Location,
                    classification.RetryAfter);

                FrontComposerTelemetry.SetOutcome(activity, "accepted");
                return result;
            }
        }
        catch (HttpRequestException ex) when (IsRetryablePreAcceptFailure(ex)) {
            FrontComposerTelemetry.SetOutcome(activity, "rejected");
            FrontComposerTelemetry.SetFailure(activity, nameof(CommandWarningException));
            throw CreatePreAcceptWarning();
        }
        catch (OperationCanceledException oce) when (cancellationToken.IsCancellationRequested
            || oce.CancellationToken.IsCancellationRequested) {
            // F18 — broaden the canceled filter so a linked-CTS leaf cancellation (e.g., the
            // request linked-token from an internal HttpClient timeout-as-cancellation) classifies
            // as canceled rather than failure. Caller tokens still take precedence; if the leaf
            // token is anonymous, we fall back to the original behavior via the second clause.
            FrontComposerTelemetry.SetOutcome(activity, "canceled");
            throw;
        }
        catch (Exception ex) {
            // F29 — explicitly tag outcome=failed in the catch-all so dashboards see a paired
            // (outcome, failure_category) on every error path, matching the explicit branches.
            // F23 — only set failure category if it is not already set (preserves the explicit
            // `rejected` branch's failureCategory which mirrors classification.Failure but might
            // not match the wrapping/inner exception type bubbled here).
            if (activity?.GetTagItem(FrontComposerTelemetry.OutcomeTag) is null) {
                FrontComposerTelemetry.SetOutcome(activity, "failed");
            }

            if (activity?.GetTagItem(FrontComposerTelemetry.FailureCategoryTag) is null) {
                FrontComposerTelemetry.SetFailure(activity, ex.GetType().Name);
            }

            throw;
        }
        finally {
            FrontComposerTelemetry.SetElapsed(activity, Stopwatch.GetElapsedTime(startedAt));
        }
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2090:DynamicallyAccessedMembers",
        Justification = "FrontComposer command DTOs are runtime adopter types; EventStore adapter reads optional TenantId by established reflection convention.")]
    private static string? ReadStringProperty<TCommand>(TCommand command, string propertyName) {
        object? value = typeof(TCommand).GetProperty(propertyName)?.GetValue(command);
        return value is null ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "EventStore adapter serializes adopter command DTOs at runtime; AOT-specific contexts are deferred to Story 9-4.")]
    private static JsonElement SerializeCommandPayload<TCommand>(TCommand command)
        => JsonSerializer.SerializeToElement(command, EventStoreRequestContent.JsonOptions);

    private async Task<string?> RetryAcceptedCorrelationAsync(
        HttpClient client,
        EventStoreOptions current,
        FcShellOptions retryOptions,
        string messageId,
        string tenant,
        string domain,
        string aggregateId,
        string commandTypeName,
        JsonElement payload,
        DateTimeOffset recoveryDeadline,
        CancellationToken cancellationToken) {
        CancellationTokenSource recoveryCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<string?>? recovery = null;
        try {
            // Bound the complete optional recovery, even if a provider/transport ignores
            // cancellation. A normal HttpClient timeout must not extend accepted feedback.
            TimeProvider recoveryTime = timeProvider ?? TimeProvider.System;
            TimeSpan remaining = recoveryDeadline - recoveryTime.GetUtcNow();
            if (remaining <= TimeSpan.Zero) {
                return null;
            }
            recovery = RetryAsync(recoveryCancellation.Token);
            return await recovery.WaitAsync(remaining, recoveryTime, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // The first response already proved acceptance. A failed retry remains unconfirmed.
            return null;
        }
        finally {
            ObserveAcceptedCleanup(recoveryCancellation, recovery, timeProvider ?? TimeProvider.System);
        }

        async Task<string?> RetryAsync(CancellationToken recoveryToken) {
            await DelayBeforeRetryAsync(retryOptions, timeProvider ?? TimeProvider.System, recoveryToken).ConfigureAwait(false);
            using HttpRequestMessage retry = new(HttpMethod.Post, current.CommandEndpointPath);
            await EventStoreHttp.ApplyAuthorizationAsync(retry, current, recoveryToken).ConfigureAwait(false);
            recoveryToken.ThrowIfCancellationRequested();
            retry.Content = EventStoreRequestContent.Create(
                new SubmitCommandRequest(messageId, tenant, domain, aggregateId, commandTypeName, payload),
                current.MaxRequestBytes);
            using HttpResponseMessage response = await client.SendAsync(retry, HttpCompletionOption.ResponseHeadersRead, recoveryToken).ConfigureAwait(false);
            recoveryToken.ThrowIfCancellationRequested();
            EventStoreCommandClassification repeated = await classifier.ClassifyCommandAsync(response, recoveryToken).ConfigureAwait(false);
            return repeated.IsAccepted
                ? NormalizeCorrelation(repeated.CorrelationId) ?? await ReadAcceptedCorrelationIdAsync(response, logger, commandTypeName, messageId, timeProvider ?? TimeProvider.System, recoveryDeadline, recoveryToken).ConfigureAwait(false)
                : null;
        }
    }

    private static async Task DelayBeforeRetryAsync(FcShellOptions options, TimeProvider time, CancellationToken cancellationToken) {
        var delay = TimeSpan.FromMilliseconds(options.CommandDispatchRetryDelayMs);
        await Task.Delay(delay, time, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsRetryablePreAcceptFailure(Exception? exception) {
        if (exception is not HttpRequestException httpException) {
            return false;
        }

        return httpException.StatusCode is null
            or HttpStatusCode.RequestTimeout
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;
    }

    private static CommandWarningException CreatePreAcceptWarning()
        => new(
            CommandWarningKind.RetryableDispatchFailed,
            new ProblemDetailsPayload(
                "Command outcome unknown",
                "We could not confirm whether the command was accepted. Check its status before submitting again.",
                null,
                null,
                new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal),
                Array.Empty<string>()));

    private static string? NormalizeCorrelation(string? correlationId)
        => string.IsNullOrWhiteSpace(correlationId) ? null : correlationId;

    private static async Task<string?> ReadAcceptedCorrelationIdAsync(
        HttpResponseMessage response,
        ILogger logger,
        string commandType,
        string messageId,
        TimeProvider time,
        DateTimeOffset recoveryDeadline,
        CancellationToken cancellationToken) {
        CancellationTokenSource bodyCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<string?>? reading = null;
        try {
            TimeSpan remaining = recoveryDeadline - time.GetUtcNow();
            if (remaining <= TimeSpan.Zero) {
                throw new TimeoutException("Accepted correlation recovery expired.");
            }
            reading = ReadCorrelationIdAsync(response, logger, commandType, messageId, bodyCancellation.Token);
            return await reading.WaitAsync(remaining, time, cancellationToken).ConfigureAwait(false);
        }
        finally {
            ObserveAcceptedCleanup(bodyCancellation, reading, time);
        }
    }

    private static void ObserveAcceptedCleanup(CancellationTokenSource cancellation, Task? recovery, TimeProvider time)
    {
        // Accepted return cannot wait for a provider that ignores cancellation. Cleanup has
        // its own finite lifetime, while late provider faults remain observed.
        Task cleanup = CompleteAcceptedCleanupAsync(cancellation, recovery, time);
        _ = cleanup.ContinueWith(
            static completed => { _ = completed.Exception; },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private static async Task CompleteAcceptedCleanupAsync(CancellationTokenSource cancellation, Task? recovery, TimeProvider time)
    {
        ObserveLateAcceptedFault(recovery);
        try
        {
            Task cancellationTask = cancellation.CancelAsync();
            ObserveLateAcceptedFault(cancellationTask);
            try
            {
                await cancellationTask.WaitAsync(TimeSpan.FromSeconds(1), time).ConfigureAwait(false);
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)
                && cancellationTask.Exception?.Flatten().InnerExceptions.Any(ExceptionGuard.IsFatal) != true)
            {
                // Optional cleanup cannot turn proven acceptance into a dispatch failure;
                // abandoned work is observed independently after this bound.
            }
            if (recovery?.IsCompleted == true)
            {
                try
                {
                    await recovery.ConfigureAwait(false);
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)
                    && recovery.Exception?.Flatten().InnerExceptions.Any(ExceptionGuard.IsFatal) != true)
                {
                    // A prompt optional-read fault is harmless once headers prove acceptance.
                }
            }
        }
        finally
        {
            // Linked disposal can wait for a parent callback still blocked in a provider.
            // Keep that synchronous wait off dispatch and recovery-deadline callbacks.
            await Task.Run(cancellation.Dispose).ConfigureAwait(false);
        }
    }

    private static void ObserveLateAcceptedFault(Task? task)
    {
        if (task is null)
        {
            return;
        }
        _ = task.ContinueWith(static completed => { _ = completed.Exception; },
            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private static async Task<string?> ReadCorrelationIdAsync(
        HttpResponseMessage response,
        ILogger logger,
        string commandType,
        string messageId,
        CancellationToken cancellationToken) {
        if (response.Content is null) {
            return null;
        }

        if (response.Content.Headers.ContentLength == 0) {
            return null;
        }

        try {
            // A custom HttpContent's default ReadAsStreamAsync can serialize the entire
            // body first. Bound application buffering before requesting a stream.
            if (response.Content.Headers.ContentLength > MaxAcceptedCorrelationBodyBytes)
            {
                throw new InvalidOperationException("EventStore accepted command response exceeded the optional correlation body limit.");
            }

            await response.Content.LoadIntoBufferAsync(MaxAcceptedCorrelationBodyBytes, cancellationToken).ConfigureAwait(false);
            using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            // A custom handler may have already buffered the body or cached a read stream.
            // Only parse an inspectable stream whose remaining bytes fit the same limit.
            if (!stream.CanSeek || stream.Length - stream.Position > MaxAcceptedCorrelationBodyBytes)
            {
                throw new InvalidOperationException("EventStore could not read the buffered accepted command response within the optional correlation body limit.");
            }

            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (document.RootElement.ValueKind != JsonValueKind.Object) {
                throw new JsonException("The accepted response body has no object envelope.");
            }

            if (!document.RootElement.TryGetProperty("correlationId", out JsonElement value)) {
                return null;
            }

            if (value.ValueKind is JsonValueKind.Null) {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String) {
                throw new JsonException("The accepted response correlation has an invalid shape.");
            }

            string? correlationId = value.GetString();
            return NormalizeCorrelation(correlationId);
        }
        catch (JsonException) {
            // Reason intentionally omitted — JsonException.Message can echo response body fragments.
            // F09 — sanitize messageId at the log boundary so trace tags and log fields share
            // the same bounded format.
            FrontComposerLog.CommandCorrelationBodyParseFailed(
                logger,
                SafeDiagnosticContentType(response.Content.Headers.ContentType?.MediaType),
                FrontComposerTelemetry.SafeTypeName(commandType) ?? "absent",
                FrontComposerTelemetry.SafeIdentifierOrAbsent(messageId));
            throw;
        }
    }

    // A provider can encode routing details in a subtype. Never log any part of an
    // unrecognized media type, even if it is syntactically valid or ends with +json.
    private static string SafeDiagnosticContentType(string? mediaType)
        => mediaType switch
        {
            null => "absent",
            _ when string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase) => "application/json",
            _ when string.Equals(mediaType, "application/problem+json", StringComparison.OrdinalIgnoreCase) => "application/problem+json",
            _ when string.Equals(mediaType, "text/plain", StringComparison.OrdinalIgnoreCase) => "text/plain",
            _ when string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase) => "text/html",
            _ => "other",
        };

    private sealed record SubmitCommandRequest(
        string MessageId,
        string Tenant,
        string Domain,
        string AggregateId,
        string CommandType,
        JsonElement Payload,
        string? CorrelationId = null,
        Dictionary<string, string>? Extensions = null);

}
