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

    /// <summary>Describes the changed schema labels without disclosing validation values.</summary>
    [Fact]
    public void Compare_EnumAndValidationChanges_IdentifyLabelsWithoutConstraintValues()
    {
        SchemaFieldContract field = new("Status", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([field with
        {
            EnumValues = ["Shared", "retired", "Duplicate", "Duplicate"],
            ValidationConstraints = new Dictionary<string, string> { ["changed"] = "old secret", ["same"] = "same secret", ["removed/key"] = "removed secret" },
        }]);
        SchemaBaselineSnapshot current = Snapshot([field with
        {
            EnumValues = ["new member / \U0001F331", "Duplicate", "Shared", "New member"],
            ValidationConstraints = new Dictionary<string, string> { ["same"] = "same secret", ["changed"] = "new secret", ["added"] = "added secret" },
        }]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);
        result.Decision.ShouldBe(SchemaCompatibilityDecision.CompatibleWarning);
        result.IsTruncated.ShouldBeFalse();
        result.Deltas.Select(delta => (delta.Kind, delta.Path, delta.MessageKey)).ShouldBe([
            (SchemaDeltaKind.EnumChanged, "$.Fields.Status.EnumValues", "schema.delta.enum-changed"),
            (SchemaDeltaKind.ValidationConstraintChanged, "$.Fields.Status.ValidationConstraints", "schema.delta.validation-changed"),
        ]);
        result.Deltas[0].Parameters!.OrderBy(pair => pair.Key, StringComparer.Ordinal).ShouldBe([
            new("added1", "New member"), new("added2", "new member / \U0001F331"), new("removed1", "Duplicate"), new("removed2", "retired"),
        ]);
        result.Deltas[1].Parameters!.OrderBy(pair => pair.Key, StringComparer.Ordinal).ShouldBe([
            new("added1", "added"), new("changed1", "changed"), new("removed1", "removed/key"),
        ]);
    }

    /// <summary>Bounds added labels and accounts for unsafe and over-budget names.</summary>
    [Fact]
    public void Compare_ManyOrUnprintableChangedLabels_BoundsParametersAndCountsOmissions()
    {
        SchemaFieldContract field = new("Status", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([field]);
        SchemaBaselineSnapshot current = Snapshot([field with
        {
            EnumValues = ["E", "D", "C", "B", "A", "A\nmultiline", "A\u202Eformatting", new string('0', 65)],
        }]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.IsTruncated.ShouldBeFalse();
        result.Deltas.ShouldHaveSingleItem().Parameters!.OrderBy(pair => pair.Key, StringComparer.Ordinal).ShouldBe([
            new("added1", "A"), new("added2", "B"), new("added3", "C"), new("added4", "D"), new("addedOmitted", "4"),
        ]);
    }

    /// <summary>Ensures independent comparisons with the same details produce equivalent deltas.</summary>
    [Fact]
    public void Compare_RepeatedIdenticalInputs_ProduceEqualDeltaRecords()
    {
        SchemaFieldContract field = new("Status", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([field with { EnumValues = ["before"] }]);
        SchemaBaselineSnapshot current = Snapshot([field with { EnumValues = ["after"] }]);
        SchemaBaselineSnapshot other = Snapshot([field with { EnumValues = ["different"] }]);

        SchemaDelta first = SchemaMigrationDeltaAnalyzer.Compare(baseline, current).Deltas.ShouldHaveSingleItem();
        SchemaDelta repeated = SchemaMigrationDeltaAnalyzer.Compare(baseline, current).Deltas.ShouldHaveSingleItem();
        SchemaDelta different = SchemaMigrationDeltaAnalyzer.Compare(baseline, other).Deltas.ShouldHaveSingleItem();

        ReferenceEquals(first.Parameters, repeated.Parameters).ShouldBeFalse();
        first.ShouldBe(repeated);
        first.GetHashCode().ShouldBe(repeated.GetHashCode());
        first.ShouldNotBe(different);
    }

    /// <summary>Covers the inclusive length limit and both removal and change omission counts.</summary>
    [Fact]
    public void Compare_MissingVisibleBasesAndBoundaryLengths_ReportsOnlySafeLabels()
    {
        string maximumLength = new('x', 64);
        SchemaFieldContract field = new("Status", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([field with
        {
            EnumValues = [maximumLength, maximumLength + "x", "\u034f", "\u1160"],
            ValidationConstraints = new Dictionary<string, string> { ["\u0300"] = "old secret" },
        }]);
        SchemaBaselineSnapshot current = Snapshot([field with
        {
            ValidationConstraints = new Dictionary<string, string> { ["\u0300"] = "new secret" },
        }]);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        result.Deltas[0].Parameters!.OrderBy(pair => pair.Key, StringComparer.Ordinal).ShouldBe([
            new("removed1", maximumLength), new("removedOmitted", "3"),
        ]);
        result.Deltas[1].Parameters!.ShouldHaveSingleItem().ShouldBe(new("changedOmitted", "1"));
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

    /// <summary>
    /// Checks that the production metadata classification sets pass the startup disjointness
    /// invariant and that every member classifies exclusively into its expected delta kind.
    /// </summary>
    [Fact]
    public void MetadataCategoriesArePairwiseDisjoint()
    {
        IReadOnlyCollection<string> rendererKeys = SchemaMigrationDeltaAnalyzer.RendererCapabilityKeys;
        IReadOnlyList<string> boundsPrefixes = SchemaMigrationDeltaAnalyzer.BoundsKeyPrefixes;
        IReadOnlyCollection<string> skillCorpusKeys = SchemaMigrationDeltaAnalyzer.SkillCorpusKeys;

        rendererKeys.ShouldNotBeEmpty();
        boundsPrefixes.ShouldNotBeEmpty();
        skillCorpusKeys.ShouldNotBeEmpty();

        Should.NotThrow(() => SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(
            rendererKeys,
            boundsPrefixes,
            skillCorpusKeys));

        SchemaBaselineSnapshot baseline = Snapshot([], requiresMigrationGuide: true);

        foreach (string key in rendererKeys)
        {
            SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(
                baseline,
                Snapshot([], new Dictionary<string, string> { [key] = "value" }, requiresMigrationGuide: true));

            result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
            result.Deltas.ShouldHaveSingleItem().Kind.ShouldBe(SchemaDeltaKind.RendererCapabilityChanged);
        }

        foreach (string prefix in boundsPrefixes)
        {
            string sampleKey = prefix + "sample";
            SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(
                baseline,
                Snapshot([], new Dictionary<string, string> { [sampleKey] = "value" }, requiresMigrationGuide: true));

            result.Decision.ShouldBe(SchemaCompatibilityDecision.CompatibleWarning);
            result.Deltas.ShouldHaveSingleItem().Kind.ShouldBe(SchemaDeltaKind.BoundsChanged);
        }

        foreach (string key in skillCorpusKeys)
        {
            SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(
                baseline,
                Snapshot([], new Dictionary<string, string> { [key] = "value" }, requiresMigrationGuide: true));

            result.Decision.ShouldBe(SchemaCompatibilityDecision.CompatibleWarning);
            result.Deltas.ShouldHaveSingleItem().Kind.ShouldBe(SchemaDeltaKind.SkillCorpusResourceChanged);
        }

        SchemaMigrationDeltaResult fallback = SchemaMigrationDeltaAnalyzer.Compare(
            baseline,
            Snapshot([], new Dictionary<string, string> { ["description"] = "value" }, requiresMigrationGuide: true));

        fallback.Decision.ShouldBe(SchemaCompatibilityDecision.CompatibleWarning);
        fallback.Deltas.ShouldHaveSingleItem().Kind.ShouldBe(SchemaDeltaKind.MetadataChanged);
    }

    /// <summary>Checks that an exact key appearing in both renderer and skill sets fails validation.</summary>
    [Fact]
    public void ValidateMetadataClassificationSetsThrowsWhenRendererAndSkillKeysOverlap()
    {
        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(
                ["capability", "sharedKey"],
                ["bounds."],
                ["sharedKey", "samplePaths"]));

        exception.Message.ShouldContain("sharedKey");
    }

    /// <summary>Checks that a renderer capability key matching a bounds prefix fails validation.</summary>
    [Theory]
    [InlineData("bounds.")]
    [InlineData("bounds.capability")]
    public void ValidateMetadataClassificationSetsThrowsWhenRendererKeyMatchesBoundsPrefix(string overlappingKey)
    {
        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(
                ["capability", overlappingKey],
                ["bounds."],
                ["samplePaths"]));

        exception.Message.ShouldContain(overlappingKey);
        exception.Message.ShouldContain("bounds.");
    }

    /// <summary>Checks that a skill corpus key matching a bounds prefix fails validation.</summary>
    [Theory]
    [InlineData("bounds.")]
    [InlineData("bounds.samplePaths")]
    public void ValidateMetadataClassificationSetsThrowsWhenSkillKeyMatchesBoundsPrefix(string overlappingKey)
    {
        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(
                ["capability"],
                ["bounds."],
                ["samplePaths", overlappingKey]));

        exception.Message.ShouldContain(overlappingKey);
        exception.Message.ShouldContain("bounds.");
    }

    /// <summary>Checks that null, empty, or whitespace keys and prefixes fail validation.</summary>
    [Theory]
    [InlineData("renderer", null)]
    [InlineData("renderer", "")]
    [InlineData("renderer", "   ")]
    [InlineData("bounds", null)]
    [InlineData("bounds", "")]
    [InlineData("bounds", "   ")]
    [InlineData("skill", null)]
    [InlineData("skill", "")]
    [InlineData("skill", "   ")]
    public void ValidateMetadataClassificationSetsThrowsWhenKeyOrPrefixIsBlank(string targetSet, string? blankValue)
    {
        string[] rendererKeys = targetSet == "renderer" ? ["capability", blankValue!] : ["capability"];
        string[] boundsPrefixes = targetSet == "bounds" ? ["bounds.", blankValue!] : ["bounds."];
        string[] skillKeys = targetSet == "skill" ? ["samplePaths", blankValue!] : ["samplePaths"];

        _ = Should.Throw<InvalidOperationException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(
                rendererKeys,
                boundsPrefixes,
                skillKeys));
    }

    /// <summary>Checks that null collection arguments fail fast with <see cref="ArgumentNullException"/>.</summary>
    [Fact]
    public void ValidateMetadataClassificationSetsThrowsWhenCollectionArgumentIsNull()
    {
        Should.Throw<ArgumentNullException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(null!, ["bounds."], ["samplePaths"]))
            .ParamName.ShouldBe("rendererCapabilityKeys");

        Should.Throw<ArgumentNullException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(["capability"], null!, ["samplePaths"]))
            .ParamName.ShouldBe("boundsKeyPrefixes");

        Should.Throw<ArgumentNullException>(() =>
            SchemaMigrationDeltaAnalyzer.ValidateMetadataClassificationSets(["capability"], ["bounds."], null!))
            .ParamName.ShouldBe("skillCorpusKeys");
    }

    /// <summary>
    /// Checks that whitespace-padded supported algorithms on baseline or current snapshots do not
    /// trigger false <see cref="SchemaCompatibilityDecision.UnsupportedAlgorithm"/> decisions even
    /// when provenance bypasses constructor normalization.
    /// </summary>
    /// <param name="paddedAlgorithm">The whitespace-padded supported algorithm identifier.</param>
    [Theory]
    [InlineData("  " + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "  ")]
    [InlineData("\t" + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "\r\n")]
    [InlineData(" " + SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1 + "\n")]
    public void CompareAcceptsWhitespacePaddedSupportedAlgorithmOnBaselineOrCurrent(string paddedAlgorithm)
    {
        SchemaFieldContract numberField = new("Number", "String", "string", true, false);
        SchemaBaselineSnapshot baseline = Snapshot([numberField]);
        SchemaBaselineSnapshot additiveCurrent = Snapshot([
            numberField,
            new SchemaFieldContract("OptionalNote", "String", "string", false, true),
        ]);

        SchemaBaselineSnapshot paddedBaseline = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
        };
        SchemaBaselineSnapshot paddedCurrentExact = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
        };
        SchemaBaselineSnapshot paddedCurrentAdditive = additiveCurrent with
        {
            Provenance = additiveCurrent.Provenance with { FingerprintAlgorithm = paddedAlgorithm },
        };

        SchemaMigrationDeltaAnalyzer.Compare(paddedBaseline, baseline)
            .Decision.ShouldBe(SchemaCompatibilityDecision.Exact);
        SchemaMigrationDeltaAnalyzer.Compare(baseline, paddedCurrentExact)
            .Decision.ShouldBe(SchemaCompatibilityDecision.Exact);
        SchemaMigrationDeltaAnalyzer.Compare(paddedBaseline, paddedCurrentAdditive)
            .Decision.ShouldBe(SchemaCompatibilityDecision.AdditiveCompatible);
    }

    /// <summary>
    /// Checks that null, empty, whitespace-only, internal-whitespace, and unsupported algorithm
    /// identifiers still produce <see cref="SchemaCompatibilityDecision.UnsupportedAlgorithm"/>
    /// even when padded or injected via record <c>with</c>-mutation.
    /// </summary>
    /// <param name="invalidAlgorithm">The invalid or unsupported algorithm identifier.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    [InlineData("sha256 canonical")]
    [InlineData("  sha256 canonical  ")]
    [InlineData("frontcomposer.schema.sha256. canonical-json.v1")]
    [InlineData("frontcomposer.schema.sha256.canonical-json.v1 extra")]
    [InlineData("  frontcomposer.schema.unsupported.v99  ")]
    [InlineData("FRONTCOMPOSER.SCHEMA.SHA256.CANONICAL-JSON.V1")]
    public void CompareRejectsBlankInternalWhitespaceAndUnsupportedAlgorithms(string? invalidAlgorithm)
    {
        SchemaBaselineSnapshot baseline = Snapshot([]);
        SchemaBaselineSnapshot mutated = baseline with
        {
            Provenance = baseline.Provenance with { FingerprintAlgorithm = invalidAlgorithm! },
        };

        SchemaMigrationDeltaResult baselineResult = SchemaMigrationDeltaAnalyzer.Compare(mutated, baseline);
        baselineResult.Decision.ShouldBe(SchemaCompatibilityDecision.UnsupportedAlgorithm);
        baselineResult.DiagnosticId.ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        baselineResult.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#unsupported-algorithm");
        SchemaDelta baselineDelta = baselineResult.Deltas.ShouldHaveSingleItem();
        baselineDelta.Kind.ShouldBe(SchemaDeltaKind.CanonicalizerUnsupported);
        baselineDelta.Path.ShouldBe("$.fingerprintAlgorithm");

        SchemaMigrationDeltaResult currentResult = SchemaMigrationDeltaAnalyzer.Compare(baseline, mutated);
        currentResult.Decision.ShouldBe(SchemaCompatibilityDecision.UnsupportedAlgorithm);
        currentResult.DiagnosticId.ShouldBe("HFC-SCHEMA-UNSUPPORTED-ALGORITHM");
        currentResult.DocsLink.ShouldBe("https://docs.hexalith.dev/frontcomposer/schema-migration#unsupported-algorithm");
        SchemaDelta currentDelta = currentResult.Deltas.ShouldHaveSingleItem();
        currentDelta.Kind.ShouldBe(SchemaDeltaKind.CanonicalizerUnsupported);
        currentDelta.Path.ShouldBe("$.fingerprintAlgorithm");
    }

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
