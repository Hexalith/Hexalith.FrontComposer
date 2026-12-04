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

    /// <summary>Checks that field names containing dots do not merge with diagnostic member suffixes.</summary>
    [Fact]
    public void CompareDistinguishesLiteralFieldNamesFromDiagnosticMembers()
    {
        SchemaFieldContract price = new("Price", "String", "string", true, false);
        SchemaFieldContract subtotal = price with
        {
            Name = "Sub.Total",
            EnumValues = ["before"],
            ValidationConstraints = new Dictionary<string, string> { ["min"] = "1" },
        };
        SchemaBaselineSnapshot baseline = Snapshot([price, price with { Name = "Price.Type" }, subtotal]);
        SchemaBaselineSnapshot current = Snapshot([
            price with { TypeName = "Int32", JsonType = "number" },
            subtotal with
            {
                TypeName = "Int32",
                JsonType = "number",
                EnumValues = ["after"],
                ValidationConstraints = new Dictionary<string, string> { ["min"] = "2" },
            },
            price with { Name = "Required.Field" },
            price with { Name = "Optional.Field", IsRequired = false },
        ]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.Deltas.Select(delta => (delta.Kind, delta.Path)).ShouldBe([
            (SchemaDeltaKind.RemovedField, """$.Fields["Price.Type"]"""),
            (SchemaDeltaKind.TypeChanged, "$.Fields.Price.Type"),
            (SchemaDeltaKind.AddedRequiredField, """$.Fields["Required.Field"]"""),
            (SchemaDeltaKind.TypeChanged, """$.Fields["Sub.Total"].Type"""),
            (SchemaDeltaKind.MissingMigrationGuide, "$.Provenance.RequiresMigrationGuide"),
            (SchemaDeltaKind.EnumChanged, """$.Fields["Sub.Total"].EnumValues"""),
            (SchemaDeltaKind.ValidationConstraintChanged, """$.Fields["Sub.Total"].ValidationConstraints"""),
            (SchemaDeltaKind.AddedOptionalField, """$.Fields["Optional.Field"]"""),
        ]);
    }

    /// <summary>Checks that metadata keys retain their categories while escaped as one literal member.</summary>
    [Fact]
    public void CompareEscapesLiteralMetadataKeysWithoutChangingCategories()
    {
        const string literalName = "customer[\"id\"]\\path\nkind";
        SchemaBaselineSnapshot baseline = Snapshot([], new Dictionary<string, string>
        {
            ["bounds.min"] = "before",
            ["ordinaryKey"] = "before",
        });
        SchemaBaselineSnapshot current = Snapshot([], new Dictionary<string, string>
        {
            ["bounds.min"] = "after",
            [literalName] = "present",
        });

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.CompatibleWarning);
        result.Deltas.Select(delta => (delta.Kind, delta.Path)).ShouldBe([
            (SchemaDeltaKind.BoundsChanged, """$.Metadata["bounds.min"]"""),
            (SchemaDeltaKind.MetadataChanged, """$.Metadata["customer[\"id\"]\\path\u000akind"]"""),
            (SchemaDeltaKind.MetadataChanged, "$.Metadata.ordinaryKey"),
        ]);
    }

    /// <summary>Checks that bracket notation uses the same diagnostic path budget.</summary>
    [Fact]
    public void CompareBoundsTheFormattedLiteralPath()
    {
        string name = new string('a', 250) + ".suffix";
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = Snapshot([new SchemaFieldContract(name, "String", "string", false, true)]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        string expectedPrefix = ("$.Fields[\"" + name + "\"]")[..256];
        result.Deltas.ShouldHaveSingleItem().Path.ShouldBe(expectedPrefix + "...");
        result.IsTruncated.ShouldBeFalse();
    }

    /// <summary>Checks that display quoting cannot change the legacy ordinal path selected by the cap.</summary>
    [Fact]
    public void CompareSelectsCappedMetadataBeforeFormattingPaths()
    {
        SchemaBaselineSnapshot baseline = Snapshot([], new Dictionary<string, string>
        {
            ["bounds.min"] = "before",
            ["ordinaryKey"] = "before",
        });
        SchemaBaselineSnapshot current = Snapshot([], new Dictionary<string, string>
        {
            ["bounds.min"] = "after",
            ["ordinaryKey"] = "after",
        });

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current, maxDeltaCount: 1);

        result.IsTruncated.ShouldBeTrue();
        SchemaDelta selected = result.Deltas.ShouldHaveSingleItem();
        selected.Kind.ShouldBe(SchemaDeltaKind.BoundsChanged);
        selected.Path.ShouldBe("""$.Metadata["bounds.min"]""");
    }

    /// <summary>Checks that clipped display paths stop before a split escape and retain complete escapes.</summary>
    [Theory]
    [InlineData('"', 1, "")]
    [InlineData('"', 2, "\\\"")]
    [InlineData('\\', 1, "")]
    [InlineData('\n', 1, "")]
    [InlineData('\n', 5, "")]
    [InlineData('\n', 6, "\\u000a")]
    public void CompareDoesNotSplitEscapesAtTheDisplayPathLimit(char escapedCharacter, int escapeUnitsBeforeLimit, string retainedEscape)
    {
        const string prefix = "$.Fields[\"";
        string leadingName = new('a', 256 - prefix.Length - escapeUnitsBeforeLimit);
        string name = leadingName + escapedCharacter + ".suffix";
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = Snapshot([new SchemaFieldContract(name, "String", "string", false, true)]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Deltas.ShouldHaveSingleItem().Path.ShouldBe(prefix + leadingName + retainedEscape + "...");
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

    private static SchemaBaselineSnapshot Snapshot(
        IReadOnlyList<SchemaFieldContract> fields,
        IReadOnlyDictionary<string, string>? metadata = null) {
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
            metadata ?? new Dictionary<string, string>());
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
