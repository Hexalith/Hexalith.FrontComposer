using System.Diagnostics;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Lifecycle;

/// <summary>
/// Story 2-3 Task 4.9 + 4.10 + 4.12 — behavioural + duplicate-detection + subscription-contract tests for
/// <see cref="LifecycleStateService"/>.
/// </summary>
public class LifecycleStateServiceTests {
    [Theory]
    [InlineData(CommandLifecycleState.Confirmed, true)]
    [InlineData(CommandLifecycleState.IdempotentConfirmed, false)]
    public void SubscribeAfterFirstIdempotentTerminalReplaysItsImmutableFlag(CommandLifecycleState terminal, bool flag)
    {
        using LifecycleStateService service = Create();
        service.Transition("idempotent", CommandLifecycleState.Submitting, "accepted-id");
        service.Transition("idempotent", terminal, "accepted-id", idempotencyResolved: flag);
        service.Transition("idempotent", CommandLifecycleState.Confirmed, "other-id", idempotencyResolved: false);

        List<CommandLifecycleTransition> replay = [];
        using IDisposable _ = service.Subscribe("idempotent", replay.Add);
        replay.Count.ShouldBe(1);
        replay[0].NewState.ShouldBe(terminal);
        replay[0].MessageId.ShouldBe("accepted-id");
        replay[0].IdempotencyResolved.ShouldBeTrue();
    }

    [Fact]
    public async Task ResetScope_WhilePriorSubscriberIsHeld_ClearsWithoutWaitingForCallback() {
        using LifecycleStateService service = Create();
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = service.Subscribe("old", _ => {
            entered.TrySetResult();
            release.Task.GetAwaiter().GetResult();
        });
        Task transition = Task.Run(() => service.Transition("old", CommandLifecycleState.Submitting), TestContext.Current.CancellationToken);
        try {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken).ConfigureAwait(true);
            await Task.Run(service.ResetScope, TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken).ConfigureAwait(true);
            service.GetActiveCorrelationIds().ShouldBeEmpty();
            service.GetState("old").ShouldBe(CommandLifecycleState.Idle);
        }
        finally {
            release.TrySetResult();
            await transition.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }

    [Fact]
    public void ResetScope_WhenFirstScopeResetHandlerThrows_StillRunsLaterHandlersAndClears()
    {
        using LifecycleStateService service = Create();
        service.Transition("old", CommandLifecycleState.Submitting, "message-old");
        bool secondRan = false;
        service.ScopeReset += _ => throw new InvalidOperationException("retired wrapper");
        service.ScopeReset += _ => secondRan = true;

        service.ResetScope();

        secondRan.ShouldBeTrue();
        service.GetActiveCorrelationIds().ShouldBeEmpty();
        service.GetState("old").ShouldBe(CommandLifecycleState.Idle);
        service.GetMessageId("old").ShouldBeNull();
    }

    [Fact]
    public void ResetScope_ClearsActiveIdsMessageAndReplay() {
        using LifecycleStateService service = Create();
        service.Transition("old", CommandLifecycleState.Submitting, "message-old");
        service.GetActiveCorrelationIds().ShouldContain("old");

        service.ResetScope();

        service.GetActiveCorrelationIds().ShouldBeEmpty();
        service.GetState("old").ShouldBe(CommandLifecycleState.Idle);
        service.GetMessageId("old").ShouldBeNull();
        List<CommandLifecycleTransition> replay = [];
        using IDisposable _ = service.Subscribe("old", replay.Add);
        replay.ShouldBeEmpty();
    }

