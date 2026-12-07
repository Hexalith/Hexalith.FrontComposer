namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>Bit-flag enum without a named zero member, used to test numeric zero fallback.</summary>
[Flags]
internal enum NoZeroReviewFlags
{
    /// <summary>First flag bit.</summary>
    FirstFlag = 1,

    /// <summary>Second flag bit.</summary>
    SecondFlag = 2,
}
