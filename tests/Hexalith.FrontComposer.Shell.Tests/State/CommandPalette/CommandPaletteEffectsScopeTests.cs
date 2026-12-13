// Story 3-4 Task 10.5 (D10 — fail-closed scope guard).
#pragma warning disable CA2007
#pragma warning disable xUnit1051
using System.Collections.Immutable;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Shortcuts;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.Shortcuts;
using Hexalith.FrontComposer.Shell.State;
using Hexalith.FrontComposer.Shell.State.CommandPalette;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.CommandPalette;

public class CommandPaletteEffectsScopeTests {
    [Theory]
    [InlineData(null, "user")]
    [InlineData("", "user")]
    [InlineData("   ", "user")]
    [InlineData("tenant", null)]
    [InlineData("tenant", "")]
    [InlineData("tenant", "   ")]
    public async Task HandleRecentRouteVisited_FailClosed_OnMissingScope(string? tenant, string? user) {
        IStorageService storage = Substitute.For<IStorageService>();
        CommandPaletteEffects sut = Build(tenant, user, storage, out IDispatcher dispatcher);

        await sut.HandleRecentRouteVisited(new RecentRouteVisitedAction("/x"), dispatcher);

        await storage.DidNotReceiveWithAnyArgs().SetAsync<PaletteRecentRoute[]>(default!, default!);
    }

    [Fact]
    public async Task HandleRecentRouteVisited_PersistsWhenScopeIsValid() {
        IStorageService storage = Substitute.For<IStorageService>();
        CommandPaletteEffects sut = Build("tenant-a", "user-1", storage, out IDispatcher dispatcher);

        await sut.HandleRecentRouteVisited(new RecentRouteVisitedAction("/x"), dispatcher);

        await storage.Received().SetAsync(
            "tenant-a:user-1:palette-recent:v2",
            ArgEx.Is<PaletteRecentRoute[]>(routes => routes.Length == 1 && routes[0].Url == "/x"));
    }

    [Fact]
    public async Task HandleAppInitialized_HeldStorageFailureAfterScopeSwitch_DoesNotCompleteOldHydration() {
        string? tenant = "tenant-a";
        string? user = "user-a";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);
        TaskCompletionSource<string[]?> held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IStorageService storage = Substitute.For<IStorageService>();
        _ = storage.GetAsync<PaletteRecentRoute[]>(Arg.Any<string>()).Returns((PaletteRecentRoute[]?)null);
        _ = storage.GetAsync<string[]>(Arg.Any<string>()).Returns(held.Task);
        CommandPaletteEffects sut = Build(accessor, storage, out IDispatcher dispatcher);

        Task pending = sut.HandleAppInitialized(new AppInitializedAction("c1"), dispatcher);
        tenant = "tenant-b";
        user = "user-b";
        held.SetException(new IOException("old read failed"));
        await pending;

