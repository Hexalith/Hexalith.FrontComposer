namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Cross-tenant test command in the <c>Catalog</c> bounded context used to verify tenant-hidden rejections.
/// </summary>
public sealed class SpyCatalogCommand
{
    /// <summary>Gets or sets the server-injected message identifier.</summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected correlation identifier.</summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected tenant identifier.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected user identifier.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the product label.</summary>
    public string Label { get; set; } = string.Empty;
}
