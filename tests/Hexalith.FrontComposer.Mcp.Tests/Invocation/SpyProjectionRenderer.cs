using System.Collections.Concurrent;

using Hexalith.FrontComposer.Mcp.Rendering;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Projection renderer spy delegating to <see cref="DefaultFrontComposerMcpProjectionRenderer"/>
/// while tracking every <see cref="IFrontComposerMcpProjectionRenderer.Render"/> call.
/// </summary>
internal sealed class SpyProjectionRenderer : IFrontComposerMcpProjectionRenderer
{
    private readonly DefaultFrontComposerMcpProjectionRenderer _inner = new();
    private readonly ConcurrentQueue<McpProjectionRenderRequest> _requests = new();
    private int _renderCount;

    /// <summary>Gets the number of render calls observed.</summary>
    internal int RenderCount => Volatile.Read(ref _renderCount);

    /// <summary>Gets the captured render requests in observation order.</summary>
    internal IReadOnlyList<McpProjectionRenderRequest> CapturedRequests => _requests.ToArray();

    /// <summary>Resets recorded render counts and captured requests.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _renderCount, 0);
        while (_requests.TryDequeue(out _))
        {
        }
    }

    /// <inheritdoc />
    public McpProjectionRenderResult Render(
        McpProjectionRenderRequest request,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);
        _ = Interlocked.Increment(ref _renderCount);
        _requests.Enqueue(request);
        return _inner.Render(request, options, cancellationToken);
    }
}
