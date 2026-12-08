using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

/// <summary>
/// Verifies <see cref="InMemorySchemaBaselineProvider"/> default empty behavior, seeded snapshot
/// lookup, defensive copying, constructor guardrails, and DI/runtime-gate integration (DW-824).
/// </summary>
public sealed class InMemorySchemaBaselineProviderTests
{
    private const string DefaultPackageOwner = "Hexalith.FrontComposer";
    private const string DefaultFixtureId = "baseline-known-v1";

    /// <summary>
    /// Verifies the parameterless constructor resolves no snapshots for any contract family.
    /// </summary>
    [Theory]
    [InlineData(SchemaContractFamily.ProjectionResource)]
    [InlineData(SchemaContractFamily.CommandTool)]
    [InlineData(SchemaContractFamily.SkillCorpusManifest)]
    public void ParameterlessConstructorResolvesNoSnapshots(SchemaContractFamily family)
    {
        InMemorySchemaBaselineProvider provider = new();

        bool resolved = provider.TryResolve(family, DefaultPackageOwner, DefaultFixtureId, out SchemaBaselineSnapshot? snapshot);

        resolved.ShouldBeFalse();
        snapshot.ShouldBeNull();
    }

    /// <summary>
    /// Verifies constructing with an empty snapshot sequence resolves no snapshots.
    /// </summary>
    [Fact]
    public void EmptyCollectionConstructorResolvesNoSnapshots()
    {
        InMemorySchemaBaselineProvider provider = new([]);

        bool resolved = provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? snapshot);

