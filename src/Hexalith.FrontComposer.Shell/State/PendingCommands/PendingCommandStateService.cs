using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.State.PendingCommands;

/// <summary>
/// Story 3.3 T4: bounded circuit-local pending command index. It records only framework metadata and
/// resolves terminal observations exactly once per ULID MessageId.
/// </summary>
public sealed class PendingCommandStateService : IPendingCommandStateService {
    internal bool IsScopeAvailable => EnforceScopeBoundary();
    private readonly object _gate = new();
    private readonly Dictionary<string, PendingCommandEntry> _byMessageId = new(StringComparer.Ordinal);
    private readonly Queue<string> _insertionOrder = new();
    private readonly Dictionary<string, ITimer> _acceptanceDeadlines = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _lifecycleConvergenceDeadlines = new(StringComparer.Ordinal);
    private readonly Queue<string> _lifecycleConvergenceOrder = new();
    private readonly FcShellOptions _options;
    private readonly ILifecycleStateService _lifecycle;
    private readonly IUserContextAccessor? _userContext;
    private readonly IValidatedPendingScope? _validatedScope;
    private readonly TimeProvider _time;
    private readonly ILogger<PendingCommandStateService> _logger;
    private (string? Tenant, string? User)? _scopeSnapshot;
    private bool _disposed;

    public event EventHandler? Changed;

    public PendingCommandStateService(
        IOptions<FcShellOptions> options,
        ILifecycleStateService lifecycle,
        TimeProvider? time = null,
        ILogger<PendingCommandStateService>? logger = null)
        : this(options, lifecycle, userContext: null, time, logger) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PendingCommandStateService"/> class without a validated
    /// pending scope. Kept for binary compatibility with 4.4 callers; the scope boundary then uses
    /// <paramref name="userContext"/> and still fails closed when it is missing.
    /// </summary>
    /// <param name="options">The Shell options.</param>
    /// <param name="lifecycle">The lifecycle state service.</param>
    /// <param name="userContext">The current user context, if any.</param>
    /// <param name="time">The time provider, or <see langword="null"/> for the system clock.</param>
    /// <param name="logger">The logger, if any.</param>
    public PendingCommandStateService(
        IOptions<FcShellOptions> options,
        ILifecycleStateService lifecycle,
        IUserContextAccessor? userContext,
        TimeProvider? time,
        ILogger<PendingCommandStateService>? logger)
        : this(options, lifecycle, userContext, time, logger, validatedScope: null) {
    }

    public PendingCommandStateService(
        IOptions<FcShellOptions> options,
        ILifecycleStateService lifecycle,
        IUserContextAccessor? userContext,
        TimeProvider? time = null,
        ILogger<PendingCommandStateService>? logger = null,
        IValidatedPendingScope? validatedScope = null) {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        _userContext = userContext;
        _validatedScope = validatedScope;
        _time = time ?? TimeProvider.System;
        _logger = logger ?? NullLogger<PendingCommandStateService>.Instance;
    }

