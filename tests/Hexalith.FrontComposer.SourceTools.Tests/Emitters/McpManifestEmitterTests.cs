using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters;

public sealed class McpManifestEmitterTests {
    [Fact]
    public void Emit_LiteralEdgeCases_CompileAndRoundTripRuntimeConstants() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        const string edge = "quote:\" slash:\\ controls:\0\a\b\f\n\r\t\v next:\u0085 line:\u2028 paragraph:\u2029";
        string inputLiteral = GeneratedLiteral.Escape(edge);
        string commandSource = $$"""
            using System.ComponentModel.DataAnnotations;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace EdgeCases;

            [Command]
            [Display(Name = "{{inputLiteral}}", Description = "{{inputLiteral}}")]// Literal edge-case input.
            public partial class LiteralCommand {
                [Display(Name = "{{inputLiteral}}", Description = "{{inputLiteral}}")]// Literal edge-case input.
                public string Value { get; set; } = string.Empty;
            }
            """;
        CommandModel command = CompilationHelper.ParseCommand(commandSource, "EdgeCases.LiteralCommand").Model!;

        string generated = McpManifestEmitter.Emit(ImmutableArray.Create(command), []);
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(generated);
        SyntaxTree tree = CSharpSyntaxTree.ParseText(generated, cancellationToken: cancellationToken);

