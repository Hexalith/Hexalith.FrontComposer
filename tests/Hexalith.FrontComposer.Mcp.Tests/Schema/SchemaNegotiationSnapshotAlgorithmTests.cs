using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Schema;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

/// <summary>
/// Verifies upfront <c>SupportedAlgorithms</c> defense-in-depth validation on the schema
/// negotiation snapshot path in <see cref="McpSchemaNegotiator"/> and
/// <see cref="SchemaNegotiationRuntimeGate"/> (DW-827).
/// </summary>
public sealed class SchemaNegotiationSnapshotAlgorithmTests
{
    private const string PackageOwner = "Hexalith.FrontComposer";
    private const string DefaultFixtureId = "baseline-known-v1";
    private const string UnsupportedAlgorithmId = "frontcomposer.schema.sha512.future";

    private static readonly SchemaFingerprint ValidServerFingerprint = new(
        SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
        new string('a', 64));

    private static readonly SchemaFingerprint ValidClientFingerprint = new(
        SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
        new string('b', 64));

    /// <summary>
    /// Provides invalid, blank, internal-whitespace, case-mismatched, and unsupported algorithm
    /// identifiers that must fail closed on snapshot provenance and fingerprint fields.
    /// </summary>
    /// <returns>The test cases for unsupported snapshot algorithm identifiers.</returns>
    public static TheoryData<string?> UnsupportedAlgorithms()
        =>
        [
            (string?)null,
            string.Empty,
            "   ",
            "\t\r\n",
            UnsupportedAlgorithmId,
            "  " + UnsupportedAlgorithmId + "  ",
            "frontcomposer.schema.sha256. canonical-json.v1",
            "frontcomposer.schema.sha256.canonical-json.v1 extra",
            "FRONTCOMPOSER.SCHEMA.SHA256.CANONICAL-JSON.V1",
        ];

    /// <summary>
    /// Provides whitespace-padded supported algorithm identifiers that must normalize cleanly via
    /// trimming without triggering false unsupported-algorithm rejections (DW-1362 parity).
    /// </summary>
    /// <returns>The test cases for whitespace-padded supported algorithms.</returns>
    public static TheoryData<string> PaddedSupportedAlgorithms()
        =>
        [
            "  " + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "  ",
            "\t" + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "\r\n",
            " " + SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1 + "\n",
        ];

