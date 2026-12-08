namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>
/// A projection row whose property getters or cell formatter values throw exceptions carrying sensitive canary strings.
/// </summary>
/// <param name="exceptionFactory">Optional factory producing the exception to throw; when <see langword="null"/>, the row formats safely.</param>
/// <param name="throwFromFormatter">Whether to throw during cell formatting instead of property access.</param>
/// <param name="safeValue">Safe display value returned when <paramref name="exceptionFactory"/> is <see langword="null"/>.</param>
public sealed class CanaryThrowingProjection(
    Func<InvalidOperationException>? exceptionFactory = null,
    bool throwFromFormatter = false,
    string safeValue = "SAFE-COMMITTED-ROW")
{
    /// <summary>Gets a value that either returns a safe value, throws from the getter, or throws during cell formatting.</summary>
    public object Explodes => exceptionFactory is null
        ? safeValue
        : throwFromFormatter
            ? new CanaryThrowingFormatterValue(exceptionFactory)
            : throw exceptionFactory();

    /// <summary>Gets a timestamp used when rendering timeline projections.</summary>
    public DateTimeOffset OccurredAt { get; } = new(2026, 5, 3, 10, 15, 0, TimeSpan.Zero);

    /// <summary>Gets a status value that either returns a safe status, throws from the getter, or throws during cell formatting.</summary>
    public object Status => exceptionFactory is null
        ? "Pending"
        : throwFromFormatter
            ? new CanaryThrowingFormatterValue(exceptionFactory)
            : throw exceptionFactory();
}
