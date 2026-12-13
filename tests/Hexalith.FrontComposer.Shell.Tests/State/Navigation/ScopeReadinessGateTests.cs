using System.Collections.Immutable;
using System.Reflection;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.State;
using Hexalith.FrontComposer.Shell.State.CapabilityDiscovery;
using Hexalith.FrontComposer.Shell.State.CommandPalette;
using Hexalith.FrontComposer.Shell.State.Density;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.Theme;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.Navigation;

/// <summary>
/// Story 3-6 Task 5.8 (D20 / A3) — exactly-once <see cref="StorageReadyAction"/> dispatch under
/// concurrent handler invocations.
/// </summary>
public sealed class ScopeReadinessGateTests {
    private static FrontComposerNavigationState BaseState(bool storageReady = false) => new(
        SidebarCollapsed: false,
        CollapsedGroups: ImmutableDictionary<string, bool>.Empty.WithComparers(StringComparer.Ordinal),
        CurrentViewport: ViewportTier.Desktop,
        StorageReady: storageReady);

    private static IState<FrontComposerNavigationState> FakeState(FrontComposerNavigationState value) {
        IState<FrontComposerNavigationState> state = Substitute.For<IState<FrontComposerNavigationState>>();
        state.Value.Returns(value);
        return state;
    }

    private static IUserContextAccessor MakeAccessor(string? tenant, string? user) {
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(tenant);
        accessor.UserId.Returns(user);
        return accessor;
    }

    [Fact]
    public async Task EvaluateAsync_DispatchesStorageReadyOnceAfterObservedEmptyToReadyTransition() {
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        string? tenant = null;
        string? user = "alice";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);

