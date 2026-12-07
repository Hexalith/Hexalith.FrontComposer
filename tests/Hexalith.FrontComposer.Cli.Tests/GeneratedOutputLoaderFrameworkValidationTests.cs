using System.Text.Json;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Regression tests verifying target framework validation before <c>dotnet</c> process invocation.
/// </summary>
public sealed class GeneratedOutputLoaderFrameworkValidationTests
{
    /// <summary>
    /// Rejects invalid explicit frameworks before launching <c>dotnet msbuild</c> or <c>dotnet build</c>.
    /// </summary>
    [Theory]
    [InlineData("../../etc")]
    [InlineData("../foo")]
    [InlineData(";rm -rf")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("-p:OutputPath=x")]
    [InlineData("net10.0,Other")]
    [InlineData("net10.0%3B")]
    [InlineData("net10.0=bad")]
    [InlineData("net10.0 foo")]
    [InlineData("C:\\outside")]
    [InlineData("net10.0/sub")]
    [InlineData("$(TargetFramework)")]
    [InlineData("net10.0.")]
    [InlineData(".net10.0")]
    public async Task LoadAsync_InvalidExplicitFrameworkWithBuild_ReturnsInvalidArgumentsWithoutInvokingDotnet(string framework)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        List<IReadOnlyList<string>> invocations = [];
        using StringWriter error = new();

        InspectLoadResult result = await GeneratedOutputLoader.LoadAsync(
            project,
            "Debug",
            framework,
            build: true,
            absolutePaths: false,
            error,
            (args, _, _) =>
            {
                invocations.Add(args);
                return Task.FromResult((0, string.Empty));
            },
            CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.ExitCode.ShouldBe(ExitCodes.InvalidArguments);
        result.Error.ShouldStartWith("--framework");
        invocations.ShouldBeEmpty();
    }

    /// <summary>
    /// Rejects invalid explicit frameworks immediately without <c>--build</c>, even when <c>obj</c> is absent.
    /// </summary>
    [Theory]
    [InlineData("../../etc")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    public async Task LoadAsync_InvalidExplicitFrameworkWithoutBuild_ReturnsInvalidArguments(string framework)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        using StringWriter error = new();

        InspectLoadResult result = await GeneratedOutputLoader.LoadAsync(
            project,
            "Debug",
            framework,
            build: false,
            absolutePaths: false,
            error,
            (_, _, _) => throw new InvalidOperationException("dotnet should not be invoked."),
            CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.ExitCode.ShouldBe(ExitCodes.InvalidArguments);
        result.Error.ShouldStartWith("--framework");
    }

    /// <summary>
    /// Fails closed when MSBuild evaluates a malformed <c>TargetFramework</c> or <c>TargetFrameworks</c> value without invoking <c>dotnet build</c>.
    /// </summary>
    [Theory]
    [InlineData("../../etc", "")]
    [InlineData("../outside", "")]
    [InlineData("net10.0,Other", "")]
    [InlineData(".", "")]
    [InlineData("-p:Foo=Bar", "")]
    [InlineData("", "../../etc")]
    [InlineData("", "net10.0%3B")]
    public async Task LoadAsync_MalformedEvaluatedTargetFrameworkWithBuild_ReturnsInvalidArgumentsWithoutInvokingBuild(
        string evaluatedTargetFramework,
        string evaluatedTargetFrameworks)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        List<IReadOnlyList<string>> invocations = [];
        string msbuildProperties = JsonSerializer.Serialize(new
        {
            Properties = new
            {
                TargetFramework = evaluatedTargetFramework,
                TargetFrameworks = evaluatedTargetFrameworks,
            },
        });
        using StringWriter error = new();

        InspectLoadResult result = await GeneratedOutputLoader.LoadAsync(
            project,
            "Debug",
            framework: null,
            build: true,
            absolutePaths: false,
            error,
            (args, _, _) =>
            {
                invocations.Add(args);
                return Task.FromResult((0, msbuildProperties));
            },
            CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.ExitCode.ShouldBe(ExitCodes.InvalidArguments);
        result.Error.ShouldStartWith("--framework");
        invocations.Count.ShouldBe(1);
        invocations[0][0].ShouldBe("msbuild");
    }

    /// <summary>
    /// Preserves valid explicit target framework behavior with <c>--build</c>.
    /// </summary>
    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    [InlineData("netstandard2.0")]
    [InlineData("net10.0-windows10.0.19041.0")]
    public async Task LoadAsync_ValidExplicitFrameworkWithBuild_InvokesDotnetBuildDirectly(string framework)
    {
        ArgumentNullException.ThrowIfNull(framework);

        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", framework);
        List<IReadOnlyList<string>> invocations = [];
        using StringWriter error = new();

        InspectLoadResult result = await GeneratedOutputLoader.LoadAsync(
            project,
            "Debug",
            framework,
            build: true,
            absolutePaths: false,
            error,
            (args, _, _) =>
            {
                invocations.Add(args);
                _ = fixture.WriteGenerated("Acme.App", "Debug", framework, "Acme.Shipping.ShipmentProjection.g.razor.cs", string.Empty);
                return Task.FromResult((0, string.Empty));
            },
            CancellationToken.None);

        result.Success.ShouldBeTrue(result.Error);
        result.Report.ShouldNotBeNull();
        result.Report.Framework.ShouldBe(framework);
        invocations.Count.ShouldBe(1);
        invocations[0].ShouldBe(GeneratedOutputLoader.CreateBuildArguments(Path.GetFullPath(project), "Debug", framework));
    }

    /// <summary>
    /// Rejects invalid <c>--framework</c> values end-to-end through the CLI with <c>--build</c> without invoking <c>dotnet build</c>.
    /// </summary>
    [Theory]
    [InlineData("../../etc")]
    [InlineData("../foo")]
    [InlineData(";rm -rf")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("net10.0,Other")]
    public async Task Inspect_InvalidFrameworkWithBuild_ReturnsInvalidArgumentsWithoutBuilding(string framework)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        File.WriteAllText(project, "<Project><BrokenXml");
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = await CliApplication.RunAsync(
            ["inspect", "--project", project, "--framework=" + framework, "--build"],
            output,
            error,
            CancellationToken.None);

        exitCode.ShouldBe(ExitCodes.InvalidArguments, error.ToString());
        error.ToString().ShouldStartWith("--framework");
        output.ToString().ShouldBeEmpty();
        Directory.Exists(Path.Combine(Path.GetDirectoryName(project)!, "obj")).ShouldBeFalse();
    }

    /// <summary>
    /// Rejects <c>--framework</c> when supplied without a value so it cannot implicitly become <c>true</c>.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Inspect_MissingFrameworkValue_ReturnsInvalidArguments(bool build)
    {
        using var fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net10.0");
        _ = fixture.WriteGenerated("Acme.App", "Debug", "true", "Acme.Shipping.ShipmentProjection.g.razor.cs", string.Empty);
        string[] args = build
            ? ["inspect", "--project", project, "--framework", "--build"]
            : ["inspect", "--project", project, "--framework"];
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = await CliApplication.RunAsync(args, output, error, CancellationToken.None);

        exitCode.ShouldBe(ExitCodes.InvalidArguments, error.ToString());
        error.ToString().ShouldContain("--framework requires a value");
        output.ToString().ShouldBeEmpty();
    }
}
