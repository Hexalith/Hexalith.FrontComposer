using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Tests reporting of manual findings when migration cannot safely edit a source file.</summary>
public sealed class MigrationPlannerUnsupportedActionTests
{
    /// <summary>Retains each sidecar finding and discards every proposed edit for the affected file.</summary>
    [Fact]
    public async Task PlanRetainsSidecarFindingsWhenAnOperationIsRejectedAsync()
    {
        using var fixture = CliFixture.Create();
        const string source = """
            services.AddFrontComposerDebugOverlay();
            otherServices.AddFrontComposerDebugOverlay();
            """;
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteSource("Acme.App", "Program.cs", source);
        _ = fixture.WriteGeneratedDiagnosticSidecar("Acme.App", "Debug", "net10.0", "manual.diagnostics.json", """
            [
                {"id":"HFCM9002","path":"Program.cs","what":"Keep the role metadata"},
                {"id":"HFCM9002","path":"Program.cs","what":"Review the visibility condition"}
            ]
            """);
        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        int rejectedPosition = source.LastIndexOf(FrontComposerMigrationCodeFixProvider.ObsoleteApi, StringComparison.Ordinal);
        var provider = new SelectiveMigrationCodeFixProvider(rejectedPosition);

        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, provider, TestContext.Current.CancellationToken);

        plan.FileEdits.ShouldBeEmpty();
        plan.Entries.ShouldAllBe(entry => entry.Kind == "manual-only" && entry.Path == "Program.cs");
        plan.Entries.Select(entry => entry.DiagnosticId).ShouldBe(["HFCM9002", "HFCM9002", "HFCM9001"]);
        plan.Entries.Select(entry => entry.What).ShouldBe([
            "Keep the role metadata",
            "Review the visibility condition",
            "Migration diagnostic was not eligible for an automated safe fix.",
        ]);
    }
}
