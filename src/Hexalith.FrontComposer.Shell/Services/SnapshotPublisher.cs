namespace Hexalith.FrontComposer.Shell.Services;

/// <summary>
/// Scoped replayable snapshot pub/sub primitive (Story 11.15, M19 cluster 5). Consolidates the
/// handler-list / current-and-replay / per-subscriber fault-isolation / idempotent-unsubscribe
/// mechanics that <c>ProjectionConnectionStateService</c> and
/// <c>ReconnectionReconciliationStateService</c> previously hand-rolled as near-identical copies, so
/// those behaviors are defined once and reused by both.
/// </summary>
/// <remarks>
/// <para>
/// Owner transition rules run atomically in <see cref="Apply"/>. The optional delivery callback
/// runs outside the state lock and lets an owner log or open a telemetry scope before fan-out.
/// </para>
/// <para>
/// Accepted snapshots reserve delivery in advancement order. One caller drains ready deliveries
/// outside the state lock, so concurrent and reentrant advances can finish queuing without overtaking
/// an earlier notification. Subscribers are captured at advancement time and immediate replay
/// completes before that subscriber can receive a later snapshot. Other subscribers keep receiving
/// notifications while a new subscriber replays.
/// </para>
/// </remarks>
/// <typeparam name="T">The immutable snapshot type (a reference type / record).</typeparam>
internal sealed class SnapshotPublisher<T>
    where T : class {
    private readonly object _sync = new();
    private readonly List<Subscription> _subscriptions = [];
    private readonly Queue<SnapshotDelivery<T>> _pendingDeliveries = new();
    private readonly Action<Exception> _subscriberFaultHandler;
    private readonly ContextCallback _deliverCaptured;
    private T _current;
    private bool _draining;
    private long _silentResetGeneration;

    /// <summary>Initializes a new instance of the <see cref="SnapshotPublisher{T}"/> class.</summary>
    /// <param name="initial">The initial current snapshot replayed to eager subscribers.</param>
    /// <param name="subscriberFaultHandler">Owner callback used to report non-fatal subscriber faults.</param>
    public SnapshotPublisher(T initial, Action<Exception> subscriberFaultHandler) {
        ArgumentNullException.ThrowIfNull(initial);
        ArgumentNullException.ThrowIfNull(subscriberFaultHandler);
        _current = initial;
        _subscriberFaultHandler = subscriberFaultHandler;
        _deliverCaptured = DeliverCaptured;
    }

    /// <summary>Gets the current snapshot.</summary>
    public T Current {
        get {
            lock (_sync) {
                return _current;
            }
        }
    }

    /// <summary>Subscribes <paramref name="handler"/>, optionally replaying the current snapshot.</summary>
    /// <param name="handler">The subscriber callback.</param>
    /// <param name="replay">When <see langword="true"/> (default), replays <see cref="Current"/> immediately.</param>
    /// <returns>A disposable whose disposal idempotently unsubscribes the handler.</returns>
    public IDisposable Subscribe(Action<T> handler, bool replay = true) {
        ArgumentNullException.ThrowIfNull(handler);
        Subscription subscription = new(this, handler, replay);
        T initial;
        lock (_sync) {
            _subscriptions.Add(subscription);
            initial = _current;
        }

        if (replay) {
            subscription.Replay(initial);
        }

        return subscription;
    }

    /// <summary>Unconditionally advances <see cref="Current"/> and schedules ordered fan-out.</summary>
    /// <param name="snapshot">The new snapshot.</param>
    public void Publish(T snapshot) {
        ArgumentNullException.ThrowIfNull(snapshot);
        Apply(_ => snapshot);
    }

    /// <summary>
    /// Evaluates <paramref name="transition"/> atomically. A non-null result advances the current
    /// snapshot and reserves delivery to the subscribers present at that advance.
    /// </summary>
    /// <param name="transition">The transition under the state lock. A null result is a no-op.</param>
    /// <param name="prepareDelivery">
    /// Optional owner instrumentation after the advance. Call the supplied action when the snapshot
    /// is ready for delivery. If instrumentation exits earlier, the reservation is released.
    /// When another delivery is in progress, the existing caller drains the queued work.
    /// </param>
    public void Apply(Func<T, T?> transition, Action<T, Action>? prepareDelivery = null) {
        ArgumentNullException.ThrowIfNull(transition);
        SnapshotDelivery<T> delivery;
        lock (_sync) {
            T? next = transition(_current);
            if (next is null) {
                return;
            }

            _current = next;
            delivery = new SnapshotDelivery<T>(next, CaptureHandlers(), _silentResetGeneration);
            _pendingDeliveries.Enqueue(delivery);
        }

        if (prepareDelivery is null) {
            CompleteDelivery(delivery, notify: true);
            return;
        }

        try {
            prepareDelivery(delivery.Snapshot, () => CompleteDelivery(delivery, notify: true));
        }
        finally {
            CompleteDelivery(delivery, notify: false);
        }
    }

    /// <summary>Applies a state-only transition under the publisher lock.</summary>
    /// <param name="transition">The transition under the state lock. A null result is a no-op.</param>
    /// <param name="clearPendingDeliveries">
    /// When <see langword="true"/>, suppresses and clears all queued undelivered reservations so earlier
    /// publications cannot drain notifications after the silent transition.
    /// </param>
    internal void ApplySilently(Func<T, T?> transition, bool clearPendingDeliveries = false) {
        ArgumentNullException.ThrowIfNull(transition);
        lock (_sync) {
            _current = transition(_current) ?? _current;
            if (clearPendingDeliveries)
            {
                Volatile.Write(ref _silentResetGeneration, _silentResetGeneration + 1);
                while (_pendingDeliveries.TryDequeue(out SnapshotDelivery<T>? delivery))
                {
                    delivery.Handlers = [];
                    delivery.Context = null;
                    delivery.Ready = true;
                }
            }
        }
    }

    /// <summary>Reads the current snapshot while holding the publisher lock.</summary>
    /// <typeparam name="TResult">The result returned by <paramref name="reader"/>.</typeparam>
    /// <param name="reader">Owner callback that derives a result from the current snapshot.</param>
    /// <returns>The result produced by <paramref name="reader"/>.</returns>
    public TResult ReadCurrent<TResult>(Func<T, TResult> reader) {
        ArgumentNullException.ThrowIfNull(reader);
        lock (_sync) {
            return reader(_current);
        }
    }

    private void CompleteDelivery(SnapshotDelivery<T> delivery, bool notify) {
        bool drain;
        lock (_sync) {
            if (delivery.Ready) {
                return;
            }

            if (notify) {
                delivery.Context = ExecutionContext.Capture();
            }
            else {
                delivery.Handlers = [];
            }

            delivery.Ready = true;
            drain = TryStartDrain();
        }

        if (drain) {
            Drain();
        }
    }

    // Must be called under the state lock. A not-yet-ready reservation at the head
    // prevents a later advance from taking its place while the owner logs.
    private bool TryStartDrain() {
        if (_draining || !HasReadyDelivery()) {
            return false;
        }

        _draining = true;
        return true;
    }

    private bool HasReadyDelivery()
        => _pendingDeliveries.TryPeek(out SnapshotDelivery<T>? delivery) && delivery.Ready;

    private void Drain() {
        bool stoppedNormally = false;
        try {
            while (true) {
                SnapshotDelivery<T> delivery;
                lock (_sync) {
                    if (!HasReadyDelivery()) {
                        _draining = false;
                        stoppedNormally = true;
                        return;
                    }

                    delivery = _pendingDeliveries.Dequeue();
                }

                if (delivery.Context is { } context) {
                    ExecutionContext.Run(context, _deliverCaptured, delivery);
                }
                else {
                    DeliverCaptured(delivery);
                }
            }
        }
        finally {
            if (!stoppedNormally) {
                // Non-fatal listener failures are isolated below. A process-fatal exception
                // aborts this drain, so release queued references and let the exception propagate.
                lock (_sync) {
                    _pendingDeliveries.Clear();
                    _draining = false;
                }
            }
        }
    }

    private void DeliverCaptured(object? state) {
        SnapshotDelivery<T> delivery = (SnapshotDelivery<T>)state!;
        foreach (Action<T> handler in delivery.Handlers) {
            if (Volatile.Read(ref _silentResetGeneration) != delivery.Generation)
            {
                return;
            }

            InvokeSafe(handler, delivery.Snapshot);
        }
    }

    private void InvokeSafe(Action<T> handler, T snapshot) {
        try {
            handler(snapshot);
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // Per-subscriber fault isolation stays shared, while the owner controls the exact logging
            // contract (ProjectionConnection redacts the exception; Reconciliation preserves its
            // existing diagnostic shape).
            try {
                _subscriberFaultHandler(ex);
            }
            catch (Exception faultEx) when (!ExceptionGuard.IsFatal(faultEx)) {
                // A faulting fault handler (e.g. a throwing logger) must not abort the remaining
                // fan-out or escalate into the caller's Apply/Publish path; swallow it so
                // per-subscriber isolation holds even when reporting the fault itself fails.
            }
        }
    }

    private Action<T>[] CaptureHandlers() {
        Action<T>[] handlers = new Action<T>[_subscriptions.Count];
        for (int i = 0; i < _subscriptions.Count; i++) {
            handlers[i] = _subscriptions[i].Dispatch;
        }

        return handlers;
    }

    private sealed class Subscription : IDisposable {
        private readonly object _sync = new();
        private readonly SnapshotPublisher<T> _owner;
        private readonly Action<T> _handler;
        private readonly Action<T> _invoke;
        // Guarded by the publisher's state lock. Only this subscriber defers live deliveries.
        private Queue<(T Snapshot, ExecutionContext? Context)>? _replayDeliveries;
        private int _disposed;

        public Subscription(SnapshotPublisher<T> owner, Action<T> handler, bool replay) {
            _owner = owner;
            _handler = handler;
            _invoke = Invoke;
            _replayDeliveries = replay ? new() : null;
            Dispatch = Receive;
        }

        public Action<T> Dispatch { get; }

        public void Replay(T snapshot) {
            bool completed = false;
            try {
                _owner.InvokeSafe(_invoke, snapshot);
                while (TryTakeReplayDelivery(out var delivery)) {
                    if (delivery.Context is { } context) {
                        ExecutionContext.Run(context, DispatchReplayed, delivery.Snapshot);
                    }
                    else {
                        DispatchReplayed(delivery.Snapshot);
                    }
                }

                completed = true;
            }
            finally {
                if (!completed) {
                    Dispose();
                }
            }
        }

        public void Dispose() {
            lock (_sync) {
                if (Interlocked.Exchange(ref _disposed, 1) != 0) {
                    return;
                }
            }

            lock (_owner._sync) {
                _replayDeliveries = null;
                _ = _owner._subscriptions.Remove(this);
            }
        }

        private void Receive(T snapshot) {
            lock (_owner._sync) {
                if (_replayDeliveries is { } deliveries) {
                    deliveries.Enqueue((snapshot, ExecutionContext.Capture()));
                    return;
                }
            }

            Invoke(snapshot);
        }

        private bool TryTakeReplayDelivery(out (T Snapshot, ExecutionContext? Context) delivery) {
            lock (_owner._sync) {
                if (_replayDeliveries is { } deliveries && deliveries.TryDequeue(out delivery)) {
                    return true;
                }

                // A later live delivery can invoke directly once this queue is empty.
                _replayDeliveries = null;
                delivery = default;
                return false;
            }
        }

        private void DispatchReplayed(object? snapshot) => _owner.InvokeSafe(_invoke, (T)snapshot!);

        private void Invoke(T snapshot) {
            lock (_sync) {
                if (_disposed != 0) {
                    return;
                }

                _handler(snapshot);
            }
        }
    }
}
