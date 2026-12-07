using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Schema;
using Hexalith.FrontComposer.Mcp.Tests.Invocation;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

public sealed class SchemaNegotiationTests {
    private static readonly SchemaFingerprint Server = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
    private static readonly SchemaFingerprint Client = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));

    [Fact]
    public void Negotiate_HiddenAndStalePrecedenceWinBeforeSchemaMismatch() {
        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: true,
                IsStaleDescriptor: true,
                Client,
                Server,
                HasTrustedBaseline: false,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: true))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.HiddenOrUnknown);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: true,
                Client,
                Server,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.StaleDescriptor);
    }

    [Fact]
    public void Negotiate_UnsupportedAlgorithm_DoesNotCompareHashStrings() {
        var unsupported = new SchemaFingerprint("frontcomposer.schema.sha512.future", Server.Value);

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            unsupported,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: true,
            HasSchemaIntegrityMismatch: false));

        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.UnsupportedAlgorithm);
        result.AllowsSideEffects.ShouldBeFalse();
        result.AgentCategory.ShouldBe("unsupported-schema-fingerprint");
    }

    [Fact]
    public void Negotiate_SameValueDifferentSupportedAlgorithm_IsNotExact() {
        SchemaFingerprint sourceToolsClient = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, Server.Value);

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            sourceToolsClient,
            Server,
            HasTrustedBaseline: false,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false));

        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.UnknownServerBaseline);
        result.AllowsSideEffects.ShouldBeFalse();
        // 11-5 review P6 / D6: pin the public wire-contract category and message key so a
        // future change that collapses different schema failures into a generic "schema-
        // mismatch" agent category surfaces here. AC11 requires consistent naming or an
        // explicit compatibility decision; a silent rename is forbidden.
        result.AgentCategory.ShouldBe("schema-unavailable");
        result.MessageKey.ShouldBe("schema.baseline.unknown");
        result.FailureCategory.ShouldBe(FrontComposerMcpFailureCategory.UnknownSchemaBaseline);
    }

    [Fact]
    public void Negotiate_CompatibleAdditive_AllowsOnlyAdmittedPath() {
        // 8-6a review M1: the legacy `HasCompatibleAdditiveDrift` bool is now ignored per AC6;
        // additive compatibility must be derived from baseline+server snapshot inputs through
        // the analyzer. Build a baseline with one required field and a server snapshot that adds
        // an optional field — analyzer classifies the diff as AdditiveCompatible.
        SchemaBaselineSnapshot baseline = BuildSnapshot(
            fingerprintValue: new string('a', 64),
            fields: [new SchemaFieldContract("Number", "Int32", "integer", true, false)]);
        SchemaBaselineSnapshot server = BuildSnapshot(
            fingerprintValue: new string('b', 64),
            fields: [
                new SchemaFieldContract("Number", "Int32", "integer", true, false),
                new SchemaFieldContract("Note", "String", "string", false, true),
            ]);

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            Client,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server));

        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        result.AllowsSideEffects.ShouldBeTrue();
        result.AgentCategory.ShouldBe("schema-compatible-additive");
        result.MessageKey.ShouldBe("schema.compatible-additive");
        result.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-ADDITIVE");
    }

    [Fact]
    public void Negotiate_CompatibleWarning_AllowsSideEffects_WithWarningClassification() {
        SchemaBaselineSnapshot baseline = BuildSnapshot(
            fingerprintValue: new string('a', 64),
            fields: [
                new SchemaFieldContract(
                    "Status",
                    "String",
                    "string",
                    true,
                    false,
                    EnumValues: ["Pending", "Paid"]),
            ]);
        SchemaBaselineSnapshot server = BuildSnapshot(
            fingerprintValue: new string('b', 64),
            fields: [
                new SchemaFieldContract(
                    "Status",
                    "String",
                    "string",
                    true,
                    false,
                    EnumValues: ["Pending", "Paid", "Canceled"]),
            ]);

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            Client,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server));

        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleWarning);
        result.AllowsSideEffects.ShouldBeTrue();
        result.AgentCategory.ShouldBe("schema-compatible-warning");
        result.MessageKey.ShouldBe("schema.compatible-warning");
        result.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-WARNING");
    }

    /// <summary>
    /// Verifies that <see cref="McpSchemaNegotiator.GetDecisionTags"/> assigns distinct agent categories
    /// to <see cref="McpSchemaNegotiationResultKind.CompatibleAdditive"/> and
    /// <see cref="McpSchemaNegotiationResultKind.CompatibleWarning"/> so agents can branch on them directly.
    /// </summary>
    [Fact]
    public void GetDecisionTags_CompatibleAdditiveAndCompatibleWarning_ReturnDistinctAgentCategories()
    {
        (string AgentCategory, string MessageKey, string DocsCode) additiveTags =
            McpSchemaNegotiator.GetDecisionTags(McpSchemaNegotiationResultKind.CompatibleAdditive);
        (string AgentCategory, string MessageKey, string DocsCode) warningTags =
            McpSchemaNegotiator.GetDecisionTags(McpSchemaNegotiationResultKind.CompatibleWarning);

        additiveTags.AgentCategory.ShouldBe("schema-compatible-additive");
        additiveTags.MessageKey.ShouldBe("schema.compatible-additive");
        additiveTags.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-ADDITIVE");

        warningTags.AgentCategory.ShouldBe("schema-compatible-warning");
        warningTags.MessageKey.ShouldBe("schema.compatible-warning");
        warningTags.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-WARNING");

        additiveTags.AgentCategory.ShouldNotBe(warningTags.AgentCategory);
        additiveTags.MessageKey.ShouldNotBe(warningTags.MessageKey);
        additiveTags.DocsCode.ShouldNotBe(warningTags.DocsCode);
    }

    /// <summary>
    /// Verifies end-to-end negotiation returns distinct agent categories for additive-only drift
    /// versus warning-level drift while admitting side effects for both.
    /// </summary>
    [Fact]
    public void Negotiate_CompatibleAdditiveAndCompatibleWarning_ReturnDistinctAgentCategories()
    {
        SchemaBaselineSnapshot additiveBaseline = BuildSnapshot(
            fingerprintValue: new string('a', 64),
            fields: [new SchemaFieldContract("Number", "Int32", "integer", true, false)]);
        SchemaBaselineSnapshot additiveServer = BuildSnapshot(
            fingerprintValue: new string('b', 64),
            fields: [
                new SchemaFieldContract("Number", "Int32", "integer", true, false),
                new SchemaFieldContract("Note", "String", "string", false, true),
            ]);
        SchemaBaselineSnapshot warningBaseline = BuildSnapshot(
            fingerprintValue: new string('c', 64),
            fields: [
                new SchemaFieldContract(
                    "Status",
                    "String",
                    "string",
                    true,
                    false,
                    EnumValues: ["Pending", "Paid"]),
            ]);
        SchemaBaselineSnapshot warningServer = BuildSnapshot(
            fingerprintValue: new string('d', 64),
            fields: [
                new SchemaFieldContract(
                    "Status",
                    "String",
                    "string",
                    true,
                    false,
                    EnumValues: ["Pending", "Paid", "Canceled"]),
            ]);

        McpSchemaNegotiationResult additiveResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            Client,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: additiveBaseline,
            Server: additiveServer));
        McpSchemaNegotiationResult warningResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            Client,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: warningBaseline,
            Server: warningServer));

        additiveResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        additiveResult.FailureCategory.ShouldBe(FrontComposerMcpFailureCategory.None);
        additiveResult.AllowsSideEffects.ShouldBeTrue();
        additiveResult.AgentCategory.ShouldBe("schema-compatible-additive");
        additiveResult.MessageKey.ShouldBe("schema.compatible-additive");
        additiveResult.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-ADDITIVE");

        warningResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleWarning);
        warningResult.FailureCategory.ShouldBe(FrontComposerMcpFailureCategory.None);
        warningResult.AllowsSideEffects.ShouldBeTrue();
        warningResult.AgentCategory.ShouldBe("schema-compatible-warning");
        warningResult.MessageKey.ShouldBe("schema.compatible-warning");
        warningResult.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-WARNING");

        additiveResult.AgentCategory.ShouldNotBe(warningResult.AgentCategory);
    }

    /// <summary>
    /// Verifies the runtime negotiation gate emits distinct agent categories and structured log fields
    /// for additive-only versus warning-level resource drift.
    /// </summary>
    [Fact]
    public void RuntimeGate_EvaluateResource_DistinguishesCompatibleAdditiveFromCompatibleWarning()
    {
        const string Uri = "frontcomposer://Billing/projections/InvoiceProjection";

        McpResourceDescriptor additiveDescriptor = new(
            Uri,
            "InvoiceProjection",
            "Billing.InvoiceProjection",
            "Billing",
            "Invoices",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("Memo", "String", "string", false, true, "Memo", null, [], false),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            Fingerprint: Server);
        InvocationSchemaBaselineProvider additiveBaseline = new(new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            Uri,
            "frontcomposer.projection-resource.v1",
            "Billing",
            "Billing.InvoiceProjection",
            Uri,
            [new SchemaFieldContract("Number", "String", "string", true, false, "Number")],
            [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string> { ["renderStrategy"] = nameof(McpProjectionRenderStrategy.Default) }));

        McpResourceDescriptor warningDescriptor = new(
            Uri,
            "InvoiceProjection",
            "Billing.InvoiceProjection",
            "Billing",
            "Invoices",
            null,
            [
                new McpParameterDescriptor("Status", "String", "string", true, false, "Status", null, ["Pending", "Paid", "Canceled"], false),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            Fingerprint: Server);
        InvocationSchemaBaselineProvider warningBaseline = new(new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            Uri,
            "frontcomposer.projection-resource.v1",
            "Billing",
            "Billing.InvoiceProjection",
            Uri,
            [new SchemaFieldContract("Status", "String", "string", true, false, "Status", EnumValues: ["Pending", "Paid"])],
            [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string> { ["renderStrategy"] = nameof(McpProjectionRenderStrategy.Default) }));

        (McpSchemaNegotiationResult additiveResult, CapturedLogEntry additiveLog) =
            EvaluateResourceThroughRuntimeGate(additiveDescriptor, additiveBaseline);
        (McpSchemaNegotiationResult warningResult, CapturedLogEntry warningLog) =
            EvaluateResourceThroughRuntimeGate(warningDescriptor, warningBaseline);

        additiveResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        additiveResult.AllowsSideEffects.ShouldBeTrue();
        additiveResult.AgentCategory.ShouldBe("schema-compatible-additive");
        additiveResult.MessageKey.ShouldBe("schema.compatible-additive");
        additiveResult.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-ADDITIVE");
        additiveLog.State["Category"].ShouldBe("schema-compatible-additive");
        additiveLog.State["MessageKey"].ShouldBe("schema.compatible-additive");
        additiveLog.State["DocsCode"].ShouldBe("HFC-SCHEMA-COMPATIBLE-ADDITIVE");
        additiveLog.State["DecisionKind"].ShouldBe("CompatibleAdditive");

        warningResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleWarning);
        warningResult.AllowsSideEffects.ShouldBeTrue();
        warningResult.AgentCategory.ShouldBe("schema-compatible-warning");
        warningResult.MessageKey.ShouldBe("schema.compatible-warning");
        warningResult.DocsCode.ShouldBe("HFC-SCHEMA-COMPATIBLE-WARNING");
        warningLog.State["Category"].ShouldBe("schema-compatible-warning");
        warningLog.State["MessageKey"].ShouldBe("schema.compatible-warning");
        warningLog.State["DocsCode"].ShouldBe("HFC-SCHEMA-COMPATIBLE-WARNING");
        warningLog.State["DecisionKind"].ShouldBe("CompatibleWarning");

        additiveResult.AgentCategory.ShouldNotBe(warningResult.AgentCategory);
    }

    private static (McpSchemaNegotiationResult Result, CapturedLogEntry LogEntry) EvaluateResourceThroughRuntimeGate(
        McpResourceDescriptor descriptor,
        InvocationSchemaBaselineProvider baseline)
    {
        CapturingLogger<SchemaNegotiationRuntimeGate> logger = new();
        ServiceCollection services = [];
        _ = services.AddSingleton<ISchemaBaselineProvider>(baseline);
        _ = services.AddSingleton<ILogger<SchemaNegotiationRuntimeGate>>(logger);
        using ServiceProvider provider = services.BuildServiceProvider();

        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.ClientFingerprintHint.Returns(baseline.Fingerprint);
        _ = accessor.RequestServices.Returns((IServiceProvider?)null);

        McpSchemaNegotiationResult result = SchemaNegotiationRuntimeGate
            .EvaluateResource(descriptor, accessor, provider)
            .ShouldNotBeNull();
        return (result, logger.Entries.ShouldHaveSingleItem());
    }

    private static SchemaBaselineSnapshot BuildSnapshot(string fingerprintValue, IReadOnlyList<SchemaFieldContract> fields)
        => new(
            new SchemaBaselineProvenance(
                SchemaContractFamily.ProjectionResource,
                "frontcomposer.projection-resource.v1",
                SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
                "Hexalith.FrontComposer",
                "test-vector",
                requiresMigrationGuide: false),
            new SchemaContractDocument(
                "frontcomposer.schema.contract.v1",
                SchemaContractFamily.ProjectionResource,
                "frontcomposer://test/baseline",
                "frontcomposer.projection-resource.v1",
                "Hexalith",
                "Hexalith.FrontComposer.Test",
                "frontcomposer://test/baseline",
                fields,
                [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
                new Dictionary<string, string>()),
            new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, fingerprintValue));

    [Fact]
    public void Negotiate_IncompatibleBlocksSideEffects() {
        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            Client,
            Server,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false));

        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.Incompatible);
        result.AllowsSideEffects.ShouldBeFalse();
        result.FailureCategory.ShouldBe(FrontComposerMcpFailureCategory.SchemaMismatch);
    }
}
