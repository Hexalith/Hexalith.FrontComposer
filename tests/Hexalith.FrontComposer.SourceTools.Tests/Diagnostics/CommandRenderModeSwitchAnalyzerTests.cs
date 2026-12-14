using System.Globalization;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.SourceTools.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Diagnostics;

public sealed class CommandRenderModeSwitchAnalyzerTests
{
    [Theory]
    [InlineData("Mode", "", false)]
    [InlineData("Mode?", "", false)]
    [InlineData("Mode?", "case null: break;", false)]
    [InlineData("Mode", "", true)]
    public async Task Switch_WithAllCurrentModesButNoFallback_ReportsInfoAsync(string type, string extraCase, bool generated)
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CreateSwitch(type, extraCase, generated))).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1075_RenderModeSwitchRequiresFallback);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Info);
        DiagnosticText(diagnostic).ShouldBe("switch");
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldBe(
            "What: A CommandRenderMode switch can skip unhandled values. Expected: An unconditional fallback. "
            + "Got: A switch statement without a case that covers all remaining values. "
            + "Fix: Add a default or an unconditional catch-all case. "
            + "DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1075");
    }

    [Theory]
    [InlineData("Mode", "default")]
    [InlineData("Mode?", "default")]
    [InlineData("Mode?", "case var _")]
    [InlineData("Mode?", "case var unused when true")]
    [InlineData("Mode", "case Mode _")]
    [InlineData("Mode", "case { }")]
    [InlineData("Mode?", "case null or not null")]
    [InlineData("Mode?", "case Mode _: break; case null")]
    [InlineData("Mode?", "case null: case Mode _")]
    [InlineData("Mode?", "case Mode _: break; case not { }")]
    public async Task Switch_WithUnconditionalFallback_ReportsNothingAsync(string type, string fallback)
    {
        Diagnostic[] diagnostics = await AnalyzeAsync(CreateSwitch(type, $"{fallback}: break;"));

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Mode", "case var _ when allowFallback")]
    [InlineData("Mode?", "case var remaining when remaining.HasValue")]
    [InlineData("Mode?", "case Mode _")]
    [InlineData("Mode?", "case { }")]
    [InlineData("Mode?", "case Mode _: break; case null when allowFallback")]
    public async Task Switch_WithConditionalOrNonNullOnlyPattern_ReportsInfoAsync(string type, string pattern)
    {
        Diagnostic diagnostic = (await AnalyzeAsync(CreateSwitch(type, $"{pattern}: break;"))).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1075_RenderModeSwitchRequiresFallback);
        DiagnosticText(diagnostic).ShouldBe("switch");
    }

    [Fact]
    public async Task Switch_WithShadowingEnum_DistinguishesContractsFromLocalSymbolsAsync()
    {
        CSharpCompilation compilation = CompilationHelper.CreateCompilation("""
            extern alias Framework;
            using FrameworkMode = Framework::Hexalith.FrontComposer.Contracts.Rendering.CommandRenderMode;

            namespace Hexalith.FrontComposer.Contracts.Rendering;

            public enum CommandRenderMode { Inline }

            public static class Renderer
            {
                public static void Render(CommandRenderMode localMode, FrameworkMode frameworkMode)
                {
                    switch (localMode)
                    {
                        case CommandRenderMode.Inline: break;
                    }

                    switch (frameworkMode)
                    {
                        case FrameworkMode.Inline: break;
                    }
                }
            }
            """);
        MetadataReference contracts = compilation.References.Single(reference =>
            compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol { Name: "Hexalith.FrontComposer.Contracts" });
        compilation = compilation.ReplaceReference(contracts, contracts.WithAliases(["Framework"]));

        Diagnostic diagnostic = (await AnalyzeAsync(compilation)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1075_RenderModeSwitchRequiresFallback);
        DiagnosticText(diagnostic).ShouldBe("switch");
        diagnostic.Location.SourceSpan.Start.ShouldBe(
            compilation.SyntaxTrees.Single().ToString().IndexOf("switch (frameworkMode)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Switch_WithUnrelatedEnumOrSwitchExpression_ReportsNothingAsync()
    {
        Diagnostic[] diagnostics = await AnalyzeAsync(CompilationHelper.CreateCompilation("""
            using Hexalith.FrontComposer.Contracts.Rendering;
            using System;

            public static class Renderer
            {
                public static void Render(CommandRenderMode mode, DayOfWeek day)
                {
                    switch (day)
                    {
                        case DayOfWeek.Monday: break;
                    }

                    switch ((int)mode)
                    {
                        case 0: break;
                    }

                    _ = mode switch
                    {
                        CommandRenderMode.Inline => true,
                        CommandRenderMode.CompactInline => true,
                        CommandRenderMode.FullPage => false,
                    };
                }
            }
            """));

        diagnostics.ShouldBeEmpty();
    }

    private static CSharpCompilation CreateSwitch(string type, string extraCase, bool generated = false)
        => CompilationHelper.CreateCompilation($$"""
            {{(generated ? "// <auto-generated />" : string.Empty)}}
            using Mode = Hexalith.FrontComposer.Contracts.Rendering.CommandRenderMode;

            public static class Renderer
            {
                public static void Render({{type}} mode, bool allowFallback)
                {
                    switch (mode)
                    {
                        case Mode.Inline: break;
                        case Mode.CompactInline: break;
                        case Mode.FullPage: break;
                        {{extraCase}}
                    }
                }
            }
            """);

    private static async Task<Diagnostic[]> AnalyzeAsync(CSharpCompilation compilation)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        compilation.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        return [.. await compilation.WithAnalyzers([new CommandRenderModeSwitchAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(token).ConfigureAwait(false)];
    }

    private static string DiagnosticText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);
}
