using System.Globalization;
using System.Reflection;
using System.Collections.Immutable;

using Bunit;

using Counter.Domain;
using Counter.Web;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Services.Announcements;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Components.Rendering;
using Hexalith.FrontComposer.Shell.Components.Layout;
using Microsoft.AspNetCore.Components;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

using NSubstitute;
using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

public sealed class GeneratedFreshRowAnnouncementTests : GeneratedComponentTestBase
{
    private const string ViewKey = "Counter:Counter.Domain.CounterProjection";
    private const string FocusModule = "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js";
    private const string Status = "[data-testid=fc-surface-status]";
    private const string Cue = "[data-testid=fc-new-item-indicator]";
    private readonly FakeTimeProvider _time = new();
    private readonly Epic9UserContextAccessor _scope = new();

    public GeneratedFreshRowAnnouncementTests() : base(typeof(CounterProjection).Assembly)
    {
        CultureInfo.CurrentUICulture = new("en");
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_time));
        Services.Replace(ServiceDescriptor.Singleton<IUserContextAccessor>(_scope));
        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly, typeof(StatusProjection).Assembly)
            .ScanTypes(typeof(DataGridNavigationFeature), typeof(DataGridNavigationReducers), typeof(FilterEffects),
                typeof(LoadedPageFeature), typeof(LoadedPageReducers), typeof(LoadPageEffects)));
        Services.AddSingleton(Substitute.For<Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver>());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task DistinctOverlappingAndSameRenderBurstEntriesEachMutateTheSharedNodeOnce(bool beforeRender, bool olderFirst)
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        IRenderedComponent<CascadingValue<PagePanelVisibility>>? panel = null;
        IRenderedComponent<CounterProjectionView> grid;
        if (beforeRender)
        {
            JSInterop.SetupModule(FocusModule).SetupVoid("waitForPanelPaint").SetVoidResult();
            // Keep the production status component mounted but unexposed while both cues
            // arrive, then deliver both through its first exposed parent render.
            panel = Render<CascadingValue<PagePanelVisibility>>(p => p.Add(c => c.Value, new(false))
                .AddChildContent<CounterProjectionView>());
            grid = panel.FindComponent<CounterProjectionView>();
        }
        else grid = Render<CounterProjectionView>();
        var status = grid.FindComponent<FcSurfaceStatus>();
        List<string> mutations = [];
        ObservePoliteRevisions(status, mutations);
        await grid.InvokeAsync(() => {
            indicators.Add(Entry("row-A", "message-A"));
            indicators.Add(Entry("row-B", "message-B"));
        });
        if (panel is not null)
        {
            mutations.ShouldBeEmpty();
            await panel.InvokeAsync(() => panel.Render(p => p.Add(c => c.Value, new(true)).AddChildContent<CounterProjectionView>()));
        }
        status.WaitForAssertion(() => mutations.ShouldBe(["Updated row: row-A.", "Updated row: row-B."]));
        grid.FindAll(Cue).Count.ShouldBe(2);
        grid.FindAll("[data-testid=fc-surface-status][aria-live=polite]").Count.ShouldBe(1);
        string firstRemoval = olderFirst ? "row-A" : "row-B";
        await grid.InvokeAsync(() => indicators.DismissMaterialized(ViewKey, firstRemoval));
        grid.WaitForAssertion(() => grid.FindAll(Cue).Count.ShouldBe(1));
        if (olderFirst)
            status.Find("[data-testid=fc-surface-status][aria-live=polite]").TextContent.ShouldBe("Updated row: row-B.");
        else
            status.WaitForAssertion(() => {
                status.Find("[data-testid=fc-surface-status]").TextContent.ShouldBe("Updated row: row-A.");
                status.Find("[data-testid=fc-surface-status]").GetAttribute("aria-live").ShouldBe("off");
            });
        mutations.ShouldBe(["Updated row: row-A.", "Updated row: row-B."]);
        await grid.InvokeAsync(() => indicators.DismissMaterialized(ViewKey, olderFirst ? "row-B" : "row-A"));
        grid.WaitForAssertion(() => grid.FindAll(Cue).ShouldBeEmpty());
        mutations.ShouldBe(["Updated row: row-A.", "Updated row: row-B."]);
        grid.FindAll("[data-testid=fc-surface-status]").Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PanelReveal_TwoGeneratedViews_PublishesOnceAfterPaintAndAcceptsNextIdentity(bool retainedMessage)
    {
        var module = JSInterop.SetupModule(FocusModule);
        var paint = module.SetupVoid("waitForPanelPaint");
        await InitializeStoreAsync();
        Seed("existing-row");
        var first = HiddenProjection();
        var second = HiddenProjection();
        List<string> revisions = [];
        ObservePoliteRevisions(first.FindComponent<FcSurfaceStatus>(), revisions);
        ObservePoliteRevisions(second.FindComponent<FcSurfaceStatus>(), revisions);
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        if (retainedMessage)
        {
            Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Announce(
                "projection:" + ViewKey, "limit:prior", "limit", "Prior limit.", immediate: true);
        }
        var original = Entry("OI16", "first");
        await first.InvokeAsync(() => indicators.Add(original));
        first.FindAll(Cue).Count.ShouldBe(1);
        second.FindAll(Cue).Count.ShouldBe(1);
        first.FindAll(Status).ShouldBeEmpty();
        second.FindAll(Status).ShouldBeEmpty();
        _time.Advance(TimeSpan.FromSeconds(5));
        await first.InvokeAsync(() => indicators.Add(Entry("OI16", "duplicate")));
        indicators.Snapshot(ViewKey).ShouldHaveSingleItem().ShouldBe(original);

        SetVisible(first, true);
        SetVisible(second, true);
        await second.InvokeAsync(() => { });
        paint.Invocations.Count.ShouldBe(2);
        first.Find(Status + "[aria-live=polite]").TextContent.ShouldBeEmpty();
        second.FindAll(Status).ShouldBeEmpty();
        revisions.ShouldBeEmpty();
        paint.SetVoidResult();
        const string Copy = "Updated row: OI16.";
        first.WaitForAssertion(() => first.Find(Status + "[aria-live=polite]").TextContent.ShouldBe(Copy));
        SetVisible(first, false);
        SetVisible(second, false);
        SetVisible(second, true);
        SetVisible(second, true);
        second.Find(Status + "[aria-live=off]").TextContent.ShouldBe(Copy);
        revisions.ShouldBe([Copy]);

        _time.Advance(TimeSpan.FromMilliseconds(4999));
        second.FindAll(Cue).Count.ShouldBe(1);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        second.WaitForAssertion(() => second.FindAll(Cue).ShouldBeEmpty());
        second.Find(Status + "[aria-live=off]").TextContent.ShouldBe(retainedMessage ? "Prior limit." : string.Empty);
        revisions.ShouldBe([Copy]);
        var next = module.SetupVoid("waitForPanelPaint");
        await second.InvokeAsync(() => indicators.Add(Entry("OI16", "next")));
        await second.InvokeAsync(() => { });
        next.Invocations.Count.ShouldBe(1);
        second.Find(Status + "[aria-live=polite]").TextContent.ShouldBeEmpty();
        revisions.ShouldBe([Copy]);
        next.SetVoidResult();
        second.WaitForAssertion(() => revisions.ShouldBe([Copy, Copy]));
    }

    [Theory]
    [InlineData(10000)]
    [InlineData(10001)]
    public async Task PanelReveal_ExpiredWhileHidden_NeverPublishes(int elapsed)
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var panel = HiddenProjection();
        List<string> revisions = [];
        ObservePoliteRevisions(panel.FindComponent<FcSurfaceStatus>(), revisions);
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        await panel.InvokeAsync(() => indicators.Add(Entry("OI16", "first")));
        panel.FindAll(Cue).Count.ShouldBe(1);
        _time.Advance(TimeSpan.FromMilliseconds(elapsed));
        SetVisible(panel, true);
        await panel.InvokeAsync(() => { });
        panel.FindAll(Cue).ShouldBeEmpty();
        panel.Find(Status).TextContent.ShouldNotContain("OI16");
        revisions.ShouldBeEmpty();
    }

    [Fact]
    public async Task PanelReveal_DeferredAndRetainedViews_ShareOneClaimAcrossViewKeys()
    {
        const string OtherKey = "Status:Hexalith.FrontComposer.Shell.Tests.Generated.StatusProjection";
        var paint = JSInterop.SetupModule(FocusModule).SetupVoid("waitForPanelPaint");
        await InitializeStoreAsync();
        Seed("existing-row");
        Services.GetRequiredService<IDispatcher>().Dispatch(new StatusProjectionLoadedAction("seed",
            [new StatusProjection { Name = "unrelated" }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        var retained = HiddenProjection();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        var original = Entry("OI16", "shared");
        await retained.InvokeAsync(() =>
        {
            indicators.Add(original);
            indicators.Add(original with { ViewKey = OtherKey });
        });
        retained.Find(Cue).TextContent.Trim().ShouldBe("Updated row: OI16.");
        var deferred = Render<CascadingValue<PagePanelVisibility>>(p => p.Add(c => c.Value, new(true))
            .AddChildContent<StatusProjectionView>());
        List<string> revisions = [];
        ObservePoliteRevisions(deferred.FindComponent<FcSurfaceStatus>(), revisions);
        ObservePoliteRevisions(retained.FindComponent<FcSurfaceStatus>(), revisions);
        deferred.Find(Status + "[aria-live=polite]").TextContent.ShouldBeEmpty();
        deferred.Find(Cue).TextContent.Trim().ShouldBe("Updated row: OI16.");
        await deferred.InvokeAsync(() => { });
        paint.Invocations.Count.ShouldBe(1);
        paint.SetVoidResult();
        deferred.WaitForAssertion(() => revisions.ShouldBe(["Updated row: OI16."]));
        SetVisible(retained, true);
        await retained.InvokeAsync(() => { });
        retained.Find(Cue).TextContent.Trim().ShouldBe("Updated row: OI16.");
        retained.Find(Status).TextContent.ShouldBeEmpty();
        revisions.ShouldBe(["Updated row: OI16."]);
    }

    [Theory]
    [InlineData("retry")]
    [InlineData("retry-failure")]
    [InlineData("scope-change")]
    [InlineData("re-reveal")]
    public async Task PanelReveal_InterruptedPaint_OnlyCurrentAttemptCanDeliver(string scenario)
    {
        var module = JSInterop.SetupModule(FocusModule);
        var first = module.SetupVoid("waitForPanelPaint");
        await InitializeStoreAsync();
        Seed("existing-row");
        var panel = HiddenProjection();
        List<string> revisions = [];
        ObservePoliteRevisions(panel.FindComponent<FcSurfaceStatus>(), revisions);
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        await panel.InvokeAsync(() => indicators.Add(Entry("OI16", "first")));
        SetVisible(panel, true);
        await panel.InvokeAsync(() => { });
        first.Invocations.Count.ShouldBe(1);
        var next = module.SetupVoid("waitForPanelPaint");
        if (scenario == "re-reveal")
        {
            SetVisible(panel, false);
            SetVisible(panel, true);
            await panel.InvokeAsync(() => { });
            next.Invocations.Count.ShouldBe(1);
            await panel.InvokeAsync(() => first.SetVoidResult());
        }
        else
        {
            if (scenario == "scope-change") _scope.UserId = "another-user";
            await panel.InvokeAsync(() => first.SetException(new JSException("paint unavailable")));
        }
        await panel.InvokeAsync(() => { });
        panel.Find(Status + "[aria-live=polite]").TextContent.ShouldBeEmpty();
        revisions.ShouldBeEmpty();
        if (scenario == "scope-change")
        {
            panel.WaitForAssertion(() => panel.FindAll(Cue).ShouldBeEmpty());
            next.Invocations.Count.ShouldBe(0);
            return;
        }
        next.Invocations.Count.ShouldBe(1);
        if (scenario == "retry-failure")
        {
            await panel.InvokeAsync(() => next.SetException(new JSException("still unavailable")));
            await panel.InvokeAsync(() => { });
            next.Invocations.Count.ShouldBe(1);
            revisions.ShouldBeEmpty();
            return;
        }
        next.SetVoidResult();
        panel.WaitForAssertion(() => revisions.ShouldBe(["Updated row: OI16."]));
    }

    [Theory]
    [InlineData("hidden")]
    [InlineData("dismissed")]
    [InlineData("materialized")]
    [InlineData("expired")]
    [InlineData("tenant")]
    [InlineData("user")]
    [InlineData("unresolved")]
    [InlineData("disposed")]
    public async Task PanelReveal_InvalidatedDuringPaint_WithholdsOldRevision(string change)
    {
        var paint = JSInterop.SetupModule(FocusModule).SetupVoid("waitForPanelPaint");
        await InitializeStoreAsync();
        Seed("existing-row");
        var panel = HiddenProjection();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        var speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(speech, spoken);
        await panel.InvokeAsync(() => indicators.Add(Entry("OI16", "first")));
        SetVisible(panel, true);
        await panel.InvokeAsync(() => { });
        paint.Invocations.Count.ShouldBe(1);
        panel.Find(Status + "[aria-live=polite]").TextContent.ShouldBeEmpty();
        switch (change)
        {
            case "hidden": SetVisible(panel, false); break;
            case "dismissed": indicators.DismissMaterialized(ViewKey, "OI16"); break;
            case "materialized": await panel.InvokeAsync(() => Seed("OI16")); break;
            case "expired": _time.Advance(TimeSpan.FromSeconds(10)); break;
            case "tenant": _scope.TenantId = "other-tenant"; break;
            case "user": _scope.UserId = "other-user"; break;
            case "unresolved": _scope.UserId = null; break;
            case "disposed": await DisposeComponentsAsync(); break;
        }

        paint.SetVoidResult();
        await Renderer.Dispatcher.InvokeAsync(() => { });
        spoken.ShouldBeEmpty();
        speech.Current("projection:" + ViewKey).ShouldNotContain("OI16");
        if (change == "disposed") return;
        if (change == "hidden")
        {
            SetVisible(panel, true);
            panel.WaitForAssertion(() => spoken.ShouldBe(["Updated row: OI16."]));
            paint.Invocations.Count.ShouldBe(2);
            return;
        }
        panel.WaitForAssertion(() => panel.FindAll(Cue).ShouldBeEmpty());
        SetVisible(panel, false);
        SetVisible(panel, true);
        panel.FindAll(Cue).ShouldBeEmpty();
        panel.Find(Status).TextContent.ShouldNotContain("OI16");
        spoken.ShouldBeEmpty();
    }

    private IRenderedComponent<CascadingValue<PagePanelVisibility>> HiddenProjection() =>
        Render<CascadingValue<PagePanelVisibility>>(p => p.Add(c => c.Value, new(false))
            .AddChildContent<CounterProjectionView>());

    private static void SetVisible(IRenderedComponent<CascadingValue<PagePanelVisibility>> panel, bool visible) =>
        panel.Render(p => p.Add(c => c.Value, new(visible)).AddChildContent<CounterProjectionView>());

    private static void ObservePoliteRevisions(IRenderedComponent<FcSurfaceStatus> status, List<string> mutations)
    {
        string? lastRevision = null;
        status.OnMarkupUpdated += (_, _) => {
            var node = status.FindAll("[data-testid=fc-surface-status]").SingleOrDefault();
            string? revision = node?.QuerySelector("[data-message-revision]")?.GetAttribute("data-message-revision");
            bool changed = revision is not null && revision != lastRevision;
            lastRevision = revision;
            if (changed && node?.GetAttribute("aria-live") == "polite") mutations.Add(node.TextContent);
        };
    }

    [Fact]
    public async Task OccupiedRow_SecondPublication_DoesNotRenderOrAnnounceAgain()
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        IRenderedComponent<CounterProjectionView> grid = Render<CounterProjectionView>();
        IRenderedComponent<FcSurfaceStatus> status = grid.FindComponent<FcSurfaceStatus>();
        INewItemIndicatorStateService indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken);
        const string LiveRegion = "[data-testid=fc-surface-status][aria-live=polite]";
        const string MessageRevision = LiveRegion + " [data-message-revision]";
        const string FirstAnnouncement = "Updated row: fresh-row.";

        NewItemIndicatorEntry first = Entry("fresh-row", "message-one");
        await grid.InvokeAsync(() => indicators.Add(first));
        grid.WaitForAssertion(() =>
        {
            grid.Find(Cue).TextContent.Trim().ShouldBe(FirstAnnouncement);
            status.Find(MessageRevision).TextContent.ShouldBe(FirstAnnouncement);
            spoken.ShouldBe([FirstAnnouncement]);
        });

        (int gridRenders, int statusRenders, string revision) = await grid.InvokeAsync(() =>
            (grid.RenderCount, status.RenderCount,
                status.Find(MessageRevision).GetAttribute("data-message-revision").ShouldNotBeNull()));
        await grid.InvokeAsync(() => indicators.Add(Entry("fresh-row", "message-two")));
        // Observe on a separate dispatcher turn so queued subscriber renders can finish.
        await grid.InvokeAsync(() =>
        {
            indicators.Snapshot(ViewKey).ShouldHaveSingleItem().ShouldBe(first);
            grid.RenderCount.ShouldBe(gridRenders);
            status.RenderCount.ShouldBe(statusRenders);
            status.Find(MessageRevision).GetAttribute("data-message-revision").ShouldBe(revision);
            spoken.ShouldBe([FirstAnnouncement]);
        });
    }

    [Fact]
    public async Task AlreadyRenderedGridAppearsWithoutUnrelatedRenderAndRetainsFirstTransitionUntilExactExpiry()
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = "paged-row", Count = 1 }], 600, "etag")));
        Services.Replace(ServiceDescriptor.Singleton(loader));
        await InitializeStoreAsync();
        Seed("existing-row");
        var grid = Render<CounterProjectionView>();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        var speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>();
        List<string> spoken = [];
        List<string> audible = [];
        using var subscription = ObserveFreshSpeech(speech, spoken, audible);
        NewItemIndicatorEntry first = Entry("fresh-row", "message-one");
        indicators.Add(first);
        grid.WaitForAssertion(() => {
            grid.Find(Cue).TextContent.Trim().ShouldBe("Updated row: fresh-row.");
            grid.FindAll("[aria-live=polite]").Count.ShouldBe(1);
            grid.Find("[data-testid=fc-surface-status]").TextContent.ShouldBe("Updated row: fresh-row.");
            spoken.Count.ShouldBe(1);
        });
        _time.Advance(TimeSpan.FromSeconds(5));
        indicators.Add(Entry("fresh-row", "later-message"));
        indicators.Snapshot(ViewKey).ShouldHaveSingleItem().ShouldBe(first);
        await grid.InvokeAsync(() => grid.Instance.HandleScrollAsync(ViewKey, 44d * 500d));
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> page = default;
        await grid.InvokeAsync(() => page = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
            typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(grid.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
        (await page.ConfigureAwait(true)).Items.Single().Id.ShouldBe("paged-row");
        Services.GetRequiredService<IState<LoadedPageState>>().Value.PagesByKey[(ViewKey, 0)]
            .OfType<CounterProjection>().Single().Id.ShouldBe("paged-row");
        indicators.Snapshot(ViewKey).ShouldHaveSingleItem().ShouldBe(first);
        spoken.Count.ShouldBe(1);
        await DisposeComponentsAsync();
        var remount = Render<CounterProjectionView>();
        remount.Find(Cue).ShouldNotBeNull();
        await remount.InvokeAsync(() => { });
        spoken.Count.ShouldBe(1);
        _time.Advance(TimeSpan.FromMilliseconds(4999));
        await remount.InvokeAsync(() => { });
        remount.FindAll(Cue).Count.ShouldBe(1);
        int beforeExpiry = audible.Count;
        _time.Advance(TimeSpan.FromMilliseconds(1));
        remount.WaitForAssertion(() => remount.FindAll(Cue).ShouldBeEmpty());
        await remount.InvokeAsync(() => { });
        spoken.Count.ShouldBe(1);
        audible.Count.ShouldBe(beforeExpiry);
    }

    [Theory]
    [InlineData(PendingCommandTerminalOutcome.Confirmed, false)]
    [InlineData(PendingCommandTerminalOutcome.IdempotentConfirmed, false)]
    [InlineData(PendingCommandTerminalOutcome.Confirmed, true)]
    public async Task MaterialOutcomeForAlreadyMaterializedRowIsNeitherDisplayedNorAnnounced(
        PendingCommandTerminalOutcome outcome, bool beforeMount)
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken);
        IRenderedComponent<CounterProjectionView> grid;
        if (beforeMount) {
            ResolveMaterialOutcome("existing-row", outcome, useSecondIdentity: false);
            indicators.Snapshot(ViewKey).ShouldHaveSingleItem();
            grid = Render<CounterProjectionView>();
        }
        else {
            grid = Render<CounterProjectionView>();
            await grid.InvokeAsync(() => ResolveMaterialOutcome("existing-row", outcome, useSecondIdentity: false));
        }

        grid.WaitForAssertion(() => indicators.Snapshot(ViewKey).ShouldBeEmpty());
        grid.FindAll(Cue).ShouldBeEmpty();
        spoken.ShouldBeEmpty();

        await grid.InvokeAsync(() => ResolveMaterialOutcome("not-materialized", outcome, useSecondIdentity: true));
        grid.WaitForAssertion(() =>
        {
            grid.Find(Cue).TextContent.Trim().ShouldBe("Updated row: not-materialized.");
            spoken.ShouldBe(["Updated row: not-materialized."]);
        });
    }

    [Theory]
    [InlineData("current")]
    [InlineData("stale")]
    [InlineData("unrelated")]
    [InlineData("cache-only")]
    [InlineData("cache-replaced-delivered")]
    [InlineData("overlap-canceled")]
    public async Task OnlyProviderDeliveredCurrentRowsCanDismissMaterialOutcome(string pageKind)
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(call => Task.FromResult(
                new ProjectionPageResult([new CounterProjection { Id = call.ArgAt<int>(1) == 1 ? "overlap-row" : "paged-row", Count = 2 }], 600, "etag")));
        Services.Replace(ServiceDescriptor.Singleton(loader));
        await InitializeStoreAsync();
        Seed([.. Enumerable.Range(0, 500).Select(index => "initial-" + index.ToString(CultureInfo.InvariantCulture))]);
        var grid = Render<CounterProjectionView>();
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> page = default;
        await grid.InvokeAsync(() => page = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
            typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(grid.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
        (await page.ConfigureAwait(true)).Items.Single().Id.ShouldBe("paged-row");

        var pageState = Services.GetRequiredService<IState<LoadedPageState>>();
        string request = pageState.Value.ActiveRequestIdentityByView[ViewKey];
        long requestGeneration = pageState.Value.ActiveRequestGenerationByView[ViewKey];
        var dispatcher = Services.GetRequiredService<IDispatcher>();
        if (pageKind == "stale")
        {
            await grid.InvokeAsync(() => dispatcher.Dispatch(
                new MarkProjectionStaleAction(ViewKey, 0, pageState.Value.ScopeGeneration, request, requestGeneration)));
            pageState.Value.StalePages.ShouldContain((ViewKey, 0));
        }

        using CancellationTokenSource canceledOverlap = new();
        if (pageKind == "overlap-canceled")
        {
            ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> overlap = default;
            var overlappingRequest = new Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>
            {
                StartIndex = 1,
                Count = 10,
                CancellationToken = canceledOverlap.Token,
            };
            await grid.InvokeAsync(() => overlap = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
                typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(grid.Instance, [overlappingRequest])!);
            (await overlap.AsTask().WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken)).Items.Single().Id.ShouldBe("overlap-row");
            await canceledOverlap.CancelAsync();
            await grid.InvokeAsync(() => grid.Instance.HandleScrollAsync(ViewKey, 88d));
        }

        string target = "paged-row";
        if (pageKind is "unrelated" or "cache-only" or "cache-replaced-delivered")
        {
            int offset = pageKind == "unrelated" ? 300 : 0;
            const string CacheOnlyRow = "cache-only-row";
            if (pageKind != "cache-replaced-delivered") { target = CacheOnlyRow; }
            await grid.InvokeAsync(() => dispatcher.Dispatch(
                new LoadPageSucceededAction(ViewKey, offset, [new CounterProjection { Id = CacheOnlyRow }], 600, 0)
                {
                    OriginScopeGeneration = pageState.Value.ScopeGeneration,
                    RequestIdentity = request,
                    RequestGeneration = requestGeneration,
                }));
            pageState.Value.PagesByKey[(ViewKey, offset)].OfType<CounterProjection>().Single().Id.ShouldBe(CacheOnlyRow);
        }

        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken);
        await grid.InvokeAsync(() => ResolveMaterialOutcome(target, PendingCommandTerminalOutcome.IdempotentConfirmed,
            useSecondIdentity: false));
        if (pageKind is "current" or "cache-replaced-delivered" or "overlap-canceled")
        {
            grid.WaitForAssertion(() => indicators.Snapshot(ViewKey).ShouldBeEmpty());
            grid.FindAll(Cue).ShouldBeEmpty();
            spoken.ShouldBeEmpty();
        }
        else
        {
            grid.WaitForAssertion(() =>
            {
                grid.Find(Cue).TextContent.Trim().ShouldBe($"Updated row: {target}.");
                spoken.ShouldBe([$"Updated row: {target}."]);
            });
        }
    }

    [Fact]
    public async Task CustomBodyWithoutGeneratedRowsRetainsTheCue()
    {
        Services.AddViewOverride<CounterProjection, RowlessCounterReplacement>();
        await InitializeStoreAsync();
        Seed("state-only-row");
        var grid = Render<CounterProjectionView>();
        grid.FindComponents<RowlessCounterReplacement>().ShouldHaveSingleItem();
        grid.FindComponents<Microsoft.FluentUI.AspNetCore.Components.FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken);
        await grid.InvokeAsync(() => ResolveMaterialOutcome("state-only-row", PendingCommandTerminalOutcome.Confirmed,
            useSecondIdentity: false));
        grid.WaitForAssertion(() =>
        {
            grid.Find(Cue).TextContent.Trim().ShouldBe("Updated row: state-only-row.");
            spoken.ShouldBe(["Updated row: state-only-row."]);
        });
    }

    private void ResolveMaterialOutcome(string entity, PendingCommandTerminalOutcome outcome, bool useSecondIdentity)
    {
        string message = useSecondIdentity ? "01BRZ3NDEKTSV4RRFFQ69G5FAV" : "01ARZ3NDEKTSV4RRFFQ69G5FAV";
        string correlation = useSecondIdentity ? "01DPZ3NDEKTSV4RRFFQ69G5FAV" : "01CPZ3NDEKTSV4RRFFQ69G5FAV";
        var pending = Services.GetRequiredService<IPendingCommandStateService>();
        var resolver = Services.GetRequiredService<IPendingCommandOutcomeResolver>();
        DateTimeOffset now = _time.GetUtcNow();
        var target = new CommandTargetSnapshot("Counter.Domain.CounterProjection", ViewKey, entity,
            CommandTargetChangeKind.Update, null, null, "test-tenant", "test-user", now);
        pending.Register(new(correlation, message, "TestCommand", "Counter.Domain.CounterProjection", ViewKey,
            entity, SubmittedAt: now) { TargetSnapshot = target }).Status.ShouldBe(PendingCommandRegistrationStatus.Registered);
        var result = resolver.Resolve(new(PendingCommandOutcomeSource.LiveNudgeRefresh, outcome, MessageId: message,
            ObservedAt: now) { Materiality = CommandMateriality.Material });
        result.Entry.ShouldNotBeNull().Status.ShouldBe(outcome == PendingCommandTerminalOutcome.IdempotentConfirmed
            ? PendingCommandStatus.IdempotentConfirmed
            : PendingCommandStatus.Confirmed);
    }

    [Fact]
    public async Task MaterializationFilterRequeryAndDismissalRemoveSilently()
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var grid = Render<CounterProjectionView>();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        List<string> audible = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken, audible);
        foreach (string removal in new[] { "materialize", "filter-requery", "dismiss" })
        {
            indicators.Add(Entry(removal, removal));
            grid.WaitForAssertion(() => {
                grid.FindAll(Cue).Count.ShouldBe(1);
                spoken.ShouldContain($"Updated row: {removal}.");
            });
            int before = audible.Count;
            if (removal == "materialize") await grid.InvokeAsync(() => Seed(removal));
            else if (removal == "filter-requery")
                await grid.InvokeAsync(() => Services.GetRequiredService<IDispatcher>()
                    .Dispatch(new ColumnFilterChangedAction(ViewKey, "Id", "filtered-row")));
            else indicators.DismissMaterialized(ViewKey, removal);
            grid.WaitForAssertion(() => grid.FindAll(Cue).ShouldBeEmpty());
            audible.Count.ShouldBe(before);
        }
        spoken.ShouldBe(["Updated row: materialize.", "Updated row: filter-requery.", "Updated row: dismiss."]);
    }

    [Fact]
    public async Task GeneratedFilterActionRequeriesRealPageAndSilentlyRemovesFirstTransition()
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        IImmutableDictionary<string, string>? queriedFilters = null;
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(call => {
                queriedFilters = call.ArgAt<IImmutableDictionary<string, string>>(3);
                return Task.FromResult(new ProjectionPageResult([new CounterProjection { Id = "filtered-row", Count = 2 }], 1, "etag"));
            });
        Services.Replace(ServiceDescriptor.Singleton(loader));
        await InitializeStoreAsync();
        Seed("existing-row");
        var grid = Render<CounterProjectionView>();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        List<string> audible = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken, audible);
        NewItemIndicatorEntry first = Entry("fresh-row", "message-one");
        indicators.Add(first);
        grid.WaitForAssertion(() => spoken.Count.ShouldBe(1));
        _time.Advance(TimeSpan.FromSeconds(5));
        indicators.Add(Entry("fresh-row", "later-message"));
        indicators.Snapshot(ViewKey).ShouldHaveSingleItem().ShouldBe(first);
        int before = audible.Count;
        await grid.InvokeAsync(() => Services.GetRequiredService<IDispatcher>()
            .Dispatch(new ColumnFilterChangedAction(ViewKey, "Id", "filtered-row")));
        grid.WaitForAssertion(() => grid.FindAll(Cue).ShouldBeEmpty());
        audible.Count.ShouldBe(before);
        ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>> page = default;
        await grid.InvokeAsync(() => page = (ValueTask<Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderResult<CounterProjection>>)
            typeof(CounterProjectionView).GetMethod("LoadPageAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(grid.Instance, [default(Microsoft.FluentUI.AspNetCore.Components.GridItemsProviderRequest<CounterProjection>)])!);
        (await page.ConfigureAwait(true)).Items.Single().Id.ShouldBe("filtered-row");
        queriedFilters.ShouldNotBeNull()["Id"].ShouldBe("filtered-row");
        Services.GetRequiredService<IState<LoadedPageState>>().Value.PagesByKey[(ViewKey, 0)]
            .OfType<CounterProjection>().Single().Id.ShouldBe("filtered-row");
        indicators.Snapshot(ViewKey).ShouldBeEmpty();
        spoken.ShouldBe(["Updated row: fresh-row."]);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("user")]
    [InlineData("missing-tenant")]
    [InlineData("missing-user")]
    public async Task ScopeChangeClearsCueAndClaimsBeforeNewScopeRendersWithoutSpeech(string change)
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var grid = Render<CounterProjectionView>();
        var indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        List<string> spoken = [];
        List<string> audible = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken, audible);
        var entry = Entry("fresh-row", "message");
        indicators.Add(entry);
        grid.WaitForAssertion(() => spoken.Count.ShouldBe(1));
        int before = audible.Count;
        if (change == "tenant") _scope.TenantId = "other-tenant";
        if (change == "user") _scope.UserId = "other-user";
        if (change == "missing-tenant") _scope.TenantId = null;
        if (change == "missing-user") _scope.UserId = " ";
        indicators.Snapshot(ViewKey).ShouldBeEmpty();
        grid.WaitForAssertion(() =>
        {
            grid.FindAll(Cue).ShouldBeEmpty();
            grid.Find(Status).TextContent.ShouldNotContain("fresh-row");
        });
        audible.Count.ShouldBe(before);
        _scope.TenantId = "test-tenant";
        _scope.UserId = "test-user";
        FreshRowAnnouncementLedger ledger = Services.GetRequiredService<FreshRowAnnouncementLedger>();
        ledger.TryClaim(entry).ShouldBeFalse();
        _time.Advance(TimeSpan.FromMilliseconds(1));
        ledger.TryClaim(Entry("fresh-row", "message")).ShouldBeTrue();
        spoken.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("unknown-materiality")]
    [InlineData("unknown-identity")]
    [InlineData("no-op")]
    [InlineData("delete")]
    [InlineData("rejected")]
    [InlineData("needs-review")]
    [InlineData("server-allocated")]
    public async Task SuppressedOutcomeProducesNeitherCueNorAm21(string scenario)
    {
        await InitializeStoreAsync();
        Seed("existing-row");
        var grid = Render<CounterProjectionView>();
        const string message = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
        const string correlation = "01CPZ3NDEKTSV4RRFFQ69G5FAV";
        var pending = Services.GetRequiredService<IPendingCommandStateService>();
        var resolver = Services.GetRequiredService<IPendingCommandOutcomeResolver>();
        var target = scenario is "unknown-identity" or "server-allocated" ? null : new CommandTargetSnapshot(
            "Counter.Domain.CounterProjection", ViewKey, "fresh-row",
            scenario == "delete" ? CommandTargetChangeKind.Delete : CommandTargetChangeKind.Update,
            null, null, "test-tenant", "test-user", _time.GetUtcNow());
        pending.Register(new(correlation, message, "TestCommand", "Counter.Domain.CounterProjection", ViewKey,
            scenario == "server-allocated" ? null : "fresh-row", SubmittedAt: _time.GetUtcNow()) { TargetSnapshot = target });
        List<string> spoken = [];
        using var subscription = ObserveFreshSpeech(Services.GetRequiredService<ISurfaceAnnouncementCoordinator>(), spoken);
        resolver.Resolve(new(PendingCommandOutcomeSource.LiveNudgeRefresh,
            scenario == "rejected" ? PendingCommandTerminalOutcome.Rejected
                : scenario == "needs-review" ? PendingCommandTerminalOutcome.NeedsReview : PendingCommandTerminalOutcome.Confirmed,
            MessageId: message, ObservedAt: _time.GetUtcNow()) {
            Materiality = scenario == "unknown-materiality" ? CommandMateriality.Unknown
                : scenario == "no-op" ? CommandMateriality.NoOp : CommandMateriality.Material,
        });
        await grid.InvokeAsync(() => grid.Render());
        grid.FindAll(Cue).ShouldBeEmpty();
        spoken.ShouldBeEmpty();
    }

    private static IDisposable ObserveFreshSpeech(ISurfaceAnnouncementCoordinator speech, List<string> spoken, List<string>? audible = null) =>
        speech.SubscribeWithReplay("projection:" + ViewKey, (message, revision) => {
            if (message.Length == 0
                || speech is SurfaceAnnouncementCoordinator coordinator && coordinator.IsSilentRevision("projection:" + ViewKey, revision))
                return;
            audible?.Add(message);
            if (message.StartsWith("Updated row:", StringComparison.Ordinal))
                spoken.Add(message);
        });

    private NewItemIndicatorEntry Entry(string entity, string message) => new(ViewKey, entity, message, _time.GetUtcNow());

    private void Seed(params string[] keys) => Services.GetRequiredService<IDispatcher>().Dispatch(
        new CounterProjectionLoadedAction("seed", [.. keys.Select(key => new CounterProjection { Id = key, Count = 1 })]) {
            ScopeTenantId = _scope.TenantId, ScopeUserId = _scope.UserId,
        });
}
