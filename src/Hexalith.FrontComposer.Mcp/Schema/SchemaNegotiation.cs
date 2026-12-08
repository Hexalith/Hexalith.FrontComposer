using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Schema.Diagnostics;

namespace Hexalith.FrontComposer.Mcp.Schema;

public enum McpSchemaNegotiationResultKind {
    Exact,
    CompatibleAdditive,
    CompatibleWarning,
    Incompatible,
    UnknownClientVersion,
    UnknownServerBaseline,
    HiddenOrUnknown,
    StaleDescriptor,
    UnsupportedAlgorithm,
    Unavailable,
    SchemaIntegrityMismatch,
}

public sealed record McpSchemaNegotiationInput(
    bool IsHiddenOrUnknown,
    bool IsStaleDescriptor,
    SchemaFingerprint? ClientFingerprint,
    SchemaFingerprint? ServerFingerprint,
    bool HasTrustedBaseline,
    [property: Obsolete("HasCompatibleAdditiveDrift replaced by Baseline and Server in v0.2. See HFC4001. Removed in v0.4.", DiagnosticId = "HFC4001", UrlFormat = "https://hexalith.github.io/FrontComposer/diagnostics/{0}")]
    bool HasCompatibleAdditiveDrift,
    bool HasSchemaIntegrityMismatch,
    SchemaBaselineSnapshot? Baseline = null,
    SchemaBaselineSnapshot? Server = null);

public sealed record McpSchemaNegotiationResult(
    McpSchemaNegotiationResultKind Kind,
    FrontComposerMcpFailureCategory FailureCategory,
    string AgentCategory,
    string MessageKey,
    string DocsCode,
    bool AllowsSideEffects);

public static class McpSchemaNegotiator {
    /// <summary>
    /// Algorithm identifiers the negotiator accepts. The runtime trusts emitter-supplied
    /// fingerprints (it never recomputes them), so accepting both the runtime canonical-JSON
    /// algorithm and the SourceTools build-time text-blob algorithm is safe in v1. Per D23.
    /// </summary>
    private static readonly HashSet<string> SupportedAlgorithms = new(StringComparer.Ordinal) {
        SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
        SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1,
    };

