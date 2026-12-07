namespace Hexalith.FrontComposer.Contracts.Mcp;

/// <summary>
/// SDK-neutral descriptor for a user-editable command parameter or projection field.
/// </summary>
///
/// <remarks>
/// Both a null and an empty badge mapping denote that the parameter or field has no badge overrides.
/// </remarks>
public sealed record McpParameterDescriptor(
    string Name,
    string TypeName,
    string JsonType,
    bool IsRequired,
    bool IsNullable,
    string Title,
    string? Description,
    IReadOnlyList<string> EnumValues,
    bool IsUnsupported,
    IReadOnlyDictionary<string, string>? BadgeMappings = null,
    string DisplayFormat = "Default")
{
    /// <summary>
    /// Gets optional static display labels keyed by enum member name, populated from
    /// <c>[Display(Name = ...)]</c> annotations without a <c>ResourceType</c>.
    /// </summary>
    /// <remarks>
    /// Display labels are presentation metadata only and do not participate in canonical schema
    /// fingerprints or agent-contract enum wire values (<see cref="EnumValues"/>). Both a
    /// <see langword="null"/> and an empty dictionary denote that no static enum display overrides
    /// are supplied.
    /// </remarks>
    public IReadOnlyDictionary<string, string>? EnumDisplayNames { get; init; }
}
