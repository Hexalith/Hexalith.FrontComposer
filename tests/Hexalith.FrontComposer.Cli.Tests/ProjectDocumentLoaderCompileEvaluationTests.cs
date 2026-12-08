using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Unit and integration tests verifying MSBuild <c>Compile</c> item evaluation in <see cref="ProjectDocumentLoader"/>.
/// </summary>
public sealed class ProjectDocumentLoaderCompileEvaluationTests
{
    /// <summary>
    /// Resolves child <c>&lt;Link&gt;</c> elements in both SDK and legacy namespace projects while rejecting traversal or rooted links.
    /// </summary>
    /// <param name="legacyNamespace">Whether to declare the legacy MSBuild XML namespace.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChildLinkElementResolvesOutsideProjectCompileItem(bool legacyNamespace)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Outside", "Shared.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Traversal.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Rooted.cs", "namespace Outside;");

        string projectHeader = legacyNamespace
            ? """<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">"""
            : """<Project Sdk="Microsoft.NET.Sdk">""";
        File.WriteAllText(project, $$"""
            {{projectHeader}}
              <PropertyGroup>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="../Outside/Shared.cs">
                  <Link>Shared\Nested\Shared.cs</Link>
                </Compile>
                <Compile Include="../Outside/Traversal.cs">
                  <Link>../Escape.cs</Link>
                </Compile>
                <Compile Include="../Outside/Rooted.cs">
                  <Link>C:\Absolute\Rooted.cs</Link>
                </Compile>
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe(["Shared/Nested/Shared.cs"]);
    }

    /// <summary>
    /// Gives active child <c>&lt;Link&gt;</c> elements precedence over the <c>Link</c> attribute and ignores inactive conditional metadata.
    /// </summary>
    [Fact]
    public void ChildLinkElementOverridesLinkAttributeAndRespectsCondition()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Outside", "First.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Second.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Nested/Third.cs", "namespace Outside;");

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
                <UseChildLink>true</UseChildLink>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="../Outside/First.cs" Link="AttrLink.cs">
                  <Link Condition="'$(UseChildLink)' == 'true'">ChildLink.cs</Link>
                  <Link Condition="false">InactiveChildLink.cs</Link>
                </Compile>
                <Compile Include="../Outside/Second.cs" Link="FallbackAttr.cs">
                  <Link Condition="'$(Configuration)' == 'Release'">UnknownConditionLink.cs</Link>
                </Compile>
                <Compile Include="../Outside/Nested/*.cs" LinkBase="VirtualBase" />
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "ChildLink.cs",
            "FallbackAttr.cs",
            "VirtualBase/Third.cs",
        ]);
    }

    /// <summary>
    /// Applies <c>Compile Remove</c> in document order against default glob items, explicit includes, and outside-project linked items.
    /// </summary>
    [Fact]
    public void CompileRemoveExcludesDefaultAndExplicitlyIncludedFilesInOrder()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Program.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "DefaultRemoved.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Generated/Drop.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Generated/Keep.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Explicit/AddedThenRemoved.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Outside", "RemovedLink.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "KeptLink.cs", "namespace Outside;");

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <DefaultItemExcludes>$(DefaultItemExcludes);Explicit/**</DefaultItemExcludes>
              </PropertyGroup>
              <ItemGroup>
                <Compile Remove="DefaultRemoved.cs;Generated/**" />
                <Compile Include="Generated/Keep.cs" />
                <Compile Include="Explicit/AddedThenRemoved.cs" />
                <Compile Include="../Outside/RemovedLink.cs" Link="RemovedLink.cs" />
                <Compile Include="../Outside/KeptLink.cs" Link="KeptLink.cs" />
              </ItemGroup>
              <ItemGroup>
                <Compile Remove="Explicit/AddedThenRemoved.cs;../Outside/RemovedLink.cs" />
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "Generated/Keep.cs",
            "KeptLink.cs",
            "Program.cs",
        ]);
    }

    /// <summary>
    /// Removes files matched by explicit <c>Compile Include</c> globs using semicolon-separated wildcard <c>Compile Remove</c> specs.
    /// </summary>
    [Fact]
    public void CompileRemoveWithWildcardsAndSemicolonsFiltersExplicitIncludes()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Src/App.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Src/Temp1.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Src/Temp12.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Src/Legacy.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Src/Generated/Auto.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Src/Generated/Nested/Deep.cs", "namespace Acme.App;");

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Src/**/*.cs" />
                <Compile Remove="Src/Generated/**;Src/Temp?.cs;./Src/Legacy.cs" />
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "Src/App.cs",
            "Src/Temp12.cs",
        ]);
    }

    /// <summary>
    /// Evaluates <c>Condition</c> attributes consistently on property groups, item groups, compile items, and <c>Choose</c> branches while failing closed on unknown properties and ignoring target items.
    /// </summary>
    [Fact]
    public void ConditionalItemGroupAndCompileElementsRespectProjectProperties()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        foreach (string path in new[]
        {
            "Active.cs",
            "ActivePropertyInclude.cs",
            "EmptyCondition.cs",
            "FalseGroup.cs",
            "FalseItem.cs",
            "UnknownEquals.cs",
            "UnknownNotEquals.cs",
            "KeptDespiteFalseRemove.cs",
            "KeptDespiteUnknownRemove.cs",
            "TargetOnly.cs",
            "ChosenWhen.cs",
            "ChosenOtherwise.cs",
            "IndeterminateWhen.cs",
            "IndeterminateOtherwise.cs",
        })
        {
            _ = fixture.WriteSource("Acme.App", path, "namespace Acme.App;");
        }

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
                <IncludeExtras>true</IncludeExtras>
                <ExtrasFile>ActivePropertyInclude.cs</ExtrasFile>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Active.cs" />
                <Compile Include="EmptyCondition.cs" Condition="   " />
                <Compile Include="FalseItem.cs" Condition="false" />
                <Compile Include="KeptDespiteFalseRemove.cs;KeptDespiteUnknownRemove.cs" />
                <Compile Remove="KeptDespiteFalseRemove.cs" Condition="false" />
                <Compile Remove="KeptDespiteUnknownRemove.cs" Condition="'$(Configuration)' != 'Release'" />
              </ItemGroup>
              <ItemGroup Condition="'$(IncludeExtras)' == 'true' And '$(TargetFramework)' == 'net10.0'">
                <Compile Include="$(ExtrasFile)" />
              </ItemGroup>
              <ItemGroup Condition="false">
                <Compile Include="FalseGroup.cs" />
              </ItemGroup>
              <ItemGroup Condition="'$(Configuration)' == 'Release'">
                <Compile Include="UnknownEquals.cs" />
              </ItemGroup>
              <ItemGroup Condition="'$(Configuration)' != 'Release'">
                <Compile Include="UnknownNotEquals.cs" />
              </ItemGroup>
              <Choose>
                <When Condition="'$(IncludeExtras)' == 'false'">
                  <ItemGroup>
                    <Compile Include="ChosenOtherwise.cs" />
                  </ItemGroup>
                </When>
                <When Condition="'$(IncludeExtras)' == 'true'">
                  <ItemGroup>
                    <Compile Include="ChosenWhen.cs" />
                  </ItemGroup>
                </When>
                <Otherwise>
                  <ItemGroup>
                    <Compile Include="ChosenOtherwise.cs" />
                  </ItemGroup>
                </Otherwise>
              </Choose>
              <Choose>
                <When Condition="'$(Configuration)' == 'Release'">
                  <ItemGroup>
                    <Compile Include="IndeterminateWhen.cs" />
                  </ItemGroup>
                </When>
                <Otherwise>
                  <ItemGroup>
                    <Compile Include="IndeterminateOtherwise.cs" />
                  </ItemGroup>
                </Otherwise>
              </Choose>
              <Target Name="CustomTarget">
                <ItemGroup>
                  <Compile Include="TargetOnly.cs" />
                </ItemGroup>
              </Target>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "Active.cs",
            "ActivePropertyInclude.cs",
            "ChosenWhen.cs",
            "EmptyCondition.cs",
            "KeptDespiteFalseRemove.cs",
            "KeptDespiteUnknownRemove.cs",
        ]);
    }

    /// <summary>
    /// Applies <c>Compile Update</c> to modify <c>Link</c> metadata on existing items without adding unincluded items or clearing metadata when unrelated child elements are updated.
    /// </summary>
    [Fact]
    public void CompileUpdateModifiesLinkMetadataWithoutAddingUnincludedItems()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Outside", "LateLinked.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Relinked.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Cleared.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Unincluded.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Batch/Alpha.cs", "namespace Outside;");
        _ = fixture.WriteSource("Outside", "Batch/Nested/Beta.cs", "namespace Outside;");

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="../Outside/LateLinked.cs" />
                <Compile Include="../Outside/Relinked.cs" Link="OldLink.cs" />
                <Compile Include="../Outside/Cleared.cs" Link="Temporary.cs" />
                <Compile Include="../Outside/Batch/**/*.cs" />
              </ItemGroup>
              <ItemGroup>
                <Compile Update="../Outside/LateLinked.cs">
                  <Link>Shared/LateLinked.cs</Link>
                </Compile>
                <Compile Update="../Outside/Relinked.cs" Link="NewLink.cs" />
                <Compile Update="../Outside/Relinked.cs">
                  <SubType>Component</SubType>
                </Compile>
                <Compile Update="../Outside/Cleared.cs" Link="" />
                <Compile Update="../Outside/Unincluded.cs" Link="Ghost.cs" />
                <Compile Update="../Outside/Batch/**/*.cs">
                  <Link>Mapped/%(RecursiveDir)%(Filename)%(Extension)</Link>
                </Compile>
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "Mapped/Alpha.cs",
            "Mapped/Nested/Beta.cs",
            "NewLink.cs",
            "Shared/LateLinked.cs",
        ]);
    }

    /// <summary>
    /// Expands general directory wildcards, intermediate globstars, single-character wildcards, and outside-project exclusions accurately.
    /// </summary>
    [Fact]
    public void GeneralDirectoryWildcardsAndSingleCharWildcardsExpandAccurately()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        foreach (string path in new[]
        {
            "Src/Alpha/Program.cs",
            "Src/Beta/Program.cs",
            "Src/Beta/Other.cs",
            "Src/Alpha/Deep/Program.cs",
            "FeatureOne/Root.cs",
            "FeatureTwo/Nested/Sub.cs",
            "OtherFeature/Ignored.cs",
            "Tree/A/Generated/One.cs",
            "Tree/A/B/Generated/Two.cs",
            "Tree/Generated/Zero.cs",
            "Tree/A/Manual/Skip.cs",
            "File1.cs",
            "File22.cs",
            "DirA/Item.cs",
            "DirAB/Item.cs",
        })
        {
            _ = fixture.WriteSource("Acme.App", path, "namespace Acme.App;");
        }

        _ = fixture.WriteSource("Shared", "Public.cs", "namespace Shared;");
        _ = fixture.WriteSource("Shared", "Sub/Helper.cs", "namespace Shared;");
        _ = fixture.WriteSource("Shared", "Internal/Secret.cs", "namespace Shared;");

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Src/*/Program.cs;Feature*/**/*.cs;Tree/**/Generated/*.cs;File?.cs;Dir?/Item.cs" />
                <Compile Include="../Shared/**/*.cs" Exclude="../Shared/Internal/**" Link="Shared/%(RecursiveDir)%(Filename)%(Extension)" />
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.Select(document => document.RelativePath).ShouldBe([
            "DirA/Item.cs",
            "FeatureOne/Root.cs",
            "FeatureTwo/Nested/Sub.cs",
            "File1.cs",
            "Shared/Public.cs",
            "Shared/Sub/Helper.cs",
            "Src/Alpha/Program.cs",
            "Src/Beta/Program.cs",
            "Tree/A/B/Generated/Two.cs",
            "Tree/A/Generated/One.cs",
            "Tree/Generated/Zero.cs",
        ]);
    }

    /// <summary>
    /// Does not fall back to the legacy implicit glob when an explicit <c>Compile Include</c> is present but conditionally inactive.
    /// </summary>
    [Fact]
    public void LegacyProjectWithInactiveCompileIncludeDoesNotFallBackToDefaultGlob()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Inactive.cs", "namespace Acme.App;");
        _ = fixture.WriteSource("Acme.App", "Other.cs", "namespace Acme.App;");
        File.WriteAllText(project, """
            <Project>
              <ItemGroup>
                <Compile Include="Inactive.cs" Condition="false" />
              </ItemGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Failure.ShouldBeNull();
        loaded.Documents.ShouldBeEmpty();
    }