        resolved.ShouldBeFalse();
        snapshot.ShouldBeNull();
    }

    /// <summary>
    /// Verifies the seeded constructor resolves exact <c>(Family, PackageOwner, FixtureId)</c>
    /// tuples and distinguishes different families, package owners, fixture IDs, and casing.
    /// </summary>
    [Fact]
    public void SeededConstructorResolvesExactTupleAndDistinguishesDimensions()
    {
        SchemaBaselineSnapshot projectionDefault = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        SchemaBaselineSnapshot commandDefault = CreateSnapshot(
            SchemaContractFamily.CommandTool,
            DefaultPackageOwner,
            DefaultFixtureId,
            "billing.create_invoice");
        SchemaBaselineSnapshot projectionOtherOwner = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            "Contoso.Billing",
            DefaultFixtureId,
            "frontcomposer://contoso/invoices");
        SchemaBaselineSnapshot projectionOtherFixture = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            "baseline-v2",
            "frontcomposer://billing/invoices-v2");

        InMemorySchemaBaselineProvider provider = new([
            projectionDefault,
            commandDefault,
            projectionOtherOwner,
            projectionOtherFixture,
        ]);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? resolvedProjection).ShouldBeTrue();
        resolvedProjection.ShouldBeSameAs(projectionDefault);

        provider.TryResolve(
            SchemaContractFamily.CommandTool,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? resolvedCommand).ShouldBeTrue();
        resolvedCommand.ShouldBeSameAs(commandDefault);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            "Contoso.Billing",
            DefaultFixtureId,
            out SchemaBaselineSnapshot? resolvedOtherOwner).ShouldBeTrue();
        resolvedOtherOwner.ShouldBeSameAs(projectionOtherOwner);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            "baseline-v2",
            out SchemaBaselineSnapshot? resolvedOtherFixture).ShouldBeTrue();
        resolvedOtherFixture.ShouldBeSameAs(projectionOtherFixture);

        provider.TryResolve(
            SchemaContractFamily.SkillCorpusManifest,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? missingFamily).ShouldBeFalse();
        missingFamily.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            "hexalith.frontcomposer",
            DefaultFixtureId,
            out SchemaBaselineSnapshot? wrongOwnerCase).ShouldBeFalse();
        wrongOwnerCase.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            "BASELINE-KNOWN-V1",
            out SchemaBaselineSnapshot? wrongFixtureCase).ShouldBeFalse();
        wrongFixtureCase.ShouldBeNull();
    }

    /// <summary>
    /// Verifies mutating the caller's input list after construction does not affect lookup results.
    /// </summary>
    [Fact]
    public void SeededConstructorCopiesInputDefensively()
    {
        SchemaBaselineSnapshot original = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        SchemaBaselineSnapshot addedLater = CreateSnapshot(
            SchemaContractFamily.CommandTool,
            DefaultPackageOwner,
            "added-later",
            "billing.added");

        List<SchemaBaselineSnapshot> source = [original];
        InMemorySchemaBaselineProvider provider = new(source);

        source.Add(addedLater);
        source.Clear();
        source.Add(addedLater);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? resolvedOriginal).ShouldBeTrue();
        resolvedOriginal.ShouldBeSameAs(original);

        provider.TryResolve(
            SchemaContractFamily.CommandTool,
            DefaultPackageOwner,
            "added-later",
            out SchemaBaselineSnapshot? resolvedAdded).ShouldBeFalse();
        resolvedAdded.ShouldBeNull();
    }

    /// <summary>
    /// Verifies <see cref="InMemorySchemaBaselineProvider.TryResolve"/> rejects unsafe package owner
    /// or fixture identifiers by returning <see langword="false"/> without throwing.
    /// </summary>
    /// <param name="unsafeIdentifier">The unsafe identifier to probe.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../etc/passwd")]
    [InlineData("a..b")]
    [InlineData("a_-b")]
    [InlineData("Hexalith.FrontComposer.")]
    [InlineData(".leading")]
    [InlineData("trailing-")]
    public void TryResolveRejectsUnsafeIdentifiersWithoutThrowing(string unsafeIdentifier)
    {
        SchemaBaselineSnapshot seeded = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        InMemorySchemaBaselineProvider provider = new([seeded]);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            unsafeIdentifier,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            unsafeIdentifier,
            out snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();
    }

    /// <summary>
    /// Verifies <see cref="InMemorySchemaBaselineProvider.TryResolve"/> rejects null or oversized
    /// identifiers by returning <see langword="false"/> without throwing.
    /// </summary>
    [Fact]
    public void TryResolveRejectsNullAndOversizedIdentifiersWithoutThrowing()
    {
        SchemaBaselineSnapshot seeded = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        InMemorySchemaBaselineProvider provider = new([seeded]);
        string oversized = new('a', 129);

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            null!,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            null!,
            out snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            oversized,
            DefaultFixtureId,
            out snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();

        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            oversized,
            out snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();
    }

    /// <summary>
    /// Verifies passing a <see langword="null"/> snapshot collection throws <see cref="ArgumentNullException"/>.
    /// </summary>
    [Fact]
    public void ConstructorThrowsArgumentNullExceptionForNullCollection()
    {
        ArgumentNullException ex = Should.Throw<ArgumentNullException>(
            () => _ = new InMemorySchemaBaselineProvider(null!));
        ex.ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies a <see langword="null"/> element in the snapshot sequence throws <see cref="ArgumentException"/>.
    /// </summary>
    [Fact]
    public void ConstructorThrowsArgumentExceptionForNullElement()
    {
        SchemaBaselineSnapshot valid = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");

        ArgumentException ex = Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([valid, null!]));
        ex.ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies snapshots with <see langword="null"/> provenance, document, or fingerprint are rejected.
    /// </summary>
    [Fact]
    public void ConstructorThrowsArgumentExceptionForNullSnapshotComponents()
    {
        SchemaBaselineSnapshot valid = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");

        Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([valid with { Provenance = null! }]))
            .ParamName.ShouldBe("snapshots");

        Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([valid with { Document = null! }]))
            .ParamName.ShouldBe("snapshots");

        Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([valid with { Fingerprint = null! }]))
            .ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies duplicate <c>(ContractFamily, PackageOwner, FixtureId)</c> keys fail fast
    /// instead of silently overwriting earlier snapshots.
    /// </summary>
    [Fact]
    public void ConstructorThrowsArgumentExceptionForDuplicateKey()
    {
        SchemaBaselineSnapshot first = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices-v1");
        SchemaBaselineSnapshot duplicate = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices-v2");

        ArgumentException ex = Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([first, duplicate]));
        ex.ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies snapshots carrying unsafe package owners fail fast in the constructor.
    /// </summary>
    /// <param name="unsafeOwner">The unsafe package owner identifier.</param>
    [Theory]
    [InlineData("Hexalith.FrontComposer.")]
    [InlineData("a..b")]
    [InlineData("a_-b")]
    [InlineData("../etc/passwd")]
    [InlineData(".leading")]
    [InlineData("trailing-")]
    [InlineData("")]
    [InlineData("   ")]
    public void ConstructorThrowsArgumentExceptionForUnsafePackageOwner(string unsafeOwner)
    {
        SchemaBaselineSnapshot valid = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        SchemaBaselineSnapshot unsafeSnapshot = valid with
        {
            Provenance = valid.Provenance with { PackageOwner = unsafeOwner },
        };

        ArgumentException ex = Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([unsafeSnapshot]));
        ex.ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies snapshots carrying unsafe fixture identifiers fail fast in the constructor.
    /// </summary>
    /// <param name="unsafeFixture">The unsafe fixture identifier.</param>
    [Theory]
    [InlineData("baseline-known-v1_")]
    [InlineData("a..b")]
    [InlineData("a_-b")]
    [InlineData("../baseline")]
    [InlineData(".leading")]
    [InlineData("trailing.")]
    [InlineData("")]
    [InlineData("   ")]
    public void ConstructorThrowsArgumentExceptionForUnsafeFixtureId(string unsafeFixture)
    {
        SchemaBaselineSnapshot valid = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        SchemaBaselineSnapshot unsafeSnapshot = valid with
        {
            Provenance = valid.Provenance with { FixtureId = unsafeFixture },
        };

        ArgumentException ex = Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([unsafeSnapshot]));
        ex.ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies snapshots whose package owner or fixture identifier exceeds 128 characters fail fast.
    /// </summary>
    [Fact]
    public void ConstructorThrowsArgumentExceptionForOversizedProvenanceIdentifiers()
    {
        SchemaBaselineSnapshot valid = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");
        string oversized = new('a', 129);

        Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([
                valid with { Provenance = valid.Provenance with { PackageOwner = oversized } },
            ]))
            .ParamName.ShouldBe("snapshots");

        Should.Throw<ArgumentException>(
            () => _ = new InMemorySchemaBaselineProvider([
                valid with { Provenance = valid.Provenance with { FixtureId = oversized } },
            ]))
            .ParamName.ShouldBe("snapshots");
    }

    /// <summary>
    /// Verifies a seeded <see cref="InMemorySchemaBaselineProvider"/> registered in DI drives
    /// structural schema negotiation through <see cref="SchemaNegotiationRuntimeGate"/> for both
    /// projection resources and command tools.
    /// </summary>
    [Fact]
    public void SeededProviderIntegratesWithSchemaNegotiationRuntimeGateThroughDi()
    {
        const string ResourceUri = "frontcomposer://billing/invoices";
        const string CommandName = "billing.create_invoice";

        SchemaBaselineSnapshot resourceBaseline = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            ResourceUri,
            [new SchemaFieldContract("InvoiceId", "String", "string", true, false, "Invoice Id")],
            new Dictionary<string, string> { ["renderStrategy"] = nameof(McpProjectionRenderStrategy.Default) });

        SchemaBaselineSnapshot commandBaseline = CreateSnapshot(
            SchemaContractFamily.CommandTool,
            DefaultPackageOwner,
            DefaultFixtureId,
            CommandName,
            [new SchemaFieldContract("Amount", "Decimal", "number", true, false, "Amount")]);

        ServiceCollection services = [];
        _ = services.AddSingleton<ISchemaBaselineProvider>(
            new InMemorySchemaBaselineProvider([resourceBaseline, commandBaseline]));
        using ServiceProvider serviceProvider = services.BuildServiceProvider();

        McpResourceDescriptor evolvedResource = new(
            ProtocolUri: ResourceUri,
            Name: "InvoiceProjection",
            ProjectionTypeName: "Billing.InvoiceProjection",
            BoundedContext: "Billing",
            Title: "Invoices",
            Description: "Billing invoices",
            Fields:
            [
                new McpParameterDescriptor("InvoiceId", "String", "string", true, false, "Invoice Id", null, [], false),
                new McpParameterDescriptor("Notes", "String", "string", false, true, "Notes", null, [], false),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            Fingerprint: new SchemaFingerprint(
                SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
                new string('b', 64)));

        IFrontComposerMcpAgentContextAccessor resourceAccessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = resourceAccessor.ClientFingerprintHint.Returns(resourceBaseline.Fingerprint);
        _ = resourceAccessor.RequestServices.Returns((IServiceProvider?)null);

        McpSchemaNegotiationResult resourceResult = SchemaNegotiationRuntimeGate
            .EvaluateResource(evolvedResource, resourceAccessor, serviceProvider)
            .ShouldNotBeNull();

        resourceResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        resourceResult.AllowsSideEffects.ShouldBeTrue();

        McpCommandDescriptor evolvedCommand = new(
            ProtocolName: CommandName,
            CommandTypeName: "Billing.CreateInvoice",
            BoundedContext: "Billing",
            Title: "Create Invoice",
            Description: "Creates an invoice",
            AuthorizationPolicyName: null,
            Parameters:
            [
                new McpParameterDescriptor("Amount", "Decimal", "number", true, false, "Amount", null, [], false),
                new McpParameterDescriptor("Memo", "String", "string", false, true, "Memo", null, [], false),
            ],
            DerivablePropertyNames: [],
            Fingerprint: new SchemaFingerprint(
                SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
                new string('c', 64)));

        IFrontComposerMcpAgentContextAccessor commandAccessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = commandAccessor.ClientFingerprintHint.Returns(commandBaseline.Fingerprint);
        _ = commandAccessor.RequestServices.Returns((IServiceProvider?)null);

        McpSchemaNegotiationResult commandResult = SchemaNegotiationRuntimeGate
            .EvaluateCommand(evolvedCommand, commandAccessor, serviceProvider)
            .ShouldNotBeNull();

        commandResult.Kind.ShouldBe(McpSchemaNegotiationResultKind.CompatibleAdditive);
        commandResult.AllowsSideEffects.ShouldBeTrue();
    }

    /// <summary>
    /// Verifies the default <see cref="FrontComposerMcpServiceCollectionExtensions.AddFrontComposerMcp"/>
    /// registration activates <see cref="InMemorySchemaBaselineProvider"/> via its parameterless
    /// constructor and remains empty even when an unrelated <see cref="SchemaBaselineSnapshot"/> is
    /// registered in DI.
    /// </summary>
    [Fact]
    public void DefaultDiRegistrationRemainsEmptyEvenWhenSnapshotServiceIsRegistered()
    {
        SchemaBaselineSnapshot unrelatedSnapshot = CreateSnapshot(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            "frontcomposer://billing/invoices");

        ServiceCollection services = [];
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.AddSingleton(unrelatedSnapshot);
        _ = services.AddFrontComposerMcp(options => options.Manifests.Add(new McpManifest(
            "frontcomposer.mcp.v1",
            [],
            [])));

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        using IServiceScope scope = serviceProvider.CreateScope();
        ISchemaBaselineProvider provider = scope.ServiceProvider.GetRequiredService<ISchemaBaselineProvider>();

        provider.ShouldBeOfType<InMemorySchemaBaselineProvider>();
        provider.TryResolve(
            SchemaContractFamily.ProjectionResource,
            DefaultPackageOwner,
            DefaultFixtureId,
            out SchemaBaselineSnapshot? resolved).ShouldBeFalse();
        resolved.ShouldBeNull();
    }

    private static SchemaBaselineSnapshot CreateSnapshot(
        SchemaContractFamily family,
        string packageOwner,
        string fixtureId,
        string protocolIdentifier,
        IReadOnlyList<SchemaFieldContract>? fields = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        string contractSchemaVersion = family == SchemaContractFamily.CommandTool
            ? "frontcomposer.command-tool.v1"
            : "frontcomposer.projection-resource.v1";
        string collectionName = family == SchemaContractFamily.CommandTool
            ? "parameters"
            : "fields";
        string typeName = family == SchemaContractFamily.CommandTool
            ? "Billing.CreateInvoice"
            : "Billing.InvoiceProjection";

        SchemaContractDocument document = new(
            "frontcomposer.schema.contract.v1",
            family,
            protocolIdentifier,
            contractSchemaVersion,
            "Billing",
            typeName,
            protocolIdentifier,
            fields ?? [new SchemaFieldContract("Id", "String", "string", true, false, "Id")],
            [new SchemaCollectionContract(collectionName, SchemaCollectionOrder.NonStructuralSorted, "name")],
            metadata ?? new Dictionary<string, string>());

        SchemaCanonicalPayload payload = CanonicalSchemaMaterial.CreatePayload(document);
        return new SchemaBaselineSnapshot(
            new SchemaBaselineProvenance(
                family,
                document.ContractSchemaVersion,
                payload.Fingerprint.AlgorithmId,
                packageOwner,
                fixtureId,
                requiresMigrationGuide: false,
                payload.Fingerprint.CanonicalizerVersion,
                payload.Fingerprint.TestVectorId),
            payload.Document,
            payload.Fingerprint);
    }
}
