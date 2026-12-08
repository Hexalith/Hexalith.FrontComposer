using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.FrontComposer.Mcp.Schema;

/// <summary>Compares client schema hints with descriptors supplied by the invocation paths.</summary>
/// <remarks>
/// <para>Tool admission negotiates only an exact match in the tenant- and policy-filtered command
/// catalog. The invoker falls back to this adapter only for an accepted match without an admission
/// negotiation result. Commands use the host-lifetime registry without a per-call epoch check.</para>
/// <para>The projection reader rejects malformed URIs, samples epochs, then looks up the resource.
/// A lookup miss returns unknown before the second sample. For a hit, an epoch change detected
/// by the second sample returns stale before context validation or visibility checks. Only a
/// valid context with permission to see the resource reaches negotiation. The reader rechecks
/// epochs and visibility before querying and rendering.</para>
/// <para>Keep visibility and descriptor staleness decisions in the callers. This adapter passes
/// <c>IsHiddenOrUnknown</c> and <c>IsStaleDescriptor</c> as false. It returns no result without a
/// client hint, but evaluates stale client hints normally.</para>
/// </remarks>
internal sealed class SchemaNegotiationRuntimeGate {
    private const string PackageOwner = "Hexalith.FrontComposer";
    private const string DefaultFixtureId = "baseline-known-v1";

