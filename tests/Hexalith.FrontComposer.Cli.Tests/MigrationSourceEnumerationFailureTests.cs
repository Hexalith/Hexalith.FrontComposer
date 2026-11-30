using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Verifies migration failure reporting when project source discovery is interrupted.</summary>
public sealed class MigrationSourceEnumerationFailureTests
{
    /// <summary>Fails the plan when default or explicit globs encounter an inaccessible source directory.</summary>
    [Theory]
    [InlineData(false, "--dry-run")]
    [InlineData(false, "--apply")]
    [InlineData(true, "--dry-run")]
    [InlineData(true, "--apply")]
    public async Task DirectoryAccessFailureDiscardsThePlanAsync(bool explicitGlob, string mode)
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
        File.WriteAllText(project, explicitGlob
            ? $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
                  <ItemGroup><Compile Include="Program.cs;{{InaccessibleDirectory}}/Nested/*.cs" /></ItemGroup>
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
}
