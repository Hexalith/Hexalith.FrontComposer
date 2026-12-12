namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Represents an immutable node in a structurally parsed GitHub Actions workflow YAML document.
/// </summary>
internal sealed class WorkflowYamlNode
{
    private static readonly WorkflowYamlNode NullInstance = new(
        WorkflowYamlNodeKind.Null,
        scalarValue: null,
        isPlainScalar: false,
        sequenceItems: [],
        mappingEntries: new Dictionary<string, WorkflowYamlNode>(StringComparer.Ordinal));

    private WorkflowYamlNode(
        WorkflowYamlNodeKind kind,
        string? scalarValue,
        bool isPlainScalar,
        IReadOnlyList<WorkflowYamlNode> sequenceItems,
        IReadOnlyDictionary<string, WorkflowYamlNode> mappingEntries)
    {
        Kind = kind;
        ScalarValue = scalarValue;
        IsPlainScalar = isPlainScalar;
        SequenceItems = sequenceItems;
        MappingEntries = mappingEntries;
    }

    /// <summary>
    /// Gets the structural kind of this node.
    /// </summary>
    public WorkflowYamlNodeKind Kind { get; }

    /// <summary>
    /// Gets the scalar text when <see cref="Kind"/> is <see cref="WorkflowYamlNodeKind.Scalar"/>;
    /// otherwise <see langword="null"/>.
    /// </summary>
    public string? ScalarValue { get; }

    /// <summary>
    /// Gets a value indicating whether this node is an unquoted plain scalar (neither quoted nor a
    /// block scalar).
    /// </summary>
    public bool IsPlainScalar { get; }

    /// <summary>
    /// Gets the ordered child items when <see cref="Kind"/> is <see cref="WorkflowYamlNodeKind.Sequence"/>;
    /// otherwise an empty list.
    /// </summary>
    public IReadOnlyList<WorkflowYamlNode> SequenceItems { get; }

    /// <summary>
    /// Gets the mapping entries when <see cref="Kind"/> is <see cref="WorkflowYamlNodeKind.Mapping"/>;
    /// otherwise an empty dictionary.
    /// </summary>
    public IReadOnlyDictionary<string, WorkflowYamlNode> MappingEntries { get; }

    /// <summary>
    /// Returns the shared null node instance.
    /// </summary>
    /// <returns>A <see cref="WorkflowYamlNode"/> of kind <see cref="WorkflowYamlNodeKind.Null"/>.</returns>
    public static WorkflowYamlNode Null() => NullInstance;

