#if DEBUG
using Bunit;

using Counter.Domain;
using Counter.Web.Components.Replacements;
using Counter.Web.Components.Slots;

using Fluxor;

using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.DevMode;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

public sealed class CounterDevModeOverlayTests : GeneratedComponentTestBase
{
    public CounterDevModeOverlayTests()
        : base(typeof(CounterProjection).Assembly)
    {
    }

    [Fact]
    public async Task RegisteredReplacementAndSlotExposeAllThreeImplementedLevels()
    {
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        _ = Services.AddViewOverride<CounterProjection, CounterFullViewReplacement>();
        _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);

        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "dev-mode-counter", [
                new CounterProjection { Id = "counter-first", Count = 1 },
                new CounterProjection { Id = "counter-second", Count = 2 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();

        cut.Find("#counter-full-view-heading").ShouldNotBeNull();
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
}
#endif
