using System.Collections.Immutable;
using System.Globalization;

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Badges;
using Hexalith.FrontComposer.Shell.Components.Home;
using Hexalith.FrontComposer.Shell.State.CapabilityDiscovery;
using Hexalith.FrontComposer.Shell.Tests;
using Hexalith.FrontComposer.Shell.Tests.Components.Layout;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Home;

/// <summary>
/// Story 3-5 Task 7.6 — bUnit tests for <see cref="FcHomeDirectory"/>. Covers AC3 / AC4a / AC4b /
/// AC5 / AC6 / AC7 / D19 anonymous-fallback. State substitution flows through the Fluxor store via
/// dispatched seed actions.
/// </summary>
public sealed class FcHomeDirectoryTests : LayoutComponentTestBase {
    private readonly IFrontComposerRegistry _registry;
    private readonly IUlidFactory _ulidFactory;

    public FcHomeDirectoryTests() {
        // Pin culture to English so resource-key assertions match the expected EN strings.
        CultureInfo.CurrentUICulture = new CultureInfo("en");
        CultureInfo.CurrentCulture = new CultureInfo("en");

        _registry = Substitute.For<IFrontComposerRegistry>();
        Services.Replace(ServiceDescriptor.Singleton(_registry));

        _ulidFactory = Substitute.For<IUlidFactory>();
        _ulidFactory.NewUlid().Returns("01J0HOME0000000000000000000");
        Services.Replace(ServiceDescriptor.Singleton(_ulidFactory));

        EnsureStoreInitialized();
    }

    private void SeedHydration(CapabilityDiscoveryHydrationState hydration, ImmutableHashSet<string>? seenSet = null) {
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            seenSet ?? ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        if (hydration == CapabilityDiscoveryHydrationState.Seeding) {
            return;
        }

        if (hydration == CapabilityDiscoveryHydrationState.Seeded) {
            dispatcher.Dispatch(new BadgeCountsSeededAction(ImmutableDictionary<Type, int>.Empty));
        }
    }

