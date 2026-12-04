using System.Collections.Immutable;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.Extensions.DependencyInjection;

namespace Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

/// <summary>Marks a descriptor-source registration owned by the slot override extension.</summary>
internal sealed class ProjectionSlotOverrideRegistration : ServiceDescriptor
{
    private readonly ImmutableList<ProjectionSlotDescriptor> _descriptors;

    private ProjectionSlotOverrideRegistration(ImmutableList<ProjectionSlotDescriptor> descriptors)
        : base(typeof(ProjectionSlotDescriptorSource), ProjectionSlotDescriptorSource.FromOverrides(descriptors))
    {
        _descriptors = descriptors;
    }

    /// <summary>Starts an extension-owned source with the given descriptor.</summary>
    /// <param name="descriptor">The first descriptor in the group.</param>
    /// <returns>The new source registration.</returns>
    internal static ProjectionSlotOverrideRegistration Create(ProjectionSlotDescriptor descriptor)
        => new(ImmutableList.Create(descriptor));

    /// <summary>Appends an override without changing a provider's earlier snapshot.</summary>
    /// <param name="descriptor">The next descriptor in the group.</param>
    /// <returns>The replacement source registration.</returns>
    internal ProjectionSlotOverrideRegistration Append(ProjectionSlotDescriptor descriptor)
        => new(_descriptors.Add(descriptor));
}