    /// <inheritdoc />
    public PendingCommandRegistrationResult Register(PendingCommandRegistration registration) {
        ArgumentNullException.ThrowIfNull(registration);

        if (!TryNormalizeUlid(registration.MessageId, out string? canonicalMessageId, out string? reason)) {
            FrontComposerHotPathLog.PendingRegistrationMessageRejected(_logger, reason);
            return PendingCommandRegistrationResult.InvalidMessageId();
        }

        if (!TryNormalizeUlid(registration.CorrelationId, out string? canonicalCorrelationId, out reason)) {
            FrontComposerHotPathLog.PendingRegistrationCorrelationRejected(_logger, reason);
            return PendingCommandRegistrationResult.InvalidCorrelationId();
        }

        PendingCommandRegistration normalized = registration with {
            CorrelationId = canonicalCorrelationId,
            MessageId = canonicalMessageId,
        };

        PendingCommandEntry registered;
        PendingCommandEntry? evicted;
        List<PendingCommandEntry> evictionList;
        if (!EnforceScopeBoundary()) {
            return PendingCommandRegistrationResult.ScopeUnavailable();
        }

        lock (_gate) {
            // Validate and insert under one gate; an A acceptance cannot acquire B's snapshot.
            if (!IsScopeCurrentLocked()
                || (normalized.RequireOriginScope
                    && (normalized.OriginScope is null
                        || _scopeSnapshot is null
                        || !ScopeMatches(_scopeSnapshot.Value,
                            (normalized.OriginScope.Value.TenantId, normalized.OriginScope.Value.UserId))))) {
                return PendingCommandRegistrationResult.ScopeUnavailable();
            }

            if (_disposed) {
                return PendingCommandRegistrationResult.Disposed();
            }

            if (_byMessageId.TryGetValue(canonicalMessageId, out PendingCommandEntry? existing)) {
                if (!existing.HasSameFrameworkMetadata(normalized)) {
                    FrontComposerHotPathLog.PendingRegistrationMetadataConflict(
                        _logger,
                        canonicalMessageId);
                    return PendingCommandRegistrationResult.ConflictingMetadata(existing);
                }

                // P17 — surface terminal merges separately so generated forms can suppress
                // duplicate AcknowledgedAction dispatches after the resolver has already moved
                // the entry to a terminal state.
                return existing.Status != PendingCommandStatus.Pending
                    ? PendingCommandRegistrationResult.MergedTerminal(existing)
                    : PendingCommandRegistrationResult.Merged(existing);
            }

            DateTimeOffset acceptedLocallyAt = _time.GetUtcNow();
            PendingCommandEntry entry = new(
                CorrelationId: normalized.CorrelationId,
                MessageId: canonicalMessageId,
                CommandTypeName: normalized.CommandTypeName,
                ProjectionTypeName: normalized.ProjectionTypeName,
                LaneKey: normalized.LaneKey,
                EntityKey: normalized.EntityKey,
                ExpectedStatusSlot: normalized.ExpectedStatusSlot,
                PriorStatusSlot: normalized.PriorStatusSlot,
                SubmittedAt: normalized.SubmittedAt is { } submittedAt && submittedAt <= acceptedLocallyAt
                    ? submittedAt : acceptedLocallyAt,
                Status: PendingCommandStatus.Pending) {
                TargetSnapshot = normalized.TargetSnapshot,
                RegistrationScope = _scopeSnapshot is { } registrationScope
                    ? (registrationScope.Tenant!, registrationScope.User!)
                    : null,
            };

            _byMessageId.Add(entry.MessageId, entry);
            _insertionOrder.Enqueue(entry.MessageId);
            ScheduleAcceptanceDeadlineLocked(entry);

            // P3/P4 — eviction may need to drain more than one entry when the cap is exceeded by
            // bursts; the most-recently evicted entry is reported to the caller so the generated
            // form / summary can reflect the unresolved state.
            evictionList = DrainEvictionsLocked();
            evicted = evictionList.Count > 0 ? evictionList[^1] : null;
            registered = entry;
        }

        // P2-P4 — dispatch lifecycle on the calling thread (typically the renderer dispatcher for
        // form submissions) instead of an off-thread `ThreadPool.UnsafeQueueUserWorkItem`. The
        // previous off-thread dispatch broke when subscribers called StateHasChanged and dropped
        // ExecutionContext for AsyncLocal accessors.
        if (evictionList.Count > 0) {
            DispatchEvictedLifecycle(evictionList);
        }

        NotifyChanged();
        return PendingCommandRegistrationResult.Registered(registered, evicted);
    }

    /// <inheritdoc />
    public PendingCommandResolutionResult ResolveTerminal(PendingCommandTerminalObservation observation)
        => ResolveTerminalCore(observation, expectedEntry: null);

    /// <summary>Atomically resolves a terminal observation only if the captured entry still owns its MessageId.</summary>
    /// <remarks>Custom polling resolvers can use this operation to reject stale evidence after a scope reset or identity reuse.</remarks>
    public PendingCommandResolutionResult ResolveTerminalIfCurrent(
        PendingCommandTerminalObservation observation, PendingCommandEntry expectedEntry)
        => ResolveTerminalCore(observation, expectedEntry);

    /// <summary>Resolves the captured entry after a final admission check under the mutation lock.</summary>
    internal PendingCommandResolutionResult ResolveTerminalIfCurrent(
        PendingCommandTerminalObservation observation, PendingCommandEntry expectedEntry, Func<bool>? admit)
        => ResolveTerminalCore(observation, expectedEntry, admit);

