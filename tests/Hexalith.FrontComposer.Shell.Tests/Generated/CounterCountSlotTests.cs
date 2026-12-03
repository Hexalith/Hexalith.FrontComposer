using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Counter.Domain;
using Counter.Web.Components.Slots;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Verifies the Counter sample's Fluent count slot.</summary>
public sealed class CounterCountSlotTests : BunitContext
{
    /// <summary>Checks that the badge retains the localized count, visible label, and field description.</summary>
    [Fact]
    public void ComfortableSlotUsesFluentBadgeWithLocalizedCountAndLabel()
    {
        _ = Services.AddFluentUIComponents();
        using CultureScope culture = new("fr-FR");
        const int count = 1234;
        const string labelText = "Compteur actuel";
        const string description = "Nombre actuel dans la projection.";
        FieldSlotContext<CounterProjection, int> context = CreateContext(count, labelText, description);

        IRenderedComponent<CounterCountSlot> cut = Render<CounterCountSlot>(parameters => parameters.Add(slot => slot.Context, context));

        IElement group = cut.Find(".counter-count-slot");
        IElement label = cut.Find(".counter-count-slot__label");
        IElement value = cut.Find("fluent-badge.counter-count-slot__value");
        cut.FindComponents<FluentBadge>().Count.ShouldBe(1);
        label.TextContent.ShouldBe(labelText);
        value.TextContent.ShouldBe(count.ToString("N0", CultureInfo.CurrentCulture));
        group.GetAttribute("role").ShouldBe("group");
        group.GetAttribute("aria-labelledby").ShouldBe($"{label.Id} {value.Id}");
        group.GetAttribute("title").ShouldBe(description);
    }

    /// <summary>Checks that two Count slots have distinct, stable accessible name references.</summary>
    [Fact]
    public void CountSlotsResolveEachAccessibleNameWithinTheSameDocument()
    {
        _ = Services.AddFluentUIComponents();
        using CultureScope culture = new(CultureInfo.InvariantCulture);
        FieldSlotContext<CounterProjection, int> first = CreateContext(12, "Count");
        FieldSlotContext<CounterProjection, int> second = CreateContext(34, "Count");
        IRenderedComponent<IComponent> cut = Render(builder =>
        {
            builder.OpenComponent<CounterCountSlot>(0);
            builder.AddComponentParameter(1, nameof(CounterCountSlot.Context), first);
            builder.CloseComponent();
            builder.OpenComponent<CounterCountSlot>(2);
            builder.AddComponentParameter(3, nameof(CounterCountSlot.Context), second);
            builder.CloseComponent();
        });

        IElement[] slots = cut.FindAll(".counter-count-slot").ToArray();
        slots.Length.ShouldBe(2);

        string[] initialLabelReferences = slots.Select(static slot => slot.GetAttribute("aria-labelledby").ShouldNotBeNull()).ToArray();
        string[] expectedNames = ["Count 12", "Count 34"];
        for (int index = 0; index < slots.Length; index++)
        {
            string[] nameIds = initialLabelReferences[index].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            nameIds.Length.ShouldBe(2);
            string name = string.Join(' ', nameIds.Select(id =>
            {
                string selector = $"[id='{id}']";
                IElement target = cut.FindAll(selector).ShouldHaveSingleItem();
                slots[index].QuerySelector(selector).ShouldBeSameAs(target);
                return target.TextContent;
            }));
            name.ShouldBe(expectedNames[index]);
        }

        cut.Render();
        cut.FindAll(".counter-count-slot").Select(static slot => slot.GetAttribute("aria-labelledby")).ShouldBe(initialLabelReferences);
    }

    private static FieldSlotContext<CounterProjection, int> CreateContext(int count, string label, string? description = null)
        => new(
            value: count,
            parent: new CounterProjection { Id = count.ToString(CultureInfo.InvariantCulture), Count = count },
            field: new FieldDescriptor(nameof(CounterProjection.Count), typeof(int).Name, IsNullable: false, DisplayName: label, Description: description),
            renderContext: new RenderContext("test-tenant", "test-user", FcRenderMode.Server, DensityLevel.Comfortable, IsReadOnly: true),
            projectionRole: null,
            densityLevel: DensityLevel.Comfortable,
            isReadOnly: true,
            isDevMode: false,
            renderDefault: null);
}
