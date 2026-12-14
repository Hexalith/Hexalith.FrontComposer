using Hexalith.FrontComposer.Contracts.Attributes;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Review states for the generated status column.</summary>
public enum ReviewState {
    /// <summary>Pending review — warning slot.</summary>
    [ProjectionBadge(BadgeSlot.Warning)]
    Pending,

    /// <summary>Approved — success slot.</summary>
    [ProjectionBadge(BadgeSlot.Success)]
    Approved,

    /// <summary>Cancelled review — intentionally unannotated plain-text path.</summary>
    Cancelled,
}
