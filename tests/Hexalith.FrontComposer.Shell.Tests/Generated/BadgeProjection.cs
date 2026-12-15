using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

using Hexalith.FrontComposer.Contracts.Attributes;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>
/// Story 2-3 AC3 specimen — minimal projection with a <c>[ProjectionBadge]</c>-annotated status
/// enum column, used to pin the generated-grid → <c>FcStatusIcon</c> aria-label flow end-to-end.
/// </summary>
[Projection]
[BoundedContext("Badge")]
public partial class BadgeProjection {
    /// <summary>Gets or sets the display name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the review status rendered as a badge.</summary>
    public ReviewState? Status { get; set; }

    /// <summary>Gets or sets the date used for date-format rendering.</summary>
    public DateOnly ReviewedOn { get; set; }

    /// <summary>Gets or sets the timestamp rendered as relative time within seven days.</summary>
    [RelativeTime]
    public DateTimeOffset? LastChanged { get; set; }

    /// <summary>Gets or sets the amount formatted in the user's culture.</summary>
    [Currency]
    [Description("Amount under review")]
    public decimal Amount { get; set; }

    /// <summary>Gets or sets metadata that has no stock formatter.</summary>
    [SuppressMessage("HexalithFrontComposer", "HFC1002:Unsupported field type", Justification = "This fixture exercises the generated unsupported placeholder and slot metadata.")]
    public Dictionary<string, string> Metadata { get; set; } = [];
}
