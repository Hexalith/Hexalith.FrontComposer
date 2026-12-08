using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Tests.Parsing.TestFixtures;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Parsing;

public class AttributeParserTests {
    [Fact]
    public async Task Parse_BasicProjection_ProducesCorrectIR()
        => await VerifyProjectionAsync(TestSources.BasicProjection, "TestDomain.CounterProjection");

    [Fact]
    public async Task Parse_AllFieldTypesProjection_Covers29Types()
        => await VerifyProjectionAsync(TestSources.AllFieldTypesProjection, "TestDomain.AllFieldTypesProjection");

    [Fact]
    public async Task Parse_RecordProjection_ProducesCorrectIR()
        => await VerifyProjectionAsync(TestSources.RecordProjection, "TestDomain.RecordProjection");

    [Fact]
    public async Task Parse_BadgeMappingProjection_ExtractsBadgeSlots()
        => await VerifyProjectionAsync(TestSources.BadgeMappingProjection, "TestDomain.BadgeMappingProjection");

    [Fact]
    public async Task Parse_MultiAttributeProjection_ExtractsBoundedContextAndRole()
        => await VerifyProjectionAsync(TestSources.MultiAttributeProjection, "TestDomain.MultiAttributeProjection");

    [Fact]
    public async Task Parse_GlobalNamespaceProjection_HandlesEmptyNamespace()
        => await VerifyProjectionAsync(TestSources.GlobalNamespaceProjection, "GlobalProjection");

    [Fact]
    public void Parse_DisplayLabelProjection_ExtractsDisplayLabel() {
        ParseResult result = CompilationHelper.ParseProjection(TestSources.DisplayLabelProjection, "TestDomain.DisplayLabelProjection");

        _ = result.Model.ShouldNotBeNull();
        result.Model.BoundedContext.ShouldBe("Orders");
        result.Model.BoundedContextDisplayLabel.ShouldBe("Commandes");
    }

    [Fact]
    public void Parse_BasicProjection_DisplayLabelIsNull() {
        ParseResult result = CompilationHelper.ParseProjection(TestSources.BasicProjection, "TestDomain.CounterProjection");

        _ = result.Model.ShouldNotBeNull();
        result.Model.BoundedContextDisplayLabel.ShouldBeNull();
    }

