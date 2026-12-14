using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Reactive.Linq;
using System.Reactive.Subjects;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Badges;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.Badges;

/// <summary>
/// Default <see cref="IBadgeCountService"/> implementation (Story 3-5 D1 / D4 / D5 / D6 / D7 / D20).
/// Fans out an initial parallel fetch across
/// <see cref="IActionQueueProjectionCatalog.ActionQueueTypes"/> under a single 5-second umbrella
/// timeout, then bridges <see cref="IProjectionChangeNotifier"/> events into per-type re-fetches.
/// </summary>
/// <remarks>
/// <para>
/// <b>Lifetime:</b> Scoped — per-circuit in Blazor Server, per-user in WASM. A Singleton lifetime
/// would leak per-user <see cref="CountChanged"/> subscriptions across circuits and cause
/// <see cref="InvalidOperationException"/> from <c>StateHasChanged</c> calls into disposed render
/// trees (ADR-044).
/// </para>
/// <para>
/// <b>Ordering contract (D6):</b> <see cref="CountChanged"/> provides <i>last-writer-wins per
/// projection type</i>. Callers MUST NOT rely on causal ordering of emissions across different
/// types — when two notifications arrive for types A and B in rapid succession, the
/// <c>OnNext</c> ordering is whichever reader resolves first. Within a single type's update
/// history the last observed value is the most recent reader read (preserved by
/// <see cref="Interlocked.Exchange{T}(ref T, T)"/> + single-writer-per-type invariant).
/// Consumers that need a totally-ordered stream MUST compose their own sequencer on top.
/// </para>
/// <para>
/// <b>Producer/consumer isolation (D5):</b> <see cref="CountChanged"/> is exposed as
/// <see cref="IObservable{T}"/> via <c>_subject.AsObservable()</c>; external consumers cannot
/// downcast to <see cref="Subject{T}"/> and inject phantom <c>OnNext</c> events.
/// </para>
/// <para>
/// <b>Notifier subscription (D6):</b> <see cref="IProjectionChangeNotifier"/> is resolved via
/// nullable DI — when absent, initial fetch still runs and live deltas are silently unavailable
/// (a reasonable v1 state because Story 5-3 is the real producer).
/// </para>
/// </remarks>
public sealed class BadgeCountService : IBadgeCountService, IDisposable, IAsyncDisposable {
    private const int InitialFetchTimeoutSeconds = 5;

    /// <summary>
    /// Maximum number of distinct unresolvable projection type names tracked and logged per
    /// service lifetime to bound memory growth and prevent <c>HFC2113</c> log flooding.
    /// </summary>
    internal const int MaxUnresolvedTypes = 256;

    private readonly IActionQueueProjectionCatalog _catalog;
    private readonly IActionQueueCountReader _reader;
    private readonly IProjectionChangeNotifier? _notifier;
    private readonly IProjectionFallbackRefreshScheduler? _reconciliationScheduler;
    private readonly IUserContextAccessor? _userContextAccessor;
    private readonly IFrontComposerTenantContextAccessor? _tenantContextAccessor;
    private readonly ILogger<BadgeCountService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly Subject<BadgeCountChangedArgs> _subject = new();
    private readonly HashSet<string> _unresolvedTypes = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly CancellationToken _lifetimeToken;
    private readonly Lock _unresolvedSync = new();
    private readonly Lock _catalogLookupSync = new();
    private readonly ConcurrentDictionary<Type, IDisposable> _reconciliationRegistrations = new();

    private readonly object _initializeGate = new();
    private readonly Lock _notificationGate = new();
    private readonly object _scopeGate = new();

    private ImmutableDictionary<Type, int> _counts = ImmutableDictionary<Type, int>.Empty;
    private CatalogLookupSnapshot? _catalogLookup;
    private int _catalogLookupBuildCount;
    private TenantContextSnapshot? _scopeSnapshot;
    private int _notificationDepth;
    private bool _completionPending;
    private int _disposedFlag;
    private Task? _initializeTask;
    private TenantContextSnapshot? _initializeScope;
    private long _scopeGeneration;

    private bool IsDisposed => Volatile.Read(ref _disposedFlag) != 0;

