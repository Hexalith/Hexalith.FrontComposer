using System.Collections.ObjectModel;

namespace Hexalith.FrontComposer.Schema.Diagnostics;

/// <summary>
/// Holds analyzer-generated parameters with ordinal value equality for repeatable delta comparisons.
/// </summary>
/// <param name="parameters">The parameters to copy into an ordinal-keyed read-only snapshot.</param>
internal sealed class SchemaDeltaParameters(Dictionary<string, string> parameters)
    : ReadOnlyDictionary<string, string>(new Dictionary<string, string>(parameters, StringComparer.Ordinal))
{
    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        return obj is SchemaDeltaParameters other
            && Count == other.Count
            && this.All(pair => other.TryGetValue(pair.Key, out string? value)
                && string.Equals(pair.Value, value, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int hash = Count;
        foreach (KeyValuePair<string, string> pair in this)
        {
            hash ^= unchecked((StringComparer.Ordinal.GetHashCode(pair.Key) * 397)
                ^ StringComparer.Ordinal.GetHashCode(pair.Value));
        }

        return hash;
    }
}
