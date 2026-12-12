using System.Globalization;
using System.Text;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Pure-C# structural YAML parser supporting the YAML 1.2 subset used by GitHub Actions workflows,
/// including comments, block and flow mappings/sequences, single- and double-quoted strings, block
/// scalars (<c>|</c> and <c>&gt;</c> with chomping and indentation indicators), multiline plain
/// scalars, and fail-closed duplicate-key detection.
/// </summary>
internal sealed class WorkflowYamlParser
{
    private readonly string[] _lines;
    private int _lineIndex;

    private WorkflowYamlParser(string[] lines)
    {
        _lines = lines;
    }

    /// <summary>
    /// Parses a YAML document into a structural <see cref="WorkflowYamlNode"/> tree.
    /// </summary>
    /// <param name="yaml">The raw YAML text to parse.</param>
    /// <returns>The parsed root <see cref="WorkflowYamlNode"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="yaml"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the YAML syntax is malformed or contains duplicate mapping keys.</exception>
    public static WorkflowYamlNode Parse(string yaml)
    {
        ArgumentNullException.ThrowIfNull(yaml);

        string normalized = yaml;
        if (normalized.Length > 0 && normalized[0] == '\uFEFF')
        {
            normalized = normalized[1..];
        }

        normalized = normalized
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        string[] lines = normalized.Split('\n');
        WorkflowYamlParser parser = new(lines);
        return parser.ParseDocument();
    }

    private WorkflowYamlNode ParseDocument()
    {
        SkipIgnorableLines(allowDocumentStart: true);
        if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
        {
            return WorkflowYamlNode.Null();
        }

        int rootIndent = MeasureBlockIndent(_lines[_lineIndex]);
        WorkflowYamlNode root = ParseBlockNode(rootIndent);

        SkipIgnorableLines(allowDocumentStart: false);
        if (_lineIndex < _lines.Length && !IsDocumentEnd(_lines[_lineIndex]))
        {
            throw new FormatException(
                $"Unexpected trailing YAML content at line {_lineIndex + 1}: '{_lines[_lineIndex]}'.");
        }

        return root;
    }

    private WorkflowYamlNode ParseBlockNode(int expectedIndent)
    {
        string line = _lines[_lineIndex];
        string content = line[expectedIndent..];

        if (content.Length > 0 && (content[0] == '{' || content[0] == '['))
        {
            _lineIndex++;
            return ParseFlowCollectionFromFragment(content);
        }

        if (IsSequenceItemStart(content))
        {
            return ParseBlockSequence(expectedIndent);
        }

        if (TrySplitMappingLine(content, out _, out _))
        {
            return ParseBlockMapping(expectedIndent);
        }

        _lineIndex++;
        if (TryParseBlockScalarHeader(content, out bool isFolded, out char chomp, out int? explicitIndent))
        {
            return ParseBlockScalar(expectedIndent, isFolded, chomp, explicitIndent);
        }

        if (content.Length > 0 && (content[0] == '\'' || content[0] == '"'))
        {
            return ParseQuotedScalarFromFragment(content);
        }

        return ParsePlainScalarWithContinuations(expectedIndent, content);
    }

    private WorkflowYamlNode ParseBlockMapping(int mappingIndent)
    {
        Dictionary<string, WorkflowYamlNode> entries = new(StringComparer.Ordinal);
        ParseBlockMappingEntries(mappingIndent, entries);
        return WorkflowYamlNode.Mapping(entries);
    }

    private void ParseBlockMappingEntries(int mappingIndent, Dictionary<string, WorkflowYamlNode> entries)
    {
        while (_lineIndex < _lines.Length)
        {
            SkipIgnorableLines(allowDocumentStart: false);
            if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
            {
                break;
            }

            string line = _lines[_lineIndex];
            int indent = MeasureBlockIndent(line);
            if (indent < mappingIndent)
            {
                break;
            }

            if (indent > mappingIndent)
            {
                throw new FormatException(
                    $"Unexpected indentation ({indent} spaces; expected {mappingIndent}) at line {_lineIndex + 1}.");
            }

            string content = line[indent..];
            if (IsSequenceItemStart(content))
            {
                break;
            }

            if (!TrySplitMappingLine(content, out string key, out string valueFragment))
            {
                throw new FormatException(
                    $"Expected YAML mapping entry at line {_lineIndex + 1}: '{line}'.");
            }

            _lineIndex++;
            WorkflowYamlNode value = ParseMappingValue(mappingIndent, valueFragment);
            if (!entries.TryAdd(key, value))
            {
                throw new FormatException($"Duplicate YAML mapping key '{key}' near line {_lineIndex}.");
            }
        }
    }

