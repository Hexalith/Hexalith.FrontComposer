using Hexalith.FrontComposer.SourceTools.Tests.Parsing.TestFixtures;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Integration;

public sealed class HeadlessGenerationTests
{
    private const string Projection = """
        using Hexalith.FrontComposer.Contracts.Attributes;

        namespace TestDomain;

        [BoundedContext("Orders")]
        [Projection]
        public partial class OrderProjection
        {
            public int Count { get; set; }
        }
        """;

    [Fact]
    public void Generator_WithoutShell_CompilesContractsAndPreservesManifest()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation withShell = CompilationHelper.CreateCompilation(
            [Projection, CommandTestSources.MultiFieldCommand]);
        CSharpCompilation headless = withShell.RemoveReferences(withShell.References.Where(IsUiReference));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());
        GeneratorDriver headlessRun = driver.RunGeneratorsAndUpdateCompilation(
            headless, out Compilation output, out var diagnostics, cancellationToken);

        diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        output.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        Dictionary<string, string> headlessSources = GetSources(headlessRun);
        headlessSources.Keys.ShouldBe(
            [
                "FrontComposerMcpManifest.g.cs",
                "__FrontComposerProjectionTemplatesRegistration.g.cs",
                "TestDomain.OrderProjectionRegistration.g.cs",
                "TestDomain.PlaceOrderCommand.CommandRegistration.g.cs",
            ],
            ignoreOrder: true);

        GeneratorDriver shellRun = headlessRun.RunGeneratorsAndUpdateCompilation(
            withShell, out Compilation shellOutput, out var shellDiagnostics, cancellationToken);
        shellDiagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        shellOutput.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        Dictionary<string, string> shellSources = GetSources(shellRun);
        shellSources.Keys.ShouldContain("TestDomain.OrderProjection.g.razor.cs");
        shellSources.Keys.ShouldContain("TestDomain.PlaceOrderCommand.CommandPage.g.razor.cs");
        headlessSources["FrontComposerMcpManifest.g.cs"].ShouldBe(shellSources["FrontComposerMcpManifest.g.cs"]);
        headlessSources["TestDomain.OrderProjectionRegistration.g.cs"]
            .ShouldBe(shellSources["TestDomain.OrderProjectionRegistration.g.cs"]);

        const string commandRegistration = "TestDomain.PlaceOrderCommand.CommandRegistration.g.cs";
        headlessSources[commandRegistration].ShouldContain("Commands: new List<string> { typeof(PlaceOrderCommand).FullName! }");
        headlessSources[commandRegistration].ShouldContain("FullPageCommands = new List<string>()");
        shellSources[commandRegistration].ShouldContain("FullPageCommands = new List<string> { typeof(PlaceOrderCommand).FullName! }");
    }

    private static bool IsUiReference(MetadataReference reference)
        => Path.GetFileName(reference.Display) is { } name
            && (name.StartsWith("Fluxor", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.FluentUI.", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.JSInterop", StringComparison.Ordinal)
                || name is "Hexalith.FrontComposer.Contracts.UI.dll" or "Hexalith.FrontComposer.Shell.dll");

    private static Dictionary<string, string> GetSources(GeneratorDriver driver)
        => driver.GetRunResult().Results.Single().GeneratedSources.ToDictionary(
            source => source.HintName,
            source => source.SourceText.ToString(),
            StringComparer.Ordinal);
}
