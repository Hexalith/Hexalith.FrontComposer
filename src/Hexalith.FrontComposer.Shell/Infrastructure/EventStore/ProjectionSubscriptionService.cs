using System.Collections.Concurrent;
using System.Diagnostics;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.PendingCommands;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

/// <summary>
/// Default SignalR-backed projection subscription service.
/// </summary>
internal sealed class ProjectionSubscriptionService : IProjectionScopedSubscription, IAsyncDisposable {
    private static readonly TimeSpan GateWaitTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DisposalWaitTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ClosedRestartTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReconnectGateRetryTimeout = ClosedRestartTimeout;
    private static readonly TimeSpan RecoveryRetryDelay = TimeSpan.FromSeconds(1);

    private readonly IProjectionHubConnection _connection;
    private readonly IProjectionConnectionState _connectionState;
    private readonly IProjectionFallbackRefreshScheduler _refreshScheduler;
    private readonly IProjectionChangeNotifier _notifier;
    private readonly ILogger<ProjectionSubscriptionService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly Func<CancellationToken, ValueTask<string?>>? _configuredAccessTokenProvider;
    private readonly FrontComposerAccessTokenProvider? _frontComposerAccessTokenProvider;
    private readonly bool _requireAccessToken;
    private readonly AsyncLocal<ProjectionStartAccessToken?> _initialHandshakeAccessToken = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _connectionEpochSync = new();
    private readonly ConcurrentDictionary<GroupKey, GroupState> _activeGroups = new();
    private readonly IDisposable _projectionChangedRegistration;
    private readonly IDisposable _projectionChangedDetailRegistration;
    private readonly IDisposable _connectionStateRegistration;
    private readonly CancellationTokenSource _disposalCts = new();
    private readonly CancellationToken _disposalToken;
    private readonly ProjectionFallbackPollingDriver? _fallbackDriver;
    private readonly PendingCommandPollingDriver? _commandPollingDriver;
    private readonly IReconnectionReconciliationCoordinator? _reconciliationCoordinator;
    private readonly IPendingCommandPollingCoordinator? _pendingCommandPolling;
    private Func<CancellationToken, ValueTask<string?>>? _connectionAccessTokenProvider;
    /// <summary>P2-P19 — debounces concurrent live-nudge invocations so a burst of N nudges produces at most one in-flight `PollOnceAsync`.</summary>
    private int _pendingPollInFlight;
    private long _connectionEpoch;
    private int _closedRestartInFlight;
    private int _restartConnectedStateSuppression;
    private int _disposeStarted;

    private bool IsDisposed => Volatile.Read(ref _disposeStarted) != 0;

    /// <summary>Initializes projection subscriptions from the user context.</summary>
    public ProjectionSubscriptionService(
        IOptions<EventStoreOptions> options,
        IProjectionHubConnectionFactory connectionFactory,
        IProjectionConnectionState connectionState,
        IProjectionFallbackRefreshScheduler refreshScheduler,
        IProjectionChangeNotifier notifier,
        ILogger<ProjectionSubscriptionService> logger,
        ProjectionFallbackPollingDriver? fallbackDriver = null,
        IReconnectionReconciliationCoordinator? reconciliationCoordinator = null,
        IPendingCommandPollingCoordinator? pendingCommandPolling = null,
        IUserContextAccessor? userContextAccessor = null,
        IOptions<FcShellOptions>? shellOptions = null,
        PendingCommandPollingDriver? commandPollingDriver = null,
        FrontComposerAccessTokenProvider? frontComposerAccessTokenProvider = null,
        IOptionsMonitor<FcShellOptions>? shellOptionsMonitor = null,
        TimeProvider? timeProvider = null)
        : this(null, options, connectionFactory, connectionState, refreshScheduler, notifier, logger, fallbackDriver,
            reconciliationCoordinator, pendingCommandPolling, userContextAccessor, shellOptions, commandPollingDriver,
            frontComposerAccessTokenProvider, shellOptionsMonitor, timeProvider) {
    }

    public ProjectionSubscriptionService(
        IFrontComposerTenantContextAccessor? tenantContextAccessor,
        IOptions<EventStoreOptions> options,
        IProjectionHubConnectionFactory connectionFactory,
        IProjectionConnectionState connectionState,
        IProjectionFallbackRefreshScheduler refreshScheduler,
        IProjectionChangeNotifier notifier,
        ILogger<ProjectionSubscriptionService> logger,
        ProjectionFallbackPollingDriver? fallbackDriver = null,
        IReconnectionReconciliationCoordinator? reconciliationCoordinator = null,
        IPendingCommandPollingCoordinator? pendingCommandPolling = null,
        IUserContextAccessor? userContextAccessor = null,
        IOptions<FcShellOptions>? shellOptions = null,
        PendingCommandPollingDriver? commandPollingDriver = null,
        FrontComposerAccessTokenProvider? frontComposerAccessTokenProvider = null,
        IOptionsMonitor<FcShellOptions>? shellOptionsMonitor = null,
        TimeProvider? timeProvider = null) {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(connectionState);
        ArgumentNullException.ThrowIfNull(refreshScheduler);
        ArgumentNullException.ThrowIfNull(notifier);

        // Callbacks already dispatched by the hub can finish after we dispose the source.
        _disposalToken = _disposalCts.Token;
        _connectionState = connectionState;
        _refreshScheduler = refreshScheduler;
        _notifier = notifier;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _fallbackDriver = fallbackDriver;
        _commandPollingDriver = commandPollingDriver;
        _reconciliationCoordinator = reconciliationCoordinator;
        _pendingCommandPolling = pendingCommandPolling;
        _frontComposerAccessTokenProvider = frontComposerAccessTokenProvider;
        _shellOptions = shellOptions;
        _shellOptionsMonitor = shellOptionsMonitor;
        _tenantContextAccessor = tenantContextAccessor ?? (userContextAccessor is null
            ? null
            : new FrontComposerTenantContextAccessor(userContextAccessor, CurrentShellOptions, logger, _timeProvider));
        EventStoreOptions current = options.Value;
        _requireAccessToken = current.RequireAccessToken;
        _configuredAccessTokenProvider = current.AccessTokenProvider;
        Uri hubUri = BuildHubUri(current.BaseAddress ?? throw new InvalidOperationException("EventStore BaseAddress is required."), current.ProjectionChangesHubPath);
        _connection = connectionFactory.Create(
            hubUri,
            _configuredAccessTokenProvider is null ? null : GetConnectionAccessTokenAsync);
        _projectionChangedRegistration = _connection.OnProjectionChanged(OnProjectionChangedAsync);
        _projectionChangedDetailRegistration = _connection.OnProjectionChangedDetail(OnProjectionChangedDetailAsync);
        _connectionStateRegistration = _connection.OnConnectionStateChanged(OnConnectionStateChangedAsync);
        // DN1 — wire the bounded fallback polling driver. The driver subscribes to connection
        // state and only runs while disconnected; injection is optional so test harnesses without
        // a driver still construct cleanly.
        _fallbackDriver?.Start();
        _commandPollingDriver?.Start();
    }

