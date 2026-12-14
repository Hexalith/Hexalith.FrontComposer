using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Schema.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Diagnostics;

/// <summary>
/// Verifies the display length budget, safe truncation boundaries, and historical delta ordering.
/// </summary>
public sealed class SchemaMigrationDeltaPathTruncationTests {
    private const string PathPrefix = "$.Fields.";
    private const string QuotedPathPrefix = "$.Fields[\"";
    private const string TruncationMarker = "...";
    private const int FullPathLimit = 256;
    private const int ShortenedPathLimit = 257;

    // U+1F600 GRINNING FACE — an astral code point, i.e. a UTF-16 surrogate pair.
    private const string SurrogatePair = "\U0001F600";
    private static readonly int _displayPrefixLimit = GetDisplayPathLength() - TruncationMarker.Length;

    [Fact]
    public void Compare_RemovedFieldWithShortName_LeavesPathUntruncated() {
        string name = new('a', 32);

        string path = RemovedFieldPath(name);

        path.ShouldBe(PathPrefix + name);
        path.Length.ShouldBeLessThanOrEqualTo(FullPathLimit);
    }

    [Fact]
    public void Compare_RemovedFieldAtExactBoundary_LeavesPathUntruncated() {
        string name = new('a', FullPathLimit - PathPrefix.Length);

        string path = RemovedFieldPath(name);

        path.ShouldBe(PathPrefix + name);
        path.Length.ShouldBe(FullPathLimit);
        path.ShouldNotEndWith(TruncationMarker);
    }

    /// <summary>Verifies that a complete 256-unit quoted path retains its escape and closing delimiters.</summary>
    [Fact]
    public void Compare_QuotedFieldAtExactBoundary_LeavesPathUntruncated()
    {
        const string escape = "\\u0001";
        const string closing = "\"]";
        string leadingName = new('a', FullPathLimit - QuotedPathPrefix.Length - escape.Length - closing.Length);

        string path = RemovedFieldPath(leadingName + '\u0001');

        path.ShouldBe(QuotedPathPrefix + leadingName + escape + closing);
        path.Length.ShouldBe(FullPathLimit);
    }

    /// <summary>Compares ASCII paths against the Substring oracle and pins the 257-unit output limit.</summary>
    [Theory]
    [InlineData(SchemaDeltaKind.RemovedField)]
    [InlineData(SchemaDeltaKind.AddedOptionalField)]
    [InlineData(SchemaDeltaKind.AddedRequiredField)]
    public void Compare_FieldDeltaWithAsciiNameOverBoundary_FitsMarkerWithinBudget(SchemaDeltaKind expectedKind)
    {
        string name = new('a', FullPathLimit - PathPrefix.Length + 1);

        string path = FieldDeltaPath(name, expectedKind);

        path.ShouldBe(LegacySubstringOracle(PathPrefix + name));
        path.Length.ShouldBe(ShortenedPathLimit);
    }

    /// <summary>Verifies that truncation retains complete control escapes at the display cutoff.</summary>
    [Theory]
    [InlineData(4, "suffix", "")]
    [InlineData(6, "suffix", "\\u000a")]
    [InlineData(6, "\u0301suffix", "")]
    public void Compare_QuotedFieldWithControlEscapeAtCut_KeepsCompleteEscapes(
        int escapeUnitsBeforeBoundary, string suffix, string expectedEscape)
    {
        string leadingName = new('a', _displayPrefixLimit - QuotedPathPrefix.Length - escapeUnitsBeforeBoundary);

        string path = RemovedFieldPath(leadingName + '\n' + suffix);

        path.ShouldBe(QuotedPathPrefix + leadingName + expectedEscape + TruncationMarker);
        path.Length.ShouldBeLessThanOrEqualTo(ShortenedPathLimit);
    }

