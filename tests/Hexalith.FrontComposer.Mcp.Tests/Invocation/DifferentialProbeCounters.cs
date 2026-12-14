namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Per-invocation counters capturing command instantiation and contract validation calls on
/// <see cref="DifferentialProbeCommand"/> without cross-test static interference.
/// </summary>
internal sealed class DifferentialProbeCounters
{
    private int _constructionCount;
    private int _validationCount;

    /// <summary>Gets the number of <see cref="DifferentialProbeCommand"/> instances constructed.</summary>
    internal int ConstructionCount => Volatile.Read(ref _constructionCount);

    /// <summary>Gets the number of <see cref="System.ComponentModel.DataAnnotations.IValidatableObject.Validate"/> calls executed.</summary>
    internal int ValidationCount => Volatile.Read(ref _validationCount);

    /// <summary>Records one command instantiation.</summary>
    internal void RecordConstruction() => _ = Interlocked.Increment(ref _constructionCount);

    /// <summary>Records one contract validation execution.</summary>
    internal void RecordValidation() => _ = Interlocked.Increment(ref _validationCount);
}
