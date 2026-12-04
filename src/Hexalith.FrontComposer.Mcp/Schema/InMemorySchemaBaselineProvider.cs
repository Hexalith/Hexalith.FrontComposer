using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Schema;

public sealed class InMemorySchemaBaselineProvider : ISchemaBaselineProvider {
    // C5 (Group D / chunk-2 re-review): the previous implementation shipped placeholder snapshots
    // (a single `Number` field) keyed under `baseline-known-v1`. Every fingerprint-bearing request
    // from a real adopter resolved a baseline that structurally differed from the adopter's actual
    // descriptor — producing `SchemaMismatch` for every request. Until D3 ships build-time
    // baseline materialization, the default provider returns `false` from `TryResolve` for all
    // callers, letting the gate fall back to descriptor.Fingerprint byte-match behavior. Hosts
    // that need fixture-driven baselines must register their own `ISchemaBaselineProvider`
    // implementation, or the test suite registers an in-memory provider with real snapshots.
    private static readonly Dictionary<BaselineKey, SchemaBaselineSnapshot> EmptySnapshots = [];

    public bool TryResolve(
        SchemaContractFamily family,
        string packageOwner,
        string fixtureId,
        out SchemaBaselineSnapshot? snapshot) {
        snapshot = null;
        if (!IsSafeIdentifier(packageOwner) || !IsSafeIdentifier(fixtureId)) {
            return false;
        }

        return EmptySnapshots.TryGetValue(new BaselineKey(family, packageOwner, fixtureId), out snapshot);
    }

    /// <summary>Checks whether a package owner or fixture ID can be used for baseline lookup.</summary>
    /// <remarks>The local lookup requires single interior separators without narrowing the public provenance contract.</remarks>
    internal static bool IsSafeIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128
            || !IsAsciiLetterOrDigit(value[0]) || !IsAsciiLetterOrDigit(value[^1]))
        {
            return false;
        }

        bool previousWasSeparator = false;
        foreach (char ch in value)
        {
            if (IsAsciiLetterOrDigit(ch))
            {
                previousWasSeparator = false;
            }
            else if (previousWasSeparator || ch is not '.' and not '_' and not '-')
            {
                return false;
            }
            else
            {
                previousWasSeparator = true;
            }
        }

        return true;
    }

    private static bool IsAsciiLetterOrDigit(char c)
        => c is (>= '0' and <= '9') or (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');

    private sealed record BaselineKey(SchemaContractFamily Family, string PackageOwner, string FixtureId);
}
