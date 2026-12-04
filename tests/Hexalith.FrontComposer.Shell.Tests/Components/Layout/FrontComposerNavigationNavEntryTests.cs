using Bunit;
using Bunit.TestDoubles;

using AngleSharp.Dom;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Components.Layout;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FluentUI.AspNetCore.Components;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>
/// Pins the declarative navigation-entry rendering added so domain modules can contribute their
/// left-menu items to the global shell nav as plain data (<see cref="FrontComposerNavEntry"/>),
/// rendered entirely by the framework. Covers: entry → FluentNavItem under its bounded-context
/// category, projection + entry coexistence, the empty-projections-but-has-entries category gap,
/// disabled affordance + reason, policy gating, and orphan (no-manifest) bounded contexts.
/// </summary>
public sealed class FrontComposerNavigationNavEntryTests : LayoutComponentTestBase {
    private const string TestPolicy = "fc.nav.test.policy";

    private readonly IFrontComposerRegistry _registry;
    private readonly IFrontComposerNavEntryRegistry _navRegistry;
    private readonly BunitAuthorizationContext _auth;

    public FrontComposerNavigationNavEntryTests() {
        _registry = Substitute.For<IFrontComposerRegistry, IFrontComposerNavEntryRegistry>();
        _navRegistry = (IFrontComposerNavEntryRegistry)_registry;
        _registry.GetManifests().Returns([]);
        _navRegistry.GetNavEntries().Returns([]);
        Services.Replace(ServiceDescriptor.Singleton(_registry));

        IUlidFactory ulidFactory = Substitute.For<IUlidFactory>();
        ulidFactory.NewUlid().Returns("01J0TEST0000000000000000000");
        Services.Replace(ServiceDescriptor.Singleton(ulidFactory));

        // Reuse the base's authorization context (wired before any provider build). Default state is
        // not-authorized; bUnit's fake authorization grants AuthorizeView Policy checks via SetPolicies(...).
        _auth = Authorization;

        EnsureStoreInitialized();
    }

