using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests file labels in informational unified diffs.
/// </summary>
public sealed class UnifiedDiffFileHeaderTests
{
    /// <summary>
    /// Keeps line breaks and controls inside a file label from creating preview lines.
    /// </summary>
    [Theory]
    [InlineData("space dir/Café.cs", "space dir/Café.cs")]
    [InlineData("Before\r\n--- next\tfile.cs", "Before\\r\\n--- next\\tfile.cs")]
    [InlineData("Before\\r\\n--- next\\tfile.cs", "Before\\\\r\\\\n--- next\\\\tfile.cs")]
    [InlineData("Before\u001B\u007F\u0085\u2028\u2029After.cs", "Before\\u001B\\u007F\\u0085\\u2028\\u2029After.cs")]
    [InlineData("Before\u061C\u200E\u200F\u202A\u202E\u2066\u2069After.cs", "Before\\u061C\\u200E\\u200F\\u202A\\u202E\\u2066\\u2069After.cs")]
    public void FileLabelsOccupyOneLine(string path, string label)
    {
        UnifiedDiff.Create(path, "before\n", "after\n")
            .ShouldBe($"--- a/{label}\n+++ b/{label}\n@@ -1,1 +1,1 @@\n-before\n+after\n");
    }
}