    public static McpSchemaNegotiationResult Negotiate(McpSchemaNegotiationInput input) {
        ArgumentNullException.ThrowIfNull(input);

        // Precedence (per Negotiation Precedence section in story 8-6):
        // 1. Hidden/unknown equivalence (Story 8-2 hidden-resource oracle defense)
        // 2. Stale descriptor
        // 3. Schema integrity mismatch (P-42: integrity corruption is more actionable than
        //    "baseline missing", and integrity is a server-side authoritative check)
        // 4. Algorithm support (P-41: gate algorithm compatibility before we look at client
        //    versions, so an unsupported algorithm is never reported as "unknown client")
        // 5. Server fingerprint presence (P-13: missing server fingerprint is a distinct
        //    UnknownServerBaseline classification, not an algorithm error)
        // 6. Client fingerprint presence/value (P-14: both sides validated for null/whitespace)
        // 7. Trusted baseline available (with P-40 short-circuit on byte-identical hashes)
        // 8. Exact / compatible-additive / incompatible classification

        if (input.IsHiddenOrUnknown) {
            return Result(
                McpSchemaNegotiationResultKind.HiddenOrUnknown,
                FrontComposerMcpFailureCategory.UnknownResource,
                false);
        }

        if (input.IsStaleDescriptor) {
            return Result(
                McpSchemaNegotiationResultKind.StaleDescriptor,
                FrontComposerMcpFailureCategory.StaleDescriptor,
                false);
        }

        // P-42: integrity check before baseline-availability so a partial-manifest corruption
        // produces actionable "integrity-mismatch" remediation rather than "missing baseline".
        if (input.HasSchemaIntegrityMismatch) {
            return Result(
                McpSchemaNegotiationResultKind.SchemaIntegrityMismatch,
                FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
                false);
        }

        // P-13: server fingerprint absence is distinct from unsupported algorithm; report it
        // as UnknownServerBaseline so operators are pointed at "ship a baseline" rather than
        // "fix algorithm".
        if (input.ServerFingerprint is null || string.IsNullOrWhiteSpace(input.ServerFingerprint.Value)) {
            return Result(
                McpSchemaNegotiationResultKind.UnknownServerBaseline,
                FrontComposerMcpFailureCategory.UnknownSchemaBaseline,
                false);
        }

        // P-41: algorithm support gate before client-fingerprint-null check so a malformed
        // algorithm id against any request is classified deterministically.
        if (!SupportedAlgorithms.Contains(input.ServerFingerprint.AlgorithmId ?? string.Empty)) {
            return Result(
                McpSchemaNegotiationResultKind.UnsupportedAlgorithm,
                FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm,
                false);
        }

        if (input.ClientFingerprint is null || string.IsNullOrWhiteSpace(input.ClientFingerprint.Value)) {
            return Result(
                McpSchemaNegotiationResultKind.UnknownClientVersion,
                FrontComposerMcpFailureCategory.UnsupportedSchema,
                false);
        }

        if (!SupportedAlgorithms.Contains(input.ClientFingerprint.AlgorithmId ?? string.Empty)) {
            return Result(
                McpSchemaNegotiationResultKind.UnsupportedAlgorithm,
                FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm,
                false);
        }

        // P-40: byte-identical hashes can short-circuit the baseline-trust check. A redeploy
        // of identical schema after baseline-store wipe should not lock callers out of side
        // effects — the structural truth is in the matching hash. When snapshots ARE present
        // (Baseline + Server both non-null) the analyzer's structural decision is the more
        // authoritative answer; the hash short-circuit fires below only when no snapshot
        // decision is available.
        bool hashesMatch = string.Equals(input.ClientFingerprint.AlgorithmId, input.ServerFingerprint.AlgorithmId, StringComparison.Ordinal)
            && string.Equals(input.ClientFingerprint.Value, input.ServerFingerprint.Value, StringComparison.Ordinal);

        if (!input.HasTrustedBaseline && !hashesMatch) {
            return Result(
                McpSchemaNegotiationResultKind.UnknownServerBaseline,
                FrontComposerMcpFailureCategory.UnknownSchemaBaseline,
                false);
        }

        SchemaCompatibilityDecision? snapshotDecision = CompareSnapshots(input);
        if (snapshotDecision is SchemaCompatibilityDecision.UnsupportedAlgorithm) {
            return Result(
                McpSchemaNegotiationResultKind.UnsupportedAlgorithm,
                FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm,
                false);
        }

        if (snapshotDecision is SchemaCompatibilityDecision.Unknown) {
            // 8-6a re-review: this branch is reached only when both Baseline and Server snapshots
            // are non-null, so Unknown cannot mean "server baseline missing". It means the analyzer
            // could not classify additive vs breaking. Treat as Incompatible (fail-closed) rather
            // than mis-categorising as UnknownServerBaseline which implies operator-level fix.
            return Result(
                McpSchemaNegotiationResultKind.Incompatible,
                FrontComposerMcpFailureCategory.SchemaMismatch,
                false);
        }

        if (snapshotDecision is SchemaCompatibilityDecision.Exact) {
            return Result(
                McpSchemaNegotiationResultKind.Exact,
                FrontComposerMcpFailureCategory.None,
                true);
        }

        if (hashesMatch && snapshotDecision is null) {
            return Result(
                McpSchemaNegotiationResultKind.Exact,
                FrontComposerMcpFailureCategory.None,
                true);
        }

        // Per Story 8-6a AC6 ("HasCompatibleAdditiveDrift is removed (or marked [Obsolete]
        // and ignored) and replaced by Baseline / Server snapshot inputs"): the legacy bool is
        // no longer consulted — when snapshots are absent the negotiator cannot prove additive
        // compatibility and falls through to Incompatible classification below.
        if (snapshotDecision is SchemaCompatibilityDecision.CompatibleWarning) {
            return Result(
                McpSchemaNegotiationResultKind.CompatibleWarning,
                FrontComposerMcpFailureCategory.None,
                true);
        }

        if (snapshotDecision is SchemaCompatibilityDecision.AdditiveCompatible) {
            return Result(
                McpSchemaNegotiationResultKind.CompatibleAdditive,
                FrontComposerMcpFailureCategory.None,
                true);
        }

        return Result(
            McpSchemaNegotiationResultKind.Incompatible,
            FrontComposerMcpFailureCategory.SchemaMismatch,
            false);
    }

