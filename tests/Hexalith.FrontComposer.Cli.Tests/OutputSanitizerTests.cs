using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

public sealed class OutputSanitizerTests {
    [Fact]
    public void Sanitize_BoundsControlCharactersAnsiAndLongValues() {
        string unsafeValue = "tenant\u001b[31m\r\n{\"token\":\"secret\"}" + new string('x', 500);

        string safe = OutputSanitizer.Sanitize(unsafeValue, 40);

        safe.ShouldNotContain("\u001b");
        safe.ShouldNotContain("\r");
        safe.ShouldNotContain("\n");
        safe.ShouldContain("\\u001B");
        safe.ShouldContain("[truncated:");
        safe.Length.ShouldBeLessThanOrEqualTo(80);
    }

    [Theory]
    [InlineData("abc", 0, "")]
    [InlineData("abc", 2, "ab")]
    [InlineData("A\u001B", 6, "A")]
    [InlineData("A\u001B", 7, "A\\u001B")]
    [InlineData("\r\n\t\u007F", 9, "\r\n\t\\u007F")]
    [InlineData("abcdefghijklmno", 14, "abcdefghijklmn")]
    [InlineData("0123456789ABCDEFGHIJ", 16, "0 [truncated:19]")]
    [InlineData("abc\u001bdefghijklmnopqrstuvwxyz", 22, "abc [truncated:24]")]
    [InlineData("a😀b", 2, "a")]
    [InlineData("a😀b", 3, "a😀")]
    public void SanitizeMultiLineKeepsEscapesAndTruncationWithinBudget(string value, int budget, string expected) {
        string sanitized = OutputSanitizer.SanitizeMultiLine(value, budget);

        sanitized.ShouldBe(expected);
        sanitized.Length.ShouldBeLessThanOrEqualTo(budget);
    }
}
