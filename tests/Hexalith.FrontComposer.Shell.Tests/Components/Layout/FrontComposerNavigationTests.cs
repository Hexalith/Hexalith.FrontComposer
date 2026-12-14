// ATDD RED PHASE — Story 3-2 Task 10.1 (D1, D2, D11, D16, D18; AC1, AC3, AC6)
// Fails at compile until Task 6 (FrontComposerNavigation component) lands.

using System.Collections.Immutable;

using AngleSharp.Dom;

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Components.Layout;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.Routing;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.CapabilityDiscovery;
using Hexalith.FrontComposer.Shell.State.Navigation;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>
/// Story 3-2 Task 10.1 — framework-owned sidebar component tests.
/// Covers D1 (one category per manifest; commands excluded; empty projections → hide category),
/// D2 (convention route), D11 (NavGroupToggledAction dispatch on expand change),
/// D16 (DOM tab reachability), D18 (auto-populate — tested via FrontComposerShellTests), AC1/AC3/AC6.
/// </summary>
public sealed class FrontComposerNavigationTests : LayoutComponentTestBase {
    private readonly IFrontComposerRegistry _registry;
    private readonly IFrontComposerNavEntryRegistry _navRegistry;
    private readonly IUlidFactory _ulidFactory;

    public FrontComposerNavigationTests() {
        _registry = Substitute.For<IFrontComposerRegistry, IFrontComposerNavEntryRegistry>();
        _navRegistry = (IFrontComposerNavEntryRegistry)_registry;
        _navRegistry.GetNavEntries().Returns([]);
        Services.Replace(ServiceDescriptor.Singleton(_registry));

        _ulidFactory = Substitute.For<IUlidFactory>();
        _ulidFactory.NewUlid().Returns("01J0TEST0000000000000000000");
        Services.Replace(ServiceDescriptor.Singleton(_ulidFactory));

        EnsureStoreInitialized();
    }

