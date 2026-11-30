using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

public sealed class SubmoduleBoundaryFailureTests
{
    private const string OriginalSource = "services.AddFrontComposerDebugOverlay();";

    [Theory]
    [InlineData("--dry-run")]
    [InlineData("--apply")]
    public async Task UnreadableManifestFailsMigrationWithStructuredDiagnostic(string mode)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".gitmodules"));

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", mode, "--format", "json"],
            output,
            error,
            CancellationToken.None);

        exitCode.ShouldBe(ExitCodes.ApplyWriteFailure, output + error.ToString());
        using var report = JsonDocument.Parse(output.ToString());
        report.RootElement.GetProperty("applied").GetBoolean().ShouldBeFalse();
        report.RootElement.GetProperty("summary").GetProperty("failed").GetInt32().ShouldBe(1);
        JsonElement failure = report.RootElement.GetProperty("entries").EnumerateArray().Single();
        failure.GetProperty("kind").GetString().ShouldBe("failed");
        failure.GetProperty("diagnosticId").GetString().ShouldBe("HFCM0004");
        failure.GetProperty("path").GetString().ShouldBe(".gitmodules");
        output.ToString().ShouldNotContain(fixture.Root, Case.Sensitive);
        File.ReadAllText(source).ShouldBe(OriginalSource);
    }

    [Fact]
    public async Task MissingManifestAllowsMigrationInRepository()
    {
        using var fixture = CliFixture.Create();
        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".git"));
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", "--apply"],
            output,
            error,
            CancellationToken.None);

        exitCode.ShouldBe(ExitCodes.Success, output + error.ToString());
        File.ReadAllText(source).ShouldNotContain("AddFrontComposerDebugOverlay");
    }

    [Fact]
    public async Task ManifestUnreadableAfterPlanningBlocksPendingWrites()
    {
        using var fixture = CliFixture.Create();
        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".git"));
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string first = fixture.WriteSource("Acme.App", "A.cs", OriginalSource);
        string second = fixture.WriteSource("Acme.App", "B.cs", OriginalSource);
        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, CancellationToken.None);
        plan.FileEdits.Count.ShouldBe(2);

        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".gitmodules"));
        MigrationResult result = await MigrationApplier.ApplyAsync(plan, CancellationToken.None);

        result.Applied.ShouldBeFalse();
        result.Summary.Failed.ShouldBe(1);
        result.Summary.Changed.ShouldBe(0);
        result.Entries.Single().Path.ShouldBe(".gitmodules");
        File.ReadAllText(first).ShouldBe(OriginalSource);
        File.ReadAllText(second).ShouldBe(OriginalSource);
    }
}
