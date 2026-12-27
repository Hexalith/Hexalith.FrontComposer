using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Services.Lifecycle;

/// <summary>
/// Story 2-3 — scoped cross-command correlation-keyed lifecycle state index (ADR-017). Bridges forward
/// typed Fluxor actions via <see cref="Transition(string, CommandLifecycleState, string?)"/>; consumers
/// <see cref="Subscribe(string, System.Action{CommandLifecycleTransition})"/> to a CorrelationId to observe
/// transitions. Enforces the five-state machine, exactly-one-outcome invariant (FR30), and deterministic
/// duplicate detection (FR36) via a bounded LRU of seen MessageIds.
/// </summary>
public sealed class LifecycleStateService : ILifecycleStateService, IAsyncDisposable {
    /// <summary>
    /// Decision D20 singleton-resolve guard (Winston review 2026-04-16). Detects mis-registration as
    /// <see cref="Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton"/> — two instances
    /// for the same scope provider trips the constructor throw. <see cref="ConditionalWeakTable{TKey, TValue}"/>
    /// lets GC reclaim the entry when the scope is collected.
    /// </summary>
    private static readonly ConditionalWeakTable<IServiceProvider, LifecycleStateService> _perScope = [];

    private readonly ConcurrentDictionary<string, LifecycleEntry> _entries = new(StringComparer.Ordinal);
    private readonly object _scopeGate = new();
    private long _scopeGeneration;
    internal long ScopeGeneration => Volatile.Read(ref _scopeGeneration);

    /// <summary>Signals mounted consumers when their captured lifecycle scope has been retired.</summary>
    internal event Action<long>? ScopeReset;

