using System.ComponentModel.DataAnnotations;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Policy-protected test command in the <c>Billing</c> bounded context used by the multi-seam spy harness.
/// </summary>
public sealed class SpyRestrictedCommand
{
    /// <summary>Gets or sets the server-injected message identifier.</summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected correlation identifier.</summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected tenant identifier.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected user identifier.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the bounded command amount.</summary>
    [Range(1, 100)]
    public int Amount { get; set; }
}
