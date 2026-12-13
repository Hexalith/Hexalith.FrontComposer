using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

/// <summary>
/// AC7 / AC8 / T5 — descriptor registry must recompute the aggregate manifest fingerprint from
/// nested fingerprints at runtime and fail closed via SchemaIntegrityMismatch when the embedded
/// aggregate disagrees. The runtime aggregate must include skill corpus resource fingerprints
/// (Story 8-5 D4 / D22), even though the build-time emitter cannot see them.
/// </summary>
public sealed class AggregateManifestIntegrityTests {
    [Fact]
    public void DescriptorRegistry_LoadingTamperedAggregate_FailsClosed_WithIntegrityMismatch() {
        // Build a manifest where the embedded aggregate fingerprint is forged so it disagrees
        // with the structurally-recomputed aggregate over its nested resource fingerprints.
        SchemaFingerprint nestedResourceFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint forgedAggregateFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('z', 64));

        McpManifest tampered = new(
            "frontcomposer.mcp.v1",
            [],
            [new McpResourceDescriptor(
                "frontcomposer://Billing/projections/InvoiceProjection",
                "InvoiceProjection",
                "Hexalith.FrontComposer.Sample.InvoiceProjection",
                "Billing",
                "Invoices",
                null,
                [
                    new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                ],
                Fingerprint: nestedResourceFp)],
            Fingerprint: forgedAggregateFp);

