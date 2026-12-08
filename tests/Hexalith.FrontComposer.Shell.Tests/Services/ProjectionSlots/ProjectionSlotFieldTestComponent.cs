using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>Provides a compatible slot context for arbitrary projection and field types in tests.</summary>
/// <typeparam name="TProjection">Projection type supplied to the slot context.</typeparam>
/// <typeparam name="TField">Field type supplied to the slot context.</typeparam>
internal sealed class ProjectionSlotFieldTestComponent<TProjection, TField> : ComponentBase
{
    /// <summary>Gets or sets the slot context.</summary>
    [Parameter]
    public FieldSlotContext<TProjection, TField> Context { get; set; } = default!;
}
