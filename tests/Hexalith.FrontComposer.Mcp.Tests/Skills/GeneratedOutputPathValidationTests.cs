using Hexalith.FrontComposer.Contracts.Conformance;
using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

/// <summary>Verifies that generated output paths use the exact obj directory segment.</summary>
public sealed class GeneratedOutputPathValidationTests
{
    /// <summary>Keeps manifest evidence and generated-file edit detection aligned.</summary>
    [Theory]
    [InlineData("obj", false, true)]
    [InlineData("OBJ", true, true)]
    [InlineData("Billing/obj", false, true)]
    [InlineData("Objective", false, false)]
    [InlineData("Billing/notobj", true, false)]
    [InlineData("obj/..", false, false)]
    [InlineData("Billing/obj/..", true, false)]
    [InlineData("Billing/obj/Debug/..", false, true)]
    [InlineData("obj/Debug/./..", true, true)]
    [InlineData("Billing/obj/Debug/../..", true, false)]
    [InlineData("../obj", false, false)]
    [InlineData("Billing/../../obj", false, false)]
    [InlineData("C:/Billing/obj/Debug/..", true, true)]
    [InlineData("C:/../obj", true, false)]
    [InlineData("//server/share/../obj", true, false)]
    [InlineData("//server/obj/Debug/..", true, true)]
    public void ValidatorRequiresAnExactObjDirectory(string directory, bool useBackslashes, bool isManagedOutput)
    {
        string projectRelativePath = GeneratedOutputPathContract.BuildProjectRelativePath(
            "Release", "net11.0", "FrontComposerMcpManifest.g.cs");
        string path = directory + projectRelativePath[projectRelativePath.IndexOf('/')..];
        if (useBackslashes)
        {
            path = path.Replace('/', '\\');
        }

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(
            [new GeneratedCodeFile(path, "// FrontComposer MCP manifest")]);

        result.Diagnostics.Any(d => d.Category == GeneratedCodeFailureCategory.GeneratedFileEdit)
            .ShouldBe(!isManagedOutput);
        result.Diagnostics.Any(d => d.Category == GeneratedCodeFailureCategory.SourceToolsManifest)
            .ShouldBe(!isManagedOutput);
    }

    /// <summary>Requires manifest content even when the file has a valid generated output path.</summary>
    [Fact]
    public void ManagedOutputPathAloneDoesNotSupplyManifestEvidence()
    {
        string path = GeneratedOutputPathContract.BuildProjectRelativePath(
            "Release", "net11.0", "OtherOutput.g.cs");

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(
            [new GeneratedCodeFile(path, "// Other generated code")]);

        result.Diagnostics.ShouldNotContain(d => d.Category == GeneratedCodeFailureCategory.GeneratedFileEdit);
        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.SourceToolsManifest);
    }
}