    private readonly IFrontComposerTenantContextAccessor? _tenantContextAccessor;
    private readonly IOptions<FcShellOptions>? _shellOptions;
    private readonly IOptionsMonitor<FcShellOptions>? _shellOptionsMonitor;

    public Task SubscribeAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default)
        => SubscribeAsync(projectionType, tenantId, scope: null, cancellationToken);

    internal void BlockStaleGroups() {
        if (IsDisposed) {
            return;
        }

        foreach (KeyValuePair<GroupKey, GroupState> group in _activeGroups) {
            if (group.Value.Health == GroupHealth.Pending) {
                continue;
            }
            _ = IsGroupContextCurrent(group.Key, group.Value, "projection-scope-change", promoteActive: false);
        }
    }

    internal bool HasBlockedGroup(string projectionType, string tenantId)
        => _activeGroups.Any(group => string.Equals(group.Key.ProjectionType, projectionType, StringComparison.Ordinal)
            && string.Equals(group.Key.TenantId, tenantId, StringComparison.Ordinal)
            && group.Value.Health == GroupHealth.Blocked);

    internal async Task BlockStaleGroupsAsync() {
        if (IsDisposed) {
            return;
        }

        BlockStaleGroups();
        await _gate.WaitAsync().ConfigureAwait(false);
        try {
            if (IsDisposed) {
                return;
            }

            foreach (KeyValuePair<GroupKey, GroupState> group in _activeGroups) {
                bool wasPending = group.Value.Health == GroupHealth.Pending;
                if (IsGroupContextCurrent(group.Key, group.Value, "projection-scope-change", promoteActive: false)) {
                    continue;
                }

                if (wasPending) {
                    _ = _activeGroups.TryRemove(group.Key, out _);
                    continue;
                }

                try {
                    await _connection.LeaveGroupAsync(group.Key.ProjectionType, group.Key.TenantId, group.Key.Scope, _disposalToken).ConfigureAwait(false);
                    _ = _activeGroups.TryRemove(group.Key, out _);
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    // The Blocked entry remains in memory so neither nudge nor detail can forward.
                    FrontComposerHotPathLog.ProjectionChangeSubscriberFailed(_logger, ex.GetType().Name);
                }
            }
        }
        finally {
            _ = _gate.Release();
        }
    }

    public async Task SubscribeAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken = default) {
        ThrowIfDisposed();
        TenantContextSnapshot? context = ResolveTenantContext(tenantId, "projection-subscribe");
        GroupKey key = ValidateGroup(projectionType, context?.TenantId ?? tenantId, scope);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        bool added = false;
        try {
            ThrowIfDisposed();
            EnsureCapturedContextCurrent(context, "projection-subscribe");
            if (_activeGroups.TryGetValue(key, out GroupState existing)) {
                if (existing.Health != GroupHealth.Pending) {
                    return;
                }

                // Retained while SignalR owned a transition but never joined on the wire. If that
                // reconnect never landed (it exhausted to Closed with no restart path), returning
                // here would report success for a group nothing will ever join, and every later
                // subscribe would short-circuit the same way. Fall through and retry the join.
            }
            else {
                added = _activeGroups.TryAdd(key, new GroupState(GroupHealth.Pending, context, new object()));
            }

            ProjectionHubConnectionPhase phase = _connection.Phase;
            if (phase is ProjectionHubConnectionPhase.Reconnecting
                or ProjectionHubConnectionPhase.Connecting) {
                // SignalR owns this transition. Retain the pending group so the next reconnect
                // epoch joins it, but never issue an illegal second StartAsync.
                return;
            }

            if (phase is ProjectionHubConnectionPhase.Disconnected) {
                try {
                    string? preflightAccessToken = await PrepareConnectionAccessTokenAsync(cancellationToken).ConfigureAwait(false);
                    ThrowIfDisposed();
                    await StartInitialConnectionAsync(preflightAccessToken, cancellationToken).ConfigureAwait(false);
                }
                catch {
                    if (!IsDisposed) {
                        _connectionState.Apply(new ProjectionConnectionTransition(
                            ProjectionConnectionStatus.Disconnected,
                            FailureCategory: "InitialStartFailed"));
                    }

                    throw;
                }
            }

            ThrowIfDisposed();
            EnsureCapturedContextCurrent(context, "projection-subscribe-join");
            await _connection.JoinGroupAsync(key.ProjectionType, key.TenantId, key.Scope, cancellationToken).ConfigureAwait(false);
            ThrowIfDisposed();
            if (_activeGroups.TryGetValue(key, out GroupState pending)) {
                GroupHealth health = _connection.Phase is ProjectionHubConnectionPhase.Connected
                    ? GroupHealth.Active
                    : GroupHealth.Pending;
                _ = _activeGroups.TryUpdate(key, pending with { Health = health }, pending);
            }
        }
        catch {
            if (added) {
                _ = _activeGroups.TryRemove(key, out _);
            }

            throw;
        }
        finally {
            _ = _gate.Release();
        }
    }

    public Task UnsubscribeAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default)
        => UnsubscribeAsync(projectionType, tenantId, scope: null, cancellationToken);

    public async Task UnsubscribeAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken = default) {
        // P2 — unsubscribe must be non-throwing on missing/stale tenant context. Sign-out
        // makes TenantId null on the accessor, and the previous code threw TenantContextException,
        // leaving the group permanently in _activeGroups (no LeaveGroupAsync, no removal). A
        // subsequent re-sign-in short-circuited at `_activeGroups.ContainsKey(key) → return`,
        // silently keeping a stale subscription.
        GroupKey key = ValidateGroup(projectionType, tenantId, scope);
        if (IsDisposed) {
            return;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try {
            if (!_activeGroups.TryGetValue(key, out GroupState existing) || IsDisposed) {
                return;
            }

            // A group retained while SignalR owned a transition was never joined on the wire, so
            // LeaveGroup would throw on the inactive connection and — by the retry rule below —
            // strand the key in _activeGroups, making every later subscribe short-circuit.
            if (existing.Health == GroupHealth.Pending) {
                _ = _activeGroups.TryRemove(key, out _);
                return;
            }

            // Transport leave failures propagate to callers (a throw-on-leave fixture pins this);
            // on failure the group intentionally stays in _activeGroups so a retry can leave again.
            await _connection.LeaveGroupAsync(key.ProjectionType, key.TenantId, key.Scope, cancellationToken).ConfigureAwait(false);
            _ = _activeGroups.TryRemove(key, out _);
        }
        finally {
            _ = _gate.Release();
        }
    }

    public async ValueTask DisposeAsync() {
        if (Interlocked.Exchange(ref _disposeStarted, 1) != 0) {
            return;
        }

        // Cancel background work without letting cancellation callbacks delay the gate wait.
        Task cancellation = CancelLifetimeAsync();
        if (await _gate.WaitAsync(GateWaitTimeout).ConfigureAwait(false)) {
            await DisposeResourcesAsync(gateAcquired: true, cancellation).ConfigureAwait(false);
            return;
        }

        // Keep the caller's wait bounded. Dispose registrations and drivers on the deferred
        // path and wait for the gate before clearing groups or stopping the transport.
        _ = Task.Run(() => DisposeResourcesAsync(gateAcquired: false, cancellation));
        FrontComposerHotPathLog.ProjectionSubscriptionGateTimeout(_logger, "Timeout");
    }

    private async Task CancelLifetimeAsync()
    {
        try
        {
            await _disposalCts.CancelAsync().ConfigureAwait(false);
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
        {
            FrontComposerHotPathLog.ProjectionSubscriptionDisposalFailed(_logger, ex.GetType().Name);
        }
    }

    private async Task DisposeResourcesAsync(bool gateAcquired, Task cancellation)
    {
        try
        {
            _projectionChangedRegistration.Dispose();
            _projectionChangedDetailRegistration.Dispose();
            _connectionStateRegistration.Dispose();
            if (_fallbackDriver is not null)
            {
                await DisposeBoundedAsync(
                    static driver => driver.DisposeAsync(),
                    _fallbackDriver,
                    nameof(ProjectionFallbackPollingDriver)).ConfigureAwait(false);
            }

            if (_commandPollingDriver is not null)
            {
                await DisposeBoundedAsync(
                    static driver => driver.DisposeAsync(),
                    _commandPollingDriver,
                    nameof(PendingCommandPollingDriver)).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
        {
            FrontComposerHotPathLog.ProjectionSubscriptionDisposalFailed(_logger, ex.GetType().Name);
        }
        finally
        {
            await DisposeConnectionAsync(gateAcquired, cancellation).ConfigureAwait(false);
        }
    }

    private async Task DisposeConnectionAsync(bool gateAcquired, Task cancellation)
    {
        if (!gateAcquired)
        {
            await _gate.WaitAsync().ConfigureAwait(false);
        }

        try
        {
            _activeGroups.Clear();
            await RunBoundedDisposalOperationAsync(
                nameof(IProjectionHubConnection.StopAsync),
                token => _connection.StopAsync(token)).ConfigureAwait(false);
            await DisposeBoundedAsync(
                static connection => connection.DisposeAsync(),
                _connection,
                nameof(IProjectionHubConnection)).ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
            _ = DisposeCancellationSourceAsync(cancellation);
        }
    }

    private async Task DisposeCancellationSourceAsync(Task cancellation)
    {
        try
        {
            await cancellation.ConfigureAwait(false);
        }
        finally
        {
            _disposalCts.Dispose();
        }
    }

    private async Task OnProjectionChangedAsync(string projectionType, string tenantId) {
        if (IsDisposed) {
            return;
        }

        GroupKey key;
        try {
            key = ValidateGroup(projectionType, tenantId);
        }
        catch (ArgumentException) {
            return;
        }

        // DN2 — only Active groups receive nudge refresh. Degraded groups (failed rejoin)
        // wait for the next reconnect cycle to attempt recovery.
        // P3 — Blocked groups may recover on a subsequent nudge if the authenticated context
        // now matches the captured snapshot (e.g., after a logout+relogin to the same identity
        // without a connection drop). IsGroupContextCurrent transitions Blocked→Active when
        // the validation succeeds.
        if (_activeGroups.TryGetValue(key, out GroupState state)
            && (state.Health == GroupHealth.Active || state.Health == GroupHealth.Blocked)) {
            if (!IsGroupContextCurrent(key, state, "projection-nudge")) {
                return;
            }

            // F03 — use the receive-seam span name so it does not double-count under the
            // `frontcomposer.projection.nudge` operation alongside the scheduler's per-refresh
            // span. Operators see "received" and "refreshed" as distinct measurements.
            using Activity? activity = FrontComposerTelemetry.StartProjectionNudgeReceived(
                key.ProjectionType,
                FrontComposerTelemetry.TenantMarker(key.TenantId));
            try {
                if (!IsActiveRegistration(key, state)) {
                    return;
                }

                if (_notifier is IProjectionChangeNotifierWithTenant tenantAware) {
                    tenantAware.NotifyChanged(key.ProjectionType, key.TenantId);
                }
                else {
                    _notifier.NotifyChanged(key.ProjectionType);
                }

                if (!IsActiveRegistration(key, state)) {
                    return;
                }

                // P11 — link nudge refresh to the service's disposal CTS so disposal cancels
                // an in-flight refresh promptly.
                _ = await _refreshScheduler.TriggerNudgeRefreshAsync(
                    key.ProjectionType,
                    key.TenantId,
                    _disposalToken).ConfigureAwait(false);

                // Story 5-5 DN1 — feed pending-command resolution from the live nudge path so
                // commands resolve through the SAME shared resolver/state path that the polling
                // and reconnect paths use. PollOnceAsync is bounded by FcShellOptions caps and
                // returns quickly when there are no pending commands.
                // P2-P19 — coalesce bursty live nudges. Each nudge would otherwise trigger its
                // own PollOnceAsync; with default budget=25 and 50 concurrent nudges this fans
                // out to ~1,250 status queries. The in-flight flag swallows concurrent invocations
                // so a burst produces at most one running poll.
                if (_pendingCommandPolling is not null && IsActiveRegistration(key, state)
                    && Interlocked.CompareExchange(ref _pendingPollInFlight, 1, 0) == 0) {
                    try {
                        _ = await _pendingCommandPolling.PollOnceAsync(_disposalToken).ConfigureAwait(false);
                    }
                    finally {
                        _ = Interlocked.Exchange(ref _pendingPollInFlight, 0);
                    }
                }
                FrontComposerTelemetry.SetOutcome(activity, "handled");
            }
            catch (OperationCanceledException) when (_disposalToken.IsCancellationRequested) {
                // Expected on disposal; swallow.
                FrontComposerTelemetry.SetOutcome(activity, "canceled");
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                // A buggy subscriber must not kill the SignalR callback dispatcher.
                FrontComposerTelemetry.SetFailure(activity, ex.GetType().Name);
                FrontComposerHotPathLog.ProjectionChangeSubscriberFailed(
                    _logger,
                    ex.GetType().Name);
            }
        }
    }

    private async Task OnProjectionChangedDetailAsync(ProjectionChangedDetail detail) {
        if (IsDisposed || detail is null) {
            return;
        }

        // Validate the routing shape defensively; ignore malformed messages. The SignalR server
        // only delivers detail messages to groups this client actually joined, so the payload is
        // surfaced opaquely — FrontComposer adds no AI/domain interpretation (it does NOT trigger
        // the scheduler refresh or pending-command poll; the detail subscriber owns that decision).
        GroupKey key;
        try {
            key = ValidateGroup(detail.ProjectionType, detail.TenantId, detail.GroupScope);
        }
        catch (ArgumentException) {
            return;
        }

        if (_notifier is not IProjectionChangeDetailNotifier detailNotifier) {
            return;
        }

        if (!_activeGroups.TryGetValue(key, out GroupState state)
            || state.Health != GroupHealth.Active
            || !IsGroupContextCurrent(key, state, "projection-detail")) {
            return;
        }

        using Activity? activity = FrontComposerTelemetry.StartProjectionNudgeReceived(
            detail.ProjectionType,
            FrontComposerTelemetry.TenantMarker(detail.TenantId));
        try {
            if (!IsActiveRegistration(key, state)) {
                return;
            }

            await detailNotifier.NotifyDetailAsync(detail, _disposalToken).ConfigureAwait(false);
            FrontComposerTelemetry.SetOutcome(activity, "handled");
        }
        catch (OperationCanceledException) when (_disposalToken.IsCancellationRequested) {
            FrontComposerTelemetry.SetOutcome(activity, "canceled");
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // A buggy detail subscriber must not kill the SignalR callback dispatcher.
            FrontComposerTelemetry.SetFailure(activity, ex.GetType().Name);
            FrontComposerHotPathLog.ProjectionChangeDetailSubscriberFailed(
                _logger,
                ex.GetType().Name);
        }
    }

    private Task OnConnectionStateChangedAsync(ProjectionHubConnectionStateChanged change)
    {
        long epoch;
        lock (_connectionEpochSync)
        {
            if (IsDisposed
                || (change.State == ProjectionHubConnectionState.Connected
                    && Interlocked.CompareExchange(ref _restartConnectedStateSuppression, 0, 1) == 1))
            {
                return Task.CompletedTask;
            }

            epoch = Interlocked.Increment(ref _connectionEpoch);
            switch (change.State)
            {
                case ProjectionHubConnectionState.Connected:
                    _connectionState.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Connected));
                    break;

                case ProjectionHubConnectionState.Reconnecting:
                    _connectionState.Apply(new ProjectionConnectionTransition(
                        ProjectionConnectionStatus.Reconnecting,
                        FailureCategory: change.Exception?.GetType().Name ?? "Reconnecting",
                        ReconnectAttempt: 1));
                    break;

                case ProjectionHubConnectionState.Closed:
                    // Preserve the sticky InitialStartFailed category and let closed recovery proceed.
                    ProjectionConnectionSnapshot currentSnapshot = _connectionState.Current;
                    if (currentSnapshot.Status is not ProjectionConnectionStatus.Disconnected
                        || string.IsNullOrEmpty(currentSnapshot.LastFailureCategory))
                    {
                        _connectionState.Apply(new ProjectionConnectionTransition(
                            ProjectionConnectionStatus.Disconnected,
                            FailureCategory: change.Exception?.GetType().Name ?? "Closed"));
                    }

                    break;
            }
        }

        return change.State switch
        {
            ProjectionHubConnectionState.Reconnected => HandleReconnectedEpochAsync(epoch),
            ProjectionHubConnectionState.Closed => RestartClosedConnectionAsync(),
            _ => Task.CompletedTask,
        };
    }

    private async Task HandleReconnectedEpochAsync(long epoch)
    {
        using CancellationTokenSource timeout = new(ReconnectGateRetryTimeout, _timeProvider);
        using CancellationTokenSource gateWait = CancellationTokenSource.CreateLinkedTokenSource(_disposalToken, timeout.Token);
        CancellationToken waitToken = gateWait.Token;

        try
        {
            while (CanRejoinEpoch(epoch))
            {
                if (await _gate.WaitAsync(GateWaitTimeout, waitToken).ConfigureAwait(false))
                {
                    bool rejoined;
                    try
                    {
                        // The retry budget bounds admission only. An acquired join retains its disposal lifetime.
                        rejoined = !waitToken.IsCancellationRequested && CanRejoinEpoch(epoch)
                            && await RejoinActiveGroupsCoreAsync(_disposalToken, epoch).ConfigureAwait(false);
                    }
                    finally
                    {
                        _ = _gate.Release();
                    }

                    if (rejoined)
                    {
                        await CompleteReconnectedEpochAsync(_disposalToken, epoch).ConfigureAwait(false);
                    }
                    else
                    {
                        _ = ReportSkippedRejoin(epoch);
                    }

                    return;
                }

                if (!ReportSkippedRejoin(epoch))
                {
                    return;
                }

                FrontComposerHotPathLog.ProjectionReconnectRejoinGateUnavailable(_logger, "Timeout");
                await Task.Delay(RecoveryRetryDelay, _timeProvider, waitToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (waitToken.IsCancellationRequested)
        {
            _ = ReportSkippedRejoin(epoch);
        }
    }

    private bool CanRejoinEpoch(long epoch)
        => !IsDisposed && Volatile.Read(ref _connectionEpoch) == epoch && _connection.IsConnected;

    private bool IsRejoinSuperseded(long? epoch)
        => epoch is long rejoinedEpoch && !CanRejoinEpoch(rejoinedEpoch);

    private bool ReportSkippedRejoin(long epoch)
    {
        // A newer hub event can arrive while the old reconnect waits on the operation gate.
        lock (_connectionEpochSync)
        {
            if (!CanRejoinEpoch(epoch))
            {
                return false;
            }

            _connectionState.Apply(new ProjectionConnectionTransition(
                ProjectionConnectionStatus.Disconnected,
                FailureCategory: "RejoinSkipped"));
            return true;
        }
    }

    private async Task CompleteReconnectedEpochAsync(CancellationToken cancellationToken, long? epoch = null) {
        ReconnectionReconciliationCoordinator? builtInCoordinator = _reconciliationCoordinator as ReconnectionReconciliationCoordinator;
        long connectionEpoch;
        lock (_connectionEpochSync)
        {
            // Rejoin releases the operation gate before publication and reconciliation.
            if (IsDisposed || IsRejoinSuperseded(epoch))
            {
                return;
            }

            _refreshScheduler.SetReconciliationGroupHealth(SnapshotGroupHealth());
            // Per-group degradation surfaces through group health and per-lane reconciliation.
            _connectionState.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Connected));
            if (IsRejoinSuperseded(epoch))
            {
                return;
            }

            connectionEpoch = builtInCoordinator is not null ? _connectionState.Current.Epoch : default;
        }

        // P7 — re-check disposal/cancellation between rejoin completion and reconcile.
        if (_reconciliationCoordinator is null) {
            // P8 — log once when DI did not provide the coordinator so a regression is
            // visible instead of silently no-op'ing reconciliation.
            FrontComposerHotPathLog.ReconciliationCoordinatorMissing(_logger);
            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested || IsRejoinSuperseded(epoch)) {
            return;
        }

        try {
            // P6 — wrap the coordinator call so a buggy reconciliation cannot escape into
            // the SignalR hub state-changed dispatcher (which would terminate the callback
            // chain and prevent further state transitions from propagating).
            _ = await (builtInCoordinator is not null
                ? builtInCoordinator.ReconcileAsync(connectionEpoch, cancellationToken)
                : _reconciliationCoordinator.ReconcileAsync(cancellationToken)).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            // Expected on disposal.
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            FrontComposerHotPathLog.ReconnectionReconciliationCallbackFailed(
                _logger,
                ex.GetType().Name);
        }
    }

    private async Task RestartClosedConnectionAsync() {
        if (!CanRestartClosedConnection()) {
            return;
        }

        if (Interlocked.CompareExchange(ref _closedRestartInFlight, 1, 0) != 0) {
            return;
        }

        try {
            while (CanRestartClosedConnection()) {
                using CancellationTokenSource timeoutCts = new(ClosedRestartTimeout, _timeProvider);
                using CancellationTokenSource restartCts = CancellationTokenSource.CreateLinkedTokenSource(
                    _disposalToken,
                    timeoutCts.Token);
                CancellationToken token = restartCts.Token;

                bool gateAcquired = await _gate.WaitAsync(GateWaitTimeout, token).ConfigureAwait(false);
                if (!gateAcquired) {
                    FrontComposerHotPathLog.HubClosedRestartGateUnavailable(
                        _logger,
                        "Timeout");
                    await DelayClosedRestartRetryAsync(token).ConfigureAwait(false);
                    continue;
                }

                bool shouldRetry = false;
                bool completeEpoch = false;
                try {
                    if (!CanRestartClosedConnection()) {
                        return;
                    }

                    _ = await PrepareConnectionAccessTokenAsync(token).ConfigureAwait(false);

                    // Phase, not IsConnected: IsConnected is also false while SignalR owns an
                    // automatic reconnect, and starting then is the illegal second StartAsync.
                    if (_connection.Phase is ProjectionHubConnectionPhase.Disconnected) {
                        _ = Interlocked.Exchange(ref _restartConnectedStateSuppression, 1);
                        try {
                            await _connection.StartAsync(token).ConfigureAwait(false);
                        }
                        catch {
                            _ = Interlocked.Exchange(ref _restartConnectedStateSuppression, 0);
                            throw;
                        }

                        _ = Interlocked.Exchange(ref _restartConnectedStateSuppression, 0);
                    }

                    if (await RejoinActiveGroupsCoreAsync(token).ConfigureAwait(false)) {
                        // H-F4 — run the reconcile epoch only after releasing the gate so a
                        // closed-restart recovery does not block concurrent Subscribe/Unsubscribe
                        // for the reconcile duration (mirrors the Reconnected path).
                        completeEpoch = true;
                    }
                    else {
                        _connectionState.Apply(new ProjectionConnectionTransition(
                            ProjectionConnectionStatus.Disconnected,
                            FailureCategory: "RejoinSkipped"));
                        shouldRetry = true;
                    }
                }
                catch (OperationCanceledException) when (_disposalToken.IsCancellationRequested) {
                    throw;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) {
                    // H-F1 — a single restart attempt hit the per-attempt timeout (not disposal);
                    // keep retrying instead of abandoning the unbounded restart loop, otherwise a
                    // slow server permanently disables realtime recovery.
                    _connectionState.Apply(new ProjectionConnectionTransition(
                        ProjectionConnectionStatus.Disconnected,
                        FailureCategory: "RestartTimeout"));
                    FrontComposerHotPathLog.HubClosedRestartTimedOut(
                        _logger,
                        "Timeout");
                    shouldRetry = true;
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    _connectionState.Apply(new ProjectionConnectionTransition(
                        ProjectionConnectionStatus.Disconnected,
                        FailureCategory: "RestartFailed"));
                    FrontComposerHotPathLog.HubClosedRestartFailed(
                        _logger,
                        ex.GetType().Name);
                    shouldRetry = true;
                }
                finally {
                    _ = _gate.Release();
                }

                if (completeEpoch) {
                    await CompleteReconnectedEpochAsync(token).ConfigureAwait(false);
                    return;
                }

                // H-F1 — after a per-attempt timeout the 10s wait already provided backoff and
                // `token` is cancelled, so skip the extra retry delay and loop again immediately.
                if (shouldRetry && !token.IsCancellationRequested) {
                    await DelayClosedRestartRetryAsync(token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException ex) when (_disposalToken.IsCancellationRequested) {
            FrontComposerHotPathLog.HubClosedRestartCanceledDuringDisposal(
                _logger,
                ex.GetType().Name);
        }
        catch (OperationCanceledException ex) {
            _connectionState.Apply(new ProjectionConnectionTransition(
                ProjectionConnectionStatus.Disconnected,
                FailureCategory: "RestartCanceled"));
            FrontComposerHotPathLog.HubClosedRestartTimedOutOrCanceled(
                _logger,
                ex.GetType().Name);
        }
        catch (ObjectDisposedException ex) {
            // Teardown can dispose a dependency encountered by a callback already in flight.
            // Keep that disposal race inside the restart handler.
            FrontComposerHotPathLog.HubClosedRestartDisposedSource(
                _logger,
                ex.GetType().Name);
        }
        finally {
            _ = Interlocked.Exchange(ref _closedRestartInFlight, 0);
        }
    }

    private bool CanRestartClosedConnection()
        => !IsDisposed
            && _fallbackDriver is not null
            && CurrentShellOptions().ProjectionFallbackPollingIntervalSeconds > 0
            && !_activeGroups.IsEmpty;

    private async Task<bool> RejoinActiveGroupsCoreAsync(CancellationToken cancellationToken, long? epoch = null) {
        if (IsDisposed) {
            return false;
        }

        foreach (GroupKey key in _activeGroups.Keys.OrderBy(static key => key.ProjectionType, StringComparer.Ordinal)) {
                if (cancellationToken.IsCancellationRequested) {
                    return false;
                }

                // P13 — re-check connection per-Join so a mid-loop disconnect stops the sweep
                // instead of flooding logs with RejoinFailed for every remaining group.
                if (epoch is long rejoinedEpoch ? !CanRejoinEpoch(rejoinedEpoch) : !_connection.IsConnected) {
                    return false;
                }

                using Activity? activity = FrontComposerTelemetry.StartProjectionRejoin(
                    key.ProjectionType,
                    FrontComposerTelemetry.TenantMarker(key.TenantId));
                try {
                    if (!_activeGroups.TryGetValue(key, out GroupState state)) {
                        // P4 — group was concurrently unsubscribed; skip without writing a
                        // fabricated entry back. The previous code wrote `state with {...}`
                        // using `default(GroupState)`, creating a Blocked entry with null
                        // TenantContext for a key the caller already removed.
                        continue;
                    }

                    if (!IsGroupContextCurrent(key, state, "projection-rejoin")) {
                        // P3 — Blocked groups *can* recover. IsGroupContextCurrent already wrote
                        // the Blocked state with a TryUpdate guard; we just skip the rejoin.
                        // The Active vs Blocked transition here is owned by IsGroupContextCurrent.
                        continue;
                    }

                    await _connection.JoinGroupAsync(key.ProjectionType, key.TenantId, key.Scope, cancellationToken).ConfigureAwait(false);
                    if (IsRejoinSuperseded(epoch))
                    {
                        return false;
                    }

                    // P3/P4 — TryUpdate so a concurrent unsubscribe/reconnect does not
                    // resurrect a removed key. If the entry is gone, the rejoin is moot.
                    _ = _activeGroups.TryUpdate(key, state with { Health = GroupHealth.Active }, state);
                    FrontComposerTelemetry.SetOutcome(activity, "active");
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                    return false;
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    if (IsRejoinSuperseded(epoch))
                    {
                        return false;
                    }

                    // DN2 — mark degraded; nudges skip until the next successful rejoin.
                    // P4 — TryUpdate so a concurrent unsubscribe doesn't resurrect a removed key.
                    if (_activeGroups.TryGetValue(key, out GroupState current)) {
                        _ = _activeGroups.TryUpdate(key, current with { Health = GroupHealth.Degraded }, current);
                    }
                    // P5 — exception type only. Raw exception messages can carry group/tenant
                    // arguments embedded in stack frames or framework-formatted text.
                    FrontComposerTelemetry.SetFailure(activity, ex.GetType().Name);
                    FrontComposerLog.ProjectionRejoinFailed(_logger, key.ProjectionType, ex.GetType().Name);
                }
            }

        return true;
    }

    private Dictionary<ProjectionFallbackGroupKey, bool> SnapshotGroupHealth() {
        Dictionary<ProjectionFallbackGroupKey, bool> snapshot = [];
        foreach (KeyValuePair<GroupKey, GroupState> group in _activeGroups) {
            snapshot[new ProjectionFallbackGroupKey(group.Key.ProjectionType, group.Key.TenantId)] = group.Value.Health == GroupHealth.Active;
        }

        return snapshot;
    }

    private void ThrowIfDisposed()
    {
        if (IsDisposed)
        {
            ThrowDisposed();
        }

        static void ThrowDisposed() => throw new ObjectDisposedException(nameof(ProjectionSubscriptionService));
    }

    private async ValueTask<string?> PrepareConnectionAccessTokenAsync(CancellationToken cancellationToken) {
        if (_configuredAccessTokenProvider is null) {
            if (_requireAccessToken) {
                throw new InvalidOperationException("EventStore access token provider is required.");
            }

            return null;
        }

        await EnsureConnectionAccessTokenProviderCapturedAsync(cancellationToken).ConfigureAwait(false);

        return _requireAccessToken
            ? await FetchConnectionAccessTokenAsync(cancellationToken).ConfigureAwait(false)
            : null;
    }

    private async Task StartInitialConnectionAsync(string? preflightAccessToken, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        if (preflightAccessToken is null) {
            await _connection.StartAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        // Only the first provider callback in this start's execution context can consume the
        // preflight token. Closing the handoff also covers any child context that outlives StartAsync.
        ProjectionStartAccessToken handoff = new(preflightAccessToken, cancellationToken);
        _initialHandshakeAccessToken.Value = handoff;
        try {
            await _connection.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        finally {
            handoff.Clear();
            _initialHandshakeAccessToken.Value = null;
        }
    }

    private async ValueTask EnsureConnectionAccessTokenProviderCapturedAsync(CancellationToken cancellationToken) {
        if (_connectionAccessTokenProvider is not null) {
            return;
        }

        if (_frontComposerAccessTokenProvider is not null) {
            Func<CancellationToken, ValueTask<string?>>? captured =
                await _frontComposerAccessTokenProvider.CaptureCurrentUserAccessTokenProviderAsync(cancellationToken).ConfigureAwait(false);
            if (captured is not null) {
                _connectionAccessTokenProvider = captured;
                return;
            }
        }

        _connectionAccessTokenProvider = _configuredAccessTokenProvider;
    }

    private ValueTask<string?> GetConnectionAccessTokenAsync(CancellationToken cancellationToken) {
        if (_initialHandshakeAccessToken.Value?.Take(cancellationToken) is { } token) {
            return ValueTask.FromResult<string?>(token);
        }

        return FetchConnectionAccessTokenAsync(cancellationToken);
    }

    private async ValueTask<string?> FetchConnectionAccessTokenAsync(CancellationToken cancellationToken) {
        Func<CancellationToken, ValueTask<string?>>? provider = _connectionAccessTokenProvider ?? _configuredAccessTokenProvider;
        return provider is null
            ? null
            : await EventStoreAccessTokenGuard.GetRequiredTokenAsync(provider, _requireAccessToken, cancellationToken).ConfigureAwait(false);
    }

    private static GroupKey ValidateGroup(string projectionType, string tenantId, string? scope = null)
        => new(
            EventStoreValidation.RequireNonColonSegment(projectionType, nameof(projectionType)),
            EventStoreValidation.RequireNonColonSegment(tenantId, nameof(tenantId)),
            NormalizeScope(scope));

    private static string? NormalizeScope(string? scope)
        => string.IsNullOrWhiteSpace(scope)
            ? null
            : EventStoreValidation.RequireNonColonSegment(scope, nameof(scope));

    private TenantContextSnapshot ResolveTenantContext(string? requestedTenant, string operationKind) {
        if (_tenantContextAccessor is null) {
            throw new TenantContextException(TenantContextFailureCategory.TenantMissing, Guid.NewGuid().ToString("N"));
        }

        return _tenantContextAccessor.TryGetContext(requestedTenant, operationKind).EnsureSuccess();
    }

    private void EnsureCapturedContextCurrent(TenantContextSnapshot? origin, string operationKind) {
        if (origin is null || _tenantContextAccessor is null) {
            throw new TenantContextException(TenantContextFailureCategory.TenantMissing, Guid.NewGuid().ToString("N"));
        }

        TenantContextResult current = _tenantContextAccessor.Revalidate(origin, operationKind);
        if (!current.Succeeded || current.Context is null) {
            throw new TenantContextException(TenantContextFailureCategory.StaleTenantContext, origin.CorrelationId);
        }
    }

    // The same key can be unsubscribed and then rejoined while a callback revalidates.
    private bool IsActiveRegistration(GroupKey key, GroupState origin)
        => !IsDisposed
            && _activeGroups.TryGetValue(key, out GroupState current)
            && current.Health == GroupHealth.Active
            && ReferenceEquals(current.Registration, origin.Registration);

    private bool IsGroupContextCurrent(GroupKey key, GroupState state, string operationKind, bool promoteActive = true) {
        if (_tenantContextAccessor is null || state.TenantContext is null) {
            _ = _activeGroups.TryUpdate(key, state with { Health = GroupHealth.Blocked }, state);
            return false;
        }

        TenantContextResult current = _tenantContextAccessor.Revalidate(state.TenantContext, operationKind);
        bool matches = current.Succeeded && current.Context is not null;
        if (!matches) {
            // P3/P4 — flip to Blocked atomically; recovery happens when the user re-authenticates
            // with the matching context and a subsequent rejoin loop re-evaluates.
            _ = _activeGroups.TryUpdate(key, state with { Health = GroupHealth.Blocked }, state);
        }
        else if (promoteActive && state.Health != GroupHealth.Active) {
            // P3 — context still matches and the group is currently Blocked/Degraded; restore
            // Active so live nudges resume after a transient validation failure.
            _ = _activeGroups.TryUpdate(key, state with { Health = GroupHealth.Active }, state);
        }

        return matches;
    }

    private static Uri BuildHubUri(Uri baseAddress, string path)
        => new(baseAddress, path);

    private FcShellOptions CurrentShellOptions()
        => _shellOptionsMonitor?.CurrentValue ?? _shellOptions?.Value ?? new FcShellOptions();

    private async Task DelayClosedRestartRetryAsync(CancellationToken cancellationToken) {
        try {
            await Task.Delay(RecoveryRetryDelay, _timeProvider, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!_disposalToken.IsCancellationRequested) {
            // H-F5 — the per-attempt restart timeout (the recovery window, not disposal) fired
            // while backing off. Swallow it so the unbounded restart loop re-evaluates and retries
            // on the next iteration instead of the OperationCanceledException escaping to the outer
            // handler, which would apply RestartCanceled and permanently abandon realtime recovery.
            // This closes the H-F1 failure class reached through the retry-delay path (both the
            // gate-unavailable and rejoin-skip callers) rather than only through StartAsync/rejoin.
        }
    }

    private async Task RunBoundedDisposalOperationAsync(
        string operationName,
        Func<CancellationToken, Task> operation) {
        using CancellationTokenSource timeout = new(DisposalWaitTimeout);
        try {
            await operation(timeout.Token).WaitAsync(DisposalWaitTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException) {
            FrontComposerHotPathLog.ProjectionDisposalOperationWaitTimedOut(
                _logger,
                operationName,
                nameof(TimeoutException));
        }
        catch (OperationCanceledException) {
            // H-F7 — the bounded-disposal timeout token cancelled the operation itself (StopAsync
            // observed timeout.Token before the WaitAsync deadline), so this is the timeout path,
            // not a generic failure. Log it as a timeout to keep disposal diagnostics accurate.
            FrontComposerHotPathLog.ProjectionDisposalOperationCanceledByTimeout(
                _logger,
                operationName,
                nameof(TimeoutException));
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            FrontComposerHotPathLog.ProjectionDisposalOperationFailed(
                _logger,
                operationName,
                ex.GetType().Name);
        }
    }

    private async Task DisposeBoundedAsync<T>(
        Func<T, ValueTask> disposeAsync,
        T instance,
        string operationName) {
        try {
            ValueTask dispose = disposeAsync(instance);
            if (dispose.IsCompletedSuccessfully) {
                await dispose.ConfigureAwait(false);
                return;
            }

            await dispose.AsTask().WaitAsync(DisposalWaitTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException) {
            FrontComposerHotPathLog.ProjectionDisposeBoundedTimedOut(
                _logger,
                operationName,
                nameof(TimeoutException));
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            FrontComposerHotPathLog.ProjectionDisposeBoundedFailed(
                _logger,
                operationName,
                ex.GetType().Name);
        }
    }

    private readonly record struct GroupKey(string ProjectionType, string TenantId, string? Scope);

    private readonly record struct GroupState(GroupHealth Health, TenantContextSnapshot? TenantContext, object Registration);

    private enum GroupHealth : byte {
        // Active stays 0 so default(GroupState) keeps its historical meaning; see the P4 note in
        // RejoinActiveGroupsCoreAsync for the bug a fabricated default entry caused.
        Active = 0,
        Pending = 1,
        Degraded = 2,
        Blocked = 3,
    }
}
