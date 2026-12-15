using System.Globalization;
using System.Text;

using Hexalith.FrontComposer.SourceTools.Tests.Parsing.TestFixtures;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Integration;

public partial class GeneratorDriverTests {
    [Fact]
    public void NestedProjectionsWithTheSameLeafNameCompileAndRetainTheirTypeIdentities()
    {
        const string nestedSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            public partial class @event
            {
                public partial class Department
                {
                    [BoundedContext("Nested")]
                    [Projection]
                    public partial class SharedProjection
                    {
                        public string Name { get; set; } = string.Empty;
                    }
                }
            }

            public partial class Outer
            {
                [BoundedContext("Nested")]
                [Projection]
                public partial class SharedProjection
                {
                    public int Count { get; set; }
                }
            }

            public partial class outer
            {
                [BoundedContext("Nested")]
                [Projection]
                public partial class SharedProjection { public int Count { get; set; } }
            }

            public partial class Café
            {
                [BoundedContext("Nested")]
                [Projection]
                public partial class SharedProjection { public int Count { get; set; } }
            }

            public partial class Cafè
            {
                [BoundedContext("Nested")]
                [Projection]
                public partial class SharedProjection { public int Count { get; set; } }
            }
            """;
        const string topLevelSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [BoundedContext("Nested")]
            [Projection]
            public partial class SharedProjection
            {
                public bool IsEnabled { get; set; }
            }

            [BoundedContext("Nested")]
            [Projection]
            public partial class Outer_1SharedProjection { public int Count { get; set; } }
            """;
        const string existingNamespace = "namespace FrontComposerGeneratedNestedProjections; public class Existing {}";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation([nestedSource, topLevelSource, existingNamespace]);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, cancellationToken);

        diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        using MemoryStream assembly = new();
        var emission = output.Emit(assembly, cancellationToken: cancellationToken);
        emission.Success.ShouldBeTrue(string.Join(Environment.NewLine, emission.Diagnostics));

        var generated = driver.GetRunResult().Results.Single().GeneratedSources;
        generated.Select(result => result.HintName).Distinct(StringComparer.OrdinalIgnoreCase)
            .Count().ShouldBe(generated.Length);
        generated.Count(result => result.HintName.StartsWith("--nested-projection-", StringComparison.Ordinal))
            .ShouldBe(5 * 5);
        generated.ShouldAllBe(result => result.HintName == Path.GetFileName(result.HintName));
        var topLevelOnly = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(CompilationHelper.CreateCompilation(topLevelSource), cancellationToken)
            .GetRunResult().Results.Single().GeneratedSources;
        foreach (GeneratedSourceResult topLevel in topLevelOnly.Where(result => result.HintName.StartsWith("TestDomain.", StringComparison.Ordinal)))
        {
            generated.Single(result => result.HintName == topLevel.HintName)
                .SourceText.ToString().ShouldBe(topLevel.SourceText.ToString());
        }

