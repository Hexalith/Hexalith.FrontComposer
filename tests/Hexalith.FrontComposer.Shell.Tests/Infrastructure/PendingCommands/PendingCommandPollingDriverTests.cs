using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Shell.Infrastructure.PendingCommands;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.PendingCommands;

public sealed class PendingCommandPollingDriverTests {
    [Fact]
    public async Task HeldTickDoesNotPreventTheNextPollingTick()
    {
        FakeTimeProvider time = new();
        TaskCompletionSource<int> held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        IPendingCommandPollingCoordinator coordinator = NSubstitute.Substitute.For<IPendingCommandPollingCoordinator>();
        coordinator.PollOnceAsync(NSubstitute.Arg.Any<CancellationToken>()).Returns(_ =>
            Interlocked.Increment(ref calls) == 1 ? held.Task : Task.FromResult(0));
        PendingCommandPollingDriver driver = new(coordinator,
            new StaticOptionsMonitor(new FcShellOptions { PendingCommandPollingIntervalMs = 1_000 }),
            time, NullLogger<PendingCommandPollingDriver>.Instance);
        try {
            driver.Start();
            time.Advance(TimeSpan.FromSeconds(1));
            SpinWait.SpinUntil(() => Volatile.Read(ref calls) == 1, TimeSpan.FromSeconds(2)).ShouldBeTrue();
            time.Advance(TimeSpan.FromSeconds(1));
            SpinWait.SpinUntil(() => Volatile.Read(ref calls) == 2, TimeSpan.FromSeconds(2)).ShouldBeTrue();
        }
        finally {
            held.TrySetResult(0);
            await driver.DisposeAsync();
        }
    }

