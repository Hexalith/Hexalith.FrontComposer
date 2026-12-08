using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Schema;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Configurable <see cref="ISchemaBaselineProvider"/> supporting absent baselines, resolved
/// baselines, or injected <see cref="FrontComposerMcpFailureCategory.SchemaIntegrityMismatch"/> faults.
/// </summary>
internal sealed class SpySchemaBaselineProvider : ISchemaBaselineProvider
{
    /// <summary>Gets or sets an optional exception thrown when resolving a schema baseline.</summary>
    internal Exception? ResolutionFault { get; set; }

    /// <summary>Gets or sets an optional baseline snapshot returned when the family matches.</summary>
    internal SchemaBaselineSnapshot? Baseline { get; set; }

    /// <inheritdoc />
    public bool TryResolve(
        SchemaContractFamily family,
        string packageOwner,
        string fixtureId,
        out SchemaBaselineSnapshot? snapshot)
    {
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