    /// <summary>
    /// Per-correlation subscriber lists (Decision D6). Mutated only via
    /// <see cref="ImmutableInterlocked"/> so concurrent Subscribe/Dispose races cannot lose updates.
    /// </summary>
    private ImmutableDictionary<string, ImmutableList<Subscription>> _subs =
        ImmutableDictionary<string, ImmutableList<Subscription>>.Empty.WithComparers(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, byte> _seenMessageIds = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _seenOrder = new();
    private readonly object _seenLock = new();

    private readonly TimeProvider _time;
    private readonly LifecycleOptions _options;
    private readonly ILogger<LifecycleStateService> _logger;
    private readonly ActivitySource _activitySource;

    private int _disposed;

    public LifecycleStateService(
        IOptions<LifecycleOptions> options,
        TimeProvider? time = null,
        ILogger<LifecycleStateService>? logger = null)
        : this(options, time, logger, activitySource: null) {
    }

    /// <summary>
    /// Initializes a new instance with an explicit <see cref="ActivitySource"/> for deterministic
    /// telemetry isolation.
    /// </summary>
    internal LifecycleStateService(
        IOptions<LifecycleOptions> options,
        TimeProvider? time,
        ILogger<LifecycleStateService>? logger,
        ActivitySource? activitySource) {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _time = time ?? TimeProvider.System;
        _logger = logger ?? NullLogger<LifecycleStateService>.Instance;
        _activitySource = activitySource ?? FrontComposerTelemetry.Source;
    }

    /// <summary>
    /// Constructor with an <see cref="IServiceProvider"/> scope for the Decision D20 singleton-resolve
    /// guard. DI wires this overload when the service is resolved from a scope, so two resolves against
    /// the same scope provider raise <see cref="InvalidOperationException"/> with a Fix-framed message.
    /// </summary>
    public LifecycleStateService(
        IServiceProvider scopeProvider,
        IOptions<LifecycleOptions> options,
        TimeProvider? time = null,
        ILogger<LifecycleStateService>? logger = null)
        : this(options, time, logger) {
        if (scopeProvider is null) {
            return;
        }

        if (_perScope.TryGetValue(scopeProvider, out _)) {
            throw new InvalidOperationException(
                "LifecycleStateService must be registered as Scoped, not Singleton. " +
                "Fix: services.TryAddScoped<ILifecycleStateService, LifecycleStateService>()");
        }

        _perScope.Add(scopeProvider, this);
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(string correlationId, Action<CommandLifecycleTransition> onTransition) {
        ArgumentNullException.ThrowIfNull(correlationId);
        ArgumentNullException.ThrowIfNull(onTransition);
        ThrowIfDisposed();

        Subscription subscription = new(correlationId, onTransition);

        _ = ImmutableInterlocked.AddOrUpdate(
            ref _subs,
            correlationId,
            _ => ImmutableList.Create(subscription),
            (_, existing) => existing.Add(subscription));

        if (_entries.TryGetValue(correlationId, out LifecycleEntry? entry)) {
            CommandLifecycleState current;
            string? messageId;
            DateTimeOffset originalAt;
            bool idempotencyResolved;
            bool pendingTrackingCapacityExceeded;
            lock (entry) {
                current = entry.State;
                messageId = entry.MessageId;
                originalAt = current is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing or CommandLifecycleState.Degraded
                    ? entry.AcceptedAt ?? entry.OriginalTransitionAt
                    : entry.OriginalTransitionAt;
                idempotencyResolved = entry.IdempotencyResolved;
                pendingTrackingCapacityExceeded = entry.PendingTrackingCapacityExceeded;
            }

            try {
                onTransition(new CommandLifecycleTransition(
                    CorrelationId: correlationId,
                    PreviousState: CommandLifecycleState.Idle,
                    NewState: current,
                    MessageId: messageId,
                    TimestampUtc: _time.GetUtcNow(),
                    LastTransitionAt: originalAt,
                    IdempotencyResolved: idempotencyResolved) {
                    PendingTrackingCapacityExceeded = pendingTrackingCapacityExceeded,
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException) {
                FrontComposerHotPathLog.LifecycleReplayCallbackFaulted(
                    _logger,
                    correlationId,
                    ex.GetType().Name);
            }
        }

        return new Unsubscriber(this, subscription);
    }

    /// <inheritdoc/>
    public CommandLifecycleState GetState(string correlationId) {
        ArgumentNullException.ThrowIfNull(correlationId);

        if (_entries.TryGetValue(correlationId, out LifecycleEntry? entry)) {
            lock (entry) {
                return entry.State;
            }
        }

        return CommandLifecycleState.Idle;
    }

    /// <inheritdoc/>
    public string? GetMessageId(string correlationId) {
        ArgumentNullException.ThrowIfNull(correlationId);

        if (_entries.TryGetValue(correlationId, out LifecycleEntry? entry)) {
            lock (entry) {
                return entry.MessageId;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetActiveCorrelationIds() => [.. _entries.Keys];

    /// <inheritdoc/>
    public void Transition(string correlationId, CommandLifecycleState newState, string? messageId = null)
        => Transition(correlationId, newState, messageId, idempotencyResolved: false);

    /// <inheritdoc/>
    public void Transition(
        string correlationId,
        CommandLifecycleState newState,
        string? messageId,
        bool idempotencyResolved) {
        ArgumentNullException.ThrowIfNull(correlationId);
        ThrowIfDisposed();
        _ = TryTransitionForScope(ScopeGeneration, correlationId, newState, messageId, idempotencyResolved);
    }

    /// <summary>Applies an accepted observation without replacing its original transport timestamp.</summary>
    /// <param name="correlationId">The caller-side correlation key.</param>
    /// <param name="newState">The observed lifecycle state.</param>
    /// <param name="messageId">The original accepted MessageId.</param>
    /// <param name="observedAt">The first proven acceptance time.</param>
    public void TransitionObserved(string correlationId, CommandLifecycleState newState, string? messageId, DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(correlationId);
        ThrowIfDisposed();
        _ = TryTransitionForScope(ScopeGeneration, correlationId, newState, messageId, false, observedAt);
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            ThrowDisposed();
        }

        static void ThrowDisposed() => throw new ObjectDisposedException(nameof(LifecycleStateService));
    }

    /// <summary>Transitions only while the scope captured by the caller is still current.</summary>
    internal bool TryTransitionForScope(
        long originatingGeneration,
        string correlationId,
        CommandLifecycleState newState,
        string? messageId,
        bool idempotencyResolved,
        DateTimeOffset? observedAt = null,
        bool pendingTrackingCapacityExceeded = false) {
        CommandLifecycleTransition? transition;
        lock (_scopeGate) {
            if (Volatile.Read(ref _disposed) != 0 || originatingGeneration != _scopeGeneration) {
                return false;
            }

            transition = TransitionInScope(correlationId, newState, messageId, idempotencyResolved, observedAt, pendingTrackingCapacityExceeded);
        }

        if (transition is not null && Volatile.Read(ref _scopeGeneration) == originatingGeneration) {
            PublishTransition(transition, originatingGeneration);
        }

        return true;
    }

    /// <summary>Clears the correlation index and replay when the circuit scope changes.</summary>
    internal void ResetScope() {
        long generation;
        lock (_scopeGate) {
            generation = ++_scopeGeneration;
            _entries.Clear();
            _subs = ImmutableDictionary<string, ImmutableList<Subscription>>.Empty.WithComparers(StringComparer.Ordinal);
            _seenMessageIds.Clear();
            while (_seenOrder.TryDequeue(out _)) { }
        }
        // Call outside the gate: subscribers may dispose and query this service.
        if (ScopeReset is { } callbacks)
        {
            foreach (Action<long> callback in callbacks.GetInvocationList().Cast<Action<long>>())
            {
                try
                {
                    callback(generation);
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
                {
                    // A removed UI subscriber cannot keep another old-scope view mounted.
                }
            }
        }
    }

    private CommandLifecycleTransition? TransitionInScope(
        string correlationId,
        CommandLifecycleState newState,
        string? messageId,
        bool idempotencyResolved,
        DateTimeOffset? observedAt,
        bool pendingTrackingCapacityExceeded) {

        DateTimeOffset now = _time.GetUtcNow();
        bool entryExistedBefore = _entries.TryGetValue(correlationId, out _);
        bool crossCorrelationCollision = messageId is not null
            && !entryExistedBefore
            && _seenMessageIds.ContainsKey(messageId);

        if (crossCorrelationCollision) {
            FrontComposerHotPathLog.LifecycleCrossCorrelationDuplicate(
                _logger,
                correlationId,
                messageId);
        }

        LifecycleEntry entry = _entries.GetOrAdd(
            correlationId,
            static (_, ctx) => new LifecycleEntry {
                State = CommandLifecycleState.Idle,
                OriginalTransitionAt = ctx.now,
                LastUpdated = ctx.now,
            },
            (now, correlationId));

        CommandLifecycleState previous;
        CommandLifecycleState applied;
        bool isTerminalFirstEntry;
        bool computedIdempotencyResolved;
        bool dropped;
        DateTimeOffset originalAt;

        lock (entry) {
            previous = entry.State;

            // Optional accepted-body recovery can arrive after active progress. Enrich
            // missing identity without regressing progress, replaying speech, or moving
            // the acceptance anchor. Every terminal remains fully unchanged.
            if ((newState is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing)
                && previous is CommandLifecycleState.Syncing or CommandLifecycleState.Degraded) {
                if (entry.MessageId is null && messageId is not null) {
                    entry.MessageId = messageId;
                    RecordMessageId(messageId);
                    return new CommandLifecycleTransition(
                        correlationId, previous, previous, messageId, now,
                        entry.AcceptedAt ?? entry.OriginalTransitionAt, IdempotencyResolved: false);
                }
                return null;
            }

            if (!IsValidTransition(previous, newState)) {
                FrontComposerHotPathLog.LifecycleInvalidTransition(
                    _logger,
                    correlationId,
                    previous,
                    newState,
                    messageId);
                return null;
            }

            if (!entryExistedBefore && previous == CommandLifecycleState.Idle
                && newState != CommandLifecycleState.Submitting
                && newState != CommandLifecycleState.Idle) {
                FrontComposerHotPathLog.LifecycleMissingSubmitted(
                    _logger,
                    correlationId,
                    newState);
            }

            applied = newState;
            entry.State = newState;
            if (previous != newState) {
                entry.PendingTrackingCapacityExceeded = pendingTrackingCapacityExceeded
                    && newState == CommandLifecycleState.NeedsReview;
            }
            entry.LastUpdated = now;
            entry.OriginalTransitionAt = now;
            if (newState is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing or CommandLifecycleState.Degraded)
            {
                entry.AcceptedAt ??= observedAt ?? now;
            }
            originalAt = newState is CommandLifecycleState.Acknowledged or CommandLifecycleState.Syncing or CommandLifecycleState.Degraded
                ? entry.AcceptedAt!.Value : now;
            if (messageId is not null) {
                entry.MessageId = messageId;
            }

            if (newState == CommandLifecycleState.Idle) {
                entry.MessageId = null;
                entry.OutcomeNotifications = 0;
                entry.AcceptedAt = null;
                entry.IdempotencyResolved = false;
            }

            if (IsTerminal(newState)) {
                int prior = Interlocked.CompareExchange(ref entry.OutcomeNotifications, 1, 0);
                isTerminalFirstEntry = prior == 0;
                computedIdempotencyResolved = !isTerminalFirstEntry;
                if (isTerminalFirstEntry)
                {
                    entry.IdempotencyResolved = idempotencyResolved || newState == CommandLifecycleState.IdempotentConfirmed;
                }
                // Decision D8 — duplicate terminal for same CorrelationId is silently absorbed
                // (no second outcome notification). FR30 "≤1 user-visible outcome" invariant.
                dropped = prior != 0 && previous == newState;
            }
            else {
                isTerminalFirstEntry = false;
                computedIdempotencyResolved = false;
                dropped = false;
            }
        }

        if (dropped) {
            return null;
        }

        if (messageId is not null) {
            RecordMessageId(messageId);
        }

        // P8 — caller-supplied flag wins over the auto-detected duplicate-terminal flag so the
        // pending-command resolver can mark IdempotentConfirmed outcomes as already-applied even
        // on the first observed terminal for this correlation.
        bool effectiveIdempotencyResolved = computedIdempotencyResolved || idempotencyResolved
            || newState == CommandLifecycleState.IdempotentConfirmed;

        return new CommandLifecycleTransition(
            CorrelationId: correlationId,
            PreviousState: previous,
            NewState: applied,
            MessageId: messageId ?? entry.MessageId,
            TimestampUtc: now,
            LastTransitionAt: originalAt,
            IdempotencyResolved: effectiveIdempotencyResolved) {
            PendingTrackingCapacityExceeded = pendingTrackingCapacityExceeded && applied == CommandLifecycleState.NeedsReview,
        };
    }

    private void PublishTransition(CommandLifecycleTransition transition, long originatingGeneration) {
        CommandLifecycleState applied = transition.NewState;
        string correlationId = transition.CorrelationId;
        bool effectiveIdempotencyResolved = transition.IdempotencyResolved;
        // F33 — InvokeSubscribers must run INSIDE the lifecycle activity scope so any
        // subscriber-initiated work (DOM dispatch, follow-on queries, etc.) nests correctly
        // under Activity.Current. The previous layout disposed the activity at method exit
        // but logically delimited the span around just the in-process transition.
        // F09 / 11.18c Decision 2 — digest CorrelationId / MessageId at the log boundary so
        // TransitionObserved joins HotPath lifecycle events on the same opaque sha256 key.
        using Activity? activity = FrontComposerTelemetry.StartLifecycleTransition(
            _activitySource,
            applied.ToString(),
            correlationId,
            transition.MessageId,
            effectiveIdempotencyResolved);
        // Join key with HotPath lifecycle events: same opaque sha256 digest (Decision 2).
        // 11.21 — the two sha256 digests are only computed when the Information level is enabled.
        if (_logger.IsEnabled(LogLevel.Information)) {
            string correlationIdDigest = FrontComposerLogPseudonymizer.Pseudonymize(correlationId);
            string messageIdDigest = FrontComposerLogPseudonymizer.Pseudonymize(transition.MessageId);
            string appliedState = applied.ToString();
            FrontComposerLog.LifecycleTransitionObserved(
                _logger,
                correlationIdDigest,
                messageIdDigest,
                appliedState,
                effectiveIdempotencyResolved);
        }

        InvokeSubscribers(correlationId, transition, originatingGeneration);
    }

    private void InvokeSubscribers(string correlationId, CommandLifecycleTransition transition, long originatingGeneration) {
        ImmutableDictionary<string, ImmutableList<Subscription>> subs = _subs;
        if (!subs.TryGetValue(correlationId, out ImmutableList<Subscription>? snapshot) || snapshot.Count == 0) {
            return;
        }

        foreach (Subscription sub in snapshot) {
            if (Volatile.Read(ref sub.Disposed) != 0 || Volatile.Read(ref _scopeGeneration) != originatingGeneration) {
                continue;
            }

            try {
                sub.Callback(transition);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) {
                FrontComposerHotPathLog.LifecycleSubscriberFaulted(
                    _logger,
                    correlationId,
                    transition.NewState,
                    ex.GetType().Name);
            }
        }
    }

    private void RecordMessageId(string messageId) {
        if (!_seenMessageIds.TryAdd(messageId, 0)) {
            return;
        }

        _seenOrder.Enqueue(messageId);

        if (_seenMessageIds.Count <= _options.MessageIdCacheCapacity) {
            return;
        }

        lock (_seenLock) {
            while (_seenMessageIds.Count > _options.MessageIdCacheCapacity
                && _seenOrder.TryDequeue(out string? oldest)) {
                _ = _seenMessageIds.TryRemove(oldest, out _);
                FrontComposerHotPathLog.LifecycleMessageCacheEvicted(_logger, oldest);
            }
        }
    }

    private static bool IsTerminal(CommandLifecycleState state) =>
        state is CommandLifecycleState.Confirmed or CommandLifecycleState.Rejected
            or CommandLifecycleState.IdempotentConfirmed or CommandLifecycleState.NeedsReview
            or CommandLifecycleState.Warning or CommandLifecycleState.DegradedExhausted;

    private static bool IsValidTransition(CommandLifecycleState from, CommandLifecycleState to) {
        if (IsTerminal(from)) {
            return false;
        }

        if (to == CommandLifecycleState.Idle) {
            return true;
        }

        if (from == to) {
            return true;
        }

        return from switch {
            CommandLifecycleState.Idle => to == CommandLifecycleState.Submitting,
            CommandLifecycleState.Submitting => to is CommandLifecycleState.Acknowledged
                or CommandLifecycleState.Syncing
                or CommandLifecycleState.Confirmed
                or CommandLifecycleState.Rejected
                or CommandLifecycleState.IdempotentConfirmed
                or CommandLifecycleState.NeedsReview
                or CommandLifecycleState.Warning
                or CommandLifecycleState.DegradedExhausted,
            CommandLifecycleState.Acknowledged => to is CommandLifecycleState.Syncing
                or CommandLifecycleState.Confirmed
                or CommandLifecycleState.Rejected
                or CommandLifecycleState.IdempotentConfirmed
                or CommandLifecycleState.NeedsReview
                or CommandLifecycleState.Warning
                or CommandLifecycleState.Degraded
                or CommandLifecycleState.DegradedExhausted,
            CommandLifecycleState.Syncing => to is CommandLifecycleState.Confirmed
                or CommandLifecycleState.Rejected
                or CommandLifecycleState.IdempotentConfirmed
                or CommandLifecycleState.NeedsReview
                or CommandLifecycleState.Warning
                or CommandLifecycleState.Degraded
                or CommandLifecycleState.DegradedExhausted,
            CommandLifecycleState.Degraded => to is CommandLifecycleState.Confirmed
                or CommandLifecycleState.Rejected
                or CommandLifecycleState.IdempotentConfirmed
                or CommandLifecycleState.NeedsReview
                or CommandLifecycleState.Warning
                or CommandLifecycleState.DegradedExhausted,
            CommandLifecycleState.Confirmed => false,
            CommandLifecycleState.Rejected => false,
            _ => false,
        };
    }

    /// <inheritdoc/>
    public void Dispose() {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) {
            return;
        }

        _entries.Clear();
        _subs = ImmutableDictionary<string, ImmutableList<Subscription>>.Empty.WithComparers(StringComparer.Ordinal);
        _seenMessageIds.Clear();
        while (_seenOrder.TryDequeue(out _)) { }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync() {
        Dispose();
        return ValueTask.CompletedTask;
    }

    internal sealed class LifecycleEntry {
        public CommandLifecycleState State;
        public string? MessageId;
        public DateTimeOffset LastUpdated;
        public DateTimeOffset OriginalTransitionAt;
        public DateTimeOffset? AcceptedAt;
        public int OutcomeNotifications;
        public bool IdempotencyResolved;
        public bool PendingTrackingCapacityExceeded;
    }

    internal sealed class Subscription {
        public readonly string CorrelationId;
        public readonly Action<CommandLifecycleTransition> Callback;
        public int Disposed;

        public Subscription(string correlationId, Action<CommandLifecycleTransition> callback) {
            CorrelationId = correlationId;
            Callback = callback;
        }
    }

    private sealed class Unsubscriber : IDisposable {
        private readonly LifecycleStateService _service;
        private readonly Subscription _subscription;
        private int _disposed;

        public Unsubscriber(LifecycleStateService service, Subscription subscription) {
            _service = service;
            _subscription = subscription;
        }

        public void Dispose() {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) {
                return;
            }

            Volatile.Write(ref _subscription.Disposed, 1);

            _ = ImmutableInterlocked.Update(
                ref _service._subs,
                static (dict, sub) => {
                    if (!dict.TryGetValue(sub.CorrelationId, out ImmutableList<Subscription>? list)) {
                        return dict;
                    }

                    ImmutableList<Subscription> next = list.Remove(sub);
                    return next.IsEmpty
                        ? dict.Remove(sub.CorrelationId)
                        : dict.SetItem(sub.CorrelationId, next);
                },
                _subscription);
        }
    }
}
