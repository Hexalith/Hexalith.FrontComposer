using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Mutation;

/// <summary>Checks parser and transform argument guards in both mutation lanes.</summary>
[Trait("Category", "MutationErrorRegression")]
public sealed class SourceToolsNullArgumentTests
{
    /// <summary>Checks that each required Roslyn input is validated independently.</summary>
    [Fact]
    public void AttributeParser_NullArgument_RejectsNamedParameter()
    {
        (CSharpCompilation compilation, INamedTypeSymbol symbol, SyntaxNode node) = CreateParserInputs();
        CancellationToken ct = TestContext.Current.CancellationToken;

        Should.Throw<ArgumentNullException>(() => AttributeParser.Parse(null!, node, compilation, ct))
            .ParamName.ShouldBe("typeSymbol");
        Should.Throw<ArgumentNullException>(() => AttributeParser.Parse(symbol, null!, compilation, ct))
            .ParamName.ShouldBe("targetNode");
        Should.Throw<ArgumentNullException>(() => AttributeParser.Parse(symbol, node, null!, ct))
            .ParamName.ShouldBe("compilation");
    }

    /// <summary>Checks that each required Roslyn input is validated independently.</summary>
    [Fact]
    public void CommandParser_NullArgument_RejectsNamedParameter()
    {
        (CSharpCompilation compilation, INamedTypeSymbol symbol, SyntaxNode node) = CreateParserInputs();
        CancellationToken ct = TestContext.Current.CancellationToken;

        Should.Throw<ArgumentNullException>(() => CommandParser.Parse(null!, node, compilation, ct))
            .ParamName.ShouldBe("typeSymbol");
        Should.Throw<ArgumentNullException>(() => CommandParser.Parse(symbol, null!, compilation, ct))
            .ParamName.ShouldBe("targetNode");
        Should.Throw<ArgumentNullException>(() => CommandParser.Parse(symbol, node, null!, ct))
            .ParamName.ShouldBe("compilation");
    }

    /// <summary>Checks the enum fast path and the regular type-name lookup.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MapType_NullTypeName_RejectsNamedParameter(bool isEnum)
    {
        Should.Throw<ArgumentNullException>(() => FieldTypeMapper.MapType(null!, isEnum))
            .ParamName.ShouldBe("fullyQualifiedTypeName");
        FieldTypeMapper.MapType("System.Int32", isEnum).ShouldBe(isEnum ? "Enum" : "Int32");
    }

    /// <summary>Checks that collection detection requires a type name.</summary>
    [Fact]
    public void IsCollectionType_NullTypeName_RejectsNamedParameter()
    {
        Should.Throw<ArgumentNullException>(() => FieldTypeMapper.IsCollectionType(null!))
            .ParamName.ShouldBe("fullyQualifiedTypeName");
        FieldTypeMapper.IsCollectionType("System.Collections.Generic.List<System.Int32>").ShouldBeTrue();
    }

    /// <summary>Checks the model precondition shared by the command transforms.</summary>
    [Fact]
    public void CommandTransforms_NullModel_RejectNamedParameter()
    {
        Should.Throw<ArgumentNullException>(() => CommandFluxorTransform.Transform(null!))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => CommandFormTransform.Transform(null!))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => McpManifestTransform.TransformCommand(null!))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => RegistrationModelTransform.TransformCommand(null!))
            .ParamName.ShouldBe("model");
    }

    /// <summary>Checks that an enum member name must be supplied.</summary>
    [Fact]
    public void HumanizeAndTruncateEnumMember_NullMemberName_RejectsNamedParameter()
    {
        Should.Throw<ArgumentNullException>(() => CommandFormTransform.HumanizeAndTruncateEnumMember(null!))
            .ParamName.ShouldBe("memberName");
        CommandFormTransform.HumanizeAndTruncateEnumMember("InProgress").ShouldBe("In Progress");
    }

    /// <summary>Checks the model precondition shared by the projection transforms.</summary>
    [Fact]
    public void ProjectionTransforms_NullModel_RejectNamedParameter()
    {
        Should.Throw<ArgumentNullException>(() => FluxorModelTransform.Transform(null!))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => McpManifestTransform.TransformProjection(null!))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => RazorModelTransform.Transform(null!, []))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => RegistrationModelTransform.Transform(null!))
            .ParamName.ShouldBe("model");
    }

    /// <summary>Checks that a valid model does not permit a missing diagnostics sink.</summary>
    [Fact]
    public void RazorModelTransform_NullDiagnostics_RejectsNamedParameter()
    {
        var model = new DomainModel("Candidate", "Fixtures", "Tests", null, null, default);

        Should.Throw<ArgumentNullException>(() => RazorModelTransform.Transform(model, null!))
            .ParamName.ShouldBe("diagnostics");
        RazorModelTransform.Transform(model, []).TypeName.ShouldBe("Candidate");
    }

    /// <summary>Checks that schema fingerprints require the appropriate MCP descriptor.</summary>
    [Fact]
    public void SchemaFingerprintTransform_NullDescriptor_RejectsNamedParameter()
    {
        Should.Throw<ArgumentNullException>(() => SchemaFingerprintTransform.CreateCommandPayload(null!))
            .ParamName.ShouldBe("command");
        Should.Throw<ArgumentNullException>(() => SchemaFingerprintTransform.CreateResourcePayload(null!))
            .ParamName.ShouldBe("resource");
    }

    /// <summary>Checks that a missing list is rejected regardless of the other list's framing.</summary>
    [Theory]
    [InlineData("publicApiReferences")]
    [InlineData("samplePaths")]
    public void CreateSkillCorpusResourcePayload_NullList_RejectsNamedParameter(string parameterName)
    {
        Should.Throw<ArgumentNullException>(() => SchemaFingerprintTransform.CreateSkillCorpusResourcePayload(
            "skill", "1.0", "frontcomposer://skill", "Skill", "text/markdown", 1,
            parameterName == "publicApiReferences" ? null! : ["A|B"],
            parameterName == "samplePaths" ? null! : ["sample.cs"]))
            .ParamName.ShouldBe(parameterName);
    }

    private static (CSharpCompilation Compilation, INamedTypeSymbol Symbol, SyntaxNode Node) CreateParserInputs()
    {
        CSharpCompilation compilation = CompilationHelper.CreateCompilation("public sealed class Candidate { }");
        INamedTypeSymbol symbol = compilation.GetTypeByMetadataName("Candidate").ShouldNotBeNull();
        SyntaxNode node = symbol.DeclaringSyntaxReferences.Single().GetSyntax(TestContext.Current.CancellationToken);
        return (compilation, symbol, node);
    }
}
