using System.Globalization;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Integration;

/// <summary>
/// Verifies that SourceTools Level 2 template validation and manifest emission use the shared
/// <see cref="ProjectionTemplateContractVersion"/> and <see cref="CustomizationContractVersion"/> contracts.
/// </summary>
public sealed class ProjectionTemplateVersionParityTests
{
    /// <summary>
    /// Proves that the emitted template manifest contract version matches the shared runtime contract.
    /// </summary>
    [Fact]
    public void CompilerAndRuntimeSupportTheSameTemplateContract()
    {
        CustomizationContractVersion runtimeVersion = new(
            ProjectionTemplateContractVersion.Major,
            ProjectionTemplateContractVersion.Minor,
            ProjectionTemplateContractVersion.Build);

        CustomizationContractVersion.Unpack(ProjectionTemplateContractVersion.Current).ShouldBe(runtimeVersion);
        ProjectionTemplateMarkerParser.CanSelectContractVersion(ProjectionTemplateContractVersion.Current).ShouldBeTrue();

        GeneratorDriverRunResult result = RunGenerator(ProjectionTemplateContractVersion.Current);
        result.Results.Single().Exception.ShouldBeNull();
        result.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        string manifest = GetManifestSource(result);
        manifest.ShouldContain(
            $"public const int ContractVersion = {ProjectionTemplateContractVersion.Current.ToString(CultureInfo.InvariantCulture)};");
        manifest.ShouldContain("typeof(global::ParityFixtures.ParityTemplate)");
    }

    /// <summary>
    /// Proves that SourceTools selection and diagnostics match <see cref="CustomizationContractVersion.Compare(int, int)"/>
    /// across exact, build-drift, minor-drift, and major-mismatch packed versions.
    /// </summary>
    /// <param name="expectedContractVersion">The non-negative packed version supplied to the marker.</param>
    [Theory]
    [InlineData(ProjectionTemplateContractVersion.Current)]
    [InlineData(1_000_007)]
    [InlineData(1_005_007)]
    [InlineData(0)]
    [InlineData(2_000_000)]
    [InlineData(9_005_007)]
    [InlineData(int.MaxValue)]
    public void CompilerVersionValidationMatchesSharedCustomizationContract(int expectedContractVersion)
    {
        CustomizationContractVersionComparison expected = CustomizationContractVersion.Compare(
            expectedContractVersion,
            ProjectionTemplateContractVersion.Current);

        ProjectionTemplateMarkerParser.CanSelectContractVersion(expectedContractVersion).ShouldBe(expected.CanSelect);

        GeneratorDriverRunResult result = RunGenerator(expectedContractVersion);
        result.Results.Single().Exception.ShouldBeNull();

        if (!expected.ShouldReportDiagnostic)
        {
            result.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "HFC1035" || diagnostic.Id == "HFC1036");
        }
        else if (!expected.CanSelect || expected.Decision == CustomizationContractVersionDecision.MajorMismatch)
        {
            Diagnostic diagnostic = result.Diagnostics.Single(static item => item.Id == "HFC1035");
            diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
            string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
            message.ShouldContain($"marker requested major {expected.Expected.Major.ToString(CultureInfo.InvariantCulture)} (raw value {expectedContractVersion.ToString(CultureInfo.InvariantCulture)}).");
            result.Diagnostics.ShouldNotContain(static item => item.Id == "HFC1036");
        }
        else
        {
            Diagnostic diagnostic = result.Diagnostics.Single(static item => item.Id == "HFC1036");
            diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
            string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
            message.ShouldContain(
                $"Got: {expected.Expected.Major.ToString(CultureInfo.InvariantCulture)}.{expected.Expected.Minor.ToString(CultureInfo.InvariantCulture)}.{expected.Expected.Build.ToString(CultureInfo.InvariantCulture)} (raw value {expectedContractVersion.ToString(CultureInfo.InvariantCulture)}).");
            result.Diagnostics.ShouldNotContain(static item => item.Id == "HFC1035");
        }

        string manifest = GetManifestSource(result);
        manifest.Contains("typeof(global::ParityFixtures.ParityTemplate)", StringComparison.Ordinal)
            .ShouldBe(expected.CanSelect);
    }

    /// <summary>
    /// Proves that negative packed contract versions emit HFC1035 and suppress manifest inclusion without throwing.
    /// </summary>
    /// <param name="expectedContractVersion">A negative invalid packed contract version.</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(-1_000_000)]
    [InlineData(int.MinValue)]
    public void NegativePackedContractVersionEmitsHfc1035AndSuppressesDescriptorWithoutThrowing(int expectedContractVersion)
    {
        ProjectionTemplateMarkerParser.CanSelectContractVersion(expectedContractVersion).ShouldBeFalse();

        GeneratorDriverRunResult result = RunGenerator(expectedContractVersion);
        result.Results.Single().Exception.ShouldBeNull();

        Diagnostic diagnostic = result.Diagnostics.Single(static item => item.Id == "HFC1035");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        message.ShouldContain(
            $"installed: {ProjectionTemplateContractVersion.Major.ToString(CultureInfo.InvariantCulture)}.{ProjectionTemplateContractVersion.Minor.ToString(CultureInfo.InvariantCulture)}.{ProjectionTemplateContractVersion.Build.ToString(CultureInfo.InvariantCulture)}");
        message.ShouldContain($"raw value {expectedContractVersion.ToString(CultureInfo.InvariantCulture)}");
        result.Diagnostics.ShouldNotContain(static item => item.Id == "HFC1036");

        string manifest = GetManifestSource(result);
        manifest.ShouldNotContain("typeof(global::ParityFixtures.ParityTemplate)");
    }

    private static GeneratorDriverRunResult RunGenerator(int expectedContractVersion)
    {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            using Hexalith.FrontComposer.Contracts.Rendering;
            using Microsoft.AspNetCore.Components;

            namespace ParityFixtures;

            [Projection]
            public partial class ParityProjection
            {
                public int Count { get; set; }
            }

            [ProjectionTemplate(typeof(ParityProjection), {{expectedContractVersion.ToString(CultureInfo.InvariantCulture)}})]
            public partial class ParityTemplate : ComponentBase
            {
                [Parameter]
                public ProjectionTemplateContext<ParityProjection> Context { get; set; } = default!;
            }
            """;

        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());
        driver = driver.RunGenerators(compilation, ct);
        return driver.GetRunResult();
    }

    private static string GetManifestSource(GeneratorDriverRunResult result)
        => result.GeneratedTrees
            .Single(static tree => Path.GetFileName(tree.FilePath) == ProjectionTemplateManifestEmitter.GeneratedHintName)
            .GetText(TestContext.Current.CancellationToken)
            .ToString();
}