    private WorkflowYamlNode ParseMappingValue(int mappingIndent, string valueFragment)
    {
        string trimmedStart = valueFragment.TrimStart(' ', '\t');
        if (trimmedStart.Length == 0 || trimmedStart[0] == '#')
        {
            SkipIgnorableLines(allowDocumentStart: false);
            if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
            {
                return WorkflowYamlNode.Null();
            }

            string nextLine = _lines[_lineIndex];
            int nextIndent = MeasureBlockIndent(nextLine);
            if (nextIndent > mappingIndent)
            {
                return ParseBlockNode(nextIndent);
            }

            if (nextIndent == mappingIndent && IsSequenceItemStart(nextLine[nextIndent..]))
            {
                return ParseBlockSequence(nextIndent);
            }

            return WorkflowYamlNode.Null();
        }

        if (TryParseBlockScalarHeader(trimmedStart, out bool isFolded, out char chomp, out int? explicitIndent))
        {
            return ParseBlockScalar(mappingIndent, isFolded, chomp, explicitIndent);
        }

        if (trimmedStart[0] == '{' || trimmedStart[0] == '[')
        {
            return ParseFlowCollectionFromFragment(trimmedStart);
        }

        if (trimmedStart[0] == '\'' || trimmedStart[0] == '"')
        {
            return ParseQuotedScalarFromFragment(trimmedStart);
        }

        return ParsePlainScalarWithContinuations(mappingIndent, trimmedStart);
    }

    private WorkflowYamlNode ParseBlockSequence(int sequenceIndent)
    {
        List<WorkflowYamlNode> items = [];

        while (_lineIndex < _lines.Length)
        {
            SkipIgnorableLines(allowDocumentStart: false);
            if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
            {
                break;
            }

            string line = _lines[_lineIndex];
            int indent = MeasureBlockIndent(line);
            if (indent < sequenceIndent)
            {
                break;
            }

            if (indent > sequenceIndent)
            {
                throw new FormatException(
                    $"Unexpected indentation ({indent} spaces; expected {sequenceIndent}) in YAML sequence at line {_lineIndex + 1}.");
            }

            string content = line[indent..];
            if (!IsSequenceItemStart(content))
            {
                break;
            }

            _lineIndex++;
            items.Add(ParseSequenceItemAfterDash(sequenceIndent, line, indent + 1));
        }

        return WorkflowYamlNode.Sequence(items);
    }

    private WorkflowYamlNode ParseSequenceItemAfterDash(int sequenceIndent, string line, int afterDashIndex)
    {
        int itemColumn = afterDashIndex;
        while (itemColumn < line.Length && (line[itemColumn] == ' ' || line[itemColumn] == '\t'))
        {
            itemColumn++;
        }

        if (itemColumn >= line.Length || line[itemColumn] == '#')
        {
            SkipIgnorableLines(allowDocumentStart: false);
            if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
            {
                return WorkflowYamlNode.Null();
            }

            int nextIndent = MeasureBlockIndent(_lines[_lineIndex]);
            return nextIndent > sequenceIndent
                ? ParseBlockNode(nextIndent)
                : WorkflowYamlNode.Null();
        }

        string remainder = line[itemColumn..];

        if (TryParseBlockScalarHeader(remainder, out bool isFolded, out char chomp, out int? explicitIndent))
        {
            return ParseBlockScalar(sequenceIndent, isFolded, chomp, explicitIndent);
        }

        if (IsSequenceItemStart(remainder))
        {
            List<WorkflowYamlNode> nestedItems =
            [
                ParseSequenceItemAfterDash(itemColumn, line, itemColumn + 1),
            ];
            while (_lineIndex < _lines.Length)
            {
                SkipIgnorableLines(allowDocumentStart: false);
                if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
                {
                    break;
                }

                string nextLine = _lines[_lineIndex];
                int nextIndent = MeasureBlockIndent(nextLine);
                if (nextIndent < itemColumn)
                {
                    break;
                }

                if (nextIndent > itemColumn)
                {
                    throw new FormatException(
                        $"Unexpected indentation in nested YAML sequence at line {_lineIndex + 1}.");
                }

                if (!IsSequenceItemStart(nextLine[nextIndent..]))
                {
                    break;
                }

                _lineIndex++;
                nestedItems.Add(ParseSequenceItemAfterDash(itemColumn, nextLine, nextIndent + 1));
            }

            return WorkflowYamlNode.Sequence(nestedItems);
        }

        if (remainder[0] == '{' || remainder[0] == '[')
        {
            return ParseFlowCollectionFromFragment(remainder);
        }

        if (TrySplitMappingLine(remainder, out string firstKey, out string firstValueFragment))
        {
            WorkflowYamlNode firstValue = ParseMappingValue(itemColumn, firstValueFragment);
            Dictionary<string, WorkflowYamlNode> entries = new(StringComparer.Ordinal)
            {
                [firstKey] = firstValue,
            };
            ParseBlockMappingEntries(itemColumn, entries);
            return WorkflowYamlNode.Mapping(entries);
        }

        if (remainder[0] == '\'' || remainder[0] == '"')
        {
            return ParseQuotedScalarFromFragment(remainder);
        }

        return ParsePlainScalarWithContinuations(sequenceIndent, remainder);
    }

