namespace Hexalith.FrontComposer.SourceTools.Parsing;

/// <summary>
/// Maps an enum member name to a static display label extracted from
/// <c>[Display(Name = ...)]</c> without a <c>ResourceType</c>.
/// </summary>
public sealed class EnumDisplayNameEntry : IEquatable<EnumDisplayNameEntry>
{
    public EnumDisplayNameEntry(string enumMemberName, string displayName)
    {
        EnumMemberName = enumMemberName;
        DisplayName = displayName;
    }

    public string EnumMemberName { get; }

    public string DisplayName { get; }

    public bool Equals(EnumDisplayNameEntry? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(EnumMemberName, other.EnumMemberName, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as EnumDisplayNameEntry);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(EnumMemberName);
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(DisplayName);
            return hash;
        }
    }
}
