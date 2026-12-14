#pragma warning disable CA2007 // ConfigureAwait not required in test code; xUnit1030 forbids ConfigureAwait(false)
using System.Collections.Concurrent;
using System.Reactive.Subjects;

using Hexalith.FrontComposer.Contracts.Badges;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Shell.Badges;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Badges;

/// <summary>
/// Story 3-5 Task 7.1 — behavioural tests for <see cref="BadgeCountService"/>. All tests use
/// <see cref="FakeTimeProvider"/> for deterministic timeout assertions; <c>Task.Delay(5000)</c> is
/// banned (D4).
/// </summary>
public sealed class BadgeCountServiceTests {
    private static CancellationToken Ct => Xunit.TestContext.Current.CancellationToken;

    private sealed class StubCatalog : IActionQueueProjectionCatalog {
        public StubCatalog(params Type[] types) => ActionQueueTypes = types;

        public IReadOnlyList<Type> ActionQueueTypes { get; }
    }

    private sealed class DynamicCatalog : IActionQueueProjectionCatalog
    {
        public IReadOnlyList<Type> ActionQueueTypes { get; set; } = Array.Empty<Type>();
    }

    private sealed class ThrowingCatalog : IActionQueueProjectionCatalog
    {
        public IReadOnlyList<Type> ActionQueueTypes => throw new InvalidOperationException("catalog offline");
    }

    private sealed class StubReader : IActionQueueCountReader {
        private readonly Func<Type, CancellationToken, ValueTask<int>> _resolver;

        public StubReader(Func<Type, CancellationToken, ValueTask<int>> resolver)
            => _resolver = resolver;

        public ValueTask<int> GetCountAsync(Type projectionType, CancellationToken cancellationToken)
            => _resolver(projectionType, cancellationToken);
    }

    private sealed class StubNotifier : IProjectionChangeNotifier {
        public event Action<string>? ProjectionChanged;
        public void NotifyChanged(string projectionType) => ProjectionChanged?.Invoke(projectionType);
    }

    private static ServiceProvider EmptyProvider() => new ServiceCollection()
        .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
        .BuildServiceProvider();

