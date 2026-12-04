namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>A projection row that can modify the caller's source list when its identifier is read.</summary>
/// <param name="id">The identifier returned by the row getter.</param>
/// <param name="onRead">Optional action executed before the identifier is returned.</param>
/// <param name="label">The display label, independent of the identifier used to sort timeline rows.</param>
internal sealed class RenderMembershipProjection(string id, Action? onRead = null, string? label = null) {
    /// <summary>Gets the row identifier after running its optional observation hook.</summary>
    public string Id {
        get {
            onRead?.Invoke();
            return id;
        }
    }

    /// <summary>Gets the display label, separate from the stable timeline key.</summary>
    public string Label { get; } = label ?? id;

    /// <summary>Gets the same timestamp for every row so time does not break timeline ordering ties.</summary>
    public DateTimeOffset Timestamp { get; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
}
