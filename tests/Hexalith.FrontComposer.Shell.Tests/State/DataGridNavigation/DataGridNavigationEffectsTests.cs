using System.Collections.Immutable;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.State;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation;

/// <summary>
/// Story 3-6 Task 7 — critical-path tests for <c>DataGridNavigationEffects</c> (ADR-050).
/// </summary>
public sealed class DataGridNavigationEffectsTests {
    private const string Tenant = "acme";
    private const string User = "alice";
    private const string ViewKey = "counter:Hexalith.Samples.Counter.Projections.CounterProjection";

    private static GridViewSnapshot Snap(double scroll = 123, string? sort = "name", bool desc = false) => new(
        scrollTop: scroll,
        filters: ImmutableDictionary<string, string>.Empty
            .WithComparers(StringComparer.Ordinal)
            .Add("Status", "Open"),
        sortColumn: sort,
        sortDescending: desc,
        expandedRowId: "row-42",
        selectedRowId: null,
        capturedAt: new DateTimeOffset(2026, 4, 22, 10, 0, 0, TimeSpan.Zero));

    private static IUserContextAccessor MakeAccessor() {
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(Tenant);
        accessor.UserId.Returns(User);
        return accessor;
    }

    private static IState<DataGridNavigationState> FakeState(
        GridViewSnapshot? snapshot = null,
        HydrationState hydrationState = HydrationState.Idle,
        long scopeGeneration = 0) {
        ImmutableDictionary<string, GridViewSnapshot> views = snapshot is null
            ? ImmutableDictionary<string, GridViewSnapshot>.Empty
            : ImmutableDictionary<string, GridViewSnapshot>.Empty.Add(ViewKey, snapshot);
        IState<DataGridNavigationState> state = Substitute.For<IState<DataGridNavigationState>>();
        state.Value.Returns(new DataGridNavigationState(views, Cap: 50, HydrationState: hydrationState) {
            ScopeGeneration = scopeGeneration,
        });
        return state;
    }

    private static IFrontComposerRegistry EmptyRegistry() {
        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns(Array.Empty<DomainManifest>());
        return registry;
    }

    [Fact]
    public async Task HandleAppInitialized_DispatchesHydratingAndCompleted() {
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleAppInitialized(new AppInitializedAction("c1"), dispatcher);

        dispatcher.Received(1).Dispatch(Arg.Any<DataGridNavigationHydratingAction>());
        dispatcher.Received(1).Dispatch(Arg.Any<DataGridNavigationHydratedCompletedAction>());
    }