    // Diagnostic negative-path tests

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_UnsupportedFieldType_EmitsHFC1002() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.UnsupportedFieldProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic[] hfc1002Diagnostics = result.Diagnostics.Where(d => d.Id == "HFC1002").ToArray();
        hfc1002Diagnostics.Length.ShouldBeGreaterThanOrEqualTo(4,
            "Expected HFC1002 for byte[], Dictionary, object, and tuple");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_PropertySuppressMessage_SuppressesOnlyTargetedHFC1002() {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class SuppressedFixtureProjection
            {
                [SuppressMessage(
                    "HexalithFrontComposer",
                    "HFC1002:Unsupported field type",
                    Justification = "Approved exact fixture property.")]
                public Dictionary<string, string> ApprovedFixture { get; set; } = new();

                public object UnapprovedFixture { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("UnapprovedFixture");
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldNotContain("'ApprovedFixture'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_PropertySuppressMessageForOtherCheckId_StillReportsHFC1002() {
        // Pins the checkId comparison in HasSuppressMessage. Without a property that carries a
        // real [SuppressMessage] for a *different* rule, deleting that comparison so any
        // SuppressMessageAttribute suppresses HFC1002 would leave every other test green.
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class OtherCheckIdFixtureProjection
            {
                [SuppressMessage(
                    "Style",
                    "IDE0057:Use range operator",
                    Justification = "Unrelated rule; must not suppress HFC1002.")]
                public Dictionary<string, string> OtherRuleSuppressed { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("OtherRuleSuppressed");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_PropertyUnconditionalSuppressMessageForHfc1002_SuppressesDiagnostic() {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class UnconditionalHfc1002FixtureProjection
            {
                [UnconditionalSuppressMessage(
                    "HexalithFrontComposer",
                    "HFC1002:Unsupported field type",
                    Justification = "Approved unconditional fixture suppression.")]
                public Dictionary<string, string> UnconditionallySuppressed { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_PropertyUnconditionalSuppressMessageForOtherCheckId_StillReportsHFC1002() {
        // Mirrors Parse_PropertySuppressMessageForOtherCheckId_StillReportsHFC1002 for the
        // UnconditionalSuppressMessage branch of HasSuppressMessage checkId comparison.
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class UnconditionalOtherCheckIdFixtureProjection
            {
                [UnconditionalSuppressMessage(
                    "Style",
                    "IDE0057:Use range operator",
                    Justification = "Unrelated rule; must not suppress HFC1002.")]
                public Dictionary<string, string> OtherRuleUnconditionallySuppressed { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("OtherRuleUnconditionallySuppressed");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage")]
    [InlineData("UnconditionalSuppressMessage")]
    public void Parse_TypeLevelSuppressMessageForHfc1002_SuppressesProjectionAndCommandProperties(string attributeName)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            [{{attributeName}}(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "Intentional unsupported fixture projection.")]
            public partial class TypeLevelSuppressedProjection
            {
                public Dictionary<string, string> SuppressedProjectionProp { get; set; } = new();
            }

            [Command]
            [{{attributeName}}(
                "HexalithFrontComposer",
                "HFC1002",
                Justification = "Intentional unsupported fixture command.")]
            public sealed class TypeLevelSuppressedCommand
            {
                public string MessageId { get; set; } = string.Empty;
                public Dictionary<string, string> SuppressedCommandProp { get; set; } = new();
            }

            [Projection]
            public partial class UnsuppressedSiblingProjection
            {
                public object StillReported { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("StillReported");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_OuterEnclosingTypeSuppressMessage_SuppressesNestedProjectionHFC1002()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "Outer container holds intentional unsupported specimen fixtures.")]
            public partial class OuterFixtureContainer
            {
                [Projection]
                public partial class NestedFixtureProjection
                {
                    public Dictionary<string, string> NestedUnsupported { get; set; } = new();
                }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_TypeLevelSuppressMessageWithMemberScope_SuppressesOnlyTargetedProperty()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            [SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "Only TargetedProp is intentionally unsupported.",
                Scope = "member",
                Target = "~P:TestDomain.ScopedTypeProjection.TargetedProp")]
            public partial class ScopedTypeProjection
            {
                public Dictionary<string, string> TargetedProp { get; set; } = new();
                public object UntargetedProp { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        string message = diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        message.ShouldContain("'UntargetedProp'");
        message.ShouldNotContain("'TargetedProp'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_TypeLevelSuppressMessageWithInvalidCategoryOrJustification_StillReportsHFC1002()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            [SuppressMessage(
                "WrongCategory",
                "HFC1002",
                Justification = "Wrong category must be ignored.")]
            public partial class TypeWrongCategoryProjection
            {
                public Dictionary<string, string> WrongCategoryProp { get; set; } = new();
            }

            [Projection]
            [SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002",
                Justification = "   ")]
            public partial class TypeBlankJustificationProjection
            {
                public Dictionary<string, string> BlankJustificationProp { get; set; } = new();
            }

            [Projection]
            [SuppressMessage("HexalithFrontComposer", "HFC1002")]
            public partial class TypeMissingJustificationProjection
            {
                public Dictionary<string, string> MissingJustificationProp { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(3);
        string[] messages = diagnostics
            .Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();
        messages.ShouldContain(message => message.Contains("WrongCategoryProp", StringComparison.Ordinal));
        messages.ShouldContain(message => message.Contains("BlankJustificationProp", StringComparison.Ordinal));
        messages.ShouldContain(message => message.Contains("MissingJustificationProp", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "~P:TestDomain.GlobalSuppressedProjection.TargetedProp")]
    [InlineData("SuppressMessage", "P:TestDomain.GlobalSuppressedProjection.TargetedProp")]
    [InlineData("SuppressMessage", "TestDomain.GlobalSuppressedProjection.TargetedProp")]
    [InlineData("UnconditionalSuppressMessage", "~P:TestDomain.GlobalSuppressedProjection.TargetedProp")]
    public void Parse_GlobalSuppressionsMemberScope_SuppressesOnlyTargetedProperty(
        string attributeName,
        string target)
    {
        const string domainSource = """
            using System.Collections.Generic;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class GlobalSuppressedProjection
            {
                public Dictionary<string, string> TargetedProp { get; set; } = new();
                public object SiblingProp { get; set; } = new();
            }

            [Projection]
            public partial class OtherProjection
            {
                public object OtherProp { get; set; } = new();
            }
            """;
        string globalSuppressions = $$"""
            using System.Diagnostics.CodeAnalysis;

            [assembly: {{attributeName}}(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "GlobalSuppressions member target.",
                Scope = "member",
                Target = "{{target}}")]
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(domainSource)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(
                globalSuppressions,
                path: "GlobalSuppressions.cs",
                cancellationToken: TestContext.Current.CancellationToken));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(2);
        string[] messages = diagnostics
            .Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();
        messages.ShouldContain(message => message.Contains("SiblingProp", StringComparison.Ordinal));
        messages.ShouldContain(message => message.Contains("OtherProp", StringComparison.Ordinal));
        messages.ShouldNotContain(message => message.Contains("TargetedProp", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("~T:TestDomain.SuppressedTypeProjection")]
    [InlineData("T:TestDomain.SuppressedTypeProjection")]
    [InlineData("TestDomain.SuppressedTypeProjection")]
    public void Parse_GlobalSuppressionsTypeScope_SuppressesOnlyMatchingType(string target)
    {
        const string domainSource = """
            using System.Collections.Generic;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class SuppressedTypeProjection
            {
                public Dictionary<string, string> SuppressedProp { get; set; } = new();
            }

            [Projection]
            public partial class UnsuppressedTypeProjection
            {
                public object UnsuppressedProp { get; set; } = new();
            }
            """;
        string globalSuppressions = $$"""
            using System.Diagnostics.CodeAnalysis;

            [assembly: SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "GlobalSuppressions type target.",
                Scope = "type",
                Target = "{{target}}")]
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(domainSource)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(
                globalSuppressions,
                path: "GlobalSuppressions.cs",
                cancellationToken: TestContext.Current.CancellationToken));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        string message = diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        message.ShouldContain("'UnsuppressedProp'");
        message.ShouldNotContain("'SuppressedProp'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_GlobalSuppressionsTypeScopeOnOuterType_SuppressesNestedProjection()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [assembly: SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "Outer type suppression in GlobalSuppressions.",
                Scope = "type",
                Target = "~T:TestDomain.OuterContainer")]

            namespace TestDomain;

            public partial class OuterContainer
            {
                [Projection]
                public partial class InnerProjection
                {
                    public Dictionary<string, string> InnerUnsupported { get; set; } = new();
                }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("~N:TestDomain.Exact")]
    [InlineData("N:TestDomain.Exact")]
    [InlineData("TestDomain.Exact")]
    public void Parse_GlobalSuppressionsNamespaceScope_SuppressesOnlyExactNamespace(string target)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [assembly: SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002",
                Justification = "Exact namespace suppression.",
                Scope = "namespace",
                Target = "{{target}}")]

            namespace TestDomain.Exact
            {
                [Projection]
                public partial class ExactNamespaceProjection
                {
                    public Dictionary<string, string> ExactNsProp { get; set; } = new();
                }
            }

            namespace TestDomain.Exact.Child
            {
                [Projection]
                public partial class ChildNamespaceProjection
                {
                    public object ChildNsProp { get; set; } = new();
                }
            }

            namespace TestDomain.Other
            {
                [Projection]
                public partial class OtherNamespaceProjection
                {
                    public object OtherNsProp { get; set; } = new();
                }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(2);
        string[] messages = diagnostics
            .Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();
        messages.ShouldContain(message => message.Contains("ChildNsProp", StringComparison.Ordinal));
        messages.ShouldContain(message => message.Contains("OtherNsProp", StringComparison.Ordinal));
        messages.ShouldNotContain(message => message.Contains("ExactNsProp", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_GlobalSuppressionsNamespaceAndDescendantsScope_SuppressesExactAndChildOnly()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [assembly: SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002",
                Justification = "Namespace tree suppression.",
                Scope = "namespaceanddescendants",
                Target = "~N:TestDomain.Tree")]

            namespace TestDomain.Tree
            {
                [Projection]
                public partial class RootTreeProjection
                {
                    public Dictionary<string, string> RootProp { get; set; } = new();
                }
            }

            namespace TestDomain.Tree.Sub.Deep
            {
                [Projection]
                public partial class DeepTreeProjection
                {
                    public Dictionary<string, string> DeepProp { get; set; } = new();
                }
            }

            namespace TestDomain.TreeOther
            {
                [Projection]
                public partial class PrefixSiblingProjection
                {
                    public object PrefixSiblingProp { get; set; } = new();
                }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        string message = diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        message.ShouldContain("PrefixSiblingProp");
        message.ShouldNotContain("RootProp");
        message.ShouldNotContain("DeepProp");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Assembly module scope.\", Scope = \"module\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Assembly default scope.\")]")]
    [InlineData("[module: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Module default scope.\")]")]
    [InlineData("[module: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Module explicit scope.\", Scope = \"module\")]")]
    public void Parse_AssemblyAndModuleWholeScopeSuppressMessage_SuppressesAllProperties(string attributeDeclaration)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            {{attributeDeclaration}}

            namespace TestDomain;

            [Projection]
            public partial class ModuleSuppressedProjection
            {
                public Dictionary<string, string> ProjectionUnsupported { get; set; } = new();
            }

            [Command]
            public sealed class ModuleSuppressedCommand
            {
                public string MessageId { get; set; } = string.Empty;
                public object CommandUnsupported { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("[assembly: SuppressMessage(\"WrongCategory\", \"HFC1002\", Justification = \"Wrong category.\", Scope = \"module\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Scope = \"module\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"   \", Scope = \"module\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Unknown scope.\", Scope = \"unknown\", Target = \"~P:TestDomain.FailClosedProjection.UnsupportedProp\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Missing target for member scope.\", Scope = \"member\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Missing scope for target.\", Target = \"~P:TestDomain.FailClosedProjection.UnsupportedProp\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Mismatched member target.\", Scope = \"member\", Target = \"~P:TestDomain.OtherType.OtherProp\")]")]
    [InlineData("[assembly: SuppressMessage(\"HexalithFrontComposer\", \"HFC1002\", Justification = \"Wrong doc-id prefix for member scope.\", Scope = \"member\", Target = \"~T:TestDomain.FailClosedProjection\")]")]
    public void Parse_InvalidOrMismatchedAssemblySuppressMessage_FailsClosedAndReportsHFC1002(string attributeDeclaration)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            {{attributeDeclaration}}

            namespace TestDomain;

            [Projection]
            public partial class FailClosedProjection
            {
                public Dictionary<string, string> UnsupportedProp { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("UnsupportedProp");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage")]
    [InlineData("UnconditionalSuppressMessage")]
    public void Parse_PropertySuppressMessageWithBareCheckId_SuppressesHFC1002(string attributeName)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class BareCheckIdHfc1002FixtureProjection
            {
                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "HFC1002",
                    Justification = "Intentional unsupported fixture with bare checkId.")]
                public Dictionary<string, string> SuppressedFixture { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "HFC1002")]
    [InlineData("SuppressMessage", "hfc1002")]
    [InlineData("SuppressMessage", "  HFC1002  ")]
    [InlineData("SuppressMessage", "HFC1002:UnsupportedFieldType")]
    [InlineData("SuppressMessage", "HFC1002: Unsupported type")]
    [InlineData("SuppressMessage", "HFC1002 - unsupported type")]
    [InlineData("SuppressMessage", "hfc1002 - unsupported type")]
    [InlineData("SuppressMessage", "HFC1002\tunsupported type")]
    [InlineData("SuppressMessage", "HFC1002-unsupported type")]
    [InlineData("SuppressMessage", "  HFC1002 - unsupported type  ")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002:UnsupportedFieldType")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002 - unsupported type")]
    [InlineData("UnconditionalSuppressMessage", "hfc1002 - unsupported type")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002-unsupported type")]
    public void Parse_PropertySuppressMessageWithSupportedCheckIdFormats_SuppressesHFC1002(
        string attributeName,
        string checkId)
    {
        ArgumentNullException.ThrowIfNull(checkId);
        string escapedCheckId = checkId.Replace("\t", "\\t", StringComparison.Ordinal);
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class SupportedCheckIdFormatProjection
            {
                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "{{escapedCheckId}}",
                    Justification = "Intentional unsupported projection fixture.")]
                public Dictionary<string, string> SuppressedProjectionProp { get; set; } = new();
            }

            [Command]
            public sealed class SupportedCheckIdFormatCommand
            {
                public string MessageId { get; set; } = string.Empty;

                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "{{escapedCheckId}}",
                    Justification = "Intentional unsupported command fixture.")]
                public Dictionary<string, string> SuppressedCommandProp { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "HFC10020")]
    [InlineData("SuppressMessage", "HFC1002A")]
    [InlineData("SuppressMessage", "HFC1002_Extra")]
    [InlineData("SuppressMessage", "HFC10020:Foo")]
    [InlineData("SuppressMessage", "HFC10020 - unsupported type")]
    [InlineData("SuppressMessage", "Prefix HFC1002")]
    [InlineData("SuppressMessage", "X-HFC1002")]
    [InlineData("SuppressMessage", "HFC1002.Extra")]
    [InlineData("SuppressMessage", "")]
    [InlineData("SuppressMessage", "   ")]
    [InlineData("UnconditionalSuppressMessage", "HFC10020")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002A")]
    [InlineData("UnconditionalSuppressMessage", "HFC1002_Extra")]
    [InlineData("UnconditionalSuppressMessage", "HFC10020 - unsupported type")]
    [InlineData("UnconditionalSuppressMessage", "Prefix HFC1002")]
    public void Parse_PropertySuppressMessageWithInvalidCheckIdFormats_StillReportsHFC1002(
        string attributeName,
        string checkId)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class InvalidCheckIdFormatProjection
            {
                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "{{checkId}}",
                    Justification = "Invalid checkId must not suppress HFC1002.")]
                public Dictionary<string, string> UnsuppressedProp { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("UnsuppressedProp");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_GlobalSuppressionsWithDashSeparatedCheckId_SuppressesOnlyTargetedProperty()
    {
        const string domainSource = """
            using System.Collections.Generic;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class DashSeparatedGlobalSuppressedProjection
            {
                public Dictionary<string, string> TargetedProp { get; set; } = new();
                public object SiblingProp { get; set; } = new();
            }
            """;
        const string globalSuppressions = """
            using System.Diagnostics.CodeAnalysis;

            [assembly: SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002 - unsupported type",
                Justification = "Dash-separated checkId in GlobalSuppressions.",
                Scope = "member",
                Target = "~P:TestDomain.DashSeparatedGlobalSuppressedProjection.TargetedProp")]
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(domainSource)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(
                globalSuppressions,
                path: "GlobalSuppressions.cs",
                cancellationToken: TestContext.Current.CancellationToken));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        string message = diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        message.ShouldContain("SiblingProp");
        message.ShouldNotContain("TargetedProp");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "\"Anything\"")]
    [InlineData("SuppressMessage", "\"\"")]
    [InlineData("SuppressMessage", "\"   \"")]
    [InlineData("SuppressMessage", "\"hexalithfrontcomposer\"")]
    [InlineData("SuppressMessage", "null!")]
    [InlineData("UnconditionalSuppressMessage", "\"Anything\"")]
    [InlineData("UnconditionalSuppressMessage", "\"\"")]
    [InlineData("UnconditionalSuppressMessage", "\"   \"")]
    [InlineData("UnconditionalSuppressMessage", "\"hexalithfrontcomposer\"")]
    [InlineData("UnconditionalSuppressMessage", "null!")]
    public void Parse_PropertySuppressMessageWithInvalidCategory_StillReportsHFC1002(
        string attributeName,
        string categoryLiteral)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class InvalidCategoryHfc1002FixtureProjection
            {
                [{{attributeName}}(
                    {{categoryLiteral}},
                    "HFC1002:Unsupported field type",
                    Justification = "Category does not match HexalithFrontComposer.")]
                public Dictionary<string, string> InvalidCategoryProperty { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("InvalidCategoryProperty");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage")]
    [InlineData("UnconditionalSuppressMessage")]
    public void Parse_PropertySuppressMessageWithoutJustification_StillReportsHFC1002(string attributeName)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class MissingJustificationHfc1002FixtureProjection
            {
                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "HFC1002:Unsupported field type")]
                public Dictionary<string, string> MissingJustificationProperty { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("MissingJustificationProperty");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "\"\"")]
    [InlineData("SuppressMessage", "\"   \"")]
    [InlineData("SuppressMessage", "\"\\t\\r\\n\"")]
    [InlineData("SuppressMessage", "null")]
    [InlineData("UnconditionalSuppressMessage", "\"\"")]
    [InlineData("UnconditionalSuppressMessage", "\"   \"")]
    [InlineData("UnconditionalSuppressMessage", "\"\\t\\r\\n\"")]
    [InlineData("UnconditionalSuppressMessage", "null")]
    public void Parse_PropertySuppressMessageWithBlankOrNullJustification_StillReportsHFC1002(
        string attributeName,
        string justificationLiteral)
    {
        string source = $$"""
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class BlankJustificationHfc1002FixtureProjection
            {
                [{{attributeName}}(
                    "HexalithFrontComposer",
                    "HFC1002:Unsupported field type",
                    Justification = {{justificationLiteral}})]
                public Dictionary<string, string> BlankJustificationProperty { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .ShouldContain("BlankJustificationProperty");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_CommandPropertySuppressMessage_EnforcesCategoryAndJustificationForHFC1002()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Command]
            public sealed class SuppressedUnsupportedCommand
            {
                public string MessageId { get; set; } = string.Empty;

                [SuppressMessage(
                    "HexalithFrontComposer",
                    "HFC1002:Unsupported field type",
                    Justification = "Intentional unsupported command fixture.")]
                public Dictionary<string, string> ValidSuppressed { get; set; } = new();

                [SuppressMessage(
                    "Anything",
                    "HFC1002",
                    Justification = "Wrong category must not suppress HFC1002.")]
                public Dictionary<string, string> WrongCategory { get; set; } = new();

                [SuppressMessage(
                    "HexalithFrontComposer",
                    "HFC1002",
                    Justification = "   ")]
                public Dictionary<string, string> BlankJustification { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(2);
        string[] messages = diagnostics
            .Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();
        messages.ShouldContain(message => message.Contains("WrongCategory", StringComparison.Ordinal));
        messages.ShouldContain(message => message.Contains("BlankJustification", StringComparison.Ordinal));
        messages.ShouldNotContain(message => message.Contains("ValidSuppressed", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_NonPartialProjection_EmitsHFC1003() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.NonPartialProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1003");

        DomainModel model = CompilationHelper.ParseProjection(compilation, "TestDomain.NonPartialProjection")
            .Model.ShouldNotBeNull();
        model.Properties.Select(static property => property.Name).ShouldBe(["Name", "Count"]);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_StructProjection_EmitsHFC1004() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.StructProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RecordStructProjection_EmitsHFC1004() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.RecordStructProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_GenericProjection_EmitsHFC1004() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.GenericProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_AbstractProjection_EmitsHFC1004() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.AbstractProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_NestedInNonPartialProjection_EmitsHFC1004() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.NestedInNonPartialProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_NullBoundedContext_EmitsHFC1005() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.NullBoundedContextProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1005");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidProjectionRole_EmitsHFC1024() {
        // Story 4-1 D15 / AC7 — an unsafe cast of an out-of-range value to ProjectionRole
        // now emits HFC1024 (Unknown ProjectionRole value) — split from the old HFC1005
        // trash-can code per H6. Renderer falls back to Default rendering.
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.InvalidProjectionRoleProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1024");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidBadgeSlot_EmitsHFC1005() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.InvalidBadgeSlotProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1005");
    }

    [Fact]
    public void Parse_NullableContextDisabled_TreatsReferenceTypesAsNullable() {
        ParseResult result = CompilationHelper.ParseProjection(
            TestSources.NullableContextDisabledProjection,
            "TestDomain.NullableContextDisabledProjection",
            enableNullable: false);

        PropertyModel nameProperty = result.Model!.Properties.AsImmutableArray().Single(p => p.Name == "Name");
        nameProperty.IsNullable.ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_UnsupportedFieldProjection_ProducesPartialIR() {
        ParseResult result = CompilationHelper.ParseProjection(TestSources.UnsupportedFieldProjection, "TestDomain.UnsupportedFieldProjection");

        _ = result.Model.ShouldNotBeNull();
        result.Model.Properties.AsImmutableArray().Any(p => p.IsUnsupported).ShouldBeTrue();
        result.Diagnostics.AsImmutableArray().Any(d => d.Id == "HFC1002").ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_UnsupportedFieldType_DiagnosticsHaveSourceLocation() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.UnsupportedFieldProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic diagnostic = result.Diagnostics.First(d => d.Id == "HFC1002");
        diagnostic.Location.ShouldNotBe(Location.None);
        diagnostic.Location.GetLineSpan().Path.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_NonIntEnumProjection_EmitsHFC1002() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(TestSources.NonIntEnumProjection);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        result.Diagnostics.ShouldContain(d => d.Id == "HFC1002");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_CompoundUnsupportedTypes_EmitsHFC1002PerField() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = @"
using System;
using System.Collections.Generic;
using Hexalith.FrontComposer.Contracts.Attributes;

namespace TestDomain;

[BoundedContext(""Test"")]
[Projection]
public partial class CompoundTypeProjection
{
    public byte[] ByteArray { get; set; } = Array.Empty<byte>();
    public (int X, int Y) TupleField { get; set; }
    public Dictionary<string, int> DictField { get; set; } = new();
    public object ObjectField { get; set; } = new();
}";
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        FrontComposerGenerator generator = new();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGenerators(compilation, ct);
        GeneratorDriverRunResult result = driver.GetRunResult();

        Diagnostic[] hfc1002 = result.Diagnostics.Where(d => d.Id == "HFC1002").ToArray();
        hfc1002.Length.ShouldBe(4, "Expected one HFC1002 per unsupported field (byte[], tuple, Dictionary, object)");
    }

    [Fact]
    public void Parse_NestedGenericArray_PreservesSourceReadyTypeSyntax() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TypeFixtures;

            public sealed class Outer<T>
            {
                public sealed class Inner<TValue> { }
            }

            [Projection]
            public sealed class TypeSyntaxProjection
            {
                public Outer<int>.Inner<string>[,][] Values { get; set; } = [];
            }
            """;

        PropertyModel property = CompilationHelper
            .ParseProjection(source, "TypeFixtures.TypeSyntaxProjection")
            .Model.ShouldNotBeNull()
            .Properties.Single();

        property.SourceTypeName.ShouldBe(
            "global::TypeFixtures.Outer<global::System.Int32>.Inner<global::System.String>[,][]");
        property.RequiredExternAliases.Count.ShouldBe(0);
        property.SupportsStaticAssignment.ShouldBeTrue();
    }

    [Fact]
    public void Parse_UnsafeAndErrorObsoleteProperties_ClassifiesStaticReferenceSafety() {
        const string source = """
            using System;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TypeFixtures;

            [Projection]
            public unsafe sealed class StaticSafetyProjection
            {
                public Span<int> RefLike { get => default; set { } }
                public int* Pointer { get; set; }
                public delegate*<int, int> FunctionPointer { get; set; }
                public int*[] PointerArray { get; set; } = [];
                public delegate*<int, int>[] FunctionPointerArray { get; set; } = [];

                [Obsolete("removed", true)]
                public int ErrorObsolete { get; set; }

                [Obsolete("warning only")]
                public int WarningObsolete { get; set; }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source, allowUnsafe: true);

        ParseResult result = CompilationHelper.ParseProjection(compilation, "TypeFixtures.StaticSafetyProjection");
        DomainModel model = result.Model.ShouldNotBeNull();

        foreach (string propertyName in new[] {
            "RefLike",
            "Pointer",
            "FunctionPointer",
            "PointerArray",
            "FunctionPointerArray",
            "ErrorObsolete",
        }) {
            model.Properties.Single(property => property.Name == propertyName)
                .SupportsStaticAssignment.ShouldBeFalse(propertyName);
        }

        model.Properties.Single(property => property.Name == "WarningObsolete")
            .SupportsStaticAssignment.ShouldBeTrue();
        model.Properties.Single(property => property.Name == "PointerArray")
            .SourceTypeName.ShouldBe("global::System.Int32*[]");
        model.Properties.Single(property => property.Name == "FunctionPointer")
            .SourceTypeName.ShouldContain("delegate*");
    }

    [Fact]
    public void Parse_AliasOnlyProperty_PreservesAliasQualifiedSyntaxAndProvenance() {
        const string aliasSource = "namespace AliasLibrary; public sealed class Token { }";
        CSharpCompilation aliasCompilation = CompilationHelper.CreateCompilation(aliasSource, assemblyName: "AliasLibrary");
        using MemoryStream stream = new();
        aliasCompilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken).Success.ShouldBeTrue();
        MetadataReference aliasReference = MetadataReference.CreateFromImage(
            stream.ToArray(),
            properties: MetadataReferenceProperties.Assembly.WithAliases(
                System.Collections.Immutable.ImmutableArray.Create("OnlyAlias")));
        const string source = """
            extern alias OnlyAlias;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace AliasFixtures;

            [Projection]
            public sealed class AliasProjection
            {
                public OnlyAlias::AliasLibrary.Token Value { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(
            source,
            additionalReferences: [aliasReference]);

        PropertyModel property = CompilationHelper.ParseProjection(compilation, "AliasFixtures.AliasProjection")
            .Model.ShouldNotBeNull()
            .Properties.Single();

        property.SourceTypeName.ShouldBe("OnlyAlias::AliasLibrary.Token");
        property.RequiredExternAliases.ToArray().ShouldBe(["OnlyAlias"]);
    }

    [Fact]
    public void Parse_NullableReferences_PreserveOnlyNestedSourceAnnotations() {
        const string source = """
            using System.Collections.Generic;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TypeFixtures;

            [Projection]
            public sealed class NullableSyntaxProjection
            {
                public List<string?> Values { get; set; } = [];
                public string?[]? Names { get; set; }
                public string?[,][]? Matrix { get; set; }
                public string?[]?[]? Jagged { get; set; }
                public string?[]?[,]? MixedRanks { get; set; }
                public string? Note { get; set; }
                public List<string?[]?> Nested { get; set; } = [];
            }
            """;

        DomainModel model = CompilationHelper.ParseProjection(source, "TypeFixtures.NullableSyntaxProjection")
            .Model.ShouldNotBeNull();

        model.Properties.Single(property => property.Name == "Values").SourceTypeName
            .ShouldBe("global::System.Collections.Generic.List<global::System.String?>");
        model.Properties.Single(property => property.Name == "Names").SourceTypeName
            .ShouldBe("global::System.String?[]");
        model.Properties.Single(property => property.Name == "Matrix").SourceTypeName
            .ShouldBe("global::System.String?[,][]");
        model.Properties.Single(property => property.Name == "Jagged").SourceTypeName
            .ShouldBe("global::System.String?[]?[]");
        model.Properties.Single(property => property.Name == "MixedRanks").SourceTypeName
            .ShouldBe("global::System.String?[]?[,]");
        model.Properties.Single(property => property.Name == "Note").SourceTypeName
            .ShouldBe("global::System.String");
        model.Properties.Single(property => property.Name == "Nested").SourceTypeName
            .ShouldBe("global::System.Collections.Generic.List<global::System.String?[]?>");
    }

    [Fact]
    public void Parse_BlockingMemberAttributes_ClassifyOnlyCompilerUnreferenceableMembersAsUnsafe() {
        const string source = """
            using System;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TypeFixtures;

            [Projection]
            public sealed class BlockingAttributeProjection
            {
                [Obsolete("warning only")]
                public int WarningObsolete { get; set; }

                public int SetterErrorObsolete { get; [Obsolete("removed", true)] set; }

                [Experimental("EXP001")]
                public int ExperimentalProperty { get; set; }

                public int ExperimentalSetter { get; [Experimental("EXP002")] set; }
            }
            """;

        DomainModel model = CompilationHelper.ParseProjection(source, "TypeFixtures.BlockingAttributeProjection")
            .Model.ShouldNotBeNull();

        model.Properties.Single(property => property.Name == "WarningObsolete")
            .SupportsStaticAssignment.ShouldBeTrue();
        foreach (string propertyName in (string[])["SetterErrorObsolete", "ExperimentalProperty", "ExperimentalSetter"]) {
            model.Properties.Single(property => property.Name == propertyName)
                .SupportsStaticAssignment.ShouldBeFalse(propertyName);
        }
    }

    [Fact]
    public void Parse_MetadataOnlyUnnameableMembers_ClassifyStaticAssignmentAsUnsafe() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            using MetadataFixtures;

            namespace TypeFixtures;

            [Command]
            public sealed class MetadataCommand : MetadataCommandBase
            {
                public string Payload { get; set; } = string.Empty;
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(
            source,
            additionalReferences: [MetadataAssignmentFixture.CreateReference()]);

        CommandModel model = CompilationHelper.ParseCommand(compilation, "TypeFixtures.MetadataCommand")
            .Model.ShouldNotBeNull();

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        INamedTypeSymbol baseType = compilation.GetTypeByMetadataName("MetadataFixtures.MetadataCommandBase")
            .ShouldNotBeNull();
        ITypeSymbol PropertyType(string name) => baseType.GetMembers(name).OfType<IPropertySymbol>().Single().Type;
        ((IArrayTypeSymbol)PropertyType(MetadataAssignmentFixture.NonSzArrayPropertyName)).IsSZArray.ShouldBeFalse();
        compilation.IsSymbolAccessibleWithin(PropertyType(MetadataAssignmentFixture.InaccessibleTypePropertyName), compilation.Assembly)
            .ShouldBeFalse();
        PropertyType(MetadataAssignmentFixture.MissingTypePropertyName).TypeKind.ShouldBe(TypeKind.Error);

        foreach (string propertyName in (string[])[
            MetadataAssignmentFixture.InvalidPropertyName,
            MetadataAssignmentFixture.InvalidTypePropertyName,
            MetadataAssignmentFixture.InvalidNamespacePropertyName,
            MetadataAssignmentFixture.NonSzArrayPropertyName,
            MetadataAssignmentFixture.InaccessibleTypePropertyName,
            MetadataAssignmentFixture.MissingTypePropertyName,
            MetadataAssignmentFixture.InaccessibleArrayPropertyName,
        ]) {
            model.DerivableProperties.Single(property => property.Name == propertyName)
                .SupportsStaticAssignment.ShouldBeFalse(propertyName);
        }

        model.DerivableProperties.Single(property => property.Name == MetadataAssignmentFixture.AccessiblePropertyName)
            .SupportsStaticAssignment.ShouldBeTrue();
    }

    private static async Task VerifyProjectionAsync(string source, string metadataName) {
        ParseResult result = CompilationHelper.ParseProjection(source, metadataName);
        result.Diagnostics.Count.ShouldBe(0);
        _ = result.Model.ShouldNotBeNull();

        _ = await Verifier.Verify(result.Model)
            .UseDirectory("../Snapshots");
    }
}