    /// <summary>
    /// Verifies that a baseline snapshot carrying an unsupported or malformed
    /// <see cref="SchemaBaselineProvenance.FingerprintAlgorithm"/> fails closed as
    /// <see cref="McpSchemaNegotiationResultKind.UnsupportedAlgorithm"/> even when top-level
    /// client and server fingerprints match.
    /// </summary>
    /// <param name="invalidAlgorithm">The invalid or unsupported provenance algorithm identifier.</param>
    [Theory]
    [MemberData(nameof(UnsupportedAlgorithms))]
    public void NegotiateRejectsBaselineWithUnsupportedProvenanceAlgorithm(string? invalidAlgorithm)
    {
        SchemaBaselineSnapshot server = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);
        SchemaBaselineSnapshot baseline = server with
        {
            Provenance = server.Provenance with { FingerprintAlgorithm = invalidAlgorithm! },
        };

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: server.Fingerprint,
            ServerFingerprint: server.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server));

        AssertUnsupportedAlgorithmResult(result);
    }

    /// <summary>
    /// Verifies defense-in-depth beyond <c>SchemaMigrationDeltaAnalyzer</c>: a baseline snapshot
    /// whose <see cref="SchemaBaselineProvenance.FingerprintAlgorithm"/> is valid but whose
    /// <see cref="SchemaBaselineSnapshot.Fingerprint"/> carries an unsupported
    /// <see cref="SchemaFingerprint.AlgorithmId"/> fails closed as
    /// <see cref="McpSchemaNegotiationResultKind.UnsupportedAlgorithm"/> even when fingerprint
    /// values are identical.
    /// </summary>
    /// <param name="invalidAlgorithm">The invalid or unsupported snapshot fingerprint algorithm identifier.</param>
    [Theory]
    [MemberData(nameof(UnsupportedAlgorithms))]
    public void NegotiateRejectsBaselineWithUnsupportedFingerprintAlgorithmEvenWhenProvenanceIsValid(
        string? invalidAlgorithm)
    {
        SchemaBaselineSnapshot server = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);
        SchemaBaselineSnapshot baseline = server with
        {
            Fingerprint = server.Fingerprint with { AlgorithmId = invalidAlgorithm! },
        };

        McpSchemaNegotiationResult result = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: server.Fingerprint,
            ServerFingerprint: server.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: server));

        AssertUnsupportedAlgorithmResult(result);
    }

    /// <summary>
    /// Verifies that a server snapshot carrying an unsupported or malformed algorithm in either
    /// <see cref="SchemaBaselineProvenance.FingerprintAlgorithm"/> or
    /// <see cref="SchemaFingerprint.AlgorithmId"/> fails closed as
    /// <see cref="McpSchemaNegotiationResultKind.UnsupportedAlgorithm"/>.
    /// </summary>
    /// <param name="invalidAlgorithm">The invalid or unsupported algorithm identifier.</param>
    [Theory]
    [MemberData(nameof(UnsupportedAlgorithms))]
    public void NegotiateRejectsServerSnapshotWithUnsupportedProvenanceOrFingerprintAlgorithm(
        string? invalidAlgorithm)
    {
        SchemaBaselineSnapshot baseline = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);

        SchemaBaselineSnapshot badServerProvenance = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = invalidAlgorithm! },
        };
        SchemaBaselineSnapshot badServerFingerprint = baseline with
        {
            Fingerprint = baseline.Fingerprint with { AlgorithmId = invalidAlgorithm! },
        };

        McpSchemaNegotiationResult provenanceResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: baseline.Fingerprint,
            ServerFingerprint: baseline.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: badServerProvenance));

        McpSchemaNegotiationResult fingerprintResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: baseline.Fingerprint,
            ServerFingerprint: baseline.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: baseline,
            Server: badServerFingerprint));

        AssertUnsupportedAlgorithmResult(provenanceResult);
        AssertUnsupportedAlgorithmResult(fingerprintResult);
    }

    /// <summary>
    /// Verifies that the upfront snapshot algorithm check executes before invoking
    /// <c>SchemaMigrationDeltaAnalyzer.Compare</c> and fails closed when snapshot provenance or
    /// fingerprint metadata is null or invalid.
    /// </summary>
    [Fact]
    public void NegotiateFailsClosedBeforeInvokingAnalyzerWhenSnapshotMetadataIsUnsupportedOrNull()
    {
        SchemaBaselineSnapshot server = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);

        // Valid Provenance.FingerprintAlgorithm, mismatched CanonicalizerVersion, null Document,
        // and unsupported Fingerprint.AlgorithmId: if the analyzer ran first it would return
        // Unknown (-> Incompatible) or throw on null Document; the upfront check must short-circuit
        // to UnsupportedAlgorithm.
        SchemaBaselineSnapshot unsupportedBeforeAnalyzer = server with
        {
            Provenance = server.Provenance with { CanonicalizerVersion = "frontcomposer.canonical-json.v999" },
            Document = null!,
            Fingerprint = new SchemaFingerprint(UnsupportedAlgorithmId, new string('f', 64)),
        };

        SchemaBaselineSnapshot nullProvenance = server with { Provenance = null! };
        SchemaBaselineSnapshot nullFingerprint = server with { Fingerprint = null! };

        AssertUnsupportedAlgorithmResult(McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: ValidClientFingerprint,
            ServerFingerprint: ValidServerFingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: unsupportedBeforeAnalyzer,
            Server: server)));

        AssertUnsupportedAlgorithmResult(McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: server.Fingerprint,
            ServerFingerprint: server.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: nullProvenance,
            Server: server)));

        AssertUnsupportedAlgorithmResult(McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: server.Fingerprint,
            ServerFingerprint: server.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: server,
            Server: nullFingerprint)));
    }

    /// <summary>
    /// Verifies that even when only one snapshot (baseline or server) is supplied, an unsupported
    /// algorithm on that snapshot still fails closed instead of falling through to a hash match.
    /// </summary>
    [Fact]
    public void NegotiateRejectsSinglePresentSnapshotWithUnsupportedAlgorithm()
    {
        SchemaBaselineSnapshot valid = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);
        SchemaBaselineSnapshot unsupported = valid with
        {
            Fingerprint = valid.Fingerprint with { AlgorithmId = UnsupportedAlgorithmId },
        };

        McpSchemaNegotiationResult baselineOnlyResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: valid.Fingerprint,
            ServerFingerprint: valid.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: unsupported,
            Server: null));

        McpSchemaNegotiationResult serverOnlyResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: valid.Fingerprint,
            ServerFingerprint: valid.Fingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: null,
            Server: unsupported));

        AssertUnsupportedAlgorithmResult(baselineOnlyResult);
        AssertUnsupportedAlgorithmResult(serverOnlyResult);
    }

    /// <summary>
    /// Verifies that leading or trailing whitespace around a supported algorithm identifier on
    /// snapshot provenance or fingerprint normalizes cleanly without false rejection.
    /// </summary>
    /// <param name="paddedAlgorithm">The whitespace-padded supported algorithm identifier.</param>
    [Theory]
    [MemberData(nameof(PaddedSupportedAlgorithms))]
    public void NegotiateAcceptsWhitespacePaddedSupportedSnapshotAlgorithms(string paddedAlgorithm)
    {
        SchemaFieldContract invoiceId = new("InvoiceId", "String", "string", true, false, "Invoice Id");
        SchemaFieldContract optionalMemo = new("Memo", "String", "string", false, true, "Memo");

        SchemaBaselineSnapshot baseline = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [invoiceId]);
        SchemaBaselineSnapshot additiveServer = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [invoiceId, optionalMemo]);

        SchemaBaselineSnapshot paddedBaseline = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
            Fingerprint = baseline.Fingerprint with { AlgorithmId = paddedAlgorithm },
        };
        SchemaBaselineSnapshot paddedExactServer = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
            Fingerprint = baseline.Fingerprint with { AlgorithmId = paddedAlgorithm },
        };
        SchemaBaselineSnapshot paddedAdditiveServer = additiveServer with
        {
            Provenance = additiveServer.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
            Fingerprint = additiveServer.Fingerprint with { AlgorithmId = paddedAlgorithm },
        };

        McpSchemaNegotiationResult exactResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: ValidServerFingerprint,
            ServerFingerprint: ValidServerFingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: paddedBaseline,
            Server: paddedExactServer));

        McpSchemaNegotiationResult additiveResult = McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
            IsHiddenOrUnknown: false,
            IsStaleDescriptor: false,
            ClientFingerprint: ValidClientFingerprint,
            ServerFingerprint: ValidServerFingerprint,
            HasTrustedBaseline: true,
            HasCompatibleAdditiveDrift: false,
            HasSchemaIntegrityMismatch: false,
            Baseline: paddedBaseline,
            Server: paddedAdditiveServer));

        exactResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.Exact);
        exactResult.AllowsSideEffects.ShouldBeTrue();

        additiveResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        additiveResult.AllowsSideEffects.ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that higher-precedence negotiation gates continue to take precedence over an
    /// unsupported algorithm on baseline or server snapshots.
    /// </summary>
    [Fact]
    public void NegotiatePreservesHigherPrecedenceOverUnsupportedSnapshotAlgorithm()
    {
        SchemaBaselineSnapshot valid = CreateResourceSnapshot(
            "frontcomposer://Billing/projections/InvoiceProjection",
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);
        SchemaBaselineSnapshot unsupported = valid with
        {
            Provenance = valid.Provenance with { FingerprintAlgorithm = UnsupportedAlgorithmId },
            Fingerprint = valid.Fingerprint with { AlgorithmId = UnsupportedAlgorithmId },
        };

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: true,
                IsStaleDescriptor: false,
                ValidClientFingerprint,
                ValidServerFingerprint,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.HiddenOrUnknown);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: true,
                ValidClientFingerprint,
                ValidServerFingerprint,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.StaleDescriptor);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: false,
                ValidClientFingerprint,
                ValidServerFingerprint,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: true,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.SchemaIntegrityMismatch);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: false,
                ValidClientFingerprint,
                ServerFingerprint: null,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.UnknownServerBaseline);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: false,
                ClientFingerprint: null,
                ValidServerFingerprint,
                HasTrustedBaseline: true,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.UnknownClientVersion);

        McpSchemaNegotiator.Negotiate(new McpSchemaNegotiationInput(
                IsHiddenOrUnknown: false,
                IsStaleDescriptor: false,
                ValidClientFingerprint,
                ValidServerFingerprint,
                HasTrustedBaseline: false,
                HasCompatibleAdditiveDrift: false,
                HasSchemaIntegrityMismatch: false,
                Baseline: unsupported,
                Server: valid))
            .Kind.ShouldBe(McpSchemaNegotiationResultKind.UnknownServerBaseline);
    }

    /// <summary>
    /// Verifies that <see cref="SchemaNegotiationRuntimeGate.EvaluateResource"/> fails closed as
    /// <see cref="McpSchemaNegotiationResultKind.UnsupportedAlgorithm"/> and logs the bounded
    /// decision when the resolved baseline snapshot carries an unsupported provenance or
    /// fingerprint algorithm.
    /// </summary>
    /// <param name="mutateFingerprintOnly">
    /// When <see langword="true"/>, keeps <see cref="SchemaBaselineProvenance.FingerprintAlgorithm"/>
    /// valid and mutates only <see cref="SchemaFingerprint.AlgorithmId"/>; otherwise mutates
    /// provenance.
    /// </param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RuntimeGateEvaluateResourceRejectsBaselineWithUnsupportedAlgorithm(bool mutateFingerprintOnly)
    {
        const string ResourceUri = "frontcomposer://Billing/projections/InvoiceProjection";
        SchemaBaselineSnapshot canonicalBaseline = CreateResourceSnapshot(
            ResourceUri,
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")]);
        SchemaBaselineSnapshot unsupportedBaseline = mutateFingerprintOnly
            ? canonicalBaseline with
            {
                Fingerprint = canonicalBaseline.Fingerprint with { AlgorithmId = UnsupportedAlgorithmId },
            }
            : canonicalBaseline with
            {
                Provenance = canonicalBaseline.Provenance with { FingerprintAlgorithm = UnsupportedAlgorithmId },
            };

        McpResourceDescriptor descriptor = new(
            ProtocolUri: ResourceUri,
            Name: "InvoiceProjection",
            ProjectionTypeName: "Billing.InvoiceProjection",
            BoundedContext: "Billing",
            Title: "Invoices",
            Description: null,
            Fields:
            [
                new McpParameterDescriptor("InvoiceId", "String", "string", true, false, "Invoice Id", null, [], false),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            Fingerprint: canonicalBaseline.Fingerprint);

        CapturingLogger<SchemaNegotiationRuntimeGate> logger = new();
        ServiceCollection services = [];
        _ = services.AddSingleton<ISchemaBaselineProvider>(new InMemorySchemaBaselineProvider([unsupportedBaseline]));
        _ = services.AddSingleton<ILogger<SchemaNegotiationRuntimeGate>>(logger);
        using ServiceProvider provider = services.BuildServiceProvider();

        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.ClientFingerprintHint.Returns(canonicalBaseline.Fingerprint);
        _ = accessor.RequestServices.Returns((IServiceProvider?)null);

        McpSchemaNegotiationResult result = SchemaNegotiationRuntimeGate
            .EvaluateResource(descriptor, accessor, provider)
            .ShouldNotBeNull();

        AssertUnsupportedAlgorithmResult(result);
        CapturedLogEntry logEntry = logger.Entries.ShouldHaveSingleItem();
        logEntry.State["Category"].ShouldBe("unsupported-schema-fingerprint");
        logEntry.State["MessageKey"].ShouldBe("schema.algorithm.unsupported");
        logEntry.State["DocsCode"].ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        logEntry.State["DecisionKind"].ShouldBe("UnsupportedAlgorithm");
    }

    /// <summary>
    /// Verifies that <see cref="SchemaNegotiationRuntimeGate.EvaluateCommand"/> fails closed as
    /// <see cref="McpSchemaNegotiationResultKind.UnsupportedAlgorithm"/> and logs the bounded
    /// decision when the resolved baseline snapshot carries an unsupported provenance or
    /// fingerprint algorithm.
    /// </summary>
    /// <param name="mutateFingerprintOnly">
    /// When <see langword="true"/>, keeps <see cref="SchemaBaselineProvenance.FingerprintAlgorithm"/>
    /// valid and mutates only <see cref="SchemaFingerprint.AlgorithmId"/>; otherwise mutates
    /// provenance.
    /// </param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RuntimeGateEvaluateCommandRejectsBaselineWithUnsupportedAlgorithm(bool mutateFingerprintOnly)
    {
        const string CommandName = "Billing.CreateInvoice";
        SchemaBaselineSnapshot canonicalBaseline = CreateCommandSnapshot(
            CommandName,
            [new SchemaFieldContract("Amount", "Decimal", "number", true, false, "Amount")]);
        SchemaBaselineSnapshot unsupportedBaseline = mutateFingerprintOnly
            ? canonicalBaseline with
            {
                Fingerprint = canonicalBaseline.Fingerprint with { AlgorithmId = UnsupportedAlgorithmId },
            }
            : canonicalBaseline with
            {
                Provenance = canonicalBaseline.Provenance with { FingerprintAlgorithm = UnsupportedAlgorithmId },
            };

        McpCommandDescriptor descriptor = new(
            ProtocolName: CommandName,
            CommandTypeName: "Billing.CreateInvoice",
            BoundedContext: "Billing",
            Title: "Create Invoice",
            Description: "Creates an invoice",
            AuthorizationPolicyName: null,
            Parameters:
            [
                new McpParameterDescriptor("Amount", "Decimal", "number", true, false, "Amount", null, [], false),
            ],
            DerivablePropertyNames: [],
            Fingerprint: canonicalBaseline.Fingerprint);

        CapturingLogger<SchemaNegotiationRuntimeGate> logger = new();
        ServiceCollection services = [];
        _ = services.AddSingleton<ISchemaBaselineProvider>(new InMemorySchemaBaselineProvider([unsupportedBaseline]));
        _ = services.AddSingleton<ILogger<SchemaNegotiationRuntimeGate>>(logger);
        using ServiceProvider provider = services.BuildServiceProvider();

        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.ClientFingerprintHint.Returns(canonicalBaseline.Fingerprint);
        _ = accessor.RequestServices.Returns((IServiceProvider?)null);

        McpSchemaNegotiationResult result = SchemaNegotiationRuntimeGate
            .EvaluateCommand(descriptor, accessor, provider)
            .ShouldNotBeNull();

        AssertUnsupportedAlgorithmResult(result);
        CapturedLogEntry logEntry = logger.Entries.ShouldHaveSingleItem();
        logEntry.State["Category"].ShouldBe("unsupported-schema-fingerprint");
        logEntry.State["MessageKey"].ShouldBe("schema.algorithm.unsupported");
        logEntry.State["DocsCode"].ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        logEntry.State["DecisionKind"].ShouldBe("UnsupportedAlgorithm");
    }

    private static void AssertUnsupportedAlgorithmResult(McpSchemaNegotiationResult result)
    {
        result.Kind.ShouldBe(McpSchemaNegotiationResultKind.UnsupportedAlgorithm);
        result.FailureCategory.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm);
        result.AgentCategory.ShouldBe("unsupported-schema-fingerprint");
        result.MessageKey.ShouldBe("schema.algorithm.unsupported");
        result.DocsCode.ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        result.AllowsSideEffects.ShouldBeFalse();
    }

    private static SchemaBaselineSnapshot CreateResourceSnapshot(
        string resourceUri,
        IReadOnlyList<SchemaFieldContract> fields)
    {
        SchemaContractDocument document = new(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            resourceUri,
            "frontcomposer.projection-resource.v1",
            "Billing",
            "Billing.InvoiceProjection",
            resourceUri,
            fields,
            [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string>
            {
                ["renderStrategy"] = nameof(McpProjectionRenderStrategy.Default),
            });
        SchemaCanonicalPayload payload = CanonicalSchemaMaterial.CreatePayload(document);
        return new SchemaBaselineSnapshot(
            new SchemaBaselineProvenance(
                SchemaContractFamily.ProjectionResource,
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

    private static SchemaBaselineSnapshot CreateCommandSnapshot(
        string commandName,
        IReadOnlyList<SchemaFieldContract> fields)
    {
        SchemaContractDocument document = new(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.CommandTool,
            commandName,
            "frontcomposer.command-tool.v1",
            "Billing",
            "Billing.CreateInvoice",
            commandName,
            fields,
            [new SchemaCollectionContract("parameters", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string>());
        SchemaCanonicalPayload payload = CanonicalSchemaMaterial.CreatePayload(document);
        return new SchemaBaselineSnapshot(
            new SchemaBaselineProvenance(
                SchemaContractFamily.CommandTool,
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
}
