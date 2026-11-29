using System.Collections.Immutable;

namespace Hexalith.FrontComposer.SourceTools.Drift;

internal sealed class DriftCurrentContract(
    string family,
    string type,
    string boundedContext,
    string? displayName,
    string? displayGroupName,
    string? role,
    string? icon,
    bool? destructive,
    string? requiresPolicy,
    string? emptyStateCtaCommandTypeName,
    ImmutableArray<DriftCurrentProperty> properties,
    string sourcePath,
    int sourceLine,
    int sourceColumn,
    string? description = null) {
    internal string Family { get; } = family;
    internal string Type { get; } = type;
    internal string BoundedContext { get; } = boundedContext;
    internal string? DisplayName { get; } = displayName;
    internal string? DisplayGroupName { get; } = displayGroupName;

    /// <summary>Gets the string supplied by the declaration's description attribute.</summary>
    internal string? Description { get; } = description;
    internal string? Role { get; } = role;
    internal string? Icon { get; } = icon;
    internal bool? Destructive { get; } = destructive;
    internal string? RequiresPolicy { get; } = requiresPolicy;
    /// <summary>Story 9-1 P6 (AC7): contract-level <c>[ProjectionEmptyStateCta]</c> target command type name.</summary>
    internal string? EmptyStateCtaCommandTypeName { get; } = emptyStateCtaCommandTypeName;
    internal ImmutableArray<DriftCurrentProperty> Properties { get; } = properties;
    internal string SourcePath { get; } = sourcePath;
    internal int SourceLine { get; } = sourceLine;
    internal int SourceColumn { get; } = sourceColumn;
    internal string IdentityWithoutContext => Family + "|" + Type;
}