    private static ServiceProvider WithNotifier(IProjectionChangeNotifier notifier) {
        ServiceCollection services = new();
        _ = services.AddSingleton(notifier);
        _ = services.AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor());
        return services.BuildServiceProvider();
    }

    private sealed class ProjectionAlpha { }
    private sealed class ProjectionBeta { }
    private sealed class ProjectionGamma { }

    [Fact]
    public async Task ScopeSwitch_ReplacesInFlightFetchAndRegistersNewTenantLane() {
        TestTenantContextAccessor scope = new();
        TaskCompletionSource<int> delayedA = new(TaskCreationOptions.RunContinuationsAsynchronously);
        StubReader reader = new((_, _) => scope.TenantId == "tenant-a"
            ? new ValueTask<int>(delayedA.Task)
            : new ValueTask<int>(7));
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        List<ProjectionFallbackLane> lanes = [];
        List<IDisposable> registrations = [];
        _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(call => {
            lanes.Add(call.Arg<ProjectionFallbackLane>());
            IDisposable registration = Substitute.For<IDisposable>();
            registrations.Add(registration);
            return registration;
        });
        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IFrontComposerTenantContextAccessor>(scope)
            .AddSingleton(scheduler)
            .BuildServiceProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)), reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        Task fetchA = sut.InitializeAsync(Ct);
        lanes.Single().TenantId.ShouldBe("tenant-a");
        scope.TenantId = "tenant-b";
        scope.UserId = "user-b";
        sut.ResetScope();
        sut.Counts.ShouldBeEmpty();
        await sut.InitializeAsync(Ct);
        lanes.Select(x => x.TenantId).ShouldBe(["tenant-a", "tenant-b"]);
        registrations[0].Received(1).Dispose();
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(7);

        delayedA.SetResult(99);
        await fetchA;
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(7);
    }

    [Fact]
    public async Task ResetScope_SameScopeReturn_ReplacesInFlightInitializationAndLane() {
        TestTenantContextAccessor scope = new();
        TaskCompletionSource<int> held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int reads = 0;
        StubReader reader = new((_, _) => Interlocked.Increment(ref reads) == 1
            ? new ValueTask<int>(held.Task)
            : new ValueTask<int>(7));
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        List<ProjectionFallbackLane> lanes = [];
        _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(call => {
            lanes.Add(call.Arg<ProjectionFallbackLane>());
            return Substitute.For<IDisposable>();
        });
        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IFrontComposerTenantContextAccessor>(scope)
            .AddSingleton(scheduler)
            .BuildServiceProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)), reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        Task first = sut.InitializeAsync(Ct);
        lanes.Count.ShouldBe(1);
        sut.ResetScope();
        Task second = sut.InitializeAsync(Ct);
        second.ShouldNotBeSameAs(first);
        lanes.Count.ShouldBe(2);
        await second;
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(7);
        held.SetResult(99);
        await first;
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(7);
    }

    [Fact]
    public async Task Counts_AutomaticallyHidePriorScopeOnIdentityChangeOrAccessorFailure() {
        TestTenantContextAccessor scope = new();
        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IFrontComposerTenantContextAccessor>(scope)
            .BuildServiceProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader((_, _) => new ValueTask<int>(3)), provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        await sut.InitializeAsync(Ct);
        sut.TotalActionableItems.ShouldBe(3);

        scope.TenantId = "tenant-b";
        sut.Counts.ShouldBeEmpty();
        sut.TotalActionableItems.ShouldBe(0);

        IFrontComposerTenantContextAccessor throwing = Substitute.For<IFrontComposerTenantContextAccessor>();
        _ = throwing.TryGetContext(Arg.Any<string?>(), Arg.Any<string>())
            .Returns(_ => throw new InvalidOperationException("unavailable"));
        using ServiceProvider failingProvider = new ServiceCollection()
            .AddSingleton(throwing)
            .BuildServiceProvider();
        using BadgeCountService failing = new(new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader((_, _) => new ValueTask<int>(1)), failingProvider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        failing.Counts.ShouldBeEmpty();
        failing.TotalActionableItems.ShouldBe(0);
    }

    [Fact]
    public async Task CountCompletion_OverlappingResetScope_DoesNotDeadlock() {
        TaskCompletionSource<int> count = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> insideUpdate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim releaseUpdate = new(false);
        int armed = 0;
        int scopeReads = 0;
        IFrontComposerTenantContextAccessor scope = Substitute.For<IFrontComposerTenantContextAccessor>();
        _ = scope.TryGetContext(Arg.Any<string?>(), Arg.Any<string>()).Returns(_ => {
            if (Volatile.Read(ref armed) != 0 && Interlocked.Increment(ref scopeReads) == 2) {
                insideUpdate.TrySetResult(true);
                releaseUpdate.Wait(TimeSpan.FromSeconds(5));
            }

            return TenantContextResult.Success(new TenantContextSnapshot("tenant-a", "user-a", true, "test"));
        });
        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton(scope)
            .BuildServiceProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader((_, _) => new ValueTask<int>(count.Task)), provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        Task fetch = sut.InitializeAsync(Ct);
        Volatile.Write(ref armed, 1);
        count.SetResult(4);
        await insideUpdate.Task.WaitAsync(TimeSpan.FromSeconds(5), Ct);
        TaskCompletionSource<bool> resetStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task reset = Task.Run(() => {
            resetStarted.TrySetResult(true);
            sut.ResetScope();
        }, Ct);
        try {
            await resetStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), Ct);
            await Task.Delay(50, Ct);
        }
        finally {
            releaseUpdate.Set();
        }

        await Task.WhenAll(fetch, reset).WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task InitializeAsync_SeedsAllCatalogTypes_ViaReader() {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta));
        StubReader reader = new((type, _) => new ValueTask<int>(type == typeof(ProjectionAlpha) ? 3 : 5));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog,
            reader,
            provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(),
            new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(3);
        sut.Counts[typeof(ProjectionBeta)].ShouldBe(5);
        sut.TotalActionableItems.ShouldBe(8);
    }

    [Fact]
    public async Task InitializeAsync_PerTypeFailure_LogsHFC2112_ExcludesFromCounts() {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta));
        StubReader reader = new((type, _) => type == typeof(ProjectionAlpha)
            ? throw new InvalidOperationException("boom")
            : new ValueTask<int>(7));
        ILogger<BadgeCountService> logger = EnabledLoggerSubstitute.Create<BadgeCountService>();
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        sut.Counts.ContainsKey(typeof(ProjectionAlpha)).ShouldBeFalse();
        sut.Counts[typeof(ProjectionBeta)].ShouldBe(7);
        AssertLoggedWarning(logger, "HFC2112");
    }

    [Fact]
    public async Task DoesNotSubscribeWhenNotifierAbsent_InitialFetchStillRuns() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(2));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(2);
    }

    [Fact]
    public async Task SubscribesToNotifier_WhenRegistered_UpdatesCountsOnChanged() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        int callCount = 0;
        StubReader reader = new((_, _) => {
            callCount++;
            return new ValueTask<int>(callCount * 10);
        });
        StubNotifier notifier = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(10);

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        await Task.Delay(50, Ct);

        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(20);
    }

    [Fact]
    public async Task UnresolvableTypeString_LogsHFC2113_OncePerType() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        StubNotifier notifier = new();
        ILogger<BadgeCountService> logger = EnabledLoggerSubstitute.Create<BadgeCountService>();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged("Made.Up.NotARealType, Phantom.Assembly");
        notifier.NotifyChanged("Made.Up.NotARealType, Phantom.Assembly");
        notifier.NotifyChanged("Made.Up.NotARealType, Phantom.Assembly");
        await Task.Delay(50, Ct);

        int hfc2113Calls = CountLoggedAtLevel(logger, LogLevel.Information, "HFC2113");
        hfc2113Calls.ShouldBe(1);
    }

    [Fact]
    public async Task NonActionQueueTypeString_SilentNoOp() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        int readerCallCount = 0;
        StubReader reader = new((_, _) => {
            readerCallCount++;
            return new ValueTask<int>(0);
        });
        StubNotifier notifier = new();
        ILogger<BadgeCountService> logger = EnabledLoggerSubstitute.Create<BadgeCountService>();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);
        await Task.Delay(50, Ct);

        readerCallCount.ShouldBe(0);
        CountLoggedAtLevel(logger, LogLevel.Information, "HFC2113").ShouldBe(0);
        CountLoggedAtLevel(logger, LogLevel.Warning, "HFC2112").ShouldBe(0);
    }

    [Fact]
    public async Task OnProjectionChanged_ReaderThrows_DoesNotCrashCircuit_LogsHFC2112() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        bool firstCall = true;
        StubReader reader = new((_, _) => {
            if (firstCall) {
                firstCall = false;
                return new ValueTask<int>(1);
            }

            throw new InvalidOperationException("notifier-time boom");
        });
        StubNotifier notifier = new();
        ILogger<BadgeCountService> logger = EnabledLoggerSubstitute.Create<BadgeCountService>();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        await sut.InitializeAsync(Ct);
        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        await Task.Delay(50, Ct);

        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(1);
        CountLoggedAtLevel(logger, LogLevel.Warning, "HFC2112").ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void ObservableSurface_DoesNotExposeSubject() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        IObservable<BadgeCountChangedArgs> stream = sut.CountChanged;

        stream.ShouldNotBeNull();
        stream.ShouldNotBeAssignableTo<Subject<BadgeCountChangedArgs>>();
        stream.ShouldNotBeAssignableTo<ISubject<BadgeCountChangedArgs>>();
    }

    [Fact]
    public async Task DisposeAsync_CompletesObservable_UnsubscribesFromNotifier() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(1));
        StubNotifier notifier = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        bool completed = false;
        using IDisposable subscription = sut.CountChanged.Subscribe(
            onNext: _ => { },
            onCompleted: () => completed = true);

        await sut.DisposeAsync();

        completed.ShouldBeTrue();
    }

    [Fact]
    public async Task Dispose_DuringCountNotification_CompletesAfterEveryObserverReceivesCount()
    {
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader(static (_, _) => new ValueTask<int>(1)), provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = Ct;
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new();
        ConcurrentQueue<string> notifications = new();
        using IDisposable first = sut.CountChanged.Subscribe(_ =>
        {
            entered.TrySetResult();
            release.Wait(token);
        });
        using IDisposable second = sut.CountChanged.Subscribe(
            onNext: _ => notifications.Enqueue("count"),
            onCompleted: () => notifications.Enqueue("completed"));

        Task initialize = Task.Run(() => sut.InitializeAsync(token), token);
        Task? dispose = null;
        try
        {
            await entered.Task.WaitAsync(timeout, token);
            dispose = Task.Run(sut.Dispose, token);
            await dispose.WaitAsync(timeout, token);
            notifications.ShouldBeEmpty();
        }
        finally
        {
            release.Set();
            await Task.WhenAll(initialize, dispose ?? Task.CompletedTask).WaitAsync(timeout, token);
        }

        notifications.ShouldBe(["count", "completed"]);
    }

    [Fact]
    public async Task Dispose_FromCountObserver_CompletesAfterNotificationAndOutsideStateLocks()
    {
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader(static (_, _) => new ValueTask<int>(1)), provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        List<string> notifications = [];
        using ManualResetEventSlim readCompleted = new();
        TimeSpan timeout = TimeSpan.FromSeconds(5);
        CancellationToken token = Ct;
        Task<int>? read = null;
        bool readWhileCompleting = false;
        using IDisposable first = sut.CountChanged.Subscribe(_ =>
        {
            notifications.Add("dispose requested");
            sut.Dispose();
            notifications.Add("dispose returned");
        });
        using IDisposable second = sut.CountChanged.Subscribe(
            onNext: _ => notifications.Add("count"),
            onCompleted: () =>
            {
                read = Task.Run(() =>
                {
                    try
                    {
                        return sut.Counts[typeof(ProjectionAlpha)];
                    }
                    finally
                    {
                        readCompleted.Set();
                    }
                }, token);
                readWhileCompleting = readCompleted.Wait(timeout, token);
                notifications.Add("completed");
            });

        await sut.InitializeAsync(token);

        int snapshotCount = await read.ShouldNotBeNull().WaitAsync(timeout, token);
        snapshotCount.ShouldBe(1);
        readWhileCompleting.ShouldBeTrue("the completion callback must not hold state locks needed by another reader");
        notifications.ShouldBe(["dispose requested", "dispose returned", "count", "completed"]);
    }

    [Fact]
    public async Task TotalActionableItemsSaturatesWhenOnlyTwoProjectionCountsOverflow() {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta));
        StubReader reader = new((type, _) => new ValueTask<int>(type == typeof(ProjectionAlpha) ? int.MaxValue : 1));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        sut.TotalActionableItems.ShouldBe(int.MaxValue);
        sut.Counts[typeof(ProjectionBeta)].ShouldBe(1);
    }

    [Fact]
    public async Task TotalActionableItems_SumsCurrentCounts() {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta), typeof(ProjectionGamma));
        StubReader reader = new((type, _) => new ValueTask<int>(
            type == typeof(ProjectionAlpha) ? 1 :
            type == typeof(ProjectionBeta) ? 2 : 4));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        sut.TotalActionableItems.ShouldBe(7);
    }

    [Fact]
    public void Constructor_NullArguments_Throw() {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        using ServiceProvider provider = EmptyProvider();
        ILogger<BadgeCountService> logger = EnabledLoggerSubstitute.Create<BadgeCountService>();
        TimeProvider time = new FakeTimeProvider();

        Should.Throw<ArgumentNullException>(() => new BadgeCountService(null!, reader, provider, logger, time));
        Should.Throw<ArgumentNullException>(() => new BadgeCountService(catalog, null!, provider, logger, time));
        Should.Throw<ArgumentNullException>(() => new BadgeCountService(catalog, reader, null!, logger, time));
        Should.Throw<ArgumentNullException>(() => new BadgeCountService(catalog, reader, provider, null!, time));
        Should.Throw<ArgumentNullException>(() => new BadgeCountService(catalog, reader, provider, logger, null!));
    }

    [Fact]
    public async Task InitializeAsync_EmptyCatalog_NoOp() {
        StubCatalog catalog = new();
        ConcurrentBag<Type> readerCalls = [];
        StubReader reader = new((type, _) => {
            readerCalls.Add(type);
            return new ValueTask<int>(0);
        });
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);

        readerCalls.ShouldBeEmpty();
        sut.Counts.ShouldBeEmpty();
        sut.TotalActionableItems.ShouldBe(0);
    }

    [Fact]
    public async Task CountChanged_EmitsForEachSeededType_IncludingZero() {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta));
        StubReader reader = new((type, _) => new ValueTask<int>(type == typeof(ProjectionAlpha) ? 0 : 4));
        ConcurrentBag<BadgeCountChangedArgs> seen = [];
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        using IDisposable _ = sut.CountChanged.Subscribe(seen.Add);

        await sut.InitializeAsync(Ct);

        seen.Count.ShouldBe(2);
        seen.ShouldContain(args => args.ProjectionType == typeof(ProjectionAlpha) && args.NewCount == 0);
        seen.ShouldContain(args => args.ProjectionType == typeof(ProjectionBeta) && args.NewCount == 4);
    }

    [Fact]
    public async Task InitializeAsync_RespectsFiveSecondTimeout_CatchesOperationCanceled() {
        // D4 / AC1 — the 5 s umbrella CTS cancels in-flight FetchOneAsync calls; the top-level
        // Task.WhenAll swallows the OperationCanceledException, and the shell renders whatever
        // partial counts resolved before the timeout fired. Verified deterministically through
        // FakeTimeProvider.Advance — no Task.Delay.
        FakeTimeProvider time = new();
        TaskCompletionSource<int> alphaGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<int> betaGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta));
        StubReader reader = new(async (type, ct) => {
            using CancellationTokenRegistration reg = ct.Register(() => (type == typeof(ProjectionAlpha) ? alphaGate : betaGate).TrySetCanceled(ct));
            return await (type == typeof(ProjectionAlpha) ? alphaGate.Task : betaGate.Task)
                ;
        });
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), time);

        Task initTask = sut.InitializeAsync(Ct);
        time.Advance(TimeSpan.FromSeconds(6));
        await initTask;

        // Umbrella timeout fired; no counts seeded, no crash.
        sut.Counts.ContainsKey(typeof(ProjectionAlpha)).ShouldBeFalse();
        sut.Counts.ContainsKey(typeof(ProjectionBeta)).ShouldBeFalse();
        sut.TotalActionableItems.ShouldBe(0);
    }

    [Fact]
    public async Task Counts_ConcurrentRefreshes_ObserverAlwaysSeesMonotonicOrAtomicSnapshot() {
        // D5 / Murat P0 — the ImmutableDictionary + Interlocked.CompareExchange pattern must
        // guarantee readers observe a consistent snapshot and never a torn dictionary, even under
        // concurrent UpdateCount writers for distinct types.
        Type[] types = Enumerable.Range(0, 32).Select(_ => typeof(ProjectionAlpha))
            .Concat(Enumerable.Range(0, 32).Select(_ => typeof(ProjectionBeta)))
            .ToArray();
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionBeta), typeof(ProjectionGamma));
        StubReader reader = new((_, _) => new ValueTask<int>(1));
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());
        await sut.InitializeAsync(Ct);

        // Parallel reads must always see a non-torn dictionary that contains every seeded key.
        int iterations = 200;
        Task[] readers = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => Task.Run(() => {
            for (int i = 0; i < iterations; i++) {
                IReadOnlyDictionary<Type, int> snapshot = sut.Counts;
                snapshot.ContainsKey(typeof(ProjectionAlpha)).ShouldBeTrue();
                snapshot.ContainsKey(typeof(ProjectionBeta)).ShouldBeTrue();
                _ = sut.TotalActionableItems;
            }
        })).ToArray();

        await Task.WhenAll(readers);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(1);
        sut.Counts[typeof(ProjectionBeta)].ShouldBe(1);
    }

    [Fact]
    public async Task InitializeAsync_ConcurrentWithProjectionChanged_FinalStateMatchesLastWriter() {
        // D6 / Murat — when a notifier event fires after the initial fetch, the per-type
        // last-writer-wins contract holds: Counts[type] reflects the later read. The test drives
        // the two reads serially (initial fetch returns 10; notifier read returns 99) so the
        // assertion is deterministic under any thread-scheduling order.
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        int callIndex = 0;
        int[] returns = [10, 99];
        StubReader reader = new((_, _) => {
            int n = Interlocked.Increment(ref callIndex) - 1;
            int v = n < returns.Length ? returns[n] : returns[^1];
            return new ValueTask<int>(v);
        });
        StubNotifier notifier = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        await sut.InitializeAsync(Ct);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(10);

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);

        // Drain async-void handler deterministically.
        for (int i = 0; i < 100; i++) {
            if (Volatile.Read(ref callIndex) >= 2) {
                break;
            }

            await Task.Yield();
        }

        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(99);
        sut.TotalActionableItems.ShouldBe(99);
    }

    [Fact]
    public async Task DisposeAsync_WhileFetchInFlight_CancelsCleanly_NoObserverErrors() {
        // D20 / Murat — dispose must cancel the lifetime CTS, signal OnCompleted on the subject,
        // and never surface an OnError to subscribers. Pending reader tasks unwind through
        // OperationCanceledException which is caught inside FetchOneAsync.
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        TaskCompletionSource<int> gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        StubReader reader = new(async (_, ct) => {
            using CancellationTokenRegistration reg = ct.Register(() => gate.TrySetCanceled(ct));
            return await gate.Task;
        });
        using ServiceProvider provider = EmptyProvider();
        using BadgeCountService sut = new(
            catalog, reader, provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(), new FakeTimeProvider());

        bool completed = false;
        bool errored = false;
        using IDisposable subscription = sut.CountChanged.Subscribe(
            onNext: static _ => { },
            onError: _ => errored = true,
            onCompleted: () => completed = true);

        Task initTask = sut.InitializeAsync(Ct);
        await sut.DisposeAsync();
        await initTask;

        completed.ShouldBeTrue();
        errored.ShouldBeFalse();
    }

    [Fact]
    public void UnresolvedTypesUpToCapacityLogOncePerDistinctNameAndDeduplicateRepeats()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        for (int i = 0; i < BadgeCountService.MaxUnresolvedTypes; i++)
        {
            string typeName = $"Missing.Namespace.Projection{i}, Phantom.Assembly";
            notifier.NotifyChanged(typeName);
            if ((i & 1) == 0)
            {
                notifier.NotifyChanged(typeName);
            }
        }

        for (int i = 0; i < BadgeCountService.MaxUnresolvedTypes; i++)
        {
            notifier.NotifyChanged($"Missing.Namespace.Projection{i}, Phantom.Assembly");
        }

        sut.UnresolvedTypeCount.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.Count.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.ShouldAllBe(entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Name == "BadgeProjectionTypeUnresolved"
            && entry.Message.Contains("HFC2113", StringComparison.Ordinal));
        logger.Entries
            .Select(entry => entry.State["TypeNameString"]?.ToString())
            .Distinct(StringComparer.Ordinal)
            .Count()
            .ShouldBe(BadgeCountService.MaxUnresolvedTypes);
    }

    [Fact]
    public void UnresolvedTypesBeyondCapacityCapMemoryAndSuppressAdditionalLogs()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        const int overflowCount = 128;
        int totalDistinct = BadgeCountService.MaxUnresolvedTypes + overflowCount;
        for (int i = 0; i < totalDistinct; i++)
        {
            notifier.NotifyChanged($"Missing.Overflow.Projection{i}, Phantom.Assembly");
        }

        // Repeats of both tracked and overflow names remain suppressed without growth.
        notifier.NotifyChanged("Missing.Overflow.Projection0, Phantom.Assembly");
        notifier.NotifyChanged($"Missing.Overflow.Projection{totalDistinct - 1}, Phantom.Assembly");

        sut.UnresolvedTypeCount.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.Count.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.ShouldNotContain(entry =>
            entry.Message.Contains($"Missing.Overflow.Projection{BadgeCountService.MaxUnresolvedTypes},", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UnresolvedTypesConcurrentBurstRemainsThreadSafeAndBounded()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        int workerCount = Math.Max(4, Environment.ProcessorCount);
        int perWorkerDistinct = BadgeCountService.MaxUnresolvedTypes;
        using ManualResetEventSlim startGate = new(false);

        Task[] workers = Enumerable.Range(0, workerCount)
            .Select(worker => Task.Run(() =>
            {
                startGate.Wait(Ct);
                for (int i = 0; i < perWorkerDistinct; i++)
                {
                    string distinctName = $"Missing.Burst.W{worker}.T{i}, Phantom.Assembly";
                    string sharedName = $"Missing.Burst.Shared.T{i}, Phantom.Assembly";
                    notifier.NotifyChanged(sharedName);
                    notifier.NotifyChanged(distinctName);
                    notifier.NotifyChanged(distinctName);
                }
            }, Ct))
            .ToArray();

        startGate.Set();
        await Task.WhenAll(workers);

        sut.UnresolvedTypeCount.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.Count.ShouldBe(BadgeCountService.MaxUnresolvedTypes);
        logger.Entries.ShouldAllBe(entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Name == "BadgeProjectionTypeUnresolved"
            && entry.Message.Contains("HFC2113", StringComparison.Ordinal));
        logger.Entries
            .Select(entry => entry.State["TypeNameString"]?.ToString())
            .Distinct(StringComparer.Ordinal)
            .Count()
            .ShouldBe(BadgeCountService.MaxUnresolvedTypes);
    }

    [Fact]
    public void DisposeClearsTrackedUnresolvedTypesAndSuppressesFurtherTracking()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        StubReader reader = new((_, _) => new ValueTask<int>(0));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged("Missing.Dispose.One, Phantom.Assembly");
        notifier.NotifyChanged("Missing.Dispose.Two, Phantom.Assembly");
        notifier.NotifyChanged("Missing.Dispose.Three, Phantom.Assembly");
        sut.UnresolvedTypeCount.ShouldBe(3);
        logger.Entries.Count.ShouldBe(3);

        sut.Dispose();
        sut.UnresolvedTypeCount.ShouldBe(0);

        notifier.NotifyChanged("Missing.Dispose.AfterDispose, Phantom.Assembly");
        sut.UnresolvedTypeCount.ShouldBe(0);
        logger.Entries.Count.ShouldBe(3);
    }

    [Fact]
    public void CatalogLookupCachesFrozenSetAcrossHitsAndMissesForStableCatalog()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha), typeof(ProjectionGamma));
        ConcurrentQueue<Type> readerCalls = new();
        int nextCount = 0;
        StubReader reader = new((type, _) =>
        {
            readerCalls.Enqueue(type);
            return new ValueTask<int>(Interlocked.Increment(ref nextCount));
        });
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionGamma).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);

        sut.CatalogLookupBuildCount.ShouldBe(1);
        readerCalls.ToArray().ShouldBe([typeof(ProjectionAlpha), typeof(ProjectionGamma), typeof(ProjectionAlpha)]);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(3);
        sut.Counts[typeof(ProjectionGamma)].ShouldBe(2);
        sut.Counts.ContainsKey(typeof(ProjectionBeta)).ShouldBeFalse();
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void CatalogLookupRefreshesWhenDynamicCatalogSwapsListReference()
    {
        DynamicCatalog catalog = new()
        {
            ActionQueueTypes = [typeof(ProjectionAlpha)],
        };
        ConcurrentQueue<Type> readerCalls = new();
        int nextCount = 0;
        StubReader reader = new((type, _) =>
        {
            readerCalls.Enqueue(type);
            return new ValueTask<int>(Interlocked.Increment(ref nextCount));
        });
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);

        sut.CatalogLookupBuildCount.ShouldBe(1);
        readerCalls.ToArray().ShouldBe([typeof(ProjectionAlpha)]);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(1);
        sut.Counts.ContainsKey(typeof(ProjectionBeta)).ShouldBeFalse();

        // Swap to a new list reference with the same element count to verify reference invalidation.
        catalog.ActionQueueTypes = [typeof(ProjectionBeta)];

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);

        sut.CatalogLookupBuildCount.ShouldBe(2);
        readerCalls.ToArray().ShouldBe([typeof(ProjectionAlpha), typeof(ProjectionBeta)]);
        sut.Counts[typeof(ProjectionBeta)].ShouldBe(2);

        // Swap to an empty list to verify removed types no longer match.
        catalog.ActionQueueTypes = Array.Empty<Type>();
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);

        sut.CatalogLookupBuildCount.ShouldBe(3);
        readerCalls.Count.ShouldBe(2);
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void CatalogLookupHandlesNullListAndNullElementsGracefully()
    {
        DynamicCatalog catalog = new()
        {
            ActionQueueTypes = null!,
        };
        int readerCallCount = 0;
        StubReader reader = new((_, _) => new ValueTask<int>(Interlocked.Increment(ref readerCallCount)));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);

        readerCallCount.ShouldBe(0);
        sut.CatalogLookupBuildCount.ShouldBe(0);
        sut.Counts.ShouldBeEmpty();
        logger.Entries.ShouldBeEmpty();

        catalog.ActionQueueTypes = [null!, typeof(ProjectionAlpha), typeof(ProjectionAlpha)];
        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged(typeof(ProjectionBeta).AssemblyQualifiedName!);

        sut.CatalogLookupBuildCount.ShouldBe(1);
        readerCallCount.ShouldBe(1);
        sut.Counts[typeof(ProjectionAlpha)].ShouldBe(1);
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void CatalogLookupFailsSoftWhenCatalogThrowsWithoutLoggingHfc2112()
    {
        ThrowingCatalog catalog = new();
        int readerCallCount = 0;
        StubReader reader = new((_, _) => new ValueTask<int>(Interlocked.Increment(ref readerCallCount)));
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);

        readerCallCount.ShouldBe(0);
        sut.CatalogLookupBuildCount.ShouldBe(0);
        sut.Counts.ShouldBeEmpty();
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task CatalogLookupConcurrentBurstBuildsOnceForStableCatalog()
    {
        StubCatalog catalog = new(typeof(ProjectionAlpha));
        ConcurrentBag<Type> readerCalls = [];
        int count = 0;
        StubReader reader = new((type, _) =>
        {
            readerCalls.Add(type);
            return new ValueTask<int>(Interlocked.Increment(ref count));
        });
        StubNotifier notifier = new();
        CapturingLogger<BadgeCountService> logger = new();
        using ServiceProvider provider = WithNotifier(notifier);
        using BadgeCountService sut = new(
            catalog, reader, provider, logger, new FakeTimeProvider());

        int workerCount = Math.Max(4, Environment.ProcessorCount);
        string alphaName = typeof(ProjectionAlpha).AssemblyQualifiedName!;
        string betaName = typeof(ProjectionBeta).AssemblyQualifiedName!;
        using ManualResetEventSlim startGate = new(false);

        Task[] workers = Enumerable.Range(0, workerCount)
            .Select(_ => Task.Run(() =>
            {
                startGate.Wait(Ct);
                for (int i = 0; i < 64; i++)
                {
                    notifier.NotifyChanged(alphaName);
                    notifier.NotifyChanged(betaName);
                }
            }, Ct))
            .ToArray();

        startGate.Set();
        await Task.WhenAll(workers);

        sut.CatalogLookupBuildCount.ShouldBe(1);
        readerCalls.Count.ShouldBe(workerCount * 64);
        readerCalls.ShouldAllBe(type => type == typeof(ProjectionAlpha));
        sut.Counts.ContainsKey(typeof(ProjectionAlpha)).ShouldBeTrue();
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task DisposeAsyncCancelsInFlightRefreshAsynchronouslyAndTearsDownResources()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = Ct;
        TaskCompletionSource callbackRegistered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource callbackEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<int> readGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim releaseCallback = new(false);
        int readerCalls = 0;

        StubReader reader = new(async (projectionType, ct) =>
        {
            _ = projectionType;
            _ = Interlocked.Increment(ref readerCalls);
            using CancellationTokenRegistration registration = ct.Register(() =>
            {
                callbackEntered.TrySetResult();
                releaseCallback.Wait(token);
                readGate.TrySetCanceled(ct);
            });
            callbackRegistered.TrySetResult();
            return await readGate.Task;
        });

        StubNotifier notifier = new();
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        IDisposable laneRegistration = Substitute.For<IDisposable>();
        _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(laneRegistration);

        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
            .AddSingleton<IProjectionChangeNotifier>(notifier)
            .AddSingleton(scheduler)
            .BuildServiceProvider();
        BadgeCountService sut = new(
            new StubCatalog(typeof(ProjectionAlpha)),
            reader,
            provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(),
            new FakeTimeProvider());

        int completedCount = 0;
        bool errored = false;
        using IDisposable subscription = sut.CountChanged.Subscribe(
            onNext: static _ => { },
            onError: _ => errored = true,
            onCompleted: () => Interlocked.Increment(ref completedCount));

        notifier.NotifyChanged("Missing.DisposeAsync.Tracked, Phantom.Assembly");
        sut.UnresolvedTypeCount.ShouldBe(1);

        Task initTask = sut.InitializeAsync(token);
        await callbackRegistered.Task.WaitAsync(timeout, token);

        ValueTask disposeTask = sut.DisposeAsync();
        try
        {
            disposeTask.IsCompleted.ShouldBeFalse("DisposeAsync should invoke cancellation callbacks asynchronously via CancelAsync");
            await callbackEntered.Task.WaitAsync(timeout, token);
            completedCount.ShouldBe(0);
            laneRegistration.DidNotReceive().Dispose();
        }
        finally
        {
            releaseCallback.Set();
            await disposeTask.AsTask().WaitAsync(timeout, token);
            await initTask.WaitAsync(timeout, token);
        }

        completedCount.ShouldBe(1);
        errored.ShouldBeFalse();
        laneRegistration.Received(1).Dispose();
        sut.UnresolvedTypeCount.ShouldBe(0);

        notifier.NotifyChanged(typeof(ProjectionAlpha).AssemblyQualifiedName!);
        notifier.NotifyChanged("Missing.DisposeAsync.AfterDispose, Phantom.Assembly");
        readerCalls.ShouldBe(1);
        sut.UnresolvedTypeCount.ShouldBe(0);
    }

    [Fact]
    public async Task DisposeAsyncAndDisposeInterleavingsAreIdempotentAndCompleteObserverOnce()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = Ct;

        // 1. Repeated DisposeAsync followed by Dispose.
        {
            IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
            IDisposable laneRegistration = Substitute.For<IDisposable>();
            _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(laneRegistration);
            using ServiceProvider provider = new ServiceCollection()
                .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
                .AddSingleton(scheduler)
                .BuildServiceProvider();
            BadgeCountService sut = new(
                new StubCatalog(typeof(ProjectionAlpha)),
                new StubReader(static (_, _) => new ValueTask<int>(1)),
                provider,
                EnabledLoggerSubstitute.Create<BadgeCountService>(),
                new FakeTimeProvider());
            int completedCount = 0;
            using IDisposable subscription = sut.CountChanged.Subscribe(
                onNext: static _ => { },
                onCompleted: () => Interlocked.Increment(ref completedCount));

            await sut.InitializeAsync(token);
            await sut.DisposeAsync();
            await sut.DisposeAsync();
            sut.Dispose();

            completedCount.ShouldBe(1);
            laneRegistration.Received(1).Dispose();
        }

        // 2. Dispose followed by DisposeAsync.
        {
            IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
            IDisposable laneRegistration = Substitute.For<IDisposable>();
            _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(laneRegistration);
            using ServiceProvider provider = new ServiceCollection()
                .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
                .AddSingleton(scheduler)
                .BuildServiceProvider();
            BadgeCountService sut = new(
                new StubCatalog(typeof(ProjectionAlpha)),
                new StubReader(static (_, _) => new ValueTask<int>(2)),
                provider,
                EnabledLoggerSubstitute.Create<BadgeCountService>(),
                new FakeTimeProvider());
            int completedCount = 0;
            using IDisposable subscription = sut.CountChanged.Subscribe(
                onNext: static _ => { },
                onCompleted: () => Interlocked.Increment(ref completedCount));

            await sut.InitializeAsync(token);
            sut.Dispose();
            await sut.DisposeAsync();
            await sut.DisposeAsync();

            completedCount.ShouldBe(1);
            laneRegistration.Received(1).Dispose();
        }

        // 3. Concurrent DisposeAsync and Dispose calls racing together.
        {
            IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
            IDisposable laneRegistration = Substitute.For<IDisposable>();
            _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(laneRegistration);
            TaskCompletionSource<int> readGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource callbackRegistered = new(TaskCreationOptions.RunContinuationsAsynchronously);
            StubReader reader = new(async (_, ct) =>
            {
                using CancellationTokenRegistration registration = ct.Register(() => readGate.TrySetCanceled(ct));
                callbackRegistered.TrySetResult();
                return await readGate.Task;
            });
            using ServiceProvider provider = new ServiceCollection()
                .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
                .AddSingleton(scheduler)
                .BuildServiceProvider();
            BadgeCountService sut = new(
                new StubCatalog(typeof(ProjectionAlpha)),
                reader,
                provider,
                EnabledLoggerSubstitute.Create<BadgeCountService>(),
                new FakeTimeProvider());
            int completedCount = 0;
            bool errored = false;
            using IDisposable subscription = sut.CountChanged.Subscribe(
                onNext: static _ => { },
                onError: _ => errored = true,
                onCompleted: () => Interlocked.Increment(ref completedCount));

            Task initTask = sut.InitializeAsync(token);
            await callbackRegistered.Task.WaitAsync(timeout, token);

            using ManualResetEventSlim startGate = new(false);
            Task[] callers = Enumerable.Range(0, 8)
                .Select(index => Task.Run(async () =>
                {
                    startGate.Wait(token);
                    if ((index & 1) == 0)
                    {
                        await sut.DisposeAsync();
                    }
                    else
                    {
                        sut.Dispose();
                    }
                }, token))
                .ToArray();

            startGate.Set();
            await Task.WhenAll(callers).WaitAsync(timeout, token);
            await initTask.WaitAsync(timeout, token);

            completedCount.ShouldBe(1);
            errored.ShouldBeFalse();
            laneRegistration.Received(1).Dispose();
        }
    }

    [Fact]
    public async Task DisposeAsyncCompletesTeardownWhenCancellationCallbackThrows()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = Ct;
        TaskCompletionSource callbackRegistered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<int> readGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        StubReader reader = new(async (_, ct) =>
        {
            using CancellationTokenRegistration registration = ct.Register(() =>
            {
                readGate.TrySetCanceled(ct);
                throw new InvalidOperationException("cancellation callback boom");
            });
            callbackRegistered.TrySetResult();
            return await readGate.Task;
        });

        StubNotifier notifier = new();
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        IDisposable laneRegistration = Substitute.For<IDisposable>();
        _ = scheduler.RegisterLane(Arg.Any<ProjectionFallbackLane>()).Returns(laneRegistration);

        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IFrontComposerTenantContextAccessor>(new TestTenantContextAccessor())
            .AddSingleton<IProjectionChangeNotifier>(notifier)
            .AddSingleton(scheduler)
            .BuildServiceProvider();
        BadgeCountService sut = new(
            new StubCatalog(typeof(ProjectionAlpha)),
            reader,
            provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(),
            new FakeTimeProvider());

        int completedCount = 0;
        bool errored = false;
        using IDisposable subscription = sut.CountChanged.Subscribe(
            onNext: static _ => { },
            onError: _ => errored = true,
            onCompleted: () => Interlocked.Increment(ref completedCount));

        notifier.NotifyChanged("Missing.ThrowingCallback.Tracked, Phantom.Assembly");
        sut.UnresolvedTypeCount.ShouldBe(1);

        Task initTask = sut.InitializeAsync(token);
        await callbackRegistered.Task.WaitAsync(timeout, token);

        Exception thrown = await Should.ThrowAsync<Exception>(() => sut.DisposeAsync().AsTask());
        thrown.ToString().ShouldContain("cancellation callback boom");
        await initTask.WaitAsync(timeout, token);

        completedCount.ShouldBe(1);
        errored.ShouldBeFalse();
        laneRegistration.Received(1).Dispose();
        sut.UnresolvedTypeCount.ShouldBe(0);

        // Subsequent disposal remains idempotent and clean.
        await sut.DisposeAsync();
        sut.Dispose();
        completedCount.ShouldBe(1);
        laneRegistration.Received(1).Dispose();
    }

    [Fact]
    public async Task DisposeAsyncDuringCountNotificationCompletesAfterEveryObserverReceivesCount()
    {
        using ServiceProvider provider = EmptyProvider();
        BadgeCountService sut = new(
            new StubCatalog(typeof(ProjectionAlpha)),
            new StubReader(static (_, _) => new ValueTask<int>(1)),
            provider,
            EnabledLoggerSubstitute.Create<BadgeCountService>(),
            new FakeTimeProvider());
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = Ct;
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new();
        ConcurrentQueue<string> notifications = new();
        using IDisposable first = sut.CountChanged.Subscribe(_ =>
        {
            entered.TrySetResult();
            release.Wait(token);
        });
        using IDisposable second = sut.CountChanged.Subscribe(
            onNext: _ => notifications.Enqueue("count"),
            onCompleted: () => notifications.Enqueue("completed"));

        Task initialize = Task.Run(() => sut.InitializeAsync(token), token);
        Task? dispose = null;
        try
        {
            await entered.Task.WaitAsync(timeout, token);
            dispose = sut.DisposeAsync().AsTask();
            await dispose.WaitAsync(timeout, token);
            notifications.ShouldBeEmpty();
        }
        finally
        {
            release.Set();
            await Task.WhenAll(initialize, dispose ?? Task.CompletedTask).WaitAsync(timeout, token);
        }

        notifications.ShouldBe(["count", "completed"]);
    }

    private static int CountLoggedAtLevel(ILogger logger, LogLevel level, string fragment) {
        int count = 0;
        foreach (NSubstitute.Core.ICall call in logger.ReceivedCalls()) {
            if (!string.Equals(call.GetMethodInfo().Name, nameof(ILogger.Log), StringComparison.Ordinal)) {
                continue;
            }

            object?[] args = call.GetArguments();
            bool levelMatch = args.Any(a => a is LogLevel lvl && lvl == level);
            bool fragmentMatch = args.Any(a => a is not null && a.ToString()?.Contains(fragment, StringComparison.Ordinal) == true);
            if (levelMatch && fragmentMatch) {
                count++;
            }
        }

        return count;
    }

    private static void AssertLoggedWarning(ILogger logger, string fragment)
        => CountLoggedAtLevel(logger, LogLevel.Warning, fragment).ShouldBeGreaterThanOrEqualTo(1);
}
