using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Regression tests verifying that project-defined conditional-compilation symbols are preserved during migration scanning.
/// </summary>
public sealed class MigrationConditionalCompilationTests
{
    /// <summary>
    /// Detects and migrates an obsolete API inside an active <c>#if FEATURE_X</c> branch while leaving the inactive <c>#else</c> branch untouched.
    /// </summary>
    [Fact]
    public async Task PlanAsync_DefinedSymbolInSinglePropertyGroup_MigratesActiveBranchOnly()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <DefineConstants>FEATURE_X</DefineConstants>
              </PropertyGroup>
            </Project>
            """);
        string source = fixture.WriteSource(
            "Acme.App",
            "Program.cs",
            """
            #if FEATURE_X
            services.AddFrontComposerDebugOverlay();
            #else
            services.AddFrontComposerDebugOverlay();
            #endif
            """);

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", "--apply", "--format", "json"],
            output,
            error,
            TestContext.Current.CancellationToken);

        exitCode.ShouldBe(ExitCodes.Success, output + error.ToString());
        error.ToString().ShouldBeEmpty();
        using var report = JsonDocument.Parse(output.ToString());
        report.RootElement.GetProperty("applied").GetBoolean().ShouldBeTrue();
        report.RootElement.GetProperty("summary").GetProperty("changed").GetInt32().ShouldBe(1);
        File.ReadAllText(source).ShouldBe(
            """
            #if FEATURE_X
            services.AddFrontComposerDevMode();
            #else
            services.AddFrontComposerDebugOverlay();
            #endif
            """);
    }

    /// <summary>
    /// Preserves semicolon-delimited symbols across multiple <c>PropertyGroup</c> declarations that append via <c>$(DefineConstants)</c>.
    /// </summary>
    [Fact]
    public async Task PlanAsync_MultiSymbolDefineConstantsAcrossPropertyGroups_MigratesAllActiveBranches()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <DefineConstants>FIRST_FEATURE</DefineConstants>
              </PropertyGroup>
              <PropertyGroup>
                <DefineConstants>
                  $(DefineConstants);
                  FEATURE_X;
                  OTHER;
                  FEATURE_X
                </DefineConstants>
              </PropertyGroup>
            </Project>
            """);
        string firstSource = fixture.WriteSource(
            "Acme.App",
            "First.cs",
            """
            #if FIRST_FEATURE
            services.AddFrontComposerDebugOverlay();
            #endif
            """);
        string programSource = fixture.WriteSource(
            "Acme.App",
            "Program.cs",
            """
            #if FEATURE_X && OTHER
            services.AddFrontComposerDebugOverlay();
            #endif
            #if UNDEFINED_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            """);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.Summary.Changed.ShouldBe(2);
        plan.Summary.Failed.ShouldBe(0);
        plan.FileEdits.Select(edit => edit.RelativePath).ShouldBe(["First.cs", "Program.cs"]);
        plan.FileEdits[0].UpdatedText.ShouldBe(
            """
            #if FIRST_FEATURE
            services.AddFrontComposerDevMode();
            #endif
            """);
        plan.FileEdits[1].UpdatedText.ShouldBe(
            """
            #if FEATURE_X && OTHER
            services.AddFrontComposerDevMode();
            #endif
            #if UNDEFINED_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            """);
        File.ReadAllText(firstSource).ShouldContain("AddFrontComposerDebugOverlay");
        File.ReadAllText(programSource).ShouldContain("AddFrontComposerDebugOverlay");
    }

    /// <summary>
    /// Does not treat an obsolete API inside an inactive <c>#if UNDEFINED_SYMBOL</c> branch as active.
    /// </summary>
    [Fact]
    public async Task PlanAsync_UndefinedConditionalBranch_LeavesSourceUnchanged()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <DefineConstants>OTHER_SYMBOL</DefineConstants>
              </PropertyGroup>
            </Project>
            """);
        const string originalSource = """
            #if UNDEFINED_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            """;
        string source = fixture.WriteSource("Acme.App", "Program.cs", originalSource);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.FileEdits.ShouldBeEmpty();
        plan.Summary.Changed.ShouldBe(0);
        plan.Summary.Unchanged.ShouldBe(1);
        plan.Summary.Failed.ShouldBe(0);
        File.ReadAllText(source).ShouldBe(originalSource);
    }

    /// <summary>
    /// Replaces earlier symbols when a subsequent unconditional <c>DefineConstants</c> omits <c>$(DefineConstants)</c>.
    /// </summary>
    [Fact]
    public async Task PlanAsync_LiteralDefineConstantsOverwrite_DisablesReplacedSymbol()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <DefineConstants>REPLACED_SYMBOL</DefineConstants>
              </PropertyGroup>
              <PropertyGroup>
                <DefineConstants>ACTIVE_SYMBOL</DefineConstants>
              </PropertyGroup>
            </Project>
            """);
        _ = fixture.WriteSource(
            "Acme.App",
            "Program.cs",
            """
            #if REPLACED_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            #if ACTIVE_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            """);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.Summary.Changed.ShouldBe(1);
        plan.FileEdits.Single().UpdatedText.ShouldBe(
            """
            #if REPLACED_SYMBOL
            services.AddFrontComposerDebugOverlay();
            #endif
            #if ACTIVE_SYMBOL
            services.AddFrontComposerDevMode();
            #endif
            """);
    }

    /// <summary>
    /// Filters MSBuild expressions, conditional declarations, and invalid identifiers while preserving ordinal case-sensitive symbols.
    /// </summary>
    [Fact]
    public async Task ProjectDocumentLoader_DefineConstantsExtraction_FiltersExpressionsInvalidTokensAndConditionalGroups()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <defineconstants>feature_x;FEATURE_X;$(CustomProp);123INVALID;BAD-NAME;true;false;@(Items);%(Meta)</defineconstants>
                <DefineConstants>$(defineconstants);OTHER, SPACE_SYM;FEATURE_X</DefineConstants>
                <DefineConstants Condition="'$(Configuration)' == 'Release'">$(DefineConstants);CONDITIONAL_PROP</DefineConstants>
              </PropertyGroup>
              <PropertyGroup Condition="'$(Configuration)' == 'Release'">
                <DefineConstants>$(DefineConstants);CONDITIONAL_GROUP</DefineConstants>
              </PropertyGroup>
            </Project>
            """);
        _ = fixture.WriteSource(
            "Acme.App",
            "Program.cs",
            """
            #if FEATURE_X && feature_x && OTHER && SPACE_SYM
            services.AddFrontComposerDebugOverlay();
            #endif
            #if CONDITIONAL_PROP || CONDITIONAL_GROUP
            services.AddFrontComposerDebugOverlay();
            #endif
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);
        loaded.Failure.ShouldBeNull();
        loaded.PreprocessorSymbols.ShouldBe(["feature_x", "FEATURE_X", "OTHER", "SPACE_SYM"]);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.Summary.Changed.ShouldBe(1);
        plan.Summary.Failed.ShouldBe(0);
        plan.FileEdits.Single().UpdatedText.ShouldBe(
            """
            #if FEATURE_X && feature_x && OTHER && SPACE_SYM
            services.AddFrontComposerDevMode();
            #endif
            #if CONDITIONAL_PROP || CONDITIONAL_GROUP
            services.AddFrontComposerDebugOverlay();
            #endif
            """);
    }

    /// <summary>
    /// Preserves <c>DefineConstants</c> declared in legacy MSBuild namespace project files.
    /// </summary>
    [Fact]
    public async Task PlanAsync_LegacyMsBuildNamespaceDefineConstants_MigratesActiveBranch()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <PropertyGroup>
                <DefineConstants>LEGACY_FEATURE</DefineConstants>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Program.cs" />
              </ItemGroup>
            </Project>
            """);
        _ = fixture.WriteSource(
            "Acme.App",
            "Program.cs",
            """
            #if LEGACY_FEATURE
            services.AddFrontComposerDebugOverlay();
            #endif
            """);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.Summary.Changed.ShouldBe(1);
        plan.Summary.Failed.ShouldBe(0);
        plan.FileEdits.Single().UpdatedText.ShouldBe(
            """
            #if LEGACY_FEATURE
            services.AddFrontComposerDevMode();
            #endif
            """);
    }
}
