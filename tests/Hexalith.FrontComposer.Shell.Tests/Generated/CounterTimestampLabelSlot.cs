using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Displays the generated slot's label for a Counter timestamp.</summary>
public sealed class CounterTimestampLabelSlot : ComponentBase {
    /// <summary>Gets or sets the generated timestamp slot context.</summary>
    [Parameter, EditorRequired]
    public FieldSlotContext<CounterProjection, DateTimeOffset> Context { get; set; } = default!;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "counter-timestamp-slot-label");
        builder.AddContent(2, Context.Field.DisplayName);
        builder.CloseElement();
    }
}