    private WorkflowYamlNode ParsePlainScalarWithContinuations(int parentIndent, string firstFragment)
    {
        string firstLine = StripPlainInlineComment(firstFragment).TrimEnd(' ', '\t');
        List<string> parts = [firstLine];

        while (_lineIndex < _lines.Length)
        {
            int savedIndex = _lineIndex;
            int blankLines = 0;

            while (_lineIndex < _lines.Length && string.IsNullOrWhiteSpace(_lines[_lineIndex]))
            {
                blankLines++;
                _lineIndex++;
            }

            if (_lineIndex >= _lines.Length || IsDocumentEnd(_lines[_lineIndex]))
            {
                _lineIndex = savedIndex;
                break;
            }

            string candidate = _lines[_lineIndex];
            if (candidate.TrimStart(' ', '\t').StartsWith('#'))
            {
                _lineIndex = savedIndex;
                break;
            }

            int candidateIndent = MeasureBlockIndent(candidate);
            string candidateContent = candidate[candidateIndent..];

            if (candidateIndent <= parentIndent)
            {
                _lineIndex = savedIndex;
                break;
            }

            string continuation = StripPlainInlineComment(candidateContent).TrimEnd(' ', '\t');
            if (blankLines > 0)
            {
                parts.Add(new string('\n', blankLines) + continuation);
            }
            else
            {
                parts.Add(" " + continuation);
            }

            _lineIndex++;
        }

        string combined = string.Concat(parts);
        if (parts.Count == 1 && IsPlainNullLiteral(combined))
        {
            return WorkflowYamlNode.Null();
        }

        return WorkflowYamlNode.Scalar(combined, isPlainScalar: true);
    }

    private WorkflowYamlNode ParseQuotedScalarFromFragment(string firstFragment)
    {
        char quote = firstFragment[0];
        StringBuilder raw = new(firstFragment);

        while (!TryFindClosingQuote(raw.ToString(), quote, out int closingIndex))
        {
            if (_lineIndex >= _lines.Length)
            {
                throw new FormatException($"Unterminated {quote}-quoted YAML scalar.");
            }

            raw.Append('\n');
            raw.Append(_lines[_lineIndex]);
            _lineIndex++;
        }

        string fullText = raw.ToString();
        _ = TryFindClosingQuote(fullText, quote, out int endQuoteIndex);
        string afterQuote = fullText[(endQuoteIndex + 1)..];
        if (afterQuote.Length > 0)
        {
            bool hasLeadingWhitespace = afterQuote[0] == ' ' || afterQuote[0] == '\t';
            string trailing = afterQuote.TrimStart(' ', '\t');
            if (trailing.Length > 0 && (!hasLeadingWhitespace || trailing[0] != '#'))
            {
                throw new FormatException(
                    $"Unexpected trailing characters after closing YAML quote: '{trailing}'.");
            }
        }

        string inner = fullText[1..endQuoteIndex];
        string decoded = quote == '\''
            ? DecodeSingleQuoted(inner)
            : DecodeDoubleQuoted(inner);
        return WorkflowYamlNode.Scalar(decoded, isPlainScalar: false);
    }

