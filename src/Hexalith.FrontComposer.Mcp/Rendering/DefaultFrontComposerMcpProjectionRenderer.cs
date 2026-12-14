using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Mcp.Rendering;

public sealed class DefaultFrontComposerMcpProjectionRenderer : IFrontComposerMcpProjectionRenderer {
    /// <summary>Gets the optional host diagnostic sink for Markdown fallback decisions.</summary>
    internal ILogger? Logger { get; init; }

    public McpProjectionRenderResult Render(
        McpProjectionRenderRequest request,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken = default)
        => McpMarkdownProjectionRenderer.RenderCore(request, options, Logger, cancellationToken);
}

