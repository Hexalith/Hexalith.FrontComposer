using System.Text;

namespace Hexalith.FrontComposer.Cli;

/// <summary>
/// Renders bounded informational unified diffs between two text snapshots.
/// </summary>
internal static class UnifiedDiff
{
    private const int ContextLines = 3;

    /// <summary>
    /// Default upper bound on Myers edit distance before falling back to a single middle change block.
    /// </summary>
    internal const int DefaultMaxEditDistance = 4_096;

    /// <summary>
    /// Creates an informational unified diff between <paramref name="original"/> and <paramref name="updated"/>.
    /// </summary>
    /// <param name="relativePath">The relative path used in diff headers.</param>
    /// <param name="original">The original text content.</param>
    /// <param name="updated">The updated text content.</param>
    /// <returns>A formatted unified diff string.</returns>
    public static string Create(string relativePath, string original, string updated)
        => Create(relativePath, original, updated, DefaultMaxEditDistance);

    /// <summary>
    /// Creates an informational unified diff with an explicit Myers edit-distance budget.
    /// </summary>
    /// <param name="relativePath">The relative path used in diff headers.</param>
    /// <param name="original">The original text content.</param>
    /// <param name="updated">The updated text content.</param>
    /// <param name="maxEditDistance">Maximum edit distance solved optimally before falling back.</param>
    /// <returns>A formatted unified diff string.</returns>
    internal static string Create(string relativePath, string original, string updated, int maxEditDistance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxEditDistance);

        List<string> oldLines = SplitLines(original);
        List<string> newLines = SplitLines(updated);
        string label = OutputSanitizer.SanitizeDiffHeader(relativePath);
        StringBuilder builder = new();
        _ = builder.Append("--- a/").Append(label).Append('\n');
        _ = builder.Append("+++ b/").Append(label).Append('\n');

        // Each hunk has its own @@ -L1,N1 +L2,N2 @@ header.
        List<(int OldStart, int OldCount, int NewStart, int NewCount, List<(char Prefix, string Line)> Lines)> hunks =
            ComputeHunks(oldLines, newLines, ContextLines, maxEditDistance);
        if (hunks.Count == 0)
        {
            return builder.ToString();
        }

        foreach ((int OldStart, int OldCount, int NewStart, int NewCount, List<(char Prefix, string Line)> Lines) in hunks)
        {
            // Unified-diff convention: emit `0` only when the file is genuinely empty at that side
            // (count==0 AND start==0 — no preceding content). Otherwise emit a 1-based line number.
            int oldHeaderLine = OldCount == 0 && OldStart == 0 ? 0 : OldStart + 1;
            int newHeaderLine = NewCount == 0 && NewStart == 0 ? 0 : NewStart + 1;
            _ = builder.Append("@@ -")
                .Append(oldHeaderLine)
                .Append(',').Append(OldCount)
                .Append(" +")
                .Append(newHeaderLine)
                .Append(',').Append(NewCount)
                .Append(" @@\n");
            foreach ((char prefix, string line) in Lines)
            {
                bool hasNewline = line.EndsWith('\n');
                string content = hasNewline ? line[..^1] : line;

                // AC27: sanitize source text while preserving the hunk's line structure.
                _ = builder.Append(prefix).Append(OutputSanitizer.SanitizeMultiLine(content, 1_000)).Append('\n');
                if (!hasNewline)
                {
                    _ = builder.Append("\\ No newline at end of file\n");
                }
            }
        }

