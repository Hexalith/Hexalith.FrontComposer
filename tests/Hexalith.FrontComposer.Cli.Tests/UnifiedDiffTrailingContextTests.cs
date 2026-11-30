using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests the unchanged lines that migration diffs retain around each hunk.
/// </summary>
public sealed class UnifiedDiffTrailingContextTests
{
    private const string FileHeaders = "--- a/Source.cs\n+++ b/Source.cs\n";

    /// <summary>
    /// Keeps the available trailing lines at the end of a file, up to the configured context.
    /// </summary>
    [Theory]
    [InlineData("one\ntwo\n", "@@ -1,3 +1,3 @@\n-before\n+after\n one\n two\n")]
    [InlineData("one\ntwo\nthree\nfour\nfive\n", "@@ -1,4 +1,4 @@\n-before\n+after\n one\n two\n three\n")]
    [InlineData("one\ntwo", "@@ -1,3 +1,3 @@\n-before\n+after\n one\n two\n\\ No newline at end of file\n")]
    public void FinalHunkKeepsAvailableTrailingContext(string tail, string expectedHunk)
    {
        UnifiedDiff.Create("Source.cs", "before\n" + tail, "after\n" + tail)
            .ShouldBe(FileHeaders + expectedHunk);
    }

    /// <summary>
    /// Joins nearby edits when their context ranges touch and leaves wider gaps between hunks.
    /// </summary>
    [Theory]
    [InlineData("", "@@ -1,9 +1,9 @@\n-old-first\n+new-first\n a\n b\n c\n e\n f\n g\n-old-last\n+new-last\n tail\n")]
    [InlineData("d\n", "@@ -1,4 +1,4 @@\n-old-first\n+new-first\n a\n b\n c\n@@ -6,5 +6,5 @@\n e\n f\n g\n-old-last\n+new-last\n tail\n")]
    public void AdjacentEditsMergeOnlyWhenTheirContextTouches(string gapLine, string expectedHunks)
    {
        string gap = $"a\nb\nc\n{gapLine}e\nf\ng\n";
        string original = $"old-first\n{gap}old-last\ntail\n";
        string updated = $"new-first\n{gap}new-last\ntail\n";

        UnifiedDiff.Create("Source.cs", original, updated).ShouldBe(FileHeaders + expectedHunks);
    }
}
