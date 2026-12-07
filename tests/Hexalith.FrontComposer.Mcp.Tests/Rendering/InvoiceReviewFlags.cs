namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>Bit-flag status enum used to verify per-flag badge rendering in MCP projections.</summary>
[Flags]
internal enum InvoiceReviewFlags
{
    /// <summary>No review flags set.</summary>
    None = 0,

    /// <summary>Invoice requires manual review.</summary>
    NeedsReview = 1,

    /// <summary>Invoice payment is blocked.</summary>
    PaymentBlocked = 2,

    /// <summary>Invoice exceeds the high-value threshold.</summary>
    HighValue = 4,

    /// <summary>Invoice requires compliance audit.</summary>
    AuditRequired = 8,

    /// <summary>Named composite combination representing escalated payment hold with audit.</summary>
    FullEscalation = PaymentBlocked | AuditRequired,
}
