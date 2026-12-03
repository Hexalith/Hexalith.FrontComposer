using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>A replacement that deliberately does not render the generated grid or its items.</summary>
public sealed class RowlessCounterReplacement : ComponentBase
{
    /// <summary>Gets or sets the framework rendering context.</summary>
    [Parameter]
    public ProjectionViewContext<CounterProjection> Context { get; set; } = default!;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddContent(0, "Custom body without projection rows");
    }
}
