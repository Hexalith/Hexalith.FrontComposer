using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;

using Bunit;

using Counter.Domain;
using Counter.Web;
using Counter.Web.Components.Replacements;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.Announcements;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

public sealed class GeneratedProjectionAnnouncementTests : GeneratedComponentTestBase {
    [Fact]
    public async Task GeneratedGridSlowNoticeUsesDisplayedPageAtThreshold()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            [new CounterProjection { Id = "visible-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        TaskCompletionSource<object> offscreen = new();
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            PendingCompletionsByKey = state.PendingCompletionsByKey.SetItem((ViewKey, 0), offscreen),
            PendingStartedAtByKey = state.PendingStartedAtByKey.SetItem((ViewKey, 0), time.GetUtcNow()),
        }));

        time.Advance(TimeSpan.FromMilliseconds(1000));
        state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        TaskCompletionSource<object> displayed = new();
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            PendingCompletionsByKey = state.PendingCompletionsByKey.SetItem((ViewKey, 500), displayed),
            PendingStartedAtByKey = state.PendingStartedAtByKey.SetItem((ViewKey, 500), time.GetUtcNow()),
        }));
        await cut.InvokeAsync(() => {
            cut.Instance.HandleScrollAsync(ViewKey, 500d * 44d);
            cut.Render();
        });
        cut.FindComponent<Hexalith.FrontComposer.Shell.Components.DataGrid.FcSlowQueryNotice>()
            .Instance.VisiblePageSkip.ShouldBe(500);

        time.Advance(TimeSpan.FromMilliseconds(1999));
        cut.FindAll("[data-testid='fc-slow-query-notice']").ShouldBeEmpty();
        time.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='fc-slow-query-notice']").Count.ShouldBe(1));
        cut.Find(StatusSelector).TextContent.ShouldBe("This is taking longer than expected.");
    }

    [Fact]
    public async Task ThrowingScopeAccessorBlocksGeneratedPageAndRetryUntilCurrentScopeRecovers()
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = "current-row", Count = 2 }], 1, "etag")));
        Services.Replace(ServiceDescriptor.Singleton(loader));
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
            .ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("seed", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "private-old-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items!.Single().Id.ShouldBe("private-old-row");
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.ThrowForOperationKind = "*";
        cut.Render();
        cut.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        cut.Markup.ShouldNotContain("private-old-row");

        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        List<LoadPageAction> pageActions = [];
        List<CounterProjectionLoadRequestedAction> retries = [];
        actions.SubscribeToAction<LoadPageAction>(owner, pageActions.Add);
        actions.SubscribeToAction<CounterProjectionLoadRequestedAction>(owner, retries.Add);
        try
        {
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> blocked = default;
            await cut.InvokeAsync(() => blocked = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
            (await blocked.ConfigureAwait(true)).Items.ShouldBeEmpty();
            await cut.InvokeAsync(() => (Task)typeof(CounterProjectionView)
                .GetMethod("RetryProjectionAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(cut.Instance, null)!);
            pageActions.ShouldBeEmpty();
            retries.ShouldBeEmpty();
            await loader.DidNotReceiveWithAnyArgs().LoadPageAsync(default!, default, default, default!, default, default,
                default, Xunit.TestContext.Current.CancellationToken);

            scope.ThrowForOperationKind = null;
            cut.Render();
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> recovered = default;
            await cut.InvokeAsync(() => recovered = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
            (await recovered.ConfigureAwait(true)).Items.Single().Id.ShouldBe("current-row");
            pageActions.Count.ShouldBe(1);
            pageActions[0].OriginTenantId.ShouldBe("test-tenant");
            pageActions[0].OriginUserId.ShouldBe("test-user");
        }
        finally
        {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    [Fact]
    public async Task FailedNewUserAtPriorPageGenerationCannotRevealCachedRows()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("old-user", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("old-user", [new CounterProjection { Id = "private-old-entry" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.Markup.ShouldContain("private-old-entry");
        long priorGeneration = Services.GetRequiredService<IState<LoadedPageState>>().Value.ScopeGeneration;

        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.UserId = "user-b";
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("new-user", "safe failure")
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b" }));
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        second.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        second.Markup.ShouldNotContain("private-old-entry");
        Services.GetRequiredService<IState<LoadedPageState>>().Value.ScopeGeneration.ShouldBe(priorGeneration);

        await second.InvokeAsync(() => dispatcher.Dispatch(new ScopeChangedAction()));
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        pages.RestoreState(LoadedPageReducers.ReduceScopeChanged(Services.GetRequiredService<IState<LoadedPageState>>().Value,
            new ScopeChangedAction()));
        Services.GetRequiredService<IState<LoadedPageState>>().Value.ScopeGeneration.ShouldBeGreaterThan(priorGeneration);
        long currentGeneration = Services.GetRequiredService<IState<CounterProjectionState>>().Value.ScopeGeneration;
        await second.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("current-user", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        await second.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("current-user", [new CounterProjection { Id = "current-b-entry" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        second.WaitForAssertion(() => second.Markup.ShouldContain("current-b-entry"));
        second.Markup.ShouldNotContain("private-old-entry");
    }

    [Fact]
    public async Task UnstampedResultBeforeFirstMountCannotBeAssignedToNewUser()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("unprovable-a", [new CounterProjection { Id = "private-a" }]));
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.UserId = "user-b";

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        cut.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        cut.Markup.ShouldNotContain("private-a");
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();

        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("current-b", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("current-b", [new CounterProjection { Id = "current-b" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b" }));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("current-b"));
        cut.Markup.ShouldNotContain("private-a");
        time.Advance(TimeSpan.FromMilliseconds(250));
        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldNotBeEmpty());
        cut.FindAll("[role='status'][aria-live='polite']").Count.ShouldBe(1);
    }

    [Fact]
    public async Task CachedProjectionWithoutRenderContextKeepsProducerUserUntilCurrentResult()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("a", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("a", [new CounterProjection { Id = "private-old-entry" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.Markup.ShouldContain("private-old-entry");

        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.UserId = "user-b";
        first.Render();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        first.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        second.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        first.Markup.ShouldNotContain("private-old-entry");
        second.Markup.ShouldNotContain("private-old-entry");
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();

        await second.InvokeAsync(() => dispatcher.Dispatch(new ScopeChangedAction()));
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        pages.RestoreState(LoadedPageReducers.ReduceScopeChanged(Services.GetRequiredService<IState<LoadedPageState>>().Value,
            new ScopeChangedAction()));
        long currentGeneration = Services.GetRequiredService<IState<CounterProjectionState>>().Value.ScopeGeneration;
        await second.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("b", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        await second.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("b", [new CounterProjection { Id = "current-new-entry" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        LoadedPageState pageState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        pageState.ScopeGeneration.ShouldBeGreaterThan(0);
        Hexalith.FrontComposer.Shell.Services.ProjectionStateScopeOwnership.For(dispatcher)
            .IsCurrent("projection:" + ViewKey, "test-tenant", "user-b", scope.TryGetContext().Context.ShouldNotBeNull(), pageState.ScopeGeneration)
            .ShouldBeTrue();
        second.WaitForAssertion(() => second.Markup.ShouldContain("current-new-entry"));
        second.Markup.ShouldNotContain("private-old-entry");
        time.Advance(TimeSpan.FromMilliseconds(250));
        (first.FindAll("[role='status'][aria-live='polite']").Count
            + second.FindAll("[role='status'][aria-live='polite']").Count).ShouldBe(1);
    }

    [Fact]
    public async Task SameTenantUserChangeWithdrawsGeneratedProjectionSpeechBeforeReducerReset()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        RenderContext userA = new("test-tenant", "test-user", FcRenderMode.Server, DensityLevel.Comfortable, false);
        IRenderedComponent<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>> hostA =
            Render<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>>(parameters => parameters
                .Add(component => component.Value, userA)
                .AddChildContent<CounterProjectionView>());
        IRenderedComponent<CounterProjectionView> cutA = hostA.FindComponent<CounterProjectionView>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable subscription = announcements.Subscribe("projection:" + ViewKey, message => {
            if (message.Length > 0) { spoken.Add(message); }
        });
        await cutA.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("user-a", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.UserId = "user-b";
        await cutA.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("user-a", "backend secret") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cutA.Render();
        cutA.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        time.Advance(TimeSpan.FromMilliseconds(250));
        spoken.ShouldBeEmpty();

        RenderContext userB = userA with { UserId = "user-b" };
        IRenderedComponent<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>> hostB =
            Render<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>>(parameters => parameters
                .Add(component => component.Value, userB)
                .AddChildContent<CounterProjectionView>());
        IRenderedComponent<CounterProjectionView> cutB = hostB.FindComponent<CounterProjectionView>();
        await cutB.InvokeAsync(() => dispatcher.Dispatch(new ScopeChangedAction()));
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        pages.RestoreState(LoadedPageReducers.ReduceScopeChanged(Services.GetRequiredService<IState<LoadedPageState>>().Value,
            new ScopeChangedAction()));
        long currentGeneration = Services.GetRequiredService<IState<CounterProjectionState>>().Value.ScopeGeneration;
        await cutB.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("user-b", true) { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        await cutB.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("user-b", []) { ScopeTenantId = "test-tenant", ScopeUserId = "user-b", OriginScopeGeneration = currentGeneration }));
        Services.GetRequiredService<IState<LoadedPageState>>().Value.ScopeGeneration.ShouldBeGreaterThan(0);
        cutB.WaitForAssertion(() => cutB.Find(StatusSelector).TextContent.ShouldBe("No counters available."));
        spoken.Count(message => message == "No counters available.").ShouldBe(1);
        cutA.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();
    }

    [Fact]
    public async Task GeneratedLoadingUsesOneStatusWhileSkeletonRemainsAccessibleThroughFailure()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("loading-status", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.WaitForAssertion(() => {
            (first.FindAll("[role='status']").Count + second.FindAll("[role='status']").Count).ShouldBe(1);
            first.Find("[role='group'][aria-busy='true'][aria-label='Loading counters']").ShouldNotBeNull();
            second.Find("[role='group'][aria-busy='true'][aria-label='Loading counters']").ShouldNotBeNull();
        });

        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("loading-status", "This section is being updated") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.WaitForAssertion(() => {
            (first.FindAll("[role='status']").Count + second.FindAll("[role='status']").Count).ShouldBe(1);
            first.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull();
        });
    }

    [Fact]
    public async Task GeneratedGridReplacesDelimiterBearingFilterLaneWithActualCurrentMap()
    {
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        List<ProjectionFallbackLane> registered = [];
        scheduler.RegisterReplacingLane(Arg.Any<ProjectionFallbackLane>()).Returns(call =>
        {
            registered.Add((ProjectionFallbackLane)call[0]!);
            return Substitute.For<IDisposable>();
        });
        Services.Replace(ServiceDescriptor.Scoped<IProjectionFallbackRefreshScheduler>(_ => scheduler));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IImmutableDictionary<string, string> firstFilters = ImmutableDictionary<string, string>.Empty.Add("A", "B\u001fC\u001eD");
        IImmutableDictionary<string, string> secondFilters = ImmutableDictionary<string, string>.Empty.Add("A", "B").Add("C", "D");
        GridViewSnapshot first = new(0, firstFilters, null, false, null, null, DateTimeOffset.UtcNow);
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(current with { ViewStates = current.ViewStates.SetItem(ViewKey, first) });
        RenderContext context = new("test-tenant", "test-user", FcRenderMode.Server, DensityLevel.Comfortable, false);
        IRenderedComponent<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>> host =
            Render<Microsoft.AspNetCore.Components.CascadingValue<RenderContext>>(parameters => parameters
                .Add(component => component.Value, context)
                .Add(component => component.IsFixed, true)
                .AddChildContent<CounterProjectionView>());
        IRenderedComponent<CounterProjectionView> cut = host.FindComponent<CounterProjectionView>();
        cut.WaitForAssertion(() => registered.Last().Filters.ShouldBe(firstFilters));
        GridViewSnapshot second = new(0, secondFilters, null, false, null, null, DateTimeOffset.UtcNow);
        await cut.InvokeAsync(() =>
        {
            DataGridNavigationState state = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(state with { ViewStates = state.ViewStates.SetItem(ViewKey, second) });
        });
        cut.WaitForAssertion(() =>
        {
            registered.Count.ShouldBeGreaterThanOrEqualTo(2);
            registered.Last().Filters.ShouldBe(secondFilters);
        });
    }

    [Fact]
    public async Task GeneratedGridRebindsFallbackLaneToCurrentUserAndPageScope()
    {
        IProjectionFallbackRefreshScheduler scheduler = Substitute.For<IProjectionFallbackRefreshScheduler>();
        List<ProjectionFallbackLane> lanes = [];
        List<IDisposable> registrations = [];
        scheduler.RegisterReplacingLane(Arg.Any<ProjectionFallbackLane>()).Returns(call => {
            lanes.Add((ProjectionFallbackLane)call[0]!);
            IDisposable registration = Substitute.For<IDisposable>();
            registrations.Add(registration);
            return registration;
        });
        Services.Replace(ServiceDescriptor.Scoped<IProjectionFallbackRefreshScheduler>(_ => scheduler));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        cut.WaitForAssertion(() => lanes.Last().UserId.ShouldBe("test-user"));
        lanes.Last().ScopeGeneration.ShouldBe(0);

        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
            Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
        scope.UserId = "user-b";
        cut.Render();
        registrations[0].Received(1).Dispose();
        cut.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked>().ShouldNotBeNull();

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new ScopeChangedAction()));
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        await cut.InvokeAsync(() => pages.RestoreState(LoadedPageReducers.ReduceScopeChanged(
            Services.GetRequiredService<IState<LoadedPageState>>().Value, new ScopeChangedAction())));
        cut.Render();
        cut.WaitForAssertion(() => {
            lanes.Last().TenantId.ShouldBe("test-tenant");
            lanes.Last().UserId.ShouldBe("user-b");
            lanes.Last().ScopeGeneration.ShouldBe(1);
        });
    }

    [Fact]
    public async Task GeneratedFreshnessMarkerSerializesOnlyBoundedCachedPageEvidence()
    {
        Services.Configure<Hexalith.FrontComposer.Shell.Options.FcShellOptions>(options => options.MaxCachedPages = 10);
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        CounterProjection row = new() { Id = "cached", Count = 1 };
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> pageState = Services.GetRequiredService<IState<LoadedPageState>>();
        LoadedPageReducers reducers = new(Services.GetRequiredService<IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>(),
            NullLogger<LoadedPageReducers>.Instance);
        for (int offset = 0; offset < 600; offset += 20)
        {
            LoadedPageState next = reducers.ReduceLoadPageSucceeded(pageState.Value,
                new LoadPageSucceededAction(ViewKey, offset, [row], 600, 1)
                { OriginScopeGeneration = pageState.Value.ScopeGeneration });
            await cut.InvokeAsync(() => pages.RestoreState(next));
            pageState.Value.SuccessfulReadSequenceByPage.Count.ShouldBeLessThanOrEqualTo(10);
            string marker = cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldNotBeNull();
            marker.Split('|').Length.ShouldBeLessThanOrEqualTo(11);
        }
    }

    [Fact]
    public async Task GeneratedFreshnessMarkerTracksDisplayedCachedPageDuringFailure()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "cached", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> state = Services.GetRequiredService<IState<LoadedPageState>>();
        await cut.InvokeAsync(() => pages.RestoreState(state.Value with {
            SuccessfulReadSequenceByPage = state.Value.SuccessfulReadSequenceByPage
                .SetItem((ViewKey, 0), 1).SetItem((ViewKey, 500), 1),
        }));
        cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldBe("pages:0|0:1|500:1");

        await cut.InvokeAsync(() => {
            cut.Instance.HandleScrollAsync(ViewKey, 500d * 44d);
            cut.Render();
        });
        cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldBe("pages:500|0:1|500:1");
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("failed", "This section is being updated") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => {
            cut.Instance.HandleScrollAsync(ViewKey, 0d);
            cut.Render();
        });
        cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldBe("pages:0|0:1|500:1");
    }

    [Fact]
    public async Task CoMountedGeneratedPageProvidersBothSettleFromSameCurrentRequest()
    {
        TaskCompletionSource<ProjectionPageResult> held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => held.Task);
        Services.Replace(ServiceDescriptor.Singleton(loader));
        Services.AddFluxor(options => options.ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        static ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> Start(IRenderedComponent<CounterProjectionView> cut)
            => (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)typeof(CounterProjectionView)
                .GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!;

        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> firstPage = default;
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> secondPage = default;
        await first.InvokeAsync(() => firstPage = Start(first));
        await second.InvokeAsync(() => secondPage = Start(second));
        firstPage.IsCompleted.ShouldBeFalse();
        secondPage.IsCompleted.ShouldBeFalse();
        CounterProjection row = new() { Id = "shared", Count = 1 };
        held.SetResult(new ProjectionPageResult([row], 1, "etag"));
        (await firstPage.ConfigureAwait(true)).Items.Single().Id.ShouldBe("shared");
        (await secondPage.ConfigureAwait(true)).Items.Single().Id.ShouldBe("shared");
    }

    [Fact]
    public async Task CoMountedGeneratedPageProviderSurvivesOtherOwnersFailedRead()
    {
        TaskCompletionSource<ProjectionPageResult> failedRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<ProjectionPageResult> successfulRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ =>
                Interlocked.Increment(ref calls) == 1 ? failedRead.Task : successfulRead.Task);
        Services.Replace(ServiceDescriptor.Singleton(loader));
        Services.AddFluxor(options => options.ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        static ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> Start(IRenderedComponent<CounterProjectionView> cut)
            => (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)typeof(CounterProjectionView)
                .GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!;

        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> firstPage = default;
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> secondPage = default;
        await first.InvokeAsync(() => firstPage = Start(first));
        await second.InvokeAsync(() => secondPage = Start(second));
        calls.ShouldBe(2);
        failedRead.SetException(new InvalidOperationException("sensitive transport detail"));
        (await Should.ThrowAsync<InvalidOperationException>(async () => await firstPage.ConfigureAwait(true)))
            .Message.ShouldBe("Data could not be loaded.");
        secondPage.IsCompleted.ShouldBeFalse();

        successfulRead.SetResult(new ProjectionPageResult([new CounterProjection { Id = "survivor", Count = 1 }], 1, "etag"));
        (await secondPage.ConfigureAwait(true)).Items.Single().Id.ShouldBe("survivor");
    }

    [Fact]
    public async Task DirectProjectionFailureClassifiesSensitiveStateErrorBeforeRendering()
    {
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "cached-row", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction(
            "direct-failure", "tenant-secret backend failure") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain("Data could not be loaded.");
            cut.Markup.ShouldNotContain("tenant-secret");
            cut.Find(StatusSelector).TextContent.ShouldBe("Data could not be loaded.");
        });
    }

    [Fact]
    public async Task SamePageResultNumberInNewScopeSpeaksThroughCurrentSingleStatus()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> coMounted = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> state = Services.GetRequiredService<IState<LoadedPageState>>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable subscription = announcements.Subscribe("projection:" + ViewKey, message => {
            if (message.Length > 0) { spoken.Add(message); }
        });
        string request = ProjectionRequestIdentity(cut);

        async Task PublishPageOneAsync()
        {
            LoadedPageState current = state.Value;
            await cut.InvokeAsync(() => pages.RestoreState(current with {
                ActiveRequestIdentityByView = current.ActiveRequestIdentityByView.SetItem(ViewKey, request),
                LastResultByKey = current.LastResultByKey.SetItem(ViewKey,
                    new LoadedPageResult(1, request, 0, Failed: false, OperatorInitiated: true)),
            })).ConfigureAwait(true);
        }

        await PublishPageOneAsync();
        cut.WaitForAssertion(() => spoken.Count.ShouldBe(1));
        LoadedPageState prior = state.Value;
        await cut.InvokeAsync(() => pages.RestoreState(new LoadedPageState { ScopeGeneration = prior.ScopeGeneration + 1 }));
        state.Value.PagesByKey.ShouldBeEmpty();
        await PublishPageOneAsync();
        cut.WaitForAssertion(() => {
            spoken.ShouldBe(["No counters available.", "No counters available."]);
            cut.FindAll(StatusSelector).Count.ShouldBe(1);
            coMounted.FindAll(StatusSelector).ShouldBeEmpty();
        });
    }

    [Theory]
    [InlineData("unclassified backend payload", "Data could not be loaded.")]
    [InlineData("This section is being updated", "This section is being updated")]
    public async Task DirectPageFailureUsesOnlySafeClassifiedVisibleAndSpokenCopy(string raw, string expected)
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "cached-row", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        string request = ProjectionRequestIdentity(cut);
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            ActiveRequestIdentityByView = state.ActiveRequestIdentityByView.SetItem(ViewKey, request),
            LastResultByKey = state.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(1, request, 1, Failed: true, OperatorInitiated: true) { ErrorMessage = raw }),
        }));

        cut.WaitForAssertion(() => {
            cut.Find(StatusSelector).TextContent.ShouldBe(expected);
            cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain(expected);
            cut.Markup.ShouldNotContain("unclassified backend payload");
            cut.Markup.ShouldContain("cached-row");
        });
    }

    [Fact]
    public async Task CoMountedGridKeepsPendingPageAndScrollStateUntilFinalOwnerLeaves()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        BunitJSModuleInterop scroll = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-datagrid.js");
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("grid-seed",
            [new CounterProjection { Id = "grid-seed", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        string firstInstance = first.Find("[data-fc-datagrid]").GetAttribute("data-fc-datagrid-instance").ShouldNotBeNull();
        string secondInstance = second.Find("[data-fc-datagrid]").GetAttribute("data-fc-datagrid-instance").ShouldNotBeNull();
        firstInstance.ShouldNotBe(secondInstance);
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> state = Services.GetRequiredService<IState<LoadedPageState>>();
        TaskCompletionSource<object> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        LoadPageAction request = new(ViewKey, 0, 20, ImmutableDictionary<string, string>.Empty,
            null, false, null, completion, CancellationToken.None);
        await first.InvokeAsync(() => pages.RestoreState(LoadedPageReducers.ReduceLoadPage(state.Value, request)));
        int clears = 0;
        dispatcher.ActionDispatched += (_, args) => {
            if (args.Action is ClearPendingPagesAction clear) {
                clears++;
                pages.RestoreState(LoadedPageReducers.ReduceClearPendingPages(state.Value, clear));
            }
        };

        await first.Instance.DisposeAsync();
        first.Dispose();
        clears.ShouldBe(0);
        completion.Task.IsCompleted.ShouldBeFalse();
        state.Value.PendingCompletionsByKey.ShouldContainKey((ViewKey, 0));
        scroll.Invocations.Count(invocation => invocation.Identifier == "disposeViewKey").ShouldBe(1);

        await second.Instance.DisposeAsync();
        second.Dispose();
        clears.ShouldBe(1);
        completion.Task.IsCanceled.ShouldBeTrue();
        scroll.Invocations.Count(invocation => invocation.Identifier == "disposeViewKey").ShouldBe(2);
    }

    [Fact]
    public async Task HeldGeneratedScrollCleanupCannotTargetReplacementGeneration()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        BunitJSModuleInterop scroll = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-datagrid.js");
        var heldCleanup = scroll.SetupVoid("disposeViewKey", _ => true);
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "cached", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> oldView = Render<CounterProjectionView>();
        Task oldDisposal = oldView.Instance.DisposeAsync().AsTask();
        oldDisposal.IsCompleted.ShouldBeFalse();
        var oldCleanup = scroll.Invocations.Single(invocation => invocation.Identifier == "disposeViewKey");
        long oldGeneration = oldCleanup.Arguments[1].ShouldBeOfType<long>();

        IRenderedComponent<CounterProjectionView> replacement = Render<CounterProjectionView>();
        replacement.Find("[data-fc-datagrid]").TriggerEvent("onscroll", EventArgs.Empty);
        var pendingScroll = scroll.Invocations.Last(invocation => invocation.Identifier == "captureScrollThrottled");
        pendingScroll.Arguments[0].ShouldBe(ViewKey);
        long replacementGeneration = pendingScroll.Arguments[3].ShouldBeOfType<long>();
        replacementGeneration.ShouldBeGreaterThan(oldGeneration);

        heldCleanup.SetVoidResult();
        await oldDisposal.ConfigureAwait(true);
        scroll.Invocations.Count(invocation => invocation.Identifier == "disposeViewKey").ShouldBe(1);
        scroll.Invocations.Last(invocation => invocation.Identifier == "captureScrollThrottled")
            .Arguments[3].ShouldBe(replacementGeneration);
    }

    [Fact]
    public async Task TwoMountedInstancesOfOneProjectionShareStatusAndTransferItsCurrentSpeech()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        first.FindAll(StatusSelector).Count.ShouldBe(1);
        second.FindAll(StatusSelector).ShouldBeEmpty();

        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        announcements.Announce("projection:" + ViewKey, "external:1", "current", "Current projection state.", terminal: true);
        first.WaitForAssertion(() => first.Find(StatusSelector).TextContent.ShouldBe("Current projection state."));

        first.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus>().Instance.Dispose();
        first.Dispose();
        second.WaitForAssertion(() => second.Find(StatusSelector).TextContent.ShouldBe("Current projection state."));
    }

    [Fact]
    public async Task TwoMountedViewsRetainOneCompletedResultUntilItsFinalOwnerLeaves()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message => {
            if (message.Length > 0) { spoken.Add(message); }
        });
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("shared-result", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("shared-result",
            [new CounterProjection { Id = "shared-row", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        time.Advance(TimeSpan.FromMilliseconds(250));
        first.WaitForAssertion(() => first.Find(StatusSelector).TextContent.ShouldContain("loaded"));
        spoken.Count.ShouldBe(1);

        first.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus>().Instance.Dispose();
        await first.Instance.DisposeAsync();
        first.Dispose();
        second.WaitForAssertion(() => second.Find(StatusSelector).TextContent.ShouldContain("loaded"));
        announcements.Current("projection:" + ViewKey).ShouldContain("loaded");
        await second.Instance.DisposeAsync();
        second.Dispose();
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        spoken.Count.ShouldBe(1);
    }

    [Fact]
    public async Task TwoMountedViewsRetainLoadingAndFailureUntilFinalOwnerLeaves()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> second = Render<CounterProjectionView>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message => {
            if (message.Length > 0) { spoken.Add(message); }
        });
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("shared-failure", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        time.Advance(TimeSpan.FromMilliseconds(250));
        first.WaitForAssertion(() => first.Find(StatusSelector).TextContent.ShouldContain("Loading"));
        spoken.Count.ShouldBe(1);

        await first.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("shared-failure", "This section is being updated") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.WaitForAssertion(() => first.Find(StatusSelector).TextContent.ShouldBe("This section is being updated"));
        spoken.ShouldBe(["Loading counters.", "This section is being updated"]);
        string? firstTarget = first.Find("h2.fc-projection-recovery").Id;
        string? secondTarget = second.Find("h2.fc-projection-recovery").Id;
        firstTarget.ShouldNotBeNullOrEmpty();
        secondTarget.ShouldNotBeNullOrEmpty();
        firstTarget.ShouldNotBe(secondTarget);
        first.Find("[data-fc-retry-heading]").GetAttribute("data-fc-retry-heading").ShouldBe(firstTarget);
        second.Find("[data-fc-retry-heading]").GetAttribute("data-fc-retry-heading").ShouldBe(secondTarget);
        first.FindComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus>().Instance.Dispose();
        await first.Instance.DisposeAsync();
        first.Dispose();
        second.WaitForAssertion(() => second.Find(StatusSelector).TextContent.ShouldBe("This section is being updated"));
        await second.Instance.DisposeAsync();
        second.Dispose();
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
    }

    [Fact]
    public async Task BrowserFreshnessMarkerRetainsCriteriaInvalidationAndUsesActualMatchingUnchangedRead()
    {
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly).ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached", Count = 1 };
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> pageState = Services.GetRequiredService<IState<LoadedPageState>>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new LoadPageSucceededAction(ViewKey, 0, [row], 1, 0)
            { OriginScopeGeneration = pageState.Value.ScopeGeneration, RequestIdentity = ProjectionRequestIdentity(cut) }));
        string marker = cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldNotBeNull();
        TaskCompletionSource<object> pending = new();
        LoadedPageState before = pageState.Value;
        LoadPageAction replacement = new(ViewKey, 0, 20, ImmutableDictionary<string, string>.Empty,
            null, false, null, pending, CancellationToken.None)
            { RequestIdentity = "replacement", RequestGeneration = 2 };
        await cut.InvokeAsync(() => pages.RestoreState(LoadedPageReducers.ReduceLoadPage(before, replacement)));
        cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldBe(marker);
        await cut.InvokeAsync(() => dispatcher.Dispatch(new LoadPageNotModifiedAction(ViewKey, 0, [row], pending)
            { OriginScopeGeneration = pageState.Value.ScopeGeneration, RequestIdentity = "replacement", RequestGeneration = 2, TotalCount = 1 }));
        cut.WaitForAssertion(() => cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldNotBe(marker));
        string recovered = cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldNotBeNull();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new LoadPageSucceededAction("other-view", 0, [row], 1, 0)
            { OriginScopeGeneration = pageState.Value.ScopeGeneration }));
        cut.Find("[data-fc-browser-stale]").GetAttribute("data-fc-cached-result").ShouldBe(recovered);
        cut.Markup.ShouldContain("cached");
    }

    private const string ViewKey = "Counter:Counter.Domain.CounterProjection";
    private const string StatusSelector = "[data-testid='fc-surface-status']";

    public GeneratedProjectionAnnouncementTests() : base(typeof(CounterProjection).Assembly) {
    }

    [Fact]
    public async Task BackgroundEmptyPageRefreshStaysSilentAndRetainsBoundedResultClaim()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            [new CounterProjection { Id = "seed", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> delivered = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message => {
            if (message.Length > 0) { delivered.Add(message); }
        });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        for (long identity = 1; identity <= 4; identity++)
        {
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            await cut.InvokeAsync(() => pages.RestoreState(current with {
                LastResultByKey = current.LastResultByKey.SetItem(ViewKey,
                    new LoadedPageResult(identity, request, 0, Failed: false, OperatorInitiated: identity == 4)),
            }));
            delivered.Count.ShouldBe(identity == 4 ? 2 : 1);
            object claims = typeof(CounterProjectionView).GetField("_resultAnnouncementGroups",
                BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance)!;
            claims.GetType().GetProperty("Count")!.GetValue(claims).ShouldBe(1);
        }
        delivered.ShouldAllBe(message => message == "No counters available.");
        cut.FindAll("[role='status'][aria-live='polite']").Count.ShouldBe(1);
    }

    [Fact]
    public async Task CompletedFilteredPages_AnnounceZeroAndFailureThroughOneLiveNode() {
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "present-row", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        GridViewSnapshot filter = new(
            scrollTop: 0,
            filters: ImmutableDictionary<string, string>.Empty.Add("Id", "missing-row"),
            sortColumn: null,
            sortDescending: false,
            expandedRowId: null,
            selectedRowId: null,
            capturedAt: new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.Zero));
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState navigationState = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(navigationState with {
            ViewStates = navigationState.ViewStates.SetItem(ViewKey, filter),
        });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string requestIdentity = (string)(typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Generated page request identity is missing."))
            .Invoke(null, [filter])!;
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        var delivered = new List<string>();
        using IDisposable subscription = announcements.Subscribe("projection:" + ViewKey, delivered.Add);
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;

        await cut.InvokeAsync(() => pages.RestoreState(initial with {
            LastResultByKey = initial.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(1, requestIdentity, 0, Failed: false, OperatorInitiated: true)),
        }));
        cut.WaitForAssertion(() => {
            cut.FindAll(StatusSelector).Count.ShouldBe(1);
            cut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters.");
            delivered.Count.ShouldBe(1);
            delivered[0].ShouldBe("No counters match these filters.");
        });
        long firstRevision = Revision(cut);

        LoadedPageState first = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(first with {
            LastResultByKey = first.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(2, requestIdentity, 0, Failed: false, OperatorInitiated: true)),
        }));
        cut.WaitForAssertion(() => {
            delivered.Count.ShouldBe(1);
            cut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters.");
            Revision(cut).ShouldBe(firstRevision);
        });

        LoadedPageState second = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(second with {
            LastResultByKey = second.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(3, requestIdentity, 0, Failed: true, OperatorInitiated: true) {
                    ErrorMessage = "This section is being updated",
                }),
        }));
        cut.WaitForAssertion(() => {
            delivered.Count.ShouldBe(2);
            delivered[0].ShouldBe("No counters match these filters.");
            delivered[1].ShouldBe("This section is being updated");
            cut.Find(StatusSelector).TextContent.ShouldBe("This section is being updated");
            cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain("This section is being updated");
            cut.FindAll("[role='alert'], [aria-live='assertive']").ShouldBeEmpty();
        });
    }

    [Theory]
    [InlineData("en", false)]
    [InlineData("fr", false)]
    [InlineData("en", true)]
    [InlineData("fr", true)]
    public async Task CachedFailureSpeechUsesTheCurrentEligibleEventRatherThanEarlierLoadedText(string culture, bool eligibleFailure) {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        CultureInfo.CurrentCulture = new(culture);
        CultureInfo.CurrentUICulture = new(culture);
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageResult loaded = new(80, request, 1, Failed: false, OperatorInitiated: true);
        await cut.InvokeAsync(() => pages.RestoreState(initial with {
            PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
            LastResultByKey = initial.LastResultByKey.SetItem(ViewKey, loaded),
        }));
        time.Advance(TimeSpan.FromMilliseconds(250));
        cut.WaitForAssertion(() => cut.Find(StatusSelector).TextContent.ShouldNotBeEmpty());
        var localizer = Services.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<Hexalith.FrontComposer.Shell.Resources.FcShellResources>>();
        string failureCopy = localizer["SectionUpdatingText"].Value;
        LoadedPageResult failed = new(81, request, 0, Failed: true, OperatorInitiated: true, Skip: 500) {
            ErrorMessage = failureCopy,
        };
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(current with {
            ResultsByPage = current.ResultsByPage.SetItem((ViewKey, 500), failed),
            LastResultByKey = current.LastResultByKey.SetItem(ViewKey,
                eligibleFailure ? failed : failed with { RequestIdentity = "superseded-filter" }),
        }));

        cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
        cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain(failureCopy);
        cut.Find("[data-testid='fc-projection-stale-notice']").TextContent.ShouldBe(localizer["Am04Stale"].Value);
        time.Advance(TimeSpan.FromMilliseconds(249));
        cut.Find(StatusSelector).TextContent.ShouldBe(failureCopy);
        time.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => cut.Find(StatusSelector).TextContent.ShouldBe(failureCopy));
        cut.Render();
        time.Advance(TimeSpan.FromMilliseconds(250));
        cut.Find(StatusSelector).TextContent.ShouldBe(failureCopy);
        cut.FindAll("[role='status'][aria-live='polite']").Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(ReservedFilterKeys.SearchKey)]
    [InlineData(ReservedFilterKeys.StatusKey)]
    public async Task SearchAndStatusZeroResultsUseFilteredCopyAndHideCap(string filterKey) {
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "cached", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        GridViewSnapshot snapshot = new(0,
            ImmutableDictionary<string, string>.Empty.Add(filterKey, "active"),
            null, false, null, null, DateTimeOffset.UtcNow);
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState navigationState = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(navigationState with { ViewStates = navigationState.ViewStates.SetItem(ViewKey, snapshot) });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            LastResultByKey = state.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(41, request, 0, Failed: false, OperatorInitiated: true)),
            TotalCountByKey = state.TotalCountByKey.SetItem(ViewKey, 10_000),
        }));

        cut.WaitForAssertion(() => cut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters."));
        cut.FindAll("[data-testid='fc-max-items-cap-notice']").ShouldBeEmpty();
        cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldBeEmpty();
    }

    [Fact]
    public async Task NotModifiedRecoveryWithdrawsPriorPageFailureSpeech() {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageResult failed = new(42, request, 0, Failed: true, OperatorInitiated: true) {
            ErrorMessage = "Data could not be loaded.",
        };
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            PagesByKey = state.PagesByKey.SetItem((ViewKey, 0), [row]),
            LastResultByKey = state.LastResultByKey.SetItem(ViewKey, failed),
            ResultsByPage = state.ResultsByPage.SetItem((ViewKey, 0), failed),
            FailureByKey = state.FailureByKey.SetItem(ViewKey, "Data could not be loaded."),
        }));
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBe("Data could not be loaded."));

        TaskCompletionSource<object> completion = new();
        LoadedPageState failedState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageState pending = failedState with {
            PendingCompletionsByKey = failedState.PendingCompletionsByKey.SetItem((ViewKey, 0), completion),
        };
        LoadedPageState recovered = LoadedPageReducers.ReduceLoadPageNotModified(
            pending,
            new LoadPageNotModifiedAction(ViewKey, 0, [row], completion) { RequestIdentity = request });
        await cut.InvokeAsync(() => pages.RestoreState(recovered));
        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBeEmpty());
        cut.FindAll("[data-testid='fc-projection-failure']").ShouldBeEmpty();
    }

    [Fact]
    public void RequestIdentityKeepsRawValuesAndFieldBoundaries() {
        MethodInfo identity = typeof(CounterProjectionView).GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!;
        GridViewSnapshot Snapshot(string value) => new(
            scrollTop: 0,
            filters: ImmutableDictionary<string, string>.Empty.Add("Id", value),
            sortColumn: null,
            sortDescending: false,
            expandedRowId: null,
            selectedRowId: null,
            capturedAt: DateTimeOffset.UtcNow);

        string raw = (string)identity.Invoke(null, [Snapshot(" a|")])!;
        string trimmed = (string)identity.Invoke(null, [Snapshot("a|")])!;
        string differentField = (string)identity.Invoke(null, [new GridViewSnapshot(
            0, ImmutableDictionary<string, string>.Empty.Add("Other", " a|"), null, false, null, null, DateTimeOffset.UtcNow)])!;

        raw.ShouldNotBe(trimmed);
        raw.ShouldNotBe(differentField);
    }

    [Fact]
    public async Task OffscreenPageFailureKeepsRowsAndRetriesTheSamePageInPlace() {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "present-row", Count = 1 };
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        GridViewSnapshot filtered = new(
            scrollTop: 0,
            filters: ImmutableDictionary<string, string>.Empty
                .Add("Id", "present")
                .Add(ReservedFilterKeys.SearchKey, "present"),
            sortColumn: "Count",
            sortDescending: true,
            expandedRowId: null,
            selectedRowId: null,
            capturedAt: DateTimeOffset.UtcNow);
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState navigationState = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(navigationState with {
            ViewStates = navigationState.ViewStates.SetItem(ViewKey, filtered),
        });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadPageAction? retried = null;
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        actions.SubscribeToAction<LoadPageAction>(owner, action => {
            retried = action;
            action.Completion.TrySetResult(Array.Empty<object>());
        });
        try {
            IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
            GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
                .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(cut.Instance, null);
            string identity = (string)typeof(CounterProjectionView)
                .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
                .Invoke(null, [snapshot])!;
            LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            await cut.InvokeAsync(() => pages.RestoreState(initial with {
                PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
                LastResultByKey = initial.LastResultByKey.SetItem(ViewKey,
                    new LoadedPageResult(1, identity, 0, Failed: true, OperatorInitiated: false, Skip: 500, Take: 25)),
            }));
            cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
            LoadedPageState observed = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            observed.LastResultByKey[ViewKey].RequestIdentity.ShouldBe(identity);
            observed.LastResultByKey[ViewKey].Failed.ShouldBeTrue();
            observed.PagesByKey.Keys.Any(key => key.ViewKey == ViewKey).ShouldBeTrue();
            GridViewSnapshot? afterSnapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
                .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(cut.Instance, null);
            string afterIdentity = (string)typeof(CounterProjectionView)
                .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
                .Invoke(null, [afterSnapshot])!;
            afterIdentity.ShouldBe(identity);
            cut.Find("[data-testid='fc-projection-failure'] [data-fc-retry-heading]")
                .GetAttribute("data-fc-retry-heading").ShouldBe(cut.Find("h2.fc-projection-recovery").Id);
            cut.Find("[data-testid='fc-projection-stale-notice']").TextContent.ShouldContain("Data may be out of date");
            time.Advance(TimeSpan.FromMilliseconds(250));
            cut.WaitForAssertion(() => Services.GetRequiredService<ISurfaceAnnouncementCoordinator>()
                .Current("projection:" + ViewKey).ShouldBe("Data could not be loaded."));
            cut.WaitForElement("[data-testid='fc-projection-failure'] fluent-button, [data-testid='fc-projection-failure'] button").Click();

            retried.ShouldNotBeNull().Skip.ShouldBe(500);
            retried.Take.ShouldBe(25);
            retried.RequestIdentity.ShouldBe(identity);
            retried.Filters["Id"].ShouldBe("present");
            retried.SortColumn.ShouldBe("Count");
            retried.SortDescending.ShouldBeTrue();
            retried.SearchQuery.ShouldBe("present");
            cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
            Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items!.Single().Id.ShouldBe("present-row");
        }
        finally {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    [Fact]
    public async Task DisposingViewCancelsInPlaceFailedPageRetry() {
        TaskCompletionSource<ProjectionPageResult> blockedLoad = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => blockedLoad.Task);
        Services.Replace(ServiceDescriptor.Singleton(loader));
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "cached", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(state with {
            LastResultByKey = state.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(43, request, 0, Failed: true, OperatorInitiated: true, Skip: 500, Take: 25)),
        }));
        LoadPageAction? retry = null;
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        actions.SubscribeToAction<LoadPageAction>(owner, action => retry = action);
        try {
            Task? pendingRetry = null;
            await cut.InvokeAsync(() => {
                pendingRetry = (Task)typeof(CounterProjectionView)
                    .GetMethod("RetryProjectionAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, null)!;
            });
            retry.ShouldNotBeNull();
            retry.CancellationToken.IsCancellationRequested.ShouldBeFalse();

            await cut.Instance.DisposeAsync();
            retry.CancellationToken.IsCancellationRequested.ShouldBeTrue();
            await pendingRetry!.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        }
        finally {
            actions.UnsubscribeFromAllActions(owner);
            blockedLoad.TrySetCanceled(Xunit.TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task GeneratedViewLabelsCachedRowsStaleWhenBrowserGoesOffline() {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached-row", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        pages.RestoreState(initial with {
            PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
        });
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        Services.GetRequiredService<IProjectionConnectionState>().SetBrowserOffline(true);
        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-projection-stale-notice']").TextContent.ShouldContain("Data may be out of date");
            announcements.Current("projection:" + ViewKey).ShouldContain("Data may be out of date");
        });
        cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
    }

    [Theory]
    [InlineData(10_001, 9_999, 10_000)]
    [InlineData(9_999, 10_001, 10_000)]
    [InlineData(6_000, 4_999, 5_000)]
    [InlineData(15_000, 20_001, 20_000)]
    public async Task OffsetRead_CapCrossing_UpdatesCountAndSpeech(int firstTotal, int nextTotal, int cap)
    {
        var monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(new FcShellOptions());
        Services.AddSingleton(monitor);
        bool fail = false;
        IRenderedComponent<CounterProjectionView> cut = await RenderPagedGridAsync(skip => fail ? -1 : skip == 0 ? firstTotal : nextTotal);
        // Reload after mounting so the original options snapshot still carries the default cap.
        monitor.CurrentValue.Returns(new FcShellOptions { MaxUnfilteredItems = cap });
        var coordinator = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().ShouldBeOfType<SurfaceAnnouncementCoordinator>();
        string surface = "projection:" + ViewKey;
        List<bool> silentCaps = [];
        using IDisposable speech = coordinator.SubscribeWithReplay(surface, (message, revision) =>
        {
            if (message.StartsWith("Showing the first", StringComparison.Ordinal))
            {
                silentCaps.Add(coordinator.IsSilentRevision(surface, revision));
            }
        });
        // Include the mount's replay for this limit. A different old limit belongs to the previous configuration.
        if (cap != new FcShellOptions().MaxUnfilteredItems)
        {
            silentCaps.Clear();
        }
        // Initial viewport fill and measurement can both request the primary page.
        foreach (var (skip, malformed) in new[] { (0, false), (0, false), (50, false), (100, true), (100, false) })
        {
            fail = malformed;
            int total = skip == 0 ? firstTotal : nextTotal;
            var request = new Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>
                { StartIndex = skip, Count = 50, CancellationToken = Xunit.TestContext.Current.CancellationToken };
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> read = default;
            await cut.InvokeAsync(() => read = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [request])!).ConfigureAwait(true);
            (await read.ConfigureAwait(true)).TotalItemCount.ShouldBe(Math.Min(total, cap));
            cut.Render();
            cut.FindAll("[data-testid='fc-projection-failure']").Count.ShouldBe(malformed ? 1 : 0);
            cut.FindAll(".fc-row-count, .fc-projection-subtitle, [data-testid='fc-max-items-cap-notice']")
                .ShouldHaveSingleItem().TextContent.ShouldContain(total > cap ? cap.ToString(CultureInfo.CurrentCulture) : $"{total} counters");
            // Withdrawing the failure restores an already announced limit silently.
            silentCaps.Count(static silent => !silent).ShouldBe(firstTotal > cap || skip > 0 ? 1 : 0);
            silentCaps.Count(static silent => silent).ShouldBe(skip == 100 && !malformed && nextTotal > cap ? 1 : 0);
        }
    }

    /// <summary>A failed background refresh preserves known detail without proving other rows absent.</summary>
    [Theory]
    [InlineData("row-0")]
    [InlineData("seed-1")]
    [InlineData("row-12")]
    public async Task ExpandedRow_StalePage_PreservesDetailWithoutProvingAbsence(string rowId)
    {
        IRenderedComponent<CounterProjectionView> cut = await RenderPagedGridAsync(_ => 1);
        await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
        await ExpandRowAsync(cut, "row-0");
        cut.WaitForAssertion(() => cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("row-0"));
        IState<LoadedPageState> pages = Services.GetRequiredService<IState<LoadedPageState>>();
        LoadedPageState current = pages.Value;
        await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>().Dispatch(new MarkProjectionStaleAction(
            ViewKey, 0, current.ScopeGeneration, current.ActiveRequestIdentityByView[ViewKey], current.ActiveRequestGenerationByView[ViewKey])));
        pages.Value.StalePages.ShouldContain((ViewKey, 0));

        if (rowId == "row-12")
        {
            LoadedPageState stale = pages.Value;
            CounterProjection[] first = Enumerable.Range(0, 20).Select(i => new CounterProjection { Id = $"row-{i}", Count = 111 }).ToArray();
            CounterProjection[] overlap = Enumerable.Range(10, 10).Select(i => new CounterProjection { Id = $"row-{i}", Count = 222 }).ToArray();
            LoadedPageResult fresh = new(2, stale.ActiveRequestIdentityByView[ViewKey], 20, Failed: false, OperatorInitiated: false, Skip: 10, Take: 10);
            await cut.InvokeAsync(() => Services.GetRequiredService<LoadedPageFeature>().RestoreState(stale with
            {
                PagesByKey = stale.PagesByKey.SetItem((ViewKey, 0), first).SetItem((ViewKey, 10), overlap),
                ResultsByPage = stale.ResultsByPage.SetItem((ViewKey, 10), fresh),
                LastResultByKey = stale.LastResultByKey.SetItem(ViewKey, fresh),
                TotalCountByKey = stale.TotalCountByKey.SetItem(ViewKey, 20),
            }));
        }
        if (rowId != "row-0")
        {
            await ExpandRowAsync(cut, rowId);
        }
        cut.Render();
        cut.Find("[data-testid='fc-projection-stale-notice']").ShouldNotBeNull();
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner']").ShouldBeEmpty();
        if (rowId == "row-12")
        {
            string detail = cut.Find(".fc-expand-in-row-detail").TextContent;
            detail.ShouldContain("222");
            detail.ShouldNotContain("111");

            // A successful read may clear the stale mark without superseding a newer overlapping row.
            LoadedPageState overlap = pages.Value;
            await cut.InvokeAsync(() => Services.GetRequiredService<LoadedPageFeature>().RestoreState(overlap with
            {
                StalePages = overlap.StalePages.Remove((ViewKey, 0)),
                SuccessfulReadSequenceByPage = overlap.SuccessfulReadSequenceByPage.SetItem((ViewKey, 0), 2).SetItem((ViewKey, 10), 3),
            }));
            cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("222");
        }
        if (rowId == "row-0")
        {
            cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain(rowId);
            cut.Find(".fc-row-expanded [aria-expanded='true']").ShouldNotBeNull();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExpandedRow_OtherOffsetUnsettled_KeepsCachedDetail(bool failed)
    {
        IRenderedComponent<CounterProjectionView> cut = await RenderPagedGridAsync(_ => 500);
        await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
        await ExpandRowAsync(cut, "row-0");
        void AssertExpanded()
        {
            cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("row-0");
            cut.Find(".fc-row-expanded [aria-expanded='true']").ShouldNotBeNull();
            cut.FindAll("[data-testid='fc-expanded-row-hidden-banner']").ShouldBeEmpty();
        }
        cut.WaitForAssertion(AssertExpanded);
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        string request = ProjectionRequestIdentity(cut);
        LoadedPageResult failure = new(2, request, 0, Failed: true, OperatorInitiated: false, Skip: 50, Take: 50)
            { ErrorMessage = "This section is being updated" };
        await cut.InvokeAsync(() => pages.RestoreState(failed ? current with
        {
            LastResultByKey = current.LastResultByKey.SetItem(ViewKey, failure),
            ResultsByPage = current.ResultsByPage.SetItem((ViewKey, 50), failure),
        } : current with
        {
            PendingCompletionsByKey = current.PendingCompletionsByKey.SetItem((ViewKey, 50), new()),
        }));
        cut.Render();
        cut.FindAll("[data-testid='fc-projection-failure']").Count.ShouldBe(failed ? 1 : 0);
        AssertExpanded();
    }

    private async Task ExpandRowAsync(IRenderedComponent<CounterProjectionView> cut, string rowId)
    {
        string key = (string)typeof(CounterProjectionView).GetField("_ephemeralViewKey", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(cut.Instance)!;
        var expanded = Services.GetRequiredService<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowFeature>();
        var state = Services.GetRequiredService<IState<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowState>>().Value;
        await cut.InvokeAsync(() => expanded.RestoreState(state with
        {
            ExpandedByViewKey = state.ExpandedByViewKey.SetItem(key,
                new Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowEntry(rowId, DateTimeOffset.UtcNow)),
        })).ConfigureAwait(true);
    }

    /// <summary>Only a body that renders the generated provider needs to await its first result.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task LargeSeed_SettlesAgainstRenderedBody(bool filtered, bool replaceBody)
    {
        const int cap = 500;
        Services.Configure<FcShellOptions>(options =>
        {
            options.VirtualizationServerSideThreshold = 250;
            options.MaxUnfilteredItems = cap;
        });
        if (replaceBody)
        {
            Services.AddViewOverride<CounterProjection, CounterFullViewReplacement>();
        }
        else if (filtered)
        {
            Services.AddViewOverride<CounterProjection, DefaultBodyCounterReplacement>();
        }

        TaskCompletionSource<ProjectionPageResult> response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await InitializePagedGridAsync(_ => response.Task).ConfigureAwait(true);
        if (filtered)
        {
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "seed"),
                null, false, null, null, DateTimeOffset.UtcNow);
            Services.GetRequiredService<DataGridNavigationFeature>().RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) });
        }

        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        if (replaceBody)
        {
            Services.GetRequiredService<IState<LoadedPageState>>().Value.ActiveRequestIdentityByView.ShouldNotContainKey(ViewKey);
            cut.Find("[aria-label='Count for seed-0']").ShouldNotBeNull();
            cut.FindComponent<CounterFullViewReplacement>().Instance.Context.LifecycleState.ShouldBe("Loaded");
            cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldNotBe("0");
            if (!filtered)
            {
                cut.FindAll("[data-testid='fc-max-items-cap-notice']").ShouldHaveSingleItem().TextContent.ShouldContain("500");
                writes.Count(static message => message.StartsWith("Showing the first", StringComparison.Ordinal)).ShouldBe(1);
                cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldBeEmpty();
                await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("over-cap",
                    Enumerable.Range(0, cap + 1).Select(index => new CounterProjection { Id = $"seed-{index}" }).ToArray())
                    { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
                await ExpandRowAsync(cut, "seed-500");
                ProjectionViewContext<CounterProjection> context = cut.FindComponent<CounterFullViewReplacement>().Instance.Context;
                context.Items.Count.ShouldBe(cap);
                cut.FindAll("[aria-label='Count for seed-500']").ShouldBeEmpty();
                // The persistent aria-controls target retains its accessible label even when the detail is hidden.
                Render(context.SectionRenderer("Detail")).Find(".fc-expand-in-row-detail").InnerHtml.Trim().ShouldBeEmpty();
            }
            return;
        }

        int earlyCaps = writes.Count(static message => message.StartsWith("Showing the first", StringComparison.Ordinal));
        int earlyCounts = cut.FindAll(".fc-row-count, .fc-projection-subtitle, [data-testid='fc-max-items-cap-notice']").Count;
        if (filtered)
        {
            cut.FindComponent<DefaultBodyCounterReplacement>().Instance.Context.LifecycleState.ShouldBe("Loading");
            cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldBe("0");
        }
        response.SetResult(new ProjectionPageResult([new CounterProjection { Id = "remote-match" }], filtered ? 1 : cap + 1, null));
        await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("remote-match"));
        if (filtered)
        {
            cut.FindComponent<DefaultBodyCounterReplacement>().Instance.Context.LifecycleState.ShouldBe("Loaded");
        }
        writes.Count(static message => message.StartsWith("Showing the first", StringComparison.Ordinal)).ShouldBe(filtered ? 0 : 1);
        earlyCaps.ShouldBe(0);
        earlyCounts.ShouldBe(0);
    }

    private async Task<IRenderedComponent<CounterProjectionView>> RenderPagedGridAsync(Func<int, int> total)
    {
        await InitializePagedGridAsync(skip => Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = $"row-{skip}" }], total(skip), null))).ConfigureAwait(true);
        return Render<CounterProjectionView>();
    }

    private async Task InitializePagedGridAsync(Func<int, Task<ProjectionPageResult>> read, bool useFallback = false)
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(call => read(call.ArgAt<int>(1)));
        Services.Replace(ServiceDescriptor.Singleton(loader));
        if (useFallback) { UseFallbackScheduler(loader); }
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
            .ScanTypes(typeof(DataGridNavigationFeature), typeof(DataGridNavigationReducers), typeof(FilterEffects),
                typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(FallbackPageReducer), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync().ConfigureAwait(true);
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            Enumerable.Range(0, 500).Select(index => new CounterProjection { Id = $"seed-{index}" }).ToArray())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
    }

    [Fact]
    public async Task OffscreenCompletionKeepsPrimaryCapAndFailedPageRetry() {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "present-row", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable subscription = announcements.Subscribe("projection:" + ViewKey, spoken.Add);
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageResult primary = new(1, request, 10_000, Failed: false, OperatorInitiated: false);
        await cut.InvokeAsync(() => pages.RestoreState(initial with {
            PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
            ActiveRequestIdentityByView = initial.ActiveRequestIdentityByView.SetItem(ViewKey, request),
            LastResultByKey = initial.LastResultByKey.SetItem(ViewKey, primary),
            ResultsByPage = initial.ResultsByPage.SetItem((ViewKey, 0), primary),
            LastSuccessfulPrimaryByView = initial.LastSuccessfulPrimaryByView.SetItem(ViewKey, primary),
        }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-max-items-cap-notice']").ShouldNotBeNull());
        spoken.Count(static message => message.StartsWith("Showing the first", StringComparison.Ordinal)).ShouldBe(1);

        LoadedPageResult failure = new(2, request, 0, Failed: true, OperatorInitiated: false, Skip: 500, Take: 25) {
            ErrorMessage = "This section is being updated",
        };
        LoadedPageState withPrimary = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(withPrimary with {
            LastResultByKey = withPrimary.LastResultByKey.SetItem(ViewKey, failure),
            ResultsByPage = withPrimary.ResultsByPage.SetItem((ViewKey, 500), failure),
        }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull());

        LoadedPageResult otherSuccess = new(3, request, 10_000, Failed: false, OperatorInitiated: false, Skip: 1_000);
        LoadedPageState withFailure = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(withFailure with {
            LastResultByKey = withFailure.LastResultByKey.SetItem(ViewKey, otherSuccess),
            ResultsByPage = withFailure.ResultsByPage.SetItem((ViewKey, 1_000), otherSuccess),
        }));
        cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain("This section is being updated");
        cut.Find(StatusSelector).TextContent.ShouldBe("This section is being updated");
        cut.FindAll("[data-testid='fc-max-items-cap-notice']").Count.ShouldBe(1);
        spoken.Count(static message => message.StartsWith("Showing the first", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task MultipleFailedOffsetsUseCurrentViewportForVisibleFailureAndRetry()
    {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView)
            .GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView)
            .GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageResult failedA = new(2, request, 0, true, false, 500, 25) { ErrorMessage = "Data could not be loaded." };
        LoadedPageResult failedB = new(3, request, 0, true, false, 1_000, 30) { ErrorMessage = "This section is being updated" };
        await cut.InvokeAsync(() => pages.RestoreState(initial with {
            PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
            ActiveRequestIdentityByView = initial.ActiveRequestIdentityByView.SetItem(ViewKey, request),
            LastResultByKey = initial.LastResultByKey.SetItem(ViewKey, failedB),
            ResultsByPage = initial.ResultsByPage.SetItem((ViewKey, 500), failedA).SetItem((ViewKey, 1_000), failedB),
        }));
        await cut.InvokeAsync(() => cut.Instance.HandleScrollAsync(ViewKey, 1_000d * 44d));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-projection-failure']").TextContent
            .ShouldContain("This section is being updated"));
        string instanceId = (string)typeof(CounterProjectionView).GetField("_gridInstanceId", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance)!;
        await cut.InvokeAsync(() => cut.Instance.HandleRowMetricsAsync(instanceId, 88, 44));
        await cut.InvokeAsync(() => cut.Instance.HandleScrollAsync(ViewKey, 44_000));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain("Data could not be loaded."));
        LoadedPageState withFailures = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageResult otherSuccess = new(4, request, 1, false, false, 1_500);
        await cut.InvokeAsync(() => pages.RestoreState(withFailures with {
            LastResultByKey = withFailures.LastResultByKey.SetItem(ViewKey, otherSuccess),
            ResultsByPage = withFailures.ResultsByPage.SetItem((ViewKey, 1_500), otherSuccess),
        }));
        cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain("Data could not be loaded.");
        cut.Find(StatusSelector).TextContent.ShouldBe("Data could not be loaded.");

        LoadPageAction? retry = null;
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        actions.SubscribeToAction<LoadPageAction>(owner, action => retry = action);
        try {
            cut.Find("[data-testid='fc-projection-failure'] fluent-button, [data-testid='fc-projection-failure'] button").Click();
            retry.ShouldNotBeNull().Skip.ShouldBe(500);
            retry.Take.ShouldBe(25);
            Services.GetRequiredService<IState<LoadedPageState>>().Value.ResultsByPage[(ViewKey, 1_000)].Failed.ShouldBeTrue();
        }
        finally {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    private static long Revision(IRenderedComponent<CounterProjectionView> cut)
        => long.Parse(cut.Find(StatusSelector + " span").GetAttribute("data-message-revision")!, CultureInfo.InvariantCulture);
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task PrimaryFailureKeepsClassifiedVisibleCopyCachedRowsAndCanonicalSpeech(string culture)
    {
        CultureInfo.CurrentUICulture = new(culture);
        CultureInfo.CurrentCulture = new(culture);
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached-primary-row", Count = 1 };
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        pages.RestoreState(initial with { PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]) });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        var localizer = Services.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<Hexalith.FrontComposer.Shell.Resources.FcShellResources>>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("primary-failed", localizer["SectionUpdatingText"].Value) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.WaitForAssertion(() => {
            cut.FindAll("[data-testid='fc-projection-failure']").Count.ShouldBe(1);
            cut.Find("[data-testid='fc-projection-failure']").TextContent.ShouldContain(localizer["SectionUpdatingText"].Value);
            cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
            cut.Find("[data-testid='fc-projection-stale-notice']").TextContent.ShouldBe(localizer["Am04Stale"].Value);
            cut.Find(StatusSelector).TextContent.ShouldBe(localizer["SectionUpdatingText"].Value);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RetryDispatcherThrowAlwaysDisposesItsTokenAndFatalFailurePropagates(bool fatal)
    {
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "cached", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        GridViewSnapshot? snapshot = (GridViewSnapshot?)typeof(CounterProjectionView).GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, null);
        string request = (string)typeof(CounterProjectionView).GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [snapshot])!;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(current with {
            LastResultByKey = current.LastResultByKey.SetItem(ViewKey, new LoadedPageResult(99, request, 0, Failed: true, OperatorInitiated: true, Skip: 500, Take: 25)),
        }));
        IDispatcher failing = Substitute.For<IDispatcher>();
        LoadPageAction? dispatched = null;
        failing.When(instance => instance.Dispatch(Arg.Any<object>())).Do(call => {
            dispatched = call.ArgAt<object>(0).ShouldBeOfType<LoadPageAction>();
            if (fatal) { throw (OutOfMemoryException)Activator.CreateInstance(typeof(OutOfMemoryException), "fatal dispatcher")!; }
            throw new InvalidOperationException("dispatcher unavailable");
        });
        typeof(CounterProjectionView).GetProperty("Dispatcher", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(cut.Instance, failing);
        Task? retry = null;
        await cut.InvokeAsync(() => { retry = (Task)typeof(CounterProjectionView).GetMethod("RetryProjectionAsync", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, null)!; });
        if (fatal) { await Should.ThrowAsync<OutOfMemoryException>(() => retry!); }
        else { await retry!.ConfigureAwait(true); }
        typeof(CounterProjectionView).GetField("_failedRetryCancellation", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance).ShouldBeNull();
        dispatched.ShouldNotBeNull();
        Should.Throw<ObjectDisposedException>(() => _ = dispatched.CancellationToken.WaitHandle);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PrimaryRetrySuccessThroughGeneratedReducersClearsFailureAndSpeaksLoadedOnce(bool terminalDisconnection)
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.Configure<FcShellOptions>(options => options.ProjectionFallbackPollingIntervalSeconds = 0);
        await InitializeStoreAsync();
        if (terminalDisconnection)
        {
            Services.GetRequiredService<IProjectionConnectionState>()
                .Apply(new ProjectionConnectionTransition(ProjectionConnectionStatus.Disconnected, "Closed"));
        }
        CounterProjection row = new() { Id = "cached-retry-row", Count = 1 };
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("failed-primary", "This section is being updated") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull());
        List<string> spoken = [];
        ISurfaceAnnouncementCoordinator coordinator = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        using IDisposable speech = coordinator.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        List<CounterProjectionLoadRequestedAction> requests = [];
        actions.SubscribeToAction<CounterProjectionLoadRequestedAction>(owner, requests.Add);
        try
        {
            cut.Find("[data-testid='fc-projection-failure'] fluent-button, [data-testid='fc-projection-failure'] button").Click();
            CounterProjectionLoadRequestedAction retry = requests.Single();
            retry.OperatorInitiated.ShouldBeTrue();
            if (!terminalDisconnection)
            {
                // With retained rows, withdrawing failure first reveals the stale candidate.
                time.Advance(TimeSpan.FromMilliseconds(250));
                cut.WaitForAssertion(() => spoken.ShouldBe(["Data may be out of date.", "Loading counters."]));
            }
            Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items!.Single().Id.ShouldBe(row.Id);
            CounterProjection refreshed = new() { Id = row.Id, Count = 2 };
            await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction(retry.CorrelationId, [refreshed]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
            cut.WaitForAssertion(() => cut.FindAll("[data-testid='fc-projection-failure']").ShouldBeEmpty());
            Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items!.Single().Count.ShouldBe(refreshed.Count);
            cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
            if (terminalDisconnection)
            {
                cut.Find("[data-testid='fc-projection-stale-notice']").ShouldNotBeNull();
                return;
            }

            // The same operator request yields a second result. An identical
            // replay and a render must neither flush nor extend its trailing window.
            time.Advance(TimeSpan.FromMilliseconds(120));
            CounterProjectionLoadedAction final = new(retry.CorrelationId, [refreshed, new CounterProjection { Id = "last-row" }])
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" };
            await cut.InvokeAsync(() => dispatcher.Dispatch(final));
            Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items![^1].Id.ShouldBe("last-row");
            time.Advance(TimeSpan.FromMilliseconds(100));
            await cut.InvokeAsync(() => dispatcher.Dispatch(final));
            cut.Render();
            time.Advance(TimeSpan.FromMilliseconds(149));
            spoken.ShouldBe(["Data may be out of date.", "Loading counters."]);
            time.Advance(TimeSpan.FromMilliseconds(1));
            cut.WaitForAssertion(() => cut.Find(StatusSelector).TextContent.ShouldBe("counters loaded."));
            coordinator.ShouldBeOfType<SurfaceAnnouncementCoordinator>().IsCurrent("projection:" + ViewKey, "load:" + retry.CorrelationId, "data:" + retry.CorrelationId + "|2").ShouldBeTrue();
            await cut.InvokeAsync(() => dispatcher.Dispatch(final));
            cut.Render();
            await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("background")
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
            await cut.InvokeAsync(() => dispatcher.Dispatch(final with { CorrelationId = "background" }));
            Services.GetRequiredService<IState<CounterProjectionState>>().Value.IsLoading.ShouldBeFalse();
            time.Advance(TimeSpan.FromMilliseconds(500));
            spoken.ShouldBe(["Data may be out of date.", "Loading counters.", "counters loaded."]);
            requests.Count.ShouldBe(2);
            requests[^1].OperatorInitiated.ShouldBeFalse();
            cut.FindAll("[data-testid='fc-projection-stale-notice']").ShouldBeEmpty();
        }
        finally
        {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisposedGeneratedGridWithdrawsOnlyItsLoadingOrFailure(bool failure)
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("abandoned", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        if (failure)
        {
            await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadFailedAction("abandoned", "This section is being updated") { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
            cut.WaitForAssertion(() => cut.Find(StatusSelector).TextContent.ShouldBe("This section is being updated"));
        }
        await cut.Instance.DisposeAsync();
        time.Advance(TimeSpan.FromMilliseconds(250));
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        typeof(CounterProjectionView).GetMethod("AnnounceProjectionState", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, null);
        time.Advance(TimeSpan.FromMilliseconds(250));
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        IRenderedComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus> remountedStatus =
            Render<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus>(p => p.Add(c => c.Surface, "projection:" + ViewKey));
        remountedStatus.Find(StatusSelector).TextContent.ShouldBeEmpty();
        announcements.Announce("projection:" + ViewKey, "other-owner", "result", "Other owner remains", immediate: true);
        await cut.Instance.DisposeAsync();
        announcements.Current("projection:" + ViewKey).ShouldBe("Other owner remains");
    }

    [Fact]
    public async Task GridRemountRetainsGenerationCachesAndFailedRetryThenRejectsOldCriteriaIncludingAba()
    {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "retained-row", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        IRenderedComponent<CounterProjectionView> first = Render<CounterProjectionView>();
        string identity = ProjectionRequestIdentity(first);
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        pages.RestoreState(initial with {
            ActiveRequestIdentityByView = initial.ActiveRequestIdentityByView.SetItem(ViewKey, identity),
            ActiveRequestGenerationByView = initial.ActiveRequestGenerationByView.SetItem(ViewKey, 7),
            PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
            ResultsByPage = initial.ResultsByPage.SetItem((ViewKey, 500), new LoadedPageResult(700, identity, 0, Failed: true, OperatorInitiated: true, Skip: 500, Take: 25)),
        });
        await first.Instance.DisposeAsync();
        IRenderedComponent<CounterProjectionView> remounted = Render<CounterProjectionView>();
        List<LoadPageAction> requests = [];
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        actions.SubscribeToAction<LoadPageAction>(owner, action => {
            requests.Add(action);
            LoadedPageState state = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            pages.RestoreState(LoadedPageReducers.ReduceLoadPage(state, action));
            action.Completion.TrySetResult(new object[] { row });
        });
        try
        {
            await RequestGeneratedPage(remounted);
            requests.Last().RequestGeneration.ShouldBe(7);
            LoadedPageState preserved = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            preserved.PagesByKey[(ViewKey, 0)].Single().ShouldBe(row);
            preserved.ResultsByPage[(ViewKey, 500)].Failed.ShouldBeTrue();
            remounted.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull();
            DataGridNavigationState originalNavigation = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            GridViewSnapshot changed = new(0, ImmutableDictionary<string, string>.Empty.Add("Id", "different"), null, false, null, null, DateTimeOffset.UtcNow);
            await remounted.InvokeAsync(() => navigation.RestoreState(originalNavigation with { ViewStates = originalNavigation.ViewStates.SetItem(ViewKey, changed) }));
            await RequestGeneratedPage(remounted);
            requests.Last().RequestGeneration.ShouldBe(8);
            Services.GetRequiredService<IState<LoadedPageState>>().Value.ResultsByPage.ShouldBeEmpty();
            await remounted.InvokeAsync(() => navigation.RestoreState(originalNavigation));
            await RequestGeneratedPage(remounted);
            requests.Last().RequestGeneration.ShouldBe(9);
            requests.Last().RequestIdentity.ShouldBe(identity);
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            var monitor = Substitute.For<Microsoft.Extensions.Options.IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>();
            monitor.CurrentValue.Returns(new Hexalith.FrontComposer.Shell.Options.FcShellOptions());
            LoadedPageReducers reducers = new(monitor, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoadedPageReducers>.Instance);
            reducers.ReduceLoadPageSucceeded(current, new LoadPageSucceededAction(ViewKey, 0, ["old"], 1, 0) {
                RequestIdentity = identity, RequestGeneration = 7,
            }).ShouldBeSameAs(current);
        }
        finally
        {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    [Fact]
    public async Task CoMountedAwayAndBackResynchronizesSurvivingPageProvider()
    {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "current-row", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        IRenderedComponent<CounterProjectionView> survivor = Render<CounterProjectionView>();
        IRenderedComponent<CounterProjectionView> changing = Render<CounterProjectionView>();
        string originalIdentity = ProjectionRequestIdentity(survivor);
        List<LoadPageAction> requests = [];
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        object owner = new();
        actions.SubscribeToAction<LoadPageAction>(owner, action => {
            requests.Add(action);
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            pages.RestoreState(LoadedPageReducers.ReduceLoadPage(current, action));
            action.Completion.TrySetResult(new object[] { row });
        });
        try
        {
            await RequestGeneratedPage(survivor);
            long firstGeneration = requests.Last().RequestGeneration!.Value;
            DataGridNavigationState originalNavigation = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            GridViewSnapshot changed = new(0, ImmutableDictionary<string, string>.Empty.Add("Id", "different"),
                null, false, null, null, DateTimeOffset.UtcNow);
            await changing.InvokeAsync(() => navigation.RestoreState(originalNavigation with {
                ViewStates = originalNavigation.ViewStates.SetItem(ViewKey, changed),
            }));
            await RequestGeneratedPage(changing);
            requests.Last().RequestGeneration.ShouldBe(firstGeneration + 1);
            await changing.InvokeAsync(() => navigation.RestoreState(originalNavigation));
            await RequestGeneratedPage(changing);
            requests.Last().RequestGeneration.ShouldBe(firstGeneration + 2);

            await RequestGeneratedPage(survivor);
            requests.Last().RequestIdentity.ShouldBe(originalIdentity);
            requests.Last().RequestGeneration.ShouldBe(firstGeneration + 2);
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            current.ActiveRequestGenerationByView[ViewKey].ShouldBe(firstGeneration + 2);
            requests.Last().Completion.Task.IsCompletedSuccessfully.ShouldBeTrue();
            LoadedPageReducers.ReduceLoadPage(current, requests[0] with {
                Completion = new TaskCompletionSource<object>(),
            }).ShouldBeSameAs(current);
        }
        finally
        {
            actions.UnsubscribeFromAllActions(owner);
        }
    }

    [Fact]
    public async Task BackgroundFailedLaneKeepsCachedGridStaleAcrossOtherPageSuccess()
    {
        await InitializeStoreAsync();
        CounterProjection row = new() { Id = "cached-background", Count = 1 };
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initial = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(initial with { PagesByKey = initial.PagesByKey.SetItem((ViewKey, 0), [row]),
            StalePages = initial.StalePages.Add((ViewKey, 0)), }));
        cut.Find("[data-testid='fc-projection-stale-notice']").ShouldNotBeNull();
        var monitor = Substitute.For<Microsoft.Extensions.Options.IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>();
        monitor.CurrentValue.Returns(new Hexalith.FrontComposer.Shell.Options.FcShellOptions());
        LoadedPageReducers reducers = new(monitor, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoadedPageReducers>.Instance);
        LoadedPageState stale = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(reducers.ReduceLoadPageSucceeded(stale, new LoadPageSucceededAction(ViewKey, 500, [row], 501, 0))));
        cut.Find("[data-testid='fc-projection-stale-notice']").ShouldNotBeNull();
        LoadedPageState unrelated = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(reducers.ReduceLoadPageSucceeded(unrelated, new LoadPageSucceededAction(ViewKey, 0, [row], 501, 0))));
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='fc-projection-stale-notice']").ShouldBeEmpty());
    }

    private static string ProjectionRequestIdentity(IRenderedComponent<CounterProjectionView> cut)
    {
        object? snapshot = typeof(CounterProjectionView).GetMethod("CurrentGridSnapshot", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, null);
        return (string)typeof(CounterProjectionView).GetMethod("PageRequestIdentity", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [snapshot])!;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GridDisposalWithdrawsPrimaryAndPageLoadedOrEmptyResults(bool pageResult, bool empty)
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        if (pageResult && empty)
        {
            DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
            DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(current with { ViewStates = current.ViewStates.SetItem(ViewKey,
                new GridViewSnapshot(0, ImmutableDictionary<string, string>.Empty.Add("Id", "missing"), null, false, null, null, time.GetUtcNow())) });
        }
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        CounterProjection row = new() { Id = "owned-row", Count = 1 };
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("owned-primary", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("owned-primary", empty && !pageResult ? [] : [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        if (pageResult)
        {
            LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            string request = ProjectionRequestIdentity(cut);
            LoadedPageResult result = new(900, request, empty ? 0 : 1, Failed: false, OperatorInitiated: true);
            await cut.InvokeAsync(() => pages.RestoreState(current with {
                ActiveRequestIdentityByView = current.ActiveRequestIdentityByView.SetItem(ViewKey, request),
                LastResultByKey = current.LastResultByKey.SetItem(ViewKey, result),
                ResultsByPage = current.ResultsByPage.SetItem((ViewKey, 0), result),
            }));
        }
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        if (empty) { announcements.Current("projection:" + ViewKey).ShouldNotBeEmpty(); }
        await cut.Instance.DisposeAsync();
        time.Advance(TimeSpan.FromMilliseconds(250));
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        IRenderedComponent<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus> replacement =
            Render<Hexalith.FrontComposer.Shell.Components.Rendering.FcSurfaceStatus>(p => p.Add(c => c.Surface, "projection:" + ViewKey));
        replacement.Find(StatusSelector).TextContent.ShouldBeEmpty();
        announcements.Announce("projection:" + ViewKey, "another-owner", "current", "Other owner remains", immediate: true);
        await cut.Instance.DisposeAsync();
        announcements.Current("projection:" + ViewKey).ShouldBe("Other owner remains");
    }

    [Fact]
    public async Task NewPrimaryLoadWithdrawsItsPreviouslyQueuedSuccessWithoutCancellingAnotherOwner()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("first", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        dispatcher.Dispatch(new CounterProjectionLoadedAction("first", [new CounterProjection { Id = "cached", Count = 1 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, spoken.Add);
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("replacement", true) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        time.Advance(TimeSpan.FromMilliseconds(250));
        spoken.ShouldNotContain("counters loaded.");
        cut.Find(StatusSelector).TextContent.ShouldBe("Loading counters.");
    }

    [Fact]
    public async Task FailedEligibleBackgroundReadThroughRegisteredStoreLabelsMountedCachedRowsStale()
    {
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly).ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        CounterProjection row = new() { Id = "real-store-cached", Count = 1 };
        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [row]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string request = ProjectionRequestIdentity(cut);
        dispatcher.Dispatch(new LoadPageSucceededAction(ViewKey, 0, [row], 1, 0) { RequestIdentity = request });
        IState<LoadedPageState> pages = Services.GetRequiredService<IState<LoadedPageState>>();
        pages.Value.PagesByKey[(ViewKey, 0)].Single().ShouldBe(row);
        pages.Value.StalePages.ShouldBeEmpty();
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ProjectionPageResult>(new IOException("sensitive backend detail")));
        ProjectionFallbackRefreshScheduler scheduler = new(Services.GetRequiredService<IProjectionConnectionState>(), loader,
            dispatcher, pages, Services.GetRequiredService<IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>(),
            NullLogger<ProjectionFallbackRefreshScheduler>.Instance);
        using IDisposable lane = scheduler.RegisterLane(new(ViewKey, "Counter.Domain.CounterProjection", "test-tenant", 0, 25,
            ImmutableDictionary<string, string>.Empty, null, false, null));
        ProjectionReconciliationRefreshResult result = await scheduler.TriggerReconciliationOnceAsync(1, Xunit.TestContext.Current.CancellationToken);
        result.RefreshedCount.ShouldBe(0);
        result.FailedViewKeys.ShouldBe([ViewKey]);
        cut.WaitForAssertion(() => {
            pages.Value.StalePages.ShouldContain((ViewKey, 0));
            pages.Value.PagesByKey[(ViewKey, 0)].Single().ShouldBe(row);
            cut.Find("[data-testid='fc-projection-stale-notice']").TextContent.ShouldContain("Data may be out of date");
            cut.Find("[data-fc-datagrid]").ShouldNotBeNull();
            cut.FindAll("[data-testid='fc-projection-failure']").ShouldBeEmpty();
            cut.Markup.ShouldNotContain("sensitive backend detail");
        });
        pages.Value.ResultsByPage[(ViewKey, 0)].Failed.ShouldBeFalse();
    }

    [Theory]
    [InlineData(false, "No counters available.")]
    [InlineData(true, "No counters match these filters.")]
    public async Task ZeroCountPageBeyondTheFirstOffsetSpeaksEmptyOrFilteredZeroNotLoaded(bool filtered, string expected)
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        if (filtered)
        {
            DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
            DataGridNavigationState navigationState = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(navigationState with
            {
                ViewStates = navigationState.ViewStates.SetItem(ViewKey, new GridViewSnapshot(
                    0, ImmutableDictionary<string, string>.Empty.Add("Id", "missing-row"),
                    null, false, null, null, DateTimeOffset.UnixEpoch)),
            });
        }

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string request = ProjectionRequestIdentity(cut);
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(current with
        {
            LastResultByKey = current.LastResultByKey.SetItem(ViewKey,
                new LoadedPageResult(8, request, 0, Failed: false, OperatorInitiated: true, Skip: 500, Take: 25)),
        }));

        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBe(expected));
        cut.FindAll(".fc-projection-empty-placeholder").Count.ShouldBe(filtered ? 0 : 1);
        spoken.ShouldBe([expected]);
        spoken.ShouldNotContain("counters loaded.");
    }

    [Fact]
    public async Task BackgroundRowsRetireEmptySpeechAndKeepPendingLoadedAnnouncement()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string request = ProjectionRequestIdentity(cut);
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();

        async Task Publish(LoadedPageResult result)
        {
            LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            await cut.InvokeAsync(() => pages.RestoreState(current with
            {
                LastResultByKey = current.LastResultByKey.SetItem(ViewKey, result),
            })).ConfigureAwait(true);
        }

        await Publish(new LoadedPageResult(1, request, 0, Failed: false, OperatorInitiated: true));
        time.Advance(TimeSpan.FromMilliseconds(250));
        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBe("No counters available."));

        await Publish(new LoadedPageResult(2, request, 1, Failed: false, OperatorInitiated: false));
        time.Advance(TimeSpan.FromMilliseconds(250));
        announcements.Current("projection:" + ViewKey).ShouldBeEmpty();
        spoken.ShouldBe(["No counters available."]);

        await Publish(new LoadedPageResult(3, request, 1, Failed: false, OperatorInitiated: true));
        await Publish(new LoadedPageResult(4, request, 1, Failed: false, OperatorInitiated: false));
        time.Advance(TimeSpan.FromMilliseconds(250));
        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBe("counters loaded."));
        spoken.Count(message => message == "counters loaded.").ShouldBe(1);
    }

    [Fact]
    public async Task BackgroundProjectionLoadOverSettledPageKeepsPendingLoadedSpeech()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        string request = ProjectionRequestIdentity(cut);
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        await cut.InvokeAsync(() => pages.RestoreState(current with
        {
            LastResultByKey = current.LastResultByKey.SetItem(ViewKey, new LoadedPageResult(1, request, 1, Failed: false, OperatorInitiated: true)),
        }));

        await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadRequestedAction("background", false)
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        }));
        time.Advance(TimeSpan.FromMilliseconds(250));

        cut.WaitForAssertion(() => announcements.Current("projection:" + ViewKey).ShouldBe("counters loaded."));
        spoken.ShouldBe(["counters loaded."]);
    }

    [Fact]
    public async Task OffThreadResultAnnouncesAndCancelsOnTheRendererDispatcher()
    {
        RendererThreadAnnouncementCoordinator recorder = new(new SurfaceAnnouncementCoordinator(TimeProvider.System));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        Services.Replace(ServiceDescriptor.Singleton<ISurfaceAnnouncementCoordinator>(recorder));
        await InitializeStoreAsync();
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        SynchronizationContext renderer = null!;
        await cut.InvokeAsync(() =>
        {
            renderer = SynchronizationContext.Current!;
            dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("renderer-load", true)
            {
                ScopeTenantId = "test-tenant",
                ScopeUserId = "test-user",
            });
        });
        recorder.Reset();
        await Task.Factory.StartNew(
            () => dispatcher.Dispatch(new CounterProjectionLoadedAction("renderer-load",
                [new CounterProjection { Id = "off-thread", Count = 1 }])
            {
                ScopeTenantId = "test-tenant",
                ScopeUserId = "test-user",
            }),
            CancellationToken.None,
            TaskCreationOptions.None,
            TaskScheduler.Default);
        cut.WaitForAssertion(() =>
        {
            recorder.AnnounceCount.ShouldBeGreaterThan(0);
            recorder.CancelCount.ShouldBeGreaterThan(0);
            recorder.Contexts.ShouldAllBe(context => ReferenceEquals(context, renderer));
        });
    }

    [Fact]
    public async Task MalformedCachedPageKeepsMountedGridAndLocalizedRetry()
    {
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
            _ = Services.Configure<Hexalith.FrontComposer.Shell.Options.FcShellOptions>(options => options.VirtualizationServerSideThreshold = 50);
            IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
            CounterProjection accepted = new() { Id = "accepted-page-row", Count = 21 };
            CounterProjection recovered = new() { Id = "recovered-page-row", Count = 22 };
            ProjectionPageResult response = new([accepted], 1, "validator");
            loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
                Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
                Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult(response));
            Services.Replace(ServiceDescriptor.Singleton(loader));
            _ = Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
                .ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
            _ = Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
            await InitializeStoreAsync();
            Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
                Enumerable.Range(0, 50).Select(index => new CounterProjection { Id = $"seed-row-{index}" }).ToArray())
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
            IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();
            IRenderedComponent<Microsoft.FluentUI.AspNetCore.Components.FluentDataGrid<CounterProjection>> grid =
                cut.FindComponent<Microsoft.FluentUI.AspNetCore.Components.FluentDataGrid<CounterProjection>>();
            cut.WaitForAssertion(() => cut.Markup.ShouldContain(accepted.Id));

            response = new([new CounterProjection { Id = "malformed-page-row" }], -1, "validator", IsNotModified: true);
            await cut.InvokeAsync(() => grid.Instance.RefreshDataAsync(force: true));

            const string failure = "[data-testid='fc-projection-failure']";
            const string retry = "[data-testid='fc-projection-failure'] fluent-button, [data-testid='fc-projection-failure'] button";
            cut.WaitForAssertion(() =>
            {
                cut.Find(failure).TextContent.ShouldContain("Les données n’ont pas pu être chargées.");
                cut.Find(retry).TextContent.Trim().ShouldBe("Réessayer");
                cut.Markup.ShouldContain(accepted.Id);
                cut.Markup.ShouldNotContain("malformed-page-row");
            });

            response = new([recovered], 1, "new-validator");
            cut.Find(retry).Click();
            cut.WaitForAssertion(() =>
            {
                cut.FindAll(failure).ShouldBeEmpty();
                Services.GetRequiredService<IState<LoadedPageState>>().Value.PagesByKey[(ViewKey, 0)]
                    .ShouldBe([recovered]);
            });

            // Identity can change before the page-state scope reset arrives. The mounted
            // provider must not reuse a cache that is still stamped for the previous user.
            IState<LoadedPageState> pages = Services.GetRequiredService<IState<LoadedPageState>>();
            long priorScope = pages.Value.ScopeGeneration;
            TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<
                Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>();
            scope.UserId = "user-b";
            Services.GetRequiredService<IUserContextAccessor>().UserId.Returns("user-b");
            response = new([new CounterProjection { Id = "malformed-page-row" }], -1, "validator", IsNotModified: true);
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> afterSwitch = default;
            await cut.InvokeAsync(() => afterSwitch = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
            (await afterSwitch.ConfigureAwait(true)).Items.ShouldBeEmpty();
            pages.Value.FailureByKey[ViewKey].ShouldBe("Les données n’ont pas pu être chargées.");
            pages.Value.ScopeGeneration.ShouldBe(priorScope);
            pages.Value.PagesByKey[(ViewKey, 0)].ShouldBe([recovered]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    [Fact]
    public async Task CachedFallbackPagesRenderInOffsetOrderWhenTheProjectionFailed()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadFailedAction("failed-order", "SectionUpdatingText")
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState current = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        CounterProjection later = new() { Id = "offset-three", Count = 3 };
        CounterProjection earlier = new() { Id = "offset-zero", Count = 0 };
        await cut.InvokeAsync(() => pages.RestoreState(current with
        {
            PagesByKey = current.PagesByKey
                .Add((ViewKey, 3), [later])
                .Add((ViewKey, 0), [earlier]),
        }));

        cut.WaitForAssertion(() =>
        {
            string markup = cut.Markup;
            int zero = markup.IndexOf("offset-zero", StringComparison.Ordinal);
            int three = markup.IndexOf("offset-three", StringComparison.Ordinal);
            zero.ShouldBeGreaterThanOrEqualTo(0);
            three.ShouldBeGreaterThan(zero);
        });
    }

    private static async Task RequestGeneratedPage(IRenderedComponent<CounterProjectionView> cut)
    {
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> pending = default;
        await cut.InvokeAsync(() => pending = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(cut.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!).ConfigureAwait(true);
        _ = await pending.ConfigureAwait(true);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 0)]
    [InlineData(50, 101)]
    public async Task GeneratedProvider_ChangingOffsetTotal_KeepsSpeechAndEmptyStateTogether(int secondSkip, int finalTotal)
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        List<int> calls = [];
        int total = 101;
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(c =>
            {
                calls.Add(c.ArgAt<int>(1));
                if (c.ArgAt<string?>(6) is null)
                {
                    return Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = "restored-from-provider" }], 1, null));
                }
                return Task.FromResult(new ProjectionPageResult(total == 0 ? [] : [new CounterProjection { Id = "row-2" }], total, null));
            });
        Services.Replace(ServiceDescriptor.Singleton(loader));
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
            .ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            Enumerable.Range(0, secondSkip == 0 ? 1 : 500).Select(index => new CounterProjection { Id = $"row-{index}" }).ToArray())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "row"),
            null, false, null, null, DateTimeOffset.UtcNow);
        DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        await cut.InvokeAsync(() => navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) }));
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);
        async Task ReadAsync(int skip)
        {
            var request = new Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>
                { StartIndex = skip, Count = 50, CancellationToken = Xunit.TestContext.Current.CancellationToken };
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> task = default;
            await cut.InvokeAsync(() => task = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, [request])!).ConfigureAwait(true);
            (await task.AsTask().WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true)).TotalItemCount.ShouldBe(total);
            cut.Render();
        }

        int initialCalls = calls.Count;
        await ReadAsync(0);
        cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldBe("101 counters");
        total = finalTotal;
        await ReadAsync(secondSkip);
        calls.Skip(initialCalls).ShouldBe([0, secondSkip]);
        writes.Count(s => s == "No counters match these filters.").ShouldBe(total == 0 ? 1 : 0);
        cut.FindAll("[data-testid='fc-filter-empty-state']").Count.ShouldBe(total == 0 ? 1 : 0);

        if (secondSkip == 0)
        {
            // With a seed smaller than the virtualization threshold, Reset still reads the unfiltered provider.
            await cut.InvokeAsync(() => navigation.RestoreState(nav));
            await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
            cut.WaitForAssertion(() => cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem()
                .TextContent.ShouldContain("restored-from-provider"));
        }
    }

    [Fact]
    public async Task RestoredSearch_BeforeFirstResult_OmitsNoMatchFeedback()
    {
        await InitializeStoreAsync();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "missing"),
            null, false, null, null, DateTimeOffset.UtcNow);
        navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) });

        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        writes.ShouldNotContain("No counters match these filters.");
    }

    [Fact]
    public async Task ReloadedCapTrimsAnAlreadyLocalGrid()
    {
        Services.Configure<FcShellOptions>(options => options.VirtualizationServerSideThreshold = 1000);
        var monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(new FcShellOptions { VirtualizationServerSideThreshold = 1000 });
        Services.AddSingleton(monitor);
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("initial",
            Enumerable.Range(0, 501).Select(i => new CounterProjection { Id = $"row-{i}" }).ToArray())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await ExpandRowAsync(cut, "row-500");
        cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("row-500");

        monitor.CurrentValue.Returns(new FcShellOptions { VirtualizationServerSideThreshold = 250, MaxUnfilteredItems = 500 });
        cut.Render();
        cut.Find("[data-testid='fc-max-items-cap-notice']").TextContent.ShouldContain("500");
        cut.Find(".fc-expand-in-row-detail").InnerHtml.Trim().ShouldBeEmpty();
        cut.FindComponent<Microsoft.FluentUI.AspNetCore.Components.FluentDataGrid<CounterProjection>>()
            .Instance.Items.ShouldNotBeNull().Count().ShouldBe(500);
    }

    /// <summary>A settled empty page replaces the local row on every mount, with creation gated by authorization.</summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(2, false)]
    public Task EmptyFallbackAfterSingleLocalRowShowsCreationLink(int mounts, bool authorized)
        => VerifyEmptyFallbackAsync(mounts, authorized, [new CounterProjection { Id = "single-result" }]);

    /// <summary>An empty background read preserves the creation link and avoids replaying AM-02.</summary>
    [Fact]
    public Task EmptyFallbackPreservesLocalPlaceholderUntilRowsReturn()
        => VerifyEmptyFallbackAsync(1, true, []);

    private async Task VerifyEmptyFallbackAsync(int mounts, bool authorized, CounterProjection[] localRows)
    {
        const string createRoute = "/commands/Counter/CreateCounterCommand";
        const string empty = "No counters available.";
        const string counts = ".fc-row-count, .fc-projection-subtitle";
        const string rows = "tbody tr.fluent-data-grid-row";
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        var auth = AddAuthorization();
        if (authorized) { auth.SetAuthorized("test-user"); }
        else { auth.SetNotAuthorized(); }

        ProjectionPageResult response = new([new CounterProjection { Id = "initial" }], 501, null);
        await InitializePagedGridAsync(_ => Task.FromResult(response), useFallback: true).ConfigureAwait(true);
        Services.GetRequiredService<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>()
            .Resolve(typeof(CounterProjection)).Returns(new Hexalith.FrontComposer.Shell.Services.EmptyStateCta(
                "Counter.Domain.CreateCounterCommand", "Create Counter", createRoute));
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { writes.Add(message); }
        });
        var views = Enumerable.Range(0, mounts).Select(_ => Render<CounterProjectionView>()).ToArray();
        foreach (var view in views)
        {
            await FillGridViewportAsync<CounterProjection>(view).ConfigureAwait(true);
            view.FindAll(counts).ShouldHaveSingleItem().TextContent.ShouldBe("501 counters");
        }

        void VerifyEmptyViews()
        {
            foreach (var view in views)
            {
                view.Markup.ShouldNotContain("single-result");
                view.FindAll(rows).ShouldBeEmpty();
                view.FindAll(counts).ShouldBeEmpty();
                view.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
                var placeholder = view.FindAll(".fc-projection-empty-placeholder").ShouldHaveSingleItem();
                var links = placeholder.QuerySelectorAll(".fc-projection-empty-placeholder-cta");
                if (authorized)
                {
                    var link = links.ShouldHaveSingleItem();
                    link.GetAttribute("href").ShouldBe(createRoute);
                    link.TextContent.ShouldContain("Create Counter");
                }
                else
                {
                    links.ShouldBeEmpty();
                }
            }
            views.SelectMany(view => view.FindAll(StatusSelector)).ShouldHaveSingleItem().TextContent.ShouldBe(empty);
        }

        var cut = views[0];
        string request = ProjectionRequestIdentity(cut);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("empty", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" })).ConfigureAwait(true);
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("empty", localRows)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" })).ConfigureAwait(true);
        if (localRows.Length == 0)
        {
            cut.Find(".fc-projection-empty-placeholder-cta").GetAttribute("href").ShouldBe(createRoute);
            writes.Count(message => message == empty).ShouldBe(1);
        }
        else
        {
            foreach (var view in views)
            {
                await FillGridViewportAsync<CounterProjection>(view).ConfigureAwait(true);
                view.FindAll(rows).ShouldHaveSingleItem().TextContent.ShouldContain("single-result");
                view.FindAll(counts).ShouldHaveSingleItem().TextContent.ShouldStartWith("1 ");
            }
            writes.Count(message => message == empty).ShouldBe(0);
        }

        // Flush the operator load separately so no background read can earn its AM-03.
        time.Advance(TimeSpan.FromMilliseconds(250));
        writes.ShouldBe([localRows.Length == 0 ? empty : "counters loaded."]);
        string[] expected = localRows.Length == 0 ? [empty] : ["counters loaded.", empty];
        var scheduler = Services.GetRequiredService<IProjectionFallbackRefreshScheduler>();
        response = new([], 0, null);
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            var result = await scheduler.TriggerReconciliationOnceAsync(attempt, Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
            result.RefreshedCount.ShouldBe(1);
            var page = Services.GetRequiredService<IState<LoadedPageState>>().Value.LastResultByKey[ViewKey];
            page.RequestIdentity.ShouldBe(request);
            page.TotalCount.ShouldBe(0);
            foreach (var view in views) { view.Render(); }
            time.Advance(TimeSpan.FromMilliseconds(250));
            writes.ShouldBe(expected);
            VerifyEmptyViews();
        }

        response = new([new CounterProjection { Id = "remote-recovery" }], 1, null);
        var recovered = await scheduler.TriggerReconciliationOnceAsync(3, Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        recovered.RefreshedCount.ShouldBe(1);
        foreach (var view in views)
        {
            await FillGridViewportAsync<CounterProjection>(view).ConfigureAwait(true);
            view.FindAll(rows).ShouldHaveSingleItem().TextContent.ShouldContain("remote-recovery");
            view.FindAll(counts).ShouldHaveSingleItem().TextContent.ShouldBe("1 counters");
            view.Markup.ShouldNotContain("single-result");
            view.FindAll(".fc-projection-empty-placeholder, .fc-projection-empty-placeholder-cta").ShouldBeEmpty();
        }
        time.Advance(TimeSpan.FromMilliseconds(250));
        writes.ShouldBe(expected);
    }

    [Fact]
    public async Task FreshProviderReloadAfterEmptyFallbackReadsNewRows()
    {
        ProjectionPageResult response = new([new CounterProjection { Id = "initial" }], 501, null);
        await InitializePagedGridAsync(_ => Task.FromResult(response), useFallback: true);
        var cut = Render<CounterProjectionView>();
        await FillGridViewportAsync<CounterProjection>(cut);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        async Task ReloadAsync(string id, CounterProjection[] items)
        {
            await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction(id, true)
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" })).ConfigureAwait(true);
            await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction(id, items)
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" })).ConfigureAwait(true);
        }

        await ReloadAsync("local", [new CounterProjection { Id = "single-result" }]);
        response = new([], 0, null);
        var scheduler = Services.GetRequiredService<IProjectionFallbackRefreshScheduler>();
        var result = await scheduler.TriggerReconciliationOnceAsync(1, Xunit.TestContext.Current.CancellationToken);
        result.RefreshedCount.ShouldBe(1);
        cut.WaitForAssertion(() => cut.FindAll(".fc-projection-empty-placeholder").Count.ShouldBe(1));

        response = new([new CounterProjection { Id = "fresh-provider" }], 1, null);
        await ReloadAsync("large", Enumerable.Range(0, 500).Select(i => new CounterProjection { Id = $"new-{i}" }).ToArray());
        await FillGridViewportAsync<CounterProjection>(cut);
        cut.FindAll(".fc-projection-empty-placeholder").ShouldBeEmpty();
        cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem().TextContent.ShouldContain("fresh-provider");
        cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldBe("1 counters");
    }

    [Fact]
    public async Task ClearAfterDeletionKeepsTheMissingRowExplanationOnAnEmptyProvider()
    {
        const string clear = "[data-testid='fc-expanded-row-hidden-banner-clear']";
        ProjectionPageResult response = new([new CounterProjection { Id = "other" }], 1, null);
        await InitializePagedGridAsync(_ => Task.FromResult(response));
        var navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        var state = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        GridViewSnapshot filter = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "other"),
            null, false, null, null, DateTimeOffset.UtcNow);
        navigation.RestoreState(state with { ViewStates = state.ViewStates.SetItem(ViewKey, filter) });
        var cut = Render<CounterProjectionView>();
        await FillGridViewportAsync<CounterProjection>(cut);
        await ExpandRowAsync(cut, "seed-0");
        string filtered = ProjectionRequestIdentity(cut);

        response = new([], 0, null);
        await cut.Find(clear).ClickAsync(new());
        await FillGridViewportAsync<CounterProjection>(cut);
        var page = Services.GetRequiredService<IState<LoadedPageState>>().Value.LastResultByKey[ViewKey];
        page.RequestIdentity.ShouldNotBe(filtered);
        page.TotalCount.ShouldBe(0);
        cut.FindAll(clear).ShouldBeEmpty();
        var explanation = cut.Find(".fc-expanded-row-hidden-banner-text");
        explanation.TextContent.ShouldBe("The expanded item is not in the current results.");
        explanation.GetAttribute("tabindex").ShouldBe("-1");
        // The provider can render an empty-data row. Neither the old page nor the seed may remain.
        string body = cut.Find("tbody").TextContent;
        body.ShouldNotContain("other");
        body.ShouldNotContain("seed-");
    }

    /// <summary>A successful local reload retires even the first failed page request.</summary>
    [Fact]
    public async Task FreshLocalResultSupersedesAnInitialPageFailure()
    {
        IRenderedComponent<CounterProjectionView> cut = await RenderPagedGridAsync(_ => -1);
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull());
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("recover", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("recover",
            [new CounterProjection { Id = "recovered-local" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));

        cut.FindAll("[data-testid='fc-projection-failure']").ShouldBeEmpty();
        await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
        cut.Markup.ShouldContain("recovered-local");
        cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldStartWith("1 ");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task FreshLocalResultSupersedesAnEarlierPagedRead(bool filtered, bool priorFailure)
    {
        int reads = 0;
        IRenderedComponent<CounterProjectionView> cut = await RenderPagedGridAsync(skip => { reads++; return skip == 50 ? -1 : 501; });
        await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
        cut.Find(".fc-row-count").TextContent.ShouldContain("501 counters");
        async Task FailOffsetAsync()
        {
            var request = new Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>
                { StartIndex = 50, Count = 50, CancellationToken = Xunit.TestContext.Current.CancellationToken };
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> read = default;
            await cut.InvokeAsync(() => read = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [request])!).ConfigureAwait(true);
            _ = await read.ConfigureAwait(true);
            cut.Render();
            cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull();
        }
        if (priorFailure) { await FailOffsetAsync().ConfigureAwait(true); }
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("shrink", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        if (filtered)
        {
            GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "missing"),
                null, false, null, null, DateTimeOffset.UtcNow);
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            await cut.InvokeAsync(() => Services.GetRequiredService<DataGridNavigationFeature>().RestoreState(
                nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) }));
        }
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("shrink",
            filtered ? [] : [new CounterProjection { Id = "single-result" }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        if (filtered)
        {
            cut.Find("[data-testid='fc-filter-empty-state']").TextContent.ShouldContain("No counters match these filters.");
            writes.Count(message => message == "No counters match these filters.").ShouldBe(1);
            int beforeReset = reads;
            await cut.InvokeAsync(() => dispatcher.Dispatch(new FiltersResetAction(ViewKey)));
            Services.GetRequiredService<IState<DataGridNavigationState>>().Value.ViewStates.ShouldNotContainKey(ViewKey);
            await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
            cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
            reads.ShouldBeGreaterThan(beforeReset);
            cut.Markup.ShouldContain("row-0");
            cut.Find(".fc-row-count").TextContent.ShouldContain("501 counters");
            writes.Count(message => message == "No counters match these filters.").ShouldBe(1);
            IRenderedComponent<CounterProjectionView> peer = Render<CounterProjectionView>();
            await FillGridViewportAsync<CounterProjection>(peer).ConfigureAwait(true);
            peer.Markup.ShouldContain("row-0");
            peer.Find(".fc-row-count").TextContent.ShouldContain("501 counters");
        }
        else
        {
            await FillGridViewportAsync<CounterProjection>(cut).ConfigureAwait(true);
            cut.Markup.ShouldContain("single-result");
            cut.FindAll("[data-testid='fc-projection-failure']").ShouldBeEmpty();
            cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldStartWith("1 ");
            IRenderedComponent<CounterProjectionView> peer = Render<CounterProjectionView>();
            peer.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldStartWith("1 ");
            if (priorFailure)
            {
                await FailOffsetAsync().ConfigureAwait(true);
                return;
            }

            LoadedPageState cached = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            TaskCompletionSource<object> completion = new();
            LoadedPageState pending = cached with
            {
                PendingCompletionsByKey = cached.PendingCompletionsByKey.SetItem((ViewKey, 0), completion),
            };
            LoadedPageState revalidated = LoadedPageReducers.ReduceLoadPageNotModified(pending,
                new LoadPageNotModifiedAction(ViewKey, 0, cached.PagesByKey[(ViewKey, 0)], completion)
                    { RequestIdentity = cached.ActiveRequestIdentityByView[ViewKey] });
            await cut.InvokeAsync(() => Services.GetRequiredService<LoadedPageFeature>().RestoreState(revalidated));
            foreach (var grid in new[] { cut, peer })
            {
                await FillGridViewportAsync<CounterProjection>(grid).ConfigureAwait(true);
                grid.Find(".fc-row-count").TextContent.ShouldContain("501 counters");
                grid.Markup.ShouldContain("row-0");
                grid.Markup.ShouldNotContain("single-result");
            }
        }
    }

    [Fact]
    public async Task LocalFilteredGrid_ZeroMatches_AnnouncesAm27OnceAndKeepsFilterControlsMounted()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        dispatcher.Dispatch(new CounterProjectionLoadedAction("seed", [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState navState = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        await cut.InvokeAsync(() => navigation.RestoreState(navState with
        {
            ViewStates = navState.ViewStates.SetItem(ViewKey, new GridViewSnapshot(
                0,
                ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "no-match"),
                null, false, null, null, DateTimeOffset.UtcNow)),
        }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadRequestedAction("filtered-empty", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("filtered-empty", [])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));

        cut.WaitForAssertion(() =>
        {
            cut.FindAll("[role='status']").Count.ShouldBe(1);
            cut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters.");
            spoken.ShouldBe(["No counters match these filters."]);
            var empty = cut.Find("[data-testid='fc-filter-empty-state']");
            empty.GetAttribute("role").ShouldBe("group");
            empty.TextContent.ShouldContain("No counters match these filters.");
            empty.TextContent.ShouldNotContain("all 0");
            cut.Find("[data-testid='fc-filter-reset']").ShouldNotBeNull();
            cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldNotBeNullOrWhiteSpace();
        });

        // Rerender same zero-match result produces zero duplicate AM-27 writes.
        cut.Render();
        spoken.ShouldBe(["No counters match these filters."]);
    }

    private void UseFallbackScheduler(IProjectionPageLoader loader)
        => Services.Replace(ServiceDescriptor.Scoped<IProjectionFallbackRefreshScheduler>(sp => new ProjectionFallbackRefreshScheduler(
            sp.GetRequiredService<IProjectionConnectionState>(), loader, sp.GetRequiredService<IDispatcher>(),
            new FallbackPageState(sp.GetRequiredService<IState<LoadedPageState>>()), sp.GetRequiredService<IOptionsMonitor<FcShellOptions>>(),
            NullLogger<ProjectionFallbackRefreshScheduler>.Instance,
            sp.GetRequiredService<Hexalith.FrontComposer.Shell.Infrastructure.Tenancy.IFrontComposerTenantContextAccessor>(), TimeProvider.System)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LocalBadgeGrid_ZeroMatches_AnnouncesAm27OnceShowsHonestTotalAndReannouncesAfterReset(bool backgroundRead)
    {
        if (backgroundRead)
        {
            IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
            loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
                Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new ProjectionPageResult([new ActionQueueAnnouncementProjection { Id = "background" }], 1, null)));
            UseFallbackScheduler(loader);
        }
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(ActionQueueAnnouncementProjectionFeature),
            typeof(ActionQueueAnnouncementProjectionReducers), typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(FallbackPageReducer)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        string aqViewKey = "Tickets:" + typeof(ActionQueueAnnouncementProjection).FullName;
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + aqViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        ActionQueueAnnouncementProjection[] rows = [
            new() { Id = "open-1", Status = StatusOverviewAnnouncementState.Open },
            new() { Id = "open-2", Status = StatusOverviewAnnouncementState.Open },
        ];
        dispatcher.Dispatch(new ActionQueueAnnouncementProjectionLoadedAction("seed", rows)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<ActionQueueAnnouncementProjectionView> cut = Render<ActionQueueAnnouncementProjectionView>();

        if (backgroundRead)
        {
            var scheduler = Services.GetRequiredService<IProjectionFallbackRefreshScheduler>();
            var result = await scheduler.TriggerReconciliationOnceAsync(1, Xunit.TestContext.Current.CancellationToken);
            result.RefreshedCount.ShouldBe(1, result.ToString());
            LoadedPageState pages = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            pages.ActiveRequestIdentityByView.ContainsKey(aqViewKey).ShouldBeFalse();
            pages.LastResultByKey[aqViewKey].RequestIdentity.ShouldBeEmpty();
        }

        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        void SetStatusFilter(string? slot)
        {
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(slot is null
                ? nav with { ViewStates = nav.ViewStates.Remove(aqViewKey) }
                : nav with
                {
                    ViewStates = nav.ViewStates.SetItem(aqViewKey, new GridViewSnapshot(
                        0,
                        ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.StatusKey, slot),
                        null, false, null, null, DateTimeOffset.UtcNow)),
                });
        }

        await cut.InvokeAsync(() => SetStatusFilter("Neutral"));
        cut.WaitForAssertion(() =>
        {
            cut.FindAll("[role='status']").Count.ShouldBe(1);
            cut.Find(StatusSelector).TextContent.ShouldContain("match these filters");
            spoken.Count.ShouldBe(1);
            cut.Find("[data-testid='fc-status-filter-chips']").ShouldNotBeNull();
            var empty = cut.Find("[data-testid='fc-filter-empty-state']");
            empty.GetAttribute("role").ShouldBe("group");
            empty.TextContent.ShouldContain("2");
            cut.Find("[data-testid='fc-filter-reset']").ShouldNotBeNull();
        });

        // Rerender stays silent.
        cut.Render();
        spoken.Count.ShouldBe(1);

        // Reset restores rows; reapplying announces AM-27 once more.
        await cut.InvokeAsync(() => SetStatusFilter(null));
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty());
        await cut.InvokeAsync(() => SetStatusFilter("Neutral"));
        cut.WaitForAssertion(() => spoken.Count.ShouldBe(2));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PagedFilteredZero_DeduplicatesEquivalentWhitespaceAndDuplicateResults_ReannouncesAfterReset(bool remount)
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        async Task ApplyFilteredZeroAsync(string query, long pageIdentity)
        {
            GridViewSnapshot snapshot = new(0,
                ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, query),
                null, false, null, null, DateTimeOffset.UtcNow);
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            await cut.InvokeAsync(() => navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) })).ConfigureAwait(true);
            string request = ProjectionRequestIdentity(cut);
            LoadedPageState pageState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageResult result = new(pageIdentity, request, 0, Failed: false, OperatorInitiated: true);
            await cut.InvokeAsync(() => pages.RestoreState(pageState with
            {
                ActiveRequestIdentityByView = pageState.ActiveRequestIdentityByView.SetItem(ViewKey, request),
                LastResultByKey = pageState.LastResultByKey.SetItem(ViewKey, result),
                LastSuccessfulPrimaryByView = pageState.LastSuccessfulPrimaryByView.SetItem(ViewKey, result),
            })).ConfigureAwait(true);
        }

        await ApplyFilteredZeroAsync("no-match", 1);
        cut.WaitForAssertion(() => spoken.ShouldBe(["No counters match these filters."]));
        string firstSettled = cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldNotBeNull();

        // Duplicate paged zero result for the same filter stays silent.
        await ApplyFilteredZeroAsync("no-match", 2);
        spoken.ShouldBe(["No counters match these filters."]);

        // Equivalent whitespace-variant filter stays silent.
        await ApplyFilteredZeroAsync("  no-match  ", 3);
        spoken.ShouldBe(["No counters match these filters."]);
        cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldBe(firstSettled);

        // Reset restores rows; reapplying announces AM-27 once more.
        DataGridNavigationState navReset = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        await cut.InvokeAsync(() => navigation.RestoreState(navReset with { ViewStates = navReset.ViewStates.Remove(ViewKey) }));
        string unfilteredReq = ProjectionRequestIdentity(cut);
        LoadedPageState pageReset = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageResult restored = new(4, unfilteredReq, 1, Failed: false, OperatorInitiated: false);
        await cut.InvokeAsync(() => pages.RestoreState(pageReset with
        {
            ActiveRequestIdentityByView = pageReset.ActiveRequestIdentityByView.SetItem(ViewKey, unfilteredReq),
            LastResultByKey = pageReset.LastResultByKey.SetItem(ViewKey, restored),
            LastSuccessfulPrimaryByView = pageReset.LastSuccessfulPrimaryByView.SetItem(ViewKey, restored),
        }));

        if (remount)
        {
            await cut.Instance.DisposeAsync();
            cut.Dispose();
            cut = Render<CounterProjectionView>();
        }
        await ApplyFilteredZeroAsync(remount ? "different-query" : "no-match", 5);
        cut.WaitForAssertion(() => spoken.ShouldBe(["No counters match these filters.", "No counters match these filters."]));
    }

    [Fact]
    public async Task SupersededFilterRequest_DiscardsLateCompletionAndAnnouncesOnlyActiveOutcome()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        var monitor = Substitute.For<IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>();
        monitor.CurrentValue.Returns(new Hexalith.FrontComposer.Shell.Options.FcShellOptions());
        LoadedPageReducers reducers = new(monitor, NullLogger<LoadedPageReducers>.Instance);

        // Request A (filter "stale-query", gen 1), then superseded by Request B (filter "active-query", gen 2).
        TaskCompletionSource<object> compA = new();
        TaskCompletionSource<object> compB = new();
        string reqA = "-1:011:stale-query";
        string reqB = "-1:012:active-query";
        await cut.InvokeAsync(() =>
        {
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(nav with
            {
                ViewStates = nav.ViewStates.SetItem(ViewKey, new GridViewSnapshot(
                    0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "active-query"),
                    null, false, null, null, DateTimeOffset.UtcNow)),
            });
            LoadedPageState s0 = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageState s1 = LoadedPageReducers.ReduceLoadPage(s0, new LoadPageAction(
                ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "stale-query", compA, CancellationToken.None)
                { RequestIdentity = reqA, RequestGeneration = 1, OperatorInitiated = true });
            LoadedPageState s2 = LoadedPageReducers.ReduceLoadPage(s1, new LoadPageAction(
                ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "active-query", compB, CancellationToken.None)
                { RequestIdentity = reqB, RequestGeneration = 2, OperatorInitiated = true });
            // Late completion of A must be discarded.
            LoadedPageState s3 = reducers.ReduceLoadPageSucceeded(s2, new LoadPageSucceededAction(
                ViewKey, 0, [], 0, 5, compA)
                { RequestIdentity = reqA, RequestGeneration = 1, OperatorInitiated = true });
            pages.RestoreState(s3);
        });

        spoken.ShouldBeEmpty();

        // Active request B settles with zero matches -> AM-27 announces once.
        await cut.InvokeAsync(() =>
        {
            LoadedPageState s3 = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageState s4 = reducers.ReduceLoadPageSucceeded(s3, new LoadPageSucceededAction(
                ViewKey, 0, [], 0, 5, compB)
                { RequestIdentity = reqB, RequestGeneration = 2, OperatorInitiated = true });
            pages.RestoreState(s4);
        });

        cut.WaitForAssertion(() => spoken.ShouldBe(["No counters match these filters."]));
    }

    [Fact]
    public async Task CrossGridUnfilteredTotalIsolation_KeepsTotalsAndAnnouncementsScopedPerViewKey()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(ActionQueueAnnouncementProjectionFeature),
            typeof(ActionQueueAnnouncementProjectionReducers)));
        await InitializeStoreAsync();

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "seed-counter", [new CounterProjection { Id = "c1", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        dispatcher.Dispatch(new ActionQueueAnnouncementProjectionLoadedAction(
            "seed-aq", [new ActionQueueAnnouncementProjection { Id = "aq1", Status = StatusOverviewAnnouncementState.Open }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> counterCut = Render<CounterProjectionView>();
        IRenderedComponent<ActionQueueAnnouncementProjectionView> aqCut = Render<ActionQueueAnnouncementProjectionView>();
        string aqViewKey = "Tickets:" + typeof(ActionQueueAnnouncementProjection).FullName;

        var monitor = Substitute.For<IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>();
        monitor.CurrentValue.Returns(new Hexalith.FrontComposer.Shell.Options.FcShellOptions());
        LoadedPageReducers reducers = new(monitor, NullLogger<LoadedPageReducers>.Instance);
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();

        // Grid 1 (Counter) has an authoritative unfiltered total of 42; Grid 2 (ActionQueue) has NO unfiltered paged total.
        await counterCut.InvokeAsync(() =>
        {
            LoadedPageState s = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            TaskCompletionSource<object> c1 = new();
            s = LoadedPageReducers.ReduceLoadPage(s, new LoadPageAction(
                ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, null, c1, CancellationToken.None)
                { RequestIdentity = "-1:0-1:", RequestGeneration = 1, OperatorInitiated = false });
            s = reducers.ReduceLoadPageSucceeded(s, new LoadPageSucceededAction(
                ViewKey, 0, [new CounterProjection { Id = "c1", Count = 1 }], 42, 5, c1)
                { RequestIdentity = "-1:0-1:", RequestGeneration = 1, OperatorInitiated = false });

            // Apply no-match filter on both grids.
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(nav with
            {
                ViewStates = nav.ViewStates
                    .SetItem(ViewKey, new GridViewSnapshot(0,
                        ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "none"),
                        null, false, null, null, DateTimeOffset.UtcNow))
                    .SetItem(aqViewKey, new GridViewSnapshot(0,
                        ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "none"),
                        null, false, null, null, DateTimeOffset.UtcNow)),
            });

            TaskCompletionSource<object> c2 = new();
            s = LoadedPageReducers.ReduceLoadPage(s, new LoadPageAction(
                ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "none", c2, CancellationToken.None)
                { RequestIdentity = "-1:04:none", RequestGeneration = 2, OperatorInitiated = true });
            s = reducers.ReduceLoadPageSucceeded(s, new LoadPageSucceededAction(
                ViewKey, 0, [], 0, 5, c2)
                { RequestIdentity = "-1:04:none", RequestGeneration = 2, OperatorInitiated = true });

            TaskCompletionSource<object> aqComp = new();
            s = LoadedPageReducers.ReduceLoadPage(s, new LoadPageAction(
                aqViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "none", aqComp, CancellationToken.None)
                { RequestIdentity = "-1:04:none", RequestGeneration = 1, OperatorInitiated = true });
            s = reducers.ReduceLoadPageSucceeded(s, new LoadPageSucceededAction(
                aqViewKey, 0, [], 0, 5, aqComp)
                { RequestIdentity = "-1:04:none", RequestGeneration = 1, OperatorInitiated = true });

            pages.RestoreState(s);
        });

        counterCut.WaitForAssertion(() =>
        {
            var counterEmpty = counterCut.Find("[data-testid='fc-filter-empty-state']");
            counterEmpty.TextContent.ShouldContain("42");
            counterCut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters.");
        });

        aqCut.WaitForAssertion(() =>
        {
            var aqEmpty = aqCut.Find("[data-testid='fc-filter-empty-state']");
            aqEmpty.TextContent.ShouldNotContain("42");
            aqEmpty.TextContent.ShouldNotContain("all 0");
            aqCut.Find(StatusSelector).TextContent.ShouldContain("match these filters");
        });
    }

    [Fact]
    public async Task ConsecutiveDistinctZeroMatchFiltersAndPostFailureRetry_EachAnnounceAm27ThroughFreshGroup()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        async Task SetFilterPageAsync(string query, long identity, bool failed)
        {
            GridViewSnapshot snapshot = new(0,
                ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, query),
                null, false, null, null, DateTimeOffset.UtcNow);
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            await cut.InvokeAsync(() => navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) })).ConfigureAwait(true);
            string request = ProjectionRequestIdentity(cut);
            LoadedPageState pageState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageResult result = new(identity, request, 0, Failed: failed, OperatorInitiated: true)
            {
                ErrorMessage = failed ? "This section is being updated" : null,
            };
            await cut.InvokeAsync(() => pages.RestoreState(pageState with
            {
                ActiveRequestIdentityByView = pageState.ActiveRequestIdentityByView.SetItem(ViewKey, request),
                LastResultByKey = pageState.LastResultByKey.SetItem(ViewKey, result),
                LastSuccessfulPrimaryByView = failed
                    ? pageState.LastSuccessfulPrimaryByView
                    : pageState.LastSuccessfulPrimaryByView.SetItem(ViewKey, result),
            })).ConfigureAwait(true);
        }

        // First zero-match filter.
        await SetFilterPageAsync("missing-a", 1, failed: false);
        cut.WaitForAssertion(() => spoken.ShouldBe(["No counters match these filters."]));

        // Directly editing into a second distinct zero-match filter must open a fresh group and re-announce AM-27.
        await SetFilterPageAsync("missing-b", 2, failed: false);
        cut.WaitForAssertion(() => spoken.ShouldBe([
            "No counters match these filters.",
            "No counters match these filters.",
        ]));

        // Query failure resets the zero-match session; retrying the same filter must open a fresh group and announce AM-27.
        await SetFilterPageAsync("missing-b", 3, failed: true);
        cut.WaitForAssertion(() => spoken.Count.ShouldBe(3));
        spoken[2].ShouldBe("This section is being updated");

        await SetFilterPageAsync("missing-b", 4, failed: false);
        cut.WaitForAssertion(() =>
        {
            spoken.Where(m => m == "No counters match these filters.").Count().ShouldBe(3);
            spoken.Last().ShouldBe("No counters match these filters.");
            cut.Find(StatusSelector).TextContent.ShouldBe("No counters match these filters.");
        });
    }

    /// <summary>Restored status filters settle on the provider response even when the seed omits all matches.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RestoredBadgeFilter_PartialSeed_WaitsForProvider(bool matchingSeed)
    {
        TaskCompletionSource<ProjectionPageResult> response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(response.Task);
        Services.Replace(ServiceDescriptor.Singleton(loader));
        UseFallbackScheduler(loader);
        Services.AddFluxor(options => options.ScanAssemblies(typeof(BadgeProjection).Assembly)
            .ScanTypes(typeof(DataGridNavigationFeature), typeof(DataGridNavigationReducers), typeof(FilterEffects),
                typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(FallbackPageReducer), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync().ConfigureAwait(true);
        string key = "Badge:" + typeof(BadgeProjection).FullName;
        Services.GetRequiredService<IDispatcher>().Dispatch(new BadgeProjectionLoadedAction("seed",
            Enumerable.Range(0, 500).Select(index => new BadgeProjection {
                Name = $"seed-{index}",
                Status = matchingSeed && index == 0 ? ReviewState.Approved : ReviewState.Pending,
            }).ToArray()) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.StatusKey, "Success"),
            null, false, null, null, DateTimeOffset.UtcNow);
        Services.GetRequiredService<DataGridNavigationFeature>().RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(key, snapshot) });
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + key, writes.Add);

        IRenderedComponent<BadgeProjectionView> cut = Render<BadgeProjectionView>();
        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldBe("0");
        response.SetResult(new ProjectionPageResult([new BadgeProjection { Name = "remote-match", Status = ReviewState.Approved }], 1, null));
        await FillGridViewportAsync<BadgeProjection>(cut).ConfigureAwait(true);
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("remote-match"));
        cut.Find("[data-fc-datagrid]").GetAttribute("data-fc-filter-settled").ShouldNotBe("0");
        writes.ShouldNotContain("No badges match these filters.");

        // A fresh local row can be excluded by the same status filter. Reset must reveal it locally.
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new BadgeProjectionLoadRequestedAction("local", true)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new BadgeProjectionLoadedAction("local",
            [new BadgeProjection { Name = "local-pending", Status = ReviewState.Pending }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        writes.Count(message => message == "No badges match these filters.").ShouldBe(1);
        cut.Find("[data-testid='fc-filter-empty-state']").TextContent.ShouldContain("Reset filters to see all 1 ");
        _ = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js");
        await cut.Find("[data-testid='fc-filter-reset']").ClickAsync(new());
        await FillGridViewportAsync<BadgeProjection>(cut).ConfigureAwait(true);
        cut.Markup.ShouldContain("local-pending");
        cut.Markup.ShouldNotContain("remote-match");

        // Reset changed the query. A background read must not publish unfiltered rows as Success.
        Services.GetRequiredService<IState<DataGridNavigationState>>().Value.ViewStates.ShouldNotContainKey(key);
        IState<LoadedPageState> pages = Services.GetRequiredService<IState<LoadedPageState>>();
        long previousRead = pages.Value.SuccessfulReadSequenceByView[key];
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Is<IImmutableDictionary<string, string>>(filters => !filters.ContainsKey(ReservedFilterKeys.StatusKey)),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult(
                [new BadgeProjection { Name = "background-pending", Status = ReviewState.Pending }], 1, null)));
        var scheduler = Services.GetRequiredService<IProjectionFallbackRefreshScheduler>();
        var result = await scheduler.TriggerReconciliationOnceAsync(1, Xunit.TestContext.Current.CancellationToken);
        cut.Render();
        result.RefreshedCount.ShouldBe(0);
        pages.Value.SuccessfulReadSequenceByView[key].ShouldBe(previousRead);
        cut.FindAll(".fc-row-count, .fc-projection-subtitle").ShouldHaveSingleItem().TextContent.ShouldStartWith("1 ");
        cut.Markup.ShouldContain("local-pending");

        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        await cut.InvokeAsync(() => indicators.Add(new(key, "outside-current-rows", "created", DateTimeOffset.UtcNow)));
        cut.Render();
        indicators.Snapshot(key).ShouldHaveSingleItem();
        await cut.InvokeAsync(() => Services.GetRequiredService<DataGridNavigationFeature>().RestoreState(
            nav with { ViewStates = nav.ViewStates.SetItem(key, snapshot) }));
        indicators.Snapshot(key).ShouldBeEmpty();
        writes.Count(message => message == "No badges match these filters.").ShouldBe(2);
        cut.Find("[data-testid='fc-filter-reset']").ShouldNotBeNull();

        // Once the query matches again, a successful refresh can restore the provider.
        result = await scheduler.TriggerReconciliationOnceAsync(2, Xunit.TestContext.Current.CancellationToken);
        result.RefreshedCount.ShouldBe(1);
        await FillGridViewportAsync<BadgeProjection>(cut).ConfigureAwait(true);
        cut.Markup.ShouldContain("remote-match");
        cut.FindAll("[data-testid='fc-filter-reset']").ShouldBeEmpty();
        writes.Count(message => message == "No badges match these filters.").ShouldBe(2);
    }

    [Fact]
    public async Task PendingAndFailedPagedFilterRequests_DoNotMountFilterEmptyStateOrUnmountGrid()
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();

        const string noMatches = "No counters match these filters.";
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);

        // Apply a filter while a paged request is in flight -> must NOT render FcFilterEmptyState or unmount the grid.
        GridViewSnapshot filtered = new(0,
            ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "in-flight"),
            null, false, null, null, DateTimeOffset.UtcNow);
        await cut.InvokeAsync(() =>
        {
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, filtered) });
        });
        writes.ShouldNotContain(noMatches);
        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        string request = ProjectionRequestIdentity(cut);
        TaskCompletionSource<object> pending = new();
        await cut.InvokeAsync(() =>
        {
            LoadedPageState s0 = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageState s1 = LoadedPageReducers.ReduceLoadPage(s0, new LoadPageAction(
                ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "in-flight", pending, CancellationToken.None)
                { RequestIdentity = request, RequestGeneration = 1, OperatorInitiated = true });
            pages.RestoreState(s1);
        });

        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        cut.FindAll("table.fluent-data-grid").Count.ShouldBe(1);

        writes.ShouldNotContain(noMatches);

        // Fail the paged filter request with empty local state -> must NOT render FcFilterEmptyState; failure shell renders.
        await cut.InvokeAsync(() =>
        {
            LoadedPageState s1 = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            LoadedPageResult failed = new(1, request, 0, Failed: true, OperatorInitiated: true)
            {
                ErrorMessage = "This section is being updated",
            };
            pages.RestoreState(s1 with
            {
                PendingCompletionsByKey = s1.PendingCompletionsByKey.Remove((ViewKey, 0)),
                LastResultByKey = s1.LastResultByKey.SetItem(ViewKey, failed),
                ResultsByPage = s1.ResultsByPage.SetItem((ViewKey, 0), failed),
            });
        });

        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull();

        // With cached rows, a failed paged filter request keeps the grid mounted and still omits FcFilterEmptyState.
        await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>().Dispatch(
            new CounterProjectionLoadedAction("seed-cached", [new CounterProjection { Id = "present-row", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));

        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        cut.Find("[data-testid='fc-projection-failure']").ShouldNotBeNull();
        cut.FindAll("table.fluent-data-grid").Count.ShouldBe(1);
        writes.ShouldContain("This section is being updated");
        writes.ShouldNotContain(noMatches);

        TaskCompletionSource<object> retry = new();
        LoadedPageState failedState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        LoadedPageState retrying = LoadedPageReducers.ReduceLoadPage(failedState, new LoadPageAction(
            ViewKey, 0, 50, ImmutableDictionary<string, string>.Empty, null, false, "in-flight", retry, CancellationToken.None)
            { RequestIdentity = request, RequestGeneration = 1, OperatorInitiated = true });
        await cut.InvokeAsync(() => pages.RestoreState(retrying));
        writes.ShouldNotContain(noMatches);

        LoadedPageReducers reducers = new(Services.GetRequiredService<IOptionsMonitor<Hexalith.FrontComposer.Shell.Options.FcShellOptions>>(),
            NullLogger<LoadedPageReducers>.Instance);
        await cut.InvokeAsync(() => pages.RestoreState(reducers.ReduceLoadPageSucceeded(retrying,
            new LoadPageSucceededAction(ViewKey, 0, [], 0, 5, retry)
            { RequestIdentity = request, RequestGeneration = 1, OperatorInitiated = true })));
        cut.Render();
        writes.Count(text => text == noMatches).ShouldBe(1);
        cut.Find(StatusSelector).TextContent.ShouldBe(noMatches);
        cut.FindAll("[data-testid='fc-filter-empty-state']").Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CappedAndInitiallyFilteredPagedHiddenDetail_RendersClearFilterAndAnnouncesAm22(bool cappedUnfilteredTotal)
    {
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", Enumerable.Range(1, 500).Select(index => new CounterProjection { Id = $"row-{index}" }).ToArray())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowFeature expanded = Services.GetRequiredService<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowFeature>();
        ISurfaceAnnouncementCoordinator announcements = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using IDisposable speech = announcements.Subscribe("projection:" + ViewKey, message =>
        {
            if (message.Length > 0) { spoken.Add(message); }
        });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        GridViewSnapshot filtered = new(0,
            ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "other"),
            null, false, null, null, DateTimeOffset.UtcNow);
        await cut.InvokeAsync(() =>
        {
            DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, filtered) });
        });
        string request = ProjectionRequestIdentity(cut);
        string ephemeralViewKey = (string)typeof(CounterProjectionView)
            .GetField("_ephemeralViewKey", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(cut.Instance)!;

        await cut.InvokeAsync(() =>
        {
            Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowState expState = Services.GetRequiredService<IState<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowState>>().Value;
            expanded.RestoreState(expState with
            {
                ExpandedByViewKey = expState.ExpandedByViewKey.SetItem(
                    ephemeralViewKey,
                    new Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowEntry("row-1", DateTimeOffset.UtcNow)),
            });

            LoadedPageState pageState = Services.GetRequiredService<IState<LoadedPageState>>().Value;
            const int filteredTotal = 1;
            LoadedPageResult result = new(1, request, filteredTotal, Failed: false, OperatorInitiated: true);
            LoadedPageState updated = pageState with
            {
                ActiveRequestIdentityByView = pageState.ActiveRequestIdentityByView.SetItem(ViewKey, request),
                PagesByKey = pageState.PagesByKey.SetItem((ViewKey, 0), [new CounterProjection { Id = "row-2", Count = 2 }]),
                LastResultByKey = pageState.LastResultByKey.SetItem(ViewKey, result),
                LastSuccessfulPrimaryByView = pageState.LastSuccessfulPrimaryByView.SetItem(ViewKey, result),
                UnfilteredTotalCountByKey = cappedUnfilteredTotal
                    ? pageState.UnfilteredTotalCountByKey.SetItem(ViewKey, 10_000)
                    : pageState.UnfilteredTotalCountByKey.Remove(ViewKey),
            };
            pages.RestoreState(updated);
        });

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='fc-expanded-row-hidden-banner-clear']").ShouldNotBeNull();
            spoken.ShouldContain("The expanded row is hidden by the current filters.");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExpandedRow_MatchingPageEvicted_DoesNotAnnounceExclusion(bool remote)
    {
        Services.Configure<Hexalith.FrontComposer.Shell.Options.FcShellOptions>(options => options.MaxCachedPages = 10);
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(call =>
                Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = $"row-{call.ArgAt<int>(1)}" }], 500, null)));
        Services.Replace(ServiceDescriptor.Singleton(loader));
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
            .ScanTypes(typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("seed",
            Enumerable.Range(0, remote ? 500 : 1).Select(index => new CounterProjection { Id = $"row-{index}" }).ToArray())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "row"),
            null, false, null, null, DateTimeOffset.UtcNow);
        DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        await cut.InvokeAsync(() => navigation.RestoreState(nav with { ViewStates = nav.ViewStates.SetItem(ViewKey, snapshot) }));

        IState<LoadedPageState> pages = Services.GetRequiredService<IState<LoadedPageState>>();
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + ViewKey, writes.Add);
        async Task ReadAsync(int skip)
        {
            var request = new Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>
                { StartIndex = skip, Count = 1, CancellationToken = Xunit.TestContext.Current.CancellationToken };
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> read = default;
            await cut.InvokeAsync(() => read = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(cut.Instance, [request])!).ConfigureAwait(true);
            (await read.ConfigureAwait(true)).TotalItemCount.ShouldBe(500);
        }

        await ReadAsync(0);
        pages.Value.PagesByKey[(ViewKey, 0)].OfType<CounterProjection>().Single().Id.ShouldBe("row-0");
        string key = (string)typeof(CounterProjectionView).GetField("_ephemeralViewKey", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(cut.Instance)!;
        var expanded = Services.GetRequiredService<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowFeature>();
        var state = Services.GetRequiredService<IState<Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowState>>().Value;
        await cut.InvokeAsync(() => expanded.RestoreState(state with
        {
            ExpandedByViewKey = state.ExpandedByViewKey.SetItem(key,
                new Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowEntry("row-0", DateTimeOffset.UtcNow)),
        }));
        for (int skip = 1; skip <= 10; skip++)
        {
            await ReadAsync(skip);
        }

        cut.Render();
        pages.Value.PagesByKey.ContainsKey((ViewKey, 0)).ShouldBeFalse();
        pages.Value.PagesByKey.ContainsKey((ViewKey, 10)).ShouldBeTrue();
        writes.ShouldNotContain("The expanded row is hidden by the current filters.");
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner']").ShouldBeEmpty();
        if (!remote)
        {
            cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("row-0");
        }
    }
}
