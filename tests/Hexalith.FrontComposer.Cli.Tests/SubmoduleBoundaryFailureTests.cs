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

    /// <summary>Refreshes the manifest after a successful write and protects later edits.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ManifestChangeDuringApplyProtectsPendingWritesAsync(bool manifestUnreadable)
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".git"));
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string first = fixture.WriteSource("Acme.App", "A.cs", OriginalSource);
        string submoduleSource = fixture.WriteSource("Acme.App", "B/Program.cs", OriginalSource);
        string last = fixture.WriteSource("Acme.App", "C.cs", OriginalSource);
        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, cancellationToken);
        plan.FileEdits.Count.ShouldBe(3);

        string manifest = Path.Combine(fixture.Root, ".gitmodules");
        PlannedFileEdit firstEdit = plan.FileEdits.Single(edit => edit.RelativePath == "A.cs");
        plan = plan with
        {
            FileEdits =
            [
                firstEdit with { Entries = new AfterAppliedMigrationEntries(firstEdit.Entries, ChangeManifest) },
                .. plan.FileEdits.Where(edit => edit.RelativePath != "A.cs"),
            ],
        };

        MigrationResult result = await MigrationApplier.ApplyAsync(plan, cancellationToken);

        result.Applied.ShouldBeFalse();
        result.Summary.Failed.ShouldBe(1);
        result.Summary.Changed.ShouldBe(manifestUnreadable ? 1 : 2);
        MigrationEntry failure = result.Entries.Single(entry => entry.Kind == "failed");
        failure.DiagnosticId.ShouldBe("HFCM0004");
        failure.Path.ShouldBe(manifestUnreadable ? ".gitmodules" : "B/Program.cs");
        File.ReadAllText(first).ShouldBe("services.AddFrontComposerDevMode();");
        File.ReadAllText(submoduleSource).ShouldBe(OriginalSource);
        File.ReadAllText(last).ShouldBe(manifestUnreadable ? OriginalSource : "services.AddFrontComposerDevMode();");

        void ChangeManifest()
        {
            if (manifestUnreadable)
            {
                _ = Directory.CreateDirectory(manifest);
            }
            else
            {
                File.WriteAllText(manifest, """
                    [submodule "Module"]
                        path = Acme.App/B
                    """);
            }
        }
    }

    /// <summary>Checks the target after staging and discards the staged data on rejection.</summary>
    [Fact]
    public async Task MigrationDiscardsStagedSourceWhenReplacementIsRejectedAsync()
    {
        using var fixture = CliFixture.Create();
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        string directory = Path.GetDirectoryName(source)!;
        const string replacement = "services.AddFrontComposerDevMode();";

        bool written = await SourceFile.TryWriteAsync(
            source,
            replacement,
            System.Text.Encoding.UTF8,
            () =>
            {
                string staged = Directory.GetFiles(directory, "*.tmp").ShouldHaveSingleItem();
                File.ReadAllText(staged).ShouldBe(replacement);
                return false;
            },
            TestContext.Current.CancellationToken);

        written.ShouldBeFalse();
        File.ReadAllText(source).ShouldBe(OriginalSource);
        Directory.GetFiles(directory, "*.tmp").ShouldBeEmpty();
    }
}
