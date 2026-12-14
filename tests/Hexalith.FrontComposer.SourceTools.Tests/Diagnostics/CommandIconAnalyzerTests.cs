using System.Globalization;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.SourceTools.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Diagnostics;

public sealed class CommandIconAnalyzerTests
{
    [Theory]
    [InlineData("class")]
    [InlineData("record class")]
    public async Task Icon_WithoutCommand_ReportsInfoAtAttributeAsync(string declarationKind)
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CompilationHelper.CreateCompilation($$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            [Icon("Regular.Size16.Play")]
            public {{declarationKind}} CounterProjection { }
            """))).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1074_IconRequiresCommand);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Info);
        DiagnosticText(diagnostic).ShouldBe("Icon(\"Regular.Size16.Play\")");
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldBe(
            "What: The [Icon] attribute is ignored. Expected: [Command] on the same class. "
            + "Got: Class 'CounterProjection' has [Icon] without [Command]. "
            + "Fix: Remove [Icon] or mark the class with [Command] if it is a command. "
            + "DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1074");
    }

    [Fact]
    public async Task Icon_OnCommand_DoesNotReportAsync()
    {
        Diagnostic[] diagnostics = await AnalyzeAsync(CompilationHelper.CreateCompilation("""
            using Hexalith.FrontComposer.Contracts.Attributes;
            [Command, Icon("Regular.Size16.Play")]
            public sealed class StartCounter { }
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Icon_AliasedAttributes_MatchFrameworkSymbolsAsync()
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CompilationHelper.CreateCompilation("""
            using Graphic = Hexalith.FrontComposer.Contracts.Attributes.IconAttribute;
            using Operation = Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute;

            [Graphic("Regular.Size16.Play")]
            public sealed class CounterProjection { }

            [Graphic("Regular.Size16.Settings"), Operation]
            public sealed class StartCounter { }
            """))).ShouldHaveSingleItem();

        DiagnosticText(diagnostic).ShouldBe("Graphic(\"Regular.Size16.Play\")");
    }

    [Fact]
    public async Task Icon_AcrossPartialDeclarations_ChecksTheWholeClassAsync()
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CompilationHelper.CreateCompilation(
            [
                """
                using Hexalith.FrontComposer.Contracts.Attributes;
                [Icon("Regular.Size16.Play")]
                public partial class StartCounter { }

                [Icon("Regular.Size16.Settings")]
                public partial class CounterProjection { }
                """,
                """
                using Hexalith.FrontComposer.Contracts.Attributes;
                [Command]
                public partial class StartCounter { }
                public partial class CounterProjection { }
                """,
            ]))).ShouldHaveSingleItem();

        diagnostic.Location.SourceTree!.FilePath.ShouldBe("Test0.cs");
        DiagnosticText(diagnostic).ShouldBe("Icon(\"Regular.Size16.Settings\")");
    }

    [Fact]
    public async Task Icon_WhenBaseClassHasCommand_ReportsOnDerivedClassAsync()
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CompilationHelper.CreateCompilation("""
            using Hexalith.FrontComposer.Contracts.Attributes;
            [Command, Icon("Regular.Size16.Play")]
            public class BaseCommand { }

            [Icon("Regular.Size16.Settings")]
            public sealed class CounterProjection : BaseCommand { }
            """))).ShouldHaveSingleItem();

        DiagnosticText(diagnostic).ShouldBe("Icon(\"Regular.Size16.Settings\")");
    }

    [Fact]
    public async Task Icon_WithFullNameShadows_DistinguishesContractsFromLocalAttributesAsync()
    {
        CSharpCompilation compilation = CompilationHelper.CreateCompilation("""
            extern alias Framework;
            using FrameworkIcon = Framework::Hexalith.FrontComposer.Contracts.Attributes.IconAttribute;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace Hexalith.FrontComposer.Contracts.Attributes
            {
                public sealed class IconAttribute(string name) : System.Attribute
                {
                    public string Name { get; } = name;
                }

                public sealed class CommandAttribute : System.Attribute { }
            }

            [Icon("Regular.Size16.Play")]
            public sealed class LocalIconOwner { }

            [FrameworkIcon("Regular.Size16.Settings"), Command]
            public sealed class CounterProjection { }
            """);
        MetadataReference contracts = compilation.References.Single(reference =>
            compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol { Name: "Hexalith.FrontComposer.Contracts" });
        compilation = compilation.ReplaceReference(contracts, contracts.WithAliases(["Framework"]));

        Diagnostic diagnostic = (await AnalyzeAsync(compilation)).ShouldHaveSingleItem();

        DiagnosticText(diagnostic).ShouldBe("FrameworkIcon(\"Regular.Size16.Settings\")");
    }

    [Fact]
    public async Task Icon_InGeneratedSource_ReportsInfoAtAttributeAsync()
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CompilationHelper.CreateCompilation("""
            // <auto-generated />
            using Hexalith.FrontComposer.Contracts.Attributes;
            [Icon("Regular.Size16.Play")]
            public sealed class CounterProjection { }
            """))).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1074_IconRequiresCommand);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Info);
        DiagnosticText(diagnostic).ShouldBe("Icon(\"Regular.Size16.Play\")");
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(CSharpCompilation compilation)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        compilation.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        return [.. await compilation.WithAnalyzers([new CommandIconAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(token).ConfigureAwait(false)];
    }

    private static string DiagnosticText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);
}
