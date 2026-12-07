using System.Globalization;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Schema;

/// <summary>
/// Computes the deterministic canonical aggregate schema fingerprint across runtime MCP manifests
/// and skill corpus fingerprints.
/// </summary>
public sealed class FrontComposerMcpRuntimeManifestAggregator
{
    /// <summary>
    /// Computes the canonical aggregate fingerprint across the supplied manifests and corpus fingerprints.
    /// </summary>
    /// <param name="manifests">The runtime MCP manifests to aggregate.</param>
    /// <param name="corpusFingerprints">The runtime skill corpus fingerprints to include in the aggregate.</param>
    /// <returns>The deterministic aggregate <see cref="SchemaFingerprint"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="manifests"/> or <paramref name="corpusFingerprints"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="FrontComposerMcpException">
    /// Thrown with <see cref="FrontComposerMcpFailureCategory.SchemaIntegrityMismatch"/> when manifest or corpus
    /// entries contain <see langword="null"/> elements, blank fingerprint identifiers/values, mixed
    /// <see langword="null"/> and non-<see langword="null"/> nested fingerprints, or mixed fingerprint algorithm
    /// identifiers.
    /// </exception>
    public static SchemaFingerprint Compute(
        IReadOnlyList<McpManifest> manifests,
        IReadOnlyList<SchemaFingerprint> corpusFingerprints)
    {
        ArgumentNullException.ThrowIfNull(manifests);
        ArgumentNullException.ThrowIfNull(corpusFingerprints);

        return CanonicalSchemaMaterial.CreatePayload(CreateDocument(manifests, corpusFingerprints)).Fingerprint;
    }

    /// <summary>
    /// Builds the canonical aggregate <see cref="SchemaContractDocument"/> across the supplied manifests
    /// and corpus fingerprints, preserving per-fingerprint and total/distinct cardinality while remaining
    /// order-independent.
    /// </summary>
    /// <param name="manifests">The runtime MCP manifests to aggregate.</param>
    /// <param name="corpusFingerprints">The runtime skill corpus fingerprints to include in the aggregate.</param>
    /// <returns>The canonical <see cref="SchemaContractDocument"/> representing the aggregate manifest surface.</returns>
    internal static SchemaContractDocument CreateDocument(
        IReadOnlyList<McpManifest> manifests,
        IReadOnlyList<SchemaFingerprint> corpusFingerprints)
    {
        ArgumentNullException.ThrowIfNull(manifests);
        ArgumentNullException.ThrowIfNull(corpusFingerprints);

        int nestedFingerprintCount = 0;
        int nullNestedFingerprintCount = 0;
        int corpusFingerprintCount = 0;
        Dictionary<(string AlgorithmId, string Value), (int NestedCount, int CorpusCount)> counts = [];
        HashSet<string> distinctAlgorithms = new(StringComparer.Ordinal);

        foreach (McpManifest manifest in manifests)
        {
            if (manifest is null || manifest.Commands is null || manifest.Resources is null)
            {
                throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
            }

            foreach (McpCommandDescriptor command in manifest.Commands)
            {
                if (command is null)
                {
                    throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
                }

                AccumulateNestedFingerprint(
                    command.Fingerprint,
                    counts,
                    distinctAlgorithms,
                    ref nestedFingerprintCount,
                    ref nullNestedFingerprintCount);
            }

            foreach (McpResourceDescriptor resource in manifest.Resources)
            {
                if (resource is null)
                {
                    throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
                }

                AccumulateNestedFingerprint(
                    resource.Fingerprint,
                    counts,
                    distinctAlgorithms,
                    ref nestedFingerprintCount,
                    ref nullNestedFingerprintCount);
            }
        }

        if (nullNestedFingerprintCount > 0 && nestedFingerprintCount > 0)
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
        }