        tenant = "acme";
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.Received(1).Dispatch(Arg.Any<StorageReadyAction>());
        logger.ReceivedCalls().Count(static call =>
        {
            if (!string.Equals(call.GetMethodInfo().Name, nameof(ILogger.Log), StringComparison.Ordinal))
            {
                return false;
            }

            object?[] arguments = call.GetArguments();
            return arguments[0] is LogLevel.Debug
                && arguments[1] is EventId
                {
                    Id: 6070,
                    Name: "ScopeReadinessStorageReadyDispatched",
                };
        }).ShouldBe(1);
    }

    [Fact]
    public async Task EvaluateAsync_FirstObservedReadyScope_DoesNotDispatchStorageReady() {
        // Story 3-6 D1 (Review) — the gate only dispatches when an empty-to-ready transition has
        // been observed. A circuit that starts already-authenticated (no prerender-empty window)
        // already completed hydrate successfully via HandleAppInitialized, so re-dispatch is not
        // required. The ScopeFlipObserverEffect observes AppInitializedAction to seed the empty
        // observation when prerender scope is empty (D1 review-finding patch).
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        IUserContextAccessor accessor = MakeAccessor("acme", "alice");
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task EvaluateAsync_NoOpWhenScopeStillEmpty() {
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        IUserContextAccessor accessor = MakeAccessor(null, "alice");
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task EvaluateAsync_NoOpWhenAlreadyReady() {
        IState<FrontComposerNavigationState> state = FakeState(BaseState(storageReady: true));
        IUserContextAccessor accessor = MakeAccessor("acme", "alice");
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task EvaluateAsync_ConcurrentHandlersDispatchStorageReadyExactlyOnce() {
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        string? tenant = null;
        string? user = "alice";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        tenant = "acme";

        CancellationToken ct = Xunit.TestContext.Current.CancellationToken;
        Task[] concurrent = Enumerable.Range(0, 8)
            .Select(_ => gate.EvaluateAsync(dispatcher, ct))
            .ToArray();
        await Task.WhenAll(concurrent);

        dispatcher.Received(1).Dispatch(Arg.Any<StorageReadyAction>());
    }

    [Fact]
    public async Task EvaluateAsync_LoggedCorrelationPseudonym_PreservesDispatchedIdentifier() {
        const string CorrelationId = "  correlation-α  ";
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        string? tenant = null;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns("alice");
        IUlidFactory ulidFactory = Substitute.For<IUlidFactory>();
        ulidFactory.NewUlid().Returns(CorrelationId);
        CapturingLogger<ScopeReadinessGate> logger = new();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, ulidFactory, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        tenant = "acme";
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.Received(1).Dispatch(Arg.Is<StorageReadyAction>(static action =>
            action.CorrelationId == CorrelationId));
        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.State["CorrelationId"].ShouldBe("sha256:d136298b82b4a556");
        entry.Message.ShouldNotContain("correlation-α");
    }

    [Fact]
    public async Task EvaluateAsync_EmptyTenantWhitespace_NoOp() {
        IState<FrontComposerNavigationState> state = FakeState(BaseState());
        IUserContextAccessor accessor = MakeAccessor("   ", "alice");
        ILogger<ScopeReadinessGate> logger = EnabledLoggerSubstitute.Create<ScopeReadinessGate>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        var gate = new ScopeReadinessGate(state, accessor, null, logger);

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task ScopeChange_RearmsStorageReadyForNextTenant() {
        FrontComposerNavigationState current = BaseState();
        IState<FrontComposerNavigationState> state = Substitute.For<IState<FrontComposerNavigationState>>();
        state.Value.Returns(_ => current);
        string? tenant = null;
        string? user = "user-a";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        ScopeReadinessGate gate = new(state, accessor, null, EnabledLoggerSubstitute.Create<ScopeReadinessGate>());

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        tenant = "tenant-a";
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        dispatcher.Received(1).Dispatch(Arg.Any<StorageReadyAction>());
        current = current with { StorageReady = true, HydrationState = HydrationState.Hydrated };

        tenant = "tenant-b";
        user = "user-b";
        current = NavigationReducers.ReduceScopeChanged(current, new ScopeChangedAction());
        gate.ResetForScopeChange();
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.Received(2).Dispatch(Arg.Any<StorageReadyAction>());
        current.StorageReady.ShouldBeFalse();
        current.HydrationState.ShouldBe(HydrationState.Idle);
    }

    [Fact]
    public async Task ScopeChange_QueuedBehindConcurrentDispatch_ObserverRearmsAfterReducer() {
        FrontComposerNavigationState current = BaseState(storageReady: true) with { HydrationState = HydrationState.Hydrated };
        IState<FrontComposerNavigationState> state = Substitute.For<IState<FrontComposerNavigationState>>();
        state.Value.Returns(_ => current);
        IUserContextAccessor accessor = MakeAccessor("tenant-b", "user-b");
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        ScopeReadinessGate gate = new(state, accessor, null, EnabledLoggerSubstitute.Create<ScopeReadinessGate>());
        ScopeFlipObserverEffect observer = new(gate);

        // Fluxor only enqueued ScopeChangedAction, so the boundary's evaluation still sees A's ready flag.
        gate.ResetForScopeChange();
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);

        current = NavigationReducers.ReduceScopeChanged(current, new ScopeChangedAction());
        await observer.HandleScopeChanged(new ScopeChangedAction(), dispatcher);

        dispatcher.Received(1).Dispatch(Arg.Any<StorageReadyAction>());
    }

    [Fact]
    public async Task EvaluateAsync_NonblankMalformedTenant_DoesNotDispatch() {
        string? tenant = null;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns("user-a");
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        ScopeReadinessGate gate = new(FakeState(BaseState()), accessor, null,
            EnabledLoggerSubstitute.Create<ScopeReadinessGate>());

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);
        tenant = "tenant:malformed";
        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Fact]
    public async Task EvaluateAsync_ProductionRegistrationRejectsRawScope_WhenValidatorRejects() {
        IValidatedPendingScope canonical = Substitute.For<IValidatedPendingScope>();
        canonical.Current().Returns(((string TenantId, string UserId)?)null);
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        services.Single(static descriptor => descriptor.ServiceType == typeof(IValidatedPendingScope))
            .ImplementationType.ShouldBe(typeof(ValidatedPendingScope));
        services.Replace(ServiceDescriptor.Scoped<IValidatedPendingScope>(_ => canonical));
        services.Replace(ServiceDescriptor.Scoped<IUserContextAccessor>(_ => MakeAccessor("tenant-a", "user-a")));
        _ = services.AddScoped<IState<FrontComposerNavigationState>>(_ => FakeState(BaseState()));
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        IScopeReadinessGate gate = scope.ServiceProvider.GetRequiredService<IScopeReadinessGate>();

        await gate.EvaluateAsync(dispatcher, Xunit.TestContext.Current.CancellationToken);

        _ = canonical.Received(1).Current();
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    private static readonly Dictionary<Type, Func<object>> ObservedActionFactories = new() {
        [typeof(BoundedContextChangedAction)] = static () => new BoundedContextChangedAction("counter"),
        [typeof(SidebarToggledAction)] = static () => new SidebarToggledAction("corr-1"),
        [typeof(NavGroupToggledAction)] = static () => new NavGroupToggledAction("corr-1", "counter", true),
        [typeof(ThemeChangedAction)] = static () => new ThemeChangedAction("corr-1", ThemeValue.Dark),
        [typeof(DensityChangedAction)] = static () => new DensityChangedAction("corr-1", DensityLevel.Compact),
        [typeof(PaletteOpenedAction)] = static () => new PaletteOpenedAction("corr-1"),
        [typeof(PaletteClosedAction)] = static () => new PaletteClosedAction("corr-1"),
        [typeof(CapabilityVisitedAction)] = static () => new CapabilityVisitedAction("bc:Counter"),
        [typeof(AppInitializedAction)] = static () => new AppInitializedAction("corr-1"),
        [typeof(ScopeChangedAction)] = static () => new ScopeChangedAction(),
    };

    public static TheoryData<string> ObservedActionCases() {
        TheoryData<string> data = [];
        foreach (Type actionType in ObservedActionFactories.Keys.OrderBy(static t => t.Name, StringComparer.Ordinal)) {
            data.Add(actionType.Name);
        }

        return data;
    }

    private static object CreateObservedAction(string actionTypeName)
        => ObservedActionFactories.Single(kvp => string.Equals(kvp.Key.Name, actionTypeName, StringComparison.Ordinal)).Value();

    [Fact]
    public void ScopeFlipObserverEffect_DeclaredObservedActionTypes_MatchVerifiedAllowlist() {
        Type[] declaredActionTypes = typeof(ScopeFlipObserverEffect)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(static m => m.GetCustomAttribute<EffectMethodAttribute>() is not null)
            .Select(static m => m.GetParameters()[0].ParameterType)
            .OrderBy(static t => t.FullName, StringComparer.Ordinal)
            .ToArray();

        Type[] verifiedActionTypes = ObservedActionFactories.Keys
            .OrderBy(static t => t.FullName, StringComparer.Ordinal)
            .ToArray();

        declaredActionTypes.ShouldBe(verifiedActionTypes);
    }

    [Theory]
    [MemberData(nameof(ObservedActionCases))]
    public async Task ScopeFlipObserverEffect_DispatchesStorageReadyOnEachObservedActionType(string actionTypeName) {
        string? tenant = null;
        string? user = "alice";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);

        ServiceCollection services = new();
        _ = services.AddLogging();
        _ = services.AddFluxor(o => o.ScanTypes(
            typeof(FrontComposerNavigationFeature),
            typeof(NavigationReducers),
            typeof(ScopeFlipObserverEffect)));
        _ = services.AddScoped(_ => accessor);
        _ = services.AddScoped<IUlidFactory>(_ => new Hexalith.FrontComposer.Shell.Services.Lifecycle.UlidFactory());
        _ = services.AddScoped<IScopeReadinessGate, ScopeReadinessGate>();
        _ = services.AddScoped<ScopeFlipObserverEffect>();

        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        IStore store = scope.ServiceProvider.GetRequiredService<IStore>();
        await store.InitializeAsync();
        IDispatcher dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        IActionSubscriber subscriber = scope.ServiceProvider.GetRequiredService<IActionSubscriber>();
        IState<FrontComposerNavigationState> navState = scope.ServiceProvider.GetRequiredService<IState<FrontComposerNavigationState>>();

        int storageReadyCount = 0;
        object subscriptionTag = new();
        subscriber.SubscribeToAction<StorageReadyAction>(subscriptionTag, _ => Interlocked.Increment(ref storageReadyCount));

        // Seed empty-scope observation during prerender; no StorageReadyAction may fire yet.
        dispatcher.Dispatch(new AppInitializedAction("boot"));
        Volatile.Read(ref storageReadyCount).ShouldBe(0);
        navState.Value.StorageReady.ShouldBeFalse();

        // Scope transitions empty -> ready; dispatching the observed action must trigger StorageReadyAction once.
        tenant = "acme";
        object observedAction = CreateObservedAction(actionTypeName);
        dispatcher.Dispatch(observedAction);

        Volatile.Read(ref storageReadyCount).ShouldBe(1);
        navState.Value.StorageReady.ShouldBeTrue();

        // Repeated dispatch of the same observed action must remain exactly-once.
        dispatcher.Dispatch(observedAction);
        Volatile.Read(ref storageReadyCount).ShouldBe(1);
        subscriber.UnsubscribeFromAllActions(subscriptionTag);
    }

    [Fact]
    public async Task ScopeFlipObserverEffect_NonObservedActionType_DoesNotTriggerGate() {
        Type[] nonObservedTypes = [
            typeof(ViewportTierChangedAction),
            typeof(SidebarExpandedAction),
            typeof(PaletteSelectionMovedAction),
            typeof(LastActiveRouteChangedAction),
        ];

        HashSet<Type> declaredActionTypes = typeof(ScopeFlipObserverEffect)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(static m => m.GetCustomAttribute<EffectMethodAttribute>() is not null)
            .Select(static m => m.GetParameters()[0].ParameterType)
            .ToHashSet();

        foreach (Type nonObservedType in nonObservedTypes) {
            declaredActionTypes.ShouldNotContain(nonObservedType);
        }

        // Verify via a live Fluxor store with a substituted gate that non-observed dispatches never invoke EvaluateAsync.
        IScopeReadinessGate gateSubstitute = Substitute.For<IScopeReadinessGate>();
        gateSubstitute.EvaluateAsync(Arg.Any<IDispatcher>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        ServiceCollection mockServices = new();
        _ = mockServices.AddLogging();
        _ = mockServices.AddFluxor(o => o.ScanTypes(
            typeof(FrontComposerNavigationFeature),
            typeof(NavigationReducers),
            typeof(ScopeFlipObserverEffect)));
        _ = mockServices.AddScoped(_ => gateSubstitute);
        _ = mockServices.AddScoped<ScopeFlipObserverEffect>();

        await using (ServiceProvider mockProvider = mockServices.BuildServiceProvider())
        await using (AsyncServiceScope mockScope = mockProvider.CreateAsyncScope()) {
            IStore mockStore = mockScope.ServiceProvider.GetRequiredService<IStore>();
            await mockStore.InitializeAsync();
            IDispatcher mockDispatcher = mockScope.ServiceProvider.GetRequiredService<IDispatcher>();

            mockDispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.Tablet));
            mockDispatcher.Dispatch(new SidebarExpandedAction("corr-1"));
            mockDispatcher.Dispatch(new PaletteSelectionMovedAction(1));
            mockDispatcher.Dispatch(new LastActiveRouteChangedAction("corr-2", "/orders"));

            await gateSubstitute.DidNotReceiveWithAnyArgs().EvaluateAsync(default!, Arg.Any<CancellationToken>());
        }

        // Verify end-to-end with the real ScopeReadinessGate armed for an empty -> ready flip.
        string? tenant = null;
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns("alice");

        ServiceCollection liveServices = new();
        _ = liveServices.AddLogging();
        _ = liveServices.AddFluxor(o => o.ScanTypes(
            typeof(FrontComposerNavigationFeature),
            typeof(NavigationReducers),
            typeof(ScopeFlipObserverEffect)));
        _ = liveServices.AddScoped(_ => accessor);
        _ = liveServices.AddScoped<IUlidFactory>(_ => new Hexalith.FrontComposer.Shell.Services.Lifecycle.UlidFactory());
        _ = liveServices.AddScoped<IScopeReadinessGate, ScopeReadinessGate>();
        _ = liveServices.AddScoped<ScopeFlipObserverEffect>();

        await using ServiceProvider liveProvider = liveServices.BuildServiceProvider();
        await using AsyncServiceScope liveScope = liveProvider.CreateAsyncScope();
        IStore liveStore = liveScope.ServiceProvider.GetRequiredService<IStore>();
        await liveStore.InitializeAsync();
        IDispatcher liveDispatcher = liveScope.ServiceProvider.GetRequiredService<IDispatcher>();
        IActionSubscriber subscriber = liveScope.ServiceProvider.GetRequiredService<IActionSubscriber>();
        IState<FrontComposerNavigationState> navState = liveScope.ServiceProvider.GetRequiredService<IState<FrontComposerNavigationState>>();

        int storageReadyCount = 0;
        object subscriptionTag = new();
        subscriber.SubscribeToAction<StorageReadyAction>(subscriptionTag, _ => Interlocked.Increment(ref storageReadyCount));

        liveDispatcher.Dispatch(new AppInitializedAction("boot"));
        tenant = "acme";

        liveDispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.Tablet));
        liveDispatcher.Dispatch(new SidebarExpandedAction("corr-1"));
        liveDispatcher.Dispatch(new PaletteSelectionMovedAction(1));
        liveDispatcher.Dispatch(new LastActiveRouteChangedAction("corr-2", "/orders"));

        Volatile.Read(ref storageReadyCount).ShouldBe(0);
        navState.Value.StorageReady.ShouldBeFalse();

        // Confirm the gate was live and armed by dispatching a single observed action immediately afterward.
        liveDispatcher.Dispatch(new SidebarToggledAction("corr-3"));
        Volatile.Read(ref storageReadyCount).ShouldBe(1);
        navState.Value.StorageReady.ShouldBeTrue();
        subscriber.UnsubscribeFromAllActions(subscriptionTag);
    }
}
