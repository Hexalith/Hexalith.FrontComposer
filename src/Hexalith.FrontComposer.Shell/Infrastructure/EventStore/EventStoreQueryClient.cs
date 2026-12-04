using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.ETagCache;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

/// <summary>
/// Default EventStore-backed query service. Story 5-2 routes every response through
/// <see cref="EventStoreResponseClassifier"/> so consumers see typed outcomes
/// (<see cref="QueryResult{T}.NotModified(string?)"/>,
/// <see cref="QueryResult{T}.NotModifiedFromCache"/>,
/// <see cref="QueryFailureException"/>, <see cref="AuthRedirectRequiredException"/>) rather
/// than stringly-typed <see cref="HttpRequestException"/>s. When
/// <see cref="QueryRequest.CacheDiscriminator"/> is supplied and accepted by the framework
/// allowlist, the client integrates with <see cref="IETagCache"/>: <c>If-None-Match</c> is
/// emitted from the cached entry, 200 OK responses are written through the cache
/// fire-and-forget, and 304 Not Modified responses reuse cached payload while preserving
/// the no-change signal in <see cref="QueryResult{T}.IsNotModified"/>.
/// </summary>
public sealed class EventStoreQueryClient(
    IFrontComposerTenantContextAccessor? tenantContextAccessor,
    IHttpClientFactory httpClientFactory,
    IOptions<EventStoreOptions> options,
    IUserContextAccessor userContextAccessor,
    EventStoreResponseClassifier classifier,
    IETagCache cache,
    IAuthRedirector authRedirector,
    ILogger<EventStoreQueryClient> logger,
    IOptions<FcShellOptions>? shellOptions = null) : IQueryService {
    private const string SchemaMismatchOutcome = "schema_mismatch";
    private readonly IFrontComposerTenantContextAccessor _tenantContextAccessor = tenantContextAccessor
        ?? new FrontComposerTenantContextAccessor(userContextAccessor, () => shellOptions?.Value ?? new FcShellOptions(), logger);

    /// <summary>Initializes the EventStore query client from the user context.</summary>
    public EventStoreQueryClient(
        IHttpClientFactory httpClientFactory,
        IOptions<EventStoreOptions> options,
        IUserContextAccessor userContextAccessor,
        EventStoreResponseClassifier classifier,
        IETagCache cache,
        IAuthRedirector authRedirector,
        ILogger<EventStoreQueryClient> logger,
        IOptions<FcShellOptions>? shellOptions = null)
        : this(null, httpClientFactory, options, userContextAccessor, classifier, cache, authRedirector, logger, shellOptions) {
    }
    internal const string HttpClientName = "Hexalith.FrontComposer.EventStore.Queries";

    public async Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(request);

        EventStoreOptions current = options.Value;
        TenantContextSnapshot tenantContext = _tenantContextAccessor
            .TryGetContext(request.TenantId, "query-execute")
            .EnsureSuccess();
        (string tenant, string userId) = EventStoreIdentity.RequireUserContext(tenantContext);
        string? cacheKey = ResolveCacheKey(request, tenant, userId);
        ETagCacheEntry? cachedEntry = cacheKey is null
            ? null
            : await cache.TryGetAsync(cacheKey, request.CachePayloadVersion, cancellationToken).ConfigureAwait(false);

        // E9 — a cached payload that was written when MaxResponseBytes was higher must not
        // bypass a lowered cap by re-entering through the 304 path. Evict entries whose UTF-8
        // byte count now exceeds the configured cap. Eviction failure is non-fatal; we treat
        // the entry as absent for this request.
        if (cachedEntry is not null
            && Encoding.UTF8.GetByteCount(cachedEntry.Payload) > current.MaxResponseBytes) {
            try {
                await cache.RemoveAsync(cacheKey!, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) {
                FrontComposerLog.QueryCachePoisonEtagEvictionFailed(logger, ex.GetType().Name);
            }

            FrontComposerLog.QueryCacheOversizeEntryEvicted(logger);
            cachedEntry = null;
        }

        QueryResult<T> result = await ExecuteAsync<T>(
            request,
            current,
            tenantContext,
            tenant,
            cacheKey,
            cachedEntry,
            allowProtocolDriftRetry: true,
            cancellationToken).ConfigureAwait(false);
        return result;
    }

    private async Task<QueryResult<T>> ExecuteAsync<T>(
        QueryRequest request,
        EventStoreOptions current,
        TenantContextSnapshot tenantContext,
        string tenant,
        string? cacheKey,
        ETagCacheEntry? cachedEntry,
        bool allowProtocolDriftRetry,
        CancellationToken cancellationToken) {
        IReadOnlyList<string> requestEtags = GetRequestEtags(request);
        EventStoreValidation.ValidateETagCount(requestEtags, current.MaxETagCount);

        string domain = EventStoreValidation.RequireNonColonSegment(
            EventStoreIdentity.NormalizeRouteSegment(request.Domain),
            nameof(request.Domain));
        string aggregateId = EventStoreValidation.RequireNonColonSegment(request.AggregateId, nameof(request.AggregateId));
        string queryType = EventStoreValidation.RequireNonColonSegment(request.QueryType ?? request.Criteria.ProjectionType, nameof(request.QueryType));
        string projectionType = EventStoreValidation.RequireNonColonSegment(request.Criteria.ProjectionType, nameof(request.Criteria.ProjectionType));
        if (!string.IsNullOrWhiteSpace(request.EntityId)) {
            _ = EventStoreValidation.RequireNonColonSegment(request.EntityId, nameof(request.EntityId));
        }

        if (!string.IsNullOrWhiteSpace(request.ProjectionActorType)) {
            _ = EventStoreValidation.RequireNonColonSegment(request.ProjectionActorType, nameof(request.ProjectionActorType));
        }

        string initialCacheOutcome = cachedEntry is not null ? "hit" : cacheKey is null ? "disabled" : "miss";
        long startedAt = Stopwatch.GetTimestamp();
        using Activity? activity = FrontComposerTelemetry.StartQueryExecute(
            projectionType,
            queryType,
            initialCacheOutcome,
            FrontComposerTelemetry.TenantMarker(tenant));

        try {
            using HttpRequestMessage httpRequest = new(HttpMethod.Post, current.QueryEndpointPath);
            await EventStoreHttp.ApplyAuthorizationAsync(httpRequest, current, cancellationToken).ConfigureAwait(false);

            List<string> ifNoneMatch = new(requestEtags.Count + 1);
            for (int i = 0; i < requestEtags.Count; i++) {
                if (ContainsHeaderInjectionChar(requestEtags[i])) {
                    throw new ArgumentException(
                        "ETag validators must not contain control characters or CRLF sequences.",
                        nameof(request));
                }

                ifNoneMatch.Add(requestEtags[i]);
            }

            if (cachedEntry is not null) {
                // P-6 — cachedEntry is non-null implies cache.TryGetAsync succeeded, which
                // requires cacheKey is not null. The previous IsNullOrEmpty guard was dead
                // defensive code that hid the invariant.
                Debug.Assert(cacheKey is not null);
                if (ContainsHeaderInjectionChar(cachedEntry.ETag)) {
                    // P-2 (F3) — use CancellationToken.None so a caller-side cancel between
                    // cache load and eviction does not leave the poison entry in storage to be
                    // re-read on the next request. Swallow non-cancellation failures so the
                    // request can still proceed (without re-attaching the bad ETag).
                    try {
                        await cache.RemoveAsync(cacheKey, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException) {
                        FrontComposerLog.QueryCachePoisonEtagEvictionFailed(logger, ex.GetType().Name);
                    }
                }
                else if (!ifNoneMatch.Contains(cachedEntry.ETag, StringComparer.Ordinal)) {
                    ifNoneMatch.Add(cachedEntry.ETag);
                }
            }

            if (ifNoneMatch.Count > 0) {
                EventStoreValidation.ValidateETagCount(ifNoneMatch, current.MaxETagCount);
                _ = httpRequest.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
            }

            JsonElement? payload = SerializeQueryPayload(request);
            httpRequest.Content = EventStoreRequestContent.Create(
                new SubmitQueryRequest(
                    tenant,
                    domain,
                    aggregateId,
                    queryType,
                    projectionType,
                    payload,
                    request.EntityId,
                    request.ProjectionActorType),
                current.MaxRequestBytes);

            HttpClient client = httpClientFactory.CreateClient(HttpClientName);
            RevalidateSnapshot(tenantContext, "query-send");
            using HttpResponseMessage response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            FrontComposerTelemetry.SetHttpStatus(activity, (int)response.StatusCode);
            EventStoreQueryClassification classification = await classifier
                .ClassifyQueryAsync(response, cancellationToken)
                .ConfigureAwait(false);

            switch (classification.Outcome) {
                case QueryClassificationOutcome.NotModified: {
                        // F28 — distinguish a cached result from a no-change signal returned
                        // to the caller. Tag each only once that result is established.
                        if (cachedEntry is not null) {
                            try {
                                RevalidateSnapshot(tenantContext);
                                QueryResult<T> result = DeserializeNotModifiedFromCache<T>(cachedEntry, request.Criteria.ProjectionType);
                                FrontComposerTelemetry.SetOutcome(activity, "from_cache");
                                return result;
                            }
                            catch (ProjectionSchemaMismatchException ex) {
                                RecordSchemaMismatch(
                                    activity,
                                    ex.ProjectionType,
                                    ex.FailureCategory ?? ex.GetType().Name);
                                // The server validated the ETag, but these local bytes cannot
                                // satisfy this query. Keep other pages and scopes intact.
                                await TryInvalidateSchemaMismatchAsync(
                                    cacheKey, projectionType: null, tenantContext, cancellationToken).ConfigureAwait(false);
                            }
                        }

                        // Caller did not opt into framework cache integration (no CacheDiscriminator) —
                        // they own their own cache lifecycle. Surface the explicit no-change signal so
                        // their existing handler can take its own path.
                        if (cacheKey is null) {
                            RevalidateSnapshot(tenantContext);
                            FrontComposerTelemetry.SetOutcome(activity, "not_modified");
                            return QueryResult<T>.NotModified(classification.ETag);
                        }

                        // From here on cacheKey is non-null: caller asked for framework cache integration
                        // but no compatible entry was readable, so EventStore is asserting a state the
                        // client doesn't have. AC4 / D10: retry once uncached, fail loudly otherwise.
                        if (!allowProtocolDriftRetry) {
                            FrontComposerTelemetry.SetOutcome(activity, "failed");
                            FrontComposerTelemetry.SetFailure(activity, "ProtocolDriftNoCache");
                            FrontComposerHotPathLog.QueryNotModifiedWithoutCacheRepeated(logger);
                            throw new HttpRequestException(
                                "EventStore returned 304 Not Modified but no compatible cached payload exists.",
                                inner: null,
                                statusCode: System.Net.HttpStatusCode.NotModified);
                        }

                        RevalidateSnapshot(tenantContext);
                        if (cachedEntry is null) {
                            FrontComposerTelemetry.SetOutcome(activity, "protocol_drift_retry");
                        }
                        FrontComposerHotPathLog.QueryNotModifiedWithoutCacheRetry(logger);
                        return await ExecuteAsync<T>(
                            request: request with { ETag = null, ETags = null },
                            current,
                            tenantContext,
                            tenant,
                            cacheKey: cacheKey,
                            cachedEntry: null,
                            allowProtocolDriftRetry: false,
                            cancellationToken).ConfigureAwait(false);
                    }

                case QueryClassificationOutcome.Ok: {
                        string body = await EventStoreHttp.ReadBoundedResponseBodyAsync(response.Content, current.MaxResponseBytes, logger, cancellationToken).ConfigureAwait(false);
                        List<T> items;
                        int totalCount;
                        try {
                            using var document = JsonDocument.Parse(body);
                            EnsureSuccessfulEnvelope(document.RootElement);
                            items = ReadPayloadItems<T>(document.RootElement);
                            totalCount = ReadTotalCount(document.RootElement, items.Count);
                        }
                        catch (Exception ex) when (ex is (JsonException or InvalidOperationException or NotSupportedException or ArgumentException)
                            && !ExceptionGuard.IsFatal(ex)) {
                            // P2 — broaden beyond JsonException so type-shape mismatches surfaced by
                            // ReadPayloadItems<T>.Deserialize (InvalidOperationException, NotSupportedException,
                            // ArgumentException) flow through the schema-mismatch path instead of bubbling raw.
                            string failureCategory = body.Length == 0 ? "EmptyOkBody" : ex.GetType().Name;
                            RecordSchemaMismatch(activity, projectionType, failureCategory);
                            // DN2 — invalidate the projection family, not just this single cache key.
                            await TryInvalidateSchemaMismatchAsync(
                                cacheKey,
                                projectionType,
                                tenantContext,
                                cancellationToken).ConfigureAwait(false);

                            throw new ProjectionSchemaMismatchException(projectionType, ex);
                        }

                        string? eTag = classification.ETag;
                        if (cacheKey is not null && eTag is { Length: > 0 } && !ContainsHeaderInjectionChar(eTag)) {
                            long now = DateTimeOffset.UtcNow.UtcTicks;
                            ETagCacheEntry entry = new(
                                ETag: eTag,
                                Payload: body,
                                CachedAtUtcTicks: now,
                                LastAccessedUtcTicks: now,
                                FormatVersion: ETagCacheEntry.CurrentFormatVersion,
                                PayloadVersion: request.CachePayloadVersion,
                                Discriminator: request.CacheDiscriminator ?? string.Empty);
                            _ = PersistCacheEntryAsync(cacheKey, entry, tenantContext);
                        }

                        RevalidateSnapshot(tenantContext);
                        FrontComposerTelemetry.SetOutcome(activity, "ok");
                        return new QueryResult<T>(items, totalCount, eTag);
                    }

                case QueryClassificationOutcome.Failure:
                default: {
                        string failureCategory = classification.Failure?.GetType().Name ?? "UnexpectedStatus";
                        FrontComposerTelemetry.SetOutcome(activity, "failure");
                        FrontComposerTelemetry.SetFailure(activity, failureCategory);
                        if (classification.Failure is AuthRedirectRequiredException authRequired) {
                            await authRedirector.RedirectAsync(returnUrl: null, cancellationToken).ConfigureAwait(false);
                            throw authRequired;
                        }

                        FrontComposerLog.QueryUnexpectedStatus(
                            logger,
                            (int)response.StatusCode,
                            projectionType,
                            queryType,
                            failureCategory,
                            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
                        throw classification.Failure!;
                    }
            }
        }
        catch (OperationCanceledException oce) when (cancellationToken.IsCancellationRequested
            || oce.CancellationToken.IsCancellationRequested) {
            // Preserve a mismatch already detected on this attempt. Cancellation in cache
            // cleanup or a nested retry still propagates, and the retry classifies its own span.
            if (!string.Equals(activity?.GetTagItem(FrontComposerTelemetry.OutcomeTag) as string, SchemaMismatchOutcome, StringComparison.Ordinal)) {
                FrontComposerTelemetry.SetOutcome(activity, "canceled");
            }

            throw;
        }
        catch (Exception ex) {
            // F19/F23/F30 — only set outcome/failure if the explicit branch above did not
            // already tag them. This preserves "protocol_drift_retry" / "rejected" /
            // "schema_mismatch" outcomes set before the recursive call or throw bubbles here.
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

    private void RecordSchemaMismatch(Activity? activity, string projectionType, string failureCategory) {
        FrontComposerTelemetry.SetOutcome(activity, SchemaMismatchOutcome);
        FrontComposerTelemetry.SetFailure(activity, failureCategory);
        FrontComposerLog.QuerySchemaMismatch(
            logger,
            FrontComposerTelemetry.SafeTypeName(projectionType) ?? "absent",
            FrontComposerTelemetry.BoundCategory(failureCategory) ?? "none");
    }

    private string? ResolveCacheKey(QueryRequest request, string tenant, string userId)
        => request.CachePayloadVersion >= 1
            && !HasCacheUnsafeQueryShape(request)
            && request.CacheDiscriminator is { Length: > 0 } discriminator
            && cache.TryBuildKey(tenant, userId, discriminator, out string key)
                ? key
                : null;

    private void RevalidateSnapshot(TenantContextSnapshot snapshot, string operationKind = "query-delayed-effect")
        => _ = _tenantContextAccessor.Revalidate(snapshot, operationKind).EnsureSuccess();

    private async Task PersistCacheEntryAsync(string cacheKey, ETagCacheEntry entry, TenantContextSnapshot snapshot) {
        // P6 — revalidate INSIDE the fire-and-forget body so a tenant/user switch between
        // scheduling and the awaited SetAsync aborts the cache write. The previous design
        // revalidated before scheduling and then awaited; SetAsync could persist under the
        // original snapshot's key while a different identity is now authenticated.
        try {
            RevalidateSnapshot(snapshot);
        }
        catch (TenantContextException) {
            // Stale context after the response landed; AC10 requires no cache write under a
            // different identity. Sanitized log already emitted by Resolve.
            return;
        }

        using Activity? activity = FrontComposerTelemetry.Source.StartActivity(FrontComposerTelemetry.QueryCacheWriteOperation);
        try {
            await cache.SetAsync(cacheKey, entry, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) {
            FrontComposerTelemetry.SetQueryCacheWriteFailure(ex.GetType().Name);
            FrontComposerLog.QueryCacheWriteFailed(logger, ex.GetType().Name);
        }
    }

#pragma warning disable HFC0001 // Legacy Filter is forwarded throughout 2.x until the documented v3.0.0 removal.
    private static bool HasCacheUnsafeQueryShape(QueryRequest request) => !string.IsNullOrWhiteSpace(request.Filter)
            || (request.Criteria.ColumnFilters is { Count: > 0 })
            || (request.Criteria.StatusFilters is { Count: > 0 })
            || !string.IsNullOrWhiteSpace(request.Criteria.SearchQuery)
            || !string.IsNullOrWhiteSpace(request.Criteria.SortColumn);
#pragma warning restore HFC0001

    private static IReadOnlyList<string> GetRequestEtags(QueryRequest request) {
        if (request.ETags is not null) {
            return request.ETags;
        }

        return string.IsNullOrWhiteSpace(request.ETag) ? [] : [request.ETag];
    }

    private static QueryResult<T> DeserializeNotModifiedFromCache<T>(ETagCacheEntry entry, string projectionType) {
        try {
            using var document = JsonDocument.Parse(entry.Payload);
            EnsureSuccessfulEnvelope(document.RootElement);
            List<T> items = ReadPayloadItems<T>(document.RootElement);
            int totalCount = ReadTotalCount(document.RootElement, items.Count);
            return QueryResult<T>.NotModifiedFromCache(items, totalCount, entry.ETag);
        }
        // P3 — broaden parity with the 200 OK path so type-shape mismatches in cached payload
        // also map to schema-mismatch instead of propagating raw.
        catch (Exception ex) when (ex is (JsonException or InvalidOperationException or NotSupportedException or ArgumentException)
            && !ExceptionGuard.IsFatal(ex)) {
            throw new ProjectionSchemaMismatchException(projectionType ?? string.Empty, ex);
        }
    }

    /// <summary>
    /// A schema mismatch in a fresh response invalidates the projection family. An unreadable
    /// cached response invalidates only its key. Cache errors must not interrupt recovery.
    /// </summary>
    private async Task TryInvalidateSchemaMismatchAsync(
        string? cacheKey,
        string? projectionType,
        TenantContextSnapshot tenantContext,
        CancellationToken cancellationToken) {
        try {
            if (!string.IsNullOrEmpty(projectionType)) {
                RevalidateSnapshot(tenantContext);
                await cache.RemoveByProjectionTypeAsync(
                    tenantContext.TenantId,
                    tenantContext.UserId,
                    projectionType,
                    cancellationToken).ConfigureAwait(false);
            }

            if (!string.IsNullOrEmpty(cacheKey)) {
                await cache.RemoveAsync(cacheKey, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) {
            throw;
        }
        catch (Exception ex) {
            FrontComposerLog.QuerySchemaMismatchInvalidationFailed(logger, ex.GetType().Name);
        }
    }

    private static bool ContainsHeaderInjectionChar(string value) {
        if (string.IsNullOrEmpty(value)) {
            return false;
        }

        for (int i = 0; i < value.Length; i++) {
            char ch = value[i];
            if (char.IsControl(ch)) {
                return true;
            }
        }

        return false;
    }

    [SuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "EventStore adapter deserializes adopter projection DTOs at runtime; AOT-specific contexts are deferred to Story 9-4.")]
    private static List<T> ReadPayloadItems<T>(JsonElement root) {
        if (!root.TryGetProperty("payload", out JsonElement payload)
            || payload.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) {
            return [];
        }

        if (payload.ValueKind == JsonValueKind.Array) {
            return payload.Deserialize<List<T>>(EventStoreRequestContent.JsonOptions) ?? [];
        }

        T? item = payload.Deserialize<T>(EventStoreRequestContent.JsonOptions);
        return item is null ? [] : [item];
    }

    private static int ReadTotalCount(JsonElement root, int defaultCount) {
        if (root.TryGetProperty("metadata", out JsonElement metadata)
            && metadata.ValueKind == JsonValueKind.Object
            && metadata.TryGetProperty("paging", out JsonElement paging)
            && paging.ValueKind == JsonValueKind.Object
            && paging.TryGetProperty("totalCount", out JsonElement nestedTotalCount)) {
            return ReadTotalCountValue(nestedTotalCount);
        }

        if (root.TryGetProperty("totalCount", out JsonElement legacyTotalCount)) {
            return ReadTotalCountValue(legacyTotalCount);
        }

        return defaultCount;
    }

    private static int ReadTotalCountValue(JsonElement value) {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int parsed) || parsed < 0) {
            throw new InvalidOperationException("EventStore query totalCount must be a non-negative 32-bit integer.");
        }

        return parsed;
    }

    private static void EnsureSuccessfulEnvelope(JsonElement root) {
        if (root.ValueKind != JsonValueKind.Object) {
            throw new InvalidOperationException("EventStore query response must be a JSON object.");
        }

        if (!root.TryGetProperty("success", out JsonElement success)) {
            return;
        }

        if (success.ValueKind is not JsonValueKind.True and not JsonValueKind.False) {
            throw new InvalidOperationException("EventStore query success must be a boolean.");
        }

        if (!success.GetBoolean()) {
            throw new HttpRequestException(
                "EventStore query returned a semantic failure envelope.",
                inner: null,
                statusCode: System.Net.HttpStatusCode.OK);
        }
    }

    [SuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "EventStore adapter serializes query payload metadata through System.Text.Json web defaults.")]
#pragma warning disable HFC0001 // Legacy Filter is forwarded throughout 2.x until the documented v3.0.0 removal.
    private static JsonElement? SerializeQueryPayload(QueryRequest request) {
        var payload = new QueryPayload(
            request.Filter,
            request.Criteria.Skip,
            request.Criteria.Take,
            request.Criteria.ColumnFilters,
            request.Criteria.StatusFilters,
            request.Criteria.SearchQuery,
            request.Criteria.SortColumn,
            request.Criteria.SortDescending);
        return HasMeaningfulQueryPayload(payload)
            ? JsonSerializer.SerializeToElement(payload, EventStoreRequestContent.JsonOptions)
            : null;
    }

    private static bool HasMeaningfulQueryPayload(QueryPayload payload)
        => !string.IsNullOrWhiteSpace(payload.Filter)
            || payload.Skip.HasValue
            || payload.Take.HasValue
            || payload.ColumnFilters is { Count: > 0 }
            || payload.StatusFilters is { Count: > 0 }
            || !string.IsNullOrWhiteSpace(payload.SearchQuery)
            || !string.IsNullOrWhiteSpace(payload.SortColumn);
#pragma warning restore HFC0001

    private sealed record SubmitQueryRequest(
        string Tenant,
        string Domain,
        string AggregateId,
        string QueryType,
        string? ProjectionType,
        JsonElement? Payload,
        string? EntityId,
        string? ProjectionActorType);

    private sealed record QueryPayload(
        string? Filter,
        int? Skip,
        int? Take,
        IReadOnlyDictionary<string, string>? ColumnFilters,
        IReadOnlyList<string>? StatusFilters,
        string? SearchQuery,
        string? SortColumn,
        bool SortDescending);

}