        ServiceCollection services = [];
        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(tampered));
        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();

        // CK4-P2: pin to the typed FrontComposerMcpException so DI activation wrappers, NREs, or
        // localized message rewrites cannot silently satisfy the assertion. AC7 mandates the
        // SchemaIntegrityMismatch category specifically.
        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => services.BuildServiceProvider().GetRequiredService<FrontComposerMcpDescriptorRegistry>());

        ex.Category.ShouldBe(
            FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
            "AC7: descriptor registry must fail closed with SchemaIntegrityMismatch.");
    }

    [Fact]
    public void Aggregator_WhenInvokedWithCorpusFingerprints_ChangesAggregate() {
        // CK4-P4: the prior test name "RuntimeAggregate_IncludesCorpusFingerprints_WhenSkillCorpusIsLoaded"
        // suggested an end-to-end verification, but the production runtime path discards corpus
        // fingerprints (see chunk-2 C2 deferral — `FrontComposerMcpDescriptorRegistry` does
        // `_ = corpusFingerprints;`). This test only proves the seam exists at the aggregator
        // level; AC8 production wiring is acknowledged broken and deferred until D3 build-time
        // baseline materialization lands. Renamed to remove the misleading "WhenSkillCorpusIsLoaded"
        // implication.
        // CK4-P5: also pin order-invariance and dedup so the tuple-key dedup contract cannot
        // regress without breaking the test (chunk-2 deferred entries on cross-algorithm
        // aggregation and tuple-key dedup at lines 435-436 of the spec).
        SchemaFingerprint nested = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint corpus = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));
        SchemaFingerprint corpus2 = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('c', 64));
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor(
                "Billing.PayInvoiceCommand.Execute",
                "Billing.PayInvoiceCommand",
                "Billing",
                "Pay invoice",
                null,
                null,
                [],
                [],
                nested)],
            []);

        SchemaFingerprint withoutCorpus = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], []);
        SchemaFingerprint withCorpus = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpus]);

        withCorpus.Value.ShouldNotBe(
            withoutCorpus.Value,
            "AC8 seam: corpus resource fingerprints must contribute to the runtime aggregate at the aggregator boundary.");

        // CK4-P5 + DW-1349: order-invariance — the aggregator must canonicalize input order so
        // two hosts with the same manifest/corpus multiset produce the same fingerprint regardless
        // of registration order, while per-fingerprint multiplicity preserves cardinality.
        SchemaFingerprint orderA = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpus, corpus2]);
        SchemaFingerprint orderB = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpus2, corpus]);
        orderB.Value.ShouldBe(
            orderA.Value,
            "Aggregator must canonicalize corpus order — same set produces the same aggregate fingerprint.");
    }

    [Fact]
    public void Aggregator_MixedFingerprintAlgorithms_FailsClosed() {
        SchemaFingerprint nested = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint corpus = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, new string('b', 64));
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor(
                "Billing.PayInvoiceCommand.Execute",
                "Billing.PayInvoiceCommand",
                "Billing",
                "Pay invoice",
                null,
                null,
                [],
                [],
                nested)],
            []);

        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpus]));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
    }

    [Fact]
    public void DescriptorRegistry_DiConstruction_UsesCorpusAwareConstructor() {
        CountingCorpusFingerprintProvider provider = new([]);
        ServiceCollection services = [];
        _ = services.Configure<FrontComposerMcpOptions>(_ => { });
        _ = services.AddSingleton<ISkillCorpusFingerprintProvider>(provider);
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();

        _ = services.BuildServiceProvider().GetRequiredService<FrontComposerMcpDescriptorRegistry>();

        provider.CallCount.ShouldBe(1, "DI must select the constructor that receives corpus providers.");
    }

    [Fact]
    public void DescriptorRegistry_DiConstruction_InvokesAllRegisteredCorpusProviders() {
        // 11-5 review P5 / T3: T3 required "DI composition coverage with at least two corpus
        // providers and a zero-provider case." This pins the multi-provider seam — both
        // providers must be invoked during registry construction, not just the first or the
        // last-registered one. A regression that consumed only IEnumerable<T>.First() or
        // GetService<ISkillCorpusFingerprintProvider>() (single resolution) would fail.
        CountingCorpusFingerprintProvider providerA = new([]);
        CountingCorpusFingerprintProvider providerB = new([]);
        ServiceCollection services = [];
        _ = services.Configure<FrontComposerMcpOptions>(_ => { });
        _ = services.AddSingleton<ISkillCorpusFingerprintProvider>(providerA);
        _ = services.AddSingleton<ISkillCorpusFingerprintProvider>(providerB);
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();

        _ = services.BuildServiceProvider().GetRequiredService<FrontComposerMcpDescriptorRegistry>();

        providerA.CallCount.ShouldBe(1, "DI must invoke every registered ISkillCorpusFingerprintProvider, not only the first.");
        providerB.CallCount.ShouldBe(1, "DI must invoke every registered ISkillCorpusFingerprintProvider, not only the last.");
    }

    [Fact]
    public void DescriptorRegistry_DiConstruction_ZeroProviders_DoesNotFailClosed() {
        // 11-5 review P5 / T3 / D11: the zero-corpus-provider case is the "named legacy/release-
        // constraint path" recorded in the Story 11-5 deferred-work entries (hosts that ship no
        // skill corpus). Registry construction must succeed; the corpus contribution to the
        // runtime aggregate is empty. A regression that treated missing providers as fail-closed
        // would block every host that does not ship a skill corpus.
        ServiceCollection services = [];
        _ = services.Configure<FrontComposerMcpOptions>(_ => { });
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();

        FrontComposerMcpDescriptorRegistry registry = services.BuildServiceProvider().GetRequiredService<FrontComposerMcpDescriptorRegistry>();

        _ = registry.ShouldNotBeNull();
    }

    [Fact]
    public void RuntimeAggregate_TamperedNestedFingerprint_TripsIntegrityMismatch() {
        // A manifest hashes its nested fingerprints before any runtime skill corpus is available.
        SchemaFingerprint nestedResourceFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint forgedNestedFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));
        McpManifest original = new(
            "frontcomposer.mcp.v1",
            [],
            [new McpResourceDescriptor(
                "frontcomposer://Billing/projections/InvoiceProjection",
                "InvoiceProjection",
                "Hexalith.FrontComposer.Sample.InvoiceProjection",
                "Billing",
                "Invoices",
                null,
                [new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false)],
                Fingerprint: nestedResourceFp)]);
        McpManifest fingerprinted = original with { Fingerprint = FrontComposerMcpRuntimeManifestAggregator.Compute([original], []) };
        McpManifest tampered = fingerprinted with {
            Resources = [fingerprinted.Resources[0] with { Fingerprint = forgedNestedFp }],
        };

        var options = Options.Create(new FrontComposerMcpOptions());
        options.Value.Manifests.Add(fingerprinted);
        _ = new FrontComposerMcpDescriptorRegistry(options);

        options.Value.Manifests[0] = tampered;
        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => new FrontComposerMcpDescriptorRegistry(options));
        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
    }

    [Fact]
    public void Aggregator_DuplicateNestedFingerprints_PreserveCardinality_AndRemainOrderIndependent()
    {
        SchemaFingerprint fpA = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint fpB = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));

        McpManifest singleA = CreateManifestWithCommands(("Billing.Cmd1", fpA));
        McpManifest doubleA = CreateManifestWithCommands(("Billing.Cmd1", fpA), ("Billing.Cmd2", fpA));
        McpManifest twoAOneB = CreateManifestWithCommands(("Billing.Cmd1", fpA), ("Billing.Cmd2", fpA), ("Billing.Cmd3", fpB));
        McpManifest oneATwoB = CreateManifestWithCommands(("Billing.Cmd1", fpA), ("Billing.Cmd2", fpB), ("Billing.Cmd3", fpB));
        McpManifest reorderedTwoAOneB = CreateManifestWithCommands(("Billing.Cmd3", fpB), ("Billing.Cmd2", fpA), ("Billing.Cmd1", fpA));

        SchemaFingerprint singleHash = FrontComposerMcpRuntimeManifestAggregator.Compute([singleA], []);
        SchemaFingerprint doubleHash = FrontComposerMcpRuntimeManifestAggregator.Compute([doubleA], []);
        SchemaFingerprint twoAOneBHash = FrontComposerMcpRuntimeManifestAggregator.Compute([twoAOneB], []);
        SchemaFingerprint oneATwoBHash = FrontComposerMcpRuntimeManifestAggregator.Compute([oneATwoB], []);
        SchemaFingerprint reorderedHash = FrontComposerMcpRuntimeManifestAggregator.Compute([reorderedTwoAOneB], []);
        SchemaFingerprint splitManifestsHash = FrontComposerMcpRuntimeManifestAggregator.Compute(
            [CreateManifestWithCommands(("Billing.Cmd3", fpB)), doubleA],
            []);

        doubleHash.Value.ShouldNotBe(
            singleHash.Value,
            "DW-1349: duplicate nested fingerprints must change the aggregate fingerprint rather than collapsing cardinality.");
        oneATwoBHash.Value.ShouldNotBe(
            twoAOneBHash.Value,
            "DW-1349: multisets [A, A, B] and [A, B, B] share distinct set and total count, so per-fingerprint multiplicity must distinguish them.");
        reorderedHash.Value.ShouldBe(
            twoAOneBHash.Value,
            "DW-1349: permuting descriptor order must preserve the aggregate fingerprint.");
        splitManifestsHash.Value.ShouldBe(
            twoAOneBHash.Value,
            "DW-1349: permuting manifests with the same nested multiset must preserve the aggregate fingerprint.");

        SchemaContractDocument doc = FrontComposerMcpRuntimeManifestAggregator.CreateDocument([twoAOneB], []);
        doc.Fields.Count.ShouldBe(2);
        doc.Metadata["nestedFingerprintCount"].ShouldBe("3");
        doc.Metadata["distinctNestedFingerprintCount"].ShouldBe("2");
        doc.Metadata["distinctFingerprintCount"].ShouldBe("2");
        doc.Metadata["corpusFingerprintCount"].ShouldBe("0");
        doc.Metadata["distinctCorpusFingerprintCount"].ShouldBe("0");
        doc.Metadata["nullNestedFingerprintCount"].ShouldBe("0");

        SchemaFieldContract fieldA = doc.Fields.Single(f => f.Name.EndsWith(fpA.Value, StringComparison.Ordinal));
        _ = fieldA.Metadata.ShouldNotBeNull();
        fieldA.Metadata!["nestedCount"].ShouldBe("2");
        fieldA.Metadata["corpusCount"].ShouldBe("0");
        fieldA.Metadata["occurrenceCount"].ShouldBe("2");
    }

    [Fact]
    public void Aggregator_DuplicateCorpusFingerprints_ReconcileCorpusCounts_AndPreserveCardinality()
    {
        SchemaFingerprint nestedA = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint corpusB = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));
        SchemaFingerprint corpusC = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('c', 64));
        McpManifest manifest = CreateManifestWithCommands(("Billing.Cmd1", nestedA));

        SchemaFingerprint singleB = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpusB]);
        SchemaFingerprint doubleB = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpusB, corpusB]);
        SchemaFingerprint twoBOneC = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpusB, corpusB, corpusC]);
        SchemaFingerprint oneBTwoC = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpusB, corpusC, corpusC]);
        SchemaFingerprint reorderedTwoBOneC = FrontComposerMcpRuntimeManifestAggregator.Compute([manifest], [corpusC, corpusB, corpusB]);

        doubleB.Value.ShouldNotBe(
            singleB.Value,
            "DW-1349: duplicate corpus fingerprints must remain distinguishable from single occurrences.");
        oneBTwoC.Value.ShouldNotBe(
            twoBOneC.Value,
            "DW-1349: corpus multisets [B, B, C] and [B, C, C] have the same raw count and distinct set, so per-fingerprint corpus multiplicity must distinguish them.");
        reorderedTwoBOneC.Value.ShouldBe(
            twoBOneC.Value,
            "DW-1349: corpus ordering must remain canonicalized.");

        SchemaContractDocument doc = FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [corpusB, corpusB, corpusC]);
        doc.Metadata["corpusFingerprintCount"].ShouldBe("3");
        doc.Metadata["distinctCorpusFingerprintCount"].ShouldBe("2");
        doc.Metadata["nestedFingerprintCount"].ShouldBe("1");
        doc.Metadata["distinctNestedFingerprintCount"].ShouldBe("1");
        doc.Metadata["distinctFingerprintCount"].ShouldBe("3");

        int totalFieldCorpusCount = doc.Fields.Sum(f => int.Parse(f.Metadata!["corpusCount"], System.Globalization.CultureInfo.InvariantCulture));
        int distinctFieldCorpusCount = doc.Fields.Count(f => int.Parse(f.Metadata!["corpusCount"], System.Globalization.CultureInfo.InvariantCulture) > 0);
        totalFieldCorpusCount.ShouldBe(
            3,
            "DW-1349: corpusFingerprintCount must reconcile exactly with per-field corpus counts.");
        distinctFieldCorpusCount.ShouldBe(
            2,
            "DW-1349: distinctCorpusFingerprintCount must reconcile exactly with distinct corpus fields.");

        SchemaFieldContract fieldB = doc.Fields.Single(f => f.Name.EndsWith(corpusB.Value, StringComparison.Ordinal));
        fieldB.Metadata!["corpusCount"].ShouldBe("2");
        fieldB.Metadata["nestedCount"].ShouldBe("0");
        fieldB.Metadata["occurrenceCount"].ShouldBe("2");
    }

    [Fact]
    public void Aggregator_OverlappingNestedAndCorpusFingerprints_DistinguishSourceCardinality()
    {
        SchemaFingerprint fpA = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint fpB = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));

        McpManifest manifestA = CreateManifestWithCommands(("Billing.Cmd1", fpA));
        McpManifest manifestAA = CreateManifestWithCommands(("Billing.Cmd1", fpA), ("Billing.Cmd2", fpA));
        McpManifest manifestAB = CreateManifestWithCommands(("Billing.Cmd1", fpA), ("Billing.Cmd2", fpB));

        SchemaFingerprint nestedOnlyA = FrontComposerMcpRuntimeManifestAggregator.Compute([manifestA], []);
        SchemaFingerprint nestedAndCorpusA = FrontComposerMcpRuntimeManifestAggregator.Compute([manifestA], [fpA]);
        SchemaFingerprint nestedDoubleA = FrontComposerMcpRuntimeManifestAggregator.Compute([manifestAA], []);
        SchemaFingerprint nestedABCorpusA = FrontComposerMcpRuntimeManifestAggregator.Compute([manifestAB], [fpA]);
        SchemaFingerprint nestedAACorpusB = FrontComposerMcpRuntimeManifestAggregator.Compute([manifestAA], [fpB]);

        nestedAndCorpusA.Value.ShouldNotBe(nestedOnlyA.Value);
        nestedAndCorpusA.Value.ShouldNotBe(nestedDoubleA.Value);
        nestedABCorpusA.Value.ShouldNotBe(
            nestedAACorpusB.Value,
            "DW-1349: moving a fingerprint between nested descriptors and corpus must produce a distinct aggregate.");

        SchemaContractDocument overlapDoc = FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifestA], [fpA]);
        overlapDoc.Fields.Count.ShouldBe(1);
        overlapDoc.Fields[0].Metadata!["nestedCount"].ShouldBe("1");
        overlapDoc.Fields[0].Metadata!["corpusCount"].ShouldBe("1");
        overlapDoc.Fields[0].Metadata!["occurrenceCount"].ShouldBe("2");
        overlapDoc.Metadata["distinctFingerprintCount"].ShouldBe("1");
        overlapDoc.Metadata["nestedFingerprintCount"].ShouldBe("1");
        overlapDoc.Metadata["distinctNestedFingerprintCount"].ShouldBe("1");
        overlapDoc.Metadata["corpusFingerprintCount"].ShouldBe("1");
        overlapDoc.Metadata["distinctCorpusFingerprintCount"].ShouldBe("1");
    }

    [Fact]
    public void Aggregator_NullArgumentsAndNullOrBlankElements_FailClosed()
    {
        SchemaFingerprint validFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        McpManifest validManifest = CreateManifestWithCommands(("Billing.Cmd1", validFp));

        _ = Should.Throw<ArgumentNullException>(() => FrontComposerMcpRuntimeManifestAggregator.Compute(null!, []));
        _ = Should.Throw<ArgumentNullException>(() => FrontComposerMcpRuntimeManifestAggregator.Compute([], null!));

        Action[] invalidInputs =
        [
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([null!], []),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([new McpManifest("frontcomposer.mcp.v1", null!, [])], []),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([new McpManifest("frontcomposer.mcp.v1", [], null!)], []),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([new McpManifest("frontcomposer.mcp.v1", [null!], [])], []),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([new McpManifest("frontcomposer.mcp.v1", [], [null!])], []),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([validManifest], [null!]),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([validManifest], [validFp, null!]),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute(
                [validManifest],
                [new SchemaFingerprint(" ", new string('b', 64))]),
            () => FrontComposerMcpRuntimeManifestAggregator.Compute(
                [CreateManifestWithCommands(("Billing.Cmd1", new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, " ")))],
                []),
        ];

        foreach (Action invalidInput in invalidInputs)
        {
            FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(invalidInput);
            ex.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
        }
    }

    [Fact]
    public void Aggregator_MixedNullNestedFingerprints_FailClosed_AndAllNullPreservesCardinality()
    {
        SchemaFingerprint validFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        McpManifest mixedManifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1", "Billing", "Cmd1", null, null, [], [], validFp)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: null)]);

        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([mixedManifest], []));
        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);

        McpManifest oneNull = CreateManifestWithCommands(("Billing.Cmd1", null));
        McpManifest twoNull = CreateManifestWithCommands(("Billing.Cmd1", null), ("Billing.Cmd2", null));

        SchemaFingerprint oneNullHash = FrontComposerMcpRuntimeManifestAggregator.Compute([oneNull], []);
        SchemaFingerprint twoNullHash = FrontComposerMcpRuntimeManifestAggregator.Compute([twoNull], []);

        twoNullHash.Value.ShouldNotBe(
            oneNullHash.Value,
            "DW-1349: un-fingerprinted descriptor cardinality must remain visible in the aggregate.");
    }

    [Fact]
    public void Aggregator_MixedAlgorithmsWithinManifestsOrCorpus_FailClosed()
    {
        SchemaFingerprint jsonFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint blobFp = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, new string('b', 64));

        McpManifest mixedManifest = CreateManifestWithCommands(("Billing.Cmd1", jsonFp), ("Billing.Cmd2", blobFp));

        FrontComposerMcpException nestedEx = Should.Throw<FrontComposerMcpException>(
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([mixedManifest], []));
        nestedEx.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);

        FrontComposerMcpException corpusEx = Should.Throw<FrontComposerMcpException>(
            () => FrontComposerMcpRuntimeManifestAggregator.Compute([], [jsonFp, blobFp]));
        corpusEx.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
    }

    [Fact]
    public void DescriptorRegistry_UnfingerprintedManifestWithMixedNullNestedFingerprints_FailsClosed()
    {
        SchemaFingerprint validFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));

        McpManifest mixedCommandAndResource = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], validFp)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: null)]);

        McpManifest mixedCommands = CreateManifestWithCommands(("Billing.Cmd1", validFp), ("Billing.Cmd2", null));

        foreach (McpManifest manifest in new[] { mixedCommandAndResource, mixedCommands })
        {
            FrontComposerMcpOptions options = new();
            options.Manifests.Add(manifest);

            FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
                () => new FrontComposerMcpDescriptorRegistry(Options.Create(options)));
            ex.Category.ShouldBe(
                FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
                "DW-1350: un-fingerprinted manifests with partial/mixed null nested fingerprints must fail closed at startup.");
        }
    }

    [Fact]
    public void DescriptorRegistry_UnfingerprintedManifestWithMixedNestedAlgorithms_FailsClosed()
    {
        SchemaFingerprint jsonFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint blobFp = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, new string('b', 64));

        McpManifest mixedAlgorithms = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], jsonFp)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: blobFp)]);

        FrontComposerMcpOptions options = new();
        options.Manifests.Add(mixedAlgorithms);

        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => new FrontComposerMcpDescriptorRegistry(Options.Create(options)));
        ex.Category.ShouldBe(
            FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
            "DW-1350: un-fingerprinted manifests mixing nested fingerprint algorithms must fail closed at startup.");
    }

    [Fact]
    public void DescriptorRegistry_UnfingerprintedManifestWithBlankOrNullEntries_FailsClosed()
    {
        McpManifest[] invalidManifests =
        [
            null!,
            CreateManifestWithCommands(("Billing.Cmd1", new SchemaFingerprint(" ", new string('a', 64)))),
            CreateManifestWithCommands(("Billing.Cmd1", new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, " "))),
            new McpManifest("frontcomposer.mcp.v1", [null!], []),
            new McpManifest("frontcomposer.mcp.v1", [], [null!]),
        ];

        foreach (McpManifest manifest in invalidManifests)
        {
            FrontComposerMcpOptions options = new();
            options.Manifests.Add(manifest);

            FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
                () => new FrontComposerMcpDescriptorRegistry(Options.Create(options)));
            ex.Category.ShouldBe(
                FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
                "DW-1350: un-fingerprinted manifests with null entries or blank fingerprint fields must fail closed.");
        }
    }

    [Fact]
    public void DescriptorRegistry_UnfingerprintedManifestWithAllNullNestedFingerprints_Succeeds()
    {
        McpManifest legacyManifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], Fingerprint: null)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: null)]);

        FrontComposerMcpOptions options = new();
        options.Manifests.Add(legacyManifest);

        FrontComposerMcpDescriptorRegistry registry = new(Options.Create(options));

        registry.Commands.ShouldHaveSingleItem().ProtocolName.ShouldBe("Billing.Cmd1");
        registry.Resources.ShouldHaveSingleItem().ProtocolUri.ShouldBe("frontcomposer://Billing/projections/R1");
    }

    [Fact]
    public void DescriptorRegistry_UnfingerprintedManifestWithUniformValidNestedFingerprints_Succeeds()
    {
        SchemaFingerprint cmdFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint resFp = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));

        McpManifest uniformManifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], cmdFp)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: resFp)]);

        FrontComposerMcpOptions options = new();
        options.Manifests.Add(uniformManifest);

        FrontComposerMcpDescriptorRegistry registry = new(Options.Create(options));

        registry.Commands.ShouldHaveSingleItem().ProtocolName.ShouldBe("Billing.Cmd1");
        registry.Resources.ShouldHaveSingleItem().ProtocolUri.ShouldBe("frontcomposer://Billing/projections/R1");
    }

    [Fact]
    public void DescriptorRegistry_SourceToolsBlobManifest_ValidatesNestedConsistencyAndNonBlankValue()
    {
        SchemaFingerprint blobAggregate = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, new string('c', 64));
        SchemaFingerprint blobNested = new(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, new string('a', 64));
        SchemaFingerprint jsonNested = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));

        McpManifest validBlobManifest = new(
            "frontcomposer.mcp.v1",
            [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], blobNested)],
            [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: blobNested)],
            Fingerprint: blobAggregate);

        FrontComposerMcpOptions validOptions = new();
        validOptions.Manifests.Add(validBlobManifest);
        FrontComposerMcpDescriptorRegistry registry = new(Options.Create(validOptions));
        registry.Commands.ShouldHaveSingleItem().ProtocolName.ShouldBe("Billing.Cmd1");

        McpManifest[] invalidBlobManifests =
        [
            validBlobManifest with { Fingerprint = new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1, " ") },
            new McpManifest(
                "frontcomposer.mcp.v1",
                [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], blobNested)],
                [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: null)],
                Fingerprint: blobAggregate),
            new McpManifest(
                "frontcomposer.mcp.v1",
                [new McpCommandDescriptor("Billing.Cmd1", "Billing.Cmd1Type", "Billing", "Cmd1", null, null, [], [], blobNested)],
                [new McpResourceDescriptor("frontcomposer://Billing/projections/R1", "R1", "Billing.R1", "Billing", "R1", null, [], Fingerprint: jsonNested)],
                Fingerprint: blobAggregate),
        ];

        foreach (McpManifest invalid in invalidBlobManifests)
        {
            FrontComposerMcpOptions options = new();
            options.Manifests.Add(invalid);

            FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
                () => new FrontComposerMcpDescriptorRegistry(Options.Create(options)));
            ex.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
        }
    }

    private static McpManifest CreateManifestWithCommands(params (string ProtocolName, SchemaFingerprint? Fingerprint)[] commands)
        => new(
            "frontcomposer.mcp.v1",
            [.. commands.Select(command => new McpCommandDescriptor(
                command.ProtocolName,
                command.ProtocolName + "Type",
                "Billing",
                command.ProtocolName,
                null,
                null,
                [],
                [],
                command.Fingerprint))],
            []);

    private sealed class CountingCorpusFingerprintProvider(IReadOnlyList<SchemaFingerprint> fingerprints) : ISkillCorpusFingerprintProvider {
        public int CallCount { get; private set; }

        public IReadOnlyList<SchemaFingerprint> GetFingerprints() {
            CallCount++;
            return fingerprints;
        }
    }
}
