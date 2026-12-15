using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.Services.Announcements;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Components.EventStore;

/// <summary>Inline EventStore projection connection status indicator.</summary>
public partial class FcProjectionConnectionStatus : ComponentBase, IDisposable, IAsyncDisposable {
    private const string AnnouncementSurface = "projection-connection";
    private const string TerminalAnnouncementGroup = "terminal-connection";
    private const string TerminalDisconnectionCopyKey = "Am32Disconnected";
    private const string ConnectivityModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js";
    private readonly string _episodeScope = Guid.NewGuid().ToString("N");
    private IDisposable? _subscription;
    private IDisposable? _reconciliationSubscription;
    private IDisposable? _optionsSubscription;
    private bool _pollingEnabled;
    private long _fallbackEpisode;
    private ITimer? _clearTimer;
    private long _clearTimerGeneration;
    private ProjectionConnectionSnapshot _snapshot = new(
        ProjectionConnectionStatus.Connected,
        DateTimeOffset.MinValue,
        ReconnectAttempt: 0,
        LastFailureCategory: null);
    private bool _showReconnected;
    private ReconnectionReconciliationSnapshot _reconciliation = new(
        ReconnectionReconciliationStatus.Idle,
        Epoch: 0,
        Changed: false,
        LastTransitionAt: DateTimeOffset.MinValue);
    private int _disposed;
    private bool _offline;
    private long _offlineEpisode;
    private IJSObjectReference? _connectivityModule;
    private DotNetObjectReference<FcProjectionConnectionStatus>? _connectivityReference;
    private int _connectivityWatchId;
    private bool _connectivityReady;
    private readonly SemaphoreSlim _connectivityGate = new(1, 1);
    private ITimer? _connectivityRetryTimer;
    private long _onlineEpisode;
    private long _recoveryEpisode;
    private long? _reconciliationConnectionEpoch;
    private string? _recoveryGroup;
    private ElementReference _presentationHost;
    private long _browserObservationGeneration;
    private long _lastNativeObservation;

    [Inject]
    private IProjectionConnectionState ConnectionState { get; set; } = default!;

    [Inject]
    private IReconnectionReconciliationState ReconciliationState { get; set; } = default!;

    [Inject]
    private IOptionsMonitor<FcShellOptions> Options { get; set; } = default!;

    [Inject]
    private TimeProvider Time { get; set; } = default!;

    [Inject]
    private ISurfaceAnnouncementCoordinator Announcements { get; set; } = default!;