    private PendingCommandResolutionResult ResolveTerminalCore(
        PendingCommandTerminalObservation observation, PendingCommandEntry? expectedEntry, Func<bool>? admit = null) {
        ArgumentNullException.ThrowIfNull(observation);

        if (!TryNormalizeUlid(observation.MessageId, out string? canonicalMessageId, out string? reason)) {
            FrontComposerHotPathLog.PendingTerminalRejected(_logger, reason);
            return PendingCommandResolutionResult.InvalidMessageId();
        }

        if (!EnforceScopeBoundary()) {
            return PendingCommandResolutionResult.UnknownMessageId();
        }

        PendingCommandEntry terminal;
        bool duplicate;

        lock (_gate) {
            if (!IsScopeCurrentLocked()) {
                return PendingCommandResolutionResult.UnknownMessageId();
            }

            if (_disposed) {
                return PendingCommandResolutionResult.Disposed();
            }

            if (!_byMessageId.TryGetValue(canonicalMessageId, out PendingCommandEntry? entry)) {
                FrontComposerHotPathLog.PendingTerminalUnknown(
                    _logger,
                    canonicalMessageId);
                return PendingCommandResolutionResult.UnknownMessageId();
            }
            if (expectedEntry is not null && !ReferenceEquals(expectedEntry, entry)) {
                return PendingCommandResolutionResult.UnknownMessageId();
            }

            duplicate = entry.Status != PendingCommandStatus.Pending;
            if (duplicate) {
                terminal = entry with {
                    DuplicateTerminalObservations = entry.DuplicateTerminalObservations + 1,
                };
            }
            else {
                DateTimeOffset terminalAt = _time.GetUtcNow();
                bool exhausted = terminalAt - entry.SubmittedAt >= TimeSpan.FromMilliseconds(_options.MaxPendingCommandPollingDurationMs);
                terminal = entry with {
                    Status = exhausted ? PendingCommandStatus.DegradedExhausted : MapStatus(observation.Outcome),
                    RejectionTitle = exhausted ? null : observation.RejectionTitle,
                    RejectionDetail = exhausted ? null : observation.RejectionDetail,
                    RejectionDataImpact = exhausted ? null : observation.RejectionDataImpact,
                    TerminalAt = terminalAt,
                };
            }

            // Pending readers stay behind this lock through the write. An admitted
            // observation can be ordered at this check relative to an epoch advance.
            if (admit is not null && !admit()) {
                return PendingCommandResolutionResult.UnknownMessageId();
            }
            _byMessageId[canonicalMessageId] = terminal;

            if (!duplicate) {
                CancelAcceptanceDeadlineLocked(canonicalMessageId);

                // P2-P6 — purge insertion order under the same lock that wrote the terminal status.
                // Releasing then re-acquiring the gate (the previous PurgeFromInsertionOrder call)
                // exposed a TOCTOU window where a concurrent Register could mutate _insertionOrder
                // between the unlock/relock pair and break FIFO eviction guarantees.
                PurgeFromInsertionOrderLocked(canonicalMessageId);
            }
        }

        if (duplicate) {
            // F27 — explicitly tag the duplicate path's activity with `outcome=duplicate_ignored`
            // so dashboards see a paired (operation, outcome) on every emitted span. Without
            // this, the activity carried only the constructor tags and looked unfinished.
            using Activity? duplicateActivity = FrontComposerTelemetry.StartPendingCommandOutcome(
                "duplicate_ignored",
                terminal.CommandTypeName,
                terminal.MessageId,
                terminal.CorrelationId);
            FrontComposerTelemetry.SetOutcome(duplicateActivity, "duplicate_ignored");
            _ = TryConvergeLifecycle(canonicalMessageId);
            NotifyChanged();
            return PendingCommandResolutionResult.DuplicateIgnored(terminal);
        }

        NotifyChanged();
        using Activity? activity = FrontComposerTelemetry.StartPendingCommandOutcome(
            terminal.Status.ToString(),
            terminal.CommandTypeName,
            terminal.MessageId,
            terminal.CorrelationId);
        if (!TryDispatchTerminalLifecycle(terminal, activity)) {
            EnqueueLifecycleConvergence(terminal);
            return PendingCommandResolutionResult.LifecycleDispatchFailed(terminal);
        }

        FrontComposerTelemetry.SetOutcome(activity, "resolved");
        return PendingCommandResolutionResult.Resolved(terminal);
    }

    /// <inheritdoc />
    public PendingCommandEntry? GetByMessageId(string messageId) {
        if (!EnforceScopeBoundary()) {
            return null;
        }
        // P14 — validate at the boundary; the dictionary throws on null but returns silently on
        // empty/whitespace which previously hid bugs.
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);

        if (!TryNormalizeUlid(messageId, out string? canonical, out _)) {
            return null;
        }

