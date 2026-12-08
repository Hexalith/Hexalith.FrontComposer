using System.ComponentModel.DataAnnotations;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test command in the <c>Billing</c> bounded context used by the multi-seam side-effect spy harness.
/// </summary>
public sealed class SpyPayInvoiceCommand
{
    /// <summary>Gets or sets the server-injected message identifier.</summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected command identifier.</summary>
    public string CommandId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected correlation identifier.</summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected tenant identifier.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected user identifier.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the bounded invoice payment amount.</summary>
    [Range(1, 100)]
    public int Amount { get; set; }

    /// <summary>Gets or sets an optional payment memo.</summary>
    public string? Memo { get; set; }
}