    [Fact]
    public async Task HandleAppInitialized_HydratesStoredView() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        var blob = GridViewPersistenceBlob.FromSnapshot(Snap());
        await storage.SetAsync(key, blob, ct);

        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns([
            new("Counter", "counter", Array.Empty<string>(), Array.Empty<string>()),
        ]);

        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), registry);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleAppInitialized(new AppInitializedAction("c1"), dispatcher);

        dispatcher.Received(1).Dispatch(ArgEx.Is<GridViewHydratedAction>(a =>
            a.ViewKey == ViewKey && Math.Abs(a.Snapshot.ScrollTop - 123.0) < 0.001));
    }

    [Fact]
    public async Task HandleAppInitialized_OutOfScopeKey_PrunesAndDoesNotDispatch() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", "deleted-bc:Hexalith.Samples.X");
        await storage.SetAsync(key, GridViewPersistenceBlob.FromSnapshot(Snap()), ct);

        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleAppInitialized(new AppInitializedAction("c1"), dispatcher);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(Arg.Any<GridViewHydratedAction>());
        GridViewPersistenceBlob? after = await storage.GetAsync<GridViewPersistenceBlob>(key, ct);
        after.ShouldBeNull();
    }

    [Fact]
    public async Task HandleClearGridState_RemovesKey() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        await storage.SetAsync(key, GridViewPersistenceBlob.FromSnapshot(Snap()), ct);

        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        await sut.HandleClearGridState(new ClearGridStateAction(ViewKey), Substitute.For<IDispatcher>());

        (await storage.GetAsync<GridViewPersistenceBlob>(key, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task HandleRestoreGridState_BlobExists_DispatchesHydrated() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        await storage.SetAsync(key, GridViewPersistenceBlob.FromSnapshot(Snap()), ct);

        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleRestoreGridState(new RestoreGridStateAction(ViewKey), dispatcher);

        dispatcher.Received(1).Dispatch(ArgEx.Is<GridViewHydratedAction>(a => a.ViewKey == ViewKey));
    }

    [Fact]
    public async Task HandleRestoreGridState_TenantFlipsDuringStorageRead_DoesNotDispatch() {
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        string tenant = Tenant;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(User);
        IStorageService storage = Substitute.For<IStorageService>();
        storage.GetAsync<GridViewPersistenceBlob>(
                StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey),
                Arg.Any<CancellationToken>())
            .Returns(_ => {
                // The prior tenant's blob resolves only after the next tenant became current.
                tenant = "other-tenant";
                return Task.FromResult<GridViewPersistenceBlob?>(GridViewPersistenceBlob.FromSnapshot(Snap()));
            });
        var sut = new DataGridNavigationEffects(storage, accessor, logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleRestoreGridState(new RestoreGridStateAction(ViewKey), dispatcher);

        _ = storage.Received(1).GetAsync<GridViewPersistenceBlob>(Arg.Any<string>(), Arg.Any<CancellationToken>());
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(Arg.Any<GridViewHydratedAction>());
    }

    [Fact]
    public async Task HandleRestoreGridState_NoBlob_DoesNotDispatch() {
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleRestoreGridState(new RestoreGridStateAction(ViewKey), dispatcher);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(Arg.Any<GridViewHydratedAction>());
    }

    [Fact]
    public async Task HandleCaptureGridState_PersistsReducerSnapshotAfterDebounce() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        GridViewSnapshot seeded = Snap(scroll: 456);
        var sut = new DataGridNavigationEffects(
            storage, MakeAccessor(), logger, FakeState(seeded), EmptyRegistry());

        await sut.HandleCaptureGridState(
            new CaptureGridStateAction(ViewKey, seeded),
            Substitute.For<IDispatcher>());

        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        GridViewPersistenceBlob? stored = await storage.GetAsync<GridViewPersistenceBlob>(key, ct);
        stored.ShouldNotBeNull();
        stored.ScrollTop.ShouldBe(456);
    }

    [Fact]
    public async Task HandleCaptureGridState_RechecksScopeAfterDebounceBeforeWriting() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        string? tenant = Tenant;
        string? user = User;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        FakeTimeProvider time = new();
        GridViewSnapshot seeded = Snap(scroll: 456);
        var sut = new DataGridNavigationEffects(
            storage,
            accessor,
            logger,
            FakeState(seeded),
            EmptyRegistry(),
            time);

        Task pending = sut.HandleCaptureGridState(
            new CaptureGridStateAction(ViewKey, seeded),
            Substitute.For<IDispatcher>());

        tenant = "tenant-b";
        user = "user-b";
        time.Advance(TimeSpan.FromMilliseconds(250));
        await pending.ConfigureAwait(true);

        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        (await storage.GetAsync<GridViewPersistenceBlob>(key, ct)).ShouldBeNull();
        string nextKey = StorageKeys.BuildKey("tenant-b", "user-b", "datagrid", ViewKey);
        (await storage.GetAsync<GridViewPersistenceBlob>(nextKey, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task HandleCaptureGridState_ScopeChangesWhileSelectingSnapshot_DoesNotWriteOldKey() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        string? tenant = Tenant;
        string? user = User;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        IState<DataGridNavigationState> state = FakeState();
        state.Value.Returns(_ => {
            tenant = "tenant-b";
            user = "user-b";
            return new DataGridNavigationState(
                ImmutableDictionary<string, GridViewSnapshot>.Empty.Add(ViewKey, Snap(scroll: 999)), Cap: 50);
        });
        InMemoryStorageService storage = new();
        FakeTimeProvider time = new();
        DataGridNavigationEffects sut = new(storage, accessor,
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(), state, EmptyRegistry(), time);

        Task pending = sut.HandleCaptureGridState(
            new CaptureGridStateAction(ViewKey, Snap()), Substitute.For<IDispatcher>());
        time.Advance(TimeSpan.FromMilliseconds(250));
        await pending.ConfigureAwait(true);

        (await storage.GetAsync<GridViewPersistenceBlob>(StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey), ct))
            .ShouldBeNull();
        (await storage.GetAsync<GridViewPersistenceBlob>(StorageKeys.BuildKey("tenant-b", "user-b", "datagrid", ViewKey), ct))
            .ShouldBeNull();
    }

    [Fact]
    public async Task HandleAppInitialized_MalformedViewKey_PrunesAndDoesNotDispatch() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", "broken-key");
        await storage.SetAsync(key, GridViewPersistenceBlob.FromSnapshot(Snap()), ct);

        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleAppInitialized(new AppInitializedAction("c1"), dispatcher);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(Arg.Any<GridViewHydratedAction>());
        (await storage.GetAsync<GridViewPersistenceBlob>(key, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task Dispose_IsIdempotent() {
        ILogger<DataGridNavigationEffects> logger = EnabledLoggerSubstitute.Create<DataGridNavigationEffects>();
        var storage = new InMemoryStorageService();
        var sut = new DataGridNavigationEffects(storage, MakeAccessor(), logger, FakeState(), EmptyRegistry());

        sut.Dispose();
        sut.Dispose(); // Must not throw.

        // Post-dispose handler calls are silent no-ops.
        await sut.HandleClearGridState(new ClearGridStateAction(ViewKey), Substitute.For<IDispatcher>());
    }

    [Fact]
    public async Task HandleCaptureGridState_RapidCapturesSameViewKey_CoalescesToSingleLatestPersist() {
        IStorageService storage = Substitute.For<IStorageService>();
        FakeTimeProvider time = new();
        ImmutableDictionary<string, GridViewSnapshot> currentViews = ImmutableDictionary<string, GridViewSnapshot>.Empty;
        IState<DataGridNavigationState> state = Substitute.For<IState<DataGridNavigationState>>();
        state.Value.Returns(_ => new DataGridNavigationState(currentViews, Cap: 50));

        using DataGridNavigationEffects sut = new(
            storage,
            MakeAccessor(),
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            state,
            EmptyRegistry(),
            time);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        GridViewSnapshot snap1 = Snap(scroll: 100, sort: "first", desc: false);
        currentViews = currentViews.SetItem(ViewKey, snap1);
        Task capture1 = sut.HandleCaptureGridState(new CaptureGridStateAction(ViewKey, snap1), dispatcher);
        time.Advance(TimeSpan.FromMilliseconds(100));

        GridViewSnapshot snap2 = Snap(scroll: 200, sort: "second", desc: false);
        currentViews = currentViews.SetItem(ViewKey, snap2);
        Task capture2 = sut.HandleCaptureGridState(new CaptureGridStateAction(ViewKey, snap2), dispatcher);
        await capture1.ConfigureAwait(true);
        time.Advance(TimeSpan.FromMilliseconds(100));

        GridViewSnapshot snap3 = Snap(scroll: 300, sort: "updated", desc: true);
        currentViews = currentViews.SetItem(ViewKey, snap3);
        Task capture3 = sut.HandleCaptureGridState(new CaptureGridStateAction(ViewKey, snap3), dispatcher);
        await capture2.ConfigureAwait(true);

        // Still 1 ms short of the 250 ms debounce window since capture 3 — nothing may be persisted yet.
        time.Advance(TimeSpan.FromMilliseconds(249));
        await storage.DidNotReceiveWithAnyArgs().SetAsync<GridViewPersistenceBlob>(
            default!, default!, Arg.Any<CancellationToken>());

        // Crossing 250 ms persists only the latest reducer snapshot once.
        time.Advance(TimeSpan.FromMilliseconds(1));
        await capture3.ConfigureAwait(true);

        string expectedKey = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        await storage.Received(1).SetAsync(
            expectedKey,
            Arg.Any<GridViewPersistenceBlob>(),
            Arg.Any<CancellationToken>());
        await storage.Received(1).SetAsync(
            expectedKey,
            ArgEx.Is<GridViewPersistenceBlob>(b =>
                Math.Abs(b.ScrollTop - 300.0) < 0.001
                && b.SortColumn == "updated"
                && b.SortDescending),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCaptureGridState_RapidCapturesDifferentViewKeys_PersistIndependently() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        const string viewKeyA = ViewKey;
        const string viewKeyB = "orders:Hexalith.Samples.Orders.Projections.OrderListProjection";

        InMemoryStorageService storage = new();
        FakeTimeProvider time = new();
        GridViewSnapshot snapA = Snap(scroll: 111, sort: "alpha", desc: false);
        GridViewSnapshot snapB = Snap(scroll: 222, sort: "beta", desc: true);
        ImmutableDictionary<string, GridViewSnapshot> views = ImmutableDictionary<string, GridViewSnapshot>.Empty
            .Add(viewKeyA, snapA)
            .Add(viewKeyB, snapB);
        IState<DataGridNavigationState> state = Substitute.For<IState<DataGridNavigationState>>();
        state.Value.Returns(new DataGridNavigationState(views, Cap: 50));

        using DataGridNavigationEffects sut = new(
            storage,
            MakeAccessor(),
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            state,
            EmptyRegistry(),
            time);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        Task captureA = sut.HandleCaptureGridState(new CaptureGridStateAction(viewKeyA, snapA), dispatcher);
        time.Advance(TimeSpan.FromMilliseconds(100));

        // Capturing viewKeyB must not cancel viewKeyA's pending timer.
        Task captureB = sut.HandleCaptureGridState(new CaptureGridStateAction(viewKeyB, snapB), dispatcher);
        time.Advance(TimeSpan.FromMilliseconds(150));
        await captureA.ConfigureAwait(true);

        string keyA = StorageKeys.BuildKey(Tenant, User, "datagrid", viewKeyA);
        string keyB = StorageKeys.BuildKey(Tenant, User, "datagrid", viewKeyB);
        GridViewPersistenceBlob? storedA = await storage.GetAsync<GridViewPersistenceBlob>(keyA, ct);
        storedA.ShouldNotBeNull();
        storedA.ScrollTop.ShouldBe(111);
        storedA.SortColumn.ShouldBe("alpha");
        (await storage.GetAsync<GridViewPersistenceBlob>(keyB, ct)).ShouldBeNull();

        time.Advance(TimeSpan.FromMilliseconds(100));
        await captureB.ConfigureAwait(true);

        GridViewPersistenceBlob? storedAAfterB = await storage.GetAsync<GridViewPersistenceBlob>(keyA, ct);
        GridViewPersistenceBlob? storedB = await storage.GetAsync<GridViewPersistenceBlob>(keyB, ct);
        storedAAfterB.ShouldNotBeNull();
        storedAAfterB.ScrollTop.ShouldBe(111);
        storedB.ShouldNotBeNull();
        storedB.ScrollTop.ShouldBe(222);
        storedB.SortColumn.ShouldBe("beta");
        storedB.SortDescending.ShouldBeTrue();
    }

    [Fact]
    public async Task HandleClearGridState_CancelsPendingDebouncedCaptureBeforeRemoving() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        InMemoryStorageService storage = new();
        FakeTimeProvider time = new();
        GridViewSnapshot snap = Snap(scroll: 777);
        using DataGridNavigationEffects sut = new(
            storage,
            MakeAccessor(),
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            FakeState(snap),
            EmptyRegistry(),
            time);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        Task pendingCapture = sut.HandleCaptureGridState(new CaptureGridStateAction(ViewKey, snap), dispatcher);
        time.Advance(TimeSpan.FromMilliseconds(100));

        await sut.HandleClearGridState(new ClearGridStateAction(ViewKey), dispatcher);
        time.Advance(TimeSpan.FromMilliseconds(250));
        await pendingCapture.ConfigureAwait(true);

        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        (await storage.GetAsync<GridViewPersistenceBlob>(key, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task HandleStorageReady_WhenIdle_ReHydratesPersistedViewsAfterPrerenderEmptyScope() {
        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        string? tenant = null;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(User);

        InMemoryStorageService storage = new();
        string key = StorageKeys.BuildKey(Tenant, User, "datagrid", ViewKey);
        await storage.SetAsync(key, GridViewPersistenceBlob.FromSnapshot(Snap(scroll: 321, sort: "title", desc: true)), ct);

        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns([
            new("Counter", "counter", Array.Empty<string>(), Array.Empty<string>()),
        ]);

        using DataGridNavigationEffects sut = new(
            storage,
            accessor,
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            FakeState(hydrationState: HydrationState.Idle, scopeGeneration: 5),
            registry);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        // Prerender boot with empty tenant fails closed and leaves HydrationState == Idle.
        await sut.HandleAppInitialized(new AppInitializedAction("corr-init"), dispatcher);
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);

        // Post-auth scope flip triggers HandleStorageReady and hydrates the stored view.
        tenant = Tenant;
        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        dispatcher.Received(1).Dispatch(ArgEx.Is<DataGridNavigationHydratingAction>(a => a.OriginScopeGeneration == 5));
        dispatcher.Received(1).Dispatch(ArgEx.Is<GridViewHydratedAction>(a =>
            a.OriginScopeGeneration == 5
            && a.ViewKey == ViewKey
            && Math.Abs(a.Snapshot.ScrollTop - 321.0) < 0.001
            && a.Snapshot.SortColumn == "title"
            && a.Snapshot.SortDescending));
        dispatcher.Received(1).Dispatch(ArgEx.Is<DataGridNavigationHydratedCompletedAction>(a => a.OriginScopeGeneration == 5));
    }

    [Theory]
    [InlineData(HydrationState.Hydrating)]
    [InlineData(HydrationState.Hydrated)]
    public async Task HandleStorageReady_WhenAlreadyHydratingOrHydrated_NoOps(HydrationState hydrationState) {
        IStorageService storage = Substitute.For<IStorageService>();
        using DataGridNavigationEffects sut = new(
            storage,
            MakeAccessor(),
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            FakeState(hydrationState: hydrationState),
            EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        await storage.DidNotReceiveWithAnyArgs().GetKeysAsync(default!, Arg.Any<CancellationToken>());
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task HandleStorageReady_AfterDispose_NoOps() {
        IStorageService storage = Substitute.For<IStorageService>();
        DataGridNavigationEffects sut = new(
            storage,
            MakeAccessor(),
            EnabledLoggerSubstitute.Create<DataGridNavigationEffects>(),
            FakeState(hydrationState: HydrationState.Idle),
            EmptyRegistry());
        IDispatcher dispatcher = Substitute.For<IDispatcher>();

        sut.Dispose();
        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        await storage.DidNotReceiveWithAnyArgs().GetKeysAsync(default!, Arg.Any<CancellationToken>());
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }
}
