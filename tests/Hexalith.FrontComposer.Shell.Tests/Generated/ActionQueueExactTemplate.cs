using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>A Level 2 template fixture for generated ActionQueue tests.</summary>
[ProjectionTemplate(typeof(ActionQueueAnnouncementProjection), ProjectionTemplateContractVersion.Current, Role = ProjectionRole.ActionQueue)]
public sealed class ActionQueueExactTemplate : ComponentBase
{
    /// <summary>Gets or sets the generated projection context.</summary>
    [Parameter]
    public ProjectionTemplateContext<ActionQueueAnnouncementProjection> Context { get; set; } = default!;
}
