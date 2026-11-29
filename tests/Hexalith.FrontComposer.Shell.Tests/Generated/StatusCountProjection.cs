using Hexalith.FrontComposer.Contracts.Attributes;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Provides a generated Status view sharing the Counter context and Count field.</summary>
[Projection]
[BoundedContext("Counter")]
public partial class StatusCountProjection
{
    /// <summary>Gets or sets the row identity.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the count displayed for the Status row.</summary>
    public int Count { get; set; }
}
