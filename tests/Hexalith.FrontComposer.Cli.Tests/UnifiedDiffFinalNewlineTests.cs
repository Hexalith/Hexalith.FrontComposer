using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests how informational unified diffs represent final newlines.
/// </summary>
public sealed class UnifiedDiffFinalNewlineTests
{
    private const string FileHeaders = "--- a/Source.cs\n+++ b/Source.cs\n";
    private const string MissingNewline = "\\ No newline at end of file\n";

    /// <summary>
    /// Emits the marker for the unterminated side of a newline-only change.
    /// </summary>
    [Theory]
    [InlineData("line", "line\n", "-line\n" + MissingNewline + "+line\n")]
    [InlineData("line\n", "line", "-line\n+line\n" + MissingNewline)]
    [InlineData("line", "next", "-line\n" + MissingNewline + "+next\n" + MissingNewline)]
    public void ChangedFinalLinesKeepTheirOwnTermination(string original, string updated, string expectedBody)
    {
        UnifiedDiff.Create("Source.cs", original, updated)
            .ShouldBe(FileHeaders + "@@ -1,1 +1,1 @@\n" + expectedBody);
    }

    /// <summary>
    /// Counts real blank lines without inventing a line for an empty file or its terminator.
    /// </summary>
    [Theory]
    [InlineData("", "\n", "@@ -0,0 +1,1 @@\n+\n")]
    [InlineData("\n\n", "", "@@ -1,2 +0,0 @@\n-\n-\n")]
    [InlineData("", "line", "@@ -0,0 +1,1 @@\n+line\n" + MissingNewline)]
    public void EmptyFilesAndBlankLinesAreDistinct(string original, string updated, string expectedHunk)
    {
        UnifiedDiff.Create("Source.cs", original, updated).ShouldBe(FileHeaders + expectedHunk);
    }

    /// <summary>
    /// Uses the same normalization for all supported newline forms.
    /// </summary>
    [Theory]
    [InlineData("line\r\n", "line\n")]
    [InlineData("line\r", "line\n")]
    [InlineData("line", "line")]
    public void EqualLinesWithEqualTerminationDoNotProduceAHunk(string original, string updated)
    {
        UnifiedDiff.Create("Source.cs", original, updated).ShouldBe(FileHeaders);
    }
}
