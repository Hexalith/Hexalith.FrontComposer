namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test projection record used by the multi-seam side-effect spy harness.
/// </summary>
public sealed class SpyInvoiceProjection
{
    /// <summary>Gets or sets the invoice number.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Gets or sets the invoice amount.</summary>
    public int Amount { get; set; }
}
