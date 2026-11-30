using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class GeneratedProjectShapeTests
{
    [Theory]
    [InlineData("<Project Sdk='Example.Build.Sdk' />")]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk;Example.Build.Sdk' />")]
    [InlineData("<Project Sdk='$(SelectedSdk)' />")]
    [InlineData("<Project><Sdk Name='Microsoft.NET.Sdk' /></Project>")]
    [InlineData("<Project xmlns='urn:example:project' />")]
    [InlineData("<Project xmlns:other='urn:example:project'><other:ItemGroup /></Project>")]
    [InlineData("<ItemGroup />")]
    [InlineData("<Project><PropertyGroup></Project>")]
    [InlineData("<!DOCTYPE Project SYSTEM 'urn:example:project'><Project />")]
    [InlineData("<Project><PropertyGroup><RestoreConfigFile>alternate.config</RestoreConfigFile></PropertyGroup></Project>")]
    public void UnsafeProjectDocumentsFailClosed(string xml)
    {
        const string path = "Billing/Billing.csproj";

        PackageBoundaryDiagnostics(path, xml).ShouldContain(diagnostic => diagnostic.Path == path);
    }

    [Theory]
    [InlineData("PackageReference", "<PackageReference Include='Unapproved.Package' />")]
    [InlineData("PackageReference", "<PackageReference Update='Unapproved.Package' />")]
    [InlineData("PackageReference", "<PackageReference><Include>Unapproved.Package</Include></PackageReference>")]
    [InlineData("PackageReference", "<PackageReference><Update>Unapproved.Package</Update></PackageReference>")]
    [InlineData("PackageReference", "<PackageReference Include='Unapproved&#46;Package' />")]
    [InlineData("GlobalPackageReference", "<GlobalPackageReference Include='Unapproved.Package' Version='1.0' />")]
    [InlineData("GlobalPackageReference", "<GlobalPackageReference><Update>Unapproved.Package</Update></GlobalPackageReference>")]
    [InlineData("PackageDownload", "<PackageDownload Include='Unapproved.Package' Version='[1.0]' />")]
    [InlineData("PackageDownload", "<PackageDownload><Include>Unapproved.Package</Include></PackageDownload>")]
    public void NuGetPackageItemsUseTheExistingAllowlist(string itemName, string reference)
    {
        const string path = "Billing/Billing.csproj";
        string xml = $"<Project><ItemGroup>{reference}</ItemGroup></Project>";

        PackageBoundaryDiagnostics(path, xml).ShouldContain(diagnostic =>
            diagnostic.Path == path && diagnostic.Message == $"{itemName} 'Unapproved.Package' is not approved.");
    }

    [Theory]
    [InlineData("<ProjectReference Include='/absolute/Example.csproj' />")]
    [InlineData("<ProjectReference Include='C:\\absolute\\Example.csproj' />")]
    [InlineData("<ProjectReference Include='C:Example.csproj' />")]
    [InlineData("<ProjectReference Include='\\\\host\\share\\Example.csproj' />")]
    [InlineData("<ProjectReference Include='$(ProjectDirectory)/Example.csproj' />")]
    [InlineData("<ProjectReference Include='@(Projects)' />")]
    [InlineData("<ProjectReference Include='%(ProjectPath)' />")]
    [InlineData("<ProjectReference Include='modules/../Example.csproj' />")]
    [InlineData("<ProjectReference Include='modules/*/Example.csproj' />")]
    [InlineData("<ProjectReference Update='/absolute/Example.csproj' />")]
    [InlineData("<ProjectReference><Include>/absolute/Example.csproj</Include></ProjectReference>")]
    public void ProjectReferencesRequireLiteralInTreePaths(string reference)
    {
        const string path = "Billing/Billing.csproj";
        string xml = $"<Project><ItemGroup>{reference}</ItemGroup></Project>";

        PackageBoundaryDiagnostics(path, xml).ShouldContain(diagnostic => diagnostic.Path == path);
    }

    [Theory]
    [InlineData("Directory.Build.props")]
    [InlineData("Directory.Build.targets")]
    public void ProjectLikeFilesRejectDeniedElements(string path)
    {
        PackageBoundaryDiagnostics(path, "<Project><ImportGroup /></Project>")
            .ShouldContain(diagnostic => diagnostic.Path == path);
    }

    [Theory]
    [InlineData("Microsoft.NET.Sdk")]
    [InlineData("Microsoft.NET.Sdk.Web")]
    [InlineData("Microsoft.NET.Sdk.Razor")]
    public void OrdinarySdkProjectsRemainAdmitted(string sdk)
    {
        string xml = $"""
            <Project Sdk='{sdk}'>
              <!-- <Target Name='CommentOnly' /> -->
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <Description>PostBuildEvent documentation</Description>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include='hexalith.frontcomposer.contracts' />
                <PackageReference Update='Shouldly' />
                <GlobalPackageReference Include='Hexalith.FrontComposer.SourceTools' Version='1.0' />
                <PackageDownload Include='xunit.runner.visualstudio' Version='[2.5.0]' />
                <ProjectReference Include='./Domain/Domain.csproj' />
                <ProjectReference Include='Domain\Contacts.csproj' />
              </ItemGroup>
            </Project>
            """;

        PackageBoundaryDiagnostics("Billing/Billing.csproj", xml).ShouldBeEmpty();
    }

    [Fact]
    public void StandardMsBuildNamespaceIsRecognized()
    {
        const string xml = """
            <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <ItemGroup>
                <PackageReference Include="Hexalith.FrontComposer.Contracts" />
              </ItemGroup>
            </Project>
            """;

        PackageBoundaryDiagnostics("Billing/Billing.csproj", xml).ShouldBeEmpty();
    }

    [Fact]
    public void EncodingPreambleKeepsOrdinaryProjectAdmitted()
    {
        const string xml = "\uFEFF<?xml version='1.0' encoding='utf-8'?><Project Sdk='Microsoft.NET.Sdk' />";

        PackageBoundaryDiagnostics("Billing/Billing.csproj", xml).ShouldBeEmpty();
    }

    private static GeneratedCodeDiagnostic[] PackageBoundaryDiagnostics(string path, string xml)
        => GeneratedBoundedContextValidator.Validate([new GeneratedCodeFile(path, xml)])
            .Diagnostics.Where(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.PackageBoundary)
            .ToArray();
}