    /// <summary>Compares supplementary characters around the display cutoff against the Substring oracle.</summary>
    [Theory]
    [InlineData(SchemaDeltaKind.RemovedField, -2)]
    [InlineData(SchemaDeltaKind.RemovedField, -1)]
    [InlineData(SchemaDeltaKind.RemovedField, 0)]
    [InlineData(SchemaDeltaKind.AddedOptionalField, -2)]
    [InlineData(SchemaDeltaKind.AddedOptionalField, -1)]
    [InlineData(SchemaDeltaKind.AddedOptionalField, 0)]
    [InlineData(SchemaDeltaKind.AddedRequiredField, -2)]
    [InlineData(SchemaDeltaKind.AddedRequiredField, -1)]
    [InlineData(SchemaDeltaKind.AddedRequiredField, 0)]
    public void Compare_FieldDeltaWithSurrogatePairAroundCut_KeepsCompletePairs(
        SchemaDeltaKind expectedKind,
        int pairStartOffsetFromCut)
    {
        string leadingName = new('a', _displayPrefixLimit + pairStartOffsetFromCut - PathPrefix.Length);
        string name = leadingName + SurrogatePair + new string('b', 64);

        string path = FieldDeltaPath(name, expectedKind);

        path.ShouldBe(LegacySubstringOracle(PathPrefix + name));
        path.Length.ShouldBeLessThanOrEqualTo(ShortenedPathLimit);
        HasUnpairedSurrogate(path).ShouldBeFalse("an unpaired surrogate would encode non-deterministically downstream.");
    }

    /// <summary>Verifies that a truncated path keeps a base character and combining marks together.</summary>
    /// <param name="sequence">A base character followed by one or more combining marks.</param>
    /// <param name="unitsBeforeBoundary">UTF-16 code units within the sequence before the nominal cut.</param>
    /// <param name="isWholeSequenceRetained">Whether the complete sequence fits.</param>
    [Theory]
    [InlineData("e\u0301\u0323", 1, false)]
    [InlineData("e\u0301\u0323", 2, false)]
    [InlineData("e\u0301\u0323", 3, true)]
    [InlineData("a\u20DD", 1, false)]
    [InlineData("\u0915\u093E", 1, false)]
    [InlineData("e\U0001D165", 1, false)]
    [InlineData("e\U0001D165", 2, false)]
    [InlineData("e\U0001D165", 3, true)]
    [InlineData("\U00010400\u0301", 2, false)]
    public void CompareKeepsCombiningMarksWithTheirBaseAtTruncationBoundary(
        string sequence, int unitsBeforeBoundary, bool isWholeSequenceRetained)
    {
        string leading = new('a', _displayPrefixLimit - PathPrefix.Length - unitsBeforeBoundary);
        string path = RemovedFieldPath(leading + sequence + "Suffix");

        string expectedSequence = isWholeSequenceRetained ? sequence : string.Empty;
        path.ShouldBe(PathPrefix + leading + expectedSequence + TruncationMarker);
        path.Length.ShouldBeLessThanOrEqualTo(ShortenedPathLimit);
    }

