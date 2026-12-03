using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Schema.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Diagnostics;

/// <summary>
/// AC12 / T8 — when more than 25 deltas exist, the analyzer truncates the delta list but the
/// aggregate <see cref="SchemaCompatibilityDecision"/> still reflects the FULL pre-truncation
/// worst-case category. This test inserts a Breaking delta past index 25 and asserts the
/// truncated result still classifies as Breaking.
/// </summary>
public sealed class SchemaMigrationDeltaTruncationTests {
    [Fact]
    public void Compare_BreakingDeltaPastIndex25_StillProducesBreakingAggregate() {
        // 30 fields total: indexes 0..27 are added optional (compatible), indexes 28..29 add a
        // type-changed required field (Breaking). Index 28 sits past the truncation boundary.
        SchemaBaselineSnapshot baseline = Snapshot([
            new SchemaFieldContract("Anchor", "String", "string", true, false),
        ]);

        var currentFields = new SchemaFieldContract[30];
        currentFields[0] = new SchemaFieldContract("Anchor", "String", "string", true, false);
        for (int i = 1; i < 28; i++) {
            currentFields[i] = new SchemaFieldContract("Optional" + i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture), "String", "string", false, true);
        }

        // Indexes 28 and 29 add type-changes that, sorted ordinal, push them past index 25 of the
        // truncated delta list while keeping their Breaking decision intact in the aggregate.
        currentFields[28] = new SchemaFieldContract("XBreakingTypeChange", "Int32", "number", true, false);
        currentFields[29] = new SchemaFieldContract("YBreakingTypeChange", "Int32", "number", true, false);