    [Fact]
    public void RendersNoMicroservicesEmptyState_WhenNoManifestsRegistered() {
        _registry.GetManifests().Returns([]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeded);

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-empty-no-microservices\"");
            cut.Find("[data-testid='fc-home-empty-no-microservices'] p").TextContent.ShouldBe("No modules are available.");
            cut.Markup.ShouldContain($"href=\"{FcHomeDirectory.GettingStartedGuideUrl}\"");
            cut.FindAll("[data-testid='fc-home-no-modules-status']").Count.ShouldBe(1);
            cut.Find("[data-testid='fc-home-no-modules-status']").TextContent.ShouldContain("No modules");
            cut.Markup.ShouldNotContain("fc-home-skeletons");
        });
    }

    [Fact]
    public void RendersSkeletons_WhileHydrationIsIdle() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        // Do NOT dispatch BadgeCountsSeededAction → state remains Idle.

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-skeletons\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-skeleton-Counter\"");
            cut.Markup.ShouldContain("aria-busy=\"true\"");
            cut.Markup.ShouldNotContain("fc-home-first-visit");
            cut.Markup.ShouldNotContain("fc-home-no-modules-status");
        });
    }

    [Fact]
    public void RendersFirstVisitText_WhenSeenSetEmpty_AndZeroItems() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeded);

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-first-visit\"");
            cut.Markup.ShouldContain("You're all set up.");
            cut.Markup.ShouldNotContain("All caught up.");
        });
    }

    [Fact]
    public void HomeHeaderIsPresentationalSoTheShellOwnsTheOnlyBanner() {
        // Story 13.6 O3 — inside the shell's role="main" div, Firefox still exposed a bare
        // <header> as a second banner landmark; the FcPageHeader presentation pattern applies.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        SeedHydration(
            CapabilityDiscoveryHydrationState.Seeded,
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal).Add("bc:Counter"));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() =>
            cut.Find("[data-testid='fc-home-header']").GetAttribute("role").ShouldBe("presentation"));
    }

    [Fact]
    public void RendersAllCaughtUp_WhenSeenSetNonEmpty_AndZeroItems() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        SeedHydration(
            CapabilityDiscoveryHydrationState.Seeded,
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal).Add("bc:Counter"));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-all-caught-up\"");
            cut.Markup.ShouldContain("All caught up.");
            cut.Markup.ShouldNotContain("You're all set up.");
        });
    }

    [Fact]
    public void RendersSortedByUrgencyAriaDescription() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeded);

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        // The shell's #fc-main-content owns the single page `main` landmark (role="main"); this
        // page deliberately does NOT declare a second one (duplicate landmark = a11y violation),
        // so the component rendered in isolation must not emit role="main".
        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("role=\"main\"");
            cut.Markup.ShouldContain("aria-description=\"Sorted by urgency\"");
        });
    }

    [Fact]
    public void WelcomeSubtitle_AnonymousUser_RendersHomeWelcomeAnonymous_NeverRendersCommaDot() {
        // D19 — "Welcome back, ." MUST NOT be producible. AuthenticationStateTask is null in tests
        // (no auth provider wired); component falls back to HomeWelcomeAnonymous.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeded);

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("Welcome back.");
            cut.Markup.ShouldNotContain("Welcome back, .");
            cut.Markup.ShouldNotContain("Welcome back, , ");
        });
    }

    [Fact]
    public void RendersProgressiveCardsWhileHydrationIsSeeding() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], []),
            new DomainManifest("Orders", "Orders", [typeof(int).FullName!], []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountChangedAction(typeof(string), 4));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-cards-progressive\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-card-Counter\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-skeleton-Orders\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-card-badge-Counter\"");
        });
    }

    [Theory]
    [InlineData("en", "Order processing", 1, 0, "Order processing, 1 item pending")]
    [InlineData("fr", "Traitement des commandes", 1, 0, "Traitement des commandes, 1 élément en attente")]
    [InlineData("en", "Order processing", 3, 1, "Order processing, 4 items pending")]
    [InlineData("fr", "Traitement des commandes", 3, 1, "Traitement des commandes, 4 éléments en attente")]
    public void HomeCard_PositiveCount_LocalizesAccessibleName(
        string cultureName,
        string displayName,
        int stringCount,
        int intCount,
        string expectedPendingSummary) {
        using CultureScope _ = new(cultureName);
        _registry.GetManifests().Returns([
            new DomainManifest(displayName, "Orders", [typeof(string).FullName!, typeof(int).FullName!], []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), stringCount).Add(typeof(int), intCount)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.Find("button.fc-home-card-button").GetAttribute("aria-label").ShouldBeNull();
        cut.Find("button.fc-home-card-button").GetAttribute("aria-labelledby").ShouldBeNull();
        cut.Find("button.fc-home-card-button").GetAttribute("aria-description").ShouldBeNull();
        cut.Find("button.fc-home-card-button").TextContent.ShouldContain(displayName);
        cut.Find("button.fc-home-card-button h2 .fc-sr-only").TextContent.ShouldBe(expectedPendingSummary);
        cut.Find("button.fc-home-card-button h2 > span[aria-hidden='true']").TextContent.ShouldBe(displayName);
        cut.Find("[data-testid='fc-home-card-badge-Orders']").GetAttribute("aria-hidden").ShouldBe("true");
        cut.Find("[data-testid='fc-home-card-projection-badge-Orders-String']").GetAttribute("aria-hidden").ShouldBeNull();
        cut.FindAll("button.fc-home-card-button .fc-home-card-projection").Count.ShouldBe(2);
        cut.Find("button.fc-home-card-button").TextContent.ShouldContain("String");
        cut.Find("button.fc-home-card-button").TextContent.ShouldContain("Int32");
        cut.Find("[data-testid='fc-home-card-badge-Orders']").TextContent.Trim()
            .ShouldBe((stringCount + intCount).ToString(CultureInfo.InvariantCulture));
        cut.Find("[data-testid='fc-home-card-projection-badge-Orders-String']").TextContent.Trim()
            .ShouldBe(stringCount.ToString(CultureInfo.InvariantCulture));
        var intBadges = cut.FindAll("[data-testid='fc-home-card-projection-badge-Orders-Int32']");
        if (intCount == 0) {
            intBadges.ShouldBeEmpty();
        }
        else {
            intBadges.ShouldHaveSingleItem().TextContent.Trim().ShouldBe(intCount.ToString(CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void HomeCard_ZeroCount_UsesDisplayNameWithoutPunctuation() {
        using CultureScope _ = new("fr");
        _registry.GetManifests().Returns([
            new DomainManifest("Traitement des commandes", "Orders", [typeof(string).FullName!], []),
        ]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeded);

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.Find("button.fc-home-card-button").GetAttribute("aria-label").ShouldBeNull();
        cut.Find("button.fc-home-card-button").GetAttribute("aria-description").ShouldBeNull();
        cut.FindAll("button.fc-home-card-button .fc-sr-only").ShouldBeEmpty();
        cut.FindAll("button.fc-home-card-button [aria-hidden]").ShouldBeEmpty();
        cut.Find("button.fc-home-card-button h2").TextContent.Trim().ShouldBe("Traitement des commandes");
    }

    [Fact]
    public void SeededZeroCountProjection_RendersProjectionRowWithoutBadge() {
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 0)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-card-projection-Counter-String\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-home-card-projection-badge-Counter-String\"");
        });
    }

    [Fact]
    public void OversizedCountsKeepExactTotalsAndUrgencyOrdering() {
        _registry.GetManifests().Returns([
            new DomainManifest("Alpha", "Alpha", [typeof(string).FullName!, typeof(int).FullName!], []),
            new DomainManifest("Beta", "Beta", [typeof(double).FullName!, typeof(decimal).FullName!], []),
        ]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(ImmutableDictionary<Type, int>.Empty
            .Add(typeof(string), int.MaxValue)
            .Add(typeof(int), 1)
            .Add(typeof(double), int.MaxValue)
            .Add(typeof(decimal), 2)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-home-card-badge-Alpha']").TextContent.ShouldBe("2147483648");
            cut.Find("[data-testid='fc-home-card-badge-Beta']").TextContent.ShouldBe("2147483649");
            cut.Find("[data-testid='fc-home-subtitle']").TextContent.ShouldContain("4294967297");
            cut.Markup.IndexOf("fc-home-card-Beta", StringComparison.Ordinal)
                .ShouldBeLessThan(cut.Markup.IndexOf("fc-home-card-Alpha", StringComparison.Ordinal));
        });
    }

    [Fact]
    public void DuplicateProjectionMembershipContributesOneHomeRowAndCount() {
        string projection = typeof(string).FullName!;
        _registry.GetManifests().Returns([
            new DomainManifest("Alpha", "Alpha", [projection, projection, typeof(int).FullName!], []),
        ]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(ImmutableDictionary<Type, int>.Empty
            .Add(typeof(string), 8)
            .Add(typeof(int), 1)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-home-card-badge-Alpha']").TextContent.ShouldBe("9");
            cut.FindAll("[data-testid='fc-home-card-projection-Alpha-String']").Count.ShouldBe(1);
            cut.Find("[data-testid='fc-home-card-projection-badge-Alpha-String']").TextContent.ShouldBe("8");
        });
    }

    [Fact]
    public void HomeCard_SharedProjectionLabels_DisambiguatesSelectorsWithoutRenamingRows()
    {
        Type threadingTimer = typeof(System.Threading.Timer);
        Type timersTimer = typeof(System.Timers.Timer);
        var manifest = new DomainManifest("Orders", "Orders", [threadingTimer.FullName!, timersTimer.FullName!, typeof(string).FullName!], []);
        _registry.GetManifests().Returns([manifest]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        string seenTimer = CapabilityIds.ForProjection("Orders", threadingTimer.FullName!);
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(ImmutableHashSet.Create(StringComparer.Ordinal, seenTimer)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(ImmutableDictionary<Type, int>.Empty
            .Add(threadingTimer, 3).Add(timersTimer, 5).Add(typeof(string), 1)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();
        cut.FindAll(".fc-home-card-projection > span").Select(static label => label.TextContent)
            .ShouldBe(["Timer", "Timer", "String"]);
        string?[] selectors = cut.FindAll(".fc-home-card-projections [data-testid]")
            .Select(static element => element.GetAttribute("data-testid")).ToArray();
        selectors.Length.ShouldBe(8);
        selectors.Distinct(StringComparer.Ordinal).Count().ShouldBe(8);
        AssertRow("Timer.1", "Timer", "3", showsNewBadge: false);
        AssertRow("Timer.2", "Timer", "5", showsNewBadge: true);
        AssertRow("String", "String", "1", showsNewBadge: true);

        _registry.GetManifests().Returns([manifest with
        {
            Projections = [timersTimer.FullName!, typeof(string).FullName!, threadingTimer.FullName!],
        }]);
        cut.Render();
        cut.FindAll(".fc-home-card-projection > span").Select(static label => label.TextContent)
            .ShouldBe(["Timer", "String", "Timer"]);
        cut.FindAll(".fc-home-card-projection").Select(static row => row.GetAttribute("data-testid"))
            .ShouldBe(["fc-home-card-projection-Orders-Timer.2", "fc-home-card-projection-Orders-String", "fc-home-card-projection-Orders-Timer.1"]);
        AssertRow("Timer.1", "Timer", "3", showsNewBadge: false);
        AssertRow("Timer.2", "Timer", "5", showsNewBadge: true);
        AssertRow("String", "String", "1", showsNewBadge: true);

        void AssertRow(string idSuffix, string label, string count, bool showsNewBadge)
        {
            var row = cut.FindAll($"[data-testid='fc-home-card-projection-Orders-{idSuffix}']").ShouldHaveSingleItem();
            row.QuerySelector("span").ShouldNotBeNull().TextContent.ShouldBe(label);
            row.QuerySelector($"[data-testid='fc-home-card-projection-badge-Orders-{idSuffix}']")
                .ShouldNotBeNull().TextContent.ShouldBe(count);
            var newBadge = row.QuerySelector($"[data-testid='fc-home-card-projection-new-Orders-{idSuffix}']");
            if (showsNewBadge)
            {
                newBadge.ShouldNotBeNull().TextContent.Trim().ShouldBe("New");
            }
            else
            {
                newBadge.ShouldBeNull();
            }
        }
    }

    [Fact]
    public void HomeCard_SharedProjectionLabels_KeepsSelectorWhenSecondRowFinishesSeeding()
    {
        Type threadingTimer = typeof(System.Threading.Timer);
        Type timersTimer = typeof(System.Timers.Timer);
        _registry.GetManifests().Returns([
            new DomainManifest("Orders", "Orders", [timersTimer.FullName!, threadingTimer.FullName!], []),
        ]);
        SeedHydration(CapabilityDiscoveryHydrationState.Seeding);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new BadgeCountChangedAction(timersTimer, 5));
        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();
        string? existingSelector = cut.Find(".fc-home-card-projection").GetAttribute("data-testid");
        cut.FindAll(".fc-home-card-projection").ShouldHaveSingleItem();

        dispatcher.Dispatch(new BadgeCountsSeededAction(ImmutableDictionary<Type, int>.Empty
            .Add(threadingTimer, 3).Add(timersTimer, 5)));
        cut.WaitForAssertion(() =>
        {
            cut.FindAll(".fc-home-card-projection").Count.ShouldBe(2);
            var existingRow = cut.FindAll($"[data-testid='{existingSelector}']").ShouldHaveSingleItem();
            existingRow.QuerySelector("[data-testid='fc-home-card-projection-badge-Orders-Timer.2']")
                .ShouldNotBeNull().TextContent.ShouldBe("5");
        });
    }

    [Fact]
    public void RendersUrgencySortedCards_WhenTotalActionableItemsExceedsZero() {
        // AC3 — urgency cards sort by aggregate count descending, ties broken by name ascending.
        _registry.GetManifests().Returns([
            new DomainManifest("Alpha", "Alpha", [typeof(string).FullName!], []),
            new DomainManifest("Beta", "Beta", [typeof(int).FullName!], []),
            new DomainManifest("Gamma", "Gamma", [typeof(double).FullName!], []),
        ]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty
                .Add(typeof(string), 2)   // Alpha
                .Add(typeof(int), 9)      // Beta (most urgent)
                .Add(typeof(double), 5))); // Gamma

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            string markup = cut.Markup;
            int betaIdx = markup.IndexOf("data-testid=\"fc-home-card-Beta\"", StringComparison.Ordinal);
            int gammaIdx = markup.IndexOf("data-testid=\"fc-home-card-Gamma\"", StringComparison.Ordinal);
            int alphaIdx = markup.IndexOf("data-testid=\"fc-home-card-Alpha\"", StringComparison.Ordinal);
            betaIdx.ShouldBeGreaterThan(-1);
            gammaIdx.ShouldBeGreaterThan(-1);
            alphaIdx.ShouldBeGreaterThan(-1);
            betaIdx.ShouldBeLessThan(gammaIdx);
            gammaIdx.ShouldBeLessThan(alphaIdx);
        });
    }

    [Fact]
    public void CollapsesZeroUrgencyContexts_IntoOtherAreasAccordion() {
        // AC3 / D17 — contexts with aggregate count 0 render inside "Other areas" accordion
        // when at least one other context IS urgent.
        _registry.GetManifests().Returns([
            new DomainManifest("UrgentBc", "UrgentBc", [typeof(string).FullName!], []),
            new DomainManifest("QuietBc", "QuietBc", [typeof(int).FullName!], []),
        ]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty
                .Add(typeof(string), 3)
                .Add(typeof(int), 0)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-other-areas\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-cards-urgent\"");
        });
    }

    [Fact]
    public void SkipsOtherAreasAccordion_WhenAllContextsHaveUrgency() {
        // D17 — accordion does NOT render when no zero-urgency contexts exist.
        _registry.GetManifests().Returns([
            new DomainManifest("A", "A", [typeof(string).FullName!], []),
            new DomainManifest("B", "B", [typeof(int).FullName!], []),
        ]);
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty
                .Add(typeof(string), 2)
                .Add(typeof(int), 1)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-home-cards-urgent\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-home-other-areas\"");
        });
    }

    [Fact]
    public async Task ActivatesCardViaEnterKey_DispatchesVisitedAction_ThenNavigates() {
        // AC7 / Task 3.5 — Enter on a card dispatches CapabilityVisitedAction(bc:{BC}) and
        // navigates to the first projection route. Event wiring goes through the FcHomeCard
        // child component (extracted during review to escape the RenderFragment lambda bug that
        // silently dropped @onclick / @onkeydown).
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", ["Counter.Domain.CounterProjection"], []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        await cut.InvokeAsync(() =>
            cut.Find("button.fc-home-card-button")
               .KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" }));

        IState<FrontComposerCapabilityDiscoveryState> state =
            Services.GetRequiredService<IState<FrontComposerCapabilityDiscoveryState>>();
        state.Value.SeenCapabilities.ShouldContain("bc:Counter");

        NavigationManager nav = Services.GetRequiredService<NavigationManager>();
        nav.Uri.ShouldEndWith("/counter");
        // The card owns its activation like the rail tile, so a failed landing recovers to Home.
        Services.GetRequiredService<Hexalith.FrontComposer.Shell.Services.NavigationFailureNotifier>()
            .OwnsAttempt(nav.Uri).ShouldBeTrue();
    }

    [Theory]
    [InlineData(true, 0, false)]   // seen + zero count → no New
    [InlineData(true, 3, false)]   // seen + non-zero → no New
    [InlineData(false, 0, false)]  // not seen + zero → no New (empty projections stay invisible)
    [InlineData(false, 3, true)]   // not seen + non-zero → New badge visible
    public void NewBadge_Matrix(bool alreadySeen, int count, bool expectNewBadge) {
        // D12 — four-cell matrix for projection-level "New" visibility.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], []),
        ]);
        ImmutableHashSet<string> seen = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
        if (alreadySeen) {
            seen = seen.Add($"proj:Counter:{typeof(string).FullName}");
        }

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(seen));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), count)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            bool isRendered = cut.Markup.Contains(
                "data-testid=\"fc-home-card-projection-new-Counter-String\"",
                StringComparison.Ordinal);
            isRendered.ShouldBe(expectNewBadge);
        });
    }

    // ── Story 2.2 Task 2 (AC2) — progressive / flat / accordion sort-ordering pins ───────────
    // The urgent-variant sort is pinned by RendersUrgencySortedCards_… above. The three remaining
    // orderings (progressive, seeded-flat, accordion-zeros) were implemented but unpinned and could
    // silently regress on a careless refactor. Expectations use StringComparer.Ordinal to mirror
    // the component (culture stays "en" from the ctor for resource-key stability).

    [Fact]
    public void RendersProgressiveCards_ReadyFirstThenCountDescThenNameOrdinal() {
        // AC2 — progressive (Seeding) order: OrderByDescending(IsReady)
        //   .ThenByDescending(AggregateCount).ThenBy(Name, Ordinal).
        // Ready = at least one projection count has arrived; not-ready cards render as skeletons last.
        _registry.GetManifests().Returns([
            new DomainManifest("Zulu", "Zulu", [typeof(string).FullName!], []),    // ready, count 3
            new DomainManifest("Mike", "Mike", [typeof(double).FullName!], []),    // NOT seeded → not ready
            new DomainManifest("Alpha", "Alpha", [typeof(int).FullName!], []),     // ready, count 8
            new DomainManifest("Bravo", "Bravo", [typeof(long).FullName!], []),    // ready, count 8 (ties Alpha)
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        // BadgeCountChangedAction keeps hydration at Seeding (progressive), never Seeded.
        dispatcher.Dispatch(new BadgeCountChangedAction(typeof(string), 3));
        dispatcher.Dispatch(new BadgeCountChangedAction(typeof(int), 8));
        dispatcher.Dispatch(new BadgeCountChangedAction(typeof(long), 8));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            string markup = cut.Markup;
            markup.ShouldContain("data-testid=\"fc-home-cards-progressive\"");
            int alpha = markup.IndexOf("data-testid=\"fc-home-card-Alpha\"", StringComparison.Ordinal);
            int bravo = markup.IndexOf("data-testid=\"fc-home-card-Bravo\"", StringComparison.Ordinal);
            int zulu = markup.IndexOf("data-testid=\"fc-home-card-Zulu\"", StringComparison.Ordinal);
            int mikeSkeleton = markup.IndexOf("data-testid=\"fc-home-card-skeleton-Mike\"", StringComparison.Ordinal);
            alpha.ShouldBeGreaterThan(-1);
            bravo.ShouldBeGreaterThan(-1);
            zulu.ShouldBeGreaterThan(-1);
            mikeSkeleton.ShouldBeGreaterThan(-1);
            // ready group: count-desc, then name-ordinal for the 8/8 tie (Alpha before Bravo), then Zulu(3).
            alpha.ShouldBeLessThan(bravo);
            bravo.ShouldBeLessThan(zulu);
            // not-ready card renders last.
            zulu.ShouldBeLessThan(mikeSkeleton);
        });
    }

    [Fact]
    public void RendersSeededFlatCards_InNameOrdinalOrder_WhenAllCountsZero() {
        // AC2 — seeded + totalActionable == 0 → flat list ordered OrderBy(Name, Ordinal).
        _registry.GetManifests().Returns([
            new DomainManifest("Yankee", "Yankee", [typeof(string).FullName!], []),
            new DomainManifest("Alpha", "Alpha", [typeof(int).FullName!], []),
            new DomainManifest("Mike", "Mike", [typeof(long).FullName!], []),
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty
                .Add(typeof(string), 0)
                .Add(typeof(int), 0)
                .Add(typeof(long), 0)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            string markup = cut.Markup;
            markup.ShouldContain("data-testid=\"fc-home-cards-flat\"");
            int alpha = markup.IndexOf("data-testid=\"fc-home-card-Alpha\"", StringComparison.Ordinal);
            int mike = markup.IndexOf("data-testid=\"fc-home-card-Mike\"", StringComparison.Ordinal);
            int yankee = markup.IndexOf("data-testid=\"fc-home-card-Yankee\"", StringComparison.Ordinal);
            alpha.ShouldBeGreaterThan(-1);
            alpha.ShouldBeLessThan(mike);
            mike.ShouldBeLessThan(yankee);
        });
    }

    [Fact]
    public void RendersOtherAreasAccordionZeros_InNameOrdinalOrder() {
        // AC2 / D17 — the collapsed zero-urgency cards inside fc-home-other-areas are
        // ordered OrderBy(Name, Ordinal) when at least one context is actionable.
        _registry.GetManifests().Returns([
            new DomainManifest("UrgentZ", "UrgentZ", [typeof(string).FullName!], []), // urgent, count 5
            new DomainManifest("Yankee", "Yankee", [typeof(int).FullName!], []),      // zero
            new DomainManifest("Alpha", "Alpha", [typeof(long).FullName!], []),       // zero
            new DomainManifest("Mike", "Mike", [typeof(double).FullName!], []),       // zero
        ]);

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(
            ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal)));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty
                .Add(typeof(string), 5)
                .Add(typeof(int), 0)
                .Add(typeof(long), 0)
                .Add(typeof(double), 0)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            string markup = cut.Markup;
            int otherAreas = markup.IndexOf("data-testid=\"fc-home-other-areas\"", StringComparison.Ordinal);
            int alpha = markup.IndexOf("data-testid=\"fc-home-card-Alpha\"", StringComparison.Ordinal);
            int mike = markup.IndexOf("data-testid=\"fc-home-card-Mike\"", StringComparison.Ordinal);
            int yankee = markup.IndexOf("data-testid=\"fc-home-card-Yankee\"", StringComparison.Ordinal);
            otherAreas.ShouldBeGreaterThan(-1);
            // zero cards live inside the accordion (after its marker)…
            alpha.ShouldBeGreaterThan(otherAreas);
            // …and are ordered alphabetically by ordinal.
            alpha.ShouldBeLessThan(mike);
            mike.ShouldBeLessThan(yankee);
        });
    }

    [Fact]
    public void NewBadge_BCLevel_DismissalDoesNotDismissProjectionLevel() {
        // D12 / G25 — dismissing the BC-level "New" (bc:Counter in seen-set) must NOT dismiss the
        // projection-level "New" for a projection whose `proj:` id is still absent from the seen-set.
        _registry.GetManifests().Returns([
            new DomainManifest("Counter", "Counter", [typeof(string).FullName!], []),
        ]);
        ImmutableHashSet<string> seen = ImmutableHashSet<string>.Empty
            .WithComparer(StringComparer.Ordinal)
            .Add("bc:Counter");

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new SeenCapabilitiesHydratedAction(seen));
        dispatcher.Dispatch(new BadgeCountsSeededAction(
            ImmutableDictionary<Type, int>.Empty.Add(typeof(string), 4)));

        IRenderedComponent<FcHomeDirectory> cut = Render<FcHomeDirectory>();

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("data-testid=\"fc-home-card-new-Counter\"");
            cut.Markup.ShouldContain("data-testid=\"fc-home-card-projection-new-Counter-String\"");
        });
    }

}