        compilation.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("MCP manifest source with literal edge cases must compile.");
        tree.GetRoot(cancellationToken).DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.StringLiteralToken))
            .Select(token => token.ValueText)
            .ShouldContain(edge);
    }

    [Fact]
    public void Emit_CommandDescriptors_OnePerCommand_WithNamespaceDisambiguationForDuplicateBaseNames() {
        const string OrdersSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            using System.ComponentModel.DataAnnotations;
            namespace Orders;
            [Command]
            [BoundedContext("Sales")]
            [Display(Name = "Approve Order")]
            [RequiresPolicy("OrderApprover")]
            public partial class ApproveCommand {
                public string TenantId { get; set; } = "";
                public string UserId { get; set; } = "";
                public string MessageId { get; set; } = "";
                public string CommandId { get; set; } = "";
                public string CorrelationId { get; set; } = "";
                [Display(Name = "Order number")]
                public string OrderNumber { get; set; } = "";
            }
            """;
        const string BillingSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [BoundedContext("Sales")]
            public partial class ApproveCommand {
                public string MessageId { get; set; } = "";
                public decimal Amount { get; set; }
            }
            """;

        CommandModel orders = CompilationHelper.ParseCommand(OrdersSource, "Orders.ApproveCommand").Model!;
        CommandModel billing = CompilationHelper.ParseCommand(BillingSource, "Billing.ApproveCommand").Model!;

        string source = McpManifestEmitter.Emit(ImmutableArray.Create(orders, billing), []);

        source.Split("new McpCommandDescriptor(").Length.ShouldBe(3);
        source.ShouldContain("\"Sales.Orders.ApproveCommand.Execute\"");
        source.ShouldContain("\"Sales.Billing.ApproveCommand.Execute\"");
        source.ShouldContain("\"Orders.ApproveCommand\"");
        source.ShouldContain("\"Billing.ApproveCommand\"");
        source.ShouldContain("\"OrderApprover\"");
        source.ShouldContain("\"OrderNumber\"");
        source.ShouldContain("\"TenantId\"");
        source.ShouldContain("\"UserId\"");
        source.ShouldContain("\"MessageId\"");
        source.ShouldContain("\"CommandId\"");
        source.ShouldContain("\"CorrelationId\"");
        source.ShouldContain("new SchemaFingerprint(AlgorithmId: \"frontcomposer.schema.sha256.v1.sourcetools-blob\"");
        source.ShouldNotContain("\"Sales.ApproveCommand.Execute\"");
    }

    [Fact]
    public void Emit_ProjectionDescriptor_UsesTypedRenderStrategyLiteral() {
        const string Source = """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Orders;
            [Projection]
            [BoundedContext("Sales")]
            [ProjectionRole(ProjectionRole.Timeline)]
            public partial class OrderTimelineProjection {
                public string Number { get; set; } = "";
            }
            """;

        DomainModel parsed = CompilationHelper.ParseProjection(Source, "Orders.OrderTimelineProjection").Model!;

        string source = McpManifestEmitter.Emit([], ImmutableArray.Create(parsed));

        source.ShouldContain("McpProjectionRenderStrategy.Timeline");
        source.ShouldNotContain("\"Timeline\",");
        // DN-2 / D23: SourceTools-emitted fingerprints declare a distinct algorithm id
        // because the build-time canonicalizer produces a key=value text blob (not JSON).
        source.ShouldContain("new SchemaFingerprint(AlgorithmId: \"frontcomposer.schema.sha256.v1.sourcetools-blob\"");
        source.ShouldContain("using Hexalith.FrontComposer.Contracts.Schema;");
    }

    [Fact]
    public void EmitBindsEveryDescriptorConstructorArgumentAndPreservesValues()
    {
        const string input = """
            using System;
            using System.ComponentModel.DataAnnotations;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace ManifestFixture;

            [Command]
            [BoundedContext("OrderOps")]
            [Display(Name = "Approve order")]
            [RequiresPolicy("OrderApprover")]
            public partial class ApproveCommand
            {
                public string MessageId { get; set; } = "";
                public string CorrelationId { get; set; } = "";
                [Display(Name = "Order code", Description = "Code to approve")]
                public string OrderCode { get; set; } = "";
            }

            [Projection]
            [BoundedContext("OrderOps")]
            [ProjectionRole(ProjectionRole.StatusOverview)]
            [Display(Name = "Tracked order", GroupName = "Tracked orders")]
            [ProjectionEmptyStateCta("ApproveCommand")]
            public partial class OrderProjection
            {
                public OrderState Status { get; set; }
                [RelativeTime]
                public DateTimeOffset? LastUpdated { get; set; }
                [Display(Name = "Opaque payload", Description = "Payload without a supported field type")]
                public object OpaquePayload { get; set; } = new();
            }

            public enum OrderState
            {
                [ProjectionBadge(BadgeSlot.Warning)]
                Pending,
                [ProjectionBadge(BadgeSlot.Success)]
                Approved,
            }
            """;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation inputCompilation = CompilationHelper.CreateCompilation(input);
        CommandModel command = CompilationHelper.ParseCommand(inputCompilation, "ManifestFixture.ApproveCommand").Model.ShouldNotBeNull();
        DomainModel projection = CompilationHelper.ParseProjection(inputCompilation, "ManifestFixture.OrderProjection").Model.ShouldNotBeNull();
        string generated = McpManifestEmitter.Emit([command], [projection]);
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(generated, assemblyName: "NamedMcpManifestFixture");
        compilation.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .ShouldBeEmpty();

        AssertConstructorArgumentBindings(compilation, cancellationToken);

        McpManifest manifest = LoadManifest(compilation, cancellationToken);
        manifest.SchemaVersion.ShouldBe("frontcomposer.mcp.v1");
        McpCommandDescriptor tool = manifest.Commands.ShouldHaveSingleItem();
        tool.ProtocolName.ShouldBe("OrderOps.ApproveCommand.Execute");
        tool.CommandTypeName.ShouldBe("ManifestFixture.ApproveCommand");
        tool.BoundedContext.ShouldBe("OrderOps");
        tool.Title.ShouldBe("Approve order");
        tool.Description.ShouldBeNull();
        tool.AuthorizationPolicyName.ShouldBe("OrderApprover");
        tool.DerivablePropertyNames.ShouldBe(["MessageId", "CorrelationId"]);
        AssertParameter(tool.Parameters.ShouldHaveSingleItem(), new McpParameterDescriptor(
            "OrderCode", "String", "string", IsRequired: true, IsNullable: false,
            "Order code", "Code to approve", [], IsUnsupported: false, DisplayFormat: "Default"));

        McpResourceDescriptor resource = manifest.Resources.ShouldHaveSingleItem();
        resource.ProtocolUri.ShouldBe("frontcomposer://OrderOps/projections/OrderProjection");
        resource.Name.ShouldBe("OrderProjection");
        resource.ProjectionTypeName.ShouldBe("ManifestFixture.OrderProjection");
        resource.BoundedContext.ShouldBe("OrderOps");
        resource.RenderStrategy.ShouldBe(McpProjectionRenderStrategy.StatusOverview);
        resource.Title.ShouldBe("Tracked order");
        resource.Description.ShouldBeNull();
        resource.EntityPluralLabel.ShouldBe("Tracked orders");
        resource.EmptyStateCtaCommandName.ShouldBe("ApproveCommand");
        resource.Fields.Select(field => field.Name).ShouldBe(["Status", "LastUpdated", "OpaquePayload"]);
        AssertParameter(resource.Fields[0], new McpParameterDescriptor(
            "Status", "Enum", "string", IsRequired: true, IsNullable: false,
            "Status", null, ["Pending", "Approved"], IsUnsupported: false,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["Approved"] = "Success", ["Pending"] = "Warning" },
            DisplayFormat: "Default"));
        AssertParameter(resource.Fields[1], new McpParameterDescriptor(
            "LastUpdated", "DateTime", "string", IsRequired: false, IsNullable: true,
            "Last Updated", null, [], IsUnsupported: false, DisplayFormat: "RelativeTime"));
        AssertParameter(resource.Fields[2], new McpParameterDescriptor(
            "OpaquePayload", "Unsupported", "object", IsRequired: false, IsNullable: false,
            "Opaque payload", "Payload without a supported field type", [], IsUnsupported: true, DisplayFormat: "Default"));

        GeneratedSchemaFingerprint commandFingerprint = SchemaFingerprintTransform.CreateCommandPayload(
            McpManifestTransform.TransformCommand(command)).Fingerprint;
        McpResourceDescriptorModel resourceModel = McpManifestTransform.TransformProjection(projection);
        GeneratedSchemaFingerprint resourceFingerprint = SchemaFingerprintTransform.CreateResourcePayload(resourceModel).Fingerprint;
        GeneratedSchemaFingerprint rendererFingerprint = SchemaFingerprintTransform.CreateMarkdownRendererPayload(
            resourceModel.ProtocolUri + "#markdown-renderer", resourceModel.RenderStrategy, 64_000, 4_096).Fingerprint;
        GeneratedSchemaFingerprint manifestFingerprint = SchemaFingerprintTransform.CreateAggregateManifestPayload(
            [commandFingerprint], [resourceFingerprint], SchemaFingerprintTransform.CreateLifecycleResultPayload().Fingerprint,
            [rendererFingerprint], []).Fingerprint;
        AssertFingerprint(tool.Fingerprint, commandFingerprint);
        AssertFingerprint(resource.Fingerprint, resourceFingerprint);
        AssertFingerprint(manifest.Fingerprint, manifestFingerprint);
    }

    [Fact]
    public void Emit_EnumDisplayNames_PopulatesStaticLabels_OmitsLocalizedEntries_AndPreservesSchemaFingerprint()
    {
        const string withDisplayInput = """
            using System;
            using System.ComponentModel.DataAnnotations;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace DisplayManifestFixture;

            public static class DisplayRes
            {
                public static string LocalizedMember => "Localized";
            }

            public enum ReviewStatus
            {
                [ProjectionBadge(BadgeSlot.Warning)]
                [Display(Name = "Awaiting \"Manager\" Review")]
                PendingReview,

                [ProjectionBadge(BadgeSlot.Success)]
                [Display(Name = "LocalizedMember", ResourceType = typeof(DisplayRes))]
                Approved,

                [Display(Name = "   ")]
                WhitespaceOnly,

                UnannotatedMember,
            }

            [Flags]
            public enum ReviewFlags
            {
                None = 0,
                [Display(Name = "Needs Escalation")]
                Escalated = 1,
                [Display(Name = "LocalizedMember", ResourceType = typeof(DisplayRes))]
                LocalizedFlag = 2,
            }

            [Command]
            [BoundedContext("OrderOps")]
            public partial class UpdateStatusCommand
            {
                public string MessageId { get; set; } = "";
                public ReviewStatus NewStatus { get; set; }
            }

            [Projection]
            [BoundedContext("OrderOps")]
            public partial class ReviewProjection
            {
                public ReviewStatus Status { get; set; }
                public ReviewFlags Flags { get; set; }
            }
            """;

        const string withoutDisplayInput = """
            using System;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace DisplayManifestFixture;

            public enum ReviewStatus
            {
                [ProjectionBadge(BadgeSlot.Warning)]
                PendingReview,

                [ProjectionBadge(BadgeSlot.Success)]
                Approved,

                WhitespaceOnly,

                UnannotatedMember,
            }

            [Flags]
            public enum ReviewFlags
            {
                None = 0,
                Escalated = 1,
                LocalizedFlag = 2,
            }

            [Command]
            [BoundedContext("OrderOps")]
            public partial class UpdateStatusCommand
            {
                public string MessageId { get; set; } = "";
                public ReviewStatus NewStatus { get; set; }
            }

            [Projection]
            [BoundedContext("OrderOps")]
            public partial class ReviewProjection
            {
                public ReviewStatus Status { get; set; }
                public ReviewFlags Flags { get; set; }
            }
            """;

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpCompilation withDisplayCompilation = CompilationHelper.CreateCompilation(withDisplayInput);
        CommandModel commandWithDisplay = CompilationHelper.ParseCommand(withDisplayCompilation, "DisplayManifestFixture.UpdateStatusCommand").Model.ShouldNotBeNull();
        DomainModel projectionWithDisplay = CompilationHelper.ParseProjection(withDisplayCompilation, "DisplayManifestFixture.ReviewProjection").Model.ShouldNotBeNull();

        CSharpCompilation withoutDisplayCompilation = CompilationHelper.CreateCompilation(withoutDisplayInput);
        CommandModel commandWithoutDisplay = CompilationHelper.ParseCommand(withoutDisplayCompilation, "DisplayManifestFixture.UpdateStatusCommand").Model.ShouldNotBeNull();
        DomainModel projectionWithoutDisplay = CompilationHelper.ParseProjection(withoutDisplayCompilation, "DisplayManifestFixture.ReviewProjection").Model.ShouldNotBeNull();

        // Changing enum [Display(Name = "...")] must invalidate PropertyModel equality for incremental caching.
        projectionWithDisplay.Properties[0].ShouldNotBe(projectionWithoutDisplay.Properties[0]);
        projectionWithDisplay.Properties[1].ShouldNotBe(projectionWithoutDisplay.Properties[1]);

        string generatedWithDisplay = McpManifestEmitter.Emit([commandWithDisplay], [projectionWithDisplay]);
        string generatedWithoutDisplay = McpManifestEmitter.Emit([commandWithoutDisplay], [projectionWithoutDisplay]);

        generatedWithDisplay.ShouldContain("EnumDisplayNames = new Dictionary<string, string>(StringComparer.Ordinal)");
        generatedWithoutDisplay.ShouldNotContain("EnumDisplayNames");

        CSharpCompilation emittedWithDisplay = CompilationHelper.CreateCompilation(generatedWithDisplay, assemblyName: "DisplayNamesManifestFixture");
        emittedWithDisplay.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .ShouldBeEmpty();
        AssertConstructorArgumentBindings(emittedWithDisplay, cancellationToken);

        CSharpCompilation emittedWithoutDisplay = CompilationHelper.CreateCompilation(generatedWithoutDisplay, assemblyName: "NoDisplayNamesManifestFixture");
        emittedWithoutDisplay.GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .ShouldBeEmpty();

        McpManifest manifestWithDisplay = LoadManifest(emittedWithDisplay, cancellationToken);
        McpManifest manifestWithoutDisplay = LoadManifest(emittedWithoutDisplay, cancellationToken);

        // Raw EnumValues and every schema fingerprint (command, resource, aggregate) must be 100% invariant.
        manifestWithDisplay.Fingerprint.ShouldBe(manifestWithoutDisplay.Fingerprint);
        manifestWithDisplay.Commands.Single().Fingerprint.ShouldBe(manifestWithoutDisplay.Commands.Single().Fingerprint);
        manifestWithDisplay.Resources.Single().Fingerprint.ShouldBe(manifestWithoutDisplay.Resources.Single().Fingerprint);

        McpParameterDescriptor statusField = manifestWithDisplay.Resources.Single().Fields[0];
        statusField.EnumValues.ShouldBe(["PendingReview", "Approved", "WhitespaceOnly", "UnannotatedMember"]);
        statusField.EnumDisplayNames.ShouldNotBeNull();
        statusField.EnumDisplayNames!.Count.ShouldBe(1);
        statusField.EnumDisplayNames["PendingReview"].ShouldBe("Awaiting \"Manager\" Review");
        statusField.EnumDisplayNames.ContainsKey("Approved").ShouldBeFalse();
        statusField.EnumDisplayNames.ContainsKey("WhitespaceOnly").ShouldBeFalse();
        statusField.EnumDisplayNames.ContainsKey("UnannotatedMember").ShouldBeFalse();

        McpParameterDescriptor flagsField = manifestWithDisplay.Resources.Single().Fields[1];
        flagsField.EnumValues.ShouldBe(["None", "Escalated", "LocalizedFlag"]);
        flagsField.EnumDisplayNames.ShouldNotBeNull();
        flagsField.EnumDisplayNames!.Count.ShouldBe(1);
        flagsField.EnumDisplayNames["Escalated"].ShouldBe("Needs Escalation");
        flagsField.EnumDisplayNames.ContainsKey("LocalizedFlag").ShouldBeFalse();

        McpParameterDescriptor commandParam = manifestWithDisplay.Commands.Single().Parameters.Single();
        commandParam.EnumValues.ShouldBe(["PendingReview", "Approved", "WhitespaceOnly", "UnannotatedMember"]);
        commandParam.EnumDisplayNames.ShouldNotBeNull();
        commandParam.EnumDisplayNames!["PendingReview"].ShouldBe("Awaiting \"Manager\" Review");

        manifestWithoutDisplay.Resources.Single().Fields[0].EnumDisplayNames.ShouldBeNull();
        manifestWithoutDisplay.Resources.Single().Fields[1].EnumDisplayNames.ShouldBeNull();
        manifestWithoutDisplay.Commands.Single().Parameters.Single().EnumDisplayNames.ShouldBeNull();
    }

    private static void AssertParameter(McpParameterDescriptor actual, McpParameterDescriptor expected)
    {
        actual.EnumValues.ShouldBe(expected.EnumValues);
        actual.BadgeMappings.ShouldNotBeNull().ToArray().ShouldBe(expected.BadgeMappings?.ToArray() ?? []);
        // Record equality compares collection references. Compare contents above and reuse the expected references here.
        (actual with { EnumValues = expected.EnumValues, BadgeMappings = expected.BadgeMappings }).ShouldBe(expected);
    }

    private static void AssertConstructorArgumentBindings(CSharpCompilation compilation, CancellationToken cancellationToken)
    {
        Type[] contracts = [
            typeof(McpManifest), typeof(McpCommandDescriptor), typeof(McpResourceDescriptor),
            typeof(McpParameterDescriptor), typeof(SchemaFingerprint),
        ];
        SyntaxTree tree = compilation.SyntaxTrees.Single();
        SemanticModel semantics = compilation.GetSemanticModel(tree);
        IObjectCreationOperation[] creations = [
            .. tree.GetRoot(cancellationToken).DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                .Select(syntax => semantics.GetOperation(syntax, cancellationToken)).OfType<IObjectCreationOperation>(),
        ];

        foreach (Type contract in contracts)
        {
            INamedTypeSymbol symbol = compilation.GetTypeByMetadataName(contract.FullName!).ShouldNotBeNull();
            IMethodSymbol constructor = symbol.InstanceConstructors.Single(candidate => candidate.DeclaredAccessibility == Accessibility.Public);
            IObjectCreationOperation[] calls = [
                .. creations.Where(creation => SymbolEqualityComparer.Default.Equals(creation.Type, symbol)),
            ];
            calls.ShouldNotBeEmpty($"The fixture must exercise {contract.Name} construction.");

            foreach (IObjectCreationOperation call in calls)
            {
                SymbolEqualityComparer.Default.Equals(call.Constructor, constructor).ShouldBeTrue();
                string[] actualNames = [.. call.Arguments.Select(argument => argument.Parameter!.Name).Order(StringComparer.Ordinal)];
                string[] expectedNames = [.. constructor.Parameters.Select(parameter => parameter.Name).Order(StringComparer.Ordinal)];
                actualNames.ShouldBe(expectedNames);
                foreach (IArgumentOperation argument in call.Arguments)
                {
                    argument.ArgumentKind.ShouldBe(ArgumentKind.Explicit,
                        $"{contract.Name}.{argument.Parameter!.Name} must not fall back to a constructor default.");
                    argument.Syntax.ShouldBeOfType<ArgumentSyntax>().NameColon.ShouldNotBeNull().Name.Identifier.ValueText
                        .ShouldBe(argument.Parameter!.Name);
                }
            }
        }
    }

    private static McpManifest LoadManifest(CSharpCompilation compilation, CancellationToken cancellationToken)
    {
        using MemoryStream stream = new();
        compilation.Emit(stream, cancellationToken: cancellationToken).Success.ShouldBeTrue();
        stream.Position = 0;
        var loadContext = new AssemblyLoadContext("named-mcp-manifest", isCollectible: true);
        try
        {
            Assembly assembly = loadContext.LoadFromStream(stream);
            return assembly.GetType("Hexalith.FrontComposer.Generated.FrontComposerMcpGeneratedManifest", throwOnError: true)
                .ShouldNotBeNull().GetProperty("Manifest", BindingFlags.Public | BindingFlags.Static)
                .ShouldNotBeNull().GetValue(null).ShouldBeOfType<McpManifest>();
        }
        finally
        {
            loadContext.Unload();
        }
    }

    private static void AssertFingerprint(SchemaFingerprint? actual, GeneratedSchemaFingerprint expected)
        => actual.ShouldBe(new SchemaFingerprint(expected.AlgorithmId, expected.Value, expected.CanonicalizerVersion, expected.TestVectorId));
}