    private WorkflowYamlNode ParseBlockScalar(int parentIndent, bool isFolded, char chomp, int? explicitIndent)
    {
        int? contentIndent = explicitIndent is int explicitOffset
            ? parentIndent + explicitOffset
            : null;

        List<(bool IsBlank, string Text)> collectedLines = [];
        List<int> leadingBlankSpaces = [];

        while (_lineIndex < _lines.Length)
        {
            string line = _lines[_lineIndex];
            int spaces = CountLeadingSpaces(line);
            bool isBlank = spaces == line.Length;

            if (contentIndent is null)
            {
                if (isBlank)
                {
                    leadingBlankSpaces.Add(spaces);
                    _lineIndex++;
                    continue;
                }

                if (spaces <= parentIndent)
                {
                    break;
                }

                contentIndent = spaces;
                foreach (int blankSpaces in leadingBlankSpaces)
                {
                    string extraSpaces = blankSpaces > contentIndent.Value
                        ? new string(' ', blankSpaces - contentIndent.Value)
                        : string.Empty;
                    collectedLines.Add((extraSpaces.Length == 0, extraSpaces));
                }

                leadingBlankSpaces.Clear();
            }
            else
            {
                if (isBlank)
                {
                    string extraSpaces = spaces > contentIndent.Value
                        ? new string(' ', spaces - contentIndent.Value)
                        : string.Empty;
                    collectedLines.Add((extraSpaces.Length == 0, extraSpaces));
                    _lineIndex++;
                    continue;
                }

                if (spaces < contentIndent.Value)
                {
                    break;
                }
            }

            collectedLines.Add((false, line[contentIndent.Value..]));
            _lineIndex++;
        }

        if (contentIndent is null)
        {
            // Block scalar contained only blank lines (or was completely empty).
            if (chomp == '+' && leadingBlankSpaces.Count > 0)
            {
                return WorkflowYamlNode.Scalar(new string('\n', leadingBlankSpaces.Count), isPlainScalar: false);
            }

            return WorkflowYamlNode.Scalar(string.Empty, isPlainScalar: false);
        }

        int trailingBlankCount = 0;
        while (collectedLines.Count > 0 && collectedLines[^1].IsBlank)
        {
            collectedLines.RemoveAt(collectedLines.Count - 1);
            trailingBlankCount++;
        }

        if (collectedLines.Count == 0)
        {
            string emptyResult = chomp == '+' && trailingBlankCount > 0
                ? new string('\n', trailingBlankCount)
                : string.Empty;
            return WorkflowYamlNode.Scalar(emptyResult, isPlainScalar: false);
        }

        StringBuilder builder = new();
        if (!isFolded)
        {
            for (int index = 0; index < collectedLines.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append('\n');
                }

                builder.Append(collectedLines[index].Text);
            }
        }
        else
        {
            bool previousWasMoreIndented = false;
            int pendingBlankLines = 0;

            for (int index = 0; index < collectedLines.Count; index++)
            {
                (bool isBlank, string text) = collectedLines[index];
                if (isBlank)
                {
                    pendingBlankLines++;
                    continue;
                }

                bool isMoreIndented = text.Length > 0 && (text[0] == ' ' || text[0] == '\t');
                if (builder.Length > 0)
                {
                    if (pendingBlankLines > 0)
                    {
                        if (previousWasMoreIndented || isMoreIndented)
                        {
                            builder.Append('\n', pendingBlankLines + 1);
                        }
                        else
                        {
                            builder.Append('\n', pendingBlankLines);
                        }
                    }
                    else if (previousWasMoreIndented || isMoreIndented)
                    {
                        builder.Append('\n');
                    }
                    else
                    {
                        builder.Append(' ');
                    }
                }
                else if (pendingBlankLines > 0)
                {
                    builder.Append('\n', pendingBlankLines);
                }

                builder.Append(text);
                previousWasMoreIndented = isMoreIndented;
                pendingBlankLines = 0;
            }
        }

        if (chomp == '-')
        {
            // Strip: no trailing newline.
        }
        else if (chomp == '+')
        {
            builder.Append('\n', trailingBlankCount + 1);
        }
        else
        {
            // Clip (default): single trailing newline.
            builder.Append('\n');
        }

