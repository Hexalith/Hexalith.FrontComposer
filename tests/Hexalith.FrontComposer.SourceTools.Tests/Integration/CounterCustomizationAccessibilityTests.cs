using System.Globalization;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.SourceTools.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Integration;

/// <summary>
/// Regression tests exercising the Counter sample accessibility-warning customization paths.
/// </summary>
public sealed class CounterCustomizationAccessibilityTests
{
    private const string FixtureSymbol = "COUNTER_ACCESSIBILITY_WARNING_FIXTURE";

    private const string ImplicitCounterWebUsings = """
        global using System;
        global using System.Collections.Generic;
        global using Microsoft.Extensions.DependencyInjection;
        """;

    /// <summary>Verifies that enabling the opt-in Counter accessibility fixture emits HFC1050 at the tracked fixture file.</summary>
    [Fact]
    public async Task UnnamedCounterButtonFixtureReportsHfc1050WhenFixtureSymbolIsEnabled()
    {
        CSharpCompilation compilation = CreateCounterFixtureCompilation(defineFixtureSymbol: true);

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        Diagnostic[] diagnostics = await AnalyzeAsync(compilation);

        Diagnostic warning = diagnostics.Single(static diagnostic =>
            diagnostic.Id == FcDiagnosticIds.HFC1050_CustomizationAccessibleNameMissing);
        warning.DefaultSeverity.ShouldBe(DiagnosticSeverity.Warning);
        Path.GetFileName(warning.Location.SourceTree?.FilePath).ShouldBe("UnnamedCounterButton.cs");

        string message = warning.GetMessage(CultureInfo.InvariantCulture);
        message.ShouldContain("What:");
        message.ShouldContain("Expected:");
        message.ShouldContain("Got:");
        message.ShouldContain("Fix:");
        message.ShouldContain("Fallback:");
        message.ShouldContain("DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1050");
    }

    /// <summary>Verifies that the opt-in Counter accessibility fixture stays silent under default Counter builds.</summary>
    [Fact]
    public async Task UnnamedCounterButtonFixtureIsSilentWithoutFixtureSymbol()
    {
        CSharpCompilation compilation = CreateCounterFixtureCompilation(defineFixtureSymbol: false);

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        Diagnostic[] diagnostics = await AnalyzeAsync(compilation);

        diagnostics.ShouldBeEmpty();
    }

    /// <summary>Verifies that Counter Level 2 templates and Level 3 slots surface the customization accessibility warning catalog.</summary>
    [Fact]
    public async Task CounterCustomizationsWithAccessibilityGapsReportExpectedWarnings()
    {
        const string customizationSource = """
            using Counter.Domain;

            using Hexalith.FrontComposer.Contracts.Attributes;
            using Hexalith.FrontComposer.Contracts.Rendering;
            using Hexalith.FrontComposer.Shell.Extensions;

            using Microsoft.AspNetCore.Components;
            using Microsoft.AspNetCore.Components.Rendering;
            using Microsoft.Extensions.DependencyInjection;

            namespace Counter.Web.Tests;

            public static class CounterAccessibilityRegistration
            {
                public static void Register(IServiceCollection services)
                {
                    _ = services.AddSlotOverride<CounterProjection, int, InaccessibleCounterCountSlot>(row => row.Count);
                }
            }

            public sealed class InaccessibleCounterCountSlot : ComponentBase
            {
                [Parameter, EditorRequired]
                public FieldSlotContext<CounterProjection, int> Context { get; set; } = default!;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.AddMarkupContent(0, "<style>.counter-slot:focus { outline: none; }</style>");
                    builder.OpenElement(1, "button");
                    builder.AddAttribute(2, "tabindex", -1);
                    builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, static () => { }));
                    builder.CloseElement();
                }
            }

            [ProjectionTemplate(typeof(CounterProjection), ProjectionTemplateContractVersion.Current)]
            public sealed class InaccessibleCounterTemplate : ComponentBase
            {
                [Parameter, EditorRequired]
                public ProjectionTemplateContext<CounterProjection> Context { get; set; } = default!;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.AddMarkupContent(0, "<style>.counter-card { transition: opacity .2s; color: red; }</style>");
                    builder.OpenElement(1, "section");
                    builder.AddAttribute(2, "data-fc-status", "loading");
                    builder.CloseElement();
                }
            }
            """;

        CSharpCompilation compilation = CreateCounterCompilation(customizationSource);

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        Diagnostic[] diagnostics = await AnalyzeAsync(compilation);
        diagnostics.ShouldAllBe(static diagnostic => diagnostic.DefaultSeverity == DiagnosticSeverity.Warning);
        string[] ids = [.. diagnostics.Select(static diagnostic => diagnostic.Id)];

        ids.ShouldBe(
            [
                FcDiagnosticIds.HFC1050_CustomizationAccessibleNameMissing,
                FcDiagnosticIds.HFC1051_CustomizationKeyboardReachabilityIssue,
                FcDiagnosticIds.HFC1052_CustomizationFocusVisibilitySuppressed,
                FcDiagnosticIds.HFC1053_CustomizationAriaLiveParityMissing,
                FcDiagnosticIds.HFC1054_CustomizationReducedMotionMissing,
                FcDiagnosticIds.HFC1055_CustomizationForcedColorsMissing,
            ],
            ignoreOrder: true);
    }