    [Fact]
    public void RegisteredModuleTileNavigatesToAliasWithoutOpeningFlyout()
    {
        _registry.GetManifests().Returns([new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], [])]);
        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();
        cut.Find("[data-testid='fc-nav-context-Counter']").Click();
        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/counter");
        JSInterop.Invocations.Any(call => call.Identifier == "openMenu").ShouldBeFalse();
    }

    [Theory]
    [InlineData(ViewportTier.Phone, false, false)]
    [InlineData(ViewportTier.Tablet, true, false)]
    [InlineData(ViewportTier.Phone, false, true)]
    public async Task Drawer_AuthorizedModuleActivation_ClosesBeforeNavigation(ViewportTier tier, bool useMenu, bool disposeDuringImport) {
        Authorization.SetAuthorized("operator");
        _registry.GetManifests().Returns([new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], [])]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Restricted", "Private", "/private", RequiredPolicy: "PrivatePolicy"),
            new FrontComposerNavEntry("Counter", "Hidden", "/counter/hidden", RequiredPolicy: "PrivatePolicy"),
            new FrontComposerNavEntry("Counter", "Reports", "/counter/reports"),
        ]);
        Services.GetRequiredService<IDispatcher>().Dispatch(new ViewportTierChangedAction(tier));
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        const string hide = "Microsoft.FluentUI.Blazor.Components.Dialog.Hide";
        string startingUri = navigation.Uri;
        _ = JSInterop.SetupVoid(hide, _ => {
            navigation.Uri.ShouldBe(startingUri);
            return true;
        }).SetVoidResult();
        IRenderedComponent<CascadingValue<LayoutHamburgerCoordinator>> cut = Render<CascadingValue<LayoutHamburgerCoordinator>>(p => p
            .Add(c => c.Value, new LayoutHamburgerCoordinator())
            .AddChildContent<FcHamburgerToggle>(toggle => toggle.AddChildContent<FrontComposerNavigation>()));

        IElement drawer = cut.Find(".fc-navigation-rail--drawer");
        drawer.GetAttribute("style").ShouldBe("width: 100%");
        drawer.QuerySelectorAll("[data-testid='fc-nav-context-Counter']").Length.ShouldBe(1);
        drawer.QuerySelector("[data-testid='fc-nav-context-Restricted']").ShouldBeNull();
        drawer.QuerySelector("[data-href='/counter/hidden']").ShouldBeNull();

        string destination = useMenu ? "/counter/reports" : "/counter";
        string selector = useMenu ? "[data-href='/counter/reports']" : "[data-testid='fc-nav-context-Counter']";
        IElement destinationElement = cut.Find(selector);
        if (disposeDuringImport) {
            // bUnit's SetupModule completes imports immediately. Hold this import across teardown.
            HeldRouteFocusRuntime runtime = new();
            typeof(FrontComposerNavigation).GetProperty("JS", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(cut.FindComponent<FrontComposerNavigation>().Instance, runtime);

            IJSObjectReference module = Substitute.For<IJSObjectReference>();
            Task click = destinationElement.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            cut.WaitForAssertion(() => runtime.ImportAttempts.ShouldBe(1));
            await DisposeComponentsAsync();
            runtime.Import.SetResult(module);
            await click.ConfigureAwait(true);

            await module.Received(1).DisposeAsync();
            JSInterop.Invocations.Any(call => call.Identifier == hide).ShouldBeFalse();
            navigation.Uri.ShouldBe(startingUri);
            return;
        }

        if (useMenu) {
            await destinationElement.TriggerEventAsync("onmenuitemchange", new MenuItemEventArgs { Id = destinationElement.Id });
        }
        else {
            await destinationElement.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        }
        JSInterop.Invocations[hide].Count.ShouldBe(1);
        navigation.Uri.ShouldEndWith(destination);
    }

    [Fact]
    public void DesktopExpanded_RendersUnifiedLabeledRail_WithoutLegacyFluentNavTree() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.Desktop));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IElement rail = cut.Find("[data-testid=\"fc-navigation-rail\"]");
            rail.GetAttribute("data-rail-width").ShouldBe("72");
            IElement tile = cut.Find("[data-testid=\"fc-nav-context-Counter\"]");
            IElement content = tile.QuerySelector(".fc-navigation-rail__tile-content")
                ?? throw new InvalidOperationException("The labeled rail tile must wrap its icon and label in a vertical content stack.");
            string contentClass = content.GetAttribute("class") ?? string.Empty;
            contentClass.ShouldContain("fluent-stack-vertical");
            content.QuerySelector("svg").ShouldNotBeNull();
            content.QuerySelector(".fc-navigation-rail__label")?.TextContent.Trim().ShouldBe("Counter");
            Should.Throw<Bunit.Rendering.ComponentNotFoundException>(
                () => cut.FindComponent<FluentNav>(),
                "Story 8.5 replaces the expanded FluentNav tree with the same rail path used by collapsed mode.");
        });
    }

    [Fact]
    public void LabeledRail_KeepsBadgesOutsideIconLabelStack() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 7));

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.Desktop));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IElement tile = cut.Find("[data-testid=\"fc-nav-context-Counter\"]");
            IElement content = tile.QuerySelector(".fc-navigation-rail__tile-content")
                ?? throw new InvalidOperationException("The labeled rail tile must expose the icon/label stack.");
            IElement badges = tile.QuerySelector(".fc-navigation-rail__tile-badges")
                ?? throw new InvalidOperationException("The rail tile must keep badges separate from icon and label.");

            content.QuerySelector("[data-testid=\"fc-rail-badge-Counter\"]").ShouldBeNull();
            content.QuerySelector("[data-testid=\"fc-rail-new-Counter\"]").ShouldBeNull();
            badges.QuerySelector("[data-testid=\"fc-rail-badge-Counter\"]").ShouldNotBeNull();
            badges.QuerySelector("[data-testid=\"fc-rail-new-Counter\"]").ShouldNotBeNull();
        });
    }

    [Fact]
    public void ContextTile_RendersProjectionFlyoutMenu_WithProjectionAndExplicitEntries() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Counter", "Counter audit", "/counter/audit"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IRenderedComponent<FluentMenu> menu = cut.FindComponents<FluentMenu>()
                .Single(m => m.Markup.Contains("id=\"fc-rail-more-Counter\"", StringComparison.Ordinal));
            IElement flyout = menu.Find("[data-testid=\"fc-nav-flyout-Counter\"]");
            flyout.LocalName.ShouldBe("fluent-menu-list");
            flyout.GetAttribute("role").ShouldBe("menu");

            cut.Markup.ShouldContain("data-testid=\"fc-nav-flyout-projection-Counter-CounterView\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-entry-Counter-counter-audit\"");
        });
    }

    [Fact]
    public void ProjectionFlyout_UnsafeProjectionRoute_OmitsItemAndKeepsValidSibling() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [
                "Counter.Domain.Projections.Counter%5cView",
                "Counter.Domain.Projections.CounterView",
            ], Commands: []),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IElement flyout = cut.Find("[data-testid='fc-nav-flyout-Counter']");
            IElement entry = flyout.QuerySelectorAll("[data-href]").ShouldHaveSingleItem();
            entry.GetAttribute("data-href").ShouldBe("/counter/counter-view");
        });
    }

    [Fact]
    public void ProjectionFlyout_NoSafeDestinations_HidesFlyoutTrigger() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.Counter%5cView"], Commands: []),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.FindAll("[data-testid='fc-nav-flyout-trigger-Counter']").ShouldBeEmpty();
            cut.Find("[data-testid='fc-nav-context-Counter']").ShouldNotBeNull();
        });
    }

    // ── cc-2026-07-03 — single nav-entry tiles navigate directly (no redundant one-item flyout) ──
    // Bug: clicking a bounded-context tile whose only destination is a single nav entry (e.g. Tenants)
    // opened a one-item FluentMenu that rendered as a mispositioned popover overlapping the page. Fix:
    // a context whose sole destination is one plain nav entry navigates on tile click and renders no
    // flyout. Projection-bearing contexts always keep their flyout (it carries per-projection badges),
    // now correctly wrapped in the previously-missing FluentMenuList.

    [Fact]
    public void SoleDestinationHref_ReturnsEntryHref_ForSingleEnabledUngatedEntry()
        => FrontComposerNavigation.SoleDestinationHref(
            [], [new FrontComposerNavEntry("Tenants", "Tenants", "/tenants")])
            .ShouldBe("/tenants");

    [Fact]
    public void SoleDestinationHref_ReturnsNull_ForSingleProjection()
        // Projection-bearing contexts always keep their flyout (it carries each projection's count/"new"
        // badges), even with a single projection — the tile never collapses to direct navigation.
        => FrontComposerNavigation.SoleDestinationHref(
            ["Counter.Domain.Projections.CounterView"], [])
            .ShouldBeNull();

    [Fact]
    public void SoleDestinationHref_ReturnsNull_WhenContextAlsoHasAProjection()
        // A single entry alongside any projection keeps the flyout: 2+ destinations, and projections keep it.
        => FrontComposerNavigation.SoleDestinationHref(
            ["Counter.Domain.Projections.CounterView"],
            [new FrontComposerNavEntry("Counter", "Audit", "/counter/audit")])
            .ShouldBeNull();

    [Fact]
    public void SoleDestinationHref_ReturnsNull_ForMultipleEntries()
        => FrontComposerNavigation.SoleDestinationHref(
            [],
            [
                new FrontComposerNavEntry("Tenants", "All", "/tenants"),
                new FrontComposerNavEntry("Tenants", "Mine", "/tenants/my"),
            ])
            .ShouldBeNull();

    [Fact]
    public void SoleDestinationHref_ReturnsNull_ForSinglePolicyGatedEntry()
        // Gated entries keep the flyout so its AuthorizeView owns visibility — the tile must not navigate
        // straight to a page the user may not be authorized to open.
        => FrontComposerNavigation.SoleDestinationHref(
            [],
            [new FrontComposerNavEntry("Parties", "Parties", "/parties", RequiredPolicy: "PartiesPolicy")])
            .ShouldBeNull();

    [Fact]
    public void SoleDestinationHref_ReturnsNull_ForSingleDisabledEntry()
        // A disabled entry exposes no navigable href → keep the flyout so its disabled reason still renders.
        => FrontComposerNavigation.SoleDestinationHref(
            [],
            [new FrontComposerNavEntry("Counter", "Soon", "/counter/soon", Enabled: false)])
            .ShouldBeNull();

    [Fact]
    public void SingleDestinationContext_RendersNoFlyout_AndNavigatesOnTileClick() {
        // The Tenants case from the bug report: one enabled, un-gated nav entry (orphan context — no
        // matching manifest). Clicking the tile navigates straight to it and renders NO flyout.
        _registry.GetManifests().Returns([]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Tenants", "Tenants", "/tenants"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Tenants\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-nav-flyout-Tenants\"");
            cut.FindComponents<FluentMenu>()
                .Where(m => m.Markup.Contains("id=\"fc-rail-Tenants\"", StringComparison.Ordinal))
                .ShouldBeEmpty();
        });

        NavigationManager nav = Services.GetRequiredService<NavigationManager>();
        cut.Find("[data-testid=\"fc-nav-context-Tenants\"]").Click();
        nav.Uri.ShouldEndWith("/tenants");
    }

    [Fact]
    public void SingleDestinationContext_RejectedUriReportsSafeNavigationFailure() {
        _registry.GetManifests().Returns([]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Tenants", "Broken destination", "http://["),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        string originalUri = navigation.Uri;

        cut.Find("[data-testid=\"fc-nav-context-Tenants\"]").Click();

        navigation.Uri.ShouldBe(originalUri);
        Services.GetRequiredService<NavigationFailureNotifier>().Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void MultiDestinationContext_StillRendersFlyout_WrappedInMenuList() {
        // A 2+ destination context keeps the flyout, now correctly wrapped in FluentMenuList — the missing
        // wrapper (items placed directly in FluentMenu) was why the single item rendered as a bare,
        // mispositioned popover instead of a proper menu.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Counter", "Counter audit", "/counter/audit"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IRenderedComponent<FluentMenu> menu = cut.FindComponents<FluentMenu>()
                .Single(m => m.Markup.Contains("id=\"fc-rail-more-Counter\"", StringComparison.Ordinal));
            _ = menu.FindComponent<FluentMenuList>();
        });
    }

    [Fact]
    public void RendersOneCategoryPerManifest() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", Projections: ["Counter.Domain.Projections.CounterView"], Commands: []),
            new DomainManifest("Orders", "Orders", Projections: ["Orders.Domain.Projections.OrderList"], Commands: []),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("id=\"fc-rail-Counter\"", Case.Sensitive);
            cut.Markup.ShouldContain("id=\"fc-rail-Orders\"", Case.Sensitive);

            // Story 8.5 — lock the e2e selector contract at the unit level.
            cut.Markup.ShouldContain("data-testid=\"fc-navigation-rail\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Counter\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Orders\"");
        });
    }

    [Fact]
    public void RendersOneItemPerProjection() {
        _registry.GetManifests().Returns([
            new DomainManifest(
                Name: "Counter",
                BoundedContext: "Counter",
                Projections: [
                    "Counter.Domain.Projections.CounterView",
                    "Counter.Domain.Projections.CounterHistory",
                    "Counter.Domain.Projections.CounterAudit",
                ],
                Commands: []),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-href=\"/counter/counter-view\"");
            cut.Markup.ShouldContain("data-href=\"/counter/counter-history\"");
            cut.Markup.ShouldContain("data-href=\"/counter/counter-audit\"");
        });
    }

    [Fact]
    public void ProjectionLabelCompatibilityFacade_DelegatesToRoutingHelper() {
        const string projection = "Reporting.Projections.XMLReportView";

        FrontComposerNavigation.ProjectionLabel(projection)
            .ShouldBe(ProjectionRouteBuilder.ProjectionLabel(projection));
    }

    [Fact]
    public void DoesNotRenderCommandsAsNavItems() {
        _registry.GetManifests().Returns([
            new DomainManifest(
                Name: "Counter",
                BoundedContext: "Counter",
                Projections: ["Counter.Domain.Projections.CounterView"],
                Commands: [
                    "Counter.Domain.Commands.IncrementCommand",
                    "Counter.Domain.Commands.DecrementCommand",
                    "Counter.Domain.Commands.ResetCommand",
                ]),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("IncrementCommand");
            cut.Markup.ShouldNotContain("DecrementCommand");
            cut.Markup.ShouldNotContain("ResetCommand");
            cut.Markup.ShouldNotContain("/counter/increment-command");
        });
    }

    [Fact]
    public void RendersModuleWhenProjectionsEmpty() {
        _registry.GetManifests().Returns([
            new DomainManifest(
                Name: "CommandsOnly",
                BoundedContext: "CommandsOnly",
                Projections: [],
                Commands: ["Some.Namespace.SomeCommand"]),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("fc-nav-context-CommandsOnly");
            cut.Markup.ShouldContain("CommandsOnly");
        });
    }

    [Fact]
    public void BuildRouteCompatibilityFacade_DelegatesToRoutingHelper() {
        const string boundedContext = "Reporting";
        const string projection = "Reporting.Projections.XMLReportView";

        FrontComposerNavigation.BuildRoute(boundedContext, projection)
            .ShouldBe(ProjectionRouteBuilder.BuildRoute(boundedContext, projection));
    }

    [Fact]
    public void BuildRouteCompatibilityFacade_NonInternalRoute_RejectsBoundedContext() {
        ArgumentException exception = Should.Throw<ArgumentException>(
            () => FrontComposerNavigation.BuildRoute("/Reporting", "Reporting.Projections.XMLReportView"));

        exception.ParamName.ShouldBe("boundedContext");
    }

    [Theory]
    [InlineData(" ", "CounterView", "/ /counter-view")]
    [InlineData("Counter", " ", "/counter/ ")]
    [InlineData("Counter", "Counter.Projections.", "/counter/")]
    public void BuildRouteCompatibilityFacade_LegacyEdgeInput_PreservesExactRoute(
        string boundedContext,
        string projectionFqn,
        string expected) {
        FrontComposerNavigation.BuildRoute(boundedContext, projectionFqn).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, "CounterView", "boundedContext")]
    [InlineData("", "CounterView", "boundedContext")]
    [InlineData("Counter", null, "projectionFqn")]
    [InlineData("Counter", "", "projectionFqn")]
    public void BuildRouteCompatibilityFacade_InvalidInput_PreservesExceptionParameter(
        string? boundedContext,
        string? projectionFqn,
        string expectedParameter) {
        ArgumentException exception = Should.Throw<ArgumentException>(
            () => FrontComposerNavigation.BuildRoute(boundedContext!, projectionFqn!));

        exception.ParamName.ShouldBe(expectedParameter);
    }

    [Theory]
    [InlineData(false, IconVariant.Regular, "Microsoft.FluentUI.AspNetCore.Components.Icons.Regular.Size20+PersonBoard")]
    [InlineData(true, IconVariant.Filled, "Microsoft.FluentUI.AspNetCore.Components.Icons.Filled.Size20+PersonBoard")]
    public void ResolveNavEntryIcon_SupportsPersonBoardMenuIcon(
        bool filled,
        IconVariant expectedVariant,
        string expectedIconType) {
        Icon icon = FrontComposerNavigation.ResolveNavEntryIcon("Regular.Size20.PersonBoard", filled);

        icon.Name.ShouldBe("PersonBoard");
        icon.Size.ShouldBe(IconSize.Size20);
        icon.Variant.ShouldBe(expectedVariant);
        icon.GetType().FullName.ShouldBe(expectedIconType);
    }

    [Theory]
    [InlineData("/Tenants/Users", "/tenants/users")] // case-insensitive routing → lowercased
    [InlineData("/tenants/", "/tenants")]             // trailing slash trimmed
    [InlineData("tenants", "/tenants")]               // leading slash ensured
    [InlineData("/tenants/users?userId=x", "/tenants/users")] // query stripped
    [InlineData("/tenants#frag", "/tenants")]         // fragment stripped
    [InlineData("", "/")]                             // home → root
    public void NormalizeHref_StripsQueryAndFragment_AndCanonicalizes(string input, string expected)
        => FrontComposerNavigation.NormalizeHref(input).ShouldBe(expected);

    [Theory]
    [InlineData("/tenants/users", "/tenants/users")]            // exact leaf wins
    [InlineData("/tenants/users?userId=abc", "/tenants/users")] // query stripped → leaf still wins
    [InlineData("/tenants/01HTENANTID", "/tenants")]            // detail page → section ancestor stays lit
    [InlineData("/tenants", "/tenants")]                        // container exact
    [InlineData("/tenants/my", "/tenants/my")]                  // sibling leaf
    [InlineData("/elsewhere", null)]                            // no registered route → nothing active
    public void LongestNavPrefix_PicksMostSpecificRegisteredRoute(string current, string? expected) {
        // The Tenants registration: /tenants (container) + /tenants/my + /tenants/users (leaves).
        IReadOnlyList<string> hrefs = [
            FrontComposerNavigation.NormalizeHref("/tenants"),
            FrontComposerNavigation.NormalizeHref("/tenants/my"),
            FrontComposerNavigation.NormalizeHref("/tenants/users"),
        ];

        FrontComposerNavigation.LongestNavPrefix(FrontComposerNavigation.NormalizeHref(current), hrefs)
            .ShouldBe(expected);
    }

    [Fact]
    public void CollapsedGroupsState_DoesNotHideUnifiedRailTile() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new NavGroupToggledAction("c-setup", "Counter", Collapsed: true));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Counter\"");
            Should.Throw<Bunit.Rendering.ComponentNotFoundException>(
                () => cut.FindComponent<FluentNavCategory>(),
                "Story 8.5 keeps CollapsedGroups in the persisted schema, but the rail no longer renders collapsible categories.");
        });
    }

    // Story 8.5 review (2026-06-25): the legacy NavGroupCollapse/Expand component tests were removed.
    // The Aspire-style rail/flyout has no collapsible nav categories, so the component-level
    // OnGroupExpandedChanged handler they drove was dead (no UI trigger) and was deleted. The persisted
    // CollapsedGroups schema and its D13 reducer/seen-set semantics stay covered by NavigationReducerTests
    // (ReduceNavGroupToggled), and CollapsedGroupsState_DoesNotHideUnifiedRailTile above pins that a
    // persisted collapsed group no longer hides a rail tile.

    [Fact]
    public void NavItemsAreTabReachable() {
        // D16 / AC6 — FluentNav uses WAI-ARIA's roving-tabindex pattern: at most one nav item
        // carries tabindex="0" at a time, the rest get tabindex="-1" by design. The invariant worth
        // asserting at the framework seam is (a) nav items are rendered (visible in DOM), and
        // (b) at least one is currently tab-reachable, meaning the composite widget is entered
        // via the first item. Fluent UI's roving-focus logic owns the mid-widget transitions.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter",
                Projections: ["Counter.Domain.Projections.CounterView"],
                Commands: []),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IReadOnlyList<AngleSharp.Dom.IElement> focusableNavItems = [..
                cut.Nodes.QuerySelectorAll("a[href], button, [tabindex]:not([tabindex='-1'])")];
            focusableNavItems.ShouldNotBeEmpty(
                "The rendered navigation must expose at least one tab-reachable control at the framework seam.");
        });
    }

    [Fact]
    public void RendersIconOnlyRailAtCompactDesktop() {
        // Story 8.5 — CompactDesktop uses the same unified rail path, in 48px icon-only mode.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.CompactDesktop));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid=\"fc-navigation-rail\"]").GetAttribute("data-rail-width").ShouldBe("48");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Counter\"");
            Should.Throw<Bunit.Rendering.ComponentNotFoundException>(
                () => cut.FindComponent<FluentNav>(),
                "At CompactDesktop the old full FluentNav must not render.");
        });
    }

    [Fact]
    public void RendersLabeledRailAtDesktop() {
        // Story 8.5 — Desktop tier renders the 72px labeled rail.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new ViewportTierChangedAction(ViewportTier.Desktop));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid=\"fc-navigation-rail\"]").GetAttribute("data-rail-width").ShouldBe("72");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-Counter\"");
            Should.Throw<Bunit.Rendering.ComponentNotFoundException>(() => cut.FindComponent<FluentNav>());
        });
    }

    // ── Story 2.2 Task 1 (AC1) — count + projection-"New" badge RENDER pins ──────────────────
    // The tree/grouping/route/click/visibility rules are pinned above and in
    // FrontComposerNavigationCapabilityBadgeTests. What was NOT pinned before this story is the
    // actual badge MARKUP: the count `FluentBadge` (Filled/Brand, fc-nav-badge-{bc}-{label}) and the
    // projection-level "New" `FluentBadge` (Tint/Informative, fc-nav-new-{bc}-{label}). These pins
    // seed BadgeCountsSeededAction + SeenCapabilitiesHydratedAction and assert the rendered output.
    // Resolvable runtime types (System.String/System.Int32) are used so ProjectionTypeResolver maps
    // them to live counts — the same pattern the home + capability-badge suites use.

    private void SeedDiscovery(ImmutableHashSet<string> seen, ImmutableDictionary<Type, int> counts) {
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(seen));
        dispatcher.Dispatch(new BadgeCountsSeededAction(counts));
    }

    [Fact]
    public void AggregateBoundedContextCountPreservesCountsAboveIntMaxValue() {
        DomainManifest manifest = new("Counter", "Counter", [typeof(string).FullName!, typeof(int).FullName!], []);
        var counts = ImmutableDictionary<Type, int>.Empty
            .Add(typeof(string), int.MaxValue)
            .Add(typeof(int), 1);

        FrontComposerNavigation.AggregateBoundedContextCount(manifest, counts).ShouldBe((long)int.MaxValue + 1);
    }

    [Fact]
    public void RepeatedProjectionMembershipAppearsOnceBeforeAndAfterCountsAreSeeded() {
        string projection = typeof(string).FullName!;
        DomainManifest manifest = new("Counter", "Counter", [projection, projection], []);
        var counts = ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 7);

        FrontComposerNavigation.RenderableProjections(manifest).ShouldBe([projection]);
        FrontComposerNavigation.VisibleProjections(manifest, counts).ShouldBe([projection]);
        FrontComposerNavigation.AggregateBoundedContextCount(manifest, counts).ShouldBe(7);
    }

    [Fact]
    public void CountBadge_RendersBrandFilledBadgeWithValue_WhenProjectionCountPositive() {
        // AC1 — count > 0 → FluentBadge Filled/Brand carrying the count text, keyed fc-nav-badge-{bc}-{label}.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 7));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IElement badge = cut.Find("[data-testid=\"fc-nav-badge-Counter-String\"]");
            badge.TextContent.Trim().ShouldBe("7");
        });
    }

    [Fact]
    public void CountBadge_AbsentAndProjectionHidden_WhenResolvedCountIsZero() {
        // AC1 — a resolved projection with count == 0 is filtered out by VisibleProjections once
        // counts are seeded, so neither the nav item nor its count badge render.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 0));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("data-testid=\"fc-nav-badge-Counter-String\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-nav-category-Counter\"");
        });
    }

    [Fact]
    public void CountBadge_Absent_WhenProjectionVisibleButHasNoResolvedCount() {
        // AC1 — exercises the `@if (count > 0)` markup guard with the nav item still visible: an
        // unresolved projection FQN stays visible (VisibleProjections keeps unresolved types) while
        // LookupCount yields 0, so the item renders with NO count badge.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);
        // counts non-empty (seeded mode) but the manifest's projection does not resolve.
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 3));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-href=\"/counter/counter-view\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-nav-badge-Counter-CounterView\"");
        });
    }

    [Theory]
    [InlineData(true, 3, false)]   // seen + count > 0 → no projection "New"
    [InlineData(false, 3, true)]   // unseen + count > 0 → projection "New" visible
    [InlineData(true, 0, false)]   // seen + count 0 → projection hidden → no "New"
    [InlineData(false, 0, false)]  // unseen + count 0 → projection hidden → no "New"
    public void ProjectionNewBadge_Matrix(bool alreadySeen, int count, bool expectNewBadge) {
        // AC1 — projShowsNew = !seen.Contains(proj:{bc}:{type}) && count > 0, keyed fc-nav-new-{bc}-{label}.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        ImmutableHashSet<string> seen = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
        if (alreadySeen) {
            seen = seen.Add($"proj:Counter:{typeof(string).FullName}");
        }

        SeedDiscovery(seen, ImmutableDictionary<Type, int>.Empty.Add(typeof(string), count));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            bool isRendered = cut.Markup.Contains(
                "data-testid=\"fc-nav-new-Counter-String\"",
                StringComparison.Ordinal);
            isRendered.ShouldBe(expectNewBadge);
        });
    }

    [Fact]
    public void MultiProjectionManifest_RendersPerProjectionCountBadges_AndAggregateBcNew() {
        // AC1 — multi-projection manifest exercises LookupCount per item AND
        // AggregateBoundedContextCount for the BC-level "New" badge (bcShowsNew = unseen && Σcount > 0).
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!, typeof(int).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 2).Add(typeof(int), 3));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid=\"fc-nav-badge-Counter-String\"]").TextContent.Trim().ShouldBe("2");
            cut.Find("[data-testid=\"fc-nav-badge-Counter-Int32\"]").TextContent.Trim().ShouldBe("3");
            // aggregate 5 > 0 and bc:Counter unseen → BC-level "New" renders.
            cut.Markup.ShouldContain("data-testid=\"fc-rail-new-Counter\"");
        });
    }

    [Fact]
    public void BcNewBadge_Absent_WhenBoundedContextAlreadySeen() {
        // AC1 — once bc:{BC} is in the seen-set the BC-level "New" badge is suppressed even though
        // the aggregate count is positive.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!, typeof(int).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal).Add("bc:Counter"),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 2).Add(typeof(int), 3));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            // count badges still render…
            cut.Markup.ShouldContain("data-testid=\"fc-nav-badge-Counter-String\"");
            // …but the BC-level "New" is gone.
            cut.Markup.ShouldNotContain("data-testid=\"fc-rail-new-Counter\"");
        });
    }

    // ── Story 2.2 QA gap-pins (AC1) — aria-label render + badge appearance/colour contract ────
    // The dev-story pass pinned the badge TESTIDS + text and claimed the FluentNav aria-label and
    // the Filled/Brand · Tint/Informative appearances were "already pinned", but no assertion
    // covered them: the nav could lose its accessible name or have its badges restyled and every
    // existing pin would still pass. These three pins close that gap.

    [Fact]
    public void Rail_RendersLocalizedNavMenuAriaLabel() {
        // AC1 / FC-A11Y in-scope pin — the navigation rail exposes its accessible name bound to the
        // localized NavMenuAriaLabel resource (not a hardcoded/empty string).
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.Projections.CounterView"], Commands: []),
        ]);

        string expected = Services
            .GetRequiredService<IStringLocalizer<FcShellResources>>()["NavMenuAriaLabel"].Value;

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            expected.ShouldNotBeNullOrWhiteSpace();
            cut.Markup.ShouldContain($"aria-label=\"{expected}\"");
        });
    }

    [Fact]
    public void CountBadge_UsesFilledBrandAppearance_AsShippedContract() {
        // AC1 / Task 1 "do not restyle" — the count badge is FluentBadge Filled/Brand. Both
        // bc:{BC} and proj:{...} are pre-seeded into the seen-set so the ONLY badge rendered is the
        // count badge, making the appearance assertion unambiguous.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)
                .Add("bc:Counter")
                .Add($"proj:Counter:{typeof(string).FullName}"),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 7));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IRenderedComponent<FluentBadge> badge = FindBadgeByTestId(cut, "fc-nav-badge-Counter-String");
            badge.Instance.Appearance.ShouldBe(BadgeAppearance.Filled);
            badge.Instance.Color.ShouldBe(BadgeColor.Brand);
        });
    }

    [Fact]
    public void ProjectionNewBadge_UsesTintInformativeAppearance_AsShippedContract() {
        // AC1 / Task 1 "do not restyle" — the projection-level "New" badge is FluentBadge
        // Tint/Informative. Filtering by the exact fc-nav-new-* testid isolates it from the
        // co-rendered count and BC-level "New" badges.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], Commands: []),
        ]);
        SeedDiscovery(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 4));

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IRenderedComponent<FluentBadge> badge = FindBadgeByTestId(cut, "fc-nav-new-Counter-String");
            badge.Instance.Appearance.ShouldBe(BadgeAppearance.Tint);
            badge.Instance.Color.ShouldBe(BadgeColor.Informative);
        });
    }

    private static IRenderedComponent<FluentBadge> FindBadgeByTestId(
        IRenderedComponent<FrontComposerNavigation> cut,
        string testId)
        => cut.FindComponents<FluentBadge>().Single(b =>
            b.Instance.AdditionalAttributes is not null
            && b.Instance.AdditionalAttributes.TryGetValue("data-testid", out object? value)
            && value is string s
            && string.Equals(s, testId, StringComparison.Ordinal));
}
