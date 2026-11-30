using System.Reflection;

using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Schema.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Diagnostics;

public sealed class SchemaMigrationDeltaAnalyzerTests {
    [Fact]
    public void Compare_ClassifiesOptionalAndRequiredFields() {
        SchemaBaselineSnapshot baseline = Snapshot([
            new SchemaFieldContract("Number", "String", "string", true, false),
        ]);
        SchemaBaselineSnapshot current = Snapshot([
            new SchemaFieldContract("Number", "String", "string", true, false),
            new SchemaFieldContract("OptionalNote", "String", "string", false, true),
            new SchemaFieldContract("RequiredCode", "String", "string", true, false),
        ]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.Deltas.ShouldContain(d => d.Kind == SchemaDeltaKind.AddedOptionalField);
        result.Deltas.ShouldContain(d => d.Kind == SchemaDeltaKind.AddedRequiredField);
    }

    [Fact]
    public void Compare_RejectsMismatchedCanonicalizerMetadata() {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = Snapshot([]) with {
            Provenance = Snapshot([]).Provenance with { CanonicalizerVersion = "future" },
        };

        SchemaMigrationDeltaAnalyzer.Compare(baseline, current)
            .Decision.ShouldBe(SchemaCompatibilityDecision.Unknown);
    }

    [Fact]
    public void MetadataCategoriesArePairwiseDisjoint()
    {
        IEnumerable<string> rendererKeys = ReadMetadataCategory("_rendererCapabilityKeys");
        IEnumerable<string> skillCorpusKeys = ReadMetadataCategory("_skillCorpusKeys");
        IEnumerable<string> boundsPrefixes = ReadMetadataCategory("_boundsKeyPrefixes");

        rendererKeys.Intersect(skillCorpusKeys, StringComparer.Ordinal)
            .ShouldBeEmpty("Renderer capability and skill corpus categories must have distinct exact keys.");
        rendererKeys.Concat(skillCorpusKeys)
            .Where(key => boundsPrefixes.Any(prefix => key.StartsWith(prefix, StringComparison.Ordinal)))
            .ShouldBeEmpty("An exact metadata key must not also match a bounds prefix.");
    }

    private static IEnumerable<string> ReadMetadataCategory(string fieldName)
        => typeof(SchemaMigrationDeltaAnalyzer)
            .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static)?
            .GetValue(null) as IEnumerable<string>
            ?? throw new InvalidOperationException($"SchemaMigrationDeltaAnalyzer.{fieldName} is unavailable.");

    private static SchemaBaselineSnapshot Snapshot(IReadOnlyList<SchemaFieldContract> fields) {
        var document = new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            "frontcomposer://Sales/projections/OrderQueue",
            "frontcomposer.projection-resource.v1",
            "Sales",
            "Orders.OrderQueueProjection",
            "frontcomposer://Sales/projections/OrderQueue",
            fields,
            [new SchemaCollectionContract("fields", SchemaCollectionOrder.NonStructuralSorted, "name")],
            new Dictionary<string, string>());
        SchemaCanonicalPayload payload = CanonicalSchemaMaterial.CreatePayload(document);
        return new SchemaBaselineSnapshot(
            new SchemaBaselineProvenance(
                SchemaContractFamily.ProjectionResource,
                "frontcomposer.projection-resource.v1",
                SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
                "Hexalith.FrontComposer",
                "baseline-known-v1",
                requiresMigrationGuide: false),
            payload.Document,
            payload.Fingerprint);
    }
}