    [Fact]
    public async Task Driver_TicksAtCommandCadence_WhileProjectionFallbackRemainsConnectedOnly() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 4, 12, 0, 0, TimeSpan.Zero));
        TestPendingPolling pending = new();
        IOptionsMonitor<FcShellOptions> commandOptions = new StaticOptionsMonitor(new FcShellOptions {
            PendingCommandPollingIntervalMs = 1_000,
        });
        PendingCommandPollingDriver commandDriver = new(
            pending,
            commandOptions,
            time,
            NullLogger<PendingCommandPollingDriver>.Instance);

        TestProjectionConnectionState projectionState = new();
        TestProjectionScheduler scheduler = new();
        ProjectionFallbackPollingDriver projectionDriver = new(
            projectionState,
            scheduler,
            new StaticOptionsMonitor(new FcShellOptions { ProjectionFallbackPollingIntervalSeconds = 15 }),
            NullLogger<ProjectionFallbackPollingDriver>.Instance);
        try {
            commandDriver.Start();
            projectionDriver.Start();

            time.Advance(TimeSpan.FromMilliseconds(999));
            pending.Calls.ShouldBe(0);
            scheduler.TriggerCount.ShouldBe(0);

            time.Advance(TimeSpan.FromMilliseconds(1));
            await pending.WaitForCallsAsync(1).ConfigureAwait(true);

            pending.Calls.ShouldBe(1);
            scheduler.TriggerCount.ShouldBe(0);
        }
        finally {
            await commandDriver.DisposeAsync().ConfigureAwait(true);
            await projectionDriver.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1_000, 0)]
    public async Task Driver_EitherPollingSettingZero_DoesNotPoll(int interval, int budget) {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 4, 12, 0, 0, TimeSpan.Zero));
        TestPendingPolling pending = new();
        PendingCommandPollingDriver sut = new(
            pending,
            new StaticOptionsMonitor(new FcShellOptions { PendingCommandPollingIntervalMs = interval, MaxPendingCommandPollingPerTick = budget }),
            time,
            NullLogger<PendingCommandPollingDriver>.Instance);
        try {
            sut.Start();

            time.Advance(TimeSpan.FromSeconds(5));
            await Task.Yield();

            pending.Calls.ShouldBe(0);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1_000, 0)]
    public async Task Driver_PollingOptionsChange_StopsAndRestartsTimer(int interval, int budget) {
        FakeTimeProvider time = new();
        TestPendingPolling pending = new();
        FcShellOptions enabled = new();
        FcShellOptions disabled = new() {
            PendingCommandPollingIntervalMs = interval,
            MaxPendingCommandPollingPerTick = budget,
        };
        FcShellOptions current = enabled;
        var monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(_ => current);
        Action<FcShellOptions, string?>? changed = null;
        monitor.OnChange(Arg.Do<Action<FcShellOptions, string?>>(callback => changed = callback))
            .Returns(Substitute.For<IDisposable>());

        PendingCommandPollingDriver driver = new(pending, monitor, time, NullLogger<PendingCommandPollingDriver>.Instance);
        await using var driverLifetime = driver.ConfigureAwait(true);
        driver.Start();
        time.Advance(TimeSpan.FromSeconds(1));
        await pending.WaitForCallsAsync(1);

        current = disabled;
        changed.ShouldNotBeNull()(current, null);
        time.Advance(TimeSpan.FromSeconds(10));
        pending.Calls.ShouldBe(1);

        current = enabled;
        changed(current, null);
        time.Advance(TimeSpan.FromMilliseconds(999));
        pending.Calls.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(1));
        SpinWait.SpinUntil(() => pending.Calls == 2, TimeSpan.FromSeconds(2)).ShouldBeTrue();
    }

    [Fact]
    public async Task DisposeAsync_WhenPollIgnoresCancellation_CompletesWithinBoundedWait() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 4, 12, 0, 0, TimeSpan.Zero));
        BlockingPendingPolling pending = new();
        PendingCommandPollingDriver sut = new(
            pending,
            new StaticOptionsMonitor(new FcShellOptions { PendingCommandPollingIntervalMs = 1_000 }),
            time,
            NullLogger<PendingCommandPollingDriver>.Instance);
        sut.Start();

        time.Advance(TimeSpan.FromSeconds(1));
        await pending.WaitForStartAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        Task dispose = sut.DisposeAsync().AsTask();
        time.Advance(TimeSpan.FromSeconds(2));
        await dispose.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    [Fact]
    public async Task Tick_SynchronousCoordinatorBlock_DoesNotHoldDriverLockDuringBoundedDispose() {
        FakeTimeProvider time = new();
        using SynchronouslyBlockingPendingPolling pending = new();
        PendingCommandPollingDriver sut = new(
            pending,
            new StaticOptionsMonitor(new FcShellOptions { PendingCommandPollingIntervalMs = 1_000 }),
            time,
            NullLogger<PendingCommandPollingDriver>.Instance);
        sut.Start();
        try {
            time.Advance(TimeSpan.FromSeconds(1));
            await pending.Started.WaitAsync(TestContext.Current.CancellationToken);

            Task dispose = sut.DisposeAsync().AsTask();
            time.Advance(TimeSpan.FromSeconds(2));
            await dispose.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        }
        finally {
            pending.Release();
        }
    }

    [Fact]
    public async Task Tick_FatalCoordinatorFault_RemainsObservableThroughPublishedPollTask() {
        FakeTimeProvider time = new();
        FatalPendingPolling pending = new();
        PendingCommandPollingDriver sut = new(
            pending,
            new StaticOptionsMonitor(new FcShellOptions { PendingCommandPollingIntervalMs = 1_000 }),
            time,
            NullLogger<PendingCommandPollingDriver>.Instance);
        sut.Start();
        time.Advance(TimeSpan.FromSeconds(1));
        await pending.Called.WaitAsync(TestContext.Current.CancellationToken);
        await Task.Yield();

        _ = await Should.ThrowAsync<AccessViolationException>(() => sut.DisposeAsync().AsTask());
    }

    private sealed class TestPendingPolling : IPendingCommandPollingCoordinator {
        private readonly TaskCompletionSource _firstCall = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public Task<int> PollOnceAsync(CancellationToken cancellationToken = default) {
            int calls = Interlocked.Increment(ref _calls);
            if (calls == 1) {
                _ = _firstCall.TrySetResult();
            }

            return Task.FromResult(0);
        }

        public async Task WaitForCallsAsync(int minimum) {
            if (Calls >= minimum) {
                return;
            }

            using CancellationTokenSource cts = new(TimeSpan.FromSeconds(2));
            await _firstCall.Task.WaitAsync(cts.Token).ConfigureAwait(false);
        }
    }

    private sealed class BlockingPendingPolling : IPendingCommandPollingCoordinator {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<int> _neverCompletes = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<int> PollOnceAsync(CancellationToken cancellationToken = default) {
            _ = _started.TrySetResult();
            return _neverCompletes.Task;
        }

        public Task WaitForStartAsync(CancellationToken cancellationToken)
            => _started.Task.WaitAsync(cancellationToken);
    }

    private sealed class SynchronouslyBlockingPendingPolling : IPendingCommandPollingCoordinator, IDisposable {
        private readonly ManualResetEventSlim _release = new(initialState: false);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => _started.Task;

        public Task<int> PollOnceAsync(CancellationToken cancellationToken = default) {
            _ = _started.TrySetResult();
            _release.Wait(CancellationToken.None);
            return Task.FromResult(0);
        }

        public void Release() => _release.Set();
        public void Dispose() => _release.Dispose();
    }

    private sealed class FatalPendingPolling : IPendingCommandPollingCoordinator {
        private readonly TaskCompletionSource _called = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Called => _called.Task;

        public Task<int> PollOnceAsync(CancellationToken cancellationToken = default) {
            _ = _called.TrySetResult();
            return Task.FromException<int>(Activator.CreateInstance<AccessViolationException>());
        }
    }

    private sealed class StaticOptionsMonitor(FcShellOptions value) : IOptionsMonitor<FcShellOptions> {
        public FcShellOptions CurrentValue => value;

        public FcShellOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<FcShellOptions, string?> listener) => new Registration();
    }

    private sealed class TestProjectionConnectionState : IProjectionConnectionState {
        public ProjectionConnectionSnapshot Current { get; } = new(
            ProjectionConnectionStatus.Connected,
            DateTimeOffset.UtcNow,
            ReconnectAttempt: 0,
            LastFailureCategory: null);

        public IDisposable Subscribe(Action<ProjectionConnectionSnapshot> handler, bool replay = true) {
            if (replay) {
                handler(Current);
            }

            return new Registration();
        }

        public void Apply(ProjectionConnectionTransition transition) {
        }
    }

    private sealed class TestProjectionScheduler : IProjectionFallbackRefreshScheduler {
        private int _triggerCount;

        public int TriggerCount => Volatile.Read(ref _triggerCount);

        public IDisposable RegisterLane(ProjectionFallbackLane lane) => new Registration();

        public Task<int> TriggerFallbackOnceAsync(CancellationToken cancellationToken = default) {
            _ = Interlocked.Increment(ref _triggerCount);
            return Task.FromResult(0);
        }

        public Task<int> TriggerNudgeRefreshAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }

    private sealed class Registration : IDisposable {
        public void Dispose() {
        }
    }
}