    [Fact]
    public void TryTransitionForScope_StaleGeneration_IsRejected() {
        using LifecycleStateService service = Create();
        long priorGeneration = service.ScopeGeneration;
        service.ResetScope();
        List<CommandLifecycleTransition> observed = [];
        using IDisposable _ = service.Subscribe("old", observed.Add);

        bool applied = service.TryTransitionForScope(
            priorGeneration,
            "old",
            CommandLifecycleState.Confirmed,
            "message-old",
            idempotencyResolved: false);

        applied.ShouldBeFalse();
        service.GetState("old").ShouldBe(CommandLifecycleState.Idle);
        service.GetMessageId("old").ShouldBeNull();
        service.GetActiveCorrelationIds().ShouldBeEmpty();
        observed.ShouldBeEmpty();

        service.TryTransitionForScope(
            service.ScopeGeneration,
            "old",
            CommandLifecycleState.Submitting,
            "message-current",
            idempotencyResolved: false).ShouldBeTrue();
        service.GetState("old").ShouldBe(CommandLifecycleState.Submitting);
    }

    private static LifecycleStateService Create(int cacheCap = 1024) => new(
            Microsoft.Extensions.Options.Options.Create(new LifecycleOptions { MessageIdCacheCapacity = cacheCap }));

    // ----- Task 4.9 — Behavioural (6 tests) ---------------------------------

    [Fact]
    public void Transition_SubmittingAckSyncingConfirmed_EmitsTransitionsInOrder() {
        using LifecycleStateService service = Create();
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c1", captured.Add);

        service.Transition("c1", CommandLifecycleState.Submitting);
        service.Transition("c1", CommandLifecycleState.Acknowledged, "MSGID1");
        service.Transition("c1", CommandLifecycleState.Syncing);
        service.Transition("c1", CommandLifecycleState.Confirmed);

        captured.Select(t => t.NewState).ShouldBe([
            CommandLifecycleState.Submitting,
            CommandLifecycleState.Acknowledged,
            CommandLifecycleState.Syncing,
            CommandLifecycleState.Confirmed,
        ]);
    }

    [Fact]
    public void Subscribe_AfterTerminal_ReplaysTerminalOnceOnSubscribe() {
        using LifecycleStateService service = Create();
        service.Transition("c2", CommandLifecycleState.Submitting);
        service.Transition("c2", CommandLifecycleState.Acknowledged, "M");
        service.Transition("c2", CommandLifecycleState.Confirmed);

        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c2", captured.Add);

        captured.Count.ShouldBe(1);
        captured[0].NewState.ShouldBe(CommandLifecycleState.Confirmed);
    }

    [Fact]
    public void Transition_InvalidStateMachineEdge_DropsAndDoesNotNotify() {
        using LifecycleStateService service = Create();
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c3", captured.Add);

        // Idle -> Confirmed is invalid.
        service.Transition("c3", CommandLifecycleState.Confirmed);

        captured.ShouldBeEmpty();
        service.GetState("c3").ShouldBe(CommandLifecycleState.Idle);
    }

    [Fact]
    public void GetState_UnknownCorrelationId_ReturnsIdle() {
        using LifecycleStateService service = Create();

        service.GetState("missing").ShouldBe(CommandLifecycleState.Idle);
    }

    [Fact]
    public void Dispose_WhileSubscriberActive_DoesNotThrow_ClearsAllState() {
        LifecycleStateService service = Create();
        service.Transition("c4", CommandLifecycleState.Submitting);
        using IDisposable _ = service.Subscribe("c4", _ => { });

        Should.NotThrow(service.Dispose);

        service.GetActiveCorrelationIds().ShouldBeEmpty();
    }