        string view = generated.Single(result => result.HintName.EndsWith(".g.razor.cs", StringComparison.Ordinal)
            && result.SourceText.ToString().Contains("global::TestDomain.@event.Department.SharedProjection", StringComparison.Ordinal)).SourceText.ToString();
        view.ShouldContain("namespace FrontComposerGeneratedNestedProjections_.TestDomain;");
        view.ShouldContain("Nested:TestDomain.event+Department+SharedProjection");
        view.ShouldContain("typeof(global::TestDomain.@event.Department.SharedProjection)");
        GeneratedSourceResult manifest = generated.Single(result => result.HintName == "FrontComposerMcpManifest.g.cs");
        const string nestedUriPrefix = "frontcomposer://Nested/projections/nested/";
        string[] literals = manifest.SyntaxTree.GetRoot(cancellationToken).DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.StringLiteralToken))
            .Select(token => token.ValueText).ToArray();
        literals.ShouldContain("frontcomposer://Nested/projections/SharedProjection");
        literals.ShouldContain("frontcomposer://Nested/projections/Outer_1SharedProjection");
        string[] nestedUris = literals.Where(literal => literal.StartsWith(nestedUriPrefix, StringComparison.Ordinal)).ToArray();
        nestedUris.Distinct(StringComparer.OrdinalIgnoreCase).Count().ShouldBe(5);
        string[] nestedTypeNames = nestedUris.Select(uri => Encoding.UTF8.GetString(Convert.FromHexString(uri[nestedUriPrefix.Length..]))).ToArray();
        nestedTypeNames.ShouldBe([
            "TestDomain.event+Department+SharedProjection", "TestDomain.Outer+SharedProjection", "TestDomain.outer+SharedProjection",
            "TestDomain.Café+SharedProjection", "TestDomain.Cafè+SharedProjection",
        ], ignoreOrder: true);
        foreach (string typeName in nestedTypeNames)
        {
            literals.ShouldContain(typeName);
        }
    }

    [Theory]
    [InlineData("public", "private", "HiddenProjection")]
    [InlineData("internal", "public", "Container")]
    public void NonPublicNestedProjectionReportsAnActionableDiagnosticAndSkipsEmission(
        string containerAccessibility,
        string projectionAccessibility,
        string nonPublicType)
    {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            {{containerAccessibility}} partial class Container
            {
                [Projection]
                {{projectionAccessibility}} partial class HiddenProjection { public int Count { get; set; } }
            }

            [Projection]
            public partial class PublicProjection { public int Count { get; set; } }
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGeneratorsAndUpdateCompilation(CompilationHelper.CreateCompilation(source), out Compilation output, out var diagnostics, cancellationToken);

        Diagnostic warning = diagnostics.Single(diagnostic => diagnostic.Id == "HFC1004");
        string message = warning.GetMessage(CultureInfo.InvariantCulture);
        message.ShouldContain("non-public declaration '" + nonPublicType + "'");
        message.ShouldContain("Make the nested projection and every containing type public");
        warning.Location.GetLineSpan().Path.ShouldBe("Test0.cs");
        output.GetDiagnostics(cancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        var generated = driver.GetRunResult().Results.Single().GeneratedSources;
        generated.ShouldContain(result => result.HintName == "TestDomain.PublicProjection.g.razor.cs");
        generated.ShouldNotContain(result => result.SourceText.ToString().Contains("HiddenProjection", StringComparison.Ordinal));
    }

    [Fact]
    public void KeywordNamespaceUsesValidHintsAndCompilableSource() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace @class.Sample;

            [BoundedContext("KeywordExample")]
            [Projection]
            public partial class SampleProjection {
                public string Name { get; set; } = string.Empty;
            }

            [BoundedContext("KeywordExample")]
            [Command]
            public sealed class SampleCommand {
                public string MessageId { get; set; } = string.Empty;
                public string Name { get; set; } = string.Empty;
            }
            """;
        string caseVariant = source.Replace("@class.Sample", "Class.Sample", StringComparison.Ordinal);
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation([source, caseVariant]);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out var diagnostics, ct);

        diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string[] hints = driver.GetRunResult().Results.Single().GeneratedSources.Select(s => s.HintName).ToArray();
        hints.ShouldContain("-class.Sample.SampleProjection.g.razor.cs");
        hints.ShouldContain("-class.Sample.SampleCommand.CommandForm.g.razor.cs");
        hints.ShouldContain("Class.Sample.SampleProjection.g.razor.cs");
        string manifest = driver.GetRunResult().Results.Single().GeneratedSources
            .Single(generated => generated.HintName == "FrontComposerMcpManifest.g.cs").SourceText.ToString();
        manifest.ShouldContain("\"class.Sample.SampleCommand\"");
        manifest.ShouldContain("\"class.Sample.SampleProjection\"");
        manifest.ShouldNotContain("@class.Sample");
        manifest.ShouldContain("KeywordExample.-class.Sample.SampleCommand.Execute");
        manifest.ShouldContain("KeywordExample.Class.Sample.SampleCommand.Execute");
        output.GetDiagnostics(ct).Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
    }

    [Fact]
    public void RunGenerators_LiteralEdgeCases_ViewAndMcpSourcesCompileAndRoundTripConstants() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        const string edge = "quote:\" slash:\\ controls:\0\a\b\f\n\r\t\v next:\u0085 line:\u2028 paragraph:\u2029 end";
        string inputLiteral = Hexalith.FrontComposer.SourceTools.Emitters.GeneratedLiteral.Escape(edge);
        string source = $$"""
            using System.ComponentModel.DataAnnotations;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace LiteralFixtures;

            [Projection]
            public partial class LiteralProjection {
                [Display(Name = "{{inputLiteral}}")]// Literal edge-case input.
                public string Value { get; set; } = string.Empty;
                [Display(Name = " \t ")]
                public string BlankLabel { get; set; } = string.Empty;
                [Display(Name = " \u2029 Visible label \u2029")]
                public string PaddedLabel { get; set; } = string.Empty;
            }

            [Command]
            public sealed class LabelCommand {
                public string MessageId { get; set; } = string.Empty;
                [Display(Name = " \t ")]
                public string BlankLabel { get; set; } = string.Empty;
                [Display(Name = " \u2029 Visible label \u2029")]
                public string PaddedLabel { get; set; } = string.Empty;
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, cancellationToken);
        GeneratorDriverRunResult result = driver.GetRunResult();
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(result.GeneratedTrees.ToArray());

        result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        outputCompilation.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated view and MCP manifest sources with literal edge cases must compile.");

        foreach (string hintName in new[] {
            "LiteralFixtures.LiteralProjection.g.razor.cs",
            "FrontComposerMcpManifest.g.cs",
        }) {
            SyntaxTree generatedTree = result.GeneratedTrees.Single(tree => Path.GetFileName(tree.FilePath) == hintName);
            generatedTree.GetRoot(cancellationToken).DescendantTokens()
                .Where(token => token.IsKind(SyntaxKind.StringLiteralToken))
                .Select(token => token.ValueText)
                .ShouldContain(edge, $"{hintName} must recover the original runtime string constant.");
        }

        SyntaxTree projectionView = result.GeneratedTrees.Single(tree =>
            Path.GetFileName(tree.FilePath) == "LiteralFixtures.LiteralProjection.g.razor.cs");
        string[] projectionLabels = projectionView.GetRoot(cancellationToken).DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.StringLiteralToken))
            .Select(token => token.ValueText).ToArray();
        projectionLabels.ShouldContain("Blank Label");
        projectionLabels.ShouldContain("Visible label");

        string commandForm = result.GeneratedTrees.Single(tree =>
            Path.GetFileName(tree.FilePath) == "LiteralFixtures.LabelCommand.CommandForm.g.razor.cs").ToString();
        commandForm.ShouldContain("ResolveLabel(\"BlankLabel\", \"Blank Label\", false)");
        commandForm.ShouldContain("ResolveLabel(\"PaddedLabel\", \"Visible label\", true)");
    }

    [Fact]
    public void RunGenerators_BasicProjection_Produces6Files() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.BasicProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        // Story 6-2 emits one Level 2 template manifest; Story 8-1 adds one MCP manifest.
        result.GeneratedTrees.Length.ShouldBe(7, "Generator should produce 5 files per projection plus shared Level 2 and MCP manifests");

        // Verify file names (namespace-qualified hint names for collision safety)
        string[] fileNames = result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("TestDomain.CounterProjection.g.razor.cs");
        fileNames.ShouldContain("TestDomain.CounterProjectionFeature.g.cs");
        fileNames.ShouldContain("TestDomain.CounterProjectionActions.g.cs");
        fileNames.ShouldContain("TestDomain.CounterProjectionReducers.g.cs");
        fileNames.ShouldContain("TestDomain.CounterProjectionRegistration.g.cs");
        fileNames.ShouldContain("__FrontComposerProjectionTemplatesRegistration.g.cs");
        fileNames.ShouldContain("FrontComposerMcpManifest.g.cs");

        // Verify generated code compiles
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code should compile without errors");
    }

    [Fact]
    public void RunGenerators_AllFieldTypesProjection_GeneratedCodeCompiles() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.AllFieldTypesProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(7);

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code should compile without errors");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_UnsupportedFieldProjection_GeneratedCodeCompiles() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.UnsupportedFieldProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic warning = result.Diagnostics.Single(d => d.Id == "HFC1002"
            && d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Property 'DictField'", StringComparison.Ordinal));
        warning.Severity.ShouldBe(DiagnosticSeverity.Warning);

        string view = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.UnsupportedFieldProjection.g.razor.cs")
            .GetText(ct).ToString();
        view.ShouldContain("UnsupportedTypeName = fieldName switch");
        view.ShouldContain("\"DictField\" => \"System.Collections.Generic.Dictionary\",");
        view.ShouldContain("renderDefault: __ctx => RenderTemplateDefaultField(__ctx.Parent, \"DictField\"");

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code should compile even with unsupported field warnings");
    }

    [Fact]
    public void RunGenerators_MultipleProjectionTypes_AllProcessed() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string[] sources =
        [
            TestSources.BasicProjection,
            TestSources.MultiAttributeProjection,
        ];
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(sources);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(12, "Two projections should produce 10 files plus shared Level 2 and MCP manifests");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_NoAnnotatedTypes_ReportsHfc1001() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = @"
namespace TestDomain;