    [Fact]
    public void Compare_FieldDeltaWithUnpairedLowSurrogatesAtCut_DropsMalformedSuffix()
    {
        string leading = new('a', _displayPrefixLimit - PathPrefix.Length - 2);
        string path = RemovedFieldPath(leading + "\uDC00\uDC01" + new string('b', 64));

        path.ShouldBe(PathPrefix + leading + TruncationMarker);
        HasUnpairedSurrogate(path).ShouldBeFalse();
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, false)]
    public void RemovedFieldOrderingUsesBoundedPaths(int maxDeltaCount, bool isTruncated)
    {
        string retainedName = new('A', FullPathLimit - PathPrefix.Length - 1);
        string exactLengthName = retainedName + "Z";
        // The raw ASCII name sorts ahead of the surrogate pair. Once the pair is cut at
        // the boundary, both longer paths sort first because their suffix starts with a dot.
        SchemaFieldContract[] fields = [
            new(exactLengthName, "String", "string", true, false),
            new(retainedName + SurrogatePair + "Second", "String", "string", true, false),
            new(retainedName + SurrogatePair + "First", "String", "string", true, false),
        ];
        SchemaBaselineSnapshot baseline = Snapshot(fields);
        // Nonstructural fields have the same canonical fingerprint in any input order.
        baseline = baseline with { Document = baseline.Document with { Fields = fields } };

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, Snapshot([]), maxDeltaCount);

        string boundedPath = (PathPrefix + retainedName)[.._displayPrefixLimit] + TruncationMarker;
        string[] expectedPaths = isTruncated ? [boundedPath] : [boundedPath, boundedPath, PathPrefix + exactLengthName];
        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.IsTruncated.ShouldBe(isTruncated);
        result.Deltas.Select(delta => delta.Path).ShouldBe(expectedPaths);
        result.Deltas.ShouldAllBe(delta => delta.Kind == SchemaDeltaKind.RemovedField);
    }

    /// <summary>Verifies that ordering and capped selection use historical keys when display paths coincide.</summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Compare_DistinctPathsWithEqualDisplayPrefixes_SelectsUsingHistoricalPaths(int maxDeltaCount, bool isTruncated)
    {
        string namePrefix = new('a', _displayPrefixLimit - PathPrefix.Length);
        var removed = new SchemaFieldContract(namePrefix + "ZBefore", "String", "string", true, false);
        var added = new SchemaFieldContract(namePrefix + "AAfter", "String", "string", true, false);

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(Snapshot([removed]), Snapshot([added]), maxDeltaCount);

        SchemaDeltaKind[] expectedKinds = isTruncated ? [SchemaDeltaKind.AddedRequiredField] : [SchemaDeltaKind.AddedRequiredField, SchemaDeltaKind.RemovedField];
        result.IsTruncated.ShouldBe(isTruncated);
        result.Deltas.Select(delta => delta.Kind).ShouldBe(expectedKinds);
        result.Deltas.ShouldAllBe(delta => delta.Path == PathPrefix + namePrefix + TruncationMarker);
    }

    [Theory]
    [InlineData(true, false, 4, false)]
    [InlineData(false, true, 6, false)]
    [InlineData(false, true, 4, true)]
    [InlineData(false, false, 4, true)] // The guide marker alone exceeds the budget.
    public void OrderingPreservesEncounterOrderForDistinctFindingsWithEqualBoundedPaths(
        bool requiresGuide,
        bool includeWarning,
        int maxDeltaCount,
        bool isTruncated)
    {
        string prefix = new('X', FullPathLimit - PathPrefix.Length);
        string boundedPath = (PathPrefix + prefix)[.._displayPrefixLimit] + TruncationMarker;
        List<SchemaFieldContract> baselineFields = [
            new(prefix + "Removed", "String", "string", true, false),
            new(prefix + "Changed", "String", "string", true, false),
        ];
        List<SchemaFieldContract> currentFields = [
            new(prefix + "Changed", "Int32", "number", true, false),
            new(prefix + "Added", "String", "string", true, false),
            new("AOptional", "String", "string", false, true),
        ];
        if (includeWarning)
        {
            var status = new SchemaFieldContract("BStatus", "Status", "string", true, false, EnumValues: ["Ready"]);
            baselineFields.Add(status);
            currentFields.Add(status with { EnumValues = ["Ready", "Blocked"] });
        }

        SchemaBaselineSnapshot baseline = Snapshot(baselineFields);
        baseline = baseline with { Provenance = baseline.Provenance with { RequiresMigrationGuide = requiresGuide } };
        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, Snapshot(currentFields), maxDeltaCount);

        // Removals are emitted before additions and changes, even when their original
        // field names sort later. The rank also takes precedence over shorter paths.
        List<(SchemaDeltaKind Kind, string Path)> expected = [
            (SchemaDeltaKind.RemovedField, boundedPath),
            (SchemaDeltaKind.AddedRequiredField, boundedPath),
        ];
        if (!isTruncated)
        {
            expected.Add((SchemaDeltaKind.TypeChanged, boundedPath));
        }

        if (!requiresGuide)
        {
            expected.Add((SchemaDeltaKind.MissingMigrationGuide, "$.Provenance.RequiresMigrationGuide"));
        }

        if (isTruncated)
        {
            expected.Add((SchemaDeltaKind.Truncated, "$.Deltas"));
        }
        else
        {
            if (includeWarning)
            {
                expected.Add((SchemaDeltaKind.EnumChanged, "$.Fields.BStatus.EnumValues"));
            }

            expected.Add((SchemaDeltaKind.AddedOptionalField, "$.Fields.AOptional"));
        }

        result.Decision.ShouldBe(SchemaCompatibilityDecision.Breaking);
        result.IsTruncated.ShouldBe(isTruncated);
        result.Deltas.Select(delta => (delta.Kind, delta.Path)).ShouldBe(expected);
    }

    private static bool HasUnpairedSurrogate(string value) {
        for (int i = 0; i < value.Length; i++) {
            char c = value[i];
            if (char.IsHighSurrogate(c)) {
                if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1])) {
                    return true;
                }

                i++;
                continue;
            }

            if (char.IsLowSurrogate(c)) {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Drives the analyzer's public entry point so the truncation is observed through the real
    /// delta pipeline rather than a private helper: a field present in the baseline and absent from
    /// the current snapshot emits a RemovedField delta whose path is <c>$.Fields.{name}</c>.
    /// </summary>
    private static string RemovedFieldPath(string fieldName)
        => FieldDeltaPath(fieldName, SchemaDeltaKind.RemovedField);

    private static string FieldDeltaPath(string fieldName, SchemaDeltaKind expectedKind) {
        var anchor = new SchemaFieldContract("Anchor", "String", "string", true, false);
        var changedField = new SchemaFieldContract(
            fieldName,
            "String",
            "string",
            expectedKind != SchemaDeltaKind.AddedOptionalField,
            expectedKind == SchemaDeltaKind.AddedOptionalField);

        SchemaBaselineSnapshot baseline;
        SchemaBaselineSnapshot current;
        switch (expectedKind) {
            case SchemaDeltaKind.RemovedField:
                baseline = Snapshot([anchor, changedField]);
                current = Snapshot([anchor]);
                break;
            case SchemaDeltaKind.AddedOptionalField:
            case SchemaDeltaKind.AddedRequiredField:
                baseline = Snapshot([anchor]);
                current = Snapshot([anchor, changedField]);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(expectedKind), expectedKind, "Unsupported field delta kind.");
        }

        SchemaMigrationDeltaResult result = SchemaMigrationDeltaAnalyzer.Compare(baseline, current);

        SchemaDelta delta = result.Deltas.ShouldHaveSingleItem();
        delta.Kind.ShouldBe(expectedKind);
        return delta.Path;
    }

    [SuppressMessage("Performance", "CA1845:Use span-based 'string.Concat'", Justification = "The legacy Substring implementation is the independent regression oracle.")]
    [SuppressMessage("Style", "IDE0057:Use range operator", Justification = "The legacy Substring implementation is the independent regression oracle.")]
    private static string LegacySubstringOracle(string path)
    {
        if (path.Length <= FullPathLimit)
        {
            return path;
        }

        int cut = _displayPrefixLimit;
        if (char.IsHighSurrogate(path[cut - 1]))
        {
            cut--;
        }

        return path.Substring(0, cut) + TruncationMarker;
    }

    private static int GetDisplayPathLength()
        => typeof(SchemaMigrationDeltaAnalyzer)
            .GetField("_maxDisplayPathLength", BindingFlags.NonPublic | BindingFlags.Static)?
            .GetRawConstantValue() is int maxDisplayPathLength
                ? maxDisplayPathLength
                : throw new InvalidOperationException("SchemaMigrationDeltaAnalyzer._maxDisplayPathLength is unavailable.");

    private static SchemaBaselineSnapshot Snapshot(IReadOnlyList<SchemaFieldContract> fields) {
        var document = new SchemaContractDocument(
            "frontcomposer.schema.contract.v1",
            SchemaContractFamily.ProjectionResource,
            "frontcomposer://Sales/projections/PathTruncation",
            "frontcomposer.projection-resource.v1",
            "Sales",
            "Sales.PathTruncationProjection",
            "frontcomposer://Sales/projections/PathTruncation",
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
                "story-11-21-path-truncation",
                requiresMigrationGuide: true),
            payload.Document,
            payload.Fingerprint);
    }
}