    /// <summary>Verifies that Counter customizations supplying accessible names, live regions, reduced-motion, and forced-colors guards report no warnings.</summary>
    [Fact]
    public async Task AccessibleCounterCustomizationsReportNoAccessibilityWarnings()
    {
        const string customizationSource = """
            using Counter.Domain;

            using Hexalith.FrontComposer.Contracts.Attributes;
            using Hexalith.FrontComposer.Contracts.Rendering;
            using Hexalith.FrontComposer.Shell.Extensions;

            using Microsoft.AspNetCore.Components;
            using Microsoft.AspNetCore.Components.Rendering;
            using Microsoft.Extensions.DependencyInjection;

            namespace Counter.Web.Tests;

            public static class AccessibleCounterRegistration
            {
                public static void Register(IServiceCollection services)
                {
                    _ = services.AddSlotOverride<CounterProjection, int, AccessibleCounterCountSlot>(row => row.Count);
                    _ = services.AddViewOverride<CounterProjection, AccessibleCounterViewReplacement>();
                }
            }

            public sealed class AccessibleCounterCountSlot : ComponentBase
            {
                [Parameter, EditorRequired]
                public FieldSlotContext<CounterProjection, int> Context { get; set; } = default!;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.OpenElement(0, "button");
                    builder.AddAttribute(1, "aria-label", "Inspect counter value");
                    builder.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, static () => { }));
                    builder.AddContent(3, Context.Value);
                    builder.CloseElement();
                }
            }

            public sealed class AccessibleCounterViewReplacement : ComponentBase
            {
                [Parameter, EditorRequired]
                public ProjectionViewContext<CounterProjection> Context { get; set; } = default!;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.AddMarkupContent(
                        0,
                        "<style>.counter-view { transition: opacity .2s; color: CanvasText; } @media (prefers-reduced-motion: reduce) { .counter-view { transition: none; } } @media (forced-colors: active) { .counter-view { color: CanvasText; } }</style>");
                    builder.OpenElement(1, "section");
                    builder.AddAttribute(2, "data-fc-status", "ready");
                    builder.AddAttribute(3, "aria-live", "polite");
                    builder.AddContent(4, Context.EntityPluralLabel);
                    builder.CloseElement();
                }
            }
            """;

        CSharpCompilation compilation = CreateCounterCompilation(customizationSource);

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        Diagnostic[] diagnostics = await AnalyzeAsync(compilation);

        diagnostics.ShouldBeEmpty();
    }

    private static CSharpCompilation CreateCounterFixtureCompilation(bool defineFixtureSymbol)
    {
        string repoRoot = FindRepoRoot();
        string projectionPath = Path.Combine(repoRoot, "samples", "Counter", "Counter.Domain", "CounterProjection.cs");
        string fixturePath = Path.Combine(repoRoot, "samples", "Counter", "Counter.Web", "CustomizationFixtures", "UnnamedCounterButton.cs");

        File.Exists(projectionPath).ShouldBeTrue($"Expected CounterProjection fixture at {projectionPath}");
        File.Exists(fixturePath).ShouldBeTrue($"Expected UnnamedCounterButton fixture at {fixturePath}");

        CSharpParseOptions fixtureParseOptions = defineFixtureSymbol
            ? CSharpParseOptions.Default.WithPreprocessorSymbols(FixtureSymbol)
            : CSharpParseOptions.Default;

        SyntaxTree[] trees =
        [
            CSharpSyntaxTree.ParseText(ImplicitCounterWebUsings, path: "GlobalUsings.g.cs"),
            CSharpSyntaxTree.ParseText(File.ReadAllText(projectionPath), path: projectionPath),
            CSharpSyntaxTree.ParseText(File.ReadAllText(fixturePath), options: fixtureParseOptions, path: fixturePath),
        ];

        return CompilationHelper.CreateCompilation(string.Empty)
            .RemoveAllSyntaxTrees()
            .AddSyntaxTrees(trees);
    }

    private static CSharpCompilation CreateCounterCompilation(string customizationSource)
    {
        string repoRoot = FindRepoRoot();
        string projectionPath = Path.Combine(repoRoot, "samples", "Counter", "Counter.Domain", "CounterProjection.cs");
        File.Exists(projectionPath).ShouldBeTrue($"Expected CounterProjection fixture at {projectionPath}");

        SyntaxTree[] trees =
        [
            CSharpSyntaxTree.ParseText(ImplicitCounterWebUsings, path: "GlobalUsings.g.cs"),
            CSharpSyntaxTree.ParseText(File.ReadAllText(projectionPath), path: projectionPath),
            CSharpSyntaxTree.ParseText(customizationSource, path: "CounterCustomizationFixture.cs"),
        ];

        return CompilationHelper.CreateCompilation(string.Empty)
            .RemoveAllSyntaxTrees()
            .AddSyntaxTrees(trees);
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(Compilation compilation)
    {
        DiagnosticAnalyzer analyzer = new CustomizationAccessibilityAnalyzer();
        CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers([analyzer]);
        return [.. await withAnalyzers.GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken).ConfigureAwait(false)];
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (dir.GetFiles("Hexalith.FrontComposer.slnx").Length > 0)
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate Hexalith.FrontComposer.slnx by walking up from " + AppContext.BaseDirectory);
    }
}
