using System.Collections.Immutable;

namespace Hexalith.FrontComposer.Contracts.Rendering;

/// <summary>
/// Cascading parameter carrying row-level projection context down to generated command renderers so
/// that <c>ProjectionContextProvider</c> can pre-fill derivable fields (Story 2-2 Decision D27).
/// Host DataGrid rows (Epic 4) cascade this; Story 2-2 renderers tolerate <see langword="null"/>.
/// </summary>
/// <remarks>
/// Equality is structural across all properties, including <see cref="Fields"/>. The synthesized
/// record equality is overridden because <see cref="IImmutableDictionary{TKey, TValue}"/> uses
/// reference equality by default — without the override, two contexts with logically identical
/// fields in distinct dictionary instances would compare unequal.
/// </remarks>
public sealed record ProjectionContext {

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectionContext"/> record.
    /// </summary>
    /// <param name="projectionTypeFqn">Fully qualified name of the projection type (e.g. <c>Counter.Domain.CounterProjection</c>).</param>
    /// <param name="boundedContext">Bounded context the projection belongs to.</param>
    /// <param name="aggregateId">Optional aggregate identifier when the row represents a single entity.</param>
    /// <param name="fields">Per-column values available for derivable-field lookup, keyed by property name. Must not be null.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="projectionTypeFqn"/> or <paramref name="boundedContext"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fields"/> is null.</exception>
    public ProjectionContext(
        string projectionTypeFqn,
        string boundedContext,
        string? aggregateId,
        IImmutableDictionary<string, object?> fields) {
        ProjectionTypeFqn = projectionTypeFqn;
        BoundedContext = boundedContext;
        AggregateId = aggregateId;
        Fields = fields;
    }

    /// <summary>Gets the fully qualified name of the projection type.</summary>
    public string ProjectionTypeFqn {
        get;
        init {
            if (string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Projection type FQN cannot be null, empty, or whitespace.", nameof(value));
            }

            field = value;
        }
    } = string.Empty;

    /// <summary>Gets the bounded context the projection belongs to.</summary>
    public string BoundedContext {
        get;
        init {
            if (string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Bounded context cannot be null, empty, or whitespace.", nameof(value));
            }

            field = value;
        }
    } = string.Empty;

    /// <summary>Gets the optional aggregate identifier when the row represents a single entity.</summary>
    public string? AggregateId { get; init; }

    /// <summary>
    /// Gets the per-column values available for derivable-field lookup, keyed by property name.
    /// </summary>
    /// <remarks>
    /// Typed as <see cref="IImmutableDictionary{TKey, TValue}"/> so that snapshots cannot be
    /// mutated by the producer after cascading; consumers can rely on the contents being stable.
    /// </remarks>
    public IImmutableDictionary<string, object?> Fields {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    } = ImmutableDictionary<string, object?>.Empty;

    /// <inheritdoc />
    public bool Equals(ProjectionContext? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(ProjectionTypeFqn, other.ProjectionTypeFqn, StringComparison.Ordinal)
            && string.Equals(BoundedContext, other.BoundedContext, StringComparison.Ordinal)
            && string.Equals(AggregateId, other.AggregateId, StringComparison.Ordinal)
            && FieldsEqual(Fields, other.Fields);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(ProjectionTypeFqn);
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(BoundedContext);
            hash = (hash * 31) + (AggregateId is null ? 0 : StringComparer.Ordinal.GetHashCode(AggregateId));
            int fieldsHash = 0;
            foreach (KeyValuePair<string, object?> kvp in Fields)
            {
                int keyHash = StringComparer.Ordinal.GetHashCode(kvp.Key);
                int valueHash = kvp.Value is null ? 0 : EqualityComparer<object?>.Default.GetHashCode(kvp.Value);
                fieldsHash += (keyHash * 397) ^ valueHash;
            }

            hash = (hash * 31) + Fields.Count;
            hash = (hash * 31) + fieldsHash;
            return hash;
        }
    }

    private static bool FieldsEqual(IImmutableDictionary<string, object?> left, IImmutableDictionary<string, object?> right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left.Count != right.Count)
        {
            return false;
        }

        if (left.Count == 0)
        {
            return true;
        }

        if (!HasOrdinalFieldKeys(left) || !HasOrdinalFieldKeys(right))
        {
            // Compare stored entries using ordinal key matching and default value equality,
            // preserving multiplicity for custom comparers that allow distinct key objects
            // with identical ordinal text.
            return FieldsEqualByEntries(left, right);
        }

        EqualityComparer<object?> valueComparer = EqualityComparer<object?>.Default;
        foreach (KeyValuePair<string, object?> kvp in left)
        {
            if (!right.TryGetValue(kvp.Key, out object? rightValue) || !valueComparer.Equals(kvp.Value, rightValue))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasOrdinalFieldKeys(IImmutableDictionary<string, object?> fields)
        => fields is ImmutableDictionary<string, object?> dictionary
            && (ReferenceEquals(dictionary.KeyComparer, StringComparer.Ordinal)
                || ReferenceEquals(dictionary.KeyComparer, EqualityComparer<string>.Default));

    private static bool FieldsEqualByEntries(
        IImmutableDictionary<string, object?> left,
        IImmutableDictionary<string, object?> right)
    {
        Dictionary<string, List<object?>> remainingByKey = new(left.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, object?> entry in left)
        {
            if (!remainingByKey.TryGetValue(entry.Key, out List<object?>? values))
            {
                values = new List<object?>(1);
                remainingByKey.Add(entry.Key, values);
            }

            values.Add(entry.Value);
        }

        EqualityComparer<object?> valueComparer = EqualityComparer<object?>.Default;
        foreach (KeyValuePair<string, object?> entry in right)
        {
            if (!remainingByKey.TryGetValue(entry.Key, out List<object?>? values))
            {
                return false;
            }

            int matchIndex = -1;
            for (int i = 0; i < values.Count; i++)
            {
                if (valueComparer.Equals(values[i], entry.Value))
                {
                    matchIndex = i;
                    break;
                }
            }

            if (matchIndex < 0)
            {
                return false;
            }

            int lastIndex = values.Count - 1;
            values[matchIndex] = values[lastIndex];
            values.RemoveAt(lastIndex);
            if (values.Count == 0)
            {
                _ = remainingByKey.Remove(entry.Key);
            }
        }

        return remainingByKey.Count == 0;
    }
}
