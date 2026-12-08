using System.Text.RegularExpressions;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Evaluates GitHub Actions workflow YAML slices for <c>continue-on-error</c> directives across
/// canonical and alternate YAML boolean, quoted, compacted, multiline, and expression spellings.
/// </summary>
internal static partial class WorkflowContinueOnErrorMatcher
{
    private static readonly HashSet<string> TruthyYamlBooleans = new(StringComparer.OrdinalIgnoreCase)
    {
        "true",
        "yes",
        "y",
        "on",
    };

    /// <summary>
    /// Determines whether the YAML slice contains any non-commented <c>continue-on-error</c>
    /// directive whose value is not an explicit, unquoted <c>false</c>.
    /// </summary>
    /// <remarks>
    /// Fail-closed for blocking workflow, job, and step assertions: catches truthy YAML booleans
    /// (<c>true</c>, <c>True</c>, <c>TRUE</c>, <c>yes</c>, <c>Yes</c>, <c>on</c>, <c>On</c>, <c>y</c>),
    /// compacted forms (<c>continue-on-error:true</c>), spaced separators (<c>continue-on-error : true</c>),
    /// quoted values (<c>'true'</c>, <c>"true"</c>, <c>'false'</c>, <c>"false"</c>), inline comments,
    /// list-item prefixes (<c>- continue-on-error: true</c>), multiline values, and GitHub Actions
    /// expressions (<c>${{ ... }}</c>), while ignoring YAML comments and block-scalar script bodies.
    /// </remarks>
    /// <param name="yamlSlice">The workflow, job, or step YAML slice to inspect.</param>
    /// <returns>
    /// <see langword="true"/> if any active <c>continue-on-error</c> directive could allow failure
    /// to continue or is not explicitly unquoted <c>false</c>; otherwise <see langword="false"/>.
    /// </returns>
    public static bool MayContinueOnError(string yamlSlice)
    {
        ArgumentNullException.ThrowIfNull(yamlSlice);

        foreach ((string rawValue, bool isBlockScalar) in ExtractContinueOnErrorDirectives(yamlSlice))
        {
            if (!IsExplicitUnquotedFalse(rawValue, isBlockScalar))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether the YAML slice contains at least one non-commented
    /// <c>continue-on-error</c> directive explicitly set to a truthy YAML boolean.
    /// </summary>
    /// <remarks>
    /// Intended for positive advisory assertions where a step or job must be marked advisory.
    /// Recognizes unquoted or single/double-quoted YAML truthy booleans
    /// (<c>true</c>, <c>yes</c>, <c>y</c>, <c>on</c>, case-insensitive), compacted or spaced
    /// separators, list-item prefixes, multiline scalars, and inline comments, while returning
    /// <see langword="false"/> for comments, <c>false</c>, and conditional expressions.
    /// </remarks>
    /// <param name="yamlSlice">The workflow, job, or step YAML slice to inspect.</param>
    /// <returns>
    /// <see langword="true"/> if an active <c>continue-on-error</c> directive has a truthy YAML
    /// boolean value; otherwise <see langword="false"/>.
    /// </returns>
    public static bool HasTruthyContinueOnError(string yamlSlice)
    {
        ArgumentNullException.ThrowIfNull(yamlSlice);

        foreach ((string rawValue, _) in ExtractContinueOnErrorDirectives(yamlSlice))
        {
            if (IsTruthyYamlBoolean(rawValue))
            {
                return true;
            }
        }

        return false;
    }

    private static List<(string RawValue, bool IsBlockScalar)> ExtractContinueOnErrorDirectives(string yamlSlice)
    {
        string normalized = yamlSlice.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        string[] lines = normalized.Split('\n');
        List<(string RawValue, bool IsBlockScalar)> directives = [];
        int? activeBlockScalarIndent = null;

        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            int indent = CountLeadingIndent(line);
            if (activeBlockScalarIndent is int blockIndent)
            {
                if (indent > blockIndent)
                {
                    continue;
                }

                activeBlockScalarIndent = null;
            }

            string trimmedStart = line[indent..];
            if (trimmedStart.StartsWith('#'))
            {
                continue;
            }

            Match directive = ContinueOnErrorLineRegex().Match(line);
            if (directive.Success)
            {
                string inlineValue = StripInlineYamlComment(directive.Groups["value"].Value).Trim();
                int keyColumn = directive.Groups["key"].Index;
                bool isBlockScalar = BlockScalarHeaderRegex().IsMatch(inlineValue);

                if (inlineValue.Length == 0 || isBlockScalar)
                {
                    string multilineValue = ReadMultilineScalarValue(lines, ref index, keyColumn, isBlockScalar);
                    directives.Add((multilineValue, isBlockScalar));
                }
                else
                {
                    directives.Add((inlineValue, false));
                }

                continue;
            }

            Match mappingLine = MappingLineRegex().Match(line);
            if (mappingLine.Success)
            {
                string afterColon = StripInlineYamlComment(mappingLine.Groups["value"].Value).Trim();
                if (BlockScalarHeaderRegex().IsMatch(afterColon))
                {
                    activeBlockScalarIndent = mappingLine.Groups["key"].Index;
                }
            }
        }

        return directives;
    }

    private static string ReadMultilineScalarValue(
        string[] lines,
        ref int index,
        int keyColumn,
        bool isBlockScalar)
    {
        List<string> parts = [];
        int scan = index + 1;

        while (scan < lines.Length)
        {
            string candidate = lines[scan];
            if (string.IsNullOrWhiteSpace(candidate))
            {
                scan++;
                continue;
            }

            int candidateIndent = CountLeadingIndent(candidate);
            string trimmedStart = candidate[candidateIndent..];

            if (!isBlockScalar && trimmedStart.StartsWith('#'))
            {
                scan++;
                continue;
            }

            if (candidateIndent <= keyColumn)
            {
                break;
            }

            string content = isBlockScalar
                ? candidate.Trim()
                : StripInlineYamlComment(candidate).Trim();

            if (content.Length > 0)
            {
                parts.Add(content);
            }

            index = scan;
            scan++;
        }

        return string.Join(isBlockScalar ? '\n' : ' ', parts);
    }

    private static string StripInlineYamlComment(string text)
    {
        bool inSingleQuote = false;
        bool inDoubleQuote = false;

        for (int index = 0; index < text.Length; index++)
        {
            char current = text[index];
            if (inSingleQuote)
            {
                if (current == '\'')
                {
                    if (index + 1 < text.Length && text[index + 1] == '\'')
                    {
                        index++;
                    }
                    else
                    {
                        inSingleQuote = false;
                    }
                }
            }
            else if (inDoubleQuote)
            {
                if (current == '\\' && index + 1 < text.Length)
                {
                    index++;
                }
                else if (current == '"')
                {
                    inDoubleQuote = false;
                }
            }
            else if (current == '\'')
            {
                inSingleQuote = true;
            }
            else if (current == '"')
            {
                inDoubleQuote = true;
            }
            else if (current == '#' && (index == 0 || char.IsWhiteSpace(text[index - 1])))
            {
                return text[..index];
            }
        }

        return text;
    }

    private static bool IsTruthyYamlBoolean(string rawValue)
    {
        if (rawValue.Length == 0)
        {
            return false;
        }

        return TruthyYamlBooleans.Contains(UnwrapYamlQuotes(rawValue));
    }

    private static bool IsExplicitUnquotedFalse(string rawValue, bool isBlockScalar)
        => !isBlockScalar && string.Equals(rawValue, "false", StringComparison.OrdinalIgnoreCase);

    private static string UnwrapYamlQuotes(string value)
    {
        if (value.Length >= 2)
        {
            if (value[0] == '\'' && value[^1] == '\'')
            {
                return value[1..^1].Replace("''", "'", StringComparison.Ordinal);
            }

            if (value[0] == '"' && value[^1] == '"')
            {
                return value[1..^1];
            }
        }

        return value;
    }

    private static int CountLeadingIndent(string line)
    {
        int count = 0;
        while (count < line.Length && (line[count] == ' ' || line[count] == '\t'))
        {
            count++;
        }

        return count;
    }

    [GeneratedRegex(@"^[ \t]*(?:-[ \t]+)?(?<key>continue-on-error|'continue-on-error'|""continue-on-error"")[ \t]*:(?<value>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex ContinueOnErrorLineRegex();

    [GeneratedRegex(@"^[ \t]*(?:-[ \t]+)?(?<key>[A-Za-z0-9_.-]+|'[^']+'|""[^""]+"")[ \t]*:(?<value>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex MappingLineRegex();

    [GeneratedRegex(@"^[|>](?:[+-][1-9]?|[1-9][+-]?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex BlockScalarHeaderRegex();
}
