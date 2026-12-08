using System.Collections.Immutable;
using System.Globalization;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Mutation;

/// <summary>Covers SourceTools parser and transform regressions across both mutation lanes.</summary>
[Trait("Category", "MutationErrorRegression")]
public sealed class SourceToolsMutationRegressionTests
{
    /// <summary>Verifies metadata-only projections without source locations order properties ordinally by name.</summary>
    [Fact]
    public void MetadataProjectionWithoutSourceLocationsOrdersPropertiesOrdinally()
    {
        const string metadataSource = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace MetadataFixtures;

            [Projection]
            public sealed class MetadataProjection
            {
                public string Zebra { get; set; } = string.Empty;
                public string Middle { get; set; } = string.Empty;
                public string Alpha { get; set; } = string.Empty;
            }
            """;

        CSharpCompilation metadataCompilation = CompilationHelper.CreateCompilation(
            metadataSource,
            assemblyName: "MetadataProjectionAssembly");
        MetadataReference reference = EmitMetadataReference(metadataCompilation);
        CSharpCompilation consumer = CompilationHelper.CreateCompilation(
            "namespace ConsumerFixtures; public sealed class Anchor { }",
            additionalReferences: [reference],
            assemblyName: "ConsumerAssembly");

        INamedTypeSymbol projectionSymbol = consumer.GetTypeByMetadataName("MetadataFixtures.MetadataProjection").ShouldNotBeNull();
        SyntaxNode anchorNode = consumer.SyntaxTrees.Single().GetRoot(TestContext.Current.CancellationToken);

        ParseResult result = AttributeParser.Parse(projectionSymbol, anchorNode, consumer, TestContext.Current.CancellationToken);

        result.Model.ShouldNotBeNull();
        result.Model.Properties.Select(static p => p.Name).ToArray().ShouldBe(["Alpha", "Middle", "Zebra"]);
    }

    /// <summary>Verifies enum display labels are collected for supported int enums and skipped for unsupported enums.</summary>
    [Fact]
    public void EnumDisplayNamesSkipUnsupportedEnumUnderlyingTypes()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace EnumDisplayFixtures;

            public enum SupportedStatus
            {
                [Display(Name = "  In Progress  ")]
                InProgress,
                [Display(Name = "LocalizedOnly", ResourceType = typeof(object))]
                Localized,
                Plain,
            }

            public enum ByteStatus : byte
            {
                [Display(Name = "Byte Display")]
                First,
            }

            [Projection]
            public sealed partial class StatusProjection
            {
                public SupportedStatus Status { get; set; }
                public ByteStatus UnsupportedStatus { get; set; }
                public string Title { get; set; } = string.Empty;
            }
            """;

        ParseResult result = ParseProjection(source, "EnumDisplayFixtures.StatusProjection");

        result.Model.ShouldNotBeNull();
        PropertyModel supported = result.Model.Properties.Single(static p => p.Name == "Status");
        supported.IsUnsupported.ShouldBeFalse();
        supported.EnumDisplayNames.Count.ShouldBe(1);
        supported.EnumDisplayNames[0].ShouldBe(new EnumDisplayNameEntry("InProgress", "In Progress"));

        PropertyModel unsupported = result.Model.Properties.Single(static p => p.Name == "UnsupportedStatus");
        unsupported.IsUnsupported.ShouldBeTrue();
        unsupported.EnumDisplayNames.Count.ShouldBe(0);

        PropertyModel title = result.Model.Properties.Single(static p => p.Name == "Title");
        title.EnumDisplayNames.Count.ShouldBe(0);
    }

