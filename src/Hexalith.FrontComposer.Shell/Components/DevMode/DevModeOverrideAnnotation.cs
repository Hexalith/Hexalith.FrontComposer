#if DEBUG
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Services.DevMode;

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Hexalith.FrontComposer.Shell.Components.DevMode;

/// <summary>Renders the developer marker for an executed customization seam.</summary>
internal static class DevModeOverrideAnnotation
{
    /// <summary>Adds the annotation as a sibling of the customized content.</summary>
    /// <param name="builder">The marker's render fragment builder.</param>
    /// <param name="services">The scoped host services.</param>
    /// <param name="instanceKey">A stable key for the mounted override host.</param>
    /// <param name="projectionType">The projection being customized.</param>
    /// <param name="componentType">The registered replacement component.</param>
    /// <param name="role">The role being rendered.</param>
    /// <param name="level">The registered replacement's customization level.</param>
    /// <param name="fieldName">The field being replaced for a field slot.</param>
    /// <param name="diagnosticId">The existing render-failure diagnostic, if any.</param>
    internal static void Render(
        RenderTreeBuilder builder,
        IServiceProvider services,
        string instanceKey,
        Type projectionType,
        Type componentType,
        ProjectionRole? role,
        CustomizationLevel level,
        string? fieldName,
        string? diagnosticId)
    {
        if (services.GetService<IDevModeOverlayController>() is null)
        {
            return;
        }

        string projectionName = projectionType.FullName ?? projectionType.Name;
        string componentName = componentType.FullName ?? componentType.Name;
        string sourceIdentity = projectionName + ":" + role + ":" + fieldName + ":" + componentName;
        string description = fieldName is null ? "Full projection-view replacement." : "Field slot replacement.";

        builder.OpenComponent<FcDevModeAnnotation>(0);
        builder.AddAttribute(1, nameof(FcDevModeAnnotation.Node), new ComponentTreeNode(
            AnnotationKey: sourceIdentity + ":" + instanceKey,
            Convention: new ConventionDescriptor(
                fieldName ?? componentType.Name,
                description,
                "Inspect the registered replacement component.",
                level),
            ContractTypeName: componentName,
            CurrentLevel: level,
            OriginatingProjectionTypeName: projectionName,
            Role: role,
            FieldAccessor: fieldName,
            Children: [],
            RenderEpoch: 0,
            ComponentTreeContractVersion: ComponentTreeContractVersion.Current,
            DescriptorHash: sourceIdentity,
            SourceComponentIdentity: sourceIdentity,
            HasActiveOverride: diagnosticId is null,
            DiagnosticId: diagnosticId));
        builder.CloseComponent();
    }
}
#endif
