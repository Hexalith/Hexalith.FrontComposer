using System.Collections.Frozen;

using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Schema;

public sealed class InMemorySchemaBaselineProvider : ISchemaBaselineProvider
{
    // C5 (Group D / chunk-2 re-review): the previous implementation shipped placeholder snapshots
    // (a single `Number` field) keyed under `baseline-known-v1`. Every fingerprint-bearing request
    // from a real adopter resolved a baseline that structurally differed from the adopter's actual
    // descriptor — producing `SchemaMismatch` for every request. Until D3 ships build-time
    // baseline materialization, the parameterless default provider returns `false` from
    // `TryResolve` for all callers, letting the gate fall back to descriptor.Fingerprint byte-match
    // behavior. Hosts and tests that need fixture-driven baselines can construct
    // `InMemorySchemaBaselineProvider` with explicit snapshots or register their own
    // `ISchemaBaselineProvider` implementation.
    private static readonly FrozenDictionary<BaselineKey, SchemaBaselineSnapshot> EmptySnapshots =
        FrozenDictionary<BaselineKey, SchemaBaselineSnapshot>.Empty;

    private readonly FrozenDictionary<BaselineKey, SchemaBaselineSnapshot> _snapshots;

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemorySchemaBaselineProvider"/> class with no baseline snapshots.
    /// </summary>
    public InMemorySchemaBaselineProvider()
    {
        _snapshots = EmptySnapshots;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemorySchemaBaselineProvider"/> class seeded with explicit baseline snapshots.
    /// </summary>
    /// <param name="snapshots">The baseline snapshots to index by contract family, package owner, and fixture identifier.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="snapshots"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="snapshots"/> contains a <see langword="null"/> element, a snapshot with
    /// <see langword="null"/> provenance, document, or fingerprint, an unsafe package owner or fixture identifier,
    /// or duplicate <c>(ContractFamily, PackageOwner, FixtureId)</c> keys.
    /// </exception>
    public InMemorySchemaBaselineProvider(IEnumerable<SchemaBaselineSnapshot> snapshots)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        Dictionary<BaselineKey, SchemaBaselineSnapshot> map = [];
        foreach (SchemaBaselineSnapshot snapshot in snapshots)
        {
            if (snapshot is null)
            {
                throw new ArgumentException("Baseline snapshot collection cannot contain null elements.", nameof(snapshots));
            }

            if (snapshot.Provenance is null)
            {
                throw new ArgumentException("Baseline snapshot provenance cannot be null.", nameof(snapshots));
            }

            if (snapshot.Document is null)
            {
                throw new ArgumentException("Baseline snapshot document cannot be null.", nameof(snapshots));
            }

            if (snapshot.Fingerprint is null)
            {
                throw new ArgumentException("Baseline snapshot fingerprint cannot be null.", nameof(snapshots));
            }

            if (!IsSafeIdentifier(snapshot.Provenance.PackageOwner))
            {
                throw new ArgumentException(
                    "Baseline snapshot provenance package owner is not a safe baseline identifier.",
                    nameof(snapshots));
            }

            if (!IsSafeIdentifier(snapshot.Provenance.FixtureId))
            {
                throw new ArgumentException(
                    "Baseline snapshot provenance fixture identifier is not a safe baseline identifier.",
                    nameof(snapshots));
            }

            BaselineKey key = new(
                snapshot.Provenance.ContractFamily,
                snapshot.Provenance.PackageOwner,
                snapshot.Provenance.FixtureId);
            if (!map.TryAdd(key, snapshot))
            {
                throw new ArgumentException(
                    $"Duplicate baseline snapshot for ({key.Family}, '{key.PackageOwner}', '{key.FixtureId}').",
                    nameof(snapshots));
            }
        }

        _snapshots = map.Count == 0
            ? EmptySnapshots
            : map.ToFrozenDictionary();
    }

    /// <summary>
    /// Attempts to resolve a baseline snapshot for the specified contract family, package owner, and fixture identifier.
    /// </summary>
    /// <param name="family">The schema contract family to look up.</param>
    /// <param name="packageOwner">The package owner identifier.</param>
    /// <param name="fixtureId">The fixture identifier.</param>
    /// <param name="snapshot">When this method returns <see langword="true"/>, the resolved baseline snapshot; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a matching baseline snapshot is found; otherwise, <see langword="false"/>.</returns>
    public bool TryResolve(
        SchemaContractFamily family,
        string packageOwner,
        string fixtureId,
        out SchemaBaselineSnapshot? snapshot)
    {
        snapshot = null;
        if (!IsSafeIdentifier(packageOwner) || !IsSafeIdentifier(fixtureId))
        {
            return false;
        }

        return _snapshots.TryGetValue(new BaselineKey(family, packageOwner, fixtureId), out snapshot);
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

    private readonly record struct BaselineKey(SchemaContractFamily Family, string PackageOwner, string FixtureId);
}
