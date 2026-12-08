#if DEBUG
using System.Runtime.CompilerServices;

using AngleSharp.Dom;

using Bunit;

using Counter.Domain;
using Counter.Web;
using Counter.Web.Components.Pages;
using Counter.Web.Components.Replacements;
using Counter.Web.Components.Slots;

using Fluxor;

using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.DevMode;
using Hexalith.FrontComposer.Shell.State.Density;
using Hexalith.FrontComposer.Shell.Tests.Generated;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Rendering;

public sealed partial class FcProjectionViewOverrideHostTests
{
    [Fact]
    public static async Task RegisteredReplacementAndSlotExposeAllThreeImplementedLevels()
    {
        CounterOverlayContext context = new();
        await using ConfiguredAsyncDisposable lifetime = context.ConfigureAwait(true);
        await context.RegisteredReplacementAndSlotExposeAllThreeImplementedLevels();
    }

    [Fact]
    public static async Task CounterGridSlotAnnotationDoesNotNestInteractiveControls()
    {
        CounterOverlayContext context = new();
        await using ConfiguredAsyncDisposable lifetime = context.ConfigureAwait(true);
        await context.CounterGridSlotAnnotationDoesNotNestInteractiveControls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public static async Task CounterProjectionOverlayAnnotatesTheRenderedGeneratedSurface(bool empty)
    {
        CounterOverlayContext context = new();
        await using ConfiguredAsyncDisposable lifetime = context.ConfigureAwait(true);
        await context.CounterProjectionOverlayAnnotatesTheRenderedGeneratedSurface(empty);
    }

    private sealed class CounterOverlayContext() : GeneratedComponentTestBase(typeof(CounterProjection).Assembly)
    {
        private const string InteractiveControl = "button, fluent-button, a[href], input, select, textarea, [role='button'], [role='link']";
        private const string Annotation = ".fc-devmode-annotation[aria-label='Count Level3']";
        private const string SlotAction = "[data-testid='counter-interactive-count-slot']";

        public async Task RegisteredReplacementAndSlotExposeAllThreeImplementedLevels()
        {
            DevModeOverlayController controller = new();
            Services.AddSingleton<IDevModeOverlayController>(controller);
            IWebHostEnvironment environment = Substitute.For<IWebHostEnvironment>();
            environment.EnvironmentName.Returns("development");
            _ = Services.AddSingleton(environment);
            _ = Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
            _ = Services.AddSingleton<IFeature<FrontComposerDensityState>, FrontComposerDensityFeature>();
            _ = Services.AddViewOverride<CounterProjection, CounterFullViewReplacement>();
            _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);

            await InitializeStoreAsync().ConfigureAwait(true);
            Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
                "dev-mode-counter", [
                    new CounterProjection { Id = "counter-first", Count = 1 },
                    new CounterProjection { Id = "counter-second", Count = 2 }])
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
            IRenderedComponent<CounterPage> cut = Render<CounterPage>();

            cut.Find("#counter-full-view-heading").ShouldNotBeNull();
            IElement group = cut.Find("[aria-label=\"Count for counter-first\"] .counter-count-slot");
            group.GetAttribute("data-fc-counter-slot-mode").ShouldBe("Server");
            group.GetAttribute("data-fc-counter-slot-read-only").ShouldBe("true");
            cut.FindAll(".fc-devmode-annotation").ShouldBeEmpty();
            controller.Toggle();
            cut.WaitForAssertion(() => cut.FindAll(".fc-devmode-annotation")
                .Count(marker => marker.GetAttribute("aria-label") == "Last changed Level1").ShouldBe(2));

            var levelOneMarkers = cut.FindAll(".fc-devmode-annotation")
                .Where(marker => marker.GetAttribute("aria-label") == "Last changed Level1")
                .ToArray();
            levelOneMarkers[0].Click();
            ComponentTreeNode first = controller.SelectedNode.ShouldNotBeNull();
            first.CurrentLevel.ShouldBe(CustomizationLevel.Level1);
            first.FieldAccessor.ShouldBe(nameof(CounterProjection.LastUpdated));
            levelOneMarkers[1].Click();
            ComponentTreeNode second = controller.SelectedNode.ShouldNotBeNull();
            second.AnnotationKey.ShouldNotBe(first.AnnotationKey);
            second.SourceComponentIdentity.ShouldBe(first.SourceComponentIdentity);

            cut.Find("[aria-label='Count for counter-first'] .fc-devmode-annotation").Click();
            ComponentTreeNode slot = controller.SelectedNode.ShouldNotBeNull();
            slot.CurrentLevel.ShouldBe(CustomizationLevel.Level3);
            slot.ContractTypeName.ShouldBe(typeof(int).FullName);
            slot.FieldAccessor.ShouldBe(nameof(CounterProjection.Count));
            slot.HasActiveOverride.ShouldBeTrue();

            cut.Find(".fc-devmode-annotation[aria-label='CounterFullViewReplacement Level4']").Click();
            ComponentTreeNode replacement = controller.SelectedNode.ShouldNotBeNull();
            replacement.CurrentLevel.ShouldBe(CustomizationLevel.Level4);
            replacement.HasActiveOverride.ShouldBeTrue();
            replacement.Role.ShouldBeNull();
        }