        // 8-6a re-review + DW-1349: tuple-keyed cardinality tracking avoids the literal `:` collision
        // between (algorithmId="alg", value="A:B") and (algorithmId="alg:A", value="B") while
        // preserving exact per-fingerprint nested/corpus multiplicity instead of hiding duplicates
        // behind a flat HashSet. Distinct algorithm IDs are tracked on the same pass so mixed-algorithm
        // fail-closed (D3 / D10) trips immediately after null-mix validation.
        foreach (SchemaFingerprint fingerprint in corpusFingerprints)
        {
            if (fingerprint is null
                || string.IsNullOrWhiteSpace(fingerprint.AlgorithmId)
                || string.IsNullOrWhiteSpace(fingerprint.Value))
            {
                throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
            }

            (string AlgorithmId, string Value) key = (fingerprint.AlgorithmId, fingerprint.Value);
            (int NestedCount, int CorpusCount) current = counts.TryGetValue(key, out (int NestedCount, int CorpusCount) existing)
                ? existing
                : default;
            counts[key] = (current.NestedCount, current.CorpusCount + 1);
            corpusFingerprintCount++;
            _ = distinctAlgorithms.Add(fingerprint.AlgorithmId);
        }

        if (distinctAlgorithms.Count > 1)
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
        }

        int distinctNestedFingerprintCount = 0;
        int distinctCorpusFingerprintCount = 0;
        List<SchemaFieldContract> fields = new(counts.Count);
        foreach (KeyValuePair<(string AlgorithmId, string Value), (int NestedCount, int CorpusCount)> entry in counts
            .OrderBy(pair => pair.Key.AlgorithmId, StringComparer.Ordinal)
            .ThenBy(pair => pair.Key.Value, StringComparer.Ordinal))
        {
            (int nestedCount, int corpusCount) = entry.Value;
            if (nestedCount > 0)
            {
                distinctNestedFingerprintCount++;
            }

            if (corpusCount > 0)
            {
                distinctCorpusFingerprintCount++;
            }

            fields.Add(new SchemaFieldContract(
                entry.Key.AlgorithmId + ":" + entry.Key.Value,
                "SchemaFingerprint",
                "string",
                true,
                false,
                Metadata: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["corpusCount"] = corpusCount.ToString(CultureInfo.InvariantCulture),
                    ["nestedCount"] = nestedCount.ToString(CultureInfo.InvariantCulture),
                    ["occurrenceCount"] = (nestedCount + corpusCount).ToString(CultureInfo.InvariantCulture),
                }));
        }

        return new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.AggregateMcpManifest,
            "frontcomposer://mcp/runtime-manifest",
            "frontcomposer.mcp-manifest.aggregate.v1",
            null,
            null,
            "frontcomposer://mcp/runtime-manifest",
            fields,
            [new SchemaCollectionContract("fingerprints", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["corpusFingerprintCount"] = corpusFingerprintCount.ToString(CultureInfo.InvariantCulture),
                ["distinctCorpusFingerprintCount"] = distinctCorpusFingerprintCount.ToString(CultureInfo.InvariantCulture),
                ["distinctFingerprintCount"] = fields.Count.ToString(CultureInfo.InvariantCulture),
                ["distinctNestedFingerprintCount"] = distinctNestedFingerprintCount.ToString(CultureInfo.InvariantCulture),
                ["nestedFingerprintCount"] = nestedFingerprintCount.ToString(CultureInfo.InvariantCulture),
                ["nullNestedFingerprintCount"] = nullNestedFingerprintCount.ToString(CultureInfo.InvariantCulture),
            });
    }

    private static void AccumulateNestedFingerprint(
        SchemaFingerprint? fingerprint,
        Dictionary<(string AlgorithmId, string Value), (int NestedCount, int CorpusCount)> counts,
        HashSet<string> distinctAlgorithms,
        ref int nestedFingerprintCount,
        ref int nullNestedFingerprintCount)
    {
        if (fingerprint is null)
        {
            nullNestedFingerprintCount++;
            return;
        }

        if (string.IsNullOrWhiteSpace(fingerprint.AlgorithmId) || string.IsNullOrWhiteSpace(fingerprint.Value))
        {
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
        }

        (string AlgorithmId, string Value) key = (fingerprint.AlgorithmId, fingerprint.Value);
        (int NestedCount, int CorpusCount) current = counts.TryGetValue(key, out (int NestedCount, int CorpusCount) existing)
            ? existing
            : default;
        counts[key] = (current.NestedCount + 1, current.CorpusCount);
        nestedFingerprintCount++;
        _ = distinctAlgorithms.Add(fingerprint.AlgorithmId);
    }
}
