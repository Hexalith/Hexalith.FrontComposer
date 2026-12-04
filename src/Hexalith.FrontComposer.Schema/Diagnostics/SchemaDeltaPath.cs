using System.Text;

namespace Hexalith.FrontComposer.Schema.Diagnostics;

/// <summary>Retains the literal member of a schema delta until its display path is needed.</summary>
/// <param name="prefix">The parent path.</param>
/// <param name="name">The literal member name.</param>
/// <param name="suffix">A known structural suffix beneath the literal member, or an empty string.</param>
internal sealed class SchemaDeltaPath(string prefix, string name, string suffix)
{
    private const string HexDigits = "0123456789abcdef";

    /// <summary>Determines whether the member can be displayed in ordinary dot notation.</summary>
    internal static bool RequiresQuoting(string name)
    {
        if (name.Length == 0 || !IsNameStart(name[0]))
        {
            return true;
        }

        for (int i = 1; i < name.Length; i++)
        {
            char character = name[i];
            if (!IsNameStart(character) && character is not (>= '0' and <= '9'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Builds the diagnostic prefix and up to one additional Unicode scalar for the truncator.
    /// Reports an earlier safe cutoff if the nominal limit would split an escape.
    /// </summary>
    internal string BuildQuotedPrefix(int maxPathLength, out int splitEscapeStart)
    {
        splitEscapeStart = -1;
        int probeLimit = maxPathLength + 2;
        StringBuilder builder = new();
        _ = builder.Append(prefix).Append("[\"");

        int index = 0;
        while (index < name.Length && builder.Length < probeLimit)
        {
            char character = name[index++];
            int escapeLength = character is '"' or '\\' ? 2 : char.IsControl(character) ? 6 : 0;
            if (escapeLength == 0)
            {
                _ = builder.Append(character);
                continue;
            }

            if (builder.Length < maxPathLength && builder.Length + escapeLength > maxPathLength)
            {
                splitEscapeStart = builder.Length;
            }

            AppendEscape(builder, character, escapeLength, probeLimit - builder.Length);
        }

        if (index == name.Length)
        {
            _ = builder.Append("\"]", 0, Math.Min(2, probeLimit - builder.Length));
            _ = builder.Append(suffix, 0, Math.Min(suffix.Length, probeLimit - builder.Length));
        }

        return builder.ToString();
    }

    private static void AppendEscape(StringBuilder builder, char character, int escapeLength, int available)
    {
        _ = builder.Append('\\');
        if (available == 1)
        {
            return;
        }

        if (escapeLength == 2)
        {
            _ = builder.Append(character);
            return;
        }

        _ = builder.Append('u');
        for (int shift = 12; shift >= 0 && available > 2; shift -= 4, available--)
        {
            _ = builder.Append(HexDigits[(character >> shift) & 0xF]);
        }
    }

    private static bool IsNameStart(char character)
        => character is '_' or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or >= '\u00A0';
}
