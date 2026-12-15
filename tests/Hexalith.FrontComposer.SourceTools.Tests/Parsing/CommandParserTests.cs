using System.Collections.Immutable;
using System.Globalization;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Tests.Parsing.TestFixtures;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Parsing;

public class CommandParserTests {
    private static readonly string[] ExpectedKitchenSinkDerivableProperties = [
        "MessageId",
        "CommandId",
        "CorrelationId",
        "TenantId",
        "UserId",
        "Timestamp",
        "CreatedAt",
        "ModifiedAt",
        "RequestIp",
    ];
    private static readonly string[] ExpectedMessageIdProperty = ["MessageId"];
    private static readonly string[] ExpectedNameProperty = ["Name"];
    private static readonly string[] ExpectedPayloadProperty = ["Payload"];
    private static readonly string[] ExpectedPlaceOrderDerivableProperties = ["MessageId", "TenantId"];
    private static readonly string[] ExpectedPlaceOrderProperties = ["CustomerName", "Quantity", "TotalAmount", "Expedited", "OrderedAt"];

    [Fact]
    public void Parse_ExplicitSameSourceUpdate_ProducesPureTargetDescriptor() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;
            [Projection]
            public sealed class CounterProjection { }
            [Command]
            [CommandTarget(typeof(CounterProjection), CommandTargetResolutionMode.SameAsSource, CommandTargetChangeKind.Update, ViewKey = " TestDomain:TestDomain.CounterProjection ")]
            public sealed class IncrementCommand
            {
                public string MessageId { get; set; } = string.Empty;
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain.IncrementCommand");

        CommandTargetModel target = result.Model.ShouldNotBeNull().CommandTarget.ShouldNotBeNull();
        target.ProjectionFullyQualifiedName.ShouldBe("global::TestDomain.CounterProjection");
        target.ProjectionViewKey.ShouldBe("TestDomain:TestDomain.CounterProjection");
        target.ResolutionMode.ShouldBe(CommandTargetResolutionMode.SameAsSource);
        target.ChangeKind.ShouldBe(CommandTargetChangeKind.Update);
        target.ViewKey.ShouldBe("TestDomain:TestDomain.CounterProjection");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_FixedViewKeyDifferentFromProjectionCanonicalView_ClearsDescriptorAndEmitsHFC1005() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;
            [Projection]
            public sealed class CounterProjection { }
            [Command]
            [CommandTarget(typeof(CounterProjection), CommandTargetResolutionMode.SameAsSource, CommandTargetChangeKind.Update, ViewKey = "counter-counts")]
            public sealed class IncrementCommand { }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain.IncrementCommand");

        result.Model.ShouldNotBeNull().CommandTarget.ShouldBeNull();
        result.Diagnostics.Count(diagnostic => diagnostic.Id == "HFC1005").ShouldBe(1);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_CommandTargetTypeWithoutProjection_ClearsDescriptorAndEmitsHFC1005() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;
            public sealed class PlainReadModel { }
            [Command]
            [CommandTarget(typeof(PlainReadModel), CommandTargetResolutionMode.Provider, CommandTargetChangeKind.Create)]
            public sealed class CreateCommand
            {
                public string MessageId { get; set; } = string.Empty;
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain.CreateCommand");

        result.Model.ShouldNotBeNull().CommandTarget.ShouldBeNull();
        result.Diagnostics.ShouldContain(d => d.Id == "HFC1005");
    }