    /// <summary>Verifies EnumDisplayNameEntry value equality and non-collapsing hash-field participation.</summary>
    [Fact]
    public void EnumDisplayNameEntryEqualityAndHashParticipationContractsHold()
    {
        EnumDisplayNameEntry baseline = new("Open", "Open Status");
        EnumDisplayNameEntry identical = new("Open", "Open Status");
        EnumDisplayNameEntry differentMember = new("Closed", "Open Status");
        EnumDisplayNameEntry differentDisplay = new("Open", "Closed Status");

        baseline.EnumMemberName.ShouldBe("Open");
        baseline.DisplayName.ShouldBe("Open Status");
        baseline.Equals(null).ShouldBeFalse();
        baseline.Equals(baseline).ShouldBeTrue();
        baseline.Equals(identical).ShouldBeTrue();
        baseline.Equals((object)identical).ShouldBeTrue();
        baseline.Equals("Open").ShouldBeFalse();
        baseline.Equals(differentMember).ShouldBeFalse();
        baseline.Equals(differentDisplay).ShouldBeFalse();
        baseline.GetHashCode().ShouldBe(identical.GetHashCode());

        VerifyHashParticipation(
            Enumerable.Range(1, 64)
                .Select(static i => new EnumDisplayNameEntry("Member" + i.ToString(CultureInfo.InvariantCulture), "Display"))
                .ToArray());
        VerifyHashParticipation(
            Enumerable.Range(1, 64)
                .Select(static i => new EnumDisplayNameEntry("Member", "Display" + i.ToString(CultureInfo.InvariantCulture)))
                .ToArray());
    }

    /// <summary>Verifies MCP transforms preserve enum display labels without overwriting first-seen duplicate entries.</summary>
    [Fact]
    public void McpManifestTransformPreservesEnumDisplayNamesAndFirstDuplicate()
    {
        EquatableArray<EnumDisplayNameEntry> displayNames = new(
            ImmutableArray.Create(
                new EnumDisplayNameEntry("InProgress", "First Label"),
                new EnumDisplayNameEntry("InProgress", "Second Label"),
                new EnumDisplayNameEntry("Done", "Completed")));

        PropertyModel enumProp = new(
            name: "Status",
            typeName: "Enum",
            isNullable: false,
            isUnsupported: false,
            displayName: "Status",
            badgeMappings: default,
            enumFullyQualifiedName: "global::McpEnumFixtures.WorkStatus",
            unsupportedTypeFullyQualifiedName: null,
            enumMemberNames: new EquatableArray<string>(ImmutableArray.Create("InProgress", "Done")),
            columnPriority: null,
            fieldGroup: null,
            description: null,
            displayFormat: FieldDisplayFormat.Default,
            relativeTimeWindowDays: null,
            isWritable: true,
            sourceTypeName: "global::McpEnumFixtures.WorkStatus",
            requiredExternAliases: default,
            supportsStaticAssignment: true,
            fieldGroupDescription: null,
            enumDisplayNames: displayNames);

        PropertyModel plainProp = new("Title", "String", false, false, "Title", default);
        EquatableArray<PropertyModel> props = new(ImmutableArray.Create(enumProp, plainProp));

        CommandModel command = new("UpdateWork", "McpEnumFixtures", "Work", null, "Update Work", props, default, props);
        McpCommandDescriptorModel commandDescriptor = McpManifestTransform.TransformCommand(command);
        McpParameterDescriptorModel commandStatus = commandDescriptor.Parameters.Single(static p => p.Name == "Status");
        commandStatus.EnumDisplayNames.Count.ShouldBe(2);
        commandStatus.EnumDisplayNames["InProgress"].ShouldBe("First Label");
        commandStatus.EnumDisplayNames["Done"].ShouldBe("Completed");
        commandDescriptor.Parameters.Single(static p => p.Name == "Title").EnumDisplayNames.ShouldBeEmpty();

        DomainModel projection = new("WorkView", "McpEnumFixtures", "Work", null, null, props);
        McpResourceDescriptorModel resourceDescriptor = McpManifestTransform.TransformProjection(projection);
        McpParameterDescriptorModel projectionStatus = resourceDescriptor.Fields.Single(static p => p.Name == "Status");
        projectionStatus.EnumDisplayNames.Count.ShouldBe(2);
        projectionStatus.EnumDisplayNames["InProgress"].ShouldBe("First Label");
        projectionStatus.EnumDisplayNames["Done"].ShouldBe("Completed");
        resourceDescriptor.Fields.Single(static p => p.Name == "Title").EnumDisplayNames.ShouldBeEmpty();
    }

