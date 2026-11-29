using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Represents a valid Counter count slot that throws when rendered.</summary>
public sealed class ThrowingCounterCountSlot : ComponentBase {
    /// <summary>Gets or sets the generated count slot context.</summary>
    [Parameter, EditorRequired]
    public FieldSlotContext<CounterProjection, int> Context { get; set; } = default!;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
        => throw new InvalidOperationException("Counter count slot render failure.");
}
