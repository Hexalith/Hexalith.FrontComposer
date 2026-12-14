using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Renders the badge specimen's fields through its generated template delegate.</summary>
internal sealed class BadgeFieldRendererTemplate : ComponentBase {
    /// <summary>Gets or sets the generated projection context.</summary>
    [Parameter]
    public ProjectionTemplateContext<BadgeProjection> Context { get; set; } = default!;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) {
        foreach (BadgeProjection row in Context.Items) {
            foreach (ProjectionTemplateColumnDescriptor column in Context.Columns) {
                builder.AddContent(0, Context.FieldRenderer(row, column.PropertyName));
            }
        }
    }
}