    /// <summary>Verifies negative and zero packed contract versions emit distinct HFC1035 messages and fail selection.</summary>
    [Fact]
    public void ProjectionTemplateMarkerParserDistinguishesNegativeAndZeroContractVersions()
    {
        ProjectionTemplateMarkerParser.CanSelectContractVersion(-1).ShouldBeFalse();
        ProjectionTemplateMarkerParser.CanSelectContractVersion(0).ShouldBeFalse();
        ProjectionTemplateMarkerParser.CanSelectContractVersion(ProjectionTemplateContractVersion.Current).ShouldBeTrue();

        GeneratorDriverRunResult negativeResult = RunTemplateGenerator(-1);
        negativeResult.Results.Single().Exception.ShouldBeNull();
        Diagnostic negativeDiag = negativeResult.Diagnostics.Single(static d => d.Id == "HFC1035");
        negativeDiag.Severity.ShouldBe(DiagnosticSeverity.Warning);
        string negativeMessage = negativeDiag.GetMessage(CultureInfo.InvariantCulture);
        negativeMessage.ShouldContain("invalid negative packed version");
        negativeMessage.ShouldContain("raw value -1");

        GeneratorDriverRunResult zeroResult = RunTemplateGenerator(0);
        zeroResult.Results.Single().Exception.ShouldBeNull();
        Diagnostic zeroDiag = zeroResult.Diagnostics.Single(static d => d.Id == "HFC1035");
        zeroDiag.Severity.ShouldBe(DiagnosticSeverity.Warning);
        string zeroMessage = zeroDiag.GetMessage(CultureInfo.InvariantCulture);
        zeroMessage.ShouldContain("marker requested major 0 (raw value 0)");
        zeroMessage.ShouldNotContain("invalid negative packed version");
    }