        lock (_gate) {
            if (_disposed || !IsScopeCurrentLocked()) {
                return null;
            }

            return _byMessageId.TryGetValue(canonical, out PendingCommandEntry? entry) ? entry : null;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<PendingCommandEntry> Snapshot() {
        if (!EnforceScopeBoundary()) {
            return [];
        }
        lock (_gate) {
            if (_disposed || !IsScopeCurrentLocked()) {
                return [];
            }

            return [.. _byMessageId.Values.OrderBy(static e => e.SubmittedAt)];
        }
    }

    internal (int Attempts, int Converged) ConvergeLifecycle(int maximumAttempts) {
        if (maximumAttempts <= 0) {
            return (0, 0);
        }

        List<string> candidates = SnapshotLifecycleConvergenceMessageIds(maximumAttempts);
        int attempts = 0;
        int converged = 0;
        foreach (string messageId in candidates) {
            if (!TryTakeLifecycleConvergence(messageId, out PendingCommandEntry? terminal, out DateTimeOffset deadline)) {
                continue;
            }

            attempts++;
            DateTimeOffset now;
            try {
                now = _time.GetUtcNow();
            }
            catch (Exception ex) when (ex is not OperationCanceledException) {
                FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                    _logger,
                    "ConvergenceClock",
                    terminal.MessageId,
                    ex.GetType().Name);
                RequeueLifecycleConvergence(terminal.MessageId, deadline);
                continue;
            }

            if (now > deadline) {
                FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                    _logger,
                    "ConvergenceExpired",
                    terminal.MessageId,
                    "DeadlineExceeded");
                continue;
            }

            if (TryDispatchTerminalLifecycle(terminal, activity: null)) {
                converged++;
            }
            else {
                RequeueLifecycleConvergence(terminal.MessageId, deadline);
            }
        }