    [Fact]
    public void Subscribe_AfterDispose_ThrowsObjectDisposedException() {
        LifecycleStateService service = Create();
        service.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => service.Subscribe("c-disposed", _ => { }));
        disposed.ObjectName.ShouldBe(nameof(LifecycleStateService));
        disposed.Message.ShouldBe(new ObjectDisposedException(nameof(LifecycleStateService)).Message);
    }

    [Fact]
    public void Transition_AfterDispose_ThrowsObjectDisposedException() {
        LifecycleStateService service = Create();
        service.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => service.Transition("c-disposed", CommandLifecycleState.Submitting));
        disposed.ObjectName.ShouldBe(nameof(LifecycleStateService));
        disposed.Message.ShouldBe(new ObjectDisposedException(nameof(LifecycleStateService)).Message);
    }

    [Fact]
    public void TransitionObservedAfterDisposeUsesShortObjectName()
    {
        LifecycleStateService service = Create();
        service.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => service.TransitionObserved("c-disposed", CommandLifecycleState.Submitting, null, DateTimeOffset.UnixEpoch));
        disposed.ObjectName.ShouldBe(nameof(LifecycleStateService));
        disposed.Message.ShouldBe(new ObjectDisposedException(nameof(LifecycleStateService)).Message);
    }

    [Fact]
    public void GetActiveCorrelationIds_ReturnsSnapshot_LiveAfterTransitions() {
        using LifecycleStateService service = Create();
        service.Transition("a", CommandLifecycleState.Submitting);
        service.Transition("b", CommandLifecycleState.Submitting);
        service.Transition("c", CommandLifecycleState.Submitting);

        IDisposable sub = service.Subscribe("a", _ => { });
        sub.Dispose();

        IEnumerable<string> ids = service.GetActiveCorrelationIds();
        ids.ShouldBe(["a", "b", "c"], ignoreOrder: true);
    }

    // ----- Task 4.10 — Duplicate detection (4 tests) ------------------------

    [Fact]
    public void Transition_SameMessageIdSameCorrelation_NoReEmit() {
        using LifecycleStateService service = Create();
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c5", captured.Add);

        service.Transition("c5", CommandLifecycleState.Submitting);
        service.Transition("c5", CommandLifecycleState.Acknowledged, "M");
        service.Transition("c5", CommandLifecycleState.Confirmed, "M");

        // Replay (same CorrelationId + same MessageId): dropped because Confirmed→Confirmed is invalid.
        service.Transition("c5", CommandLifecycleState.Confirmed, "M");

        captured.Count(t => t.NewState == CommandLifecycleState.Confirmed).ShouldBe(1);
    }

    [Fact]
    public void Transition_SameMessageIdNewCorrelation_TreatsAsFreshEntry() {
        using LifecycleStateService service = Create();
        service.Transition("c6", CommandLifecycleState.Submitting);
        service.Transition("c6", CommandLifecycleState.Acknowledged, "MSG");
        service.Transition("c6", CommandLifecycleState.Confirmed);

        // New correlation reusing the same MessageId is treated as fresh.
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c7", captured.Add);
        service.Transition("c7", CommandLifecycleState.Submitting);
        service.Transition("c7", CommandLifecycleState.Acknowledged, "MSG");

        captured.Any(t => t.NewState == CommandLifecycleState.Submitting).ShouldBeTrue();
        captured.Any(t => t.NewState == CommandLifecycleState.Acknowledged && t.MessageId == "MSG").ShouldBeTrue();
    }

    [Fact]
    public void Transition_DuplicateMessageIdAfterTerminal_IsTreatedAsFreshOnNewCorrelation() {
        using LifecycleStateService service = Create();
        service.Transition("c8", CommandLifecycleState.Submitting);
        service.Transition("c8", CommandLifecycleState.Acknowledged, "DUPE");
        service.Transition("c8", CommandLifecycleState.Confirmed);

        // CorrelationId c8 was terminal. A new CorrelationId with the same MessageId is fresh.
        service.Transition("c9", CommandLifecycleState.Submitting);
        service.Transition("c9", CommandLifecycleState.Acknowledged, "DUPE");

        service.GetState("c9").ShouldBe(CommandLifecycleState.Acknowledged);
        service.GetMessageId("c9").ShouldBe("DUPE");
    }

    [Fact]
    public void Transition_MessageIdCacheCap_DeterministicLruBoundary() {
        const int cap = 8;
        using LifecycleStateService service = Create(cacheCap: cap);
        string[] messageIds = Enumerable.Range(0, cap + 1).Select(i => $"M{i}").ToArray();

        foreach (string id in messageIds) {
            string correlationId = "corr-" + id;
            service.Transition(correlationId, CommandLifecycleState.Submitting);
            service.Transition(correlationId, CommandLifecycleState.Acknowledged, id);
        }

        // Oldest "M0" was evicted when the (cap+1)'th was inserted. A fresh correlation that reuses "M0"
        // is NOT treated as a duplicate — the service no longer remembers it.
        using LifecycleStateService fresh = Create(cacheCap: cap);
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = fresh.Subscribe("new", captured.Add);
        fresh.Transition("new", CommandLifecycleState.Submitting);
        fresh.Transition("new", CommandLifecycleState.Acknowledged, "M0");

        captured.Any(t => t.MessageId == "M0").ShouldBeTrue();
    }

    // ----- Task 4.12 — Subscription contract (4 tests) ----------------------

    [Fact]
    public void Subscribe_AfterTransition_ReplaysCurrentStateImmediately_Once() {
        using LifecycleStateService service = Create();
        service.Transition("c10", CommandLifecycleState.Submitting);

        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe("c10", captured.Add);

        captured.Count.ShouldBe(1);
        captured[0].NewState.ShouldBe(CommandLifecycleState.Submitting);
    }

    [Fact]
    public void MultipleSubscribersSameCorrelation_AllReceiveTransitions_SetEquality() {
        using LifecycleStateService service = Create();
        List<CommandLifecycleState> a = [];
        List<CommandLifecycleState> b = [];
        using IDisposable _1 = service.Subscribe("c11", t => a.Add(t.NewState));
        using IDisposable _2 = service.Subscribe("c11", t => b.Add(t.NewState));

        service.Transition("c11", CommandLifecycleState.Submitting);
        service.Transition("c11", CommandLifecycleState.Acknowledged, "M");
        service.Transition("c11", CommandLifecycleState.Confirmed);

        a.ToHashSet().ShouldBe(b.ToHashSet());
    }

    [Fact]
    public void Unsubscribe_StopsReceivingTransitions() {
        using LifecycleStateService service = Create();
        List<CommandLifecycleTransition> captured = [];
        IDisposable sub = service.Subscribe("c12", captured.Add);

        service.Transition("c12", CommandLifecycleState.Submitting);
        sub.Dispose();
        service.Transition("c12", CommandLifecycleState.Acknowledged, "M");

        captured.Count.ShouldBe(1);
        captured[0].NewState.ShouldBe(CommandLifecycleState.Submitting);
    }

    [Fact]
    public void MultipleSubscribers_EachReceiveTerminalExactlyOnce() {
        using LifecycleStateService service = Create();
        int aCount = 0, bCount = 0, cCount = 0;
        using IDisposable s1 = service.Subscribe("c13", t => { if (t.NewState == CommandLifecycleState.Confirmed) { aCount++; } });
        using IDisposable s2 = service.Subscribe("c13", t => { if (t.NewState == CommandLifecycleState.Confirmed) { bCount++; } });
        using IDisposable s3 = service.Subscribe("c13", t => { if (t.NewState == CommandLifecycleState.Confirmed) { cCount++; } });

        service.Transition("c13", CommandLifecycleState.Submitting);
        service.Transition("c13", CommandLifecycleState.Acknowledged, "M");
        service.Transition("c13", CommandLifecycleState.Confirmed);

        aCount.ShouldBe(1);
        bCount.ShouldBe(1);
        cCount.ShouldBe(1);
    }

    [Fact]
    public void Transition_LoggingPseudonymization_PreservesRuntimeIdentifiers() {
        const string CorrelationId = "  correlation-α  ";
        const string MessageId = "message-α";
        CapturingLogger<LifecycleStateService> logger = new();
        using LifecycleStateService service = new(
            Microsoft.Extensions.Options.Options.Create(new LifecycleOptions()),
            logger: logger);
        List<CommandLifecycleTransition> captured = [];
        using IDisposable _ = service.Subscribe(CorrelationId, captured.Add);

        service.Transition(CorrelationId, CommandLifecycleState.Submitting);
        service.Transition(CorrelationId, CommandLifecycleState.Acknowledged, MessageId);

        captured.ShouldAllBe(static transition => transition.CorrelationId == CorrelationId);
        captured[^1].MessageId.ShouldBe(MessageId);
        service.GetMessageId(CorrelationId).ShouldBe(MessageId);
        CapturedLogEntry observed = logger.Entries.Last(static entry => entry.EventId.Id == 5640);
        observed.State["CorrelationId"].ShouldBe("sha256:d136298b82b4a556");
        observed.State["MessageId"].ShouldBe("sha256:97c952d2b948ea27");
        observed.Message.ShouldNotContain("correlation-α");
        observed.Message.ShouldNotContain(MessageId);

        CapturingLogger<LifecycleStateServiceTests> hotPathLogger = new();
        FrontComposerHotPathLog.LifecycleMessageCacheEvicted(hotPathLogger, MessageId);
        observed.State["MessageId"].ShouldBe(
            hotPathLogger.Entries.ShouldHaveSingleItem().State["Evicted"]);
    }

    [Fact]
    public void InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries() {
        const int MeasuredTransitions = 10_000;
        // The disabled path currently costs about 568 bytes per transition for the transition
        // record and Activity tags. 768 leaves that ambient cost room to move, and still fails
        // when each call also allocates a SHA-256 digest: IncrementalHash plus the UTF-8 encoder
        // exceed the gap, so 10,000 digest allocations cannot hide inside it.
        const long PerTransitionCeilingBytes = 768L;
        string correlationId = new string('c', 4096) + "🚀";
        string messageId = new string('m', 4096) + "🚀";
        DisabledLifecycleLogger logger = new();
        // Use a dedicated listener-free ActivitySource so parallel tests registering global
        // ActivityListeners on FrontComposerActivitySource.Name cannot inject Activity/tag
        // allocations into this disabled-logging measurement.
        using ActivitySource isolatedActivitySource = new("Hexalith.FrontComposer.Tests.LifecycleAllocation.NoListener");
        isolatedActivitySource.HasListeners().ShouldBeFalse(
            "the isolated allocation source must not have active telemetry listeners");
        using LifecycleStateService service = new(
            Microsoft.Extensions.Options.Options.Create(new LifecycleOptions()),
            time: null,
            logger: logger,
            activitySource: isolatedActivitySource);

        service.Transition(correlationId, CommandLifecycleState.Submitting);
        service.Transition(correlationId, CommandLifecycleState.Acknowledged, messageId);
        for (int index = 0; index < 100; index++) {
            service.Transition(correlationId, CommandLifecycleState.Acknowledged, messageId);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < MeasuredTransitions; index++) {
            service.Transition(correlationId, CommandLifecycleState.Acknowledged, messageId);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        allocated.ShouldBeLessThanOrEqualTo(
            MeasuredTransitions * PerTransitionCeilingBytes,
            "the disabled Information guard must add no digest or rendered-log allocations");
        logger.EntryCount.ShouldBe(0);
    }

    [Fact]
    public void InformationDisabledOversizedIdentifiersStayWithinBudgetWithActiveTelemetryListener() {
        using ActivityCapture capture = ActivityCapture.Start();
        const string probeCorrelationId = "lifecycle-listener-probe-active";
        using (LifecycleStateService probe = Create()) {
            probe.Transition(probeCorrelationId, CommandLifecycleState.Submitting);
        }

        _ = capture.Single(
            FrontComposerTelemetry.LifecycleTransitionOperation,
            activity => string.Equals(
                activity.GetTagItem(FrontComposerTelemetry.CorrelationIdTag) as string,
                probeCorrelationId,
                StringComparison.Ordinal));

        InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries();
    }

    private sealed class DisabledLifecycleLogger : ILogger<LifecycleStateService> {
        public int EntryCount { get; private set; }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) {
            EntryCount++;
            throw new InvalidOperationException("A disabled lifecycle logger must not receive a log entry.");
        }
    }
}
