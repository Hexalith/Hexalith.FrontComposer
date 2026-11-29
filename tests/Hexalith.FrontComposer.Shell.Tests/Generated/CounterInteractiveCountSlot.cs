#if DEBUG
using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Provides an interactive Count field replacement for generated grid tests.</summary>
public sealed class CounterInteractiveCountSlot : ComponentBase
{
    private bool _selected;

    /// <summary>Gets or sets the generated count slot context.</summary>
    [Parameter, EditorRequired]
    public FieldSlotContext<CounterProjection, int> Context { get; set; } = default!;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.OpenComponent<FluentButton>(0);
        builder.AddAttribute(1, "data-testid", "counter-interactive-count-slot");
        builder.AddComponentParameter(2, nameof(FluentButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, Select));
        builder.AddComponentParameter(3, nameof(FluentButton.ChildContent), (RenderFragment)(content =>
            content.AddContent(0, (_selected ? "Selected " : "Select ") + Context.Field.Name)));
        builder.CloseComponent();
    }

    private void Select() => _selected = true;
}
#endif
