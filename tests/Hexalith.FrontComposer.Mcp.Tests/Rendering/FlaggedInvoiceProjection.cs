namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>Projection row carrying a <see cref="FlagsAttribute"/> enum status for MCP rendering tests.</summary>
/// <param name="Number">The invoice identifier.</param>
/// <param name="LastPaid">Optional timestamp for timeline rendering tests.</param>
/// <param name="Status">The bit-flag status value.</param>
internal sealed record FlaggedInvoiceProjection(
    string Number,
    DateTimeOffset? LastPaid,
    InvoiceReviewFlags Status);
