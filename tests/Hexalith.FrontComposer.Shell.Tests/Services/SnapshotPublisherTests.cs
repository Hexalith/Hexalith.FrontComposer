using Hexalith.FrontComposer.Shell.Services;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

/// <summary>
/// Story 11.15 (M19 cluster 5) — matrix tests for the shared <see cref="SnapshotPublisher{T}"/>
/// primitive: replay-enabled vs disabled, current/replay never stale after a fresher update,
/// idempotent unsubscribe (including near a publish → no later callbacks), atomic conditional
/// <see cref="SnapshotPublisher{T}.Apply"/>, and per-subscriber non-fatal fault isolation.
/// </summary>
public sealed class SnapshotPublisherTests {
    private static readonly Action<Exception> NoOpFaultHandler = static _ => { };

    private sealed record Snap(int Value);

    [Fact]
    public void Subscribe_ReplayEnabled_ImmediatelyDeliversCurrent() {
        SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
        List<int> observed = [];

        using IDisposable _ = sut.Subscribe(s => observed.Add(s.Value), replay: true);

        observed.ShouldBe([1]);
    }

    [Fact]
    public void Subscribe_ReplayDisabled_DoesNotDeliverCurrent_ButReceivesNextPublish() {
        SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
        List<int> observed = [];

        using IDisposable _ = sut.Subscribe(s => observed.Add(s.Value), replay: false);
        observed.ShouldBeEmpty();

        sut.Publish(new Snap(2));
        observed.ShouldBe([2]);
    }

    [Fact]
    public void Subscribe_ReplayEnabled_AfterPublish_DeliversLatest_NotStale() {
        SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
        sut.Publish(new Snap(5));
        List<int> observed = [];

        using IDisposable _ = sut.Subscribe(s => observed.Add(s.Value), replay: true);

        // A joining subscriber replays the CURRENT (5), never the stale initial (1).
        observed.ShouldBe([5]);
        sut.Current.Value.ShouldBe(5);
    }

    [Fact]
    public void Publish_DeliversToAllSubscribers_AndAdvancesCurrent() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        List<int> a = [];
        List<int> b = [];
        using IDisposable _ = sut.Subscribe(s => a.Add(s.Value), replay: false);
        using IDisposable __ = sut.Subscribe(s => b.Add(s.Value), replay: false);

        sut.Publish(new Snap(7));

