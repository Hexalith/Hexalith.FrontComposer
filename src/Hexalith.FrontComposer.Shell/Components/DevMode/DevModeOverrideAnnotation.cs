#if DEBUG
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Services.DevMode;

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
#endif

namespace Hexalith.FrontComposer.Shell.Components.DevMode;

#if DEBUG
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
    /// <param name="registrationRole">The registered override's role scope.</param>
    /// <param name="level">The registered replacement's customization level.</param>
    /// <param name="fieldName">The field being replaced for a field slot.</param>
    /// <param name="diagnosticId">The existing render-failure diagnostic, if any.</param>
    /// <param name="fieldType">The typed slot field contract, when rendering a field seam.</param>
    internal static void Render(
        RenderTreeBuilder builder,
        IServiceProvider services,
        string instanceKey,
        Type projectionType,
        Type componentType,
        ProjectionRole? role,
        ProjectionRole? registrationRole,
        CustomizationLevel level,
        string? fieldName,
        string? diagnosticId,
        Type? fieldType = null)
    {
        if (services.GetService<IDevModeOverlayController>() is null)
        {
            return;
        }

        string projectionName = projectionType.FullName ?? projectionType.Name;
        string componentName = componentType.FullName ?? componentType.Name;
        string sourceIdentity = projectionName + ":" + role + ":" + registrationRole + ":" + fieldName + ":" + componentName;
        string description = fieldName is null ? "Full projection-view replacement." : "Field slot replacement.";

        builder.OpenComponent<FcDevModeAnnotation>(0);
        builder.AddAttribute(1, nameof(FcDevModeAnnotation.Node), new ComponentTreeNode(
            AnnotationKey: sourceIdentity + ":" + instanceKey,
            Convention: new ConventionDescriptor(
                fieldName ?? componentType.Name,
                description,
                "Inspect the registered replacement component.",
                level),
            ContractTypeName: fieldType is null ? componentName : TypeReference(fieldType),
            CurrentLevel: level,
            OriginatingProjectionTypeName: TypeReference(projectionType),
            Role: registrationRole,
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

    /// <summary>Formats the C# type reference recorded in executed override annotations.</summary>
    /// <param name="type">The CLR type to format.</param>
    /// <returns>The qualified C# type reference.</returns>
    internal static string TypeReference(Type type)
    {
        if (type.IsArray)
        {
            return TypeReference(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        }

        return NamedTypeReference(type, type.GenericTypeArguments);
    }

    private static string NamedTypeReference(Type type, Type[] arguments)
    {
        Type? declaring = type.DeclaringType;
        int declaringArity = declaring?.GetGenericArguments().Length ?? 0;
        int localArity = type.GetGenericArguments().Length - declaringArity;
        string name = type.Name.Split('`')[0];
        string? scope = declaring is null ? type.Namespace : NamedTypeReference(declaring, arguments);
        string qualified = string.IsNullOrEmpty(scope) ? name : scope + "." + name;
        return localArity > 0
            ? qualified + "<" + string.Join(", ", arguments.Skip(declaringArity).Take(localArity).Select(TypeReference)) + ">"
            : qualified;
    }
}
#endif