        return builder.ToString();
    }

    private static List<(int OldStart, int OldCount, int NewStart, int NewCount, List<(char, string)> Lines)> ComputeHunks(
        List<string> oldLines,
        List<string> newLines,
        int context,
        int maxEditDistance)
    {
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops = DiffOps(oldLines, newLines, maxEditDistance);
        List<(int OldStart, int OldCount, int NewStart, int NewCount, List<(char, string)> Lines)> hunks = [];
        int nextChange = 0;
        while (nextChange < ops.Count && ops[nextChange].Op == '=')
        {
            nextChange++;
        }

        while (nextChange < ops.Count)
        {
            int hunkStart = Math.Max(0, nextChange - context);
            int changeEnd;
            do
            {
                changeEnd = nextChange;
                while (changeEnd < ops.Count && ops[changeEnd].Op != '=')
                {
                    changeEnd++;
                }

                nextChange = changeEnd;
                while (nextChange < ops.Count && ops[nextChange].Op == '=')
                {
                    nextChange++;
                }
            }
            while (nextChange < ops.Count && nextChange - changeEnd <= context * 2);

            // Keep up to the configured context past the last change, including at EOF.
            int hunkEnd = Math.Min(nextChange, changeEnd + context);

            int oldStart = -1;
            int newStart = -1;
            int oldCount = 0;
            int newCount = 0;
            List<(char, string)> lines = [];
            for (int k = hunkStart; k < hunkEnd; k++)
            {
                (char op, int oldIdx, int newIdx, string line) = ops[k];
                if (oldStart < 0 && oldIdx >= 0)
                {
                    oldStart = oldIdx;
                }

                if (newStart < 0 && newIdx >= 0)
                {
                    newStart = newIdx;
                }

                switch (op)
                {
                    case '=':
                        lines.Add((' ', line));
                        oldCount++;
                        newCount++;
                        break;
                    case '-':
                        lines.Add(('-', line));
                        oldCount++;
                        break;
                    case '+':
                        lines.Add(('+', line));
                        newCount++;
                        break;
                }
            }

            if (oldStart < 0)
            {
                oldStart = 0;
            }

            if (newStart < 0)
            {
                newStart = 0;
            }

            hunks.Add((oldStart, oldCount, newStart, newCount, lines));
        }

        return hunks;
    }

    private static List<(char Op, int OldIdx, int NewIdx, string Line)> DiffOps(
        List<string> oldLines,
        List<string> newLines,
        int maxEditDistance)
    {
        // Linear-space Myers divide-and-conquer (O((N+M)D) time, O(D) scratch space) with
        // common-prefix/suffix trimming and an edit-distance budget cap to prevent pathological blowup.
        int oldLen = oldLines.Count;
        int newLen = newLines.Count;
        int prefix = CountCommonPrefix(oldLines, 0, oldLen, newLines, 0, newLen);
        int suffix = CountCommonSuffix(oldLines, prefix, oldLen - prefix, newLines, prefix, newLen - prefix);

        List<(char Op, int OldIdx, int NewIdx, string Line)> ops = new(Math.Max(oldLen, newLen));
        EmitEqualRange(oldLines, 0, 0, prefix, ops);

        int midOldLen = oldLen - prefix - suffix;
        int midNewLen = newLen - prefix - suffix;
        if (midOldLen == 0)
        {
            EmitInsertRange(newLines, prefix, midNewLen, ops);
        }
        else if (midNewLen == 0)
        {
            EmitDeleteRange(oldLines, prefix, midOldLen, ops);
        }
        else if (midOldLen == 1 || midNewLen == 1)
        {
            EmitSingleLineDiff(oldLines, prefix, midOldLen, newLines, prefix, midNewLen, ops);
        }
        else
        {
            int maxHalfD = (int)Math.Min(((long)midOldLen + midNewLen + 1) / 2, ((long)maxEditDistance + 1) / 2);
            if (maxHalfD <= 0)
            {
                EmitFallback(oldLines, prefix, midOldLen, newLines, prefix, midNewLen, ops);
            }
            else
            {
                int offset = maxHalfD + 1;
                int[] vf = new int[(maxHalfD * 2) + 3];
                int[] vb = new int[(maxHalfD * 2) + 3];
                DiffMiddleRange(oldLines, prefix, midOldLen, newLines, prefix, midNewLen, maxEditDistance, vf, vb, offset, ops);
            }
        }

        EmitEqualRange(oldLines, oldLen - suffix, newLen - suffix, suffix, ops);
        NormalizeChangeGroups(ops);
        return ops;
    }

    private static void DiffRange(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen,
        int maxEditDistance,
        int[] vf,
        int[] vb,
        int offset,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        int prefix = CountCommonPrefix(oldLines, oldStart, oldLen, newLines, newStart, newLen);
        EmitEqualRange(oldLines, oldStart, newStart, prefix, ops);

        int remainingOld = oldLen - prefix;
        int remainingNew = newLen - prefix;
        int suffix = CountCommonSuffix(oldLines, oldStart + prefix, remainingOld, newLines, newStart + prefix, remainingNew);

        int midOldStart = oldStart + prefix;
        int midNewStart = newStart + prefix;
        int midOldLen = remainingOld - suffix;
        int midNewLen = remainingNew - suffix;

        if (midOldLen == 0)
        {
            EmitInsertRange(newLines, midNewStart, midNewLen, ops);
        }
        else if (midNewLen == 0)
        {
            EmitDeleteRange(oldLines, midOldStart, midOldLen, ops);
        }
        else if (midOldLen == 1 || midNewLen == 1)
        {
            EmitSingleLineDiff(oldLines, midOldStart, midOldLen, newLines, midNewStart, midNewLen, ops);
        }
        else
        {
            DiffMiddleRange(oldLines, midOldStart, midOldLen, newLines, midNewStart, midNewLen, maxEditDistance, vf, vb, offset, ops);
        }

        EmitEqualRange(oldLines, oldStart + oldLen - suffix, newStart + newLen - suffix, suffix, ops);
    }

    private static void DiffMiddleRange(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen,
        int maxEditDistance,
        int[] vf,
        int[] vb,
        int offset,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        if (!TryFindMiddleSnake(
            oldLines,
            oldStart,
            oldLen,
            newLines,
            newStart,
            newLen,
            maxEditDistance,
            vf,
            vb,
            offset,
            out int leftOldLen,
            out int leftNewLen,
            out int leftMaxEditDistance,
            out bool editBeforeSnake,
            out char editOp,
            out int editOldIdx,
            out int editNewIdx,
            out int snakeOldStart,
            out int snakeNewStart,
            out int snakeLen,
            out int rightOldOffset,
            out int rightNewOffset,
            out int rightMaxEditDistance))
        {
            EmitFallback(oldLines, oldStart, oldLen, newLines, newStart, newLen, ops);
            return;
        }

        if (leftOldLen > 0 || leftNewLen > 0)
        {
            DiffRange(oldLines, oldStart, leftOldLen, newLines, newStart, leftNewLen, leftMaxEditDistance, vf, vb, offset, ops);
        }

        if (editBeforeSnake)
        {
            EmitSingleEdit(oldLines, newLines, editOp, editOldIdx, editNewIdx, ops);
            EmitEqualRange(oldLines, snakeOldStart, snakeNewStart, snakeLen, ops);
        }
        else
        {
            EmitEqualRange(oldLines, snakeOldStart, snakeNewStart, snakeLen, ops);
            EmitSingleEdit(oldLines, newLines, editOp, editOldIdx, editNewIdx, ops);
        }

        int rightOldLen = oldLen - rightOldOffset;
        int rightNewLen = newLen - rightNewOffset;
        if (rightOldLen > 0 || rightNewLen > 0)
        {
            DiffRange(
                oldLines,
                oldStart + rightOldOffset,
                rightOldLen,
                newLines,
                newStart + rightNewOffset,
                rightNewLen,
                rightMaxEditDistance,
                vf,
                vb,
                offset,
                ops);
        }
    }

    private static bool TryFindMiddleSnake(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen,
        int maxEditDistance,
        int[] vf,
        int[] vb,
        int offset,
        out int leftOldLen,
        out int leftNewLen,
        out int leftMaxEditDistance,
        out bool editBeforeSnake,
        out char editOp,
        out int editOldIdx,
        out int editNewIdx,
        out int snakeOldStart,
        out int snakeNewStart,
        out int snakeLen,
        out int rightOldOffset,
        out int rightNewOffset,
        out int rightMaxEditDistance)
    {
        leftOldLen = 0;
        leftNewLen = 0;
        leftMaxEditDistance = 0;
        editBeforeSnake = false;
        editOp = '\0';
        editOldIdx = -1;
        editNewIdx = -1;
        snakeOldStart = 0;
        snakeNewStart = 0;
        snakeLen = 0;
        rightOldOffset = 0;
        rightNewOffset = 0;
        rightMaxEditDistance = 0;

        int delta = oldLen - newLen;
        bool odd = (delta & 1) != 0;
        int limitD = (int)Math.Min(
            ((long)oldLen + newLen + 1) / 2,
            odd ? ((long)maxEditDistance + 1) / 2 : maxEditDistance / 2);

        if (limitD < 1)
        {
            return false;
        }

        // Prefix and suffix have already been trimmed, so both d = 0 snakes have length 0.
        vf[offset] = 0;
        vb[offset] = 0;

        for (int d = 1; d <= limitD; d++)
        {
            int kMin = -d;
            if (kMin < -newLen)
            {
                kMin = -newLen + (((-newLen) ^ d) & 1);
            }

            int kMax = d;
            if (kMax > oldLen)
            {
                kMax = oldLen - ((oldLen ^ d) & 1);
            }

            // Forward pass: diagonals k = x - y in [kMin, kMax].
            for (int k = kMin; k <= kMax; k += 2)
            {
                bool canDown = k + 1 <= d - 1
                    && k + 1 <= oldLen
                    && vf[offset + k + 1] >= 0
                    && vf[offset + k + 1] - k <= newLen;
                bool canRight = k - 1 >= -(d - 1)
                    && k - 1 >= -newLen
                    && vf[offset + k - 1] >= 0
                    && vf[offset + k - 1] + 1 <= oldLen;

                if (!canDown && !canRight)
                {
                    vf[offset + k] = -1;
                    continue;
                }

                bool chooseDown = canDown && (!canRight || vf[offset + k + 1] >= vf[offset + k - 1] + 1);
                int xPrev;
                int yPrev;
                int x0;
                int y0;
                if (chooseDown)
                {
                    xPrev = vf[offset + k + 1];
                    yPrev = xPrev - (k + 1);
                    x0 = xPrev;
                    y0 = yPrev + 1;
                }
                else
                {
                    xPrev = vf[offset + k - 1];
                    yPrev = xPrev - (k - 1);
                    x0 = xPrev + 1;
                    y0 = yPrev;
                }

                int x = x0;
                int y = y0;
                while (x < oldLen
                    && y < newLen
                    && string.Equals(oldLines[oldStart + x], newLines[newStart + y], StringComparison.Ordinal))
                {
                    x++;
                    y++;
                }

                vf[offset + k] = x;

                if (odd)
                {
                    int c = delta - k;
                    if (c >= -(d - 1) && c <= d - 1)
                    {
                        int u = vb[offset + c];
                        if (u >= 0 && x + u >= oldLen)
                        {
                            leftOldLen = xPrev;
                            leftNewLen = yPrev;
                            leftMaxEditDistance = d - 1;
                            editBeforeSnake = true;
                            if (chooseDown)
                            {
                                editOp = '+';
                                editOldIdx = -1;
                                editNewIdx = newStart + yPrev;
                            }
                            else
                            {
                                editOp = '-';
                                editOldIdx = oldStart + xPrev;
                                editNewIdx = -1;
                            }

                            snakeOldStart = oldStart + x0;
                            snakeNewStart = newStart + y0;
                            snakeLen = x - x0;
                            rightOldOffset = x;
                            rightNewOffset = y;
                            rightMaxEditDistance = d - 1;
                            return true;
                        }
                    }
                }
            }

            // Backward pass: diagonals c = u - v = delta - k in [kMin, kMax].
            for (int c = kMin; c <= kMax; c += 2)
            {
                bool canUp = c + 1 <= d - 1
                    && c + 1 <= oldLen
                    && vb[offset + c + 1] >= 0
                    && vb[offset + c + 1] - c <= newLen;
                bool canLeft = c - 1 >= -(d - 1)
                    && c - 1 >= -newLen
                    && vb[offset + c - 1] >= 0
                    && vb[offset + c - 1] + 1 <= oldLen;

                if (!canUp && !canLeft)
                {
                    vb[offset + c] = -1;
                    continue;
                }

                bool chooseUp = canUp && (!canLeft || vb[offset + c + 1] >= vb[offset + c - 1] + 1);
                int uPrev;
                int vPrev;
                int u0;
                int v0;
                if (chooseUp)
                {
                    uPrev = vb[offset + c + 1];
                    vPrev = uPrev - (c + 1);
                    u0 = uPrev;
                    v0 = vPrev + 1;
                }
                else
                {
                    uPrev = vb[offset + c - 1];
                    vPrev = uPrev - (c - 1);
                    u0 = uPrev + 1;
                    v0 = vPrev;
                }

                int u = u0;
                int v = v0;
                while (u < oldLen
                    && v < newLen
                    && string.Equals(
                        oldLines[oldStart + oldLen - 1 - u],
                        newLines[newStart + newLen - 1 - v],
                        StringComparison.Ordinal))
                {
                    u++;
                    v++;
                }

                vb[offset + c] = u;

                if (!odd)
                {
                    int k = delta - c;
                    if (k >= -d && k <= d)
                    {
                        int x = vf[offset + k];
                        if (x >= 0 && x + u >= oldLen)
                        {
                            leftOldLen = oldLen - u;
                            leftNewLen = newLen - v;
                            leftMaxEditDistance = d;
                            editBeforeSnake = false;
                            snakeOldStart = oldStart + oldLen - u;
                            snakeNewStart = newStart + newLen - v;
                            snakeLen = u - u0;
                            if (chooseUp)
                            {
                                editOp = '+';
                                editOldIdx = -1;
                                editNewIdx = newStart + newLen - v0;
                            }
                            else
                            {
                                editOp = '-';
                                editOldIdx = oldStart + oldLen - u0;
                                editNewIdx = -1;
                            }

                            rightOldOffset = oldLen - uPrev;
                            rightNewOffset = newLen - vPrev;
                            rightMaxEditDistance = d - 1;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private static int CountCommonPrefix(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen)
    {
        int limit = Math.Min(oldLen, newLen);
        int count = 0;
        while (count < limit
            && string.Equals(oldLines[oldStart + count], newLines[newStart + count], StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static int CountCommonSuffix(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen)
    {
        int limit = Math.Min(oldLen, newLen);
        int count = 0;
        while (count < limit
            && string.Equals(
                oldLines[oldStart + oldLen - 1 - count],
                newLines[newStart + newLen - 1 - count],
                StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static void EmitSingleLineDiff(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        if (oldLen == 1)
        {
            string target = oldLines[oldStart];
            for (int j = 1; j < newLen - 1; j++)
            {
                if (string.Equals(target, newLines[newStart + j], StringComparison.Ordinal))
                {
                    EmitInsertRange(newLines, newStart, j, ops);
                    ops.Add(('=', oldStart, newStart + j, target));
                    EmitInsertRange(newLines, newStart + j + 1, newLen - j - 1, ops);
                    return;
                }
            }

            ops.Add(('-', oldStart, -1, target));
            EmitInsertRange(newLines, newStart, newLen, ops);
            return;
        }

        string singleNew = newLines[newStart];
        for (int i = 1; i < oldLen - 1; i++)
        {
            if (string.Equals(oldLines[oldStart + i], singleNew, StringComparison.Ordinal))
            {
                EmitDeleteRange(oldLines, oldStart, i, ops);
                ops.Add(('=', oldStart + i, newStart, singleNew));
                EmitDeleteRange(oldLines, oldStart + i + 1, oldLen - i - 1, ops);
                return;
            }
        }

        EmitDeleteRange(oldLines, oldStart, oldLen, ops);
        ops.Add(('+', -1, newStart, singleNew));
    }

    private static void EmitFallback(
        List<string> oldLines,
        int oldStart,
        int oldLen,
        List<string> newLines,
        int newStart,
        int newLen,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        EmitDeleteRange(oldLines, oldStart, oldLen, ops);
        EmitInsertRange(newLines, newStart, newLen, ops);
    }

    private static void EmitEqualRange(
        List<string> oldLines,
        int oldStart,
        int newStart,
        int count,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        for (int i = 0; i < count; i++)
        {
            ops.Add(('=', oldStart + i, newStart + i, oldLines[oldStart + i]));
        }
    }

    private static void EmitDeleteRange(
        List<string> oldLines,
        int oldStart,
        int count,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        for (int i = 0; i < count; i++)
        {
            ops.Add(('-', oldStart + i, -1, oldLines[oldStart + i]));
        }
    }

    private static void EmitInsertRange(
        List<string> newLines,
        int newStart,
        int count,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        for (int i = 0; i < count; i++)
        {
            ops.Add(('+', -1, newStart + i, newLines[newStart + i]));
        }
    }

    private static void EmitSingleEdit(
        List<string> oldLines,
        List<string> newLines,
        char editOp,
        int editOldIdx,
        int editNewIdx,
        List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        if (editOp == '-')
        {
            ops.Add(('-', editOldIdx, -1, oldLines[editOldIdx]));
        }
        else
        {
            ops.Add(('+', -1, editNewIdx, newLines[editNewIdx]));
        }
    }

    private static void NormalizeChangeGroups(List<(char Op, int OldIdx, int NewIdx, string Line)> ops)
    {
        // Keep deterministic unified-diff ordering: all deletions precede insertions within each contiguous change group.
        int index = 0;
        while (index < ops.Count)
        {
            if (ops[index].Op == '=')
            {
                index++;
                continue;
            }

            int groupStart = index;
            bool seenInsert = false;
            bool needsReorder = false;
            while (index < ops.Count && ops[index].Op != '=')
            {
                if (ops[index].Op == '+')
                {
                    seenInsert = true;
                }
                else if (seenInsert)
                {
                    needsReorder = true;
                }

                index++;
            }

            if (!needsReorder)
            {
                continue;
            }

            int groupLength = index - groupStart;
            (char Op, int OldIdx, int NewIdx, string Line)[] buffer = new (char, int, int, string)[groupLength];
            int write = 0;
            for (int k = groupStart; k < index; k++)
            {
                if (ops[k].Op == '-')
                {
                    buffer[write++] = ops[k];
                }
            }

            for (int k = groupStart; k < index; k++)
            {
                if (ops[k].Op == '+')
                {
                    buffer[write++] = ops[k];
                }
            }

            for (int k = 0; k < groupLength; k++)
            {
                ops[groupStart + k] = buffer[k];
            }
        }
    }

    private static List<string> SplitLines(string text)
    {
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        List<string> lines = [];
        int start = 0;
        int newline;
        while ((newline = normalized.IndexOf('\n', start)) >= 0)
        {
            // Include the terminator in line equality so a newline-only edit appears in a hunk.
            lines.Add(newline == start ? "\n" : normalized[start..(newline + 1)]);
            start = newline + 1;
        }

        if (start < normalized.Length)
        {
            lines.Add(normalized[start..]);
        }

        return lines;
    }
}
