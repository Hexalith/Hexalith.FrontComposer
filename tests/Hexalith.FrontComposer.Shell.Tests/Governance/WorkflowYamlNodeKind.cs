namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Identifies the structural kind of a parsed <see cref="WorkflowYamlNode"/>.
/// </summary>
internal enum WorkflowYamlNodeKind
{
    /// <summary>
    /// Represents an absent or explicit YAML null value (<c>~</c>, <c>null</c>, or empty mapping value).
    /// </summary>
    Null,

    /// <summary>
    /// Represents a plain, quoted, or block scalar string value.
    /// </summary>
    Scalar,

    /// <summary>
    /// Represents an ordered block or flow sequence of child nodes.
    /// </summary>
    Sequence,

    /// <summary>
    /// Represents a block or flow mapping of unique string keys to child nodes.
    /// </summary>
    Mapping,
}
