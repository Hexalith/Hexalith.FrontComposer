using System.Globalization;
using System.Text;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests minimal line-diff computation, hunk formatting, ordering, and bounded fallback in <see cref="UnifiedDiff"/>.
/// </summary>
public sealed class UnifiedDiffTests
{
    private const string FileHeaders = "--- a/Source.cs\n+++ b/Source.cs\n";

    /// <summary>
    /// Emits two compact hunks instead of delete-all/insert-all when two edits are separated by more than 32 lines.
    /// </summary>
    [Fact]
    public void WidelySeparatedEditsProduceMinimalSeparateHunks()
    {
        string[] originalLines = Enumerable.Range(1, 120).Select(i => $"line-{i:D3}").ToArray();
        string[] updatedLines = (string[])originalLines.Clone();
        updatedLines[4] = "line-005-edited";
        updatedLines[104] = "line-105-edited";

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(2);
        deleteCount.ShouldBe(2);
        insertCount.ShouldBe(2);
        diff.ShouldContain("@@ -2,7 +2,7 @@\n");
        diff.ShouldContain("@@ -102,7 +102,7 @@\n");
    }

    /// <summary>
    /// Inserts large blocks exceeding the legacy 32-line lookahead without deleting unchanged surrounding lines.
    /// </summary>
    [Theory]
    [InlineData(50)]
    [InlineData(200)]
    public void LargeInsertedBlockExceedingLegacyLookaheadPreservesSurroundingLines(int insertedLineCount)
    {
        List<string> originalLines = [.. Enumerable.Range(1, 40).Select(i => $"existing-{i:D3}")];
        List<string> updatedLines = [
            .. originalLines.Take(20),
            .. Enumerable.Range(1, insertedLineCount).Select(i => $"inserted-{i:D3}"),
            .. originalLines.Skip(20),
        ];

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(1);
        deleteCount.ShouldBe(0);
        insertCount.ShouldBe(insertedLineCount);
        diff.ShouldContain($"@@ -18,6 +18,{6 + insertedLineCount} @@\n");
    }

    /// <summary>
    /// Deletes large blocks exceeding the legacy 32-line lookahead without re-inserting unchanged surrounding lines.
    /// </summary>
    [Theory]
    [InlineData(50)]
    [InlineData(200)]
    public void LargeDeletedBlockExceedingLegacyLookaheadPreservesSurroundingLines(int deletedLineCount)
    {
        List<string> originalLines = [
            .. Enumerable.Range(1, 20).Select(i => $"head-{i:D3}"),
            .. Enumerable.Range(1, deletedLineCount).Select(i => $"removed-{i:D3}"),
            .. Enumerable.Range(1, 20).Select(i => $"tail-{i:D3}"),
        ];
        List<string> updatedLines = [
            .. Enumerable.Range(1, 20).Select(i => $"head-{i:D3}"),
            .. Enumerable.Range(1, 20).Select(i => $"tail-{i:D3}"),
        ];

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(1);
        deleteCount.ShouldBe(deletedLineCount);
        insertCount.ShouldBe(0);
        diff.ShouldContain($"@@ -18,{6 + deletedLineCount} +18,6 @@\n");
    }

    /// <summary>
    /// Keeps widely separated large insertion and deletion blocks as two minimal hunks.
    /// </summary>
    [Fact]
    public void WidelySeparatedLargeInsertAndDeleteBlocksProduceTwoMinimalHunks()
    {
        List<string> originalLines = [
            .. Enumerable.Range(1, 10).Select(i => $"top-{i:D3}"),
            .. Enumerable.Range(1, 100).Select(i => $"middle-{i:D3}"),
            .. Enumerable.Range(1, 50).Select(i => $"deleted-{i:D3}"),
            .. Enumerable.Range(1, 20).Select(i => $"bottom-{i:D3}"),
        ];
        List<string> updatedLines = [
            .. Enumerable.Range(1, 10).Select(i => $"top-{i:D3}"),
            .. Enumerable.Range(1, 50).Select(i => $"inserted-{i:D3}"),
            .. Enumerable.Range(1, 100).Select(i => $"middle-{i:D3}"),
            .. Enumerable.Range(1, 20).Select(i => $"bottom-{i:D3}"),
        ];

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(2);
        deleteCount.ShouldBe(50);
        insertCount.ShouldBe(50);
    }

