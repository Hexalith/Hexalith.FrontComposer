using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Verifies fail-closed reporting when the selected migration project cannot be loaded.</summary>
public sealed class MigrationProjectLoadFailureTests
{
    private const string OriginalSource = "services.AddFrontComposerDebugOverlay();";

    /// <summary>Reports malformed project files through the regular migration result in either mode.</summary>
    [Theory]
    [InlineData("--dry-run", "<Project><PrivateProjectData>", "malformed XML")]
    [InlineData("--apply", "<Project><PrivateProjectData>", "malformed XML")]
    [InlineData("--apply", "<PrivateProjectData />", "MSBuild Project root")]
    [InlineData("--apply", """<Project xmlns="urn:PrivateProjectData" />""", "MSBuild Project root")]
    public async Task MalformedProjectProducesOneFailedEntryAsync(string mode, string projectXml, string reason)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        File.WriteAllText(project, projectXml);

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", mode, "--format", "json"],
            output,
            error,
            CancellationToken.None);

        exitCode.ShouldBe(ExitCodes.ApplyWriteFailure, output + error.ToString());
        error.ToString().ShouldBeEmpty();
        string json = output.ToString();
        using var report = JsonDocument.Parse(json);
        report.RootElement.GetProperty("applied").GetBoolean().ShouldBeFalse();
        report.RootElement.GetProperty("summary").GetProperty("failed").GetInt32().ShouldBe(1);
        report.RootElement.GetProperty("summary").GetProperty("unchanged").GetInt32().ShouldBe(0);
        JsonElement entry = report.RootElement.GetProperty("entries").EnumerateArray().Single();
        entry.GetProperty("kind").GetString().ShouldBe("failed");
        entry.GetProperty("path").GetString().ShouldBe("Acme.App.csproj");
        entry.GetProperty("what").GetString().ShouldNotBeNull().ShouldContain(reason);
        json.ShouldNotContain(fixture.Root, Case.Sensitive);
        json.ShouldNotContain("PrivateProjectData", Case.Sensitive);
        File.ReadAllText(source).ShouldBe(OriginalSource);
    }

    /// <summary>Accepts legacy MSBuild project files with the canonical XML namespace.</summary>
    [Fact]
    public async Task ProjectWithLegacyNamespaceRemainsEligibleAsync()
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        File.WriteAllText(project, """
            <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <ItemGroup><Compile Include="Program.cs" /></ItemGroup>
            </Project>
            """);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, TestContext.Current.CancellationToken);

        plan.FileEdits.Count.ShouldBe(1);
        plan.Summary.Changed.ShouldBe(1);
        plan.Summary.Failed.ShouldBe(0);
    }

    /// <summary>Handles loss of the selected project or access to it between selection and planning.</summary>
    [Theory]
    [InlineData(false, "was not found")]
    [InlineData(true, "access was denied")]
    public async Task ProjectPathThatCannotBeOpenedFailsPlanningAsync(bool replaceWithDirectory, string reason)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        File.Delete(project);
        if (replaceWithDirectory)
        {
            _ = Directory.CreateDirectory(project);
        }

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, CancellationToken.None);

        plan.FileEdits.ShouldBeEmpty();
        plan.Summary.Failed.ShouldBe(1);
        plan.Summary.Unchanged.ShouldBe(0);
        MigrationEntry entry = plan.Entries.Single();
        entry.Kind.ShouldBe("failed");
        entry.Path.ShouldBe("Acme.App.csproj");
        entry.What.ShouldContain(reason);
        File.ReadAllText(source).ShouldBe(OriginalSource);
    }
}
