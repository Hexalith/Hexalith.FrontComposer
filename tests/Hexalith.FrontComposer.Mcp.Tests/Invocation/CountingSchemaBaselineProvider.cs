using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Schema;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Instrumented <see cref="ISchemaBaselineProvider"/> that counts every baseline resolution attempt
/// and optionally injects a configured fault.
/// </summary>
internal sealed class CountingSchemaBaselineProvider : ISchemaBaselineProvider
{
    private int _tryResolveCount;

    /// <summary>Gets the number of <see cref="TryResolve"/> invocations since the last reset.</summary>
    internal int TryResolveCount => Volatile.Read(ref _tryResolveCount);

    /// <summary>Gets or sets an optional exception thrown when <see cref="TryResolve"/> is called.</summary>
    internal Exception? ResolutionFault { get; set; }

    /// <summary>Gets or sets an optional baseline snapshot returned when the family matches.</summary>
    internal SchemaBaselineSnapshot? Baseline { get; set; }

    /// <summary>Resets the invocation counter.</summary>
    internal void ResetCount() => _ = Interlocked.Exchange(ref _tryResolveCount, 0);

    /// <inheritdoc />
    public bool TryResolve(
        SchemaContractFamily family,
        string packageOwner,
        string fixtureId,
        out SchemaBaselineSnapshot? snapshot)
    {
        _ = Interlocked.Increment(ref _tryResolveCount);

        if (ResolutionFault is not null)
        {
            throw ResolutionFault;
        }

        if (Baseline is not null && Baseline.Provenance.ContractFamily == family)
        {
            snapshot = Baseline;
            return true;
        }

        snapshot = null;
        return false;
    }
}
