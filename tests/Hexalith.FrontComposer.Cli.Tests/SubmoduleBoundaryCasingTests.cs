using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Verifies that migration recognizes Git configuration names for submodule paths.</summary>
public sealed class SubmoduleBoundaryCasingTests
{
    /// <summary>Protects the declared path while allowing migration of source outside it.</summary>
    /// <param name="section">The Git config section declaration.</param>
    /// <param name="key">The spelling of the Git config path key.</param>
    [Theory]
    [InlineData("[SuBMoDuLe \"VendorLib\"]", "path")]
    [InlineData("[submodule \"VendorLib\"]", "PaTh")]
    [InlineData("[SuBMoDuLe\t\"VendorLib\"]", "PaTh")]
    [InlineData("[SuBMoDuLe.VendorLib]", "PaTh")]
    public async Task MigrationRecognizesMixedCaseSubmoduleSectionAndPathKey(string section, string key)
    {
        const string originalSource = "services.AddFrontComposerDebugOverlay();";

        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string protectedSource = fixture.WriteSource("Acme.App", "vendor/Protected/Code.cs", originalSource);
        string editableSource = fixture.WriteSource("Acme.App", "vendor/Editable/Code.cs", originalSource);
        File.WriteAllText(
            Path.Combine(Path.GetDirectoryName(project)!, ".gitmodules"),
            $"""
            {section}
              {key} = vendor/Protected
              path-cache = vendor/Editable
              url = https://example.invalid/lib.git
            """);

        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = await CliApplication.RunAsync(
            ["migrate", "--project", project, "--from", "9.1.0", "--to", "9.2.0", "--apply", "--format", "json"],
            output,
            error,
            TestContext.Current.CancellationToken);

        exitCode.ShouldBe(ExitCodes.Success, output + error.ToString());
        using var report = JsonDocument.Parse(output.ToString());
        JsonElement summary = report.RootElement.GetProperty("summary");
        summary.GetProperty("skipped").GetInt32().ShouldBe(1);
        summary.GetProperty("changed").GetInt32().ShouldBe(1);
        File.ReadAllText(protectedSource).ShouldBe(originalSource);
        File.ReadAllText(editableSource).ShouldNotContain("AddFrontComposerDebugOverlay");
    }
}