    /// <summary>
    /// Initializes a new instance of the <see cref="BadgeCountService"/> class.
    /// </summary>
    /// <param name="catalog">The catalog of ActionQueue-hinted projection types.</param>
    /// <param name="reader">The per-type count reader.</param>
    /// <param name="serviceProvider">Service provider for optional <see cref="IProjectionChangeNotifier"/> resolution.</param>
    /// <param name="logger">Logger for HFC2112 / HFC2113 diagnostics.</param>
    /// <param name="timeProvider">Time provider — injected for deterministic timeout tests (D4).</param>
    public BadgeCountService(
        IActionQueueProjectionCatalog catalog,
        IActionQueueCountReader reader,
        IServiceProvider serviceProvider,
        ILogger<BadgeCountService> logger,
        TimeProvider timeProvider) {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _catalog = catalog;
        _reader = reader;
        _logger = logger;
        _timeProvider = timeProvider;
        _lifetimeToken = _lifetimeCts.Token;
        _notifier = serviceProvider.GetService<IProjectionChangeNotifier>();
        _reconciliationScheduler = serviceProvider.GetService<IProjectionFallbackRefreshScheduler>();
        _userContextAccessor = serviceProvider.GetService<IUserContextAccessor>();
        _tenantContextAccessor = serviceProvider.GetService<IFrontComposerTenantContextAccessor>();
        _notifier?.ProjectionChanged += OnProjectionChanged;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<Type, int> Counts => CurrentScope() is null ? ImmutableDictionary<Type, int>.Empty : _counts;

    /// <inheritdoc />
    public IObservable<BadgeCountChangedArgs> CountChanged => _subject.AsObservable();

    /// <inheritdoc />
    public int TotalActionableItems => CurrentScope() is null
        ? 0
        : (int)Math.Min(int.MaxValue, _counts.Values.Sum(static count => (long)count));

    /// <summary>
    /// Gets the current number of distinct unresolvable projection type names tracked by this
    /// instance.
    /// </summary>
    internal int UnresolvedTypeCount
    {
        get
        {
            lock (_unresolvedSync)
            {
                return _unresolvedTypes.Count;
            }
        }
    }

    /// <summary>
    /// Gets the number of times the cached catalog lookup set has been built for this instance.
    /// </summary>
    internal int CatalogLookupBuildCount
    {
        get
        {
            lock (_catalogLookupSync)
            {
                return _catalogLookupBuildCount;
            }
        }
    }

    internal void ResetScope() {
        lock (_initializeGate) {
            lock (_scopeGate) {
                _ = Interlocked.Exchange(ref _initializeTask, null);
                _initializeScope = null;
                _scopeSnapshot = null;
                _scopeGeneration++;
                _ = Interlocked.Exchange(ref _counts, ImmutableDictionary<Type, int>.Empty);
                foreach (IDisposable registration in _reconciliationRegistrations.Values) {
                    registration.Dispose();
                }

                _reconciliationRegistrations.Clear();
            }
        }
    }

    private TenantContextSnapshot? CurrentScope() {
        TenantContextSnapshot? current;
        try {
            current = _tenantContextAccessor is not null
                ? _tenantContextAccessor.TryGetContext(operationKind: "badge-count").Context
                : (_userContextAccessor is null ? null : FrontComposerTenantContextAccessor.Resolve(
                    _userContextAccessor, new FcShellOptions(), _logger, operationKind: "badge-count").Context);
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            current = null;
        }
        lock (_initializeGate) {
            lock (_scopeGate) {
                if (current is null) {
                    ResetScope();
                    return null;
                }

                if (_scopeSnapshot is not null
                    && (!string.Equals(_scopeSnapshot.TenantId, current.TenantId, StringComparison.Ordinal)
                        || !string.Equals(_scopeSnapshot.UserId, current.UserId, StringComparison.Ordinal))) {
                    ResetScope();
                }

                _scopeSnapshot = current;
                return current;
            }
        }
    }

    private bool IsCurrent(TenantContextSnapshot scope) {
        TenantContextSnapshot? current = CurrentScope();
        return current is not null && SameScope(current, scope);
    }

    private static bool SameScope(TenantContextSnapshot left, TenantContextSnapshot right)
        => string.Equals(left.TenantId, right.TenantId, StringComparison.Ordinal)
            && string.Equals(left.UserId, right.UserId, StringComparison.Ordinal);

    /// <summary>
    /// Fans out an initial parallel fetch across every catalog entry under a 5-second umbrella
    /// timeout. Per-type exceptions are caught and logged as <c>HFC2112</c>; the offending type is
    /// excluded from <see cref="Counts"/> and the remaining projections publish normally.
    /// </summary>
    /// <remarks>
    /// Single-flight (in-flight window only): <see cref="Hexalith.FrontComposer.Shell.State.CapabilityDiscovery.CapabilityDiscoveryEffects.HandleAppInitialized"/>
    /// and <c>HandleStorageReady</c> can both observe <c>HydrationState == Idle</c> and race into this
    /// method before either completes (D19 / ADR-049 guards only against a re-hydrate once seeded, not
    /// against this in-flight window). Concurrent callers while a fetch is running share the same
    /// underlying task instead of re-entering <see cref="RegisterReconciliationLane"/> for the same
    /// projection type, which would otherwise register two non-equivalent fallback lanes for an
    /// identical contract. Once the shared task completes, the guard resets so a later, independent
    /// call to <see cref="InitializeAsync"/> (e.g. a caller re-polling after a reconnect) still runs a
    /// fresh fetch rather than replaying the previous result forever.
    /// </remarks>
    /// <param name="cancellationToken">A token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return GetOrStartInitialization(cancellationToken);
        }
        finally
        {
            // A synchronous reader can have published under our outer initialization lock.
            TryCompleteAfterNotification();
        }
    }

    private Task GetOrStartInitialization(CancellationToken cancellationToken)
    {
        if (IsDisposed) {
            return Task.CompletedTask;
        }

        TenantContextSnapshot? scope = CurrentScope();
        if (scope is null) {
            return Task.CompletedTask;
        }

        lock (_initializeGate) {
            TenantContextSnapshot? verifiedScope = CurrentScope();
            if (verifiedScope is null || !SameScope(scope, verifiedScope)) {
                return Task.CompletedTask;
            }

            if (_initializeTask is { IsCompleted: false }
                && _initializeScope is not null
                && SameScope(_initializeScope, scope)) {
                return _initializeTask;
            }

            Task task = InitializeCoreAsync(scope, _scopeGeneration, cancellationToken);
            _initializeScope = scope;
            _initializeTask = task;
            return task;
        }
    }

    private async Task InitializeCoreAsync(TenantContextSnapshot scope, long scopeGeneration, CancellationToken cancellationToken) {
        using CancellationTokenSource timeoutCts = new(
            TimeSpan.FromSeconds(InitialFetchTimeoutSeconds),
            _timeProvider);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            _lifetimeToken,
            timeoutCts.Token);

        IReadOnlyList<Type> types;
        try {
            types = _catalog.ActionQueueTypes;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) {
            FrontComposerWarningLog.BadgeCatalogEnumerationFailed(
                _logger,
                FcDiagnosticIds.HFC2112_BadgeInitialFetchFault,
                ex);
            return;
        }

        if (types.Count == 0) {
            return;
        }

        var tasks = new Task[types.Count];
        for (int i = 0; i < types.Count; i++) {
            RegisterReconciliationLane(types[i], scope);
            tasks[i] = FetchOneAsync(types[i], scope, scopeGeneration, cts.Token);
        }

        try {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch (OperationCanceledException) {
            // Individual failures are already caught inside FetchOneAsync; a top-level cancellation
            // here means the 5-second umbrella timeout fired. Partial results remain in _counts.
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposedFlag, 1) != 0)
        {
            return;
        }

        _notifier?.ProjectionChanged -= OnProjectionChanged;

        try
        {
            await _lifetimeCts.CancelAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // Already disposed by a racing thread — ignore.
        }
        finally
        {
            DisposeResources();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposedFlag, 1) != 0)
        {
            return;
        }

        _notifier?.ProjectionChanged -= OnProjectionChanged;

        try
        {
            _lifetimeCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed by a racing thread — ignore.
        }
        finally
        {
            DisposeResources();
        }
    }

    private void DisposeResources()
    {
        try
        {
            _lifetimeCts.Dispose();
            foreach (IDisposable registration in _reconciliationRegistrations.Values)
            {
                registration.Dispose();
            }
        }
        finally
        {
            _reconciliationRegistrations.Clear();

            lock (_unresolvedSync)
            {
                _unresolvedTypes.Clear();
                _unresolvedTypes.TrimExcess();
            }

            lock (_catalogLookupSync)
            {
                Volatile.Write(ref _catalogLookup, null);
            }

            bool shouldComplete;
            lock (_notificationGate)
            {
                if (_notificationDepth != 0)
                {
                    // A subscriber can call Dispose inside OnNext. Let the last admitted
                    // notification finish without making teardown wait for a callback.
                    _completionPending = true;
                    shouldComplete = false;
                }
                else
                {
                    shouldComplete = true;
                }
            }

            if (shouldComplete)
            {
                CompleteNotifications();
            }
        }
    }

    private void CompleteNotifications()
    {
        try
        {
            _subject.OnCompleted();
        }
        finally
        {
            _subject.Dispose();
        }
    }

    private void TryCompleteAfterNotification()
    {
        if (!IsDisposed || Monitor.IsEntered(_initializeGate))
        {
            return;
        }

        lock (_notificationGate)
        {
            if (_notificationDepth != 0 || !_completionPending)
            {
                return;
            }

            _completionPending = false;
        }

        CompleteNotifications();
    }

    private async Task FetchOneAsync(Type projectionType, TenantContextSnapshot scope, long scopeGeneration, CancellationToken cancellationToken) {
        try {
            int count = await _reader.GetCountAsync(projectionType, cancellationToken).ConfigureAwait(false);
            if (IsDisposed || !IsCurrent(scope)) {
                return;
            }

            _ = UpdateCountAndDrainCompletion(projectionType, count, scope, scopeGeneration);
        }
        catch (OperationCanceledException) {
            // Expected on dispose or 5-second umbrella timeout; no log.
        }
        catch (Exception ex) {
            FrontComposerWarningLog.BadgeReaderFailed(
                _logger,
                FcDiagnosticIds.HFC2112_BadgeInitialFetchFault,
                projectionType,
                ex);
        }
    }

    private bool UpdateCountAndDrainCompletion(Type projectionType, int newCount, TenantContextSnapshot scope, long scopeGeneration)
    {
        try
        {
            return UpdateCount(projectionType, newCount, scope, scopeGeneration);
        }
        finally
        {
            TryCompleteAfterNotification();
        }
    }

    private bool UpdateCount(Type projectionType, int newCount, TenantContextSnapshot scope, long scopeGeneration)
    {
        lock (_initializeGate) {
            lock (_scopeGate) {
                if (scopeGeneration != _scopeGeneration || !IsCurrent(scope)) {
                    return false;
                }
                if (newCount < 0) {
                    // Reader contract implies non-negative counts; drop and log rather than publish
                    // negative values through CountChanged (would skew TotalActionableItems sums).
                    FrontComposerWarningLog.BadgeNegativeCount(
                        _logger,
                        FcDiagnosticIds.HFC2112_BadgeInitialFetchFault,
                        newCount,
                        projectionType);
                    return false;
                }

                ImmutableDictionary<Type, int> current = _counts;
                // Story 5-2 AC7 — suppress duplicate emissions when the value did not change.
                // 304 Not Modified responses (and 429 preserve-prior-count flows) MUST NOT emit
                // a CountChanged notification or trigger a badge animation.
                if (current.TryGetValue(projectionType, out int previous) && previous == newCount)
                {
                    return false;
                }

                return PublishCountChanged(projectionType, newCount, current.SetItem(projectionType, newCount));
            }
        }
    }

    private bool PublishCountChanged(Type projectionType, int newCount, ImmutableDictionary<Type, int> next)
    {
        lock (_notificationGate)
        {
            if (IsDisposed)
            {
                return false;
            }

            _ = Interlocked.Exchange(ref _counts, next);
            _notificationDepth++;
        }

        // The scope gate already orders count writes and emissions. Never hold the
        // notification gate over observer callbacks or take scope locks from it.
        try
        {
            _subject.OnNext(new BadgeCountChangedArgs(projectionType, newCount));
        }
        catch (ObjectDisposedException)
        {
            // Preserve tolerance for an observer whose own resources were disposed.
        }
        finally
        {
            lock (_notificationGate)
            {
                _notificationDepth--;
            }
        }

        return true;
    }

    private void RegisterReconciliationLane(Type projectionType, TenantContextSnapshot scope) {
        if (_reconciliationScheduler is null || !IsCurrent(scope)) {
            return;
        }

        if (string.IsNullOrWhiteSpace(projectionType.FullName)) {
            return;
        }

        _ = _reconciliationRegistrations.GetOrAdd(projectionType, type => _reconciliationScheduler.RegisterLane(
            new ProjectionFallbackLane(
                ViewKey: string.Concat("action-queue-count:", type.FullName),
                ProjectionType: type.FullName!,
                TenantId: scope.TenantId,
                Skip: 0,
                Take: 1,
                Filters: ImmutableDictionary<string, string>.Empty,
                SortColumn: null,
                SortDescending: false,
                SearchQuery: null,
                RefreshAsync: token => RefreshCountLaneAsync(type, token))));
    }

    private async ValueTask<ProjectionFallbackLaneRefreshOutcome> RefreshCountLaneAsync(Type projectionType, CancellationToken cancellationToken) {
        TenantContextSnapshot? scope = CurrentScope();
        if (scope is null) {
            return ProjectionFallbackLaneRefreshOutcome.Skipped;
        }
        long scopeGeneration = Volatile.Read(ref _scopeGeneration);
        int count = await _reader.GetCountAsync(projectionType, cancellationToken).ConfigureAwait(false);
        if (IsDisposed || !IsCurrent(scope)) {
            return ProjectionFallbackLaneRefreshOutcome.Skipped;
        }

        return UpdateCountAndDrainCompletion(projectionType, count, scope, scopeGeneration)
            ? ProjectionFallbackLaneRefreshOutcome.Changed
            : ProjectionFallbackLaneRefreshOutcome.NotModified;
    }

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "Trimming",
        "IL2057:Unrecognized value passed to the parameter 'typeName' of method 'System.Type.GetType'",
        Justification =
            "D7 / G24 — IProjectionChangeNotifier.ProjectionChanged delivers string type-names that "
            + "resolve via Type.GetType with throwOnError:false. Trim-enabled hosts MUST ship a "
            + "custom IProjectionChangeNotifier implementation that emits already-resolved types "
            + "(G24 v2 evolution) or accept that HFC2113 will log for trimmed types.")]
    private async void OnProjectionChanged(string projectionTypeName) {
        try {
            if (IsDisposed || string.IsNullOrWhiteSpace(projectionTypeName)) {
                return;
            }

            var resolved = Type.GetType(projectionTypeName, throwOnError: false, ignoreCase: false);
            if (resolved is null) {
                LogUnresolvedOnce(projectionTypeName);
                return;
            }

            if (!ContainsCatalogType(resolved)) {
                return;
            }

            TenantContextSnapshot? scope = CurrentScope();
            if (scope is null) {
                return;
            }
            long scopeGeneration = Volatile.Read(ref _scopeGeneration);
            int count = await _reader.GetCountAsync(resolved, _lifetimeToken).ConfigureAwait(false);
            if (IsDisposed || !IsCurrent(scope)) {
                return;
            }

            _ = UpdateCountAndDrainCompletion(resolved, count, scope, scopeGeneration);
        }
        catch (OperationCanceledException) {
            // Expected on dispose; no log.
        }
        catch (Exception ex) {
            FrontComposerWarningLog.BadgeNotifierFailed(
                _logger,
                FcDiagnosticIds.HFC2112_BadgeInitialFetchFault,
                projectionTypeName,
                ex);
        }
    }

    private void LogUnresolvedOnce(string projectionTypeName)
    {
        lock (_unresolvedSync)
        {
            if (IsDisposed || _unresolvedTypes.Count >= MaxUnresolvedTypes || !_unresolvedTypes.Add(projectionTypeName))
            {
                return;
            }

            FrontComposerDiagnosticLog.BadgeProjectionTypeUnresolved(
                _logger,
                FcDiagnosticIds.HFC2113_ProjectionTypeUnresolvable,
                projectionTypeName);
        }
    }

    private bool ContainsCatalogType(Type resolved)
    {
        try
        {
            IReadOnlyList<Type>? types = _catalog.ActionQueueTypes;
            if (types is null)
            {
                return false;
            }

            int count = types.Count;
            CatalogLookupSnapshot? cached = Volatile.Read(ref _catalogLookup);
            if (cached is not null
                && ReferenceEquals(cached.Source, types)
                && cached.SourceCount == count)
            {
                return cached.Lookup.Contains(resolved);
            }

            return GetOrBuildCatalogLookup(types, count).Contains(resolved);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Catalog enumeration failed — treat as "not in catalog" (silent no-op) rather than
            // logging HFC2112 repeatedly on every notifier event.
            return false;
        }
    }

    private FrozenSet<Type> GetOrBuildCatalogLookup(IReadOnlyList<Type> types, int count)
    {
        lock (_catalogLookupSync)
        {
            CatalogLookupSnapshot? cached = _catalogLookup;
            if (cached is not null
                && ReferenceEquals(cached.Source, types)
                && cached.SourceCount == count)
            {
                return cached.Lookup;
            }

            FrozenSet<Type> lookup = BuildCatalogLookup(types, count);
            _catalogLookupBuildCount++;
            if (!IsDisposed)
            {
                Volatile.Write(ref _catalogLookup, new CatalogLookupSnapshot(types, count, lookup));
            }

            return lookup;
        }
    }

    private static FrozenSet<Type> BuildCatalogLookup(IReadOnlyList<Type> types, int count)
    {
        if (count == 0)
        {
            return FrozenSet<Type>.Empty;
        }

        HashSet<Type> set = new(count);
        for (int i = 0; i < count; i++)
        {
            if (types[i] is { } item)
            {
                _ = set.Add(item);
            }
        }

        return set.Count == 0 ? FrozenSet<Type>.Empty : set.ToFrozenSet();
    }

    private sealed record CatalogLookupSnapshot(
        IReadOnlyList<Type> Source,
        int SourceCount,
        FrozenSet<Type> Lookup);
}
