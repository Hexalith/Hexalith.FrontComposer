using AngleSharp.Dom;

using Bunit;

using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Components.Layout;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>
/// Handoff <c>frontcomposer-2026-06-19-page-header-landmarks-and-contract-hardening</c> (Requested
/// outcome 1/2) — the shell's single content <c>main</c> landmark (<c>#fc-main-content</c>) exposes an
/// accessible-name contract so a route heading can name it WITHOUT an orphaned page-level
/// <c>aria-labelledby</c> on a non-landmark wrapper. Two naming paths are pinned: the shell
/// <c>ContentLabel</c>/<c>ContentLabelledBy</c> parameters (app-wide static) and the page-driven
/// <see cref="FcContentLabel"/> marker (per-route, via cascaded coordinator). The unlabelled default
/// (the pre-handoff behavior) is also pinned for backward compatibility.
/// </summary>
public sealed class FrontComposerShellContentLandmarkTests : LayoutComponentTestBase {
    [Fact]
    public void MainLandmark_ByDefault_CarriesNoAccessibleNameAttributes() {
        // Backward compatibility: with neither parameter nor <FcContentLabel> set, the landmark
        // emits no aria-label / aria-labelledby (the implicit "main" name), exactly as before.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent("<p>Body</p>"));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.GetAttribute("role").ShouldBe("main");
            main.HasAttribute("aria-label").ShouldBeFalse();
            main.HasAttribute("aria-labelledby").ShouldBeFalse();
        });
    }

    [Fact]
    public void ContentScrollportIsNotASequentialTabStop() {
        // Story 13.6 O5 — Firefox turned the overflowing content scrollport into an unnamed Tab stop.
        // The skip link and route focus both land inside it, so only the sequential stop is removed.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent("<p>Body</p>"));

        cut.WaitForAssertion(() => {
            IElement content = cut.Find(".fc-shell-content");
            content.GetAttribute("tabindex").ShouldBe("-1");
            content.QuerySelector("#fc-main-content").ShouldNotBeNull();
        });
    }

    [Fact]
    public void MainLandmark_WithContentLabelParameter_EmitsAriaLabel() {
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "Tenant operations")
            .AddChildContent("<p>Body</p>"));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.GetAttribute("aria-label").ShouldBe("Tenant operations");
            main.HasAttribute("aria-labelledby").ShouldBeFalse();
        });
    }

    [Fact]
    public void MainLandmark_WithContentLabelledByParameter_EmitsAriaLabelledByAndSuppressesAriaLabel() {
        // aria-labelledby wins over aria-label so the two never compete on the landmark.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "ignored when labelledby is present")
            .Add(c => c.ContentLabelledBy, "tenants-list-heading")
            .AddChildContent("<p>Body</p>"));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.GetAttribute("aria-labelledby").ShouldBe("tenants-list-heading");
            main.HasAttribute("aria-label").ShouldBeFalse();
        });
    }

    [Fact]
    public void MainLandmark_NamedByPageContentLabelMarker_UsesRouteHeadingId() {
        // The page-driven path (Requested outcome 2): a page drops <FcContentLabel LabelledBy=...>
        // into the shell body so the shell-owned main landmark is named by the route heading id,
        // with NO orphaned aria-labelledby on a page-level non-landmark wrapper.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent<FcContentLabel>(fc => fc
                .Add(c => c.LabelledBy, "tenants-detail-heading")
                .AddChildContent("<h1 id=\"tenants-detail-heading\">Tenant detail</h1>")));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.GetAttribute("aria-labelledby").ShouldBe("tenants-detail-heading");
            main.HasAttribute("aria-label").ShouldBeFalse();
        });
    }

    [Fact]
    public void MainLandmark_PageContentLabelMarker_WinsOverShellParameter() {
        // Last-writer-wins precedence: a page-declared <FcContentLabel> overrides the app-wide shell
        // ContentLabelledBy parameter so a route can name the landmark by its own heading.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabelledBy, "app-wide-fallback")
            .AddChildContent<FcContentLabel>(fc => fc
                .Add(c => c.LabelledBy, "page-route-heading")
                .AddChildContent("<p>Body</p>")));

        cut.WaitForAssertion(() =>
            cut.Find("#fc-main-content").GetAttribute("aria-labelledby").ShouldBe("page-route-heading"));
    }

    [Fact]
    public void ModuleLandingPageNamesMainFromItsVisibleFocusableHeading() {
        Services.GetRequiredService<IFrontComposerRegistry>().RegisterDomain(new DomainManifest("Accounting workspace", "Accounting", [], []));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/accounting/overview");
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent<FcModuleLandingPage>(page => page.Add(c => c.Module, "Accounting")));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            IElement heading = main.QuerySelector("h1").ShouldNotBeNull();
            heading.Id.ShouldNotBeNullOrWhiteSpace();
            heading.TextContent.ShouldBe("Accounting workspace");
            heading.GetAttribute("tabindex").ShouldBe("-1");
            main.GetAttribute("aria-labelledby").ShouldBe(heading.Id);
            main.HasAttribute("aria-label").ShouldBeFalse();
            main.QuerySelector("[data-fc-module-tab]").ShouldNotBeNull();
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ModuleLandingPageIgnoresBlankLocalizedHeading(string translatedName) {
        const string ModuleNameKey = "AccountingModuleName";
        IStringLocalizerFactory factory = Substitute.For<IStringLocalizerFactory>();
        IStringLocalizer localizer = Substitute.For<IStringLocalizer>();
        factory.Create(Arg.Any<Type>()).Returns(localizer);
        localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
        localizer[Arg.Any<string>(), Arg.Any<object[]>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
        localizer[ModuleNameKey].Returns(new LocalizedString(ModuleNameKey, translatedName));
        _ = Services.AddSingleton(factory);
        Services.GetRequiredService<IFrontComposerRegistry>().RegisterDomain(new DomainManifest(
            "Accounting workspace", "Accounting", [], [], NameKey: ModuleNameKey, Resource: typeof(FrontComposerShellContentLandmarkTests)));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/accounting/overview");
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent<FcModuleLandingPage>(page => page.Add(c => c.Module, "Accounting")));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            IElement heading = main.QuerySelector("h1").ShouldNotBeNull();
            heading.TextContent.ShouldBe("Accounting workspace");
            heading.Id.ShouldNotBeNullOrWhiteSpace();
            main.GetAttribute("aria-labelledby").ShouldBe(heading.Id);
        });
    }

    [Fact]
    public void ExplicitAdopterLabelTakesPrecedenceOverAutomaticListLabel() {
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "Workspace")
            .AddChildContent<FcContentLabel>(marker => marker
                .Add(c => c.Label, "Adopter orders")
                .AddChildContent<FcAggregateListPage<string>>(page => page
                    .Add(c => c.Heading, "Orders")
                    .Add(c => c.HeadingId, "orders-heading"))));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.QuerySelector("h1").ShouldNotBeNull();
            main.GetAttribute("aria-label").ShouldBe("Adopter orders");
            main.HasAttribute("aria-labelledby").ShouldBeFalse();
        });
    }

    [Fact]
    public void ReplacingModuleWithListAndUnlabelledContentUpdatesMainName() {
        Services.GetRequiredService<IFrontComposerRegistry>().RegisterDomain(new DomainManifest("Accounting", "Accounting", [], []));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/accounting/overview");
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "Workspace")
            .AddChildContent<FcModuleLandingPage>(page => page.Add(c => c.Module, "Accounting")));
        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            IElement heading = main.QuerySelector("h1").ShouldNotBeNull();
            heading.Id.ShouldNotBeNullOrWhiteSpace();
            main.GetAttribute("aria-labelledby").ShouldBe(heading.Id);
        });

        cut.Render(p => p.AddChildContent<FcAggregateListPage<string>>(page => page
            .Add(c => c.Heading, "Orders")
            .Add(c => c.HeadingId, "orders-heading")));
        cut.WaitForAssertion(() => cut.Find("#fc-main-content").GetAttribute("aria-labelledby").ShouldBe("orders-heading"));

        cut.Render(p => p.AddChildContent("<p>Unlabelled route</p>"));
        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.TextContent.ShouldContain("Unlabelled route");
            main.HasAttribute("aria-labelledby").ShouldBeFalse();
            main.GetAttribute("aria-label").ShouldBe("Workspace");
        });
    }

    [Fact]
    public void AutomaticLabelDisposalOnlyClearsTheCurrentOwnerAndRetainsExplicitLabel() {
        FcContentLabelCoordinator coordinator = new();
        FcPageContentLabel oldPage = new();
        FcPageContentLabel currentPage = new();
        coordinator.SetAutomatic(oldPage, null, "module-heading");
        coordinator.Set("Adopter name", null);
        coordinator.SetAutomatic(currentPage, null, "orders-heading");
        coordinator.ResetAutomatic(oldPage);
        coordinator.Label.ShouldBe("Adopter name");
        coordinator.LabelledBy.ShouldBeNull();

        coordinator.Reset();
        coordinator.LabelledBy.ShouldBe("orders-heading");
        coordinator.Set("New adopter name", null);
        coordinator.ResetAutomatic(currentPage);
        coordinator.Label.ShouldBe("New adopter name");
        coordinator.Reset();
        coordinator.HasDeclaration.ShouldBeFalse();
    }

    [Theory]
    [InlineData("orders-heading")]
    [InlineData(null)]
    public void AggregateListNamesMainFromItsVisibleHeading(string? headingId) {
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .AddChildContent<FcAggregateListPage<string>>(page => page
                .Add(c => c.PageTitle, "Order browser title")
                .Add(c => c.Heading, "Localized orders")
                .Add(c => c.HeadingId, headingId)));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            IElement heading = main.QuerySelector("h1").ShouldNotBeNull();
            heading.TextContent.ShouldBe("Localized orders");
            heading.GetAttribute("id").ShouldBe(headingId);
            main.GetAttribute("aria-labelledby").ShouldBe(headingId);
            main.GetAttribute("aria-label").ShouldBe(headingId is null ? heading.TextContent : null);
        });
    }

    [Fact]
    public void AggregateListClearsMainLabelWhenItsHeadingStopsRendering() {
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "Workspace")
            .AddChildContent<FcAggregateListPage<string>>(page => page
                .Add(c => c.PageTitle, "Order browser title")
                .Add(c => c.Heading, "Orders")
                .Add(c => c.HeadingId, "orders-heading")));
        cut.WaitForAssertion(() => cut.Find("#fc-main-content").GetAttribute("aria-labelledby").ShouldBe("orders-heading"));

        cut.Render(p => p.AddChildContent<FcAggregateListPage<string>>(page => page
            .Add(c => c.PageTitle, "Order browser title")
            .Add(c => c.Heading, " ")
            .Add(c => c.HeadingId, "orders-heading")));

        cut.WaitForAssertion(() => {
            IElement main = cut.Find("#fc-main-content");
            main.QuerySelector("h1").ShouldBeNull();
            main.HasAttribute("aria-labelledby").ShouldBeFalse();
            main.GetAttribute("aria-label").ShouldBe("Workspace");
        });
    }

    [Fact]
    public void MainLandmark_IdAndTabIndexStayAdjacent_AfterNamingAttributesAdded() {
        // Locks the FC-LYT skip-link/focus-target substring (`id="fc-main-content" tabindex="-1"`)
        // so adding the naming attributes never breaks the contiguous focus-target contract.
        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>(p => p
            .Add(c => c.ContentLabel, "Tenant operations")
            .AddChildContent("<p>Body</p>"));

        cut.WaitForAssertion(() =>
            cut.Markup.ShouldContain("id=\"fc-main-content\" tabindex=\"-1\"", Case.Sensitive));
    }
}
