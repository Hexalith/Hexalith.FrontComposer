#pragma warning disable CA2007 // ConfigureAwait — test code (matches project convention)

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.FaultInjection;

/// <summary>
/// Story 5-7 fault scenarios driven by <see cref="FaultInjectingProjectionHubConnection"/>
/// against the real <see cref="ProjectionSubscriptionService"/>. Validates the harness shape
/// against production semantics (D11 — first consumer) and adds the deferred Story 5-3 race
/// scenarios + Story 5-4/5-5 reconcile/idempotency interactions called out by the FR24-FR29
/// traceability matrix.
/// </summary>
public sealed class ProjectionSubscriptionServiceFaultTests {
    [Fact]
    public async Task InitialStartFailure_SurfacesDisconnectedState_WithStickyCategory() {
        // FR24b — sticky InitialStartFailed distinct from later disconnect categories.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestProjectionConnectionState state = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state);

        harness.FailNext(HarnessCheckpoint.Start, new InvalidOperationException("token expired"));

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
        state.Current.LastFailureCategory.ShouldBe("InitialStartFailed");
    }

    [Fact]
    public async Task ClosedAfterInitialStartFailure_PreservesCategory() {
        // FR25d — once InitialStartFailed is sticky, a later Closed event must not overwrite it
        // with a less-specific category.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestProjectionConnectionState state = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state);

        harness.FailNext(HarnessCheckpoint.Start, new InvalidOperationException("token expired"));
        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        await harness.RaiseStateAsync(HarnessConnectionStates.Closed(new IOException("transport"))).ConfigureAwait(true);

        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
        state.Current.LastFailureCategory.ShouldBe("InitialStartFailed");
    }

    [Fact]
    public async Task FailedRejoin_MarksGroupDegraded_AndSkipsNudgeRefresh_UntilNextSuccessfulRejoin() {
        // FR25b — failed rejoin marks the affected group only; nudges for that group skip until
        // the next successful rejoin restores it.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, notifier: notifier, scheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        refresh.NudgeRefreshes.Clear();

        harness.FailNext(HarnessCheckpoint.Join("orders", "acme"), new InvalidOperationException("transient"));
        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2")).ConfigureAwait(true);

        await harness.PublishNudgeAsync("orders", "acme").ConfigureAwait(true);
        refresh.NudgeRefreshes.ShouldBeEmpty();
        notifier.Changed.ShouldBeEmpty();

        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-3")).ConfigureAwait(true);
        await harness.PublishNudgeAsync("orders", "acme").ConfigureAwait(true);
        refresh.NudgeRefreshes.ShouldBe([("orders", "acme")]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReconnectedRetriesGateTimeoutUnlessSuperseded(bool superseded)
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        using ProjectionConnectionStateService state = new(
            TimeProvider.System,
            NullLogger<ProjectionConnectionStateService>.Instance);
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan completionTimeout = TimeSpan.FromSeconds(8);
        TaskCompletionSource gateTimedOut = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable observation = state.Subscribe(snapshot =>
        {
            if (snapshot.LastFailureCategory == "RejoinSkipped")
            {
                _ = gateTimedOut.TrySetResult();
            }
        });

        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);
        await sut.SubscribeAsync("billing", "acme", cancellationToken).ConfigureAwait(true);
        HarnessCheckpoint leave = HarnessCheckpoint.Leave("billing", "acme");
        harness.BlockUntil(leave);
        Task unsubscribe = sut.UnsubscribeAsync("billing", "acme", cancellationToken);
        Task reconnected = Task.CompletedTask;
        try
        {
            await harness.WaitForAsync(leave, cancellationToken: cancellationToken)
                .WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            reconnected = harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2"));
            if (superseded)
            {
                await harness.RaiseStateAsync(HarnessConnectionStates.Reconnecting()).ConfigureAwait(true);
                // Keep the gate occupied until the old callback has had a chance to clobber the new state.
                await reconnected.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            }
            else
            {
                await gateTimedOut.Task.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
                state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
            }
        }
        finally
        {
            harness.Release(leave);
        }

        await Task.WhenAll(unsubscribe, reconnected).WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
        state.Current.Status.ShouldBe(superseded
            ? ProjectionConnectionStatus.Reconnecting
            : ProjectionConnectionStatus.Connected);
        harness.GetHitCount(HarnessCheckpoint.Join("orders", "acme")).ShouldBe(superseded ? 1 : 2);
        harness.GetHitCount(HarnessCheckpoint.Join("billing", "acme")).ShouldBe(1);
        harness.GetHitCount(HarnessCheckpoint.Start).ShouldBe(1);
    }

