using System.Globalization;
using System.Text.Json;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

using static Hexalith.FrontComposer.SourceTools.Tests.Drift.DriftTestFixtures;

namespace Hexalith.FrontComposer.SourceTools.Tests.Drift.Comparison;

/// <summary>Verifies opt-in declaration description drift through the source generator.</summary>
public sealed class DriftContractDescriptionTests {
    [Theory]
    [InlineData("Projection", "\"Baseline\"", "Updated", true)]
    [InlineData("Command", "null", "Added", true)]
    [InlineData("Projection", "\"Removed\"", null, true)]
    [InlineData("Command", "\"Same\"", "Same", false)]
    [InlineData("Projection", null, "Present on source only", false)]
    public void ContractDescription_ReportsOnlyOptedInDifferences(
        string annotation, string? baselineValue, string? sourceDescription, bool expectDrift) {
        ArgumentNullException.ThrowIfNull(annotation);
        CSharpCompilation compilation = CreateCompilation(annotation, sourceDescription);
        GeneratorDriverRunResult result = CreateDriver(annotation, baselineValue)
            .RunGenerators(compilation, TestContext.Current.CancellationToken)
            .GetRunResult();
        var descriptionDrift = DescriptionDrift(result);

        if (!expectDrift) {
            descriptionDrift.ShouldBeEmpty();
            return;
        }

        Diagnostic diagnostic = descriptionDrift.ShouldHaveSingleItem();
        diagnostic.Properties["DeclarationName"].ShouldBe("TestDomain.OrderSpecimen");
        diagnostic.Properties["MemberName"].ShouldBe("<none>");
        diagnostic.Properties["BaselinePath"].ShouldBe("frontcomposer.drift-baseline.json");
    }

    [Theory]
    [InlineData("\"SENTINEL_PRIVATE_DESCRIPTION\"", "HFC1069")]
    [InlineData("[]", "HFC1064")]
    public void ContractDescription_FailsClosedForUntrustedBaseline(string baselineValue, string diagnosticId) {
        CSharpCompilation compilation = CreateCompilation("Projection", "Updated");
        GeneratorDriverRunResult result = CreateDriver("Projection", baselineValue)
            .RunGenerators(compilation, TestContext.Current.CancellationToken)
            .GetRunResult();

        Diagnostic diagnostic = result.Diagnostics.Where(diagnostic => diagnostic.Id == diagnosticId).ShouldHaveSingleItem();
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldNotContain("SENTINEL_PRIVATE_DESCRIPTION");
        DescriptionDrift(result).ShouldBeEmpty();
    }

    [Fact]
    public void DescriptionEditOnAnotherPartial_UpdatesDiagnosticsAndPreservesGeneratedBytes() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CreateCompilation("Projection", "Baseline");
        GeneratorDriver driver = CreateDriver("Projection", "\"Baseline\"").RunGenerators(compilation, cancellationToken);
        GeneratorDriverRunResult before = driver.GetRunResult();
        DescriptionDrift(before).ShouldBeEmpty();

        SyntaxTree oldDescriptionTree = compilation.SyntaxTrees.Last();
        SyntaxTree newDescriptionTree = oldDescriptionTree.WithChangedText(
            Microsoft.CodeAnalysis.Text.SourceText.From(DescriptionPartial("Changed")));
        CSharpCompilation changed = compilation.ReplaceSyntaxTree(oldDescriptionTree, newDescriptionTree);
        GeneratorDriverRunResult after = driver.RunGenerators(changed, cancellationToken).GetRunResult();

        DescriptionDrift(after).ShouldHaveSingleItem();
        GeneratedOutput(before).ShouldNotBeEmpty();
        GeneratedOutput(after).ShouldBe(GeneratedOutput(before));
    }

    private static IEnumerable<Diagnostic> DescriptionDrift(GeneratorDriverRunResult result)
        => result.Diagnostics.Where(static diagnostic => diagnostic.Id == "HFC1066"
            && diagnostic.Properties.TryGetValue("DriftKind", out string? kind)
            && kind == "Description");

    private static (string HintName, string Source)[] GeneratedOutput(GeneratorDriverRunResult result)
        => result.Results.Single().GeneratedSources
            .Select(static source => (source.HintName, source.SourceText.ToString()))
            .ToArray();

    private static CSharpCompilation CreateCompilation(string annotation, string? description)
        => CompilationHelper.CreateCompilation([
            $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [BoundedContext("Orders")]
            [{{annotation}}]
            public partial class OrderSpecimen {
                public string Id { get; set; } = string.Empty;
            }
            """,
            DescriptionPartial(description),
        ]);

    private static string DescriptionPartial(string? description) {
        string attribute = description is null
            ? string.Empty
            : "[System.ComponentModel.Description(" + JsonSerializer.Serialize(description) + ")]";

        return $$"""
            namespace TestDomain;

            {{attribute}}
            public partial class OrderSpecimen;
            """;
    }

    private static CSharpGeneratorDriver CreateDriver(string annotation, string? descriptionJson) {
        string family = annotation.ToLowerInvariant();
        string description = descriptionJson is null ? string.Empty : "\"description\": " + descriptionJson + ",";
        string derivable = family == "command" ? ", \"derivable\": false" : string.Empty;
        string baseline = $$"""
            { "schemaVersion": "frontcomposer.generated-ui-baseline.v1",
              "algorithm": "frontcomposer-structural-v1",
              "contracts": [{
                "family": "{{family}}", "type": "TestDomain.OrderSpecimen", "boundedContext": "Orders",
                {{description}}
                "properties": [{ "name": "Id", "category": "String", "nullable": false{{derivable}} }]
              }]
            }
            """;

        return CSharpGeneratorDriver.Create(
            generators: [new FrontComposerGenerator().AsSourceGenerator()],
            additionalTexts: [new InMemoryAdditionalText("frontcomposer.drift-baseline.json", baseline)],
            optionsProvider: CompilationHelper.DriftEnabledOptions());
    }
}
