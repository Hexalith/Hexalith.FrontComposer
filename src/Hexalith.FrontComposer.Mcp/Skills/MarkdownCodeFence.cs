namespace Hexalith.FrontComposer.Mcp.Skills;

/// <summary>Identifies a Markdown code fence by its delimiter and opening length.</summary>
/// <param name="Delimiter">The backtick or tilde used in the opening fence.</param>
/// <param name="Length">The number of delimiters in the opening fence.</param>
internal readonly record struct MarkdownCodeFence(char Delimiter, int Length)
{
    /// <summary>Reads an opening fence and the optional info string from a line.</summary>
    internal static bool TryOpen(
        ReadOnlySpan<char> line,
        out MarkdownCodeFence fence,
        out ReadOnlySpan<char> info)
    {
        // Backtick examples historically accept list indentation in skill documents.
        ReadOnlySpan<char> trimmed = line.TrimStart();
        line = !trimmed.IsEmpty && trimmed[0] == '`' ? trimmed : RemoveTopLevelIndent(line);
        fence = default;
        info = default;
        if (line.Length < 3 || line[0] is not ('`' or '~'))
        {
            return false;
        }

        char delimiter = line[0];
        int length = CountDelimiters(line, delimiter);
        if (length < 3 || (delimiter == '`' && line[length..].Contains('`')))
        {
            return false;
        }

        fence = new MarkdownCodeFence(delimiter, length);
        info = line[length..].Trim();
        return true;
    }

    /// <summary>Checks for a closing marker with the same delimiter and sufficient length.</summary>
    internal bool IsClosing(ReadOnlySpan<char> line)
    {
        line = Delimiter == '`' ? line.Trim() : RemoveTopLevelIndent(line).TrimEnd();
        return line.Length >= Length && CountDelimiters(line, Delimiter) == line.Length;
    }

    /// <summary>Checks whether the line has indentation for a top-level code block.</summary>
    internal static bool HasCodeIndentation(ReadOnlySpan<char> line)
    {
        ReadOnlySpan<char> text = RemoveTopLevelIndent(line);
        return !text.IsEmpty && text[0] is ' ' or '\t';
    }

    private static ReadOnlySpan<char> RemoveTopLevelIndent(ReadOnlySpan<char> line)
    {
        // Four spaces or a tab start indented code at the top level.
        int indent = 0;
        while (indent < 3 && indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        return line[indent..];
    }

    private static int CountDelimiters(ReadOnlySpan<char> line, char delimiter)
    {
        int length = 0;
        while (length < line.Length && line[length] == delimiter)
        {
            length++;
        }

        return length;
    }
}
