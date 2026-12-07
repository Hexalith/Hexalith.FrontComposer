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

    /// <summary>Checks that every compatibility outcome emits a distinct diagnostic id and anchored docs link.</summary>
    [Fact]
    public void CompareEmitsDistinctDiagnosticIdsAndDocsLinksPerOutcome()
    {
        SchemaFieldContract numberField = new("Number", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([numberField]);
        SchemaBaselineSnapshot baselineWithGuide = Snapshot([numberField], requiresMigrationGuide: true);

        SchemaBaselineSnapshot additiveCurrent = Snapshot([
            numberField,
            new SchemaFieldContract("OptionalNote", "String", "string", false, true),
        ]);
        SchemaBaselineSnapshot warningCurrent = Snapshot(
            [numberField],
            metadata: new Dictionary<string, string> { ["bounds.min"] = "1" });
        SchemaBaselineSnapshot breakingCurrent = Snapshot([
            numberField with { TypeName = "Int32", JsonType = "number" },
        ]);
        SchemaBaselineSnapshot unsupportedAlgorithmBaseline = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = "frontcomposer.schema.unsupported.v99" },
        };
        SchemaBaselineSnapshot mismatchedCanonicalizerCurrent = baseline with
        {
            Provenance = baseline.Provenance with { CanonicalizerVersion = "future" },
        };

        (string Outcome, SchemaMigrationDeltaResult Result, SchemaCompatibilityDecision ExpectedDecision, string ExpectedId, string ExpectedLink)[] cases =
        [
            (
                "Exact",
                SchemaMigrationDeltaAnalyzer.Compare(baseline, baseline),
                SchemaCompatibilityDecision.Exact,
                "HFC-SCHEMA-EXACT",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#exact"),
            (
                "AdditiveCompatible",
                SchemaMigrationDeltaAnalyzer.Compare(baseline, additiveCurrent),
                SchemaCompatibilityDecision.AdditiveCompatible,
                "HFC-SCHEMA-COMPATIBLE-ADDITIVE",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#additive-compatible"),
            (
                "CompatibleWarning",
                SchemaMigrationDeltaAnalyzer.Compare(baseline, warningCurrent),
                SchemaCompatibilityDecision.CompatibleWarning,
                "HFC-SCHEMA-COMPATIBLE-WARNING",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#compatible-warning"),
            (
                "Breaking",
                SchemaMigrationDeltaAnalyzer.Compare(baselineWithGuide, breakingCurrent),
                SchemaCompatibilityDecision.Breaking,
                "HFC-SCHEMA-BREAKING",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#breaking"),
            (
                "MissingMigrationGuide",
                SchemaMigrationDeltaAnalyzer.Compare(baseline, breakingCurrent),
                SchemaCompatibilityDecision.Breaking,
                "HFC-SCHEMA-MISSING-MIGRATION-GUIDE",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#missing-migration-guide"),
            (
                "UnsupportedAlgorithm",
                SchemaMigrationDeltaAnalyzer.Compare(unsupportedAlgorithmBaseline, baseline),
                SchemaCompatibilityDecision.UnsupportedAlgorithm,
                "HFC-SCHEMA-UNSUPPORTED-ALGORITHM",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#unsupported-algorithm"),
            (
                "Unknown",
                SchemaMigrationDeltaAnalyzer.Compare(baseline, mismatchedCanonicalizerCurrent),
                SchemaCompatibilityDecision.Unknown,
                "HFC-SCHEMA-UNKNOWN",
                "https://docs.hexalith.dev/frontcomposer/schema-migration#unknown"),
        ];

        foreach ((string outcome, SchemaMigrationDeltaResult result, SchemaCompatibilityDecision expectedDecision, string expectedId, string expectedLink) in cases)
        {
            result.Decision.ShouldBe(expectedDecision, $"Outcome '{outcome}' returned an unexpected decision.");
            result.DiagnosticId.ShouldBe(expectedId, $"Outcome '{outcome}' returned an unexpected diagnostic id.");
            result.DocsLink.ShouldBe(expectedLink, $"Outcome '{outcome}' returned an unexpected docs link.");
            result.DiagnosticId.ShouldNotBe("HFC-SCHEMA-DELTA");
            result.DocsLink.ShouldNotBe("https://docs.hexalith.dev/frontcomposer/schema-migration");

            Uri.TryCreate(result.DocsLink, UriKind.Absolute, out Uri? uri).ShouldBeTrue();
            uri!.Scheme.ShouldBe("https");
            uri.Host.ShouldBe("docs.hexalith.dev");
            uri.AbsolutePath.ShouldBe("/frontcomposer/schema-migration");
            uri.Fragment.Length.ShouldBeGreaterThan(1);
        }

        cases.Select(item => item.Result.DiagnosticId).ShouldBeUnique();
        cases.Select(item => item.Result.DocsLink).ShouldBeUnique();
    }

    /// <summary>Checks that truncation under a one-item budget still preserves the missing-migration-guide diagnostic identity.</summary>
    [Theory]
    [InlineData(false, "HFC-SCHEMA-MISSING-MIGRATION-GUIDE", "https://docs.hexalith.dev/frontcomposer/schema-migration#missing-migration-guide")]
    [InlineData(true, "HFC-SCHEMA-BREAKING", "https://docs.hexalith.dev/frontcomposer/schema-migration#breaking")]
    public void ComparePreservesBreakingOutcomeDiagnosticUnderSingleItemBudget(
        bool requiresMigrationGuide,
        string expectedDiagnosticId,
        string expectedDocsLink)
    {
        SchemaBaselineSnapshot baseline = Snapshot(
            [
                new SchemaFieldContract("Alpha", "String", "string", true, false),
                new SchemaFieldContract("Bravo", "String", "string", true, false),
            ],
            requiresMigrationGuide: requiresMigrationGuide);
        SchemaBaselineSnapshot current = Snapshot([
            new SchemaFieldContract("Alpha", "Int32", "number", true, false),
        ]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current, maxDeltaCount: 1);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.IsTruncated.ShouldBeTrue();
        result.Deltas.Count.ShouldBe(1);
        result.DiagnosticId.ShouldBe(expectedDiagnosticId);
        result.DocsLink.ShouldBe(expectedDocsLink);
    }

    /// <summary>Checks that an unsupported algorithm on the current snapshot emits the unsupported-algorithm diagnostic.</summary>
    [Fact]
    public void CompareUnsupportedAlgorithmOnCurrentSnapshotEmitsUnsupportedAlgorithmDiagnostic()
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot current = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = "frontcomposer.schema.unsupported.v99" },
        };

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Decision.ShouldBe(SchemaCompatibilityDecision.UnsupportedAlgorithm);
        result.DiagnosticId.ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        result.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#unsupported-algorithm");
    }

    /// <summary>Checks that all Unknown analyzer paths emit the unknown diagnostic id and docs link.</summary>
    [Fact]
    public void CompareUnknownPathsEmitConsistentUnknownDiagnostic()
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot mismatchedTestVector = baseline with
        {
            Provenance = baseline.Provenance with { TestVectorId = "future-vector" },
        };
        string flippedHash = string.Concat(baseline.Fingerprint.Value[0] == '0' ? "1" : "0", baseline.Fingerprint.Value.AsSpan(1));
        SchemaBaselineSnapshot divergentFingerprint = baseline with
        {
            Fingerprint = baseline.Fingerprint with { Value = flippedHash },
        };

        SchemaMigrationDeltaResult testVectorResult = SchemaMigrationDeltaAnalyzer.Compare(baseline, mismatchedTestVector);
        SchemaMigrationDeltaResult divergentResult = SchemaMigrationDeltaAnalyzer.Compare(baseline, divergentFingerprint);

        testVectorResult.Decision.ShouldBe(SchemaCompatibilityDecision.Unknown);
        testVectorResult.DiagnosticId.ShouldBe("HFC-SCHEMA-UNKNOWN");
        testVectorResult.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#unknown");

        divergentResult.Decision.ShouldBe(SchemaCompatibilityDecision.Unknown);
        divergentResult.DiagnosticId.ShouldBe("HFC-SCHEMA-UNKNOWN");
        divergentResult.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#unknown");
    }

    /// <summary>Checks that every defined decision enum value maps uniquely and unrecognized values fall back cleanly.</summary>
    [Fact]
    public void ResolveOutcomeDiagnosticCoversAllDefinedDecisionsAndUnmappedFallback()
    {
        MethodInfo resolver = typeof(SchemaMigrationDeltaAnalyzer)
            .GetMethod("ResolveOutcomeDiagnostic", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("SchemaMigrationDeltaAnalyzer.ResolveOutcomeDiagnostic is unavailable.");

        List<(string DiagnosticId, string DocsLink)> outcomes = [];
        foreach (SchemaCompatibilityDecision decision in Enum.GetValues<SchemaCompatibilityDecision>())
        {
            (string DiagnosticId, string DocsLink) mapped = ((string, string))resolver.Invoke(null, [decision, false])!;
            mapped.DiagnosticId.ShouldStartWith("HFC-SCHEMA-");
            mapped.DiagnosticId.ShouldNotBe("HFC-SCHEMA-DELTA");
            mapped.DocsLink.ShouldStartWith("https://docs.hexalith.dev/frontcomposer/schema-migration#");
            outcomes.Add(mapped);
        }

        (string DiagnosticId, string DocsLink) missingGuide = ((string, string))resolver.Invoke(null, [SchemaCompatibilityDecision.Breaking, true])!;
        missingGuide.DiagnosticId.ShouldBe("HFC-SCHEMA-MISSING-MIGRATION-GUIDE");
        missingGuide.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#missing-migration-guide");
        outcomes.Add(missingGuide);

        outcomes.Select(item => item.DiagnosticId).ShouldBeUnique();
        outcomes.Select(item => item.DocsLink).ShouldBeUnique();

        (string DiagnosticId, string DocsLink) unmappedPositive = ((string, string))resolver.Invoke(null, [(SchemaCompatibilityDecision)999, false])!;
        (string DiagnosticId, string DocsLink) unmappedNegative = ((string, string))resolver.Invoke(null, [(SchemaCompatibilityDecision)(-1), true])!;
        unmappedPositive.ShouldBe(("HFC-SCHEMA-UNKNOWN", "https://docs.hexalith.dev/frontcomposer/schema-migration#unknown"));
        unmappedNegative.ShouldBe(("HFC-SCHEMA-UNKNOWN", "https://docs.hexalith.dev/frontcomposer/schema-migration#unknown"));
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
        IReadOnlyDictionary<string, string>? metadata = null,
        bool requiresMigrationGuide = false) {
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
                requiresMigrationGuide: requiresMigrationGuide),
            payload.Document,
            payload.Fingerprint);
    }
}