    [Theory]
    [InlineData(CommandTargetChangeKind.Create)]
    [InlineData(CommandTargetChangeKind.StatusMove)]
    [InlineData(CommandTargetChangeKind.Delete)]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_SameAsSourceWithNonUpdateChange_ClearsDescriptorAndEmitsHFC1005(
        CommandTargetChangeKind changeKind) {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;
            [Projection]
            public sealed class CounterProjection { }
            [Command]
            [CommandTarget(typeof(CounterProjection), CommandTargetResolutionMode.SameAsSource, CommandTargetChangeKind.{{changeKind}})]
            public sealed class InvalidSameSourceCommand
            {
                public string MessageId { get; set; } = string.Empty;
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(
            source,
            "TestDomain.InvalidSameSourceCommand");

        result.Model.ShouldNotBeNull().CommandTarget.ShouldBeNull();
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1005");
    }

    [Theory]
    [InlineData("(CommandTargetResolutionMode)99", "CommandTargetChangeKind.Update")]
    [InlineData("CommandTargetResolutionMode.Provider", "(CommandTargetChangeKind)99")]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_CommandTargetWithUnknownEnumValue_ClearsDescriptorAndEmitsOneHFC1005(
        string resolutionMode,
        string changeKind) {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;
            [Projection]
            public sealed class CounterProjection { }
            [Command]
            [CommandTarget(typeof(CounterProjection), {{resolutionMode}}, {{changeKind}})]
            public sealed class InvalidEnumCommand
            {
                public string MessageId { get; set; } = string.Empty;
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(
            source,
            "TestDomain.InvalidEnumCommand");

        result.Model.ShouldNotBeNull().CommandTarget.ShouldBeNull();
        result.Diagnostics.Count(diagnostic => diagnostic.Id == "HFC1005").ShouldBe(1);
    }

    [Fact]
    public void Parse_SingleStringFieldCommand_SeparatesMessageIdFromName() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.SingleStringFieldCommand, "TestDomain.SetNameCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.TypeName.ShouldBe("SetNameCommand");
        result.Model.Namespace.ShouldBe("TestDomain");
        result.Model.Properties.Count.ShouldBe(2);
        result.Model.DerivableProperties.Select(p => p.Name).ShouldBe(ExpectedMessageIdProperty);
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldBe(ExpectedNameProperty);
    }

    [Fact]
    public void Parse_MultiFieldCommand_ClassifiesDerivableAndNonDerivable() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.MultiFieldCommand, "TestDomain.PlaceOrderCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.BoundedContext.ShouldBe("Orders");
        result.Model.DerivableProperties.Select(p => p.Name).ShouldBe(ExpectedPlaceOrderDerivableProperties, ignoreOrder: true);
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldBe(ExpectedPlaceOrderProperties, ignoreOrder: true);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RecordPositionalCommand_InitOnlyTargetsReportHfc1016AndSuppressModel() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.RecordPositionalCommand, "TestDomain.IncrementCounterCommand");

        result.Model.ShouldBeNull();
        result.Diagnostics.Count(diagnostic => diagnostic.Id == "HFC1016").ShouldBe(2);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RecordPropertyCommand_InitOnlyTargetsReportHfc1016AndSuppressModel() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.RecordPropertyCommand, "TestDomain.DecrementCounterCommand");