    /// <summary>
    /// Creates a scalar node.
    /// </summary>
    /// <param name="value">The scalar string value.</param>
    /// <param name="isPlainScalar">
    /// <see langword="true"/> if the scalar was written as an unquoted plain scalar; <see langword="false"/>
    /// if it was single-quoted, double-quoted, or a block scalar.
    /// </param>
    /// <returns>A <see cref="WorkflowYamlNode"/> of kind <see cref="WorkflowYamlNodeKind.Scalar"/>.</returns>
    public static WorkflowYamlNode Scalar(string value, bool isPlainScalar)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new WorkflowYamlNode(
            WorkflowYamlNodeKind.Scalar,
            value,
            isPlainScalar,
            sequenceItems: [],
            mappingEntries: new Dictionary<string, WorkflowYamlNode>(StringComparer.Ordinal));
    }

    /// <summary>
    /// Creates a sequence node.
    /// </summary>
    /// <param name="items">The ordered sequence items.</param>
    /// <returns>A <see cref="WorkflowYamlNode"/> of kind <see cref="WorkflowYamlNodeKind.Sequence"/>.</returns>
    public static WorkflowYamlNode Sequence(IReadOnlyList<WorkflowYamlNode> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new WorkflowYamlNode(
            WorkflowYamlNodeKind.Sequence,
            scalarValue: null,
            isPlainScalar: false,
            sequenceItems: [.. items],
            mappingEntries: new Dictionary<string, WorkflowYamlNode>(StringComparer.Ordinal));
    }

    /// <summary>
    /// Creates a mapping node.
    /// </summary>
    /// <param name="entries">The mapping entries keyed by exact YAML key name.</param>
    /// <returns>A <see cref="WorkflowYamlNode"/> of kind <see cref="WorkflowYamlNodeKind.Mapping"/>.</returns>
    public static WorkflowYamlNode Mapping(IReadOnlyDictionary<string, WorkflowYamlNode> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return new WorkflowYamlNode(
            WorkflowYamlNodeKind.Mapping,
            scalarValue: null,
            isPlainScalar: false,
            sequenceItems: [],
            mappingEntries: new Dictionary<string, WorkflowYamlNode>(entries, StringComparer.Ordinal));
    }

    /// <summary>
    /// Attempts to retrieve a property from this mapping node.
    /// </summary>
    /// <param name="key">The exact YAML mapping key.</param>
    /// <param name="value">When this method returns, contains the property node if found; otherwise <see cref="Null"/>.</param>
    /// <returns><see langword="true"/> if this node is a mapping containing <paramref name="key"/>; otherwise <see langword="false"/>.</returns>
    public bool TryGetProperty(string key, out WorkflowYamlNode value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (Kind == WorkflowYamlNodeKind.Mapping && MappingEntries.TryGetValue(key, out WorkflowYamlNode? found))
        {
            value = found;
            return true;
        }

        value = NullInstance;
        return false;
    }

    /// <summary>
    /// Retrieves a required property from this mapping node, throwing if this node is not a mapping
    /// or does not contain <paramref name="key"/>.
    /// </summary>
    /// <param name="key">The exact YAML mapping key.</param>
    /// <returns>The child node associated with <paramref name="key"/>.</returns>
    public WorkflowYamlNode GetRequiredProperty(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (TryGetProperty(key, out WorkflowYamlNode value))
        {
            return value;
        }

        throw new KeyNotFoundException($"YAML mapping does not contain required key '{key}'.");
    }

    /// <summary>
    /// Attempts to retrieve a scalar property value from this mapping node.
    /// </summary>
    /// <param name="key">The exact YAML mapping key.</param>
    /// <param name="value">When this method returns, contains the scalar value if found; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the property exists and is a scalar; otherwise <see langword="false"/>.</returns>
    public bool TryGetScalar(string key, out string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (TryGetProperty(key, out WorkflowYamlNode property) && property.Kind == WorkflowYamlNodeKind.Scalar)
        {
            value = property.ScalarValue;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Retrieves a required scalar property value from this mapping node, throwing if absent or
    /// not a scalar.
    /// </summary>
    /// <param name="key">The exact YAML mapping key.</param>
    /// <returns>The non-null scalar value associated with <paramref name="key"/>.</returns>
    public string GetRequiredScalar(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (TryGetScalar(key, out string? value) && value is not null)
        {
            return value;
        }

        throw new InvalidOperationException($"YAML mapping does not contain required scalar key '{key}'.");
    }

    /// <summary>
    /// Returns the ordered scalar values of a sequence node, throwing if this node is not a sequence
    /// or contains any non-scalar item.
    /// </summary>
    /// <returns>The ordered scalar items.</returns>
    public IReadOnlyList<string> GetSequenceScalars()
    {
        if (Kind != WorkflowYamlNodeKind.Sequence)
        {
            throw new InvalidOperationException($"Expected a YAML sequence node, but found {Kind}.");
        }

        List<string> scalars = new(SequenceItems.Count);
        foreach (WorkflowYamlNode item in SequenceItems)
        {
            if (item.Kind != WorkflowYamlNodeKind.Scalar || item.ScalarValue is null)
            {
                throw new InvalidOperationException($"Expected scalar items in YAML sequence, but found {item.Kind}.");
            }

            scalars.Add(item.ScalarValue);
        }

        return scalars;
    }

    /// <summary>
    /// Determines whether this node or any descendant mapping contains a mapping entry with the
    /// specified exact key.
    /// </summary>
    /// <param name="key">The exact YAML mapping key to search for.</param>
    /// <returns><see langword="true"/> if any mapping in the subtree contains <paramref name="key"/>; otherwise <see langword="false"/>.</returns>
    public bool ContainsMappingKeyRecursive(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (Kind == WorkflowYamlNodeKind.Mapping)
        {
            if (MappingEntries.ContainsKey(key))
            {
                return true;
            }

            foreach (WorkflowYamlNode child in MappingEntries.Values)
            {
                if (child.ContainsMappingKeyRecursive(key))
                {
                    return true;
                }
            }
        }
        else if (Kind == WorkflowYamlNodeKind.Sequence)
        {
            foreach (WorkflowYamlNode item in SequenceItems)
            {
                if (item.ContainsMappingKeyRecursive(key))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
