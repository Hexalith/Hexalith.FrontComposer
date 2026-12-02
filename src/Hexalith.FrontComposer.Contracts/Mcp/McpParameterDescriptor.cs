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
    string DisplayFormat = "Default");
