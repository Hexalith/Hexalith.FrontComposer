using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.SourceTools.Parsing;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Parsing;

/// <summary>
/// Story 2-5 Task 8.5 — parser-side destructive classification + HFC1020/HFC1021 analyzer coverage
/// (AC4 / AC8 / D1 / D20 / ADR-026).
/// </summary>
public class CommandParserDestructiveTests {
    private const string DestructiveWithField = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
[Destructive]
public class DeleteSomethingCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
}";

    private const string DestructiveWithZeroFields = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
[Destructive]
public class DeleteEverythingCommand
{
    public string MessageId { get; set; } = string.Empty;
}";

    private const string DeleteNamedWithoutAttribute = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public class DeleteOrderCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
}";

    private const string NonDestructiveBenignName = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public class ResetCounterCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string CounterId { get; set; } = string.Empty;
}";

    private const string DestructiveWithConfirmationArgs = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
[Destructive(ConfirmationTitle = ""Really delete this order?"", ConfirmationBody = ""The order and all its lines go away."")]
public class DropOrderCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
}";

    private const string ExpandedNameWipeCommand = @"
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public class WipeCacheCommand
{
    public string MessageId { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
}";

    [Fact]
    public void Parse_MetadataOnlyCommand_ReportsErrorAtSyntaxAnchor()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation library = CompilationHelper.CreateCompilation(NonDestructiveBenignName, assemblyName: "ReferencedCommands");
        using MemoryStream image = new();
        var emitResult = library.Emit(image, cancellationToken: cancellationToken);
        emitResult.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitResult.Diagnostics));
        PortableExecutableReference reference = MetadataReference.CreateFromImage(image.ToArray());

        string source = NonDestructiveBenignName.Replace("ResetCounterCommand", "LocalCounterCommand", StringComparison.Ordinal) + """

            internal static class CommandConsumer {
                public static System.Type ReferencedCommand => typeof(ResetCounterCommand);
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source, additionalReferences: [reference]);
        compilation.GetDiagnostics(cancellationToken).Where(item => item.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        INamedTypeSymbol metadataCommand = compilation.GetTypeByMetadataName("TestDomain.ResetCounterCommand").ShouldNotBeNull();
        metadataCommand.DeclaringSyntaxReferences.ShouldBeEmpty();
        metadataCommand.GetAttributes().Select(attribute => attribute.AttributeClass?.Name).ShouldContain("CommandAttribute");
        TypeOfExpressionSyntax anchor = compilation.SyntaxTrees.Single().GetRoot(cancellationToken)
            .DescendantNodes().OfType<TypeOfExpressionSyntax>().Single();

        CommandParseResult result = CommandParser.Parse(metadataCommand, anchor, compilation, cancellationToken);

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single();
        FileLinePositionSpan anchorSpan = anchor.GetLocation().GetLineSpan();
        diagnostic.Id.ShouldBe(FcDiagnosticIds.HFC1073_MetadataOnlyCommandUnsupported);
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldBe(
            "What: Metadata-only command is unsupported. "
            + "Expected: A [Command] type declared in source. "
            + "Got: Command 'ResetCounterCommand' has no source declaration. "
            + "Fix: Pass a [Command] type declared in source. "
            + "DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1073");
        diagnostic.FilePath.ShouldBe(anchorSpan.Path);
        diagnostic.Line.ShouldBe(anchorSpan.StartLinePosition.Line);
        diagnostic.Column.ShouldBe(anchorSpan.StartLinePosition.Character);

        GeneratorDriverRunResult generation = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(compilation, cancellationToken).GetRunResult();
        generation.Diagnostics.ShouldNotContain(item => item.Id == FcDiagnosticIds.HFC1073_MetadataOnlyCommandUnsupported);
        var generated = generation.Results.Single().GeneratedSources;
        generated.ShouldContain(item => item.HintName == "TestDomain.LocalCounterCommand.CommandForm.g.razor.cs");
        generated.ShouldNotContain(item => item.HintName.Contains("ResetCounterCommand", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_DestructiveAttribute_SetsIsDestructive() {
        CommandParseResult result = CompilationHelper.ParseCommand(DestructiveWithField, "TestDomain.DeleteSomethingCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.IsDestructive.ShouldBeTrue();
        result.Diagnostics.ShouldNotContain(d => d.Id == "HFC1021");
    }

    [Fact]
    public void Parse_DestructiveAttributeWithArgs_CapturesTitleAndBody() {
        CommandParseResult result = CompilationHelper.ParseCommand(DestructiveWithConfirmationArgs, "TestDomain.DropOrderCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.IsDestructive.ShouldBeTrue();
        result.Model.DestructiveConfirmTitle.ShouldBe("Really delete this order?");
        result.Model.DestructiveConfirmBody.ShouldBe("The order and all its lines go away.");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_DeleteNamed_WithoutAttribute_EmitsHFC1020Info() {
        CommandParseResult result = CompilationHelper.ParseCommand(DeleteNamedWithoutAttribute, "TestDomain.DeleteOrderCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.IsDestructive.ShouldBeFalse();
        DiagnosticInfo? hfc1020 = result.Diagnostics.FirstOrDefault(d => d.Id == "HFC1020");
        _ = hfc1020.ShouldNotBeNull();
        hfc1020.Severity.ShouldBe("Info");
        hfc1020.Message.ShouldContain("DeleteOrderCommand");
        hfc1020.Message.ShouldContain("[Destructive]");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_DestructiveWithZeroFields_EmitsHFC1021Error() {
        CommandParseResult result = CompilationHelper.ParseCommand(DestructiveWithZeroFields, "TestDomain.DeleteEverythingCommand");

        // Parse halts on HFC1021 per story D1/AC4 contract.
        result.Model.ShouldBeNull();
        DiagnosticInfo? hfc1021 = result.Diagnostics.FirstOrDefault(d => d.Id == "HFC1021");
        _ = hfc1021.ShouldNotBeNull();
        hfc1021.Severity.ShouldBe("Error");
        hfc1021.Message.ShouldContain("destructive");
    }

    [Theory]
    [InlineData("ResetCounterCommand")]
    [InlineData("RemovedItemsCommand")]
    [InlineData("Delete٢Items")]
    public void Parse_BenignNonDestructiveName_DoesNotEmitHFC1020(string commandName) {
        string source = NonDestructiveBenignName.Replace("ResetCounterCommand", commandName, StringComparison.Ordinal);
        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain." + commandName);

        _ = result.Model.ShouldNotBeNull();
        result.Diagnostics.ShouldNotContain(d => d.Id == "HFC1020");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_ExpandedDestructivePatternWipe_EmitsHFC1020() {
        // Story 2-5 Red Team Attack-2: expanded regex covers Wipe/Erase/Drop/Truncate.
        CommandParseResult result = CompilationHelper.ParseCommand(ExpandedNameWipeCommand, "TestDomain.WipeCacheCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Diagnostics.ShouldContain(d => d.Id == "HFC1020");
    }

    [Theory]
    [InlineData("DeleteWidgetCommand")]
    [InlineData("RemoveWidgetCommand")]
    [InlineData("PurgeWidgetCommand")]
    [InlineData("WipeWidgetCommand")]
    [InlineData("EraseWidgetCommand")]
    [InlineData("DropWidgetCommand")]
    [InlineData("TruncateWidgetCommand")]
    [InlineData("Delete2Items")]
    [InlineData("Remove0ItemsCommand")]
    [InlineData("Wipe9ItemsCommand")]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_CurrentDestructiveVerbPattern_EmitsHFC1020Info(string commandName) {
        string source = $$"""
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[Command]
public class {{commandName}}
{
    public string MessageId { get; set; } = string.Empty;
    public string WidgetId { get; set; } = string.Empty;
}
""";

        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain." + commandName);

        _ = result.Model.ShouldNotBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1020");
        diagnostic.Severity.ShouldBe("Info");
    }
}
