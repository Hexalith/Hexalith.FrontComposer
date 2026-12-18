using System.Globalization;
using System.Resources;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.Services.Announcements;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Components.Lifecycle;

/// <summary>
/// Story 2-4 progressive-visibility wrapper rendered around generated command forms.
/// Subscribes to <see cref="ILifecycleStateService"/> and escalates visual feedback via a
/// <see cref="LifecycleThresholdTimer"/> at the configured <see cref="FcShellOptions"/> thresholds.
/// </summary>
public partial class FcLifecycleWrapper : ComponentBase, IAsyncDisposable, IDisposable {
    private const string FocusModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js";

    // Story 13.3 VR-03 — the Shell's never-throwing clipboard helper; it returns a structured outcome string.
    private const string ClipboardModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-devmode-clipboard.js";
    private static readonly ResourceManager EmbeddedResources = new(typeof(FcShellResources));

    private string _boundCorrelationId = string.Empty;
    private string _boundAnnouncementSurface = string.Empty;
    private string _boundAnnouncementGroup = string.Empty;
    private IDisposable? _announcementClaim;
    private IDisposable? _subscription;
    private IDisposable? _optionsChangeRegistration;
    private IDisposable? _projectionConnectionRegistration;
    private LifecycleThresholdTimer? _timer;
    private Action<LifecycleTimerPhase>? _phaseChangedHandler;
    private ITimer? _dismissTimer;
    private ITimer? _deadlineTimer;
    private ITimer? _degradedTimer;
    private DateTimeOffset? _acceptanceAt;
    private long _bindingGeneration;
    private long _dismissGeneration;
    private long _deadlineGeneration;
    private long _degradedGeneration;
    private long? _boundLifecycleScopeGeneration;
    private bool _scopeRetired;
    private LifecycleUiState _state = LifecycleUiState.Idle;
    private ProjectionConnectionSnapshot _projectionConnectionSnapshot = new(
        ProjectionConnectionStatus.Connected,
        DateTimeOffset.MinValue,
        ReconnectAttempt: 0,
        LastFailureCategory: null);
    private int _disposed;
    private ElementReference _wrapperElement;

    // Story 13.3 VR-03 — outcome of the last "Copy support reference" activation for the current
    // rejection: null before any attempt, true when copied, false when the browser refused the copy.
    private bool? _supportReferenceCopied;

    // Story 13.3 VR-02 / AA10-07 — the operator cancelled the current field-mapped rejection's card.
    private bool _mappedRejectionDismissed;

    private readonly LifecycleRestartNavigation _descendantRestart = new();

    [CascadingParameter(Name = LifecycleRestartNavigation.GuardScope)]
    private LifecycleRestartNavigation? AncestorRestart { get; set; }

    /// <summary>Gets or sets the correlation identifier this wrapper tracks. Story 2-4 D1 — string, not Guid.</summary>
    [Parameter]
    [EditorRequired]
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the wrapped content (typically a generated <c>EditForm</c>).</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets the shared status surface; defaults to the bound lifecycle operation.</summary>
    [Parameter]
    public string? StatusSurface { get; set; }

    /// <summary>Gets or sets whether this wrapper owns the persistent polite status node.</summary>
    [Parameter]
    public bool RenderStatus { get; set; } = true;

    /// <summary>Gets or sets the stable command id used by browser E2E selectors.</summary>
    [Parameter]
    public string? CommandId { get; set; }

    /// <summary>Gets or sets the optional domain-specific rejection copy. Story 2-5 populates; null → generic fallback (D22 XSS: rendered as plain text, never MarkupString).</summary>
    [Parameter]
    public string? RejectionMessage { get; set; }

    /// <summary>
    /// Story 2-5 D4 / D17 — optional domain-language rejection title (e.g., "Approval failed").
    /// Null → falls back to Story 2-4's localized "Submission rejected". Plain text only per D14.
    /// </summary>
    [Parameter]
    public string? RejectionTitle { get; set; }

    /// <summary>
    /// Gets or sets optional typed rejection metadata. Plain text only; rendered with normal Blazor encoding.
    /// </summary>
    [Parameter]
    public CommandRejectionDetails? RejectionDetails { get; set; }

    /// <summary>
    /// Gets or sets whether the rejection owns a focused mapped validation summary. When true,
    /// the lifecycle region remains visible but suppresses its independent live announcement.
    /// </summary>
    [Parameter]
    public bool MappedRejection { get; set; }