    /// <summary>
    /// Rejects XML DTD declarations in project files as malformed XML without entity expansion.
    /// </summary>
    [Fact]
    public void DtdDeclarationInProjectFileIsRejectedAsMalformedXml()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, """
            <!DOCTYPE project [
              <!ENTITY secret "ForbiddenEntityValue">
            ]>
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <DefineConstants>&secret;</DefineConstants>
              </PropertyGroup>
            </Project>
            """);

        ProjectDocumentSet loaded = ProjectDocumentLoader.Load(project);

        loaded.Documents.ShouldBeEmpty();
        loaded.Failure.ShouldNotBeNull().ShouldContain("malformed XML");
        loaded.Failure.ShouldNotContain("ForbiddenEntityValue", Case.Sensitive);
    }

    /// <summary>
    /// Verifies end-to-end migration planning respects general globs, explicit <c>Compile Remove</c>, conditions, and child <c>&lt;Link&gt;</c> metadata.
    /// </summary>
    [Fact]
    public async Task MigrationPlannerRespectsCompleteCompileItemEvaluationAsync()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        const string original = "services.AddFrontComposerDebugOverlay();";
        const string migrated = "services.AddFrontComposerDevMode();";
        string keptWildcard = fixture.WriteSource("Acme.App", "Modules/Orders/Handler.cs", original);
        string removedExplicit = fixture.WriteSource("Acme.App", "Modules/Legacy/Handler.cs", original);
        string conditionalFalse = fixture.WriteSource("Acme.App", "Conditional/Off.cs", original);
        string outsideLinked = fixture.WriteSource("Outside", "Shared.cs", original);

        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Modules/*/Handler.cs" />
                <Compile Remove="Modules/Legacy/Handler.cs" />
                <Compile Include="Conditional/Off.cs" Condition="'$(Configuration)' == 'Release'" />
                <Compile Include="../Outside/Shared.cs">
                  <Link>Shared/Outside.cs</Link>
                </Compile>
              </ItemGroup>
            </Project>
            """);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.Summary.Failed.ShouldBe(0);
        plan.Summary.Changed.ShouldBe(1);
        plan.Summary.Skipped.ShouldBe(1);
        plan.FileEdits.Select(edit => edit.RelativePath).ShouldBe(["Modules/Orders/Handler.cs"]);
        plan.FileEdits.Single().UpdatedText.ShouldBe(migrated);
        plan.Entries.Single(entry => entry.Kind == "skipped").Path.ShouldBe("Shared/Outside.cs");
        File.ReadAllText(keptWildcard).ShouldBe(original);
        File.ReadAllText(removedExplicit).ShouldBe(original);
        File.ReadAllText(conditionalFalse).ShouldBe(original);
        File.ReadAllText(outsideLinked).ShouldBe(original);
    }
}
