using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Verifies migration failure reporting when project source discovery is interrupted.</summary>
public sealed class MigrationSourceEnumerationFailureTests
{
    /// <summary>Fails the plan when source discovery encounters an inaccessible directory.</summary>
    [Theory]
    [InlineData(null, "--dry-run")]
    [InlineData(null, "--apply")]
    [InlineData("*.cs", "--dry-run")]
    [InlineData("*.cs", "--apply")]
    [InlineData("Hidden.cs", "--dry-run")]
    [InlineData("Hidden.cs", "--apply")]
    public async Task DirectoryAccessFailureDiscardsThePlanAsync(string? explicitPattern, string mode)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Requires Unix directory permissions.");
            return;
        }

        const string OriginalSource = "services.AddFrontComposerDebugOverlay();";
        const string InaccessibleDirectory = "PrivateSourceDirectory";
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        _ = fixture.WriteSource("Acme.App", InaccessibleDirectory + "/Nested/Hidden.cs", "namespace Acme.App;");
        File.WriteAllText(project, explicitPattern is not null
            ? $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
                  <ItemGroup><Compile Include="Program.cs;{{InaccessibleDirectory}}/Nested/{{explicitPattern}}" /></ItemGroup>
                </Project>
                """
            : """<Project Sdk="Microsoft.NET.Sdk" />""");

        string inaccessible = Path.Combine(Path.GetDirectoryName(project)!, InaccessibleDirectory);
        UnixFileMode originalMode = File.GetUnixFileMode(inaccessible);
        try
        {
            File.SetUnixFileMode(inaccessible, UnixFileMode.None);
            try
            {
                _ = Directory.GetFileSystemEntries(inaccessible);
                Assert.Skip("The current account can read directories without permissions.");
            }
            catch (UnauthorizedAccessException)
            {
            }

            using StringWriter output = new();
            using StringWriter error = new();
            int exitCode = await CliApplication.RunAsync(
                ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", mode, "--format", "json"],
                output,
                error,
                TestContext.Current.CancellationToken);

            string json = output.ToString();
            exitCode.ShouldBe(ExitCodes.ApplyWriteFailure, json + error.ToString());
            error.ToString().ShouldBeEmpty();
            using var report = JsonDocument.Parse(json);
            report.RootElement.GetProperty("applied").GetBoolean().ShouldBeFalse();
            JsonElement summary = report.RootElement.GetProperty("summary");
            summary.GetProperty("failed").GetInt32().ShouldBe(1);
            summary.GetProperty("unchanged").GetInt32().ShouldBe(0);
            summary.GetProperty("changed").GetInt32().ShouldBe(0);
            JsonElement entry = report.RootElement.GetProperty("entries").EnumerateArray().Single();
            entry.GetProperty("kind").GetString().ShouldBe("failed");
            entry.GetProperty("path").GetString().ShouldBe("Acme.App.csproj");
            entry.GetProperty("what").GetString().ShouldNotBeNull().ShouldContain("could not be enumerated");
            json.ShouldNotContain(fixture.Root, Case.Sensitive);
            json.ShouldNotContain(InaccessibleDirectory, Case.Sensitive);
            File.ReadAllText(source).ShouldBe(OriginalSource);
        }
        finally
        {
            File.SetUnixFileMode(inaccessible, originalMode);
        }
    }

    /// <summary>Allows discovery to continue when an explicit include matches no file.</summary>
    [Fact]
    public async Task MissingAndNonFileIncludesAreIgnoredAsync()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Program.cs", "services.AddFrontComposerDebugOverlay();");
        _ = fixture.WriteSource("Acme.App", "Directory.cs/Nested.cs", "services.AddFrontComposerDebugOverlay();");
        File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
              <ItemGroup><Compile Include="MissingFile.cs;Directory.cs;MissingDirectory/*.cs;Program.cs/*.cs;Program.cs" /></ItemGroup>
            </Project>
            """);

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", "--dry-run", "--format", "json"],
            output,
            error,
            TestContext.Current.CancellationToken);

        string json = output.ToString();
        exitCode.ShouldBe(ExitCodes.Success, json + error.ToString());
        error.ToString().ShouldBeEmpty();
        using var report = JsonDocument.Parse(json);
        JsonElement entry = report.RootElement.GetProperty("entries").EnumerateArray().Single();
        entry.GetProperty("kind").GetString().ShouldBe("safe-fix");
        entry.GetProperty("path").GetString().ShouldBe("Program.cs");
    }

    /// <summary>Leaves definitively excluded sources out of discovery even when their directory is inaccessible.</summary>
    [Theory]
    [InlineData("*.cs", "Private/**")]
    [InlineData("Hidden.cs", "Private/Nested/Hidden.cs")]
    public async Task ExcludedSourcesDoNotBlockDiscoveryAsync(string include, string exclude)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Requires Unix directory permissions.");
            return;
        }

        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Program.cs", "services.AddFrontComposerDebugOverlay();");
        _ = fixture.WriteSource("Acme.App", "Private/Nested/Hidden.cs", "services.AddFrontComposerDebugOverlay();");
        File.WriteAllText(project, $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
              <ItemGroup><Compile Include="Program.cs;Private/Nested/{{include}}" Exclude="{{exclude}}" /></ItemGroup>
            </Project>
            """);

        string excludedDirectory = Path.Combine(Path.GetDirectoryName(project)!, "Private");
        UnixFileMode originalMode = File.GetUnixFileMode(excludedDirectory);
        try
        {
            File.SetUnixFileMode(excludedDirectory, UnixFileMode.None);
            using StringWriter output = new();
            using StringWriter error = new();
            int exitCode = await CliApplication.RunAsync(
                ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", "--dry-run", "--format", "json"],
                output,
                error,
                TestContext.Current.CancellationToken);

            string json = output.ToString();
            exitCode.ShouldBe(ExitCodes.Success, json + error.ToString());
            error.ToString().ShouldBeEmpty();
            using var report = JsonDocument.Parse(json);
            JsonElement entry = report.RootElement.GetProperty("entries").EnumerateArray().Single();
            entry.GetProperty("kind").GetString().ShouldBe("safe-fix");
            entry.GetProperty("path").GetString().ShouldBe("Program.cs");
        }
        finally
        {
            File.SetUnixFileMode(excludedDirectory, originalMode);
        }
    }
}
