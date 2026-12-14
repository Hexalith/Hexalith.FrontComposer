using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Invocation;

internal sealed record FrontComposerMcpProjectionDescriptorSnapshot(
    string ProtocolUri,
    string Name,
    string ProjectionTypeName,
    string BoundedContext,
    string Title,
    string? Description,
    IReadOnlyList<McpParameterDescriptor> Fields,
    McpProjectionRenderStrategy RenderStrategy,
    string? EntityPluralLabel,
    string? EmptyStateCtaCommandName,
    SchemaFingerprint? Fingerprint) {
    public static FrontComposerMcpProjectionDescriptorSnapshot FromDescriptor(McpResourceDescriptor descriptor)
        => new(
            descriptor.ProtocolUri,
            descriptor.Name,
            descriptor.ProjectionTypeName,
            descriptor.BoundedContext,
            descriptor.Title,
            descriptor.Description,
            [.. descriptor.Fields.Select(CopyParameter)],
            descriptor.RenderStrategy,
            descriptor.EntityPluralLabel,
            descriptor.EmptyStateCtaCommandName,
            descriptor.Fingerprint);

    public McpResourceDescriptor ToDescriptor()
        => new(
            ProtocolUri,
            Name,
            ProjectionTypeName,
            BoundedContext,
            Title,
            Description,
            Fields,
            RenderStrategy,
            EntityPluralLabel,
            EmptyStateCtaCommandName,
            Fingerprint);

    private static McpParameterDescriptor CopyParameter(McpParameterDescriptor parameter)
        => parameter with {
            EnumValues = parameter.EnumValues.ToArray(),
            BadgeMappings = parameter.BadgeMappings is null
                ? null
                : new Dictionary<string, string>(parameter.BadgeMappings, BadgeComparer(parameter.BadgeMappings)),
            EnumDisplayNames = parameter.EnumDisplayNames is null
                ? null
                : new Dictionary<string, string>(parameter.EnumDisplayNames, StringComparer.Ordinal),
        };

    private static StringComparer BadgeComparer(IReadOnlyDictionary<string, string> mappings)
    {
        // IReadOnlyDictionary has no comparer contract. Retain only known ordinal semantics
        // so the snapshot never holds a host-provided comparer or probes for alternate keys.
        object? comparer = mappings switch
        {
            Dictionary<string, string> map => map.Comparer,
            ConcurrentDictionary<string, string> map => map.Comparer,
            OrderedDictionary<string, string> map => map.Comparer,
            SortedDictionary<string, string> map => map.Comparer,
            SortedList<string, string> map => map.Comparer,
            FrozenDictionary<string, string> map => map.Comparer,
            ImmutableDictionary<string, string> map => map.KeyComparer,
            ImmutableSortedDictionary<string, string> map => map.KeyComparer,
            ImmutableDictionary<string, string>.Builder map => map.KeyComparer,
            ImmutableSortedDictionary<string, string>.Builder map => map.KeyComparer,
            _ => null,
        };

        return StringComparer.IsWellKnownOrdinalComparer(comparer as IEqualityComparer<string?>, out bool ignoreCase) && ignoreCase
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
    }
}

