#if DEBUG
using AngleSharp.Dom;

using Bunit;

using Counter.Domain;

using Fluxor;

using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.DevMode;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Verifies interactive annotations through a generated grid cell.</summary>
public sealed class DevModeGridAccessibilityTests() : GeneratedComponentTestBase(typeof(CounterProjectionState).Assembly)
{
    private const string InteractiveControl = "button, fluent-button, a[href], input, select, textarea, [role='button'], [role='link']";
    private const string Annotation = ".fc-devmode-annotation[aria-label='Count Level3']";
    private const string SlotAction = "[data-testid='counter-interactive-count-slot']";

    /// <summary>Checks the slot action and its annotation can be activated independently.</summary>
    [Fact]
    public async Task CounterGridSlotAnnotationDoesNotNestInteractiveControls()
    {
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        Services.AddSlotOverride<CounterProjection, int, CounterInteractiveCountSlot>(row => row.Count);
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed",
            [new CounterProjection { Id = "counter-overlay", Count = 1 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut =
            await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        cut.Find(SlotAction).TextContent.Trim().ShouldBe("Select Count");
        cut.FindAll(Annotation).ShouldBeEmpty();

        await cut.InvokeAsync(controller.Toggle);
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
        });

        await cut.Find("[role='gridcell'] " + Annotation).ClickAsync(new MouseEventArgs());
        controller.SelectedNode.ShouldNotBeNull().FieldAccessor.ShouldBe(nameof(CounterProjection.Count));
        cut.Find(SlotAction).TextContent.Trim().ShouldBe("Select Count");

        await cut.Find(SlotAction).ClickAsync(new MouseEventArgs());
        cut.Find(SlotAction).TextContent.Trim().ShouldBe("Selected Count");
    }
}
#endif