        dispatcher.Received(1).Dispatch(Arg.Any<PaletteHydratingAction>());
        dispatcher.DidNotReceive().Dispatch(Arg.Any<PaletteHydratedCompletedAction>());
    }

    [Fact]
    public async Task HandleStorageReady_WhenIdle_ReHydratesRecentRoutesAfterPrerenderEmptyScope() {
        string? tenant = null;
        string? user = "user-1";
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(_ => tenant);
        accessor.UserId.Returns(_ => user);

        InMemoryStorageService storage = new();
        string key = StorageKeys.BuildKey("tenant-a", "user-1", "palette-recent", "v2");
        await storage.SetAsync<PaletteRecentRoute?[]>(
            key,
            [
                new PaletteRecentRoute("/orders/active", "Active Orders"),
                new PaletteRecentRoute("/inventory/items", "Items"),
            ]);

        using CommandPaletteEffects sut = Build(
            accessor,
            storage,
            out IDispatcher dispatcher,
            hydrationState: HydrationState.Idle,
            scopeGeneration: 3);

        // Prerender boot with empty tenant fails closed and leaves HydrationState == Idle.
        await sut.HandleAppInitialized(new AppInitializedAction("corr-init"), dispatcher);
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);

        // Post-auth scope flip triggers HandleStorageReady and hydrates the stored recent routes.
        tenant = "tenant-a";
        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        dispatcher.Received(1).Dispatch(ArgEx.Is<PaletteHydratingAction>(a => a.OriginScopeGeneration == 3));
        dispatcher.Received(1).Dispatch(ArgEx.Is<PaletteHydratedAction>(a =>
            a.OriginScopeGeneration == 3
            && a.RecentRouteUrls.SequenceEqual(["/orders/active", "/inventory/items"])
            && a.RecentRouteLabels["/orders/active"] == "Active Orders"
            && a.RecentRouteLabels["/inventory/items"] == "Items"));
        dispatcher.Received(1).Dispatch(ArgEx.Is<PaletteHydratedCompletedAction>(a => a.OriginScopeGeneration == 3));
    }

    [Theory]
    [InlineData(HydrationState.Hydrating)]
    [InlineData(HydrationState.Hydrated)]
    public async Task HandleStorageReady_WhenAlreadyHydratingOrHydrated_NoOps(HydrationState hydrationState) {
        IStorageService storage = Substitute.For<IStorageService>();
        using CommandPaletteEffects sut = Build(
            "tenant-a",
            "user-1",
            storage,
            out IDispatcher dispatcher,
            hydrationState: hydrationState);

        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        await storage.DidNotReceiveWithAnyArgs().GetAsync<PaletteRecentRoute?[]>(default!, Arg.Any<CancellationToken>());
        await storage.DidNotReceiveWithAnyArgs().GetAsync<string[]>(default!, Arg.Any<CancellationToken>());
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    [Theory]
    [InlineData(null, "user-1")]
    [InlineData("tenant-a", "   ")]
    [InlineData("tenant:bad", "user-1")]
    public async Task HandleStorageReady_WhenScopeUnavailable_FailsClosedWithoutStorageOrDispatch(string? tenant, string? user) {
        IStorageService storage = Substitute.For<IStorageService>();
        using CommandPaletteEffects sut = Build(
            tenant,
            user,
            storage,
            out IDispatcher dispatcher,
            hydrationState: HydrationState.Idle);

        await sut.HandleStorageReady(new StorageReadyAction("corr-ready"), dispatcher);

        await storage.DidNotReceiveWithAnyArgs().GetAsync<PaletteRecentRoute?[]>(default!, Arg.Any<CancellationToken>());
        await storage.DidNotReceiveWithAnyArgs().GetAsync<string[]>(default!, Arg.Any<CancellationToken>());
        dispatcher.DidNotReceiveWithAnyArgs().Dispatch(default!);
    }

    private static CommandPaletteEffects Build(
        string? tenant,
        string? user,
        IStorageService storage,
        out IDispatcher dispatcher,
        HydrationState hydrationState = HydrationState.Idle,
        long scopeGeneration = 0) {
        IUserContextAccessor accessor = Substitute.For<IUserContextAccessor>();
        accessor.TenantId.Returns(tenant);
        accessor.UserId.Returns(user);
        return Build(accessor, storage, out dispatcher, hydrationState, scopeGeneration);
    }

    private static CommandPaletteEffects Build(
        IUserContextAccessor accessor,
        IStorageService storage,
        out IDispatcher dispatcher,
        HydrationState hydrationState = HydrationState.Idle,
        long scopeGeneration = 0) {
        dispatcher = Substitute.For<IDispatcher>();
        IServiceCollection services = new ServiceCollection();
        services.AddLogging();
        FakeTimeProvider time = new();
        services.AddSingleton<TimeProvider>(time);

        services.AddSingleton(accessor);
        services.AddSingleton(storage);

        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns([]);
        services.AddSingleton(registry);

        services.AddSingleton<IShortcutService>(_ => new ShortcutService(time, EnabledLoggerSubstitute.Create<ShortcutService>()));
        IUlidFactory ulids = Substitute.For<IUlidFactory>();
        ulids.NewUlid().Returns(_ => Guid.NewGuid().ToString("N"));
        services.AddSingleton(ulids);

        IServiceProvider sp = services.BuildServiceProvider();

        IState<FrontComposerCommandPaletteState> paletteState = Substitute.For<IState<FrontComposerCommandPaletteState>>();
        paletteState.Value.Returns(new FrontComposerCommandPaletteState(
            IsOpen: true,
            Query: string.Empty,
            Results: ImmutableArray<PaletteResult>.Empty,
            RecentRouteUrls: ["/x"],
            SelectedIndex: 0,
            LoadState: PaletteLoadState.Idle,
            HydrationState: hydrationState) {
            ScopeGeneration = scopeGeneration,
        });

        IState<FrontComposerNavigationState> navState = Substitute.For<IState<FrontComposerNavigationState>>();
        navState.Value.Returns(new FrontComposerNavigationState(
            SidebarCollapsed: false,
            CollapsedGroups: ImmutableDictionary<string, bool>.Empty.WithComparers(StringComparer.Ordinal),
            CurrentViewport: ViewportTier.Desktop,
            CurrentBoundedContext: null));

        return new CommandPaletteEffects(navState, paletteState, EnabledLoggerSubstitute.Create<CommandPaletteEffects>(), sp);
    }
}