        a.ShouldBe([7]);
        b.ShouldBe([7]);
        sut.Current.Value.ShouldBe(7);
    }

    [Fact]
    public void Apply_TransitionReturnsNull_DoesNotAdvanceOrDeliver() {
        SnapshotPublisher<Snap> sut = new(new Snap(3), NoOpFaultHandler);
        List<int> observed = [];
        using IDisposable subscription = sut.Subscribe(s => observed.Add(s.Value), replay: false);
        bool prepared = false;

        sut.Apply(static _ => null, (_, _) => prepared = true);

        sut.Current.Value.ShouldBe(3);
        observed.ShouldBeEmpty();
        prepared.ShouldBeFalse();
    }

    [Fact]
    public void Apply_InstrumentedTransition_AdvancesCurrentBeforeDelivery() {
        SnapshotPublisher<Snap> sut = new(new Snap(3), NoOpFaultHandler);
        List<int> observed = [];
        using IDisposable subscription = sut.Subscribe(s => observed.Add(s.Value), replay: false);

        sut.Apply(
            current => new Snap(current.Value + 1),
            (snapshot, deliver) => {
                snapshot.Value.ShouldBe(4);
                sut.Current.Value.ShouldBe(4);
                observed.ShouldBeEmpty();

                deliver();

                observed.ShouldBe([4]);
            });
    }

    [Fact]
    public async Task Publish_WhileEarlierDeliveryIsPreparing_DrainsInAdvanceOrder() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        AsyncLocal<string?> publisherName = new();
        List<(int Value, string? Publisher)> observed = [];
        using IDisposable subscriber = sut.Subscribe(
            snapshot => observed.Add((snapshot.Value, publisherName.Value)), replay: false);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);

        Task earlier = Task.Run(() => {
            publisherName.Value = "earlier";
            sut.Apply(static _ => new Snap(1), (_, deliver) => {
                started.SetResult();
                release.Task.GetAwaiter().GetResult();
                deliver();
            });
        }, cancellationToken);

        List<int> joined = [];
        IDisposable? lateSubscriber = null;
        try {
            await started.Task.WaitAsync(timeout, cancellationToken);
            publisherName.Value = "later";
            await Task.Run(() => sut.Publish(new Snap(2)), cancellationToken).WaitAsync(timeout, cancellationToken);

            sut.Current.Value.ShouldBe(2);
            observed.ShouldBeEmpty();
            lateSubscriber = sut.Subscribe(snapshot => joined.Add(snapshot.Value));
            joined.ShouldBe([2]);
        }
        finally {
            release.SetResult();
            await earlier.WaitAsync(timeout, cancellationToken);
            lateSubscriber?.Dispose();
        }

        observed.ShouldBe([(1, "earlier"), (2, "later")]);
        joined.ShouldBe([2]);
    }

    [Fact]
    public void Publish_FromDeliveryCallback_DoesNotOvertakeTheCurrentFanOut() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        List<int> observed = [];
        using IDisposable publishingSubscriber = sut.Subscribe(
            snapshot => {
                if (snapshot.Value == 1) {
                    sut.Publish(new Snap(2));
                }
            },
            replay: false);
        using IDisposable observer = sut.Subscribe(snapshot => observed.Add(snapshot.Value), replay: false);

        sut.Publish(new Snap(1));

        observed.ShouldBe([1, 2]);
    }

    [Fact]
    public async Task Subscribe_ReplayIsInProgress_OnlyDefersThatSubscribersLiveDeliveries() {
        SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<int> replayingValues = [];
        List<int> liveValues = [];
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);

        Task<IDisposable> subscribing = Task.Run(() => sut.Subscribe(snapshot => {
            if (snapshot.Value == 1) {
                started.SetResult();
                release.Task.GetAwaiter().GetResult();
            }

            replayingValues.Add(snapshot.Value);
        }), cancellationToken);

        try {
            await started.Task.WaitAsync(timeout, cancellationToken);
            // Subscribe after registration of the replaying listener to exercise progress past it.
            using IDisposable live = sut.Subscribe(snapshot => liveValues.Add(snapshot.Value), replay: false);
            await Task.Run(() => {
                sut.Publish(new Snap(2));
                sut.Publish(new Snap(3));
            }, cancellationToken).WaitAsync(timeout, cancellationToken);

            sut.Current.Value.ShouldBe(3);
            liveValues.ShouldBe([2, 3]);
            replayingValues.ShouldBeEmpty();
        }
        finally {
            release.SetResult();
            using IDisposable replaying = await subscribing.WaitAsync(timeout, cancellationToken);
        }

        replayingValues.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void Subscribe_ReplayPublishesAnotherSnapshot_FinishesReplayBeforeNewDelivery() {
        SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
        List<int> observed = [];

        using IDisposable subscriber = sut.Subscribe(snapshot => {
            if (snapshot.Value == 1) {
                sut.Publish(new Snap(2));
            }

            observed.Add(snapshot.Value);
        });

        observed.ShouldBe([1, 2]);
    }

    [Fact]
    public void Apply_InstrumentationFailsBeforeDelivery_ReleasesLaterSnapshots() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        List<int> observed = [];
        using IDisposable subscriber = sut.Subscribe(snapshot => observed.Add(snapshot.Value), replay: false);
        InvalidOperationException failure = new("instrumentation failed");

        Should.Throw<InvalidOperationException>(() => sut.Apply(
            static _ => new Snap(1),
            (_, _) => {
                sut.Publish(new Snap(2));
                throw failure;
            })).ShouldBeSameAs(failure);

        sut.Publish(new Snap(3));
        observed.ShouldBe([2, 3]);
    }

    [Fact]
    public async Task ApplySilentlyClearingPendingDeliveriesSuppressesUndeliveredReservationWithoutBlockingLaterPublish()
    {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<int> observed = [];
        using IDisposable subscriber = sut.Subscribe(snapshot => observed.Add(snapshot.Value), replay: false);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);

        Task earlier = Task.Run(() => sut.Apply(
            static _ => new Snap(1),
            (_, deliver) =>
            {
                started.SetResult();
                release.Task.WaitAsync(timeout, cancellationToken).GetAwaiter().GetResult();
                deliver();
            }), cancellationToken);

        try
        {
            await started.Task.WaitAsync(timeout, cancellationToken);
            await Task.Run(() => sut.Publish(new Snap(2)), cancellationToken).WaitAsync(timeout, cancellationToken);

            sut.Current.Value.ShouldBe(2);
            observed.ShouldBeEmpty();

            await Task.Run(
                () => sut.ApplySilently(static _ => new Snap(0), clearPendingDeliveries: true),
                cancellationToken).WaitAsync(timeout, cancellationToken);

            sut.Current.Value.ShouldBe(0);
            observed.ShouldBeEmpty();
        }
        finally
        {
            release.TrySetResult();
            await earlier.WaitAsync(timeout, cancellationToken);
        }

        sut.Current.Value.ShouldBe(0);
        observed.ShouldBeEmpty();

        sut.Publish(new Snap(3));

        sut.Current.Value.ShouldBe(3);
        observed.ShouldBe([3]);
    }

    [Fact]
    public async Task ApplySilentlyClearingPendingDeliveriesDuringFanOutStopsRemainingSubscribersWithoutBlockingLaterPublish()
    {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        TaskCompletionSource firstEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseFirst = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<int> firstObserved = [];
        List<int> secondObserved = [];
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);

        using IDisposable first = sut.Subscribe(
            snapshot =>
            {
                firstObserved.Add(snapshot.Value);
                if (snapshot.Value == 1)
                {
                    firstEntered.TrySetResult();
                    releaseFirst.Task.WaitAsync(timeout, cancellationToken).GetAwaiter().GetResult();
                }
            },
            replay: false);
        using IDisposable second = sut.Subscribe(snapshot => secondObserved.Add(snapshot.Value), replay: false);

        Task publish = Task.Run(() => sut.Publish(new Snap(1)), cancellationToken);
        try
        {
            await firstEntered.Task.WaitAsync(timeout, cancellationToken);
            await Task.Run(
                () => sut.ApplySilently(static _ => new Snap(0), clearPendingDeliveries: true),
                cancellationToken).WaitAsync(timeout, cancellationToken);

            sut.Current.Value.ShouldBe(0);
            secondObserved.ShouldBeEmpty();
        }
        finally
        {
            releaseFirst.TrySetResult();
            await publish.WaitAsync(timeout, cancellationToken);
        }

        sut.Current.Value.ShouldBe(0);
        firstObserved.ShouldBe([1]);
        secondObserved.ShouldBeEmpty();

        sut.Publish(new Snap(2));

        sut.Current.Value.ShouldBe(2);
        firstObserved.ShouldBe([1, 2]);
        secondObserved.ShouldBe([2]);
    }

    /// <summary>Suppresses a buffered live notification when a silent reset precedes its callback.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApplySilently_DuringImmediateReplay_SuppressesBufferedDeferredDeliveryAsync(bool resetDuringDispatch)
    {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        TaskCompletionSource replayEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource liveReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim releaseReplay = new();
        List<int> replayed = [];
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);
        int replayThreadId = 0;
        // The restored context runs after dequeue and before the buffered subscriber callback.
        AsyncLocal<bool> resetOnContextRestore = new(change =>
        {
            if (change.ThreadContextChanged && change.CurrentValue
                && Environment.CurrentManagedThreadId == Volatile.Read(ref replayThreadId))
            {
                sut.ApplySilently(static _ => new Snap(2), clearPendingDeliveries: true);
            }
        });

        Task subscribing = Task.Run(() =>
        {
            Volatile.Write(ref replayThreadId, Environment.CurrentManagedThreadId);
            using IDisposable replaySubscription = sut.Subscribe(snapshot =>
            {
                replayed.Add(snapshot.Value);
                if (snapshot.Value == 0)
                {
                    replayEntered.TrySetResult();
                    releaseReplay.Wait(cancellationToken);
                }
            });
        }, cancellationToken);

        try
        {
            await replayEntered.Task.WaitAsync(timeout, cancellationToken);
            using IDisposable liveSubscription = sut.Subscribe(_ => liveReceived.TrySetResult(), replay: false);
            resetOnContextRestore.Value = resetDuringDispatch;
            sut.Apply(static _ => new Snap(1), deferDelivery: true);
            resetOnContextRestore.Value = false;
            await liveReceived.Task.WaitAsync(timeout, cancellationToken);

            if (!resetDuringDispatch)
            {
                sut.ApplySilently(static _ => new Snap(2), clearPendingDeliveries: true);
            }
        }
        finally
        {
            releaseReplay.Set();
            await subscribing.WaitAsync(timeout, cancellationToken);
        }

        sut.Current.Value.ShouldBe(2);
        replayed.ShouldBe([0]);
    }

    [Fact]
    public void Unsubscribe_IsIdempotent_DisposeTwice_IsSafe_AndStopsFutureCallbacks() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        List<int> observed = [];
        IDisposable subscription = sut.Subscribe(s => observed.Add(s.Value), replay: false);

        subscription.Dispose();
        subscription.Dispose(); // idempotent — no throw

        sut.Publish(new Snap(9));

        observed.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unsubscribe_DuringCapturedPublish_PreventsCallbackAfterDisposeReturns() {
        SnapshotPublisher<Snap> sut = new(new Snap(0), NoOpFaultHandler);
        TaskCompletionSource<bool> firstHandlerEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> releaseFirstHandler = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool disposedHandlerCalled = false;
        using IDisposable first = sut.Subscribe(
            _snapshot => {
                firstHandlerEntered.TrySetResult(true);
                releaseFirstHandler.Task.GetAwaiter().GetResult();
            },
            replay: false);
        using IDisposable disposed = sut.Subscribe(_ => disposedHandlerCalled = true, replay: false);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Task publish = Task.Run(() => sut.Publish(new Snap(1)), cancellationToken);
        await firstHandlerEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        try {
            disposed.Dispose();
        }
        finally {
            _ = releaseFirstHandler.TrySetResult(true);
        }

        await publish.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);

        disposedHandlerCalled.ShouldBeFalse();
    }

    [Fact]
    public void Publish_OneThrowingSubscriber_DoesNotStopHealthySubscribers_AndLogsWarning() {
        Exception? capturedFault = null;
        SnapshotPublisher<Snap> sut = new(new Snap(0), ex => capturedFault = ex);
        bool healthyCalled = false;
        using IDisposable _ = sut.Subscribe(static _ => throw new InvalidOperationException("boom"), replay: false);
        using IDisposable __ = sut.Subscribe(_ => healthyCalled = true, replay: false);

        sut.Publish(new Snap(1));

        healthyCalled.ShouldBeTrue();
        capturedFault.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Subscribe_ReplayRacingConcurrentPublish_NeverObservesFreshThenStale() {
        // Story 11.15 review (round 2): the previous version triggered the competing Publish from INSIDE
        // the replay handler, which forced [1,2] regardless of whether replay ran under the publisher
        // lock — so it could not catch a regression that moves replay outside the lock. This version
        // races Subscribe(replay:true) against Publish on independent threads (aligned by a Barrier) and
        // asserts the joining subscriber's observation stream is monotonic non-decreasing (a fresher
        // snapshot is never followed by a staler one). Correct code satisfies the invariant on EVERY
        // interleaving, so there are zero false failures; a replay-outside-the-lock regression violates
        // it under repeated load.
        const int iterations = 1000;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        for (int i = 0; i < iterations; i++) {
            SnapshotPublisher<Snap> sut = new(new Snap(1), NoOpFaultHandler);
            var observed = new System.Collections.Concurrent.ConcurrentQueue<int>();
            using Barrier gate = new(2);
            IDisposable? subscription = null;

            var subscriber = new Thread(() => {
                gate.SignalAndWait(cancellationToken);
                subscription = sut.Subscribe(s => observed.Enqueue(s.Value), replay: true);
            }) { IsBackground = true };
            var publisher = new Thread(() => {
                gate.SignalAndWait(cancellationToken);
                sut.Publish(new Snap(2));
            }) { IsBackground = true };

            subscriber.Start();
            publisher.Start();
            subscriber.Join(TimeSpan.FromSeconds(5)).ShouldBeTrue();
            publisher.Join(TimeSpan.FromSeconds(5)).ShouldBeTrue();
            subscription?.Dispose();

            int[] sequence = observed.ToArray();
            for (int j = 1; j < sequence.Length; j++) {
                sequence[j].ShouldBeGreaterThanOrEqualTo(
                    sequence[j - 1],
                    $"Iteration {i}: subscriber observed fresh-then-stale ordering [{string.Join(",", sequence)}].");
            }

            sut.Current.Value.ShouldBe(2);
        }
    }
}