    /// <summary>
    /// Preserves empty-file and identical-file unified diff conventions.
    /// </summary>
    [Fact]
    public void EmptyAndIdenticalFilesFollowUnifiedDiffConventions()
    {
        UnifiedDiff.Create("Source.cs", string.Empty, string.Empty).ShouldBe(FileHeaders);

        string multiLine = "alpha\nbeta\ngamma\n";
        UnifiedDiff.Create("Source.cs", multiLine, multiLine).ShouldBe(FileHeaders);

        string emptyToContent = UnifiedDiff.Create("Source.cs", string.Empty, multiLine);
        emptyToContent.ShouldBe(FileHeaders + "@@ -0,0 +1,3 @@\n+alpha\n+beta\n+gamma\n");
        VerifyUnifiedDiffRoundTrip(string.Empty, multiLine, emptyToContent, out _, out _, out _);

        string contentToEmpty = UnifiedDiff.Create("Source.cs", multiLine, string.Empty);
        contentToEmpty.ShouldBe(FileHeaders + "@@ -1,3 +0,0 @@\n-alpha\n-beta\n-gamma\n");
        VerifyUnifiedDiffRoundTrip(multiLine, string.Empty, contentToEmpty, out _, out _, out _);
    }

    /// <summary>
    /// Produces minimal diffs on files containing many repeated identical lines such as blank lines and closing braces.
    /// </summary>
    [Fact]
    public void RepeatedIdenticalLinesProduceMinimalDiff()
    {
        List<string> originalLines = ["namespace Sample;", "{", string.Empty];
        for (int i = 0; i < 45; i++)
        {
            originalLines.Add("}");
            originalLines.Add(string.Empty);
        }

        originalLines.Add("void KeepTail()");
        originalLines.Add("{");
        originalLines.Add("}");

        List<string> updatedLines = [.. originalLines];
        updatedLines.Insert(3, "    // inserted near top");
        updatedLines.Insert(4, "}");
        updatedLines.RemoveAt(updatedLines.Count - 3);
        updatedLines.Insert(updatedLines.Count - 2, "void UpdatedTail()");

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        int optimalEditDistance = ComputeExactEditDistance(SplitLinesForTest(original), SplitLinesForTest(updated));
        (deleteCount + insertCount).ShouldBe(optimalEditDistance);
        hunkCount.ShouldBe(2);
    }

    /// <summary>
    /// Orders all deletions before all insertions within every contiguous change group.
    /// </summary>
    [Fact]
    public void MultiLineReplacementOrdersAllDeletionsBeforeInsertions()
    {
        string original = "ctx1\nctx2\nctx3\nold1\nold2\nold3\nold4\nmid1\nmid2\nmid3\nmid4\nmid5\nmid6\nmid7\noldA\noldB\ntail\n";
        string updated = "ctx1\nctx2\nctx3\nnew1\nnew2\nnew3\nnew4\nnew5\nmid1\nmid2\nmid3\nmid4\nmid5\nmid6\nmid7\nnewA\nnewB\nnewC\ntail\n";

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        string expected = FileHeaders
            + "@@ -1,10 +1,11 @@\n"
            + " ctx1\n ctx2\n ctx3\n"
            + "-old1\n-old2\n-old3\n-old4\n"
            + "+new1\n+new2\n+new3\n+new4\n+new5\n"
            + " mid1\n mid2\n mid3\n"
            + "@@ -12,6 +13,7 @@\n"
            + " mid5\n mid6\n mid7\n"
            + "-oldA\n-oldB\n"
            + "+newA\n+newB\n+newC\n"
            + " tail\n";
        diff.ShouldBe(expected);
        VerifyUnifiedDiffRoundTrip(original, updated, diff, out _, out _, out _);
    }

    /// <summary>
    /// Preserves terminal newline markers when combined with edits more than 32 lines earlier.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void FinalNewlineTransitionsPreserveMarkerWithWidelySeparatedEdits(bool originalHasFinalNewline, bool updatedHasFinalNewline)
    {
        string[] originalLines = Enumerable.Range(1, 60).Select(i => $"line-{i:D2}").ToArray();
        string[] updatedLines = (string[])originalLines.Clone();
        updatedLines[5] = "line-06-changed";

        string original = string.Join('\n', originalLines) + (originalHasFinalNewline ? "\n" : string.Empty);
        string updated = string.Join('\n', updatedLines) + (updatedHasFinalNewline ? "\n" : string.Empty);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(2);
        deleteCount.ShouldBe(2);
        insertCount.ShouldBe(2);
        diff.ShouldContain("\\ No newline at end of file\n");
    }