        return (attempts, converged);
    }

    /// <inheritdoc />
    public void Clear(string reason) {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        List<PendingCommandEntry> outstanding;
        lock (_gate) {
            // P2 — explicit guard so racing Clear-after-Dispose does not surprise tests with a
            // mid-disposal flush.
            if (_disposed) {
                return;
            }

            outstanding = ClearLocked();
        }

        CompleteClear(outstanding, reason);
    }

    /// <inheritdoc />
    public void Dispose() {
        List<PendingCommandEntry> outstanding;
        lock (_gate) {
            if (_disposed) {
                return;
            }

            _disposed = true;
            CancelAllAcceptanceDeadlinesLocked();
            // P3 — outstanding pending commands cannot stay invisible after dispose; transition
            // each one to NeedsReview so any UI observer sees the unresolved tail.
            outstanding = [.. _byMessageId.Values.Where(static e => e.Status == PendingCommandStatus.Pending)];
            _byMessageId.Clear();
            _insertionOrder.Clear();
            _lifecycleConvergenceDeadlines.Clear();
            _lifecycleConvergenceOrder.Clear();
        }

        foreach (PendingCommandEntry entry in outstanding) {
            if (!DispatchNeedsReviewLifecycle(entry, "Dispose")) {
                break;
            }
        }
    }

    private List<PendingCommandEntry> DrainEvictionsLocked() {
        // The cap applies to PENDING entries only. Terminal entries (Confirmed / Rejected /
        // IdempotentConfirmed / NeedsReview) are immutable history and must remain visible to
        // Snapshot/FcPendingCommandSummary even after eviction (P3).
        int pendingCount = CountPendingLocked();
        List<PendingCommandEntry> evictedQueue = [];
        if (pendingCount <= _options.MaxPendingCommandEntries) {
            return evictedQueue;
        }

        // P4 — drain every excess entry, not just the first one.
        while (pendingCount > _options.MaxPendingCommandEntries
            && _insertionOrder.TryDequeue(out string? oldestMessageId)) {
            if (!_byMessageId.TryGetValue(oldestMessageId, out PendingCommandEntry? oldest)) {
                continue;
            }

            if (oldest.Status != PendingCommandStatus.Pending) {
                // Already terminal; not occupying a pending slot.
                continue;
            }

            PendingCommandEntry evicted = oldest with {
                Status = PendingCommandStatus.NeedsReview,
                WasEvicted = true,
                TerminalAt = _time.GetUtcNow(),
            };

            // P3 — re-insert the evicted record as terminal so Snapshot()/FcPendingCommandSummary
            // surfaces the unresolved tail; lifecycle dispatch happens after the caller exits the
            // gate (P2-P4 — synchronous on the calling thread, no off-thread queue).
            _byMessageId[evicted.MessageId] = evicted;
            CancelAcceptanceDeadlineLocked(evicted.MessageId);
            evictedQueue.Add(evicted);
            pendingCount--;
            FrontComposerHotPathLog.PendingEvictedUnresolved(
                _logger,
                evicted.MessageId);
        }

        return evictedQueue;
    }

    private int CountPendingLocked() {
        int count = 0;
        foreach (PendingCommandEntry entry in _byMessageId.Values) {
            if (entry.Status == PendingCommandStatus.Pending) {
                count++;
            }
        }

        return count;
    }

    private void DispatchEvictedLifecycle(IReadOnlyList<PendingCommandEntry> evicted) {
        foreach (PendingCommandEntry entry in evicted) {
            PendingCommandEntry? current;
            long? lifecycleGeneration;
            lock (_gate) {
                if (_disposed || !IsScopeCurrentLocked()) {
                    return;
                }

                current = _byMessageId.GetValueOrDefault(entry.MessageId);
                lifecycleGeneration = (_lifecycle as LifecycleStateService)?.ScopeGeneration;
            }

            if (current is not { Status: PendingCommandStatus.NeedsReview, WasEvicted: true }
                || !string.Equals(current.CorrelationId, entry.CorrelationId, StringComparison.Ordinal)) {
                FrontComposerHotPathLog.PendingEvictedDispatchSkipped(
                    _logger,
                    entry.MessageId,
                    current?.Status);
                continue;
            }

            if (!DispatchNeedsReviewLifecycle(entry, "Evicted", lifecycleGeneration)) {
                return;
            }
        }
    }

    private bool DispatchNeedsReviewLifecycle(PendingCommandEntry entry, string reason, long? lifecycleGeneration = null) {
        try {
            if (_lifecycle is LifecycleStateService concrete && lifecycleGeneration is { } generation) {
                return concrete.TryTransitionForScope(generation, entry.CorrelationId, CommandLifecycleState.NeedsReview,
                    entry.MessageId, idempotencyResolved: false, pendingTrackingCapacityExceeded: entry.WasEvicted);
            }

            _lifecycle.Transition(entry.CorrelationId, CommandLifecycleState.NeedsReview, entry.MessageId);
            return true;
        }
        catch (ObjectDisposedException) {
            // P2-P9 — the lifecycle service may have been disposed first during circuit teardown;
            // the rest of the iteration would only repeat the same warning per entry.
            FrontComposerHotPathLog.PendingLifecycleDisposed(
                _logger,
                reason);
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) {
            FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                _logger,
                reason,
                entry.MessageId,
                ex.GetType().Name);
            if (entry.WasEvicted) {
                EnqueueLifecycleConvergence(entry);
            }

            return true;
        }
    }

    private void EnqueueLifecycleConvergence(PendingCommandEntry terminal) {
        DateTimeOffset terminalAt = terminal.TerminalAt ?? terminal.SubmittedAt;
        DateTimeOffset deadline = AddMillisecondsSaturating(
            terminalAt,
            _options.MaxPendingCommandPollingDurationMs);
        RequeueLifecycleConvergence(terminal.MessageId, deadline);
    }

    private static DateTimeOffset AddMillisecondsSaturating(DateTimeOffset value, int milliseconds) {
        long deltaTicks = TimeSpan.FromMilliseconds(milliseconds).Ticks;
        long remainingTicks = Math.Min(
            DateTimeOffset.MaxValue.Ticks - value.Ticks,
            DateTimeOffset.MaxValue.UtcTicks - value.UtcTicks);
        return deltaTicks > remainingTicks
            ? DateTimeOffset.MaxValue
            : value.AddTicks(deltaTicks);
    }

    private void RequeueLifecycleConvergence(string messageId, DateTimeOffset deadline) {
        lock (_gate) {
            if (_disposed || _lifecycleConvergenceDeadlines.ContainsKey(messageId)) {
                return;
            }

            int capacity = Math.Max(1, _options.MaxPendingCommandEntries);
            while (_lifecycleConvergenceDeadlines.Count >= capacity
                && _lifecycleConvergenceOrder.TryDequeue(out string? oldest)) {
                if (_lifecycleConvergenceDeadlines.Remove(oldest)) {
                    FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                        _logger,
                        "ConvergenceOverflow",
                        oldest,
                        "CapacityExceeded");
                    break;
                }
            }

            _lifecycleConvergenceDeadlines.Add(messageId, deadline);
            _lifecycleConvergenceOrder.Enqueue(messageId);
        }
    }

    private bool TryConvergeLifecycle(string messageId) {
        if (!TryTakeLifecycleConvergence(messageId, out PendingCommandEntry? terminal, out DateTimeOffset deadline)) {
            return false;
        }

        DateTimeOffset now;
        try {
            now = _time.GetUtcNow();
        }
        catch (Exception ex) when (ex is not OperationCanceledException) {
            FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                _logger,
                "ConvergenceClock",
                messageId,
                ex.GetType().Name);
            RequeueLifecycleConvergence(messageId, deadline);
            return false;
        }

        if (now > deadline) {
            FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                _logger,
                "ConvergenceExpired",
                messageId,
                "DeadlineExceeded");
            return false;
        }

        if (TryDispatchTerminalLifecycle(terminal, activity: null)) {
            return true;
        }

        RequeueLifecycleConvergence(messageId, deadline);
        return false;
    }

    private List<string> SnapshotLifecycleConvergenceMessageIds(int maximumAttempts) {
        lock (_gate) {
            if (_disposed) {
                return [];
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<string>(Math.Min(maximumAttempts, _lifecycleConvergenceDeadlines.Count));
            foreach (string messageId in _lifecycleConvergenceOrder) {
                if (!_lifecycleConvergenceDeadlines.ContainsKey(messageId) || !seen.Add(messageId)) {
                    continue;
                }

                candidates.Add(messageId);
                if (candidates.Count == maximumAttempts) {
                    break;
                }
            }

            return candidates;
        }
    }

    private bool TryTakeLifecycleConvergence(
        string messageId,
        [NotNullWhen(true)] out PendingCommandEntry? terminal,
        out DateTimeOffset deadline) {
        lock (_gate) {
            if (!_lifecycleConvergenceDeadlines.Remove(messageId, out deadline)
                || !_byMessageId.TryGetValue(messageId, out terminal)
                || terminal.Status == PendingCommandStatus.Pending) {
                terminal = null;
                deadline = default;
                return false;
            }

            PurgeLifecycleConvergenceOrderLocked(messageId);
            return true;
        }
    }

    private bool TryDispatchTerminalLifecycle(PendingCommandEntry terminal, Activity? activity) {
        long? lifecycleGeneration;
        lock (_gate) {
            if (_disposed || !_byMessageId.TryGetValue(terminal.MessageId, out PendingCommandEntry? current)
                || current.Status != terminal.Status
                || !IsScopeCurrentLocked()) {
                return false;
            }

            lifecycleGeneration = (_lifecycle as global::Hexalith.FrontComposer.Shell.Services.Lifecycle.LifecycleStateService)?.ScopeGeneration;
        }

        return TryDispatchCurrentTerminalLifecycle(terminal, activity, lifecycleGeneration);
    }

    private bool TryDispatchCurrentTerminalLifecycle(PendingCommandEntry terminal, Activity? activity, long? lifecycleGeneration) {
        CommandLifecycleState lifecycleState = terminal.Status switch {
            PendingCommandStatus.Rejected => CommandLifecycleState.Rejected,
            PendingCommandStatus.NeedsReview => CommandLifecycleState.NeedsReview,
            PendingCommandStatus.IdempotentConfirmed => CommandLifecycleState.IdempotentConfirmed,
            PendingCommandStatus.Warning => CommandLifecycleState.Warning,
            PendingCommandStatus.DegradedExhausted => CommandLifecycleState.DegradedExhausted,
            _ => CommandLifecycleState.Confirmed,
        };
        bool idempotencyResolved = terminal.Status == PendingCommandStatus.IdempotentConfirmed;
        try {
            if (LifecycleMatches(terminal, lifecycleState)) {
                return true;
            }

            if (_lifecycle is global::Hexalith.FrontComposer.Shell.Services.Lifecycle.LifecycleStateService concrete && lifecycleGeneration is { } generation) {
                if (!concrete.TryTransitionForScope(generation, terminal.CorrelationId, lifecycleState, terminal.MessageId,
                    idempotencyResolved, pendingTrackingCapacityExceeded: terminal.WasEvicted)) {
                    return false;
                }
            }
            else {
                _lifecycle.Transition(terminal.CorrelationId, lifecycleState, terminal.MessageId, idempotencyResolved);
            }
            if (LifecycleMatches(terminal, lifecycleState)) {
                return true;
            }

            FrontComposerLog.PendingCommandLifecycleTerminalDispatchFailed(
                _logger,
                terminal.MessageId,
                terminal.Status.ToString(),
                "StateNotConverged");
            return false;
        }
        catch (Exception ex) {
            FrontComposerTelemetry.SetFailure(activity, ex.GetType().Name);
            FrontComposerLog.PendingCommandLifecycleTerminalDispatchFailed(
                _logger,
                terminal.MessageId,
                terminal.Status.ToString(),
                ex.GetType().Name);
            return false;
        }
    }

    private bool LifecycleMatches(PendingCommandEntry terminal, CommandLifecycleState lifecycleState) =>
        _lifecycle.GetState(terminal.CorrelationId) == lifecycleState
        && string.Equals(
            _lifecycle.GetMessageId(terminal.CorrelationId),
            terminal.MessageId,
            StringComparison.Ordinal);

    private void NotifyChanged() {
        EventHandler? changed = Changed;
        if (changed is null) {
            return;
        }

        foreach (EventHandler handler in changed.GetInvocationList().Cast<EventHandler>()) {
            try {
                handler(this, EventArgs.Empty);
            }
            catch (Exception ex) {
                FrontComposerHotPathLog.PendingLifecycleDispatchFailed(
                    _logger,
                    "StateNotification",
                    "redacted",
                    ex.GetType().Name);
            }
        }
    }

    private bool EnforceScopeBoundary() {

        List<PendingCommandEntry>? outstanding = null;
        lock (_gate) {
            if (_disposed) {
                return false;
            }

            // P2-P8 — read tenant/user inside the lock so a concurrent transition cannot mutate
            // the values between the read and the snapshot comparison.
            (string? Tenant, string? User) current;
            try {
                current = _validatedScope is null
                    ? (_userContext?.TenantId, _userContext?.UserId)
                    : _validatedScope.Current() is { } validated
                        ? (validated.TenantId, validated.UserId)
                        : (null, null);
            }
            catch (Exception) {
                // An unavailable accessor is an unknown scope. Fail closed and clear any
                // prior-scope entries before another read or registration can proceed.
                current = (null, null);
            }

            // P2-P7 — fail-closed on missing tenant/user. (null, null) must NEVER be cached as a
            // baseline; otherwise the first real (tenant, user) value looks like a "transition"
            // and flushes legitimate pending state. memory:feedback_tenant_isolation_fail_closed.
            bool currentIsValid = !string.IsNullOrWhiteSpace(current.Tenant)
                && !string.IsNullOrWhiteSpace(current.User);
            if (!currentIsValid) {
                // If we previously held a valid scope, this is a transition out — flush.
                bool needsClear = _scopeSnapshot is not null;
                _scopeSnapshot = null;
                if (needsClear) {
                    outstanding = ClearLocked();
                }
            }
            else if (_scopeSnapshot is null) {
                _scopeSnapshot = current;
                return true;
            }
            else {
                bool needsClear = !ScopeMatches(_scopeSnapshot.Value, current);
                if (needsClear) {
                    _scopeSnapshot = current;
                    outstanding = ClearLocked();
                }
            }
        }

        if (outstanding is not null) {
            FrontComposerHotPathLog.PendingScopeTransition(_logger);
            CompleteClear(outstanding, "TenantOrUserTransition");
        }

        return _scopeSnapshot is not null;
    }

    private List<PendingCommandEntry> ClearLocked() {
        List<PendingCommandEntry> outstanding =
            [.. _byMessageId.Values.Where(static entry => entry.Status == PendingCommandStatus.Pending)];
        CancelAllAcceptanceDeadlinesLocked();
        _byMessageId.Clear();
        _insertionOrder.Clear();
        _lifecycleConvergenceDeadlines.Clear();
        _lifecycleConvergenceOrder.Clear();
        return outstanding;
    }

    private void CancelAcceptanceDeadlineLocked(string messageId) {
        if (_acceptanceDeadlines.Remove(messageId, out ITimer? deadline)) {
            deadline.Dispose();
        }
    }

    private void ScheduleAcceptanceDeadlineLocked(PendingCommandEntry entry) {
        CancelAcceptanceDeadlineLocked(entry.MessageId);
        TimeSpan duration = TimeSpan.FromMilliseconds(Math.Max(1, _options.MaxPendingCommandPollingDurationMs));
        TimeSpan remaining = duration - (_time.GetUtcNow() - entry.SubmittedAt);
        // A producer without a usable clock can supply a future anchor. Recheck within the
        // configured budget instead of passing an unsupported multi-year due time to ITimer.
        TimeSpan due = remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining < duration ? remaining : duration;
        _acceptanceDeadlines[entry.MessageId] = _time.CreateTimer(_ => ExpireAcceptedEntry(entry),
            null, due, Timeout.InfiniteTimeSpan);
    }

    private void ExpireAcceptedEntry(PendingCommandEntry entry) {
        if (!EnforceScopeBoundary()) {
            return;
        }
        lock (_gate) {
            if (_disposed || !IsScopeCurrentLocked()
                || !_byMessageId.TryGetValue(entry.MessageId, out PendingCommandEntry? current)
                || !ReferenceEquals(current, entry)) {
                return;
            }
            if (_time.GetUtcNow() - entry.SubmittedAt < TimeSpan.FromMilliseconds(_options.MaxPendingCommandPollingDurationMs)) {
                ScheduleAcceptanceDeadlineLocked(entry);
                return;
            }
        }
        // The captured accepted record, rather than a reused MessageId, owns this deadline.
        _ = ResolveTerminalCore(new(entry.MessageId, PendingCommandTerminalOutcome.DegradedExhausted), entry);
    }

    private void CancelAllAcceptanceDeadlinesLocked() {
        foreach (ITimer deadline in _acceptanceDeadlines.Values) {
            deadline.Dispose();
        }
        _acceptanceDeadlines.Clear();
    }

    private void CompleteClear(List<PendingCommandEntry> outstanding, string reason) {
        // Dispatch lifecycle transitions OUTSIDE the gate to avoid deadlocking with subscribers
        // who synchronously call back into this service.
        foreach (PendingCommandEntry entry in outstanding) {
            if (!DispatchNeedsReviewLifecycle(entry, "Clear")) {
                break;
            }
        }

        FrontComposerHotPathLog.PendingStateCleared(
            _logger,
            reason,
            outstanding.Count);
        NotifyChanged();
    }

    private static bool ScopeMatches((string? Tenant, string? User) a, (string? Tenant, string? User) b)
        => string.Equals(a.Tenant, b.Tenant, StringComparison.Ordinal)
            && string.Equals(a.User, b.User, StringComparison.Ordinal);

    // Call only while holding _gate, after EnforceScopeBoundary has run outside it.
    private bool IsScopeCurrentLocked() {
        if (_scopeSnapshot is not { } snapshot) {
            return false;
        }

        try {
            (string? Tenant, string? User) current = _validatedScope is null
                ? (_userContext?.TenantId, _userContext?.UserId)
                : _validatedScope.Current() is { } validated
                    ? (validated.TenantId, validated.UserId)
                    : (null, null);
            return ScopeMatches(snapshot, current);
        }
        catch (Exception ex) when (!global::Hexalith.FrontComposer.Shell.Services.ExceptionGuard.IsFatal(ex)) {
            return false;
        }
    }

    /// <summary>P2-P6 — must be invoked while holding <see cref="_gate"/>; the queue rebuild and the terminal-status write must be in the same critical section.</summary>
    private void PurgeFromInsertionOrderLocked(string messageId) {
        // The Queue<string> does not support O(1) removal; rebuild on demand. Cost is bounded by
        // MaxPendingCommandEntries and only paid on terminal resolution.
        if (_insertionOrder.Count == 0) {
            return;
        }

        int original = _insertionOrder.Count;
        for (int i = 0; i < original; i++) {
            if (!_insertionOrder.TryDequeue(out string? candidate)) {
                break;
            }

            if (string.Equals(candidate, messageId, StringComparison.Ordinal)) {
                continue;
            }

            _insertionOrder.Enqueue(candidate);
        }
    }

    private void PurgeLifecycleConvergenceOrderLocked(string messageId) {
        int original = _lifecycleConvergenceOrder.Count;
        for (int i = 0; i < original; i++) {
            if (!_lifecycleConvergenceOrder.TryDequeue(out string? candidate)) {
                break;
            }

            if (!string.Equals(candidate, messageId, StringComparison.Ordinal)
                && _lifecycleConvergenceDeadlines.ContainsKey(candidate)) {
                _lifecycleConvergenceOrder.Enqueue(candidate);
            }
        }
    }

    private static PendingCommandStatus MapStatus(PendingCommandTerminalOutcome outcome) =>
        outcome switch {
            PendingCommandTerminalOutcome.Confirmed => PendingCommandStatus.Confirmed,
            PendingCommandTerminalOutcome.Rejected => PendingCommandStatus.Rejected,
            PendingCommandTerminalOutcome.IdempotentConfirmed => PendingCommandStatus.IdempotentConfirmed,
            PendingCommandTerminalOutcome.NeedsReview => PendingCommandStatus.NeedsReview,
            PendingCommandTerminalOutcome.Warning => PendingCommandStatus.Warning,
            PendingCommandTerminalOutcome.DegradedExhausted => PendingCommandStatus.DegradedExhausted,
            _ => PendingCommandStatus.NeedsReview,
        };

    /// <summary>
    /// DN7 — delegate ULID validation to NUlid so Crockford overflow encodings are rejected. The
    /// canonical form stored in <c>_byMessageId</c> collapses equivalent input casing.
    /// </summary>
    private static bool TryNormalizeUlid(
        [NotNullWhen(true)] string? value,
        [NotNullWhen(true)] out string? canonical,
        [NotNullWhen(false)] out string? reason) {
        if (string.IsNullOrWhiteSpace(value)) {
            canonical = null;
            reason = "empty";
            return false;
        }

        string candidate = value.ToUpperInvariant();
        if (!NUlid.Ulid.TryParse(candidate, out NUlid.Ulid parsed)) {
            canonical = null;
            reason = "invalid-ulid";
            return false;
        }

        canonical = parsed.ToString();
        if (!string.Equals(candidate, canonical, StringComparison.Ordinal)) {
            canonical = null;
            reason = "non-canonical-ulid";
            return false;
        }

        reason = null;
        return true;
    }
}