        result.Model.ShouldBeNull();
        result.Diagnostics.Count(diagnostic => diagnostic.Id == "HFC1016").ShouldBe(2);
    }

    [Fact]
    public void Parse_EmptyCommand_ProducesModelWithSingleDerivableProperty() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.EmptyCommand, "TestDomain.EmptyCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.NonDerivableProperties.Count.ShouldBe(0);
        result.Model.DerivableProperties.Count.ShouldBe(1);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_MissingMessageId_EmitsHFC1006() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.MissingMessageIdCommand, "TestDomain.NoMessageIdCommand");

        result.Diagnostics.Select(d => d.Id).ShouldContain("HFC1006");
    }

    [Fact]
    public void Parse_DerivedFromAttribute_ClassifiesPropertyAsDerivable() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.DerivedFromAttributeCommand, "TestDomain.AnnotatedDerivedCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.DerivableProperties.Select(p => p.Name).ShouldContain("RequestIp");
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldContain("UserName");
    }

    [Theory]
    [InlineData("MessageId")]
    [InlineData("CommandId")]
    [InlineData("CorrelationId")]
    [InlineData("TenantId")]
    [InlineData("UserId")]
    [InlineData("Timestamp")]
    [InlineData("CreatedAt")]
    [InlineData("ModifiedAt")]
    public void Parse_WellKnownDerivableProperty_IsClassifiedAsDerivable(string propertyName) {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.WellKnownDerivableCommand, "TestDomain.KitchenSinkCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.DerivableProperties.Select(p => p.Name).ShouldContain(propertyName);
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldNotContain(propertyName);
    }

    [Fact]
    public void Parse_WellKnownDerivableCommand_PayloadIsNotDerivable() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.WellKnownDerivableCommand, "TestDomain.KitchenSinkCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldContain("Payload");
    }

    [Fact]
    public void Parse_WellKnownAndDerivedFromProperties_AreExcludedFromNonDerivableProperties() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.WellKnownAndAttributedDerivableCommand, "TestDomain.KitchenSinkWithDerivedFromCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.DerivableProperties.Select(p => p.Name).ShouldBe(
            ExpectedKitchenSinkDerivableProperties,
            ignoreOrder: true);
        result.Model.NonDerivableProperties.Select(p => p.Name).ShouldBe(ExpectedPayloadProperty);
        result.Model.Density.ShouldBe(CommandDensity.Inline);
    }

    [Fact]
    public void Parse_BaseRecordWithMessageId_InheritsFromBase() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.BaseRecordWithMessageId, "TestDomain.ChildCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.Properties.Select(p => p.Name).ShouldContain("MessageId");
        result.Diagnostics.Select(d => d.Id).ShouldNotContain("HFC1006");
    }

    [Fact]
    public void Parse_BaseClassWithMessageId_InheritsFromBase() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.BaseClassWithMessageId, "TestDomain.ChildClassCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.Properties.Select(p => p.Name).ShouldContain("MessageId");
        result.Diagnostics.Select(d => d.Id).ShouldNotContain("HFC1006");
    }

    [Fact]
    public void Parse_DisplayAttribute_CapturesDisplayName() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.DisplayAttributeCommand, "TestDomain.DisplayLabeledCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.DisplayName.ShouldBe("Place Order");
        PropertyModel customerName = result.Model.Properties.Single(p => p.Name == "CustomerName");
        customerName.DisplayName.ShouldBe("Customer Name");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_UnsupportedFieldType_EmitsHFC1002() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.UnsupportedFieldCommand, "TestDomain.UnsupportedCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Diagnostics.Select(d => d.Id).ShouldContain("HFC1002");
        PropertyModel raw = result.Model.Properties.Single(p => p.Name == "Raw");
        raw.IsUnsupported.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Other.RequiresPolicyAttribute", false)]
    [InlineData("Hexalith.FrontComposer.Contracts.Attributes.RequiresPolicyAttribute", true)]
    public void GeneratorRequiresPolicyAliasToResolveToFrontComposerContracts(string policyAttribute, bool isSupported)
    {
        string source = $$"""
            using Command = Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute;
            using BoundedContext = Hexalith.FrontComposer.Contracts.Attributes.BoundedContextAttribute;
            using RequiresPolicy = {{policyAttribute}};
            namespace Other {
                public sealed class RequiresPolicyAttribute : System.Attribute {
                    public RequiresPolicyAttribute(string policy) { }
                }
            }
            namespace Consumer {
                [Command]
                [BoundedContext("Orders")]
                [RequiresPolicy("Orders.Approve")]
                public sealed class ApproveCommand {
                    public string MessageId { get; set; } = "";
                }
            }
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        compilation.GetDiagnostics(cancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString()).ShouldBeEmpty();
        GeneratorDriverRunResult result = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(compilation, cancellationToken).GetRunResult();

        if (isSupported) {
            result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "HFC1056");
            result.GeneratedTrees.ShouldContain(tree => tree.GetText(cancellationToken).ToString().Contains("Orders.Approve", StringComparison.Ordinal));
        }
        else {
            Diagnostic failure = result.Diagnostics.Single(diagnostic => diagnostic.Id == "HFC1056");
            failure.Severity.ShouldBe(DiagnosticSeverity.Error);
            failure.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("from FrontComposer Contracts");
            failure.Location.GetLineSpan().StartLinePosition.Line
                .ShouldBe(source.Split('\n').ToList().FindIndex(line => line.Contains("[RequiresPolicy(", StringComparison.Ordinal)));
            result.GeneratedTrees.ShouldNotContain(tree => tree.GetText(cancellationToken).ToString().Contains("ApproveCommand", StringComparison.Ordinal));
        }
    }

    /// <summary>DW-877 — the generator rejects a decomposed policy name that ordinal lookup could never match.</summary>
    /// <param name="policyName">The declared policy name.</param>
    /// <param name="isSupported">Whether the name is in Unicode Normalization Form C.</param>
    /// <param name="expectedMessage">The escaped got/expected fragment for a rejected name.</param>
    [Theory]
    [InlineData("Caf\u00E9.Approve", true, "")]
    [InlineData("\uD55C.Approve", true, "")]
    [InlineData("\u212Aelvin.Approve", false, "Expected a policy name in Unicode Normalization Form C: 'Kelvin.Approve'. Got: '\\u212Aelvin.Approve'.")]
    [InlineData("\u1112\u1161\u11AB.Approve", false, "Expected a policy name in Unicode Normalization Form C: '\\uD55C.Approve'. Got: '\\u1112\\u1161\\u11AB.Approve'.")]
    public void GeneratorRequiresComposedPolicyNames(string policyName, bool isSupported, string expectedMessage)
    {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Consumer {
                [Command]
                [BoundedContext("Orders")]
                [RequiresPolicy("{{policyName}}")]
                public sealed class ApproveCommand {
                    public string MessageId { get; set; } = "";
                }
            }
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriverRunResult result = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(compilation, cancellationToken).GetRunResult();

        if (isSupported) {
            result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "HFC1056");
            result.GeneratedTrees.ShouldContain(tree => tree.GetText(cancellationToken).ToString().Contains("\"" + policyName + "\"", StringComparison.Ordinal));
        }
        else {
            Diagnostic failure = result.Diagnostics.Single(diagnostic => diagnostic.Id == "HFC1056");
            failure.Severity.ShouldBe(DiagnosticSeverity.Error);
            string message = failure.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
            message.ShouldContain(expectedMessage);
            message.ShouldContain("Fix: normalize the attribute value and the matching host policy registration.");
            failure.Location.GetLineSpan().StartLinePosition.Line
                .ShouldBe(source.Split('\n').ToList().FindIndex(line => line.Contains("[RequiresPolicy(", StringComparison.Ordinal)));
            result.GeneratedTrees.ShouldNotContain(tree => tree.GetText(cancellationToken).ToString().Contains("ApproveCommand", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void GeneratorReportsDuplicatePolicyAcrossPartialCommandDeclarations()
    {
        const string declaration = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace Orders;

            [Command]
            [BoundedContext("Orders")]
            [RequiresPolicy("Orders.Approve")]
            public sealed partial class ApproveOrderCommand
            {
                public string MessageId { get; set; } = "";
            }
            """;
        const string secondDeclaration = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace Orders;

            [RequiresPolicy("Orders.Audit")]
            public sealed partial class ApproveOrderCommand;
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation([declaration, secondDeclaration]);
        compilation.GetDiagnostics(cancellationToken).ShouldContain(diagnostic => diagnostic.Id == "CS0579");

        GeneratorDriverRunResult result = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(compilation, cancellationToken).GetRunResult();

        Diagnostic duplicate = result.Diagnostics.Single(diagnostic => diagnostic.Id == "HFC1057");
        duplicate.Severity.ShouldBe(DiagnosticSeverity.Error);
        result.GeneratedTrees.ShouldNotContain(tree =>
            tree.GetText(cancellationToken).ToString().Contains("ApproveOrderCommand", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_RequiresPolicyAttribute_CapturesPolicyName() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyProtectedCommand, "TestDomain.ApproveOrderCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.AuthorizationPolicyName.ShouldBe("OrderApprover");
    }

    [Fact]
    public void Parse_RequiresPolicyAttribute_TrimsValidPolicyNameAndAllowsContractCharacters() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.TrimmedPolicyProtectedCommand, "TestDomain.TrimmedPolicyCommand");

        _ = result.Model.ShouldNotBeNull();
        result.Model.AuthorizationPolicyName.ShouldBe("Orders.Manage:Approver_1-Read");
        result.Diagnostics.Select(d => d.Id).ShouldNotContain("HFC1056");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_EmptyValue_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.EmptyPolicyCommand, "TestDomain.EmptyPolicyCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("RequiresPolicy");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_Duplicate_EmitsHFC1057() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.DuplicatePolicyCommand, "TestDomain.DuplicatePolicyCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1057");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("at most one");
    }

    // Pass 3 / Pass-2 P27 — invalid-character policy-name fixtures.

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_ContainsSpace_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyWithSpaceCommand, "TestDomain.PolicyWithSpaceCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("Got: 'with space'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_ContainsSlash_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyWithSlashCommand, "TestDomain.PolicyWithSlashCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("Got: 'with/slash'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_ContainsStar_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyWithStarCommand, "TestDomain.PolicyWithStarCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("Got: 'with*char'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_TabOnly_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyWithTabCommand, "TestDomain.PolicyWithTabCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
    }

    // Pass 3 — punctuation-only names like "::" require at least one alphanumeric character.

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_RequiresPolicyAttribute_PunctuationOnly_EmitsHFC1056() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.PolicyPunctuationOnlyCommand, "TestDomain.PolicyPunctuationOnlyCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(d => d.Id == "HFC1056");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain("at least one alphanumeric");
        diagnostic.Message.ShouldContain("Got: '::'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_TooManyProperties_WarningThreshold_EmitsHFC1007Warning() {
        string source = CommandTestSources.TooManyPropertiesCommand(CommandParser.NonDerivableWarningThreshold + 1);
        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain.TooManyPropertiesCommand");

        DiagnosticInfo? hfc1007 = result.Diagnostics.FirstOrDefault(d => d.Id == "HFC1007");
        _ = hfc1007.ShouldNotBeNull();
        hfc1007.Severity.ShouldBe("Warning");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_TooManyProperties_ErrorThreshold_EmitsHFC1007Error() {
        string source = CommandTestSources.TooManyPropertiesCommand(CommandParser.NonDerivableErrorThreshold + 1);
        CommandParseResult result = CompilationHelper.ParseCommand(source, "TestDomain.TooManyPropertiesCommand");

        DiagnosticInfo? hfc1007 = result.Diagnostics.FirstOrDefault(d => d.Id == "HFC1007");
        _ = hfc1007.ShouldNotBeNull();
        hfc1007.Severity.ShouldBe("Error");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_StructCommand_EmitsHFC1004() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.StructCommand, "TestDomain.StructCommand");

        result.Diagnostics.Select(d => d.Id).ShouldContain("HFC1004");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_SystemNamespaceCommand_EmitsHFC1004() {
        CommandParseResult result = CompilationHelper.ParseCommand(CommandTestSources.SystemNamespaceCommand, "System.FakeNamespace.SystemNamespaceCommand");

        result.Diagnostics.Select(d => d.Id).ShouldContain("HFC1004");
    }

    [Theory]
    [InlineData("public string MessageId { get; } = string.Empty;", "has no public setter")]
    [InlineData("public string MessageId { get; init; } = string.Empty;", "'init' accessor")]
    [InlineData("public string MessageId { get; private set; } = string.Empty;", "non-public setter")]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidDerivableSetter_ReportsHfc1016AndSuppressesModel(
        string propertyDeclaration,
        string expectedReason) {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace SetterFixtures;

            [Command]
            public sealed class InvalidSetterCommand
            {
                {{propertyDeclaration}}
                public string Payload { get; set; } = string.Empty;
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(source, "SetterFixtures.InvalidSetterCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(item => item.Id == "HFC1016");
        diagnostic.Severity.ShouldBe("Error");
        diagnostic.Message.ShouldContain(expectedReason);
        diagnostic.Message.ShouldContain("public non-init setter");
        diagnostic.Message.ShouldNotContain("[DerivedFrom]");
        diagnostic.FilePath.ShouldBe("Test0.cs");
        diagnostic.Line.ShouldBe(7);
        diagnostic.Column.ShouldBe(18);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidNonDerivableSetter_ReportsHfc1016AtProperty() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace SetterFixtures;

            [Command]
            public sealed class InvalidPayloadCommand
            {
                public string MessageId { get; set; } = string.Empty;
                public int Payload { get; }
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(source, "SetterFixtures.InvalidPayloadCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(item => item.Id == "HFC1016");
        diagnostic.FilePath.ShouldBe("Test0.cs");
        diagnostic.Line.ShouldBe(8);
        diagnostic.Column.ShouldBe(15);
    }

    [Fact]
    public void Parse_InheritedSourceSetterDiagnostic_UsesBaseDeclarationLocation() {
        const string baseSource = """
            namespace SetterFixtures;

            public abstract class InvalidBaseCommand
            {
                public string MessageId { get; } = string.Empty;
            }
            """;
        const string commandSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace SetterFixtures;

            [Command]
            public sealed class InheritedInvalidCommand : InvalidBaseCommand
            {
                public string Payload { get; set; } = string.Empty;
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation([baseSource, commandSource]);

        CommandParseResult result = CompilationHelper.ParseCommand(compilation, "SetterFixtures.InheritedInvalidCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(item => item.Id == "HFC1016");
        diagnostic.FilePath.ShouldBe("Test0.cs");
        diagnostic.Line.ShouldBe(4);
        diagnostic.Column.ShouldBe(18);
    }

    [Fact]
    public void Parse_InheritedMetadataSetterDiagnostic_FallsBackToCommandLocation() {
        const string baseSource = """
            namespace MetadataFixtures;

            public abstract class InvalidBaseCommand
            {
                public string MessageId { get; } = string.Empty;
            }
            """;
        CSharpCompilation baseCompilation = CompilationHelper.CreateCompilation(
            baseSource,
            assemblyName: "InvalidCommandBase");
        using MemoryStream stream = new();
        baseCompilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken).Success.ShouldBeTrue();
        MetadataReference baseReference = MetadataReference.CreateFromImage(stream.ToArray());
        const string commandSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            using MetadataFixtures;

            namespace SetterFixtures;

            [Command]
            public sealed class InheritedMetadataInvalidCommand : InvalidBaseCommand
            {
                public string Payload { get; set; } = string.Empty;
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(
            commandSource,
            additionalReferences: [baseReference]);
        INamedTypeSymbol commandSymbol = compilation.GetTypeByMetadataName("SetterFixtures.InheritedMetadataInvalidCommand")!;
        Microsoft.CodeAnalysis.Text.LinePosition commandLocation = commandSymbol.DeclaringSyntaxReferences[0]
            .GetSyntax(TestContext.Current.CancellationToken)
            .GetLocation()
            .GetLineSpan()
            .StartLinePosition;

        CommandParseResult result = CompilationHelper.ParseCommand(
            compilation,
            "SetterFixtures.InheritedMetadataInvalidCommand");

        result.Model.ShouldBeNull();
        DiagnosticInfo diagnostic = result.Diagnostics.Single(item => item.Id == "HFC1016");
        diagnostic.FilePath.ShouldBe("Test0.cs");
        diagnostic.Line.ShouldBe(commandLocation.Line);
        diagnostic.Column.ShouldBe(commandLocation.Character);
    }

    /// <summary>Verifies the generated warning location for inherited source and metadata properties.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Generate_InheritedInvalidCurrencyFormat_UsesAvailableSourceDeclaration(bool useMetadataBase)
    {
        const string baseSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace FormatFixtures;

            public abstract class FormattedBaseCommand
            {
                public string MessageId { get; set; } = string.Empty;

                [Currency]
                public int Quantity { get; set; }
            }
            """;
        const string commandSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace FormatFixtures;

            [Command]
            public sealed class FormatCommand : FormattedBaseCommand
            {
            }
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation compilation;
        if (useMetadataBase)
        {
            CSharpCompilation baseCompilation = CompilationHelper.CreateCompilation(
                baseSource,
                assemblyName: "FormattedCommandBase");
            using MemoryStream stream = new();
            baseCompilation.Emit(stream, cancellationToken: cancellationToken).Success.ShouldBeTrue();
            MetadataReference baseReference = MetadataReference.CreateFromImage(stream.ToArray());
            compilation = CompilationHelper.CreateCompilation(commandSource, additionalReferences: [baseReference]);
        }
        else
        {
            compilation = CompilationHelper.CreateCompilation([commandSource, baseSource]);
        }

        INamedTypeSymbol commandSymbol = compilation.GetTypeByMetadataName("FormatFixtures.FormatCommand")!;
        IPropertySymbol propertySymbol = commandSymbol.BaseType!.GetMembers("Quantity").OfType<IPropertySymbol>().Single();
        propertySymbol.Locations.Single().IsInMetadata.ShouldBe(useMetadataBase);
        Location expectedLocation = useMetadataBase
            ? commandSymbol.DeclaringSyntaxReferences.Single().GetSyntax(cancellationToken).GetLocation()
            : propertySymbol.Locations.Single();

        GeneratorDriverRunResult result = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGenerators(compilation, cancellationToken)
            .GetRunResult();

        Diagnostic diagnostic = result.Diagnostics.Single(item => item.Id == "HFC1032");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("[Currency]");
        FileLinePositionSpan lineSpan = diagnostic.Location.GetLineSpan();
        FileLinePositionSpan expectedLineSpan = expectedLocation.GetLineSpan();
        lineSpan.Path.ShouldBe(expectedLineSpan.Path);
        lineSpan.StartLinePosition.ShouldBe(expectedLineSpan.StartLinePosition);
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidSetterWithSizeViolations_AccumulatesAllDiagnosticsBeforeSuppression() {
        var source = new System.Text.StringBuilder();
        _ = source.AppendLine("using Hexalith.FrontComposer.Contracts.Attributes;");
        _ = source.AppendLine("namespace SetterFixtures;");
        _ = source.AppendLine("[Command]");
        _ = source.AppendLine("public sealed class InvalidLargeCommand {");
        _ = source.AppendLine("    public string MessageId { get; }");
        for (int i = 0; i < 201; i++) {
            _ = source.Append("    public string Field").Append(i).AppendLine(" { get; set; } = string.Empty;");
        }

        _ = source.AppendLine("}");

        CommandParseResult result = CompilationHelper.ParseCommand(
            source.ToString(),
            "SetterFixtures.InvalidLargeCommand");

        result.Model.ShouldBeNull();
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1016");
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1011");
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1007");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_InvalidSetterWithDestructiveShape_AccumulatesHfc1016AndHfc1021() {
        const string source = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace SetterFixtures;

            [Command]
            [Destructive]
            public sealed class InvalidDestructiveCommand
            {
                public string MessageId { get; }
            }
            """;

        CommandParseResult result = CompilationHelper.ParseCommand(
            source,
            "SetterFixtures.InvalidDestructiveCommand");

        result.Model.ShouldBeNull();
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1016");
        result.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1021");
    }

    [Fact]
    public void Parse_UnsafeDerivableTypes_RemainAcceptedWithSoftFailCapability() {
        const string source = """
            using System;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace SetterFixtures;

            [Command]
            public unsafe sealed class UnsafeDerivableCommand
            {
                public string MessageId { get; set; } = string.Empty;

                [DerivedFrom(DerivedFromSource.Context)]
                public Span<int> RefLike { get => default; set { } }

                [DerivedFrom(DerivedFromSource.Context)]
                public int*[] PointerArray { get; set; } = [];

                [Obsolete("removed", true)]
                [DerivedFrom(DerivedFromSource.Context)]
                public int ErrorObsolete { get; set; }
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source, allowUnsafe: true);

        CommandParseResult result = CompilationHelper.ParseCommand(
            compilation,
            "SetterFixtures.UnsafeDerivableCommand");

        CommandModel model = result.Model.ShouldNotBeNull();
        model.DerivableProperties.Single(property => property.Name == "MessageId")
            .SupportsStaticAssignment.ShouldBeTrue();
        model.DerivableProperties.Where(property => property.Name != "MessageId")
            .ShouldAllBe(property => !property.SupportsStaticAssignment);
        result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "HFC1016");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void CommandModel_IEquatable_DifferentTypeName_NotEqual() {
        CommandModel left = BuildModel("A");
        CommandModel right = BuildModel("B");

        left.Equals(right).ShouldBeFalse();
        (left.GetHashCode() == right.GetHashCode()).ShouldBeFalse();
    }

    [Fact]
    public void CommandModel_IEquatable_SameValues_Equal() {
        CommandModel left = BuildModel("A");
        CommandModel right = BuildModel("A");

        left.Equals(right).ShouldBeTrue();
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void CommandModel_IEquatable_DifferentAuthorizationPolicyName_NotEqual() {
        CommandModel left = BuildModel("A", authorizationPolicyName: "Orders.Approve");
        CommandModel right = BuildModel("A", authorizationPolicyName: "Orders.Review");

        left.Equals(right).ShouldBeFalse();
        (left.GetHashCode() == right.GetHashCode()).ShouldBeFalse();
    }

    [Fact]
    public void CommandModel_IEquatable_IsSymmetric() {
        CommandModel left = BuildModel("A");
        CommandModel right = BuildModel("A");

        left.Equals(right).ShouldBe(right.Equals(left));
    }

    private static CommandModel BuildModel(string typeName, string? authorizationPolicyName = null) {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        PropertyModel property = new("MessageId", "String", false, false, null, noBadges);
        EquatableArray<PropertyModel> all = new(ImmutableArray.Create(property));
        EquatableArray<PropertyModel> derivable = new(ImmutableArray.Create(property));
        EquatableArray<PropertyModel> nonDerivable = new(ImmutableArray<PropertyModel>.Empty);

        return new CommandModel(
            typeName,
            "TestDomain",
            "TestContext",
            null,
            null,
            all,
            derivable,
            nonDerivable,
            authorizationPolicyName: authorizationPolicyName);
    }
}