public class NotAProjection
{
    public string Name { get; set; } = string.Empty;
}";
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        // Story 6-2 T3 — even when no projections/commands exist, the empty Level 2 manifest is
        // still emitted so registry registration code remains stable for adopter assemblies.
        result.GeneratedTrees.Length.ShouldBe(1);
        result.GeneratedTrees[0].FilePath.ShouldEndWith("__FrontComposerProjectionTemplatesRegistration.g.cs");
        result.Diagnostics.Count(d => d.Id == "HFC1001").ShouldBe(1);
    }

    [Fact]
    public void RunGenerators_CommandOnlyCompilation_DoesNotReportHfc1001() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public partial class SubmitOrderCommand
{
    public string Name { get; set; } = string.Empty;
}";
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Id == "HFC1001").ShouldBeEmpty();
        // Story 2-3 expanded command-pipeline emission: form, actions, lifecycle feature, registration,
        // density-driven renderer, LastUsed subscriber, and per-command lifecycle bridge — 7 trees for
        // non-FullPage densities. Story 6-2 adds the Level 2 template manifest; Story 8-1 adds MCP.
        result.GeneratedTrees.Length.ShouldBe(9, "Command-only compilations should emit command artifacts plus shared Level 2 and MCP manifests");

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated command-only code should compile without errors");
    }

    [Fact]
    public void RunGenerators_BadgeMappingProjection_GeneratedCodeCompiles() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.BadgeMappingProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code should compile without errors");
    }

    [Fact]
    public void RunGenerators_BoundedContextGrouping_NoHintNameCrash() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string[] sources =
        [
            @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[BoundedContext(""Orders"")]
[Projection]
public partial class OrderProjection
{
    public string Name { get; set; } = string.Empty;
}",
            @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[BoundedContext(""Orders"")]
[Projection]
public partial class OrderItemProjection
{
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}",
        ];
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(sources);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(12, "Two projections should produce 10 files plus shared Level 2 and MCP manifests");

        // Verify both registration files contribute to same partial class (namespace-qualified hint names)
        string[] fileNames = result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("TestDomain.OrderProjectionRegistration.g.cs");
        fileNames.ShouldContain("TestDomain.OrderItemProjectionRegistration.g.cs");

        // Verify all generated code compiles together (partial classes merge)
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Two projections sharing BoundedContext should compile together");
    }

    [Fact]
    public void RunGenerators_DisplayLabel_PropagatedToRegistration() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.DisplayLabelProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        // Find the projection-registration file (excluding the Story 6-2 Level 2 template manifest)
        // and verify it contains the display label.
        SyntaxTree registrationTree = result.GeneratedTrees
            .Single(t => System.IO.Path.GetFileName(t.FilePath).EndsWith("ProjectionRegistration.g.cs", StringComparison.Ordinal));
        string registrationSource = registrationTree.GetText(ct).ToString();
        registrationSource.ShouldContain("Commandes");

        // Verify all generated code compiles
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code with DisplayLabel should compile without errors");
    }

    [Fact]
    public void RunGenerators_BoundedContextXmlCharacters_EscapesRegistrationXmlDoc() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [BoundedContext("Orders <North> & \"Priority\"", DisplayLabel = "Priority Orders")]
            [Projection]
            public partial class OrderProjection
            {
                public string Id { get; set; } = string.Empty;
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        SyntaxTree registrationTree = result.GeneratedTrees
            .Single(t => System.IO.Path.GetFileName(t.FilePath).EndsWith("ProjectionRegistration.g.cs", StringComparison.Ordinal));
        string registrationSource = registrationTree.GetText(ct).ToString();
        registrationSource.ShouldContain("Orders &lt;North&gt; &amp; &quot;Priority&quot;");
        registrationSource.ShouldNotContain("/// Domain registration for <see cref=\"OrderProjection\"/> in the \"Orders <North>");

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS1570")
            .ShouldBeEmpty("Generated registration XML docs must stay escaped and compile cleanly.");
    }

    [Fact]
    public void RunGenerators_SameNameDifferentNamespace_NoHintNameCollision() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string[] sources =
        [
            @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace NamespaceA;

[BoundedContext(""DomainA"")]
[Projection]
public partial class SharedProjection
{
    public string Name { get; set; } = string.Empty;
}",
            @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace NamespaceB;

[BoundedContext(""DomainB"")]
[Projection]
public partial class SharedProjection
{
    public int Count { get; set; }
}",
        ];
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(sources);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(12, "Two same-named projections in different namespaces should produce 10 files plus shared Level 2 and MCP manifests");

        // Verify namespace-qualified hint names prevent collision
        string[] fileNames = result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("NamespaceA.SharedProjection.g.razor.cs");
        fileNames.ShouldContain("NamespaceB.SharedProjection.g.razor.cs");

        // Verify all generated code compiles
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Same-named projections in different namespaces should compile together");
    }

    [Fact]
    public void RunGenerators_GlobalNamespaceProjection_HintNameHasNoNamespacePrefix() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            [Projection]
            public partial class GlobalProjection
            {
                public string Name { get; set; } = string.Empty;
            }

            public partial class GlobalProjectionView
            {
                public static string ReadGeneratedProjectionType() => ProjectionTypeFromViewKey();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(7, "Global namespace projection should produce 5 files plus shared Level 2 and MCP manifests");

        // Verify hint names have no namespace prefix (just TypeName)
        string[] fileNames = result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("GlobalProjection.g.razor.cs");
        fileNames.ShouldContain("GlobalProjectionFeature.g.cs");
        fileNames.ShouldContain("GlobalProjectionActions.g.cs");
        fileNames.ShouldContain("GlobalProjectionReducers.g.cs");
        fileNames.ShouldContain("GlobalProjectionRegistration.g.cs");

        string razorSource = result.GeneratedTrees
            .Single(tree => System.IO.Path.GetFileName(tree.FilePath) == "GlobalProjection.g.razor.cs")
            .GetText(ct)
            .ToString();
        razorSource.ShouldContain("separator >= 0 && separator < _viewKey.Length - 1");
        razorSource.ShouldContain("private const string _viewKey = \":GlobalProjection\"");

        // Verify generated code compiles
        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Global namespace projection should compile without errors");

        using MemoryStream assemblyStream = new();
        outputCompilation.Emit(assemblyStream, cancellationToken: ct).Success.ShouldBeTrue();
        assemblyStream.Position = 0;
        var loadContext = new System.Runtime.Loader.AssemblyLoadContext(
            $"global-projection-{Guid.NewGuid():N}",
            isCollectible: true);
        loadContext.Resolving += static (_, name) => AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == name.Name);
        try {
            System.Reflection.Assembly assembly = loadContext.LoadFromStream(assemblyStream);
            object? constructedProjectionType = assembly
                .GetType("GlobalProjectionView", throwOnError: true)
                .ShouldNotBeNull()
                .GetMethod("ReadGeneratedProjectionType", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .ShouldNotBeNull()
                .Invoke(null, null);

            constructedProjectionType.ShouldBe("GlobalProjection");
        }
        finally {
            loadContext.Unload();
        }
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_OnlyUnsupportedFields_StillGeneratesCode() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = @"
using System;
using System.Collections.Generic;
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[BoundedContext(""Test"")]
[Projection]
public partial class AllUnsupportedProjection
{
    public byte[] ByteArray { get; set; } = Array.Empty<byte>();
    public Dictionary<string, int> Dict { get; set; } = new();
}";
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        // Should still produce 5 files (component with zero columns, feature, actions, reducers, registration)
        // plus the shared Level 2 and MCP manifest trees.
        result.GeneratedTrees.Length.ShouldBe(7, "Even with all unsupported fields, should generate 5 files plus shared Level 2 and MCP manifests");

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(
            result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("Generated code with zero columns should still compile");
    }

    [Fact]
    public void RunGenerators_ZeroFieldCommand_EmitsInlineRendererWithoutPage() => VerifyCommandArtifacts(
            CommandTestSources.EmptyCommand,
            "TestDomain.EmptyCommand",
            expectedTreeCount: 9,
            shouldEmitPage: false);

    [Fact]
    public void RunGenerators_OneFieldCommand_EmitsInlineRendererWithoutPage() => VerifyCommandArtifacts(
            CommandTestSources.SingleStringFieldCommand,
            "TestDomain.SetNameCommand",
            expectedTreeCount: 9,
            shouldEmitPage: false);

    [Fact]
    public void RunGenerators_TwoFieldCommand_EmitsCompactRendererWithoutPage() => VerifyCommandArtifacts(
            TwoFieldCommandSource,
            "TestDomain.TwoFieldCommand",
            expectedTreeCount: 9,
            shouldEmitPage: false);

    [Theory]
    [InlineData(1, "Inline", false)]
    [InlineData(2, "CompactInline", false)]
    [InlineData(4, "CompactInline", false)]
    [InlineData(5, "FullPage", true)]
    public void RunGenerators_CommandDensityThresholds_EmitExpectedDefaultModeAndOptionalPage(
        int nonDerivableCount,
        string expectedMode,
        bool shouldEmitPage) {
        string typeName = "Density" + nonDerivableCount + "Command";
        string source = BuildCommandSource(typeName, nonDerivableCount);

        GeneratorDriverRunResult result = RunGenerator(source);

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string[] fileNames = result.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain($"TestDomain.{typeName}.CommandRenderer.g.razor.cs");
        if (shouldEmitPage) {
            fileNames.ShouldContain($"TestDomain.{typeName}.CommandPage.g.razor.cs");
        }
        else {
            fileNames.ShouldNotContain($"TestDomain.{typeName}.CommandPage.g.razor.cs");
        }

        SyntaxTree rendererTree = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == $"TestDomain.{typeName}.CommandRenderer.g.razor.cs");
        string rendererSource = rendererTree.GetText(TestContext.Current.CancellationToken).ToString();
        rendererSource.ShouldContain("RenderMode ?? CommandRenderMode." + expectedMode);
        rendererSource.ShouldContain("density=" + expectedMode);
    }

    [Fact]
    public void RunGenerators_FiveFieldCommand_EmitsFullPageRendererAndPage() => VerifyCommandArtifacts(
            CommandTestSources.MultiFieldCommand,
            "TestDomain.PlaceOrderCommand",
            expectedTreeCount: 10,
            shouldEmitPage: true);

    [Fact]
    public void RunGenerators_DerivableFields_DoNotInflateCompactDensityOrEmitEditableInputs() {
        GeneratorDriverRunResult result = RunGenerator(BuildCommandSource(
            "CompactWithDerivableFieldsCommand",
            nonDerivableCount: 4,
            derivedFromCount: 6,
            includeWellKnownDerivableFields: true));

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string[] fileNames = result.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("TestDomain.CompactWithDerivableFieldsCommand.CommandRenderer.g.razor.cs");
        fileNames.ShouldNotContain("TestDomain.CompactWithDerivableFieldsCommand.CommandPage.g.razor.cs");

        string rendererSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.CompactWithDerivableFieldsCommand.CommandRenderer.g.razor.cs")
            .GetText(TestContext.Current.CancellationToken)
            .ToString();
        rendererSource.ShouldContain("RenderMode ?? CommandRenderMode.CompactInline");
        rendererSource.ShouldContain("TryPrefillPropertyAsync(\"TenantId\")");
        rendererSource.ShouldContain("TryPrefillPropertyAsync(\"Derived0\")");

        string formSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.CompactWithDerivableFieldsCommand.CommandForm.g.razor.cs")
            .GetText(TestContext.Current.CancellationToken)
            .ToString();
        formSource.ShouldContain("// Field: Field0");
        formSource.ShouldContain("// Field: Field3");
        formSource.ShouldNotContain("// Field: TenantId");
        formSource.ShouldNotContain("// Field: Derived0");
        formSource.ShouldNotContain("ResolveLabel(\"TenantId\"");
        formSource.ShouldNotContain("ResolveLabel(\"Derived0\"");
    }

    [Fact]
    public void RunGenerators_DerivableFields_PreserveFullPageDensityWhenFiveEditableFieldsRemain() {
        GeneratorDriverRunResult result = RunGenerator(BuildCommandSource(
            "FullPageWithDerivableFieldsCommand",
            nonDerivableCount: 5,
            derivedFromCount: 6,
            includeWellKnownDerivableFields: true));

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string[] fileNames = result.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain("TestDomain.FullPageWithDerivableFieldsCommand.CommandPage.g.razor.cs");

        string rendererSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.FullPageWithDerivableFieldsCommand.CommandRenderer.g.razor.cs")
            .GetText(TestContext.Current.CancellationToken)
            .ToString();
        rendererSource.ShouldContain("RenderMode ?? CommandRenderMode.FullPage");
        rendererSource.ShouldContain("density=FullPage");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_Hfc1011_UsesTotalPropertyLimitWithoutChangingDensityCount() {
        GeneratorDriverRunResult result = RunGenerator(BuildCommandSource(
            "HugeMostlyDerivableCommand",
            nonDerivableCount: 4,
            derivedFromCount: 201));

        Diagnostic hfc1011 = result.Diagnostics.Single(d => d.Id == "HFC1011");
        hfc1011.Severity.ShouldBe(DiagnosticSeverity.Error);
        result.Diagnostics.ShouldNotContain(d => d.Id == "HFC1007");
        string[] fileNames = result.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldNotContain("TestDomain.HugeMostlyDerivableCommand.CommandPage.g.razor.cs");

        string rendererSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.HugeMostlyDerivableCommand.CommandRenderer.g.razor.cs")
            .GetText(TestContext.Current.CancellationToken)
            .ToString();
        rendererSource.ShouldContain("RenderMode ?? CommandRenderMode.CompactInline");
        rendererSource.ShouldContain("density=CompactInline");
    }

    [Fact]
    public void RunGenerators_CommandArtifactInventory_UsesCommandHintSegmentAndOptionalPage() {
        AssertCommandArtifactInventory(
            CommandTestSources.SingleStringFieldCommand,
            "SetNameCommand",
            expectedCommandArtifacts:
            [
                "TestDomain.SetNameCommand.CommandForm.g.razor.cs",
                "TestDomain.SetNameCommand.CommandActions.g.cs",
                "TestDomain.SetNameCommand.CommandLifecycleFeature.g.cs",
                "TestDomain.SetNameCommand.CommandRegistration.g.cs",
                "TestDomain.SetNameCommand.CommandRenderer.g.razor.cs",
                "TestDomain.SetNameCommand.CommandLastUsedSubscriber.g.cs",
                "TestDomain.SetNameCommand.CommandLifecycleBridge.g.cs",
            ]);

        AssertCommandArtifactInventory(
            CommandTestSources.MultiFieldCommand,
            "PlaceOrderCommand",
            expectedCommandArtifacts:
            [
                "TestDomain.PlaceOrderCommand.CommandForm.g.razor.cs",
                "TestDomain.PlaceOrderCommand.CommandActions.g.cs",
                "TestDomain.PlaceOrderCommand.CommandLifecycleFeature.g.cs",
                "TestDomain.PlaceOrderCommand.CommandRegistration.g.cs",
                "TestDomain.PlaceOrderCommand.CommandRenderer.g.razor.cs",
                "TestDomain.PlaceOrderCommand.CommandLastUsedSubscriber.g.cs",
                "TestDomain.PlaceOrderCommand.CommandLifecycleBridge.g.cs",
                "TestDomain.PlaceOrderCommand.CommandPage.g.razor.cs",
            ]);
    }

    [Fact]
    public void RunGenerators_CommandRegistration_ExposesCommandToDomainRegistry() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(CommandTestSources.SingleStringFieldCommand);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        SyntaxTree registrationTree = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.SetNameCommand.CommandRegistration.g.cs");
        string registrationSource = registrationTree.GetText(ct).ToString();

        registrationSource.ShouldContain("Commands: new List<string> { typeof(SetNameCommand).FullName! },");
        registrationSource.ShouldContain("FullPageCommands = new List<string>()");
        registrationSource.ShouldContain("public static void RegisterDomain(IFrontComposerRegistry registry)");
        registrationSource.ShouldContain("registry.RegisterDomain(Manifest);");
    }

    [Fact]
    public void RunGenerators_FullPageCommand_RouteAndManifestMembershipStayInParity() {
        GeneratorDriverRunResult result = RunGenerator(CommandTestSources.MultiFieldCommand);
        CancellationToken ct = TestContext.Current.CancellationToken;

        string pageSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.PlaceOrderCommand.CommandPage.g.razor.cs")
            .GetText(ct)
            .ToString();
        string registrationSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.PlaceOrderCommand.CommandRegistration.g.cs")
            .GetText(ct)
            .ToString();

        pageSource.ShouldContain("[Route(\"/commands/Orders/PlaceOrderCommand\")]");
        registrationSource.ShouldContain("BoundedContext: \"Orders\"");
        registrationSource.ShouldContain("FullPageCommands = new List<string> { typeof(PlaceOrderCommand).FullName! }");
    }

    [Fact]
    public void RunGenerators_FullPageCommandWithoutBoundedContext_UsesDefaultEverywhere() {
        GeneratorDriverRunResult result = RunGenerator(BuildCommandSource("DefaultRouteCommand", 5));
        CancellationToken ct = TestContext.Current.CancellationToken;

        string pageSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.DefaultRouteCommand.CommandPage.g.razor.cs")
            .GetText(ct)
            .ToString();
        string registrationSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.DefaultRouteCommand.CommandRegistration.g.cs")
            .GetText(ct)
            .ToString();
        string rendererSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.DefaultRouteCommand.CommandRenderer.g.razor.cs")
            .GetText(ct)
            .ToString();

        pageSource.ShouldContain("[Route(\"/commands/Default/DefaultRouteCommand\")]");
        registrationSource.ShouldContain("BoundedContext: \"Default\"");
        registrationSource.ShouldContain("FullPageCommands = new List<string> { typeof(DefaultRouteCommand).FullName! }");
        rendererSource.ShouldContain("PageContext.BoundedContext : \"Default\"");
    }

    [Fact]
    public void RunGenerators_UnsafeBoundedContext_SanitizesGeneratedRouteOnly() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Command]
            [BoundedContext("Sales / West")]
            public class SubmitOrderCommand
            {
                public string MessageId { get; set; } = string.Empty;
                public string Field0 { get; set; } = string.Empty;
                public string Field1 { get; set; } = string.Empty;
                public string Field2 { get; set; } = string.Empty;
                public string Field3 { get; set; } = string.Empty;
                public string Field4 { get; set; } = string.Empty;
            }
            """;
        GeneratorDriverRunResult result = RunGenerator(source);
        CancellationToken ct = TestContext.Current.CancellationToken;

        string pageSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.SubmitOrderCommand.CommandPage.g.razor.cs")
            .GetText(ct)
            .ToString();
        string registrationSource = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.SubmitOrderCommand.CommandRegistration.g.cs")
            .GetText(ct)
            .ToString();

        pageSource.ShouldContain("[Route(\"/commands/Sales---West/SubmitOrderCommand\")]");
        registrationSource.ShouldContain("BoundedContext: \"Sales / West\"");
        registrationSource.ShouldContain("FullPageCommands = new List<string> { typeof(SubmitOrderCommand).FullName! }");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_CommandShapeDiagnostics_AreReportedAtGeneratorLevel() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation([
            CommandTestSources.RecordPositionalCommand_NoDefaults,
            CommandTestSources.MissingMessageIdCommand,
        ]);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic hfc1009 = result.Diagnostics.Single(d => d.Id == "HFC1009");
        hfc1009.Severity.ShouldBe(DiagnosticSeverity.Error);
        result.Diagnostics.Single(d => d.Id == "HFC1006")
            .GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("correlated end-to-end");

        string[] fileNames = result.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldNotContain("TestDomain.IncrementCounterCommandNoDefaults.CommandForm.g.razor.cs");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void RunGenerators_UnsupportedCommandField_ReportsHfc1002AndEmitsPlaceholderForm() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(CommandTestSources.UnsupportedFieldCommand);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic diagnostic = result.Diagnostics.First(d => d.Id == "HFC1002");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("command customization path");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldNotContain("override rendering with [ProjectionFieldSlot]");

        SyntaxTree formTree = result.GeneratedTrees
            .Single(t => Path.GetFileName(t.FilePath) == "TestDomain.UnsupportedCommand.CommandForm.g.razor.cs");
        string formSource = formTree.GetText(ct).ToString();
        formSource.ShouldContain("FcFieldPlaceholder");
        formSource.ShouldContain("\"Raw\"");
        formSource.ShouldContain("\"Object\"");
        formSource.ShouldContain("FluentButton");
    }

    [Fact]
    public void RunGenerators_FiveFieldCommand_PageInfersRestoreViewKeyFromQuery() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(CommandTestSources.MultiFieldCommand);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        SyntaxTree pageTree = result.GeneratedTrees
            .Single(t => System.IO.Path.GetFileName(t.FilePath).Contains("CommandPage.g.razor.cs", StringComparison.Ordinal));
        string pageSource = pageTree.GetText(ct).ToString();

        pageSource.ShouldContain("InferReturnViewKeyFromReferrer");
        pageSource.ShouldContain("projectionTypeFqn");
        pageSource.ShouldContain("NavigationManager.ToAbsoluteUri(NavigationManager.Uri)");
        pageSource.ShouldContain("OpenComponent<global::Hexalith.FrontComposer.Shell.Components.Layout.FcPageHeader>");
        pageSource.ShouldContain("\"PageTitle\", \"Place Order\"");
        pageSource.ShouldContain("\"Heading\", \"Place Order\"");
        pageSource.ShouldContain("\"HeadingTabIndex\", (int?)-1");
        pageSource.ShouldContain("\"VerticalGap\", \"24px\"");
    }

    /// <summary>DW-1980 — the generated command page names the shell's main landmark from its route heading.</summary>
    [Fact]
    public void GeneratedCommandPageNamesTheMainLandmarkFromItsHeading() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(CommandTestSources.MultiFieldCommand);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator()).RunGenerators(compilation, ct);
        string pageSource = driver.GetRunResult().GeneratedTrees
            .Single(t => System.IO.Path.GetFileName(t.FilePath).Contains("CommandPage.g.razor.cs", StringComparison.Ordinal))
            .GetText(ct)
            .ToString();
        const string headingId = "fc-command-heading-TestDomain-PlaceOrderCommand";

        pageSource.ShouldContain("\"HeadingId\", \"" + headingId + "\"");
        pageSource.ShouldContain("OpenComponent<global::Hexalith.FrontComposer.Shell.Components.Layout.FcContentLabel>");
        pageSource.ShouldContain("\"LabelledBy\", \"" + headingId + "\"");
    }

    [Fact]
    public void RunGenerators_RenderModeOverride_HostComponentCompilesAgainstGeneratedRenderer() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(
            [TwoFieldCommandSource, RenderModeOverrideHostSource]);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("A consumer should be able to compile against a generated renderer with RenderMode override.");
    }

    /// <summary>Chooses validation from the actual consumer compilation and compiles the current API.</summary>
    /// <param name="hasFormsApi">Whether the consumer references the current Forms API.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommandValidationFollowsTheConsumerCompilation(bool hasFormsApi) {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TwoFieldCommandSource);
        if (!hasFormsApi) {
            // A compilation without Forms cannot advertise an async validation API to the generator.
            compilation = compilation.RemoveReferences(compilation.References.Where(reference =>
                string.Equals(Path.GetFileName(reference.Display), "Microsoft.AspNetCore.Components.Forms.dll", StringComparison.Ordinal)));
        }
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());
        driver = driver.RunGenerators(compilation, cancellationToken);
        GeneratorDriverRunResult result = driver.GetRunResult();
        result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string form = result.GeneratedTrees.Single(tree => tree.FilePath.EndsWith("CommandForm.g.razor.cs", StringComparison.Ordinal))
            .GetText(cancellationToken).ToString();
        if (hasFormsApi) {
            form.ShouldContain("await editContext.ValidateAsync(cancellationToken)");
            form.ShouldNotContain("!_editContext.Validate()");
            compilation.AddSyntaxTrees(result.GeneratedTrees).GetDiagnostics(cancellationToken)
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        }
        else {
            form.ShouldContain("bool isValid = editContext.Validate();");
            form.ShouldNotContain("await editContext.ValidateAsync(");
        }
    }

    private static void VerifyCommandArtifacts(
        string source,
        string metadataName,
        int expectedTreeCount,
        bool shouldEmitPage) {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        result.GeneratedTrees.Length.ShouldBe(expectedTreeCount);

        string typeName = metadataName.Split('.').Last();
        string[] fileNames = result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath)).ToArray();
        fileNames.ShouldContain($"TestDomain.{typeName}.CommandRenderer.g.razor.cs");
        fileNames.ShouldContain($"TestDomain.{typeName}.CommandLastUsedSubscriber.g.cs");
        fileNames.ShouldContain($"TestDomain.{typeName}.CommandLifecycleBridge.g.cs");

        if (shouldEmitPage) {
            fileNames.ShouldContain($"TestDomain.{typeName}.CommandPage.g.razor.cs");
        }
        else {
            fileNames.ShouldNotContain($"TestDomain.{typeName}.CommandPage.g.razor.cs");
        }

        CSharpCompilation outputCompilation = compilation.AddSyntaxTrees(result.GeneratedTrees.ToArray());
        outputCompilation.GetDiagnostics(ct)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty($"Generated command artifacts for {metadataName} should compile without errors.");
    }

    private static void AssertCommandArtifactInventory(
        string source,
        string typeName,
        string[] expectedCommandArtifacts) {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        string[] commandArtifacts = result.GeneratedTrees
            .Select(t => Path.GetFileName(t.FilePath))
            .Where(name => name.StartsWith("TestDomain." + typeName + ".Command", StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        commandArtifacts.ShouldBe(expectedCommandArtifacts.OrderBy(name => name, StringComparer.Ordinal).ToArray());
        commandArtifacts.ShouldAllBe(name => name.Contains("." + typeName + ".Command", StringComparison.Ordinal));
        commandArtifacts.ShouldNotContain("TestDomain." + typeName + "Registration.g.cs");
    }

    private static GeneratorDriverRunResult RunGenerator(string source) {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        return driver.GetRunResult();
    }

    private static string BuildCommandSource(
        string typeName,
        int nonDerivableCount,
        int derivedFromCount = 0,
        bool includeWellKnownDerivableFields = false) {
        var sb = new System.Text.StringBuilder();
        _ = sb.AppendLine("using System;");
        _ = sb.AppendLine("using Hexalith.FrontComposer.Contracts.Attributes;");
        _ = sb.AppendLine("namespace TestDomain;");
        _ = sb.AppendLine("[Command]");
        _ = sb.Append("public class ").Append(typeName).AppendLine(" {");
        _ = sb.AppendLine("    public string MessageId { get; set; } = string.Empty;");
        if (includeWellKnownDerivableFields) {
            _ = sb.AppendLine("    public string CommandId { get; set; } = string.Empty;");
            _ = sb.AppendLine("    public string CorrelationId { get; set; } = string.Empty;");
            _ = sb.AppendLine("    public string TenantId { get; set; } = string.Empty;");
            _ = sb.AppendLine("    public string UserId { get; set; } = string.Empty;");
            _ = sb.AppendLine("    public DateTime Timestamp { get; set; }");
            _ = sb.AppendLine("    public DateTime CreatedAt { get; set; }");
            _ = sb.AppendLine("    public DateTime ModifiedAt { get; set; }");
        }

        for (int i = 0; i < nonDerivableCount; i++) {
            _ = sb.Append("    public string Field").Append(i).AppendLine(" { get; set; } = string.Empty;");
        }

        for (int i = 0; i < derivedFromCount; i++) {
            _ = sb.AppendLine("    [DerivedFrom(DerivedFromSource.Context)]");
            _ = sb.Append("    public string Derived").Append(i).AppendLine(" { get; set; } = string.Empty;");
        }

        _ = sb.AppendLine("}");
        return sb.ToString();
    }

    private const string TwoFieldCommandSource = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public class TwoFieldCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Amount { get; set; }
}";

    private const string RenderModeOverrideHostSource = @"
using Hexalith.FrontComposer.Contracts.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace TestDomain;

public sealed class RenderModeOverrideHost : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<TwoFieldCommandRenderer>(0);
        builder.AddAttribute(1, ""RenderMode"", CommandRenderMode.FullPage);
        builder.CloseComponent();
    }
}";
}