    private static SchemaCompatibilityDecision? CompareSnapshots(McpSchemaNegotiationInput input) {
        // DW-827: fail closed upfront on any snapshot carrying an unsupported or missing
        // provenance or fingerprint algorithm before delegating to SchemaMigrationDeltaAnalyzer.
        if ((input.Baseline is not null && !HasSupportedSnapshotAlgorithms(input.Baseline))
            || (input.Server is not null && !HasSupportedSnapshotAlgorithms(input.Server))) {
            return SchemaCompatibilityDecision.UnsupportedAlgorithm;
        }

        if (input.Baseline is null || input.Server is null) {
            return null;
        }

        SchemaMigrationDeltaResult delta = SchemaMigrationDeltaAnalyzer.Compare(input.Baseline, input.Server);
        return delta.Decision;
    }

    private static bool HasSupportedSnapshotAlgorithms(SchemaBaselineSnapshot snapshot)
        => IsSupportedSnapshotAlgorithm(snapshot.Provenance?.FingerprintAlgorithm)
            && IsSupportedSnapshotAlgorithm(snapshot.Fingerprint?.AlgorithmId);

    private static bool IsSupportedSnapshotAlgorithm(string? algorithmId)
        => algorithmId is not null && SupportedAlgorithms.Contains(algorithmId.Trim());

    /// <summary>Gets the fixed protocol tags for the decision kind, also used to bound log fields.</summary>
    /// <param name="kind">The schema negotiation decision.</param>
    /// <returns>The canonical tags or fixed unknown labels when the kind has no tags.</returns>
    internal static (string AgentCategory, string MessageKey, string DocsCode) GetDecisionTags(
        McpSchemaNegotiationResultKind kind) =>
        kind switch {
            McpSchemaNegotiationResultKind.HiddenOrUnknown =>
                ("unknown_resource", "schema.hidden-or-unknown", "HFC-MCP-UNKNOWN-RESOURCE"),
            McpSchemaNegotiationResultKind.StaleDescriptor =>
                ("projection_unavailable", "schema.stale-descriptor", "HFC-MCP-STALE-DESCRIPTOR"),
            McpSchemaNegotiationResultKind.SchemaIntegrityMismatch =>
                ("schema-unavailable", "schema.integrity-mismatch", "HFC-SCHEMA-INTEGRITY-MISMATCH"),
            McpSchemaNegotiationResultKind.UnknownServerBaseline =>
                ("schema-unavailable", "schema.baseline.unknown", "HFC-SCHEMA-UNKNOWN-BASELINE"),
            McpSchemaNegotiationResultKind.UnsupportedAlgorithm =>
                ("unsupported-schema-fingerprint", "schema.algorithm.unsupported", "HFC-SCHEMA-UNSUPPORTED-ALGORITHM"),
            McpSchemaNegotiationResultKind.UnknownClientVersion =>
                ("unknown-version", "schema.client-version.unknown", "HFC-SCHEMA-UNKNOWN-CLIENT"),
            McpSchemaNegotiationResultKind.Incompatible =>
                ("schema-mismatch", "schema.incompatible", "HFC-SCHEMA-MISMATCH"),
            McpSchemaNegotiationResultKind.Exact =>
                ("schema-exact", "schema.exact", "HFC-SCHEMA-EXACT"),
            McpSchemaNegotiationResultKind.CompatibleWarning =>
                ("schema-compatible-warning", "schema.compatible-warning", "HFC-SCHEMA-COMPATIBLE-WARNING"),
            McpSchemaNegotiationResultKind.CompatibleAdditive =>
                ("schema-compatible-additive", "schema.compatible-additive", "HFC-SCHEMA-COMPATIBLE-ADDITIVE"),
            _ => ("unknown", "unknown", "unknown"),
        };

    private static McpSchemaNegotiationResult Result(
        McpSchemaNegotiationResultKind kind,
        FrontComposerMcpFailureCategory category,
        bool allowsSideEffects) {
        (string agentCategory, string messageKey, string docsCode) = GetDecisionTags(kind);
        return new(kind, category, agentCategory, messageKey, docsCode, allowsSideEffects);
    }
}