        return WorkflowYamlNode.Scalar(builder.ToString(), isPlainScalar: false);
    }

    private WorkflowYamlNode ParseFlowCollectionFromFragment(string firstFragment)
    {
        string balancedFlow = ReadBalancedFlowText(firstFragment);
        int position = 0;
        WorkflowYamlNode node = ParseFlowNode(balancedFlow, ref position);
        SkipFlowWhitespace(balancedFlow, ref position);
        if (position < balancedFlow.Length)
        {
            throw new FormatException(
                $"Unexpected trailing content in YAML flow collection: '{balancedFlow[position..]}'.");
        }

        return node;
    }

    private string ReadBalancedFlowText(string firstFragment)
    {
        StringBuilder collected = new();
        Stack<char> expectedClosers = new();
        bool inSingle = false;
        bool inDouble = false;
        int expressionDepth = 0;
        bool inExpressionSingleQuote = false;
        string currentLine = firstFragment;

        while (true)
        {
            for (int index = 0; index < currentLine.Length; index++)
            {
                char ch = currentLine[index];
                if (inSingle)
                {
                    collected.Append(ch);
                    if (ch == '\'')
                    {
                        if (index + 1 < currentLine.Length && currentLine[index + 1] == '\'')
                        {
                            collected.Append('\'');
                            index++;
                        }
                        else
                        {
                            inSingle = false;
                        }
                    }

                    continue;
                }

                if (inDouble)
                {
                    collected.Append(ch);
                    if (ch == '\\' && index + 1 < currentLine.Length)
                    {
                        collected.Append(currentLine[index + 1]);
                        index++;
                    }
                    else if (ch == '"')
                    {
                        inDouble = false;
                    }

                    continue;
                }

                if (expressionDepth > 0)
                {
                    collected.Append(ch);
                    if (inExpressionSingleQuote)
                    {
                        if (ch == '\'')
                        {
                            if (index + 1 < currentLine.Length && currentLine[index + 1] == '\'')
                            {
                                collected.Append('\'');
                                index++;
                            }
                            else
                            {
                                inExpressionSingleQuote = false;
                            }
                        }
                    }
                    else if (ch == '\'')
                    {
                        inExpressionSingleQuote = true;
                    }
                    else if (ch == '}' && index + 1 < currentLine.Length && currentLine[index + 1] == '}')
                    {
                        collected.Append('}');
                        index++;
                        expressionDepth--;
                    }

                    continue;
                }

                if (ch == '#' && (index == 0 || currentLine[index - 1] == ' ' || currentLine[index - 1] == '\t'))
                {
                    // Comment runs to end of current line.
                    break;
                }

                if (ch == '$'
                    && index + 2 < currentLine.Length
                    && currentLine[index + 1] == '{'
                    && currentLine[index + 2] == '{')
                {
                    collected.Append("${{");
                    index += 2;
                    expressionDepth++;
                    continue;
                }

                bool canStartQuote = index == 0
                    || currentLine[index - 1] is ' ' or '\t' or '{' or '[' or ',' or ':';
                if (ch == '\'' && canStartQuote)
                {
                    inSingle = true;
                    collected.Append(ch);
                    continue;
                }

                if (ch == '"' && canStartQuote)
                {
                    inDouble = true;
                    collected.Append(ch);
                    continue;
                }

                if (ch == '{')
                {
                    expectedClosers.Push('}');
                    collected.Append(ch);
                    continue;
                }

                if (ch == '[')
                {
                    expectedClosers.Push(']');
                    collected.Append(ch);
                    continue;
                }

                if (ch == '}' || ch == ']')
                {
                    if (expectedClosers.Count == 0 || expectedClosers.Pop() != ch)
                    {
                        throw new FormatException($"Mismatched YAML flow delimiter '{ch}'.");
                    }

                    collected.Append(ch);
                    if (expectedClosers.Count == 0)
                    {
                        string afterClose = currentLine[(index + 1)..];
                        if (afterClose.Length > 0)
                        {
                            bool hasLeadingWhitespace = afterClose[0] == ' ' || afterClose[0] == '\t';
                            string trailing = afterClose.TrimStart(' ', '\t');
                            if (trailing.Length > 0 && (!hasLeadingWhitespace || trailing[0] != '#'))
                            {
                                throw new FormatException(
                                    $"Unexpected trailing content after YAML flow collection: '{trailing}'.");
                            }
                        }

                        return collected.ToString();
                    }

                    continue;
                }

                collected.Append(ch);
            }

            if (_lineIndex >= _lines.Length)
            {
                throw new FormatException("Unterminated YAML flow collection.");
            }

            collected.Append('\n');
            currentLine = _lines[_lineIndex];
            _lineIndex++;
        }
    }

    private static WorkflowYamlNode ParseFlowNode(string text, ref int position)
    {
        SkipFlowWhitespace(text, ref position);
        if (position >= text.Length)
        {
            return WorkflowYamlNode.Null();
        }

        char current = text[position];
        if (current == '{')
        {
            return ParseFlowMapping(text, ref position);
        }

        if (current == '[')
        {
            return ParseFlowSequence(text, ref position);
        }

        if (current == '\'')
        {
            return WorkflowYamlNode.Scalar(ParseFlowSingleQuoted(text, ref position), isPlainScalar: false);
        }

        if (current == '"')
        {
            return WorkflowYamlNode.Scalar(ParseFlowDoubleQuoted(text, ref position), isPlainScalar: false);
        }

        string plain = ParseFlowPlainScalar(text, ref position, stopAtColon: false);
        return IsPlainNullLiteral(plain)
            ? WorkflowYamlNode.Null()
            : WorkflowYamlNode.Scalar(plain, isPlainScalar: true);
    }

    private static WorkflowYamlNode ParseFlowMapping(string text, ref int position)
    {
        position++; // consume '{'
        Dictionary<string, WorkflowYamlNode> entries = new(StringComparer.Ordinal);

        while (true)
        {
            SkipFlowWhitespace(text, ref position);
            if (position >= text.Length)
            {
                throw new FormatException("Unterminated YAML flow mapping.");
            }

            if (text[position] == '}')
            {
                position++;
                return WorkflowYamlNode.Mapping(entries);
            }

            string key;
            if (text[position] == '\'')
            {
                key = ParseFlowSingleQuoted(text, ref position);
            }
            else if (text[position] == '"')
            {
                key = ParseFlowDoubleQuoted(text, ref position);
            }
            else
            {
                key = ParseFlowPlainScalar(text, ref position, stopAtColon: true);
                if (key.Length == 0)
                {
                    throw new FormatException("Empty key in YAML flow mapping.");
                }
            }

            SkipFlowWhitespace(text, ref position);
            WorkflowYamlNode value;
            if (position < text.Length && text[position] == ':')
            {
                position++; // consume ':'
                SkipFlowWhitespace(text, ref position);
                if (position < text.Length && (text[position] == ',' || text[position] == '}'))
                {
                    value = WorkflowYamlNode.Null();
                }
                else
                {
                    value = ParseFlowNode(text, ref position);
                }
            }
            else if (position < text.Length && (text[position] == ',' || text[position] == '}'))
            {
                value = WorkflowYamlNode.Null();
            }
            else
            {
                throw new FormatException($"Expected ':' after key '{key}' in YAML flow mapping.");
            }

            if (!entries.TryAdd(key, value))
            {
                throw new FormatException($"Duplicate YAML flow mapping key '{key}'.");
            }

            SkipFlowWhitespace(text, ref position);
            if (position < text.Length && text[position] == ',')
            {
                position++;
                continue;
            }

            if (position < text.Length && text[position] == '}')
            {
                position++;
                return WorkflowYamlNode.Mapping(entries);
            }

            throw new FormatException("Expected ',' or '}' in YAML flow mapping.");
        }
    }

    private static WorkflowYamlNode ParseFlowSequence(string text, ref int position)
    {
        position++; // consume '['
        List<WorkflowYamlNode> items = [];

        while (true)
        {
            SkipFlowWhitespace(text, ref position);
            if (position >= text.Length)
            {
                throw new FormatException("Unterminated YAML flow sequence.");
            }

            if (text[position] == ']')
            {
                position++;
                return WorkflowYamlNode.Sequence(items);
            }

            items.Add(ParseFlowNode(text, ref position));
            SkipFlowWhitespace(text, ref position);

            if (position < text.Length && text[position] == ',')
            {
                position++;
                continue;
            }

            if (position < text.Length && text[position] == ']')
            {
                position++;
                return WorkflowYamlNode.Sequence(items);
            }

            throw new FormatException("Expected ',' or ']' in YAML flow sequence.");
        }
    }

    private static string ParseFlowSingleQuoted(string text, ref int position)
    {
        position++; // consume opening '\''
        int start = position;
        while (position < text.Length)
        {
            if (text[position] == '\'')
            {
                if (position + 1 < text.Length && text[position + 1] == '\'')
                {
                    position += 2;
                    continue;
                }

                string inner = text[start..position];
                position++; // consume closing '\''
                return DecodeSingleQuoted(inner);
            }

            position++;
        }

        throw new FormatException("Unterminated single-quoted scalar in YAML flow collection.");
    }

    private static string ParseFlowDoubleQuoted(string text, ref int position)
    {
        position++; // consume opening '"'
        int start = position;
        while (position < text.Length)
        {
            if (text[position] == '\\' && position + 1 < text.Length)
            {
                position += 2;
                continue;
            }

            if (text[position] == '"')
            {
                string inner = text[start..position];
                position++; // consume closing '"'
                return DecodeDoubleQuoted(inner);
            }

            position++;
        }

        throw new FormatException("Unterminated double-quoted scalar in YAML flow collection.");
    }

    private static string ParseFlowPlainScalar(string text, ref int position, bool stopAtColon)
    {
        int start = position;
        int expressionDepth = 0;
        bool inExpressionSingleQuote = false;

        while (position < text.Length)
        {
            char ch = text[position];
            if (expressionDepth > 0)
            {
                if (inExpressionSingleQuote)
                {
                    if (ch == '\'')
                    {
                        if (position + 1 < text.Length && text[position + 1] == '\'')
                        {
                            position += 2;
                            continue;
                        }

                        inExpressionSingleQuote = false;
                    }
                }
                else if (ch == '\'')
                {
                    inExpressionSingleQuote = true;
                }
                else if (ch == '}' && position + 1 < text.Length && text[position + 1] == '}')
                {
                    position += 2;
                    expressionDepth--;
                    continue;
                }

                position++;
                continue;
            }

            if (ch == '$'
                && position + 2 < text.Length
                && text[position + 1] == '{'
                && text[position + 2] == '{')
            {
                position += 3;
                expressionDepth++;
                continue;
            }

            if (ch == ',' || ch == '}' || ch == ']')
            {
                break;
            }

            if (stopAtColon && ch == ':')
            {
                if (position + 1 >= text.Length)
                {
                    break;
                }

                char next = text[position + 1];
                if (next is ' ' or '\t' or '\n' or ',' or '}' or ']' or '{' or '[')
                {
                    break;
                }
            }

            position++;
        }

        string raw = text[start..position].Trim();
        return FoldMultilineScalarWhitespace(raw);
    }

    private static void SkipFlowWhitespace(string text, ref int position)
    {
        while (position < text.Length && (text[position] == ' ' || text[position] == '\t' || text[position] == '\n'))
        {
            position++;
        }
    }

    private void SkipIgnorableLines(bool allowDocumentStart)
    {
        while (_lineIndex < _lines.Length)
        {
            string line = _lines[_lineIndex];
            if (string.IsNullOrWhiteSpace(line))
            {
                _lineIndex++;
                continue;
            }

            string trimmedStart = line.TrimStart(' ', '\t');
            if (trimmedStart.StartsWith('#'))
            {
                _lineIndex++;
                continue;
            }

            if (allowDocumentStart && IsDocumentStart(line))
            {
                _lineIndex++;
                continue;
            }

            break;
        }
    }

    private static bool IsDocumentStart(string line)
    {
        if (!line.StartsWith("---", StringComparison.Ordinal))
        {
            return false;
        }

        string remainder = line[3..].TrimStart(' ', '\t');
        return remainder.Length == 0 || remainder[0] == '#';
    }

    private static bool IsDocumentEnd(string line)
    {
        if (!line.StartsWith("...", StringComparison.Ordinal))
        {
            return false;
        }

        string remainder = line[3..].TrimStart(' ', '\t');
        return remainder.Length == 0 || remainder[0] == '#';
    }

    private static int MeasureBlockIndent(string line)
    {
        int count = 0;
        while (count < line.Length && line[count] == ' ')
        {
            count++;
        }

        if (count < line.Length && line[count] == '\t')
        {
            throw new FormatException("Tabs are not permitted for YAML block indentation.");
        }

        return count;
    }

    private static int CountLeadingSpaces(string line)
    {
        int count = 0;
        while (count < line.Length && line[count] == ' ')
        {
            count++;
        }

        return count;
    }

    private static bool IsSequenceItemStart(string content)
        => content.Length > 0
            && content[0] == '-'
            && (content.Length == 1 || content[1] == ' ' || content[1] == '\t');

    private static bool TrySplitMappingLine(string content, out string key, out string valueFragment)
    {
        key = string.Empty;
        valueFragment = string.Empty;

        if (content.Length == 0 || content[0] == '#' || content[0] == '{' || content[0] == '[')
        {
            return false;
        }

        if (content[0] == '\'' || content[0] == '"')
        {
            char quote = content[0];
            if (!TryFindClosingQuote(content, quote, out int closingIndex))
            {
                return false;
            }

            int colonIndex = closingIndex + 1;
            while (colonIndex < content.Length && (content[colonIndex] == ' ' || content[colonIndex] == '\t'))
            {
                colonIndex++;
            }

            if (colonIndex >= content.Length || content[colonIndex] != ':')
            {
                return false;
            }

            string inner = content[1..closingIndex];
            key = quote == '\'' ? DecodeSingleQuoted(inner) : DecodeDoubleQuoted(inner);
            valueFragment = content[(colonIndex + 1)..];
            return true;
        }

        if (IsSequenceItemStart(content))
        {
            return false;
        }

        for (int index = 0; index < content.Length; index++)
        {
            char ch = content[index];
            if (ch == '#' && index > 0 && (content[index - 1] == ' ' || content[index - 1] == '\t'))
            {
                return false;
            }

            if (ch == ':')
            {
                bool validSeparator = index + 1 == content.Length
                    || content[index + 1] == ' '
                    || content[index + 1] == '\t';
                if (validSeparator)
                {
                    string candidateKey = content[..index].TrimEnd(' ', '\t');
                    if (candidateKey.Length == 0)
                    {
                        return false;
                    }

                    key = candidateKey;
                    valueFragment = content[(index + 1)..];
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryParseBlockScalarHeader(
        string fragment,
        out bool isFolded,
        out char chomp,
        out int? explicitIndent)
    {
        isFolded = false;
        chomp = '\0';
        explicitIndent = null;

        if (fragment.Length == 0 || (fragment[0] != '|' && fragment[0] != '>'))
        {
            return false;
        }

        string header = StripPlainInlineComment(fragment).TrimEnd(' ', '\t');
        if (header.Length == 0 || header.Length > 3)
        {
            return false;
        }

        bool folded = header[0] == '>';
        char parsedChomp = '\0';
        int? parsedIndent = null;

        for (int index = 1; index < header.Length; index++)
        {
            char ch = header[index];
            if ((ch == '+' || ch == '-') && parsedChomp == '\0')
            {
                parsedChomp = ch;
            }
            else if (ch >= '1' && ch <= '9' && parsedIndent is null)
            {
                parsedIndent = ch - '0';
            }
            else
            {
                return false;
            }
        }

        isFolded = folded;
        chomp = parsedChomp;
        explicitIndent = parsedIndent;
        return true;
    }

    private static string StripPlainInlineComment(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] == '#' && (index == 0 || text[index - 1] == ' ' || text[index - 1] == '\t'))
            {
                return text[..index];
            }
        }

        return text;
    }

    private static bool TryFindClosingQuote(string text, char quote, out int closingIndex)
    {
        closingIndex = -1;
        if (text.Length < 2 || text[0] != quote)
        {
            return false;
        }

        if (quote == '\'')
        {
            for (int index = 1; index < text.Length; index++)
            {
                if (text[index] == '\'')
                {
                    if (index + 1 < text.Length && text[index + 1] == '\'')
                    {
                        index++;
                        continue;
                    }

                    closingIndex = index;
                    return true;
                }
            }

            return false;
        }

        for (int index = 1; index < text.Length; index++)
        {
            if (text[index] == '\\' && index + 1 < text.Length)
            {
                index++;
                continue;
            }

            if (text[index] == '"')
            {
                closingIndex = index;
                return true;
            }
        }

        return false;
    }

    private static string DecodeSingleQuoted(string inner)
    {
        string folded = FoldMultilineScalarWhitespace(inner);
        return folded.Replace("''", "'", StringComparison.Ordinal);
    }

    private static string DecodeDoubleQuoted(string inner)
    {
        StringBuilder builder = new(inner.Length);
        for (int index = 0; index < inner.Length; index++)
        {
            char ch = inner[index];
            if (ch == '\n')
            {
                // Fold YAML multiline double-quoted line breaks.
                while (builder.Length > 0 && (builder[^1] == ' ' || builder[^1] == '\t'))
                {
                    builder.Length--;
                }

                int newlineCount = 0;
                while (index < inner.Length && (inner[index] == '\n' || inner[index] == ' ' || inner[index] == '\t'))
                {
                    if (inner[index] == '\n')
                    {
                        newlineCount++;
                    }

                    index++;
                }

                index--;
                if (newlineCount == 1)
                {
                    builder.Append(' ');
                }
                else
                {
                    builder.Append('\n', newlineCount - 1);
                }

                continue;
            }

            if (ch != '\\' || index + 1 >= inner.Length)
            {
                builder.Append(ch);
                continue;
            }

            char escaped = inner[++index];
            switch (escaped)
            {
                case '\n':
                    // Escaped newline swallows leading indentation on the following line.
                    while (index + 1 < inner.Length && (inner[index + 1] == ' ' || inner[index + 1] == '\t'))
                    {
                        index++;
                    }

                    break;
                case '"':
                    builder.Append('"');
                    break;
                case '\\':
                    builder.Append('\\');
                    break;
                case '/':
                    builder.Append('/');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case '0':
                    builder.Append('\0');
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'a':
                    builder.Append('\a');
                    break;
                case 'v':
                    builder.Append('\v');
                    break;
                case 'e':
                    builder.Append('\x1B');
                    break;
                case ' ':
                    builder.Append(' ');
                    break;
                case 'x' when index + 2 < inner.Length:
                    builder.Append((char)int.Parse(inner.AsSpan(index + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    index += 2;
                    break;
                case 'u' when index + 4 < inner.Length:
                    builder.Append((char)int.Parse(inner.AsSpan(index + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    index += 4;
                    break;
                case 'U' when index + 8 < inner.Length:
                    int codePoint = int.Parse(inner.AsSpan(index + 1, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    builder.Append(char.ConvertFromUtf32(codePoint));
                    index += 8;
                    break;
                default:
                    throw new FormatException($"Unsupported YAML double-quoted escape sequence '\\{escaped}'.");
            }
        }

        return builder.ToString();
    }

    private static string FoldMultilineScalarWhitespace(string value)
    {
        if (!value.Contains('\n', StringComparison.Ordinal))
        {
            return value;
        }

        StringBuilder builder = new(value.Length);
        for (int index = 0; index < value.Length; index++)
        {
            if (value[index] != '\n')
            {
                builder.Append(value[index]);
                continue;
            }

            while (builder.Length > 0 && (builder[^1] == ' ' || builder[^1] == '\t'))
            {
                builder.Length--;
            }

            int newlineCount = 0;
            while (index < value.Length && (value[index] == '\n' || value[index] == ' ' || value[index] == '\t'))
            {
                if (value[index] == '\n')
                {
                    newlineCount++;
                }

                index++;
            }

            index--;
            if (newlineCount == 1)
            {
                builder.Append(' ');
            }
            else
            {
                builder.Append('\n', newlineCount - 1);
            }
        }

        return builder.ToString();
    }

    private static bool IsPlainNullLiteral(string value)
        => value is "~" or "null" or "Null" or "NULL";
}