    [Fact]
    public async Task ReconnectedStopsWaitingWhenRecoveryWindowExpires()
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        FakeTimeProvider time = new();
        TestProjectionConnectionState state = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state, timeProvider: time);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);
        await sut.SubscribeAsync("billing", "acme", cancellationToken).ConfigureAwait(true);
        HarnessCheckpoint leave = HarnessCheckpoint.Leave("billing", "acme");
        harness.BlockUntil(leave);
        Task unsubscribe = sut.UnsubscribeAsync("billing", "acme", cancellationToken);
        try
        {
            await harness.WaitForAsync(leave, cancellationToken: cancellationToken)
                .WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            Task reconnected = harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2"));
            reconnected.IsCompleted.ShouldBeFalse();

            time.Advance(TimeSpan.FromSeconds(10));
            await reconnected.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
            state.Current.LastFailureCategory.ShouldBe("RejoinSkipped");
        }
        finally
        {
            harness.Release(leave);
        }

        await unsubscribe.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
        harness.GetHitCount(HarnessCheckpoint.Join("orders", "acme")).ShouldBe(1);
    }

    [Fact]
    public async Task ReconnectedLetsAcquiredJoinFinishAfterGateBudgetExpires()
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        FakeTimeProvider time = new();
        TestProjectionConnectionState state = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state, timeProvider: time);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan completionTimeout = TimeSpan.FromSeconds(5);
        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);

        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnecting()).ConfigureAwait(true);
        HarnessCheckpoint join = HarnessCheckpoint.Join("orders", "acme");
        harness.BlockUntil(join);
        Task reconnected = harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2"));
        try
        {
            await harness.WaitForAsync(join, count: 2, cancellationToken)
                .WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            time.Advance(TimeSpan.FromSeconds(11));
        }
        finally
        {
            harness.Release(join);
        }

        await reconnected.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        state.Current.LastFailureCategory.ShouldBeNull();
    }

    [Fact]
    public async Task ReconnectedSkipsReconciliationWhenPublicationIsSuperseded()
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        using ProjectionConnectionStateService state = new(
            TimeProvider.System,
            NullLogger<ProjectionConnectionStateService>.Instance);
        IReconnectionReconciliationCoordinator coordinator = Substitute.For<IReconnectionReconciliationCoordinator>();
        await using ProjectionSubscriptionService sut = CreateSut(harness, state: state, coordinator: coordinator);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);

        Task reconnecting = Task.CompletedTask;
        using IDisposable observation = state.Subscribe(snapshot =>
        {
            if (snapshot.Status == ProjectionConnectionStatus.Connected)
            {
                reconnecting = harness.RaiseStateAsync(HarnessConnectionStates.Reconnecting());
            }
        }, replay: false);
        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnecting()).ConfigureAwait(true);
        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2")).ConfigureAwait(true);
        await reconnecting.ConfigureAwait(true);

        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Reconnecting);
        _ = await coordinator.DidNotReceive().ReconcileAsync(Arg.Any<CancellationToken>()).ConfigureAwait(true);
    }

    [Fact]
    public async Task PartialDelivery_DropsOneGroup_DeliversTheOther() {
        // FR26c — partial nudge delivery should not cross-contaminate active groups.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestRefreshScheduler refresh = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, scheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        await sut.SubscribeAsync("billing", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        refresh.NudgeRefreshes.Clear();

        harness.DropNextNudge("orders", "acme");
        await harness.PublishNudgeAsync("orders", "acme").ConfigureAwait(true);
        await harness.PublishNudgeAsync("billing", "acme").ConfigureAwait(true);

        refresh.NudgeRefreshes.ShouldBe([("billing", "acme")]);
    }

    [Fact]
    public async Task NudgeReorder_DoesNotReplay_UsesQueueFlushOrder() {
        // FR29a — out-of-order nudges must be deterministically reproducible. Even when the test
        // releases queued nudges in inverse order, the production code processes them as
        // independent refresh requests without command replay.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestRefreshScheduler refresh = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, scheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        await sut.SubscribeAsync("billing", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        refresh.NudgeRefreshes.Clear();

        NudgeQueueToken first = harness.QueueNudge("orders", "acme");
        NudgeQueueToken second = harness.QueueNudge("billing", "acme");

        await harness.ReleaseInOrderAsync([second, first]).ConfigureAwait(true);

        refresh.NudgeRefreshes.ShouldBe([("billing", "acme"), ("orders", "acme")]);
    }

    [Fact]
    public async Task DuplicateNudge_DispatchedToHandlersTwice_DoesNotCrashService() {
        // FR29b — duplicate terminal outcomes must be handled idempotently. The service
        // forwards each call to the scheduler; idempotency is owned by Story 5-5 resolver.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestRefreshScheduler refresh = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, scheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        refresh.NudgeRefreshes.Clear();

        harness.DuplicateNextNudge("orders", "acme", count: 2);
        await harness.PublishNudgeAsync("orders", "acme").ConfigureAwait(true);

        refresh.NudgeRefreshes.ShouldBe([("orders", "acme"), ("orders", "acme")]);
    }

    [Fact]
    public async Task DisposeDuringRejoin_DoesNotCorruptState_AndRespectsDisposalToken() {
        // FR29c — dispose during in-flight rejoin: the join blocked on a checkpoint must complete
        // (faulted/canceled via the disposal token) so DisposeAsync does not deadlock. Production
        // code uses the service's disposal CTS to cancel the rejoin sweep.
        await using FaultInjectingProjectionHubConnection harness = new();
        ProjectionSubscriptionService sut = CreateSut(harness);

        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);

            harness.BlockUntil(HarnessCheckpoint.Join("orders", "acme"));
            Task reconnected = harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2"));

            await sut.DisposeAsync().ConfigureAwait(true);

            // Reconnected may complete cleanly (rejoin saw cancellation) or with an
            // OperationCanceledException; either is acceptable as long as it doesn't hang.
            Exception? failure = await Record.ExceptionAsync(async () => await reconnected.ConfigureAwait(true)).ConfigureAwait(true);
            (failure is null || failure is OperationCanceledException).ShouldBeTrue();
        }
        finally {
            // Drain the still-armed Block so harness disposal does not flag outstanding state.
            harness.Release(HarnessCheckpoint.Join("orders", "acme"));
        }
    }

    [Fact]
    public async Task DisposeDuringBlockedSubscribe_CompletesWithinBoundedWait()
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan completionTimeout = TimeSpan.FromSeconds(3);
        TaskCompletionSource driverDisposing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim releaseDriver = new();
        TestProjectionConnectionState state = new(() =>
        {
            _ = driverDisposing.TrySetResult();
            releaseDriver.Wait(cancellationToken);
        });
        TestRefreshScheduler scheduler = new();
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        _ = options.CurrentValue.Returns(new FcShellOptions());
        ProjectionFallbackPollingDriver fallbackDriver = new(
            state, scheduler, options, NullLogger<ProjectionFallbackPollingDriver>.Instance);
        ProjectionSubscriptionService sut = CreateSut(harness, state, scheduler, fallbackDriver: fallbackDriver);

        harness.BlockUntil(HarnessCheckpoint.Start);
        Task subscribe = sut.SubscribeAsync("orders", "acme", cancellationToken);
        await harness.WaitForAsync(HarnessCheckpoint.Start, cancellationToken: cancellationToken).ConfigureAwait(true);
        Task hubDisposed = harness.WaitForAsync(HarnessCheckpoint.Dispose, cancellationToken: cancellationToken);

        try
        {
            await sut.DisposeAsync().AsTask().WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            await driverDisposing.Task.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            await sut.DisposeAsync().ConfigureAwait(true);

            ObjectDisposedException lateSubscribe = await Should.ThrowAsync<ObjectDisposedException>(
                () => sut.SubscribeAsync("billing", "acme", cancellationToken)
                    .WaitAsync(completionTimeout, cancellationToken)).ConfigureAwait(true);
            lateSubscribe.ObjectName.ShouldBe(typeof(ProjectionSubscriptionService).FullName);
            await sut.UnsubscribeAsync("orders", "acme", cancellationToken)
                .WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            await sut.BlockStaleGroupsAsync().WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);

            subscribe.IsCompleted.ShouldBeFalse();
            harness.GetHitCount(HarnessCheckpoint.Stop).ShouldBe(0);
            harness.GetHitCount(HarnessCheckpoint.Dispose).ShouldBe(0);
        }
        finally
        {
            releaseDriver.Set();
            harness.Release(HarnessCheckpoint.Start);
        }

        ObjectDisposedException originalSubscribe = await Should.ThrowAsync<ObjectDisposedException>(
            () => subscribe.WaitAsync(completionTimeout, cancellationToken)).ConfigureAwait(true);
        originalSubscribe.ObjectName.ShouldBe(typeof(ProjectionSubscriptionService).FullName);
        await hubDisposed.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
        harness.GetHitCount(HarnessCheckpoint.Stop).ShouldBe(1);
        harness.GetHitCount(HarnessCheckpoint.Dispose).ShouldBe(1);
    }

    [Fact]
    public async Task DisposeDuringBlockedCancellationCallbackDoesNotDelayTransportTeardown()
    {
        await using FaultInjectingProjectionHubConnection harness = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TimeSpan completionTimeout = TimeSpan.FromSeconds(3);
        TaskCompletionSource registered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource canceling = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource callbackComplete = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim releaseCallback = new();
        TestRefreshScheduler scheduler = new(async lifetimeToken =>
        {
            using CancellationTokenRegistration registration = lifetimeToken.Register(() =>
            {
                _ = canceling.TrySetResult();
                try
                {
                    releaseCallback.Wait(cancellationToken);
                }
                finally
                {
                    _ = callbackComplete.TrySetResult();
                }
            });
            _ = registered.TrySetResult();
            await callbackComplete.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return 1;
        });
        ProjectionSubscriptionService sut = CreateSut(harness, scheduler: scheduler);

        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);
        Task nudge = harness.PublishNudgeAsync("orders", "acme");
        Task dispose = Task.CompletedTask;
        try
        {
            await registered.Task.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            dispose = Task.Run(() => sut.DisposeAsync().AsTask(), cancellationToken);
            await canceling.Task.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            await dispose.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            callbackComplete.Task.IsCompleted.ShouldBeFalse();
            harness.GetHitCount(HarnessCheckpoint.Stop).ShouldBe(1);
            harness.GetHitCount(HarnessCheckpoint.Dispose).ShouldBe(1);
        }
        finally
        {
            releaseCallback.Set();
            await nudge.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
            await dispose.WaitAsync(completionTimeout, cancellationToken).ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task DuplicateSubscribeDuringReconnect_SafelyDeduplicates_NoExtraJoin() {
        // Story 5-3 deferred — duplicate Subscribe while a reconnect is in flight must not
        // double-join the group.
        await using FaultInjectingProjectionHubConnection harness = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);

        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2")).ConfigureAwait(true);
        int hitsAfterReconnect = harness.GetHitCount(HarnessCheckpoint.Join("orders", "acme"));

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Second SubscribeAsync is a no-op — the group is already active.
        harness.GetHitCount(HarnessCheckpoint.Join("orders", "acme")).ShouldBe(hitsAfterReconnect);
    }

    [Fact]
    public async Task DisposalSuppressesLaterCallbacks_NudgeAfterDispose_DoesNotInvokeNotifier() {
        // Story 5-3 deferred — callback suppression after disposal.
        await using FaultInjectingProjectionHubConnection harness = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = CreateSut(harness, notifier: notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);
        await sut.DisposeAsync().ConfigureAwait(true);

        notifier.Changed.Clear();
        await harness.PublishNudgeAsync("orders", "acme").ConfigureAwait(true);

        notifier.Changed.ShouldBeEmpty();
    }

    [Fact]
    public async Task RejoinFailure_LogsFailureCategoryOnly_NoRawTenantOrException() {
        // FR28 — fault-path log must be sanitized: failure category only.
        await using FaultInjectingProjectionHubConnection harness = new();
        const string sensitive = "tenant=acme group=orders:acme token=Bearer-secret";
        CapturingLogger<ProjectionSubscriptionService> logger = new();
        await using ProjectionSubscriptionService sut = CreateSut(harness, logger: logger);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true);

        harness.FailNext(HarnessCheckpoint.Join("orders", "acme"), new InvalidOperationException(sensitive));
        await harness.RaiseStateAsync(HarnessConnectionStates.Reconnected("conn-2")).ConfigureAwait(true);

        logger.Entries.ShouldNotBeEmpty();
        foreach (CapturingLogger<ProjectionSubscriptionService>.Entry entry in logger.Entries) {
            entry.Message.ShouldNotContain("Bearer-secret");
            entry.Message.ShouldNotContain("acme");
            entry.Message.ShouldNotContain(sensitive);
        }

        logger.Entries.ShouldContain(e => e.Message.Contains("InvalidOperationException", StringComparison.Ordinal));
    }

    // ---------- helpers ----------

    private static ProjectionSubscriptionService CreateSut(
        FaultInjectingProjectionHubConnection harness,
        IProjectionConnectionState? state = null,
        IProjectionFallbackRefreshScheduler? scheduler = null,
        IProjectionChangeNotifier? notifier = null,
        ILogger<ProjectionSubscriptionService>? logger = null,
        ProjectionFallbackPollingDriver? fallbackDriver = null,
        TimeProvider? timeProvider = null,
        IReconnectionReconciliationCoordinator? coordinator = null) {
        const string hubPath = "/hubs/projection-changes";
        EventStoreOptions options = new() {
            BaseAddress = new Uri("https://eventstore.test"),
            RequireAccessToken = false,
            ProjectionChangesHubPath = hubPath,
        };
        FaultInjectingProjectionHubConnectionFactory factory = new(harness, new Uri($"https://eventstore.test{hubPath}"));
        return new ProjectionSubscriptionService(
            global::Microsoft.Extensions.Options.Options.Create(options),
            factory,
            state ?? new TestProjectionConnectionState(),
            scheduler ?? new TestRefreshScheduler(),
            notifier ?? new TestNotifier(),
            logger ?? NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallbackDriver,
            reconciliationCoordinator: coordinator,
            userContextAccessor: new FixedUserContext(),
            timeProvider: timeProvider);
    }

    private sealed class FixedUserContext : IUserContextAccessor {
        public string TenantId => "acme";

        public string UserId => "user-1";
    }

    private sealed class TestProjectionConnectionState(Action? onUnsubscribe = null) : IProjectionConnectionState {
        public ProjectionConnectionSnapshot Current { get; private set; } = new(
            ProjectionConnectionStatus.Connected,
            DateTimeOffset.UtcNow,
            ReconnectAttempt: 0,
            LastFailureCategory: null);

        public IDisposable Subscribe(Action<ProjectionConnectionSnapshot> handler, bool replay = true) {
            if (replay) {
                handler(Current);
            }

            return new Registration(() => onUnsubscribe?.Invoke());
        }

        public void Apply(ProjectionConnectionTransition transition)
            => Current = new ProjectionConnectionSnapshot(
                transition.Status,
                DateTimeOffset.UtcNow,
                transition.ReconnectAttempt,
                transition.FailureCategory);
    }

    private sealed class TestRefreshScheduler(Func<CancellationToken, Task<int>>? onNudge = null) : IProjectionFallbackRefreshScheduler {
        public List<(string ProjectionType, string TenantId)> NudgeRefreshes { get; } = [];

        public IDisposable RegisterLane(ProjectionFallbackLane lane) => new Registration(() => { });

        public Task<int> TriggerFallbackOnceAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task<int> TriggerNudgeRefreshAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default) {
            NudgeRefreshes.Add((projectionType, tenantId));
            return onNudge?.Invoke(cancellationToken) ?? Task.FromResult(1);
        }
    }

    private sealed class TestNotifier : IProjectionChangeNotifier {
        public event Action<string>? ProjectionChanged;
        public List<string> Changed { get; } = [];

        public void NotifyChanged(string projectionType) {
            Changed.Add(projectionType);
            ProjectionChanged?.Invoke(projectionType);
        }
    }

    private sealed class Registration(Action onDispose) : IDisposable {
        public void Dispose() => onDispose();
    }

    private sealed class CapturingLogger<T> : ILogger<T> {
        public List<Entry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add(new Entry(logLevel, formatter(state, exception), exception?.GetType().Name));

        public sealed record Entry(LogLevel Level, string Message, string? ExceptionType);
    }
}
