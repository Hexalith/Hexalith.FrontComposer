using System.Diagnostics.CodeAnalysis;

using Hexalith.FrontComposer.Contracts.Mcp;

namespace Hexalith.FrontComposer.Mcp.Rendering;

public sealed record McpProjectionRenderRequest(
    McpResourceDescriptor Descriptor,
    IReadOnlyList<object> Items,
    long TotalCount,
    string RowCountCategory = "visible",
    bool IsTruncated = false,
    string? RequestId = null,
    string? CorrelationId = null,
    IReadOnlyList<string>? SafeCommandSuggestions = null)
{
    /// <summary>
    /// Gets optional structured empty-state command suggestions pairing visible titles with invocable protocol names.
    /// </summary>
    public IReadOnlyList<McpCommandSuggestion>? SafeCommandSuggestionPairs { get; init; }
}

public sealed record McpProjectionRenderResult(
    bool IsSuccess,
    FrontComposerMcpFailureCategory Category,
    string? ContentType,
    McpMarkdownProjectionDocument? Document)
{
    /// <summary>
    /// Gets a value indicating whether rendering succeeded and produced a content type and document.
    /// </summary>
    [MemberNotNullWhen(true, nameof(ContentType), nameof(Document))]
    public bool IsSuccess { get; init; } = IsSuccess;

    public static McpProjectionRenderResult Success(McpMarkdownProjectionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new(true, FrontComposerMcpFailureCategory.None, "text/markdown", document);
    }

    public static McpProjectionRenderResult Failure(FrontComposerMcpFailureCategory category)
        => new(false, category, null, null);
}

public sealed record McpMarkdownProjectionDocument(
    string ProjectionIdentifier,
    string Role,
    string BoundedContext,
    string RowCountCategory,
    bool IsTruncated,
    string? RequestId,
    string? CorrelationId,
    string Text);

public sealed record McpMarkdownTable(
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record McpMarkdownStatusSummary(
    string Title,
    IReadOnlyList<string> Lines);

public sealed record McpMarkdownTimeline(
    string Title,
    IReadOnlyList<string> Entries);