    /// <summary>
    /// Solves single-line middle slices optimally whether or not the single line matches inside the opposite slice.
    /// </summary>
    [Theory]
    [InlineData("head\nkeep\ntail\n", "head\nins1\nkeep\nins2\ntail\n", 0, 2)]
    [InlineData("head\nold\ntail\n", "head\nins1\nins2\nins3\ntail\n", 1, 3)]
    [InlineData("head\ndel1\nkeep\ndel2\ntail\n", "head\nkeep\ntail\n", 2, 0)]
    [InlineData("head\ndel1\ndel2\ndel3\ntail\n", "head\nnew\ntail\n", 3, 1)]
    public void SingleLineMiddleCasesProduceExactMinimalDiff(
        string original,
        string updated,
        int expectedDeletes,
        int expectedInserts)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(updated);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out _, out int deleteCount, out int insertCount);
        deleteCount.ShouldBe(expectedDeletes);
        insertCount.ShouldBe(expectedInserts);
    }

    /// <summary>
    /// Matches exact minimum edit distance and round-trips cleanly across diverse deterministic inputs.
    /// </summary>
    [Fact]
    public void RandomizedSmallAndMediumInputsMatchOptimalEditDistanceAndRoundTrip()
    {
        Random random = new(751);
        string[] alphabet = ["a", "b", "c", "}", string.Empty, "return;"];

        for (int trial = 0; trial < 80; trial++)
        {
            int oldCount = random.Next(0, 48);
            int newCount = random.Next(0, 48);
            string[] oldLines = new string[oldCount];
            string[] newLines = new string[newCount];

            for (int i = 0; i < oldCount; i++)
            {
                oldLines[i] = alphabet[random.Next(alphabet.Length)];
            }

            for (int j = 0; j < newCount; j++)
            {
                newLines[j] = alphabet[random.Next(alphabet.Length)];
            }

            bool oldTrailingNewline = oldCount > 0 && random.Next(4) != 0;
            bool newTrailingNewline = newCount > 0 && random.Next(4) != 0;

            string original = oldCount == 0
                ? string.Empty
                : string.Join('\n', oldLines) + (oldTrailingNewline ? "\n" : string.Empty);
            string updated = newCount == 0
                ? string.Empty
                : string.Join('\n', newLines) + (newTrailingNewline ? "\n" : string.Empty);

            string diff = UnifiedDiff.Create("Source.cs", original, updated);

            VerifyUnifiedDiffRoundTrip(original, updated, diff, out _, out int deleteCount, out int insertCount);
            int expectedEditDistance = ComputeExactEditDistance(SplitLinesForTest(original), SplitLinesForTest(updated));
            (deleteCount + insertCount).ShouldBe(expectedEditDistance, $"Trial {trial} did not produce a minimal edit script.");
        }
    }

    /// <summary>
    /// Falls back safely when an explicit edit-distance budget is exceeded while preserving exact diff semantics.
    /// </summary>
    [Fact]
    public void ExplicitEditDistanceCapFallsBackCleanlyAndRoundTrips()
    {
        string[] originalLines = Enumerable.Range(1, 30).Select(i => $"line-{i:D2}").ToArray();
        string[] updatedLines = (string[])originalLines.Clone();
        updatedLines[5] = "changed-06";
        updatedLines[15] = "changed-16";
        updatedLines[24] = "changed-25";

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        // True edit distance is 6 (three single-line replacements).
        string optimalDiff = UnifiedDiff.Create("Source.cs", original, updated, maxEditDistance: 6);
        VerifyUnifiedDiffRoundTrip(original, updated, optimalDiff, out int optimalHunks, out int optimalDeletes, out int optimalInserts);
        optimalHunks.ShouldBe(3);
        optimalDeletes.ShouldBe(3);
        optimalInserts.ShouldBe(3);

        // Budget below 6 triggers safe fallback over the trimmed middle slice (lines 6..25), still preserving prefix/suffix.
        string fallbackDiff = UnifiedDiff.Create("Source.cs", original, updated, maxEditDistance: 4);
        VerifyUnifiedDiffRoundTrip(original, updated, fallbackDiff, out int fallbackHunks, out int fallbackDeletes, out int fallbackInserts);
        fallbackHunks.ShouldBe(1);
        fallbackDeletes.ShouldBe(20);
        fallbackInserts.ShouldBe(20);

        // Zero budget also falls back cleanly and round-trips.
        string zeroBudgetDiff = UnifiedDiff.Create("Source.cs", original, updated, maxEditDistance: 0);
        VerifyUnifiedDiffRoundTrip(original, updated, zeroBudgetDiff, out int zeroHunks, out int zeroDeletes, out int zeroInserts);
        zeroHunks.ShouldBe(1);
        zeroDeletes.ShouldBe(20);
        zeroInserts.ShouldBe(20);
    }

    /// <summary>
    /// Degrades safely without excessive CPU or memory when a diff exceeds <see cref="UnifiedDiff.DefaultMaxEditDistance"/>.
    /// </summary>
    [Fact]
    public void LargeDiffExceedingDefaultCapDegradesSafelyAndPreservesExactTransformation()
    {
        const int ChangedCount = 2_500;
        List<string> prefix = [.. Enumerable.Range(1, 10).Select(i => $"prefix-{i:D2}")];
        List<string> suffix = [.. Enumerable.Range(1, 10).Select(i => $"suffix-{i:D2}")];

        List<string> originalLines = [
            .. prefix,
            .. Enumerable.Range(1, ChangedCount).Select(i => $"old-unique-{i:D4}"),
            .. suffix,
        ];
        List<string> updatedLines = [
            .. prefix,
            .. Enumerable.Range(1, ChangedCount).Select(i => $"new-unique-{i:D4}"),
            .. suffix,
        ];

        string original = JoinWithTrailingNewline(originalLines);
        string updated = JoinWithTrailingNewline(updatedLines);

        // Edit distance is 5,000 (> DefaultMaxEditDistance = 4,096).
        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out int hunkCount, out int deleteCount, out int insertCount);
        hunkCount.ShouldBe(1);
        deleteCount.ShouldBe(ChangedCount);
        insertCount.ShouldBe(ChangedCount);
        diff.ShouldContain($"@@ -8,{ChangedCount + 6} +8,{ChangedCount + 6} @@\n");
    }

    /// <summary>
    /// Handles extreme aspect ratios between old and new files without losing optimality or going out of bounds.
    /// </summary>
    [Theory]
    [InlineData(2, 100)]
    [InlineData(2, 99)]
    [InlineData(100, 2)]
    [InlineData(99, 2)]
    [InlineData(3, 120)]
    [InlineData(120, 3)]
    public void ExtremeAspectRatioInputsProduceExactMinimalDiff(int oldCount, int newCount)
    {
        List<string> oldLines = [.. Enumerable.Range(0, oldCount).Select(i => $"old-{i}")];
        List<string> newLines = [.. Enumerable.Range(0, newCount).Select(i => $"new-{i}")];

        // Plant scattered matches inside the interior to exercise forward and backward overlap paths.
        oldLines[0] = "anchor-first";
        newLines[newCount / 3] = "anchor-first";
        oldLines[^1] = "anchor-last";
        newLines[(newCount * 2) / 3] = "anchor-last";

        string original = JoinWithTrailingNewline(oldLines);
        string updated = JoinWithTrailingNewline(newLines);

        string diff = UnifiedDiff.Create("Source.cs", original, updated);

        VerifyUnifiedDiffRoundTrip(original, updated, diff, out _, out int deleteCount, out int insertCount);
        int expectedEditDistance = ComputeExactEditDistance(SplitLinesForTest(original), SplitLinesForTest(updated));
        (deleteCount + insertCount).ShouldBe(expectedEditDistance);
    }

    /// <summary>
    /// Rejects negative edit-distance budgets.
    /// </summary>
    [Fact]
    public void NegativeMaxEditDistanceThrowsArgumentOutOfRangeException()
    {
        _ = Should.Throw<ArgumentOutOfRangeException>(() => UnifiedDiff.Create("Source.cs", "a\n", "b\n", -1));
    }

    private static string JoinWithTrailingNewline(IEnumerable<string> lines)
        => string.Join('\n', lines) + "\n";

    private static List<string> SplitLinesForTest(string text)
    {
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        List<string> lines = [];
        int start = 0;
        int newline;
        while ((newline = normalized.IndexOf('\n', start)) >= 0)
        {
            lines.Add(newline == start ? "\n" : normalized[start..(newline + 1)]);
            start = newline + 1;
        }

        if (start < normalized.Length)
        {
            lines.Add(normalized[start..]);
        }

        return lines;
    }

    private static int ComputeExactEditDistance(List<string> oldLines, List<string> newLines)
    {
        int n = oldLines.Count;
        int m = newLines.Count;
        int[] prev = new int[m + 1];
        int[] curr = new int[m + 1];

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                curr[j] = string.Equals(oldLines[i - 1], newLines[j - 1], StringComparison.Ordinal)
                    ? prev[j - 1] + 1
                    : Math.Max(prev[j], curr[j - 1]);
            }

            (prev, curr) = (curr, prev);
        }

        int lcs = prev[m];
        return (n - lcs) + (m - lcs);
    }

    private static void VerifyUnifiedDiffRoundTrip(
        string original,
        string expectedUpdated,
        string diff,
        out int hunkCount,
        out int totalDeletes,
        out int totalInserts)
    {
        diff.ShouldStartWith(FileHeaders);
        string body = diff[FileHeaders.Length..];
        List<string> oldLines = SplitLinesForTest(original);
        string expectedNormalized = expectedUpdated.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

        hunkCount = 0;
        totalDeletes = 0;
        totalInserts = 0;

        if (body.Length == 0)
        {
            string originalNormalized = original.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            originalNormalized.ShouldBe(expectedNormalized);
            return;
        }

        string[] rawLines = body.Split('\n');
        rawLines[^1].ShouldBe(string.Empty, "Unified diff output must end with a line feed.");

        List<string> reconstructed = [];
        int oldCursor = 0;
        int lineIndex = 0;
        int rawCount = rawLines.Length - 1;

        while (lineIndex < rawCount)
        {
            string header = rawLines[lineIndex++];
            header.ShouldStartWith("@@ -");
            header.ShouldEndWith(" @@");
            hunkCount++;

            string rangeSpec = header[4..^3];
            string[] sides = rangeSpec.Split(" +", StringSplitOptions.None);
            sides.Length.ShouldBe(2);
            (int oldHeaderStart, int oldHeaderCount) = ParseRange(sides[0]);
            (int newHeaderStart, int newHeaderCount) = ParseRange(sides[1]);

            int expectedOldIndex = oldHeaderCount == 0 && oldHeaderStart == 0 ? 0 : oldHeaderStart - 1;
            int expectedNewIndex = newHeaderCount == 0 && newHeaderStart == 0 ? 0 : newHeaderStart - 1;
            expectedOldIndex.ShouldBeGreaterThanOrEqualTo(oldCursor);

            while (oldCursor < expectedOldIndex)
            {
                reconstructed.Add(oldLines[oldCursor++]);
            }

            reconstructed.Count.ShouldBe(expectedNewIndex);

            int hunkOldCount = 0;
            int hunkNewCount = 0;
            bool seenInsertInChangeGroup = false;

            while (lineIndex < rawCount && !rawLines[lineIndex].StartsWith("@@ -", StringComparison.Ordinal))
            {
                string diffLine = rawLines[lineIndex++];
                diffLine.Length.ShouldBeGreaterThanOrEqualTo(1);
                char prefix = diffLine[0];
                string content = diffLine[1..];

                bool hasNewline = true;
                if (lineIndex < rawCount && string.Equals(rawLines[lineIndex], "\\ No newline at end of file", StringComparison.Ordinal))
                {
                    hasNewline = false;
                    lineIndex++;
                }

                string lineWithTerminator = hasNewline ? content + "\n" : content;
                switch (prefix)
                {
                    case ' ':
                        seenInsertInChangeGroup = false;
                        oldCursor.ShouldBeLessThan(oldLines.Count);
                        oldLines[oldCursor].ShouldBe(lineWithTerminator);
                        oldCursor++;
                        reconstructed.Add(lineWithTerminator);
                        hunkOldCount++;
                        hunkNewCount++;
                        break;
                    case '-':
                        seenInsertInChangeGroup.ShouldBeFalse("All deletions must precede insertions within a contiguous change group.");
                        oldCursor.ShouldBeLessThan(oldLines.Count);
                        oldLines[oldCursor].ShouldBe(lineWithTerminator);
                        oldCursor++;
                        hunkOldCount++;
                        totalDeletes++;
                        break;
                    case '+':
                        seenInsertInChangeGroup = true;
                        reconstructed.Add(lineWithTerminator);
                        hunkNewCount++;
                        totalInserts++;
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected diff line prefix '{prefix}'.");
                }
            }

            hunkOldCount.ShouldBe(oldHeaderCount);
            hunkNewCount.ShouldBe(newHeaderCount);
        }

        while (oldCursor < oldLines.Count)
        {
            reconstructed.Add(oldLines[oldCursor++]);
        }

        StringBuilder result = new();
        foreach (string line in reconstructed)
        {
            _ = result.Append(line);
        }

        result.ToString().ShouldBe(expectedNormalized);
    }

    private static (int Start, int Count) ParseRange(string range)
    {
        string[] parts = range.Split(',');
        parts.Length.ShouldBe(2);
        return (
            int.Parse(parts[0], CultureInfo.InvariantCulture),
            int.Parse(parts[1], CultureInfo.InvariantCulture));
    }
}
