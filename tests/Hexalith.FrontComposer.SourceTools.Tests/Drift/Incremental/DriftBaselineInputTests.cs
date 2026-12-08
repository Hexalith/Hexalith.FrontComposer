using System.Collections.Immutable;
using System.Text;

using Hexalith.FrontComposer.SourceTools.Drift;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Drift.Incremental;

/// <summary>
/// Regression tests for DW-786: <see cref="SourceText"/>-based incremental cache equality,
/// hash-code consistency, and deferred string materialization in <see cref="DriftBaselineInput"/>.
/// </summary>
public sealed class DriftBaselineInputTests
{
    private const string BaselinePath = "frontcomposer.drift-baseline.json";

    private const string ValidBaseline = """
        { "schemaVersion": "frontcomposer.generated-ui-baseline.v1",
          "algorithm": "frontcomposer-structural-v1",
          "contracts": [{ "family": "projection", "type": "TestDomain.OrderProjection", "boundedContext": "Orders",
            "properties": [{ "name": "OrderId", "category": "String", "nullable": false }] }] }
        """;

    /// <summary>
    /// Verifies that two inputs sharing the same <see cref="SourceText"/> instance compare equal
    /// and produce identical hash codes without invoking <see cref="SourceText.ToString()"/>.
    /// </summary>
    [Fact]
    public void SameSourceTextInstanceEqualsWithoutMaterializingString()
    {
        TrackingSourceText source = new(ValidBaseline);
        DriftBaselineInput first = new(BaselinePath, source);
        DriftBaselineInput second = new(BaselinePath, source);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
        source.ToStringCallCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that distinct <see cref="SourceText"/> instances with identical content compare equal
    /// both before and after hash computation without invoking <see cref="SourceText.ToString()"/>.
    /// </summary>
    [Fact]
    public void DistinctSourceTextWithIdenticalContentEqualsWithoutMaterializingString()
    {
        TrackingSourceText sourceA = new(ValidBaseline);
        TrackingSourceText sourceB = new(ValidBaseline);
        DriftBaselineInput first = new(BaselinePath, sourceA);
        DriftBaselineInput second = new(BaselinePath, sourceB);

        // Before GetHashCode (exercises chunk comparison in SourceText.ContentEquals).
        first.Equals(second).ShouldBeTrue();
        second.Equals(first).ShouldBeTrue();
        sourceA.ToStringCallCount.ShouldBe(0);
        sourceB.ToStringCallCount.ShouldBe(0);

        // After GetHashCode (exercises cached content-hash comparison).
        first.GetHashCode().ShouldBe(second.GetHashCode());
        first.Equals(second).ShouldBeTrue();
        second.Equals(first).ShouldBeTrue();
        sourceA.ToStringCallCount.ShouldBe(0);
        sourceB.ToStringCallCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies inequality across differing content, differing length, differing path, and null
    /// without invoking <see cref="SourceText.ToString()"/>.
    /// </summary>
    [Fact]
    public void DifferentContentOrLengthOrPathNotEqualWithoutMaterializingString()
    {
        TrackingSourceText baseSource = new("{\"a\":1}");
        TrackingSourceText sameLengthDifferent = new("{\"a\":2}");
        TrackingSourceText differentLength = new("{\"a\":10}");

        DriftBaselineInput baseline = new(BaselinePath, baseSource);
        DriftBaselineInput differentContent = new(BaselinePath, sameLengthDifferent);
        DriftBaselineInput longerContent = new(BaselinePath, differentLength);
        DriftBaselineInput differentPath = new("other/frontcomposer.drift-baseline.json", baseSource);

        baseline.Equals(differentContent).ShouldBeFalse();
        baseline.Equals(longerContent).ShouldBeFalse();
        baseline.Equals(differentPath).ShouldBeFalse();
        baseline.Equals(null).ShouldBeFalse();
        baseline.Equals((object?)null).ShouldBeFalse();
        baseline.Equals("not-a-baseline-input").ShouldBeFalse();

        baseSource.ToStringCallCount.ShouldBe(0);
        sameLengthDifferent.ToStringCallCount.ShouldBe(0);
        differentLength.ToStringCallCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that inputs built from different checksum algorithms, encodings, UTF-8 BOM streams,
    /// and raw strings compare equal with identical hash codes whenever decoded content matches.
    /// </summary>
    [Fact]
    public void CrossAlgorithmAndCrossEncodingSourceTextsMatchEqualityAndHashCode()
    {
        byte[] utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(ValidBaseline);
        byte[] utf8WithBom = [.. Encoding.UTF8.GetPreamble(), .. utf8NoBom];

        DriftBaselineInput[] equivalents =
        [
            new(BaselinePath, ValidBaseline),
            new(BaselinePath, SourceText.From(ValidBaseline)),
            new(BaselinePath, SourceText.From(ValidBaseline, Encoding.UTF8, SourceHashAlgorithm.Sha1)),
            new(BaselinePath, SourceText.From(ValidBaseline, Encoding.UTF8, SourceHashAlgorithm.Sha256)),
            new(BaselinePath, SourceText.From(ValidBaseline, Encoding.Unicode, SourceHashAlgorithm.Sha256)),
            new(BaselinePath, SourceText.From(utf8NoBom, utf8NoBom.Length, Encoding.UTF8, SourceHashAlgorithm.Sha1)),
            new(BaselinePath, SourceText.From(utf8WithBom, utf8WithBom.Length, Encoding.UTF8, SourceHashAlgorithm.Sha256)),
        ];

        int expectedHash = equivalents[0].GetHashCode();
        for (int i = 0; i < equivalents.Length; i++)
        {
            equivalents[i].GetHashCode().ShouldBe(expectedHash);
            for (int j = 0; j < equivalents.Length; j++)
            {
                equivalents[i].Equals(equivalents[j]).ShouldBeTrue();
            }
        }
    }

    /// <summary>
    /// Verifies that null <see cref="SourceText"/> inputs and empty string inputs compare equal
    /// with identical hash codes and materialize as <see cref="string.Empty"/>.
    /// </summary>
    [Fact]
    public void NullSourceTextAndEmptyStringMatchEqualityAndHashCode()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        DriftBaselineInput fromNull = new(BaselinePath, (SourceText?)null);
        DriftBaselineInput fromEmptyString = new(BaselinePath, string.Empty);
        DriftBaselineInput fromEmptySourceText = new(BaselinePath, SourceText.From(string.Empty));
        DriftBaselineInput fromNullAdditionalText = DriftBaselineInput.FromAdditionalText(
            new NullReturningAdditionalText(BaselinePath),
            ct);

        DriftBaselineInput[] empties = [fromNull, fromEmptyString, fromEmptySourceText, fromNullAdditionalText];
        int expectedHash = fromEmptyString.GetHashCode();

        foreach (DriftBaselineInput item in empties)
        {
            item.Text.ShouldBe(string.Empty);
            item.GetHashCode().ShouldBe(expectedHash);
            foreach (DriftBaselineInput other in empties)
            {
                item.Equals(other).ShouldBeTrue();
            }
        }
    }

    /// <summary>
    /// Verifies that <see cref="DriftBaselineInput.FromAdditionalText"/> does not eagerly call
    /// <see cref="SourceText.ToString()"/> until <see cref="DriftBaselineInput.Text"/> is read.
    /// </summary>
    [Fact]
    public void FromAdditionalTextDefersStringMaterializationUntilTextRead()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        TrackingSourceText source = new(ValidBaseline);
        TrackingAdditionalText additionalText = new(BaselinePath, source);

        DriftBaselineInput input = DriftBaselineInput.FromAdditionalText(additionalText, ct);

        source.ToStringCallCount.ShouldBe(0);
        input.Path.ShouldBe(BaselinePath);
        input.SourceText.ShouldBeSameAs(source);
        input.Text.ShouldBe(ValidBaseline);
        source.ToStringCallCount.ShouldBe(1);
    }

    /// <summary>
    /// Verifies multi-chunk (&gt; 32 KiB) edited <see cref="SourceText"/> comparison works across
    /// chunk boundaries without materializing a managed string.
    /// </summary>
    [Fact]
    public void MultiChunkChangedSourceTextComparesAccuratelyWithoutMaterializingString()
    {
        string prefix = new('a', 35_000);
        string fullContent = prefix + "TAIL";
        SourceText editedSource = SourceText.From(prefix + "XXXX")
            .WithChanges(new TextChange(new TextSpan(35_000, 4), "TAIL"));
        SourceText differentTailSource = SourceText.From(prefix + "XXXX")
            .WithChanges(new TextChange(new TextSpan(35_000, 4), "DIFF"));

        TrackingSourceText trackedEdited = new(editedSource);
        TrackingSourceText trackedPlain = new(fullContent);
        TrackingSourceText trackedDifferent = new(differentTailSource);

        DriftBaselineInput editedInput = new(BaselinePath, trackedEdited);
        DriftBaselineInput plainInput = new(BaselinePath, trackedPlain);
        DriftBaselineInput differentInput = new(BaselinePath, trackedDifferent);

        editedInput.Equals(plainInput).ShouldBeTrue();
        editedInput.GetHashCode().ShouldBe(plainInput.GetHashCode());
        editedInput.Equals(differentInput).ShouldBeFalse();

        trackedEdited.ToStringCallCount.ShouldBe(0);
        trackedPlain.ToStringCallCount.ShouldBe(0);
        trackedDifferent.ToStringCallCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies end-to-end incremental generator caching: unchanged baseline instances and fresh
    /// <see cref="AdditionalText"/> instances carrying identical content stay cached/unchanged
    /// without calling <see cref="SourceText.ToString()"/>, while modified baselines materialize
    /// once and report drift diagnostics.
    /// </summary>
    [Fact]
    public void IncrementalGeneratorUnchangedBaselineReusesCacheWithoutMaterializingString()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(SimpleSource());
        FrontComposerGenerator generator = new();

        TrackingSourceText initialSource = new(ValidBaseline);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: [new TrackingAdditionalText(BaselinePath, initialSource)],
            optionsProvider: CompilationHelper.DriftEnabledOptions(),
            parseOptions: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        // Run 1: initial cache miss materializes baseline text exactly once in DriftBaselineLoader.
        driver = driver.RunGenerators(compilation, ct);
        initialSource.ToStringCallCount.ShouldBe(1);

        // Run 2: unrelated syntax edit keeps LoadDriftBaselines cached with zero new ToString calls.
        SyntaxTree unrelatedTree = CSharpSyntaxTree.ParseText("public class Unrelated { }", cancellationToken: ct);
        CSharpCompilation compilation2 = compilation.AddSyntaxTrees(unrelatedTree);
        driver = driver.RunGenerators(compilation2, ct);

        GeneratorRunResult run2 = driver.GetRunResult().Results[0];
        run2.TrackedSteps["LoadDriftBaselines"]
            .SelectMany(static step => step.Outputs)
            .All(static output => output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
            .ShouldBeTrue();
        initialSource.ToStringCallCount.ShouldBe(1);

        // Run 3: fresh AdditionalText + distinct SourceText with identical content stays Unchanged
        // and NEVER calls ToString() on the replacement SourceText.
        TrackingSourceText identicalReplacementSource = new(ValidBaseline);
        driver = driver.ReplaceAdditionalTexts(
            ImmutableArray.Create<AdditionalText>(new TrackingAdditionalText(BaselinePath, identicalReplacementSource)));
        driver = driver.RunGenerators(compilation2, ct);

        GeneratorRunResult run3 = driver.GetRunResult().Results[0];
        run3.TrackedSteps["LoadDriftBaselines"]
            .SelectMany(static step => step.Outputs)
            .All(static output => output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
            .ShouldBeTrue();
        identicalReplacementSource.ToStringCallCount.ShouldBe(0);
        initialSource.ToStringCallCount.ShouldBe(1);

        // Run 4: modified baseline content invalidates LoadDriftBaselines, materializes once,
        // and reports structural drift (HFC1065).
        TrackingSourceText changedSource = new(ValidBaseline.Replace("OrderId", "LegacyOrderId", StringComparison.Ordinal));
        driver = driver.ReplaceAdditionalTexts(
            ImmutableArray.Create<AdditionalText>(new TrackingAdditionalText(BaselinePath, changedSource)));
        driver = driver.RunGenerators(compilation2, ct);

        GeneratorRunResult run4 = driver.GetRunResult().Results[0];
        run4.TrackedSteps["LoadDriftBaselines"]
            .SelectMany(static step => step.Outputs)
            .Any(static output => output.Reason == IncrementalStepRunReason.Modified)
            .ShouldBeTrue();
        changedSource.ToStringCallCount.ShouldBe(1);
        run4.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "HFC1065");
    }

    /// <summary>
    /// Verifies that when drift detection is disabled, candidate baseline files passing through
    /// <c>LoadDriftBaselines</c> never materialize a managed string via <see cref="SourceText.ToString()"/>.
    /// </summary>
    [Fact]
    public void IncrementalGeneratorDriftDisabledNeverMaterializesBaselineString()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(SimpleSource());
        FrontComposerGenerator generator = new();
        TrackingSourceText source = new(ValidBaseline);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: [new TrackingAdditionalText(BaselinePath, source)],
            optionsProvider: null,
            parseOptions: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        _ = driver.RunGenerators(compilation, ct);

        source.ToStringCallCount.ShouldBe(0);
    }

    private static string SimpleSource() => """
        using Hexalith.FrontComposer.Contracts.Attributes;
        namespace TestDomain;
        [BoundedContext("Orders")]
        [Projection]
        public partial class OrderProjection {
            public string OrderId { get; set; } = string.Empty;
        }
        """;

    private sealed class TrackingSourceText : SourceText
    {
        private readonly SourceText _inner;
        private int _toStringCallCount;

        internal TrackingSourceText(string text)
            : this(SourceText.From(text, Encoding.UTF8))
        {
        }

        internal TrackingSourceText(SourceText inner)
            : base(checksumAlgorithm: inner.ChecksumAlgorithm)
        {
            _inner = inner;
        }

        internal int ToStringCallCount => Volatile.Read(ref _toStringCallCount);

        public override Encoding? Encoding => _inner.Encoding;

        public override int Length => _inner.Length;

        public override char this[int position] => _inner[position];

        public override void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
            => _inner.CopyTo(sourceIndex, destination, destinationIndex, count);

        public override string ToString()
        {
            _ = Interlocked.Increment(ref _toStringCallCount);
            return _inner.ToString();
        }

        public override string ToString(TextSpan span)
        {
            _ = Interlocked.Increment(ref _toStringCallCount);
            return _inner.ToString(span);
        }
    }

    private sealed class TrackingAdditionalText(string path, SourceText sourceText) : AdditionalText
    {
        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => sourceText;
    }

    private sealed class NullReturningAdditionalText(string path) : AdditionalText
    {
        public override string Path { get; } = path;

        public override SourceText? GetText(CancellationToken cancellationToken = default) => null;
    }
}
