using System.Linq.Expressions;

using Hexalith.FrontComposer.Contracts.Attributes;

namespace Hexalith.FrontComposer.Contracts.Rendering;

/// <summary>
/// Provides typed lookup for Level 3 field-slot overrides.
/// </summary>
public static class ProjectionSlotRegistryExtensions
{
    /// <summary>
    /// Resolves a field-slot descriptor using the same direct property selector as typed registration.
    /// </summary>
    /// <typeparam name="TProjection">The projection type to resolve.</typeparam>
    /// <typeparam name="TField">The selector's return type.</typeparam>
    /// <param name="registry">The slot registry to query.</param>
    /// <param name="field">A direct property selector such as <c>projection =&gt; projection.Priority</c>.</param>
    /// <param name="role">Optional projection role. Omit to look up a role-agnostic slot.</param>
    /// <returns>The selected descriptor, or <see langword="null"/> when the registry has no valid match.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> or <paramref name="field"/> is null.</exception>
    /// <exception cref="ProjectionSlotSelectorException"><paramref name="field"/> is an invalid slot selector.</exception>
    /// <seealso cref="IProjectionSlotRegistry.Resolve(Type, ProjectionRole?, string)"/>
    public static ProjectionSlotDescriptor? Resolve<TProjection, TField>(
        this IProjectionSlotRegistry registry,
        Expression<Func<TProjection, TField>> field,
        ProjectionRole? role = null)
    {
#if NET10_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(registry);
#else
        if (registry is null)
        {
            throw new ArgumentNullException(nameof(registry));
        }
#endif

        ProjectionSlotFieldIdentity identity = ProjectionSlotSelector.Parse(field);
        return registry.Resolve(typeof(TProjection), role, identity.Name);
    }
}