    /// <summary>Verifies SuppressMessage handling for derived command types, cross-assembly containers, module targets, malformed attributes, and global namespaces.</summary>
    [Fact]
    public void SuppressMessageCoversDerivedTypesCrossAssemblyContainersModuleTargetsAndGlobalNamespaces()
    {
        // 1. Derived command type-level suppression for inherited unsupported property.
        const string derivedTypeSuppression = """
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace BaseNs
            {
                public abstract class BaseCommand
                {
                    public object Payload { get; set; } = new();
                }
            }

            namespace DerivedNs
            {
                [Command]
                [SuppressMessage("HexalithFrontComposer", "HFC1002", Justification = "Derived command suppresses inherited property")]
                public sealed partial class DerivedCommand : BaseNs.BaseCommand
                {
                }
            }
            """;

        ParseCommand(derivedTypeSuppression, "DerivedNs.DerivedCommand")
            .Diagnostics.ShouldNotContain(static d => d.Id == "HFC1002");

        // 2. Cross-assembly inherited property suppressed by consuming module vs consuming assembly attributes.
        const string referencedBase = """
            namespace ExternalBaseNs
            {
                public abstract class ExternalBaseCommand
                {
                    public object Payload { get; set; } = new();
                }
            }
            """;

        MetadataReference baseRef = EmitMetadataReference(
            CompilationHelper.CreateCompilation(referencedBase, assemblyName: "ExternalBaseAssembly"));

        const string consumingModuleSuppressed = """
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [module: SuppressMessage("HexalithFrontComposer", "HFC1002", Scope = "module", Justification = "Consuming module")]

            namespace ConsumingNs
            {
                [Command]
                public sealed partial class ConsumingCommand : ExternalBaseNs.ExternalBaseCommand { }
            }
            """;

        ParseCommand(consumingModuleSuppressed, "ConsumingNs.ConsumingCommand", [baseRef], "ConsumingAssembly")
            .Diagnostics.ShouldNotContain(static d => d.Id == "HFC1002");

        const string consumingAssemblySuppressed = """
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [assembly: SuppressMessage("HexalithFrontComposer", "HFC1002", Scope = "module", Justification = "Consuming assembly")]

            namespace ConsumingNs
            {
                [Command]
                public sealed partial class ConsumingCommand : ExternalBaseNs.ExternalBaseCommand { }
            }
            """;

        ParseCommand(consumingAssemblySuppressed, "ConsumingNs.ConsumingCommand", [baseRef], "ConsumingAssembly")
            .Diagnostics.ShouldNotContain(static d => d.Id == "HFC1002");

        // 3. Malformed 1-argument SuppressMessageAttribute does not throw or suppress.
        const string malformedSuppressAttr = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace System.Diagnostics.CodeAnalysis
            {
                [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
                internal sealed class SuppressMessageAttribute : Attribute
                {
                    public SuppressMessageAttribute(string category) { }
                    public string? Justification { get; set; }
                }
            }

            namespace MalformedSuppressNs
            {
                [Projection]
                public sealed partial class MalformedProjection
                {
                    [System.Diagnostics.CodeAnalysis.SuppressMessage("HexalithFrontComposer", Justification = "Only one ctor arg")]
                    public object Payload { get; set; } = new();
                }
            }
            """;

        ParseProjection(malformedSuppressAttr, "MalformedSuppressNs.MalformedProjection")
            .Diagnostics.ShouldContain(static d => d.Id == "HFC1002");

        // 4. Scope="module" with empty, whitespace, module-name, assembly-name, and mismatched targets.
        foreach ((string? targetLiteral, bool shouldSuppress) in new (string?, bool)[]
        {
            ("null", true),
            ("\"\"", true),
            ("\"   \"", true),
            ("\"ModuleTargetAssembly.dll\"", true),
            ("\"ModuleTargetAssembly\"", true),
            ("\"OtherModuleName\"", false),
        })
        {
            string moduleTargetSource = $$"""
                using System.Diagnostics.CodeAnalysis;
                using Hexalith.FrontComposer.Contracts.Attributes;

                [assembly: SuppressMessage("HexalithFrontComposer", "HFC1002", Scope = "module", Target = {{targetLiteral}}, Justification = "Module target check")]

                namespace ModuleTargetNs
                {
                    [Projection]
                    public sealed partial class TargetProjection
                    {
                        public object Payload { get; set; } = new();
                    }
                }
                """;

            ParseResult targetResult = ParseProjection(
                moduleTargetSource,
                "ModuleTargetNs.TargetProjection",
                assemblyName: "ModuleTargetAssembly");
            if (shouldSuppress)
            {
                targetResult.Diagnostics.ShouldNotContain(static d => d.Id == "HFC1002");
            }
            else
            {
                targetResult.Diagnostics.ShouldContain(static d => d.Id == "HFC1002");
            }
        }

        // 5. Inherited command property with assembly-level Scope="type", "namespace", and "namespaceanddescendants" targeting derived context.
        foreach ((string scope, string target, bool shouldSuppress) in new (string, string, bool)[]
        {
            ("type", "~T:OuterNs.DerivedNs.DerivedCommand", true),
            ("type", "~T:OtherNs.OtherCommand", false),
            ("namespace", "~N:OuterNs.DerivedNs", true),
            ("namespace", "~N:OtherNs", false),
            ("namespaceanddescendants", "~N:OuterNs", true),
            ("namespaceanddescendants", "~N:OtherNs", false),
        })
        {
            string scopedDerivedSource = $$"""
                using System.Diagnostics.CodeAnalysis;
                using Hexalith.FrontComposer.Contracts.Attributes;

                [assembly: SuppressMessage("HexalithFrontComposer", "HFC1002", Scope = "{{scope}}", Target = "{{target}}", Justification = "Derived context scope")]

                namespace BaseRootNs
                {
                    public abstract class BaseCommand
                    {
                        public object Payload { get; set; } = new();
                    }
                }

                namespace OuterNs.DerivedNs
                {
                    [Command]
                    public sealed partial class DerivedCommand : BaseRootNs.BaseCommand { }
                }
                """;

            CommandParseResult scopedResult = ParseCommand(scopedDerivedSource, "OuterNs.DerivedNs.DerivedCommand");
            if (shouldSuppress)
            {
                scopedResult.Diagnostics.ShouldNotContain(static d => d.Id == "HFC1002");
            }
            else
            {
                scopedResult.Diagnostics.ShouldContain(static d => d.Id == "HFC1002");
            }
        }

        // 6. Global-namespace projection must never match Scope="namespace" targeting "<global namespace>".
        const string globalNamespaceSource = """
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            [assembly: SuppressMessage("HexalithFrontComposer", "HFC1002", Scope = "namespace", Target = "<global namespace>", Justification = "Global namespace check")]

            [Projection]
            public sealed partial class GlobalProjection
            {
                public object Payload { get; set; } = new();
            }
            """;

        ParseProjection(globalNamespaceSource, "GlobalProjection")
            .Diagnostics.ShouldContain(static d => d.Id == "HFC1002");
    }

    private static ParseResult ParseProjection(string source, string metadataName, string assemblyName = "TestAssembly")
    {
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source, assemblyName: assemblyName);
        INamedTypeSymbol symbol = compilation.GetTypeByMetadataName(metadataName).ShouldNotBeNull();
        SyntaxNode node = symbol.DeclaringSyntaxReferences.Single().GetSyntax(TestContext.Current.CancellationToken);
        return AttributeParser.Parse(symbol, node, compilation, TestContext.Current.CancellationToken);
    }

    private static CommandParseResult ParseCommand(
        string source,
        string metadataName,
        IEnumerable<MetadataReference>? additionalReferences = null,
        string assemblyName = "TestAssembly")
    {
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(
            source,
            additionalReferences: additionalReferences,
            assemblyName: assemblyName);
        INamedTypeSymbol symbol = compilation.GetTypeByMetadataName(metadataName).ShouldNotBeNull();
        SyntaxNode node = symbol.DeclaringSyntaxReferences.Single().GetSyntax(TestContext.Current.CancellationToken);
        return CommandParser.Parse(symbol, node, compilation, TestContext.Current.CancellationToken);
    }

    private static PortableExecutableReference EmitMetadataReference(CSharpCompilation compilation)
    {
        using MemoryStream stream = new();
        Microsoft.CodeAnalysis.Emit.EmitResult emitResult = compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);
        emitResult.Success.ShouldBeTrue(string.Join("\n", emitResult.Diagnostics));
        stream.Position = 0;
        return MetadataReference.CreateFromStream(stream);
    }

    private static GeneratorDriverRunResult RunTemplateGenerator(int expectedContractVersion)
    {
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            using Hexalith.FrontComposer.Contracts.Rendering;
            using Microsoft.AspNetCore.Components;

            namespace RegressionTemplateFixtures;

            [Projection]
            public partial class SampleProjection
            {
                public int Count { get; set; }
            }

            [ProjectionTemplate(typeof(SampleProjection), {{expectedContractVersion.ToString(CultureInfo.InvariantCulture)}})]
            public partial class SampleTemplate : ComponentBase
            {
                [Parameter]
                public ProjectionTemplateContext<SampleProjection> Context { get; set; } = default!;
            }
            """;

        CancellationToken ct = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());
        driver = driver.RunGenerators(compilation, ct);
        return driver.GetRunResult();
    }

    private static void VerifyHashParticipation(EnumDisplayNameEntry[] values)
    {
        values.Skip(1).All(v => !values[0].Equals(v)).ShouldBeTrue();
        CountingEntryComparer comparer = new();
        HashSet<EnumDisplayNameEntry> set = new(comparer);
        foreach (EnumDisplayNameEntry value in values)
        {
            set.Add(value).ShouldBeTrue();
        }

        set.Count.ShouldBe(values.Length);
        long completePairwiseScan = (long)values.Length * (values.Length - 1) / 2;
        comparer.Probes.ShouldBeLessThan(completePairwiseScan);
    }

    private sealed class CountingEntryComparer : IEqualityComparer<EnumDisplayNameEntry>
    {
        public long Probes { get; private set; }

        public bool Equals(EnumDisplayNameEntry? x, EnumDisplayNameEntry? y)
        {
            Probes++;
            return EqualityComparer<EnumDisplayNameEntry>.Default.Equals(x, y);
        }

        public int GetHashCode(EnumDisplayNameEntry obj) => obj.GetHashCode();
    }
}