    [Fact]
    public void RegisteredNavEntry_RendersAsNavItem_UnderItsBoundedContextCategory_EvenWithEmptyProjections() {
        // D1 gap: a manifest with empty projections still surfaces a tile+flyout when it has nav entries.
        // Two entries keep the flyout in play (a lone entry navigates directly with no flyout — see
        // FrontComposerNavigationTests.SingleDestinationContext_RendersNoFlyout_AndNavigatesOnTileClick).
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("tenants", "Tenants", "/tenants"),
            new FrontComposerNavEntry("tenants", "My tenants", "/tenants/my"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-tenants\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-flyout-tenants\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-entry-tenants-tenants\"");
            cut.Markup.ShouldContain("data-href=\"/tenants\"");
            cut.Markup.ShouldContain("Tenants");
        });
    }

    [Fact]
    public void NavEntries_RenderAlongsideProjectionItems_ForTheSameBoundedContext() {
        _registry.GetManifests().Returns([
            new DomainManifest(
                "Tenants",
                "tenants",
                Projections: ["Tenants.Domain.Projections.TenantView"],
                Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("tenants", "My tenants", "/tenants/my"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            // Projection item (D2 route convention) and the explicit entry both render in the flyout.
            cut.Markup.ShouldContain("data-href=\"/tenants/tenant-view\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-entry-tenants-my-tenants\"");
            cut.Markup.ShouldContain("data-href=\"/tenants/my\"");
        });
    }

    [Fact]
    public void DisabledNavEntry_DoesNotCreateAnEmptyMoreMenu() {
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry(
                "tenants",
                "Audit",
                "/should-not-link",
                Enabled: false,
                DisabledReason: "Pick a tenant first."),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.Markup.ShouldNotContain("fc-nav-flyout-trigger-tenants");
        cut.Markup.ShouldNotContain("href=\"/should-not-link\"");
    }

    [Fact]
    public void GatedNavEntry_IsHidden_WhenTheUserDoesNotSatisfyThePolicy() {
        _auth.SetNotAuthorized();
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("tenants", "Global Administrators", "/global-administrators", RequiredPolicy: TestPolicy),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("data-testid=\"fc-nav-entry-tenants-global-administrators\"");
            cut.Markup.ShouldNotContain("/global-administrators");
            cut.FindAll("[data-testid='fc-nav-flyout-trigger-tenants']").ShouldBeEmpty();
        });
    }

    [Fact]
    public void GatedNavEntry_IsShown_WhenTheUserSatisfiesThePolicy() {
        _auth.SetAuthorized("operator");
        _auth.SetPolicies(TestPolicy);
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("tenants", "Global Administrators", "/global-administrators", RequiredPolicy: TestPolicy),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-nav-entry-tenants-global-administrators\"");
            cut.Markup.ShouldContain("data-href=\"/global-administrators\"");
            cut.Find("[data-testid='fc-nav-flyout-trigger-tenants']").ShouldNotBeNull();
        });
    }

    [Theory]
    [InlineData("/admin/parties")]
    [InlineData("/me")]
    public void NonPrefixPartyDestinationKeepsOnlyItsOwningModuleActive(string route) {
        _auth.SetAuthorized("operator");
        _registry.GetManifests().Returns([
            new DomainManifest("Parties", "Parties", [], []),
            new DomainManifest("Tenants", "Tenants", [], []),
        ]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("Parties", "Admin Parties", "/admin/parties"),
            new FrontComposerNavEntry("Parties", "My profile", "/me"),
        ]);
        Services.GetRequiredService<NavigationManager>().NavigateTo(route);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.Find("[data-testid='fc-nav-context-Parties']").GetAttribute("data-active").ShouldBe("true");
        cut.Find("[data-testid='fc-nav-context-Tenants']").GetAttribute("data-active").ShouldBe("false");
        cut.FindAll("[data-testid^='fc-nav-context-'][data-active='true']").Count.ShouldBe(1);
    }

    [Fact]
    public void OrphanBoundedContext_WithEntriesButNoManifest_RendersItsOwnCategory() {
        // An orphan bounded context (entries but no manifest) renders its own tile+flyout. Two entries
        // keep the flyout in play — a lone orphan entry navigates directly (covered by
        // FrontComposerNavigationTests.SingleDestinationContext_RendersNoFlyout_AndNavigatesOnTileClick).
        _registry.GetManifests().Returns([]);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("standalone", "Standalone page", "/standalone"),
            new FrontComposerNavEntry("standalone", "Standalone settings", "/standalone/settings"),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-nav-context-standalone\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-flyout-standalone\"");
            cut.Markup.ShouldContain("data-testid=\"fc-nav-entry-standalone-standalone-page\"");
            cut.Markup.ShouldContain("data-href=\"/standalone\"");
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PolicyOnlyOrphanFlyoutFollowsAuthorizationWithoutDirectNavigation(bool enabled) {
        const string Target = "/standalone/restricted";
        const string OtherPolicy = "fc.nav.other.policy";
        _auth.SetAuthorized("different-policy operator");
        _auth.SetPolicies(OtherPolicy);
        BunitJSModuleInterop menu = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-menu.js");
        _ = menu.Setup<bool>("openMenu").SetResult(true);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry(
                "standalone", "Restricted", Target, RequiredPolicy: TestPolicy,
                Enabled: enabled, DisabledReason: "Pick a tenant first."),
        ]);

        // Publish fresh authentication-state tasks explicitly, as the host's authentication cascade does.
        AuthenticationStateProvider authStateProvider = Services.GetRequiredService<AuthenticationStateProvider>();
        static void ConfigureChild(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) {
            builder.OpenComponent<FrontComposerNavigation>(0);
            builder.CloseComponent();
        }

        void SetAuthParameters(ComponentParameterCollectionBuilder<CascadingValue<Task<AuthenticationState>>> parameters) {
            _ = parameters
                .Add(component => component.Value, authStateProvider.GetAuthenticationStateAsync())
                .Add(component => component.ChildContent, ConfigureChild);
        }

        IRenderedComponent<CascadingValue<Task<AuthenticationState>>> wrapper =
            Render<CascadingValue<Task<AuthenticationState>>>(SetAuthParameters);
        IRenderedComponent<FrontComposerNavigation> cut = wrapper.FindComponent<FrontComposerNavigation>();

        AssertOrphanFlyoutAbsent(cut);
        _auth.SetAuthorized("authorized operator");
        _auth.SetPolicies(TestPolicy);
        wrapper.Render(SetAuthParameters);
        wrapper.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-nav-context-standalone']").ShouldNotBeNull();
            cut.Find("[data-testid='fc-nav-flyout-standalone']").ShouldNotBeNull();
            cut.FindComponent<FluentMenuButton>().ShouldNotBeNull();
            cut.FindComponent<FluentTooltip>().Instance.Anchor.ShouldBe("fc-rail-standalone");
            cut.FindComponent<FluentMenuItem>().Instance.Disabled.ShouldBe(!enabled);
            cut.Find("[data-testid='fc-nav-entry-standalone-restricted']").GetAttribute("data-href")
                .ShouldBe(enabled ? Target : null);
            if (!enabled) {
                cut.Find("[data-testid='fc-nav-entry-standalone-restricted-reason']").TextContent
                    .ShouldContain("Pick a tenant first.");
            }
        });

        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        string originalUri = navigation.Uri;
        cut.Find("[data-testid='fc-nav-context-standalone']").Click();
        navigation.Uri.ShouldBe(originalUri);
        menu.Invocations.Where(invocation => invocation.Identifier == "openMenu").ShouldHaveSingleItem()
            .Arguments.ShouldBe(["fc-nav-flyout-menu-standalone", "fc-rail-standalone"]);

        _auth.SetAuthorized("different-policy operator");
        _auth.SetPolicies(OtherPolicy);
        wrapper.Render(SetAuthParameters);
        wrapper.WaitForAssertion(() => AssertOrphanFlyoutAbsent(cut));
    }

    [Fact]
    public void PolicyOnlyOrphanFlyoutShowsOnlyTheSecondAuthorizedEntry() {
        const string AllowedPolicy = "fc.nav.allowed.policy";
        _auth.SetAuthorized("operator");
        _auth.SetPolicies(AllowedPolicy);
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry(
                "standalone", "Restricted", "/standalone/restricted", Order: 0, RequiredPolicy: TestPolicy),
            new FrontComposerNavEntry(
                "standalone", "Allowed", "/standalone/allowed", Order: 1, RequiredPolicy: AllowedPolicy),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-nav-flyout-standalone']").ShouldNotBeNull();
            cut.Find("[data-testid='fc-nav-entry-standalone-allowed']").GetAttribute("data-href")
                .ShouldBe("/standalone/allowed");
            cut.FindAll("[data-testid^='fc-nav-entry-standalone-']").ShouldHaveSingleItem();
            cut.Markup.ShouldNotContain("/standalone/restricted");
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MixedOrphanFlyoutRetainsUngatedEntryAndHidesDeniedEntry(bool publicEnabled) {
        _auth.SetNotAuthorized();
        _navRegistry.GetNavEntries().Returns([
            new FrontComposerNavEntry("standalone", "Restricted", "/standalone/restricted", RequiredPolicy: TestPolicy),
            new FrontComposerNavEntry(
                "standalone", "Public", "/standalone/public",
                Enabled: publicEnabled, DisabledReason: "Pick a tenant first."),
        ]);

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-nav-context-standalone']").ShouldNotBeNull();
            cut.Find("[data-testid='fc-nav-flyout-standalone']").ShouldNotBeNull();
            cut.Find("[data-testid='fc-nav-entry-standalone-public']").GetAttribute("data-href")
                .ShouldBe(publicEnabled ? "/standalone/public" : null);
            cut.FindAll("[data-testid='fc-nav-entry-standalone-restricted']").ShouldBeEmpty();
            cut.Markup.ShouldNotContain("/standalone/restricted");
        });
    }

    private static void AssertOrphanFlyoutAbsent(IRenderedComponent<FrontComposerNavigation> cut) {
        cut.FindAll("[data-testid='fc-nav-context-standalone'], [data-testid='fc-nav-flyout-standalone'], #fc-nav-flyout-menu-standalone")
            .ShouldBeEmpty();
        cut.FindComponents<FluentTooltip>().ShouldBeEmpty();
        cut.Markup.ShouldNotContain("/standalone/restricted");
    }

    // ── Single-active highlighting (correct-course 2026-06-19) ───────────────────────────────────
    // The Module entry owns the active marker for its subroutes. Secondary destinations remain
    // discoverable in the flyout without competing with the Module's one current item.

    [Fact]
    public void ActiveHighlight_ModuleOwnsCurrentRoute_SecondaryEntryIsNotPromoted() {
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns(TenantsNavEntries());

        Services.GetRequiredService<NavigationManager>().NavigateTo("/tenants/users");

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IReadOnlyList<IElement> active = ActiveItems(cut);
            active.Count.ShouldBe(1, "exactly one nav item may carry the active (Prefix) match");
            active[0].GetAttribute("data-href").ShouldBe("/tenants");
            cut.Find("[data-href=\"/tenants/users\"]").HasAttribute("aria-current").ShouldBeFalse();
        });
    }

    [Fact]
    public void ActiveHighlight_DetailPage_KeepsItsSectionAncestorLit() {
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns(TenantsNavEntries());

        // A tenant detail page (/tenants/{id}) is not itself a nav entry.
        Services.GetRequiredService<NavigationManager>().NavigateTo("/tenants/01HTENANTID");

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => {
            IReadOnlyList<IElement> active = ActiveItems(cut);
            active.Count.ShouldBe(1, "a detail page keeps exactly its section ancestor lit");
            active[0].GetAttribute("data-href").ShouldBe("/tenants");
        });
    }

    [Fact]
    public void ActiveHighlight_UnrelatedRoute_LeavesNothingActive() {
        _registry.GetManifests().Returns([
            new DomainManifest("Tenants", "tenants", Projections: [], Commands: []),
        ]);
        _navRegistry.GetNavEntries().Returns(TenantsNavEntries());

        Services.GetRequiredService<NavigationManager>().NavigateTo("/settings");

        IRenderedComponent<FrontComposerNavigation> cut = Render<FrontComposerNavigation>();

        cut.WaitForAssertion(() => ActiveItems(cut).ShouldBeEmpty());
    }

    private static FrontComposerNavEntry[] TenantsNavEntries() => [
        new FrontComposerNavEntry("tenants", "All tenants", "/tenants"),
        new FrontComposerNavEntry("tenants", "My tenants", "/tenants/my"),
        new FrontComposerNavEntry("tenants", "User lookup", "/tenants/users"),
    ];

    private static IReadOnlyList<IElement> ActiveItems(IRenderedComponent<FrontComposerNavigation> cut)
        => [.. cut.Nodes.QuerySelectorAll("[data-href][aria-current='page']")];
}