    public static McpSchemaNegotiationResult? EvaluateResource(
        McpResourceDescriptor descriptor,
        IFrontComposerMcpAgentContextAccessor accessor,
        IServiceProvider services) {
        SchemaFingerprint? client = accessor.ClientFingerprintHint;
        if (client is null) {
            return null;
        }

        SchemaBaselineSnapshot? baseline = TryResolveBaseline(services, accessor, SchemaContractFamily.ProjectionResource);
        SchemaBaselineSnapshot server = CreateResourceSnapshot(descriptor);
        // The descriptor's emitter-stamped fingerprint is the trust anchor for byte-match against
        // the client claim; the freshly-built server snapshot drives structural snapshot
        // comparison. Algorithm divergence (e.g. descriptor stamped with Sha256SourceToolsBlobV1
        // vs server snapshot's Sha256CanonicalJsonV1) is acknowledged as a known v1 limitation
        // (D23) — clients computing a hash with the same canonicalizer as the descriptor produce
        // comparable byte-match values; cross-algorithm clients fall through to the structural
        // snapshot comparator below.
        SchemaFingerprint serverFingerprint = descriptor.Fingerprint ?? server.Fingerprint;
        return LogAndReturn(McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            client,
            serverFingerprint,
            HasTrustedBaseline: baseline is not null || descriptor.Fingerprint is not null,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server)), accessor, services);
    }

    public static McpSchemaNegotiationResult? EvaluateCommand(
        McpCommandDescriptor descriptor,
        IFrontComposerMcpAgentContextAccessor accessor,
        IServiceProvider services) {
        SchemaFingerprint? client = accessor.ClientFingerprintHint;
        if (client is null) {
            return null;
        }

        SchemaBaselineSnapshot? baseline = TryResolveBaseline(services, accessor, SchemaContractFamily.CommandTool);
        SchemaBaselineSnapshot server = CreateCommandSnapshot(descriptor);
        SchemaFingerprint serverFingerprint = descriptor.Fingerprint ?? server.Fingerprint;
        return LogAndReturn(McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            client,
            serverFingerprint,
            HasTrustedBaseline: baseline is not null || descriptor.Fingerprint is not null,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server)), accessor, services);
    }

    /// <summary>
    /// Attempts to narrow a general MCP failure category to the closed schema-failure subset.
    /// </summary>
    /// <param name="category">The general failure category to classify.</param>
    /// <param name="schemaCategory">The narrowed schema failure category when the input is a schema failure.</param>
    /// <returns><see langword="true"/> when <paramref name="category"/> is a schema failure category; otherwise, <see langword="false"/>.</returns>
    public static bool TryAsSchemaFailureCategory(
        FrontComposerMcpFailureCategory category,
        out SchemaFailureCategory schemaCategory)
    {
        switch (category)
        {
            case FrontComposerMcpFailureCategory.SchemaMismatch:
                schemaCategory = SchemaFailureCategory.SchemaMismatch;
                return true;
            case FrontComposerMcpFailureCategory.UnknownSchemaBaseline:
                schemaCategory = SchemaFailureCategory.UnknownSchemaBaseline;
                return true;
            case FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm:
                schemaCategory = SchemaFailureCategory.UnsupportedSchemaAlgorithm;
                return true;
            case FrontComposerMcpFailureCategory.UnsupportedSchema:
                schemaCategory = SchemaFailureCategory.UnsupportedSchema;
                return true;
            case FrontComposerMcpFailureCategory.SchemaIntegrityMismatch:
                schemaCategory = SchemaFailureCategory.SchemaIntegrityMismatch;
                return true;
            default:
                schemaCategory = default;
                return false;
        }
    }

    /// <summary>
    /// Converts a closed <see cref="SchemaFailureCategory"/> value back to its wire-level
    /// <see cref="FrontComposerMcpFailureCategory"/> value.
    /// </summary>
    /// <param name="category">The closed schema failure category.</param>
    /// <returns>The matching <see cref="FrontComposerMcpFailureCategory"/> value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="category"/> is not a defined member.</exception>
    public static FrontComposerMcpFailureCategory ToFailureCategory(SchemaFailureCategory category)
        => category switch
        {
            SchemaFailureCategory.SchemaMismatch => FrontComposerMcpFailureCategory.SchemaMismatch,
            SchemaFailureCategory.UnknownSchemaBaseline => FrontComposerMcpFailureCategory.UnknownSchemaBaseline,
            SchemaFailureCategory.UnsupportedSchemaAlgorithm => FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm,
            SchemaFailureCategory.UnsupportedSchema => FrontComposerMcpFailureCategory.UnsupportedSchema,
            SchemaFailureCategory.SchemaIntegrityMismatch => FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unsupported schema failure category."),
        };

    /// <summary>
    /// Attempts to build a structured schema-failure result when <paramref name="category"/>
    /// belongs to the closed schema-failure subset.
    /// </summary>
    /// <param name="category">The general failure category to narrow and map.</param>
    /// <param name="result">The structured failure result when <paramref name="category"/> is a schema failure; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a structured schema failure was produced; otherwise, <see langword="false"/>.</returns>
    public static bool TryToStructuredFailure(
        FrontComposerMcpFailureCategory category,
        [NotNullWhen(true)] out FrontComposerMcpResult? result)
    {
        if (TryAsSchemaFailureCategory(category, out SchemaFailureCategory schemaCategory))
        {
            result = ToStructuredFailure(schemaCategory);
            return true;
        }

        result = null;
        return false;
    }

    /// <summary>
    /// Attempts to build a structured schema-failure JSON payload when <paramref name="category"/>
    /// belongs to the closed schema-failure subset.
    /// </summary>
    /// <param name="category">The general failure category to narrow and map.</param>
    /// <param name="payload">The structured failure payload when <paramref name="category"/> is a schema failure; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a structured schema failure payload was produced; otherwise, <see langword="false"/>.</returns>
    public static bool TryBuildStructuredFailure(
        FrontComposerMcpFailureCategory category,
        [NotNullWhen(true)] out JsonObject? payload)
    {
        if (TryAsSchemaFailureCategory(category, out SchemaFailureCategory schemaCategory))
        {
            payload = BuildStructuredFailure(schemaCategory);
            return true;
        }

        payload = null;
        return false;
    }

    /// <summary>
    /// Builds a structured <see cref="FrontComposerMcpResult"/> for a closed schema failure category.
    /// </summary>
    /// <param name="category">The schema failure category.</param>
    /// <returns>A failure result containing the sanitized text and structured payload.</returns>
    public static FrontComposerMcpResult ToStructuredFailure(SchemaFailureCategory category)
    {
        SchemaFailureContract contract = MapSchemaFailure(category);
        return FrontComposerMcpResult.Failure(
            ToFailureCategory(category),
            contract.SafeText,
            BuildStructuredPayload(contract));
    }

    /// <summary>
    /// Builds the structured JSON failure payload for a closed schema failure category.
    /// </summary>
    /// <param name="category">The schema failure category.</param>
    /// <returns>The structured failure JSON payload.</returns>
    public static JsonObject BuildStructuredFailure(SchemaFailureCategory category)
        => BuildStructuredPayload(MapSchemaFailure(category));

    private static JsonObject BuildStructuredPayload(SchemaFailureContract contract)
        => new()
        {
            ["category"] = contract.AgentCategory,
            ["message"] = contract.SafeText,
            ["docsCode"] = contract.DocsCode,
            ["retryable"] = contract.Retryable,
            ["refreshResources"] = contract.RefreshResources,
            ["isHiddenEquivalent"] = false,
        };

    // 8-6a review M4: align command/tool schema-failure payload with the projection mapper's
    // shape (include `message`, drop hardcoded retryable=false). Per-category retryable mirrors
    // the projection mapper's table — keep the surfaces consistent so agents see the same
    // remediation cues regardless of whether the call hit a projection read or a command/tool
    // dispatch path.
    // DW-1371: narrowing the parameter type to SchemaFailureCategory makes passing non-schema
    // categories such as DownstreamFailed a compile-time error instead of throwing at runtime
    // and collapsing through an outer catch.
    private static SchemaFailureContract MapSchemaFailure(SchemaFailureCategory category)
        => category switch
        {
            SchemaFailureCategory.SchemaMismatch => new(
                "schema-mismatch",
                "Schema is not compatible with the client manifest. Refresh schema metadata and retry.",
                "HFC-SCHEMA-MISMATCH",
                Retryable: false,
                RefreshResources: false),
            SchemaFailureCategory.UnknownSchemaBaseline => new(
                "schema-unavailable",
                "Schema baseline is unavailable. Refresh schema metadata or contact the host maintainer.",
                "HFC-SCHEMA-UNKNOWN-BASELINE",
                Retryable: false,
                RefreshResources: false),
            SchemaFailureCategory.UnsupportedSchemaAlgorithm => new(
                "unsupported-schema-fingerprint",
                "Schema fingerprint algorithm is not supported by this server.",
                "HFC-SCHEMA-UNSUPPORTED-ALGORITHM",
                Retryable: false,
                RefreshResources: false),
            // C4 (Group D / chunk-2 re-review): SchemaNegotiation maps the UnknownClientVersion
            // arm to UnsupportedSchema; distinct agent category from UnsupportedSchemaAlgorithm
            // so agents can branch between "your schema version is unknown" and "your fingerprint
            // algorithm is unsupported".
            SchemaFailureCategory.UnsupportedSchema => new(
                "unsupported-schema-version",
                "Schema version declared by the client is not supported by this server.",
                "HFC-SCHEMA-UNSUPPORTED-VERSION",
                Retryable: false,
                RefreshResources: false),
            SchemaFailureCategory.SchemaIntegrityMismatch => new(
                "schema-unavailable",
                "Schema metadata failed an integrity check.",
                "HFC-SCHEMA-INTEGRITY-MISMATCH",
                Retryable: false,
                RefreshResources: false),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unsupported schema failure category."),
        };

    private sealed record SchemaFailureContract(
        string AgentCategory,
        string SafeText,
        string DocsCode,
        bool Retryable,
        bool RefreshResources);

    private static McpSchemaNegotiationResult LogAndReturn(
        McpSchemaNegotiationResult result,
        IFrontComposerMcpAgentContextAccessor accessor,
        IServiceProvider services) {
        if (result.Kind == McpSchemaNegotiationResultKind.Exact) {
            return result;
        }

        // C-2-new (chunk 2 re-review): prefer the request-scoped provider so per-request log
        // enrichers (correlation id, tenant id, etc.) attach to the structured-log entry.
        // Mirrors `TryResolveBaseline`'s scoping convention. Falls back to the captured
        // `services` only when no request scope is available (non-HTTP host, tests).
        IServiceProvider scope = accessor.RequestServices ?? services;
        ILogger<SchemaNegotiationRuntimeGate> logger =
            scope.GetService<ILogger<SchemaNegotiationRuntimeGate>>()
            ?? NullLogger<SchemaNegotiationRuntimeGate>.Instance;

        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger,
            result.AgentCategory,
            result.MessageKey,
            result.DocsCode,
            result.Kind);
        return result;
    }

    private static SchemaBaselineSnapshot? TryResolveBaseline(
        IServiceProvider services,
        IFrontComposerMcpAgentContextAccessor accessor,
        SchemaContractFamily family) {
        // 8-6a re-review: a request scope captured in `accessor.RequestServices` may already
        // be disposed by the time an async continuation runs. Treat ObjectDisposedException as
        // "no baseline available" rather than letting it bubble up and masquerade as a generic
        // DownstreamFailed in the outer catch.
        IServiceProvider providerScope = accessor.RequestServices ?? services;
        try {
            ISchemaBaselineProvider? provider = providerScope.GetService<ISchemaBaselineProvider>();
            return provider is not null
                && provider.TryResolve(family, PackageOwner, DefaultFixtureId, out SchemaBaselineSnapshot? snapshot)
                ? snapshot
                : null;
        }
        catch (ObjectDisposedException) {
            return null;
        }
    }

    private static SchemaBaselineSnapshot CreateResourceSnapshot(McpResourceDescriptor descriptor) {
        SchemaContractDocument document = new(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            descriptor.ProtocolUri,
            "frontcomposer.projection-resource.v1",
            descriptor.BoundedContext,
            descriptor.ProjectionTypeName,
            descriptor.ProtocolUri,
            descriptor.Fields.Select(ToField).ToArray(),
            [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string> {
                ["renderStrategy"] = descriptor.RenderStrategy.ToString(),
            });
        return Snapshot(document, SchemaContractFamily.ProjectionResource);
    }

    private static SchemaBaselineSnapshot CreateCommandSnapshot(McpCommandDescriptor descriptor) {
        // 8-6a re-review: legacy descriptors (older 8-6 emissions) may carry a null
        // DerivablePropertyNames; treat absence as "no derivable properties" rather than NREing.
        // Also align casing semantics with FrontComposerMcpCommandInvoker.SpoofedDerivableNames
        // (OrdinalIgnoreCase) so a descriptor declaring `TenantId` and a parameter named
        // `tenantid` produce a consistent canonical document across both layers.
        IReadOnlyCollection<string> derivable = descriptor.DerivablePropertyNames ?? Array.Empty<string>();
        SchemaContractDocument document = new(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.CommandTool,
            descriptor.ProtocolName,
            "frontcomposer.command-tool.v1",
            descriptor.BoundedContext,
            descriptor.CommandTypeName,
            descriptor.ProtocolName,
            descriptor.Parameters
                .Where(parameter => !derivable.Contains(parameter.Name, StringComparer.OrdinalIgnoreCase))
                .Select(ToField)
                .ToArray(),
            [new SchemaCollectionContract("parameters", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string>());
        return Snapshot(document, SchemaContractFamily.CommandTool);
    }

    private static SchemaBaselineSnapshot Snapshot(
        SchemaContractDocument document,
        SchemaContractFamily family) {
        SchemaCanonicalPayload payload = CanonicalSchemaMaterial.CreatePayload(document);
        return new SchemaBaselineSnapshot(
            new SchemaBaselineProvenance(
                family,
                document.ContractSchemaVersion,
                payload.Fingerprint.AlgorithmId,
                PackageOwner,
                DefaultFixtureId,
                requiresMigrationGuide: false,
                payload.Fingerprint.CanonicalizerVersion,
                payload.Fingerprint.TestVectorId),
            payload.Document,
            payload.Fingerprint);
    }

    private static SchemaFieldContract ToField(McpParameterDescriptor parameter)
        => new(
            parameter.Name,
            parameter.TypeName,
            parameter.JsonType,
            parameter.IsRequired,
            parameter.IsNullable,
            parameter.Title,
            parameter.Description,
            parameter.EnumValues);
}