    /// <summary>Gets or sets the localized command label used by the active lifecycle heading.</summary>
    [Parameter]
    public string? DisplayLabel { get; set; }

    /// <summary>
    /// Story 2-5 D3 / D7 / D17 — optional adopter-supplied idempotent Info copy override.
    /// Null → framework default "This was already confirmed — no action needed." (AC2 front-loaded
    /// reassurance — safe under both cross-user and self-reconnect replay contexts). Plain text only per D14.
    /// </summary>
    [Parameter]
    public string? IdempotentInfoMessage { get; set; }

    [Inject]
    private ILifecycleStateService LifecycleService { get; set; } = default!;

    [Inject]
    private IProjectionConnectionState ProjectionConnectionState { get; set; } = default!;

    [Inject]
    private IOptionsMonitor<FcShellOptions> ShellOptions { get; set; } = default!;

    [Inject]
    private NavigationManager Nav { get; set; } = default!;

    [Inject]
    private ILogger<FcLifecycleWrapper> Logger { get; set; } = default!;

    [Inject]
    private TimeProvider Time { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private IStringLocalizer<FcShellResources> Localizer { get; set; } = default!;

    [Inject]
    private ISurfaceAnnouncementCoordinator Announcements { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    private string LocalizedLifecycleText(string key) {
        LocalizedString localized = Localizer[key];
        return localized.ResourceNotFound ? EmbeddedResources.GetString(key, CultureInfo.CurrentUICulture) ?? localized.Value : localized.Value;
    }

    /// <inheritdoc />
    protected override void OnInitialized() {
        // D14 — synchronous subscribe in OnInitialized so the replay callback lands before first render.
        if (!string.IsNullOrEmpty(CorrelationId)) {
            BindToCorrelationId(CorrelationId);
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet() {
        if (!IsBoundScopeCurrent())
        {
            RetireOldScope();
        }
        if (_scopeRetired && string.Equals(CorrelationId, _boundCorrelationId, StringComparison.Ordinal))
        {
            return;
        }
        // D15 — if CorrelationId changes between renders, dispose old subscription and re-bind.
        if (!string.Equals(CorrelationId, _boundCorrelationId, StringComparison.Ordinal)) {
            UnbindCurrent();
            if (!string.IsNullOrEmpty(CorrelationId)) {
                BindToCorrelationId(CorrelationId);
            }
        }
        else if (!string.IsNullOrEmpty(_boundCorrelationId)) {
            string nextSurface = StatusSurface ?? "lifecycle:" + _boundCorrelationId;
            if (!string.Equals(nextSurface, _boundAnnouncementSurface, StringComparison.Ordinal)) {
                ReleaseAnnouncementClaim();
                _boundAnnouncementSurface = nextSurface;
                ClaimAnnouncementGroup();
                // Keep this operation's delivered identities deduplicated when returning
                // to a surface that already announced the same event.
                AnnounceLifecycleState(_state.Current, restoreDelivered: true);
            }
        }
    }

    private void BindToCorrelationId(string correlationId) {
        long bindingGeneration = ++_bindingGeneration;
        _boundCorrelationId = correlationId;
        _boundLifecycleScopeGeneration = (LifecycleService as LifecycleStateService)?.ScopeGeneration;
        if (LifecycleService is LifecycleStateService scopedLifecycle)
        {
            scopedLifecycle.ScopeReset += OnLifecycleScopeReset;
        }
        _scopeRetired = false;
        _boundAnnouncementSurface = StatusSurface ?? "lifecycle:" + correlationId;
        _boundAnnouncementGroup = "lifecycle:" + correlationId;
        ClaimAnnouncementGroup();
        _state = LifecycleUiState.Idle;

        FcLifecycleOptions lifecycle = ShellOptions.CurrentValue.Lifecycle;
        _timer = new LifecycleThresholdTimer(
            Time,
            lifecycle.SyncPulseThresholdMs,
            lifecycle.StillSyncingThresholdMs,
            lifecycle.TimeoutActionThresholdMs,
            isDisconnected: () => ProjectionConnectionState.Current.IsDisconnected);
        LifecycleThresholdTimer originatingTimer = _timer;
        _phaseChangedHandler = phase => OnPhaseChangedFromTimer(originatingTimer, correlationId, phase);
        _timer.OnPhaseChanged += _phaseChangedHandler;
        _optionsChangeRegistration = ShellOptions.OnChange((options, _) =>
        {
            FcLifecycleOptions updatedLifecycle = options.Lifecycle;
            _timer?.UpdateThresholds(
                updatedLifecycle.SyncPulseThresholdMs,
                updatedLifecycle.StillSyncingThresholdMs,
                updatedLifecycle.TimeoutActionThresholdMs);
        });

        _subscription = LifecycleService.Subscribe(correlationId, transition => OnTransitionFromService(transition, bindingGeneration));
        _projectionConnectionRegistration = ProjectionConnectionState.Subscribe(OnProjectionConnectionChanged);
    }

    private void UnbindCurrent() {
        ++_bindingGeneration;
        if (LifecycleService is LifecycleStateService scopedLifecycle)
        {
            scopedLifecycle.ScopeReset -= OnLifecycleScopeReset;
        }
        IDisposable? sub = Interlocked.Exchange(ref _subscription, null);
        sub?.Dispose();

        IDisposable? changeReg = Interlocked.Exchange(ref _optionsChangeRegistration, null);
        changeReg?.Dispose();

        IDisposable? connectionReg = Interlocked.Exchange(ref _projectionConnectionRegistration, null);
        connectionReg?.Dispose();

        LifecycleThresholdTimer? timer = Interlocked.Exchange(ref _timer, null);
        if (timer is not null) {
            timer.OnPhaseChanged -= _phaseChangedHandler;
            _phaseChangedHandler = null;
            timer.Dispose();
        }

        ITimer? dismiss = Interlocked.Exchange(ref _dismissTimer, null);
        dismiss?.Dispose();
        ITimer? deadline = Interlocked.Exchange(ref _deadlineTimer, null);
        deadline?.Dispose();
        CancelDegraded();
        ReleaseAnnouncementClaim();

        _boundCorrelationId = string.Empty;
        _boundLifecycleScopeGeneration = null;
        _scopeRetired = false;
        _boundAnnouncementSurface = string.Empty;
        _boundAnnouncementGroup = string.Empty;
        _acceptanceAt = null;
        _state = LifecycleUiState.Idle;
    }

    private bool IsBoundScopeCurrent()
        => _boundLifecycleScopeGeneration is null
            || LifecycleService is not LifecycleStateService service
            || service.ScopeGeneration == _boundLifecycleScopeGeneration.Value;

    private void RetireOldScope()
    {
        string correlationId = _boundCorrelationId;
        UnbindCurrent();
        _boundCorrelationId = correlationId;
        _scopeRetired = true;
    }

    private void OnLifecycleScopeReset(long generation)
    {
        if (_disposed != 0 || _boundLifecycleScopeGeneration is not { } bound || generation == bound)
        {
            return;
        }
        long bindingGeneration = _bindingGeneration;
        _ = InvokeAsync(() =>
        {
            if (_disposed == 0 && bindingGeneration == _bindingGeneration && !IsBoundScopeCurrent())
            {
                RetireOldScope();
                StateHasChanged();
            }
        });
    }

    private void TransitionForBoundScope(string correlationId, CommandLifecycleState state)
    {
        if (LifecycleService is LifecycleStateService service && _boundLifecycleScopeGeneration is { } generation)
        {
            _ = service.TryTransitionForScope(generation, correlationId, state, _state.MessageId, false);
        }
        else if (IsBoundScopeCurrent())
        {
            LifecycleService.Transition(correlationId, state, _state.MessageId);
        }
    }

    private void OnTransitionFromService(CommandLifecycleTransition transition, long bindingGeneration) {
        if (_disposed != 0 || bindingGeneration != _bindingGeneration || !IsBoundScopeCurrent()) {
            return;
        }

        // HFC2100 race guard — wrapper received a transition for a CorrelationId it isn't bound to.
        if (!string.Equals(transition.CorrelationId, _boundCorrelationId, StringComparison.Ordinal)) {
            FrontComposerHotPathLog.LifecycleUnexpectedCorrelation(
                Logger,
                FcDiagnosticIds.HFC2100_UnknownCorrelationId,
                transition.CorrelationId);
            return;
        }

        if (transition.IdempotencyResolved) {
            FrontComposerHotPathLog.LifecycleIdempotencyResolved(
                Logger,
                FcDiagnosticIds.HFC2101_IdempotencyResolvedObserved,
                transition.CorrelationId);
        }

        string boundCorrelationId = _boundCorrelationId;
        _ = InvokeAsync(() => {
            if (_disposed != 0 || bindingGeneration != _bindingGeneration || !IsBoundScopeCurrent()
                || !string.Equals(boundCorrelationId, _boundCorrelationId, StringComparison.Ordinal)
                || !string.Equals(transition.CorrelationId, _boundCorrelationId, StringComparison.Ordinal)) {
                return;
            }
            ApplyTransition(transition);
            StateHasChanged();
        });
    }

    private void ApplyTransition(CommandLifecycleTransition transition) {
        LifecycleTimerPhase phase = _timer?.CurrentPhase ?? LifecycleTimerPhase.NoPulse;
        var next = LifecycleUiState.From(transition, phase, RejectionMessage, RejectionTitle, RejectionDetails);

        if (transition.NewState == CommandLifecycleState.NeedsReview
            && !next.PendingTrackingCapacityExceeded
            && transition.MessageId is { } messageId
            && !string.IsNullOrWhiteSpace(messageId)
            && Services.GetService(typeof(IPendingCommandStateService)) is IPendingCommandStateService pending
            && pending.GetByMessageId(messageId) is { Status: PendingCommandStatus.NeedsReview, WasEvicted: true } entry
            && string.Equals(entry.CorrelationId, transition.CorrelationId, StringComparison.Ordinal))
        {
            next = next with { PendingTrackingCapacityExceeded = true };
        }

        switch (transition.NewState) {
            case CommandLifecycleState.Acknowledged:
                _acceptanceAt ??= transition.LastTransitionAt;
                _timer?.Reset(_acceptanceAt.Value);
                _timer?.Start();
                ScheduleDeadline(_acceptanceAt.Value);
                ScheduleDegraded(_acceptanceAt.Value);
                phase = _timer?.CurrentPhase ?? LifecycleTimerPhase.NoPulse;
                next = next with { TimerPhase = phase };
                CancelDismissTimer();
                break;

            case CommandLifecycleState.Syncing:
            case CommandLifecycleState.Degraded:
                // A wrapper mounted after acknowledgement receives the original acceptance
                // anchor in the replay transition. Status polls never reset the budget.
                if (_acceptanceAt is null) {
                    _acceptanceAt = transition.LastTransitionAt;
                    _timer?.Reset(_acceptanceAt.Value);
                    _timer?.Start();
                    ScheduleDeadline(_acceptanceAt.Value);
                    ScheduleDegraded(_acceptanceAt.Value);
                }
                phase = _timer?.CurrentPhase ?? LifecycleTimerPhase.NoPulse;
                next = next with { TimerPhase = phase };
                CancelDismissTimer();
                break;

            case CommandLifecycleState.Confirmed:
            case CommandLifecycleState.IdempotentConfirmed:
                _timer?.EnterTerminal();
                CancelDeadline();
                CancelDegraded();
                FcLifecycleOptions lifecycle = ShellOptions.CurrentValue.Lifecycle;
                int durationMs = next.IsIdempotent
                    ? lifecycle.IdempotentInfoToastDurationMs
                    : lifecycle.ConfirmedToastDurationMs;
                DateTimeOffset dismissAt = transition.LastTransitionAt.AddMilliseconds(durationMs);
                ScheduleDismiss(transition.LastTransitionAt, durationMs, next.IsIdempotent);
                if (next.IsIdempotent) {
                    next = next with {
                        TimerPhase = LifecycleTimerPhase.Terminal,
                        IdempotentDismissAt = dismissAt,
                    };

                    FrontComposerHotPathLog.LifecycleIdempotentInfoBarRendered(
                        Logger,
                        FcDiagnosticIds.HFC2104_IdempotentInfoBarRendered,
                        transition.CorrelationId);
                }
                else {
                    next = next with {
                        TimerPhase = LifecycleTimerPhase.Terminal,
                        ConfirmedDismissAt = dismissAt,
                    };
                }

                break;

            case CommandLifecycleState.Rejected:
            case CommandLifecycleState.NeedsReview:
            case CommandLifecycleState.Warning:
            case CommandLifecycleState.DegradedExhausted:
                _timer?.EnterTerminal();
                CancelDeadline();
                CancelDegraded();
                CancelDismissTimer();
                _supportReferenceCopied = null;
                _mappedRejectionDismissed = false;
                next = next with { TimerPhase = LifecycleTimerPhase.Terminal };
                break;

            case CommandLifecycleState.Idle:
                _timer?.EnterTerminal();
                CancelDeadline();
                CancelDegraded();
                CancelDismissTimer();
                _acceptanceAt = null;
                next = LifecycleUiState.Idle with { LastTransitionAt = transition.LastTransitionAt };
                break;

            case CommandLifecycleState.Submitting:
            default:
                CancelDismissTimer();
                break;
        }

        _state = next;
        AnnounceLifecycle(transition);
    }

    private void OnPhaseChangedFromTimer(LifecycleThresholdTimer originatingTimer, string boundCorrelationId, LifecycleTimerPhase phase) {
        if (_disposed != 0 || !ReferenceEquals(originatingTimer, _timer)
            || !string.Equals(boundCorrelationId, _boundCorrelationId, StringComparison.Ordinal) || !IsBoundScopeCurrent()) {
            return;
        }

        // HFC2102 — timer callback runs on the thread pool; render updates must go through InvokeAsync.
        // Capture the binding before the queue so a rebind cannot apply this tick to the replacement command.
        FrontComposerHotPathLog.LifecycleTimerPhaseMarshaled(
            Logger,
            FcDiagnosticIds.HFC2102_ThresholdTimerOffUiThread);

        _ = InvokeAsync(() => {
            if (_disposed != 0 || !ReferenceEquals(originatingTimer, _timer)
                || !string.Equals(boundCorrelationId, _boundCorrelationId, StringComparison.Ordinal) || !IsBoundScopeCurrent()) {
                return;
            }

            // EnterTerminal notifies synchronously inside ApplyTransition. Let that render publish
            // the outcome and remove the focused action together, never a terminal phase on old state.
            if (phase == LifecycleTimerPhase.Terminal || _state.TimerPhase == LifecycleTimerPhase.Terminal) {
                return;
            }
            _state = _state with { TimerPhase = phase };
            StateHasChanged();
        });
    }

    private string NeedsReviewResourceKey
        => _state.PendingTrackingCapacityExceeded ? "LifecyclePendingTrackingCapacityExceeded" : "Am15NeedsReview";

    private string AnnouncementSurface => string.IsNullOrEmpty(_boundAnnouncementSurface)
        ? StatusSurface ?? "lifecycle:" + _boundCorrelationId
        : _boundAnnouncementSurface;

    private void AnnounceLifecycle(CommandLifecycleTransition transition)
        => AnnounceLifecycleState(transition.NewState);

    private void AnnounceLifecycleState(CommandLifecycleState state, bool restoreDelivered = false) {
        string? key = state switch {
            CommandLifecycleState.Submitting => "Am10Submitting",
            CommandLifecycleState.Acknowledged => "Am11Acknowledged",
            CommandLifecycleState.Syncing => "Am12Syncing",
            CommandLifecycleState.Confirmed or CommandLifecycleState.IdempotentConfirmed => "Am13Confirmed",
            CommandLifecycleState.Rejected when !MappedRejection => "Am14Rejected",
            CommandLifecycleState.NeedsReview => NeedsReviewResourceKey,
            CommandLifecycleState.Warning => "Am16Warning",
            CommandLifecycleState.Degraded => "Am17Degraded",
            CommandLifecycleState.DegradedExhausted => "Am24Exhausted",
            _ => null,
        };
        bool terminal = _state.TimerPhase == LifecycleTimerPhase.Terminal;
        if (key is null) {
            if (terminal || state == CommandLifecycleState.Idle)
            {
                ReleaseAnnouncementClaim();
            }
            return;
        }

        ClaimAnnouncementGroup();

        string message = state == CommandLifecycleState.NeedsReview
            ? LocalizedLifecycleText(key)
            : state is CommandLifecycleState.IdempotentConfirmed
                || (state is CommandLifecycleState.Confirmed && _state.IsIdempotent)
                ? string.IsNullOrWhiteSpace(IdempotentInfoMessage) ? Localizer[key].Value : IdempotentInfoMessage
                : Localizer[key].Value;
        if (restoreDelivered && Announcements is SurfaceAnnouncementCoordinator coordinator
            && coordinator.RestoreDelivered(AnnouncementSurface, _boundAnnouncementGroup, state.ToString(), message))
        {
            return;
        }
        Announcements.Announce(
            AnnouncementSurface,
            _boundAnnouncementGroup,
            state.ToString(),
            message,
            terminal,
            immediate: state == CommandLifecycleState.Degraded);
    }

    private void ClaimAnnouncementGroup()
    {
        if (_announcementClaim is null && !string.IsNullOrEmpty(_boundAnnouncementSurface))
        {
            _announcementClaim = SurfaceAnnouncementGroupOwnership.For(Announcements)
                .Claim(_boundAnnouncementSurface, _boundAnnouncementGroup);
        }
    }

    private void ReleaseAnnouncementClaim()
    {
        Interlocked.Exchange(ref _announcementClaim, null)?.Dispose();
    }

    private void ScheduleDeadline(DateTimeOffset acceptedAt) {
        CancelDeadline();
        long bindingGeneration = _bindingGeneration;
        long timerGeneration = ++_deadlineGeneration;
        TimeSpan due = acceptedAt.AddMilliseconds(ShellOptions.CurrentValue.MaxPendingCommandPollingDurationMs) - Time.GetUtcNow();
        string correlationId = _boundCorrelationId;
        _deadlineTimer = Time.CreateTimer(_ =>
        {
            if (_disposed != 0 || bindingGeneration != _bindingGeneration || timerGeneration != _deadlineGeneration
                || !IsBoundScopeCurrent())
            {
                return;
            }
            _ = InvokeAsync(() =>
            {
                if (_disposed == 0 && bindingGeneration == _bindingGeneration && timerGeneration == _deadlineGeneration
                    && IsBoundScopeCurrent()
                    && string.Equals(_boundCorrelationId, correlationId, StringComparison.Ordinal)
                    && _state.Current is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing or CommandLifecycleState.Degraded) {
                    bool resolved = false;
                    if (_state.MessageId is { Length: > 0 } messageId
                        && Services.GetService(typeof(IPendingCommandStateService)) is IPendingCommandStateService pending) {
                        PendingCommandResolutionResult result = pending.ResolveTerminal(new PendingCommandTerminalObservation(
                            messageId, PendingCommandTerminalOutcome.DegradedExhausted));
                        // A stored first terminal is authoritative even when its lifecycle
                        // dispatch is delayed. DuplicateIgnored alone does not mean the
                        // mounted wrapper has stopped showing an active command.
                        if (result.Entry is { } terminal
                            && string.Equals(terminal.CorrelationId, correlationId, StringComparison.Ordinal)
                            && string.Equals(terminal.MessageId, messageId, StringComparison.Ordinal)
                            && ReferenceEquals(pending.GetByMessageId(messageId), terminal)
                            && terminal.Status != PendingCommandStatus.Pending)
                        {
                            CommandLifecycleState lifecycleTerminal = terminal.Status switch {
                                PendingCommandStatus.Rejected => CommandLifecycleState.Rejected,
                                PendingCommandStatus.NeedsReview => CommandLifecycleState.NeedsReview,
                                PendingCommandStatus.IdempotentConfirmed => CommandLifecycleState.IdempotentConfirmed,
                                PendingCommandStatus.Warning => CommandLifecycleState.Warning,
                                PendingCommandStatus.DegradedExhausted => CommandLifecycleState.DegradedExhausted,
                                _ => CommandLifecycleState.Confirmed,
                            };
                            CommandLifecycleState serviceState = LifecycleService.GetState(correlationId);
                            if (serviceState is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing or CommandLifecycleState.Degraded
                                || serviceState == lifecycleTerminal)
                            {
                                if (_state.Current != lifecycleTerminal)
                                {
                                    DateTimeOffset now = Time.GetUtcNow();
                                    ApplyTransition(new CommandLifecycleTransition(correlationId, _state.Current,
                                        lifecycleTerminal, messageId, now, now,
                                        terminal.Status == PendingCommandStatus.IdempotentConfirmed) {
                                        PendingTrackingCapacityExceeded = terminal.WasEvicted,
                                    });
                                    StateHasChanged();
                                }
                                resolved = _state.Current == lifecycleTerminal;
                            }
                        }
                    }
                    if (!resolved) {
                        TransitionForBoundScope(correlationId, CommandLifecycleState.DegradedExhausted);
                    }
                }
            });
        }, null, due > TimeSpan.Zero ? due : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    private void ScheduleDegraded(DateTimeOffset acceptedAt) {
        CancelDegraded();
        long bindingGeneration = _bindingGeneration;
        long timerGeneration = ++_degradedGeneration;
        TimeSpan due = acceptedAt.AddMilliseconds(FcLifecycleOptions.DegradedAfterAcceptanceMs) - Time.GetUtcNow();
        string correlationId = _boundCorrelationId;
        _degradedTimer = Time.CreateTimer(_ =>
        {
            if (_disposed != 0 || bindingGeneration != _bindingGeneration || timerGeneration != _degradedGeneration
                || !IsBoundScopeCurrent())
            {
                return;
            }
            _ = InvokeAsync(() =>
            {
                if (_disposed == 0 && bindingGeneration == _bindingGeneration && timerGeneration == _degradedGeneration
                    && IsBoundScopeCurrent()
                    && string.Equals(_boundCorrelationId, correlationId, StringComparison.Ordinal)
                    && _state.Current is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing) {
                    TransitionForBoundScope(correlationId, CommandLifecycleState.Degraded);
                }
            });
        }, null, due > TimeSpan.Zero ? due : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    private void CancelDegraded() {
        ++_degradedGeneration;
        ITimer? timer = Interlocked.Exchange(ref _degradedTimer, null);
        timer?.Dispose();
    }

    private void CancelDeadline() {
        ++_deadlineGeneration;
        ITimer? timer = Interlocked.Exchange(ref _deadlineTimer, null);
        timer?.Dispose();
    }

    private void OnProjectionConnectionChanged(ProjectionConnectionSnapshot snapshot) {
        if (_disposed != 0 || !IsBoundScopeCurrent()) {
            return;
        }

        long bindingGeneration = _bindingGeneration;

        // P10 — capture the snapshot inside the InvokeAsync lambda so the renderer thread sees
        // a coherent value through the dispatcher's serialization barrier instead of a non-volatile
        // field write from the SignalR/state-service call chain.
        _ = InvokeAsync(() => {
            if (_disposed != 0 || bindingGeneration != _bindingGeneration || !IsBoundScopeCurrent())
            {
                return;
            }
            _projectionConnectionSnapshot = snapshot;
            if (_state.Current is CommandLifecycleState.Syncing) {
                LifecycleTimerPhase phase = _timer?.CurrentPhase ?? _state.TimerPhase;
                _state = _state with { TimerPhase = phase };
            }

            StateHasChanged();
        });
    }

    private void ScheduleDismiss(DateTimeOffset transitionLastAtUtc, int durationMs, bool isIdempotent) {
        CancelDismissTimer();
        TimeSpan due = ComputeDueTimeFromTransitionAnchor(transitionLastAtUtc, durationMs);
        string correlationId = _boundCorrelationId;
        long bindingGeneration = _bindingGeneration;
        long dismissGeneration = Volatile.Read(ref _dismissGeneration);
        _dismissTimer = Time.CreateTimer(
            _ =>
            {
                if (_disposed != 0)
                {
                    return;
                }
                _ = InvokeAsync(() =>
                {
                    if (_disposed == 0 && bindingGeneration == _bindingGeneration
                        && dismissGeneration == Volatile.Read(ref _dismissGeneration)
                        && IsBoundScopeCurrent()
                        && string.Equals(correlationId, _boundCorrelationId, StringComparison.Ordinal)
                        && _state.Current is (CommandLifecycleState.Confirmed or CommandLifecycleState.IdempotentConfirmed)
                        && _state.IsIdempotent == isIdempotent)
                    {
                        ReleaseAnnouncementClaim();
                        _state = LifecycleUiState.Idle with { LastTransitionAt = _state.LastTransitionAt };
                        StateHasChanged();
                    }
                });
            },
            state: null,
            dueTime: due,
            period: Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// AC2 — timer fires at <paramref name="transitionLastAtUtc"/> + duration, not at wall-clock
    /// handler time, so dismiss aligns with the lifecycle anchor when the UI thread is delayed.
    /// </summary>
    private TimeSpan ComputeDueTimeFromTransitionAnchor(DateTimeOffset transitionLastAtUtc, int durationMs) {
        DateTimeOffset fireAt = transitionLastAtUtc.AddMilliseconds(durationMs);
        TimeSpan due = fireAt - Time.GetUtcNow();
        return due <= TimeSpan.Zero ? TimeSpan.Zero : due;
    }

    private void CancelDismissTimer() {
        _ = Interlocked.Increment(ref _dismissGeneration);
        ITimer? toDispose = Interlocked.Exchange(ref _dismissTimer, null);
        toDispose?.Dispose();
    }

    private void OnStartOverClicked()
    {
        // Generated full-page forms put the guard above this wrapper. Custom forms can
        // nest the guard inside it. Arm the owning scope before Blazor invokes its lock.
        LifecycleRestartNavigation restart = AncestorRestart is { } ancestor
            && string.Equals(ancestor.GuardCorrelationId, _boundCorrelationId, StringComparison.Ordinal)
            ? ancestor
            : _descendantRestart;
        restart.Reload(Nav, _boundCorrelationId);
    }

    /// <summary>
    /// Story 13.3 VR-02 / AA10-07 — "cancel" for a field-mapped rejection withdraws the mapped card. The
    /// entered values and the linked field errors stay, and focus moves to the form's first editable
    /// control so it never falls to the document body when the pressed button unmounts.
    /// </summary>
    private async Task DismissMappedRejectionAsync() {
        _mappedRejectionDismissed = true;
        await FocusEditableFormAsync().ConfigureAwait(true);
    }

    private async Task FocusEditableFormAsync() {
        IJSObjectReference? module = null;
        try {
            module = await JS.InvokeAsync<IJSObjectReference>("import", FocusModulePath).ConfigureAwait(true);
            await module.InvokeVoidAsync("focusFirstEditableWithin", _wrapperElement).ConfigureAwait(true);
        }
        catch (JSDisconnectedException) {
        }
        catch (JSException) {
        }
        catch (InvalidOperationException) {
        }
        finally {
            if (module is not null) {
                await DisposeFocusModuleAsync(module).ConfigureAwait(true);
            }
        }
    }

    /// <summary>
    /// Story 13.3 VR-03 — "Return" goes back to the previous page in the browser history and never
    /// resubmits. It behaves like the browser Back button: the abandonment guard applies to in-app
    /// history navigation on a guarded form, and a back to another document is not guarded.
    /// </summary>
    private async Task ReturnToPreviousPageAsync() {
        try {
            await JS.InvokeVoidAsync("history.back").ConfigureAwait(true);
        }
        catch (JSDisconnectedException) {
        }
        catch (JSException) {
        }
        catch (InvalidOperationException) {
        }
    }

    /// <summary>
    /// Story 13.3 VR-03 — copies the support-safe error and documentation codes that the rejection
    /// details already show. Nothing else (payload, backend metadata, identifiers) is copied.
    /// </summary>
    private async Task CopySupportReferenceAsync() {
        CommandRejectionDetails? details = RejectionDetails;
        if (details is null) {
            return;
        }

        string reference = string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            Localizer["RejectionSupportReferenceTemplate"],
            details.ErrorCode,
            details.DocsCode);
        IJSObjectReference? module = null;
        bool copied = false;
        try {
            module = await JS.InvokeAsync<IJSObjectReference>("import", ClipboardModulePath).ConfigureAwait(true);
            string outcome = await module.InvokeAsync<string>("copyToClipboard", reference).ConfigureAwait(true);
            copied = string.Equals(outcome, "Success", StringComparison.Ordinal);
        }
        catch (JSDisconnectedException) {
        }
        catch (JSException) {
        }
        catch (InvalidOperationException) {
        }
        finally {
            if (module is not null) {
                await DisposeFocusModuleAsync(module).ConfigureAwait(true);
            }
        }

        if (_disposed == 0) {
            _supportReferenceCopied = copied;
        }
    }

    private static async ValueTask DisposeFocusModuleAsync(IJSObjectReference module) {
        try {
            await module.DisposeAsync().ConfigureAwait(true);
        }
        catch (JSDisconnectedException) {
        }
        catch (JSException) {
        }
        catch (InvalidOperationException) {
        }
    }

    /// <inheritdoc />
    public void Dispose() {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) {
            return;
        }
        UnbindCurrent();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() {
        Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

}