    [Inject]
    private IStringLocalizer<FcShellResources> AnnouncementLocalizer { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized() {
        // Configuration reload can arrive on a background thread with a different UI culture.
        ExecutionContext? context = ExecutionContext.Capture();
        try {
            _optionsSubscription = Options.OnChange((_, _) => {
                if (context is null) {
                    OnOptionsChanged();
                }
                else {
                    ExecutionContext.Run(context, static state => ((FcProjectionConnectionStatus)state!).OnOptionsChanged(), this);
                }
            });
            _pollingEnabled = Options.CurrentValue.ProjectionFallbackPollingIntervalSeconds > 0;
            _subscription = ConnectionState.Subscribe(OnConnectionChanged);
            _reconciliationSubscription = ReconciliationState.Subscribe(OnReconciliationChanged);
        }
        catch {
            _subscription?.Dispose();
            _subscription = null;
            _optionsSubscription?.Dispose();
            _optionsSubscription = null;
            throw;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender) {
        await TryInitializeConnectivityAsync().ConfigureAwait(true);
    }

    private async Task TryInitializeConnectivityAsync() {
        if (_connectivityReady || _disposed != 0) {
            return;
        }

        bool gateEntered = false;
        try {
            await _connectivityGate.WaitAsync().ConfigureAwait(true);
            gateEntered = true;
            if (_disposed != 0 || _connectivityReady) {
                return;
            }
            _connectivityModule ??= await JS.InvokeAsync<IJSObjectReference>("import", ConnectivityModulePath).ConfigureAwait(true);
            _connectivityReference ??= DotNetObjectReference.Create(this);
            if (_connectivityWatchId == 0) {
                _connectivityWatchId = await _connectivityModule.InvokeAsync<int>("watchConnectivity", _connectivityReference,
                    _presentationHost, AnnouncementLocalizer["Am30Offline"].Value).ConfigureAwait(true);
                await InvokeAsync(StateHasChanged).ConfigureAwait(true);
            }
            long initialObservation = _browserObservationGeneration;
            bool online = await _connectivityModule.InvokeAsync<bool>("isOnline").ConfigureAwait(true);
            _connectivityReady = true;
            _connectivityRetryTimer?.Dispose();
            _connectivityRetryTimer = null;
            if (_disposed == 0 && initialObservation == _browserObservationGeneration) {
                await OnBrowserConnectivityChanged(online).ConfigureAwait(true);
            }
        }
        catch (JSDisconnectedException) {
            ScheduleConnectivityRetry();
        }
        catch (JSException) {
            ScheduleConnectivityRetry();
        }
        catch (InvalidOperationException) {
            ScheduleConnectivityRetry();
        }
        catch (OperationCanceledException) {
            ScheduleConnectivityRetry();
        }
        finally {
            if (gateEntered) {
                _connectivityGate.Release();
            }
        }
    }

    private void ScheduleConnectivityRetry() {
        if (_disposed != 0 || _connectivityReady || _connectivityRetryTimer is not null) {
            return;
        }
        _connectivityRetryTimer = Time.CreateTimer(_ =>
        {
            if (_disposed != 0)
            {
                return;
            }
            _ = InvokeAsync(async () =>
            {
                if (_disposed != 0)
                {
                    return;
                }
                _connectivityRetryTimer?.Dispose();
                _connectivityRetryTimer = null;
                await TryInitializeConnectivityAsync().ConfigureAwait(true);
            });
        }, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
    }

    /// <summary>Receives actual browser online/offline evidence from the connectivity module.</summary>
    [JSInvokable]
    public Task OnBrowserConnectivityChanged(bool online)
        => _disposed != 0 ? Task.CompletedTask : InvokeAsync(() => ApplyBrowserConnectivity(online, observationRevision: null));

    /// <summary>Receives revision-bearing native browser evidence without changing the legacy callback contract.</summary>
    /// <param name="online">Whether the browser reports that it is online.</param>
    /// <param name="observationRevision">The native producer's ordered observation revision.</param>
    [JSInvokable]
    public Task OnBrowserConnectivityObserved(bool online, long observationRevision)
        => _disposed != 0 ? Task.CompletedTask : InvokeAsync(() => ApplyBrowserConnectivity(online, observationRevision));

    private void ApplyBrowserConnectivity(bool online, long? observationRevision) {
        if (_disposed != 0 || (observationRevision is { } revision && revision <= _lastNativeObservation)) {
            return;
        }
        if (observationRevision is { } currentRevision) {
            _lastNativeObservation = currentRevision;
        }
        ++_browserObservationGeneration;
        if (_offline == !online && ConnectionState.Current.BrowserOffline == !online) {
            return;
        }

        _offline = !online;
        UpdatePollingMode(ConnectionState.Current);
        ConnectionState.SetBrowserOffline(_offline);
        if (_offline) {
            CancelClearTimer();
            _showReconnected = false;
            if (_recoveryGroup is { } recoveryGroup) {
                Announcements.Cancel(AnnouncementSurface, recoveryGroup);
                _recoveryGroup = null;
            }
            _offlineEpisode++;
            Announcements.Announce(
                AnnouncementSurface,
                ScopedEpisode("browser-offline", _offlineEpisode),
                "offline",
                AnnouncementLocalizer["Am30Offline"],
                immediate: true);
        }
        else {
            Announcements.Cancel(AnnouncementSurface, ScopedEpisode("browser-offline", _offlineEpisode));
            _onlineEpisode++;
            ProjectionConnectionSnapshot connection = ConnectionState.Current;
            if (IsTerminalDisconnection(connection.Status)) {
                AnnounceConnectionStatus(connection);
                StateHasChanged();
                return;
            }

            if (connection.Status is ProjectionConnectionStatus.Reconnecting or ProjectionConnectionStatus.Disconnected) {
                Announcements.Announce(
                    AnnouncementSurface,
                    ScopedEpisode("browser-online-disconnected", _onlineEpisode),
                    "fallback",
                    AnnouncementLocalizer[ConnectionStatusCopyKey(connection.Status)],
                    immediate: true);
            }
            if (Services.GetService(typeof(IReconnectionReconciliationCoordinator)) is IReconnectionReconciliationCoordinator coordinator) {
                _ = coordinator.ReconcileAsync();
            }
        }

        StateHasChanged();
    }

    private void OnOptionsChanged()
    {
        if (_disposed != 0)
        {
            return;
        }

        _ = InvokeAsync(() =>
        {
            if (_disposed != 0)
            {
                return;
            }

            ProjectionConnectionSnapshot connection = ConnectionState.Current;
            // A newer connection publication will read the current options when it renders.
            if (!ReferenceEquals(connection, _snapshot) || !UpdatePollingMode(connection)
                || connection.Status is not ProjectionConnectionStatus.Disconnected)
            {
                return;
            }

            if (!_offline && !connection.BrowserOffline)
            {
                AnnounceConnectionStatus(connection);
            }
            StateHasChanged();
        });
    }

    private bool UpdatePollingMode(ProjectionConnectionSnapshot connection)
    {
        bool enabled = Options.CurrentValue.ProjectionFallbackPollingIntervalSeconds > 0;
        if (_pollingEnabled == enabled)
        {
            return false;
        }

        _pollingEnabled = enabled;
        if (enabled)
        {
            ++_fallbackEpisode;
        }

        if (connection.Status is ProjectionConnectionStatus.Disconnected)
        {
            if (enabled)
            {
                Announcements.Cancel(AnnouncementSurface, ScopedEpisode(TerminalAnnouncementGroup, connection.Epoch));
            }
            else
            {
                CancelActiveConnectionAnnouncement(connection.Epoch);
            }
        }

        return true;
    }

    private void CancelActiveConnectionAnnouncement(long epoch)
    {
        Announcements.Cancel(AnnouncementSurface, ScopedEpisode("connection", epoch));
        Announcements.Cancel(AnnouncementSurface, ScopedEpisode("browser-online-disconnected", _onlineEpisode));
    }

    private void OnConnectionChanged(ProjectionConnectionSnapshot snapshot) {
        if (_disposed != 0) {
            return;
        }

        _ = InvokeAsync(() => {
            if (_disposed != 0 || !ReferenceEquals(ConnectionState.Current, snapshot)) {
                return;
            }

            if (_snapshot.Epoch != snapshot.Epoch) {
                CancelActiveConnectionAnnouncement(_snapshot.Epoch);
                Announcements.Cancel(AnnouncementSurface, ScopedEpisode(TerminalAnnouncementGroup, _snapshot.Epoch));
            }

            _snapshot = snapshot;
            UpdatePollingMode(snapshot);
            if (snapshot.IsDisconnected || _reconciliation.Status is ReconnectionReconciliationStatus.Reconciling) {
                CancelClearTimer();
                _showReconnected = false;
                CancelRecoveryAnnouncement();
            }
            if (_reconciliation.Status is ReconnectionReconciliationStatus.Reconciling
                && _reconciliation.ConnectionEpoch is { } reconciliationEpoch
                && reconciliationEpoch != snapshot.Epoch)
            {
                _reconciliation = _reconciliation with { Status = ReconnectionReconciliationStatus.Idle };
            }
            if (snapshot.Status is ProjectionConnectionStatus.Connected) {
                CancelActiveConnectionAnnouncement(snapshot.Epoch);
            }
            if (snapshot.Status is ProjectionConnectionStatus.Connected or ProjectionConnectionStatus.Reconnecting) {
                Announcements.Cancel(AnnouncementSurface, ScopedEpisode(TerminalAnnouncementGroup, snapshot.Epoch));
            }
            if (!_offline && !snapshot.BrowserOffline && snapshot.Status is (ProjectionConnectionStatus.Reconnecting or ProjectionConnectionStatus.Disconnected)) {
                AnnounceConnectionStatus(snapshot);
            }
            StateHasChanged();
        });
    }

    private void OnReconciliationChanged(ReconnectionReconciliationSnapshot snapshot) {
        if (_disposed != 0) {
            return;
        }

        // Custom state and direct callers can still deliver Start synchronously without a producer epoch.
        if (snapshot.Status is ReconnectionReconciliationStatus.Reconciling) {
            _reconciliationConnectionEpoch = snapshot.ConnectionEpoch ?? ConnectionState.Current.Epoch;
        }

        long? startedEpoch = snapshot.ConnectionEpoch ?? _reconciliationConnectionEpoch;
        _ = InvokeAsync(() => {
            if (_disposed != 0) {
                return;
            }

            if (!ReferenceEquals(ReconciliationState.Current, snapshot)) {
                return;
            }

            ProjectionConnectionSnapshot currentConnection = ConnectionState.Current;
            // The local connection snapshot can lag when its renderer callback is queued.
            if (snapshot.Status is ReconnectionReconciliationStatus.Reconciling
                && snapshot.ConnectionEpoch is { } producerEpoch && currentConnection.Epoch != producerEpoch)
            {
                return;
            }

            if (snapshot.Status is ReconnectionReconciliationStatus.Refreshed
                && (_offline
                    || currentConnection.IsDisconnected
                    || currentConnection.Status is not ProjectionConnectionStatus.Connected
                    || (startedEpoch.HasValue && currentConnection.Epoch != startedEpoch.Value)
                    || snapshot.Epoch < _reconciliation.Epoch)) {
                return;
            }

            _reconciliation = snapshot;
            CancelClearTimer();
            _showReconnected = snapshot.Status is ReconnectionReconciliationStatus.Refreshed;
            if (!_showReconnected) {
                CancelRecoveryAnnouncement();
            }
            if (_showReconnected) {
                _recoveryGroup = ScopedEpisode("recovery", ++_recoveryEpisode);
                Announcements.Announce(
                    AnnouncementSurface,
                    _recoveryGroup,
                    "recovered",
                    AnnouncementLocalizer[snapshot.DataRead ? "Am07Recovery" : "Am07ConnectionRestored"],
                    terminal: true);
                StartClearTimer();
            }

            StateHasChanged();
        });
    }

    private void StartClearTimer() {
        // P32 — clamp the configured duration to a sane window. ITimer.CreateTimer with a
        // negative TimeSpan throws ArgumentOutOfRangeException, and a one-hour ceiling caps
        // any pathological misconfiguration.
        long configuredMs = Options.CurrentValue.ProjectionReconnectedNoticeDurationMs;
        long boundedMs = Math.Clamp(configuredMs, 1, 60_000);
        long generation = Interlocked.Increment(ref _clearTimerGeneration);

        // P33 — atomically replace the timer reference so a second StartClearTimer call cannot
        // leak a previously-allocated timer between the assignment and CancelClearTimer.
        ITimer newTimer = Time.CreateTimer(
            _ => {
                if (_disposed != 0) {
                    return;
                }

                _ = InvokeAsync(() => {
                    if (_disposed != 0 || Interlocked.Read(ref _clearTimerGeneration) != generation) {
                        return;
                    }

                    _showReconnected = false;
                    if (_recoveryGroup is { } recoveryGroup) {
                        Announcements.Cancel(AnnouncementSurface, recoveryGroup);
                        _recoveryGroup = null;
                    }
                    // P34 — generation counter breaks the loop. ReconciliationState.Reset()
                    // synchronously notifies subscribers; OnReconciliationChanged queues a
                    // follow-up InvokeAsync but its check sees the bumped generation as stale
                    // (CancelClearTimer increments it before the second continuation runs) so
                    // no new timer is started.
                    ReconciliationState.Reset(_reconciliation.Epoch);
                    StateHasChanged();
                });
            },
            state: null,
            dueTime: TimeSpan.FromMilliseconds(boundedMs),
            period: Timeout.InfiniteTimeSpan);

        ITimer? previous = Interlocked.Exchange(ref _clearTimer, newTimer);
        previous?.Dispose();
    }

    private void CancelClearTimer() {
        // Bumping the generation invalidates any in-flight callback from the previous timer
        // before disposing it.
        _ = Interlocked.Increment(ref _clearTimerGeneration);
        ITimer? timer = Interlocked.Exchange(ref _clearTimer, null);
        timer?.Dispose();
    }

    private void CancelRecoveryAnnouncement() {
        if (_recoveryGroup is { } recoveryGroup) {
            Announcements.Cancel(AnnouncementSurface, recoveryGroup);
            _recoveryGroup = null;
        }
    }

    private string ScopedEpisode(string kind, long episode) =>
        string.Concat(kind, ":", _episodeScope, ":", episode.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public void Dispose() {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) {
            return;
        }

        _subscription?.Dispose();
        _reconciliationSubscription?.Dispose();
        _optionsSubscription?.Dispose();
        _connectivityRetryTimer?.Dispose();
        _connectivityRetryTimer = null;
        CancelClearTimer();
        Announcements.Clear(AnnouncementSurface);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() {
        Dispose();
        await _connectivityGate.WaitAsync().ConfigureAwait(true);
        try {
        if (_connectivityModule is not null) {
            try {
                try {
                    if (_connectivityWatchId == 0) {
                        await _connectivityModule.InvokeVoidAsync("unwatchConnectivityBinding", _presentationHost, _episodeScope).ConfigureAwait(true);
                    }
                    else {
                        await _connectivityModule.InvokeVoidAsync("unwatchConnectivity", _connectivityWatchId).ConfigureAwait(true);
                    }
                }
                finally {
                    await _connectivityModule.DisposeAsync().ConfigureAwait(true);
                }
            }
            catch (JSDisconnectedException) {
            }
            catch (JSException) {
            }
            catch (OperationCanceledException) {
            }
        }

        _connectivityReference?.Dispose();
        _connectivityReference = null;
        }
        finally {
            _connectivityGate.Release();
        }
        GC.SuppressFinalize(this);
    }

    private void AnnounceConnectionStatus(ProjectionConnectionSnapshot snapshot)
    {
        bool terminal = IsTerminalDisconnection(snapshot.Status);
        if (terminal)
        {
            CancelActiveConnectionAnnouncement(snapshot.Epoch);
        }

        string group = ScopedEpisode(terminal ? TerminalAnnouncementGroup : "connection", snapshot.Epoch);
        // A restored polling episode can speak again. The terminal group stays closed for the epoch.
        string identity = snapshot.Status is ProjectionConnectionStatus.Disconnected && !terminal
            ? ScopedEpisode("fallback", _fallbackEpisode)
            : snapshot.Status.ToString();
        Announcements.Announce(
            AnnouncementSurface,
            group,
            identity,
            AnnouncementLocalizer[ConnectionStatusCopyKey(snapshot.Status)],
            terminal: terminal);
    }

    private bool IsTerminalDisconnection(ProjectionConnectionStatus status) =>
        status is ProjectionConnectionStatus.Disconnected && !_pollingEnabled;

    private string ConnectionStatusCopyKey(ProjectionConnectionStatus status) => status switch {
        ProjectionConnectionStatus.Disconnected when IsTerminalDisconnection(status) => TerminalDisconnectionCopyKey,
        ProjectionConnectionStatus.Disconnected => "Am06Fallback",
        _ => "Am05Reconnecting",
    };
}