        SchemaBaselineSnapshot current = Snapshot(currentFields);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.IsTruncated.ShouldBeTrue("AC12 anchor: more than 25 deltas should trigger truncation.");
        result.Decision.ShouldBe(
            SchemaCompatibilityDecision.Breaking,
            "AC12: truncation must not downgrade the aggregate decision; a Breaking delta past index 25 still wins.");
    }

    [Fact]
    public void Compare_ZeroBudget_RejectsTheArgument()
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);

        ArgumentOutOfRangeException error = Should.Throw<ArgumentOutOfRangeException>(
            () => SchemaMigrationDeltaAnalyzer.Compare(baseline, baseline, maxDeltaCount: 0));

        error.ParamName.ShouldBe("maxDeltaCount");
    }

    [Theory]
    [InlineData(25, false)]
    [InlineData(26, true)]
    public void Compare_AtAndAboveDefaultBudget_OnlyTruncatesWhenOverBudget(int fieldCount, bool expectedTruncation)
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = Snapshot([.. Enumerable.Range(0, fieldCount)
            .Select(index => new SchemaFieldContract(
                "Optional" + index.ToString("D2", System.Globalization.CultureInfo.InvariantCulture),
                "String", "string", false, true))]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.AdditiveCompatible);
        result.IsTruncated.ShouldBe(expectedTruncation);
        result.Deltas.Count.ShouldBe(25);
        result.Deltas.Count(delta => delta.Kind == SchemaDeltaKind.AddedOptionalField).ShouldBe(expectedTruncation ? 24 : 25);
        result.Deltas.Count(delta => delta.Kind == SchemaDeltaKind.Truncated).ShouldBe(expectedTruncation ? 1 : 0);
    }

    [Theory]
    [InlineData(1, false, false)]
    [InlineData(2, true, false)]
    [InlineData(3, true, true)]
    public void Compare_SmallBudgetForBreakingChanges_RetainsConcreteFinding(
        int maxDeltaCount,
        bool includesGuideMarker,
        bool includesTruncationMarker)
    {
        SchemaBaselineSnapshot baseline = Snapshot([
            new SchemaFieldContract("Anchor", "String", "string", true, false),
        ]);
        SchemaBaselineSnapshot current = Snapshot([
            new SchemaFieldContract("Anchor", "Int32", "number", true, false),
            new SchemaFieldContract("Required", "String", "string", true, false),
            new SchemaFieldContract("AnotherOptional", "String", "string", false, true),
            new SchemaFieldContract("Optional", "String", "string", false, true),
        ]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current, maxDeltaCount);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.IsTruncated.ShouldBeTrue();
        result.Deltas.Count.ShouldBe(maxDeltaCount);
        result.Deltas[0].Kind.ShouldBe(SchemaDeltaKind.TypeChanged);
        result.Deltas[0].Path.ShouldBe("$.Fields.Anchor.Type");
        result.Deltas.Any(delta => delta.Kind == SchemaDeltaKind.MissingMigrationGuide).ShouldBe(includesGuideMarker);
        result.Deltas.Any(delta => delta.Kind == SchemaDeltaKind.Truncated).ShouldBe(includesTruncationMarker);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Compare_SmallBudgetForAdditiveChanges_RetainsConcreteFinding(
        int maxDeltaCount,
        bool includesTruncationMarker)
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = Snapshot([
            new SchemaFieldContract("Zeta", "String", "string", false, true),
            new SchemaFieldContract("Bravo", "String", "string", false, true),
            new SchemaFieldContract("Alpha", "String", "string", false, true),
        ]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current, maxDeltaCount);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.AdditiveCompatible);
        result.IsTruncated.ShouldBeTrue();
        result.Deltas.Count.ShouldBe(maxDeltaCount);
        result.Deltas[0].Kind.ShouldBe(SchemaDeltaKind.AddedOptionalField);
        result.Deltas[0].Path.ShouldBe("$.Fields.Alpha");
        result.Deltas.Any(delta => delta.Kind == SchemaDeltaKind.Truncated).ShouldBe(includesTruncationMarker);
    }

    [Fact]
    public void Compare_OnlyAdditiveDeltasPast25_AggregatesToAdditiveCompatible() {
        // Counter-test: 30 added optional fields → all compatible-additive. The aggregate must
        // not over-correct to Breaking just because truncation occurred.
        SchemaBaselineSnapshot baseline = Snapshot([
            new SchemaFieldContract("Anchor", "String", "string", true, false),
        ]);

        var currentFields = new SchemaFieldContract[30];
        currentFields[0] = new SchemaFieldContract("Anchor", "String", "string", true, false);
        for (int i = 1; i < 30; i++) {
            currentFields[i] = new SchemaFieldContract("Optional" + i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture), "String", "string", false, true);
        }

        SchemaBaselineSnapshot current = Snapshot(currentFields);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.IsTruncated.ShouldBeTrue();
        result.Decision.ShouldBe(SchemaCompatibilityDecision.AdditiveCompatible);
    }

    [Theory]
    [InlineData(false, SchemaCompatibilityDecision.CompatibleWarning, SchemaDeltaKind.BoundsChanged)]
    [InlineData(true, SchemaCompatibilityDecision.Breaking, SchemaDeltaKind.RendererCapabilityChanged)]
    public void AggregatePreservesLateMetadataDecisionUnderTruncation(
        bool changeRenderer,
        SchemaCompatibilityDecision expectedDecision,
        SchemaDeltaKind expectedFirstFinding)
    {
        Dictionary<string, string> metadata = new(StringComparer.Ordinal) { ["bounds.take"] = "10" };
        if (changeRenderer)
        {
            metadata["outputContentType"] = "text/markdown";
        }

        // Optional fields are compared before metadata. Within metadata, the bounds warning
        // precedes the renderer change, so the aggregate cannot stop scanning after a warning.
        SchemaBaselineSnapshot current = Snapshot([
            new SchemaFieldContract("Alpha", "String", "string", false, true),
            new SchemaFieldContract("Bravo", "String", "string", false, true),
            new SchemaFieldContract("Zeta", "String", "string", false, true),
        ], metadata);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(Snapshot([]), current, maxDeltaCount: 3);

        result.Decision.ShouldBe(expectedDecision);
        result.IsTruncated.ShouldBeTrue();
        result.Deltas.Count.ShouldBe(3);
        result.Deltas[0].Kind.ShouldBe(expectedFirstFinding);
        result.Deltas[1].Kind.ShouldBe(changeRenderer ? SchemaDeltaKind.MissingMigrationGuide : SchemaDeltaKind.AddedOptionalField);
        result.Deltas[^1].Kind.ShouldBe(SchemaDeltaKind.Truncated);
        result.Deltas[^1].Decision.ShouldBe(expectedDecision);
    }

    [Fact]
    public void AggregateIsUnknownWhenFingerprintDiffersWithoutFindings()
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaFingerprint fingerprint = baseline.Fingerprint;
        string differentValue = string.Concat(fingerprint.Value[0] == '0' ? "1" : "0", fingerprint.Value.AsSpan(1));
        SchemaBaselineSnapshot current = baseline with { Fingerprint = fingerprint with { Value = differentValue } };

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Unknown);
        result.IsTruncated.ShouldBeFalse();
        result.Deltas.ShouldBeEmpty();
    }

    private static SchemaBaselineSnapshot Snapshot(
        IReadOnlyList<SchemaFieldContract> fields,
        IReadOnlyDictionary<string, string>? metadata = null) {
        var document = new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            "frontcomposer://Sales/projections/Truncation",
            "frontcomposer.projection-resource.v1",
            "Sales",
            "Sales.TruncationProjection",
            "frontcomposer://Sales/projections/Truncation",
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
                "story-8-6a-truncation",
                requiresMigrationGuide: false),
            payload.Document,
            payload.Fingerprint);
    }
}
