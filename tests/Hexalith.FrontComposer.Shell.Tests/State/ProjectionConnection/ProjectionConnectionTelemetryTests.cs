using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.ProjectionConnection;

[Trait("Category", "Governance")]
public sealed class ProjectionConnectionTelemetryTests {
    [Fact]
    public void ReconnectingLogs_AreRateLimited_AndNextVisibleLogCarriesSuppressionCount() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 04, 26, 12, 0, 0, TimeSpan.Zero));
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 1));
        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 2));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Connected));
        time.Advance(TimeSpan.FromSeconds(30));

        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[0], "Reconnecting", 1, "TimeoutException", 0);
        AssertTransition(logger.Entries[1], "Connected", 0, "none", 1);
    }

    [Fact]
    public void ReconnectingLogs_AfterIdleWindowExpiry_ReportSuppressionBeforeRecoveryAndStartFresh() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 04, 26, 12, 0, 0, TimeSpan.Zero));
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 1));
        time.Advance(TimeSpan.FromSeconds(20));
        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 2));
        time.Advance(TimeSpan.FromSeconds(9));
        logger.Entries.Count.ShouldBe(1);

        time.Advance(TimeSpan.FromSeconds(1));
        sut.Current.Status.ShouldBe(ProjectionConnectionStatus.Reconnecting);
        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[1], "Reconnecting", 2, "TimeoutException", 1, expired: true);

        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 3));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Connected));
        time.Advance(TimeSpan.FromSeconds(30));

        logger.Entries.Count.ShouldBe(4);
        AssertTransition(logger.Entries[0], "Reconnecting", 1, "TimeoutException", 0);
        AssertTransition(logger.Entries[2], "Reconnecting", 3, "TimeoutException", 0);
        AssertTransition(logger.Entries[3], "Connected", 0, "none", 0);
    }

    [Fact]
    public void ReconnectingLogs_WithStaggeredBuckets_ReportEachAtItsOwnExpiry() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 04, 26, 12, 0, 0, TimeSpan.Zero));
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        time.Advance(TimeSpan.FromSeconds(10));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Network"));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Network"));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));

        time.Advance(TimeSpan.FromSeconds(20));
        logger.Entries.Count.ShouldBe(3);
        AssertTransition(logger.Entries[2], "Reconnecting", 4, "Timeout", 1, expired: true);

        time.Advance(TimeSpan.FromSeconds(10));
        logger.Entries.Count.ShouldBe(4);
        AssertTransition(logger.Entries[3], "Reconnecting", 3, "Network", 1, expired: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReconnectingLogs_TimerDisposalFails_StillDrainsOnceOnRolloverOrDisposal(bool dispose) {
        DateTimeOffset now = new(2026, 04, 26, 12, 0, 0, TimeSpan.Zero);
        long timestamp = 0;
        TimeProvider time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(now);
        time.TimestampFrequency.Returns(TimeSpan.TicksPerSecond);
        time.GetTimestamp().Returns(_ => timestamp);
        ITimer timer = Substitute.For<ITimer>();
        timer.When(static value => value.Dispose()).Do(_ => throw new InvalidOperationException("Timer disposal failed."));
        TimerCallback? callback = null;
        object? state = null;
        time.CreateTimer(Arg.Any<TimerCallback>(), Arg.Any<object>(), TimeSpan.FromSeconds(30), Timeout.InfiniteTimeSpan)
            .Returns(call => {
                callback = call.Arg<TimerCallback>();
                state = call.ArgAt<object>(1);
                return timer;
            });
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        _ = time.DidNotReceiveWithAnyArgs().CreateTimer(default!, default, default, default);
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));
        timestamp = TimeSpan.FromSeconds(30).Ticks;
        if (dispose) {
            sut.Dispose();
        }
        else {
            sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));
        }

        // A system timer callback can already be queued when its timer is disposed.
        callback.ShouldNotBeNull().Invoke(state);

        timer.Received(1).Dispose();
        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[1], "Reconnecting", dispose ? 2 : 3, "Timeout", 1);
    }

    [Fact]
    public void ReconnectingLogs_TimerCreationFails_RetriesUsingElapsedTimeAndPreservesDelivery() {
        DateTimeOffset now = new(2026, 04, 26, 12, 0, 0, TimeSpan.Zero);
        long timestamp = 0;
        TimeProvider time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(_ => now);
        time.TimestampFrequency.Returns(TimeSpan.TicksPerSecond);
        time.GetTimestamp().Returns(_ => timestamp);
        TimerCallback? callback = null;
        object? state = null;
        ITimer timer = Substitute.For<ITimer>();
        time.CreateTimer(Arg.Any<TimerCallback>(), Arg.Any<object>(), TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan)
            .Returns(
                _ => throw new InvalidOperationException("Timer creation failed."),
                call => {
                    callback = call.Arg<TimerCallback>();
                    state = call.ArgAt<object>(1);
                    return timer;
                });
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);
        List<ProjectionConnectionSnapshot> snapshots = [];
        using IDisposable subscription = sut.Subscribe(snapshots.Add, replay: false);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        now -= TimeSpan.FromHours(1);
        timestamp = TimeSpan.FromSeconds(20).Ticks;
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));

        snapshots.Count.ShouldBe(3);
        snapshots[^1].LastTransitionAt.ShouldBe(now);
        logger.Entries.Count.ShouldBe(1);

        timestamp = TimeSpan.FromSeconds(30).Ticks;
        callback.ShouldNotBeNull().Invoke(state);

        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[1], "Reconnecting", 3, "Timeout", 2, expired: true);
    }

    [Fact]
    public void ReconnectingLogs_TimerRearmFails_ReportsDrainedBucketAndRetriesPendingBucket() {
        long timestamp = 0;
        TimeProvider time = Substitute.For<TimeProvider>();
        time.TimestampFrequency.Returns(TimeSpan.TicksPerSecond);
        time.GetTimestamp().Returns(_ => timestamp);
        ITimer firstTimer = Substitute.For<ITimer>();
        ITimer replacementTimer = Substitute.For<ITimer>();
        firstTimer.Change(TimeSpan.FromSeconds(20), Timeout.InfiniteTimeSpan).Returns(true);
        firstTimer.Change(TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan)
            .Returns(_ => throw new InvalidOperationException("Timer rearm failed."));
        TimerCallback? callback = null;
        object? state = null;
        time.CreateTimer(Arg.Any<TimerCallback>(), Arg.Any<object>(), Arg.Any<TimeSpan>(), Timeout.InfiniteTimeSpan)
            .Returns(call => {
                bool first = callback is null;
                callback = call.Arg<TimerCallback>();
                state = call.ArgAt<object>(1);
                return first ? firstTimer : replacementTimer;
            });
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        using ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout"));
        timestamp = TimeSpan.FromSeconds(10).Ticks;
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Network"));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Network"));

        timestamp = TimeSpan.FromSeconds(30).Ticks;
        callback.ShouldNotBeNull().Invoke(state);
        firstTimer.Received(1).Dispose();
        logger.Entries.Count.ShouldBe(3);
        AssertTransition(logger.Entries[2], "Reconnecting", 2, "Timeout", 1, expired: true);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Network"));
        timestamp = TimeSpan.FromSeconds(40).Ticks;
        callback.ShouldNotBeNull().Invoke(state);

        logger.Entries.Count.ShouldBe(4);
        AssertTransition(logger.Entries[3], "Reconnecting", 5, "Network", 2, expired: true);
    }

    [Fact]
    public async Task DisposeAsync_FlushesPendingSuppressionCount() {
        // F07 — circuit teardown without an intervening Connected/Disconnected transition must
        // not silently swallow a window of suppressed counts. DisposeAsync emits the residual.
        FakeTimeProvider time = new(new DateTimeOffset(2026, 04, 26, 12, 0, 0, TimeSpan.Zero));
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        ProjectionConnectionStateService sut = new(time, logger);

        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 1));
        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 2));
        sut.Apply(new ProjectionConnectionTransition(
            ProjectionConnectionStatus.Reconnecting,
            FailureCategory: "TimeoutException",
            ReconnectAttempt: 3));

        await sut.DisposeAsync();
        time.Advance(TimeSpan.FromSeconds(30));
        sut.Dispose();

        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[0], "Reconnecting", 1, "TimeoutException", 0);
        AssertTransition(logger.Entries[1], "Reconnecting", 3, "TimeoutException", 2);
    }

    [Fact]
    public async Task Apply_AfterDisposal_PreservesLastSnapshotWithoutReportingOrPublishing() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 04, 26, 12, 0, 0, TimeSpan.Zero));
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        ProjectionConnectionStateService sut = new(time, logger);
        List<ProjectionConnectionSnapshot> snapshots = [];
        using IDisposable subscription = sut.Subscribe(snapshots.Add, replay: false);

        sut.SetBrowserOffline(true);
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        ProjectionConnectionSnapshot last = sut.Current;
        await sut.DisposeAsync();

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Late"));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Connected));
        sut.SetBrowserOffline(false);
        sut.Dispose();

        sut.Current.ShouldBeSameAs(last);
        snapshots.Count.ShouldBe(3);
        snapshots[^1].ShouldBeSameAs(last);
        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[1], "Reconnecting", 2, "Timeout", 1);

        ProjectionConnectionSnapshot? replayed = null;
        using IDisposable replay = sut.Subscribe(snapshot => replayed = snapshot);
        replayed.ShouldBeSameAs(last);
    }

    [Fact]
    public async Task Apply_AccountingOverlapsDisposal_DeliversAcceptedSnapshotWithoutOpeningAnotherBucket() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(5);
        DateTimeOffset now = new(2026, 04, 26, 12, 0, 0, TimeSpan.Zero);
        TimeProvider time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(now);
        time.TimestampFrequency.Returns(TimeSpan.TicksPerSecond);
        CapturingLogger<ProjectionConnectionStateService> logger = new();
        ProjectionConnectionStateService sut = new(time, logger);
        List<ProjectionConnectionSnapshot> snapshots = [];
        using IDisposable subscription = sut.Subscribe(snapshots.Add, replay: false);

        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));
        sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Timeout", ReconnectAttempt: 1));

        TaskCompletionSource accountingStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim continueAccounting = new();
        time.GetTimestamp().Returns(_ => {
            accountingStarted.TrySetResult();
            continueAccounting.Wait(cancellationToken);
            return 0;
        });
        Task transition = Task.Run(
            () => sut.Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Reconnecting, "Overlap")),
            cancellationToken);
        Task? disposal = null;
        try {
            await accountingStarted.Task.WaitAsync(timeout, cancellationToken);
            disposal = Task.Run(sut.Dispose, cancellationToken);
            await disposal.WaitAsync(timeout, cancellationToken);
        }
        finally {
            continueAccounting.Set();
            await Task.WhenAll(transition, disposal ?? Task.CompletedTask).WaitAsync(timeout, cancellationToken);
        }

        snapshots.Count.ShouldBe(3);
        snapshots[^1].ShouldBeSameAs(sut.Current);
        sut.Current.LastFailureCategory.ShouldBe("Overlap");
        logger.Entries.Count.ShouldBe(2);
        AssertTransition(logger.Entries[0], "Reconnecting", 1, "Timeout", 0);
        AssertTransition(logger.Entries[1], "Reconnecting", 3, "Overlap", 1);
    }

    private static void AssertTransition(
        CapturedLogEntry entry,
        string status,
        int attempt,
        string failureCategory,
        int suppressedCount,
        bool expired = false) {
        entry.EventId.Id.ShouldBe(expired ? 5624 : 5620);
        entry.EventId.Name.ShouldBe(expired ? "ProjectionConnectionSuppressionExpired" : "ProjectionConnectionChanged");
        entry.Level.ShouldBe(LogLevel.Information);
        entry.State["Status"].ShouldBeOfType<string>().ShouldBe(status);
        entry.State["Attempt"].ShouldBeOfType<int>().ShouldBe(attempt);
        entry.State["FailureCategory"].ShouldBeOfType<string>().ShouldBe(failureCategory);
        entry.State["SuppressedCount"].ShouldBeOfType<int>().ShouldBe(suppressedCount);
    }
}