        public async Task CounterGridSlotAnnotationDoesNotNestInteractiveControls()
        {
            DevModeOverlayController controller = new();
            Services.AddSingleton<IDevModeOverlayController>(controller);
            Services.AddSlotOverride<CounterProjection, int, CounterInteractiveCountSlot>(row => row.Count);
            await InitializeStoreAsync().ConfigureAwait(true);
            Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
                "seed",
                [new CounterProjection { Id = "counter-overlay", Count = 1 }])
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
            IRenderedComponent<CounterProjectionView> cut =
                await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>().ConfigureAwait(true);

            cut.Find(SlotAction).TextContent.Trim().ShouldBe("Select Count");
            cut.FindAll(Annotation).ShouldBeEmpty();

            await cut.InvokeAsync(controller.Toggle).ConfigureAwait(true);
            await cut.WaitForAssertionAsync(() =>
            {
                IElement action = cut.Find(SlotAction);
                IElement cell = action.Closest("[role='gridcell']").ShouldNotBeNull();
                IElement annotation = cell.QuerySelector(Annotation).ShouldNotBeNull();

                foreach (IElement control in new[] { action, annotation })
                {
                    control.Matches(InteractiveControl).ShouldBeTrue();
                    control.ParentElement?.Closest(InteractiveControl).ShouldBeNull();
                    control.QuerySelector(InteractiveControl).ShouldBeNull();
                }
            }).ConfigureAwait(true);

            await cut.Find("[role='gridcell'] " + Annotation).ClickAsync(new MouseEventArgs()).ConfigureAwait(true);
            controller.SelectedNode.ShouldNotBeNull().FieldAccessor.ShouldBe(nameof(CounterProjection.Count));
            cut.Find(SlotAction).TextContent.Trim().ShouldBe("Select Count");

            await cut.Find(SlotAction).ClickAsync(new MouseEventArgs()).ConfigureAwait(true);
            cut.Find(SlotAction).TextContent.Trim().ShouldBe("Selected Count");
        }

        public async Task CounterProjectionOverlayAnnotatesTheRenderedGeneratedSurface(bool empty)
        {
            DevModeOverlayController controller = new();
            Services.AddSingleton<IDevModeOverlayController>(controller);
            Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
            await InitializeStoreAsync().ConfigureAwait(true);
            Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
                "seed", empty ? [] : [new CounterProjection { Id = "counter-overlay", Count = 1 }])
                { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
            IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

            cut.FindAll(".fc-devmode-annotation").ShouldBeEmpty();
            controller.Toggle();
            string expected = empty ? "CounterProjection empty projection" : "Last changed Level1";
            cut.WaitForAssertion(() => cut.FindAll(".fc-devmode-annotation")
                .ShouldContain(marker => marker.GetAttribute("aria-label")!.Contains(expected, StringComparison.Ordinal)));
            var button = cut.FindAll(".fc-devmode-annotation")
                .Single(marker => marker.GetAttribute("aria-label")!.Contains(expected, StringComparison.Ordinal));
            button.Closest("fluent-data-grid, table, th, td").ShouldBeNull();
            button.Click();

            ComponentTreeNode node = controller.SelectedNode.ShouldNotBeNull();
            if (empty)
            {
                node.FieldAccessor.ShouldBeNull();
                node.Convention.Description.ShouldBe("Generated empty projection body.");
            }
            else
            {
                node.FieldAccessor.ShouldBe(nameof(CounterProjection.LastUpdated));
                node.CurrentLevel.ShouldBe(CustomizationLevel.Level1);
            }
        }
    }
}
#endif
