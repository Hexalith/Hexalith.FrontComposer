namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>
/// A cell value whose formatting methods throw a caller-supplied exception carrying canary text.
/// </summary>
/// <param name="exceptionFactory">Factory producing the exception to throw during formatting.</param>
public sealed class CanaryThrowingFormatterValue(Func<Exception> exceptionFactory) : IFormattable
{
    /// <inheritdoc />
    public string ToString(string? format, IFormatProvider? formatProvider)
        => throw exceptionFactory();

    /// <inheritdoc />
    public override string ToString()
        => throw exceptionFactory();
}
