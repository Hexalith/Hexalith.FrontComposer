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
                    "HexalithFrontComposer",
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
                    "HexalithFrontComposer",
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
    [InlineData("property", "SuppressMessage", "HexalithFrontComposer", null)]
    [InlineData("property", "UnconditionalSuppressMessage", "HexalithFrontComposer", "")]
    [InlineData("property", "SuppressMessage", "HexalithFrontComposer", "   ")]
    [InlineData("property", "SuppressMessage", "UnrelatedCategory", "Intentional fixture field.")]
    [InlineData("property", "UnconditionalSuppressMessage", "hexalithfrontcomposer", "Intentional fixture field.")]
    [InlineData("type", "SuppressMessage", "HexalithFrontComposer", "   ")]
    [InlineData("type", "UnconditionalSuppressMessage", "UnrelatedCategory", "Intentional fixture field.")]
    [InlineData("assembly", "SuppressMessage", "UnrelatedCategory", "Intentional fixture field.")]
    [InlineData("assembly", "UnconditionalSuppressMessage", "HexalithFrontComposer", "   ")]
    public void InvalidHfc1002SuppressionRetainsTheWarning(
        string scope,
        string attribute,
        string category,
        string? justification)
    {
        string rationale = justification is null ? string.Empty : $", Justification = \"{justification}\"";
        string arguments = $"\"{category}\", \"HFC1002\"{rationale}";
        string assemblyAttribute = scope == "assembly"
            ? $"[assembly: {attribute}({arguments}, Scope = \"member\", Target = \"~P:TestDomain.SuppressionProjection.Payload\")]"
            : string.Empty;
        string typeAttribute = scope == "type" ? $"[{attribute}({arguments})]" : string.Empty;
        string propertyAttribute = scope == "property" ? $"[{attribute}({arguments})]" : string.Empty;
        string source = $$"""
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            {{assemblyAttribute}}

            namespace TestDomain;

            [Projection]
            {{typeAttribute}}
            public partial class SuppressionProjection
            {
                {{propertyAttribute}}
                public object Payload { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        Diagnostic diagnostic = driver.GetRunResult().Diagnostics.Single(diagnostic => diagnostic.Id == "HFC1002");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'Payload'");
    }

    [Fact]
    [Trait("Category", "MutationErrorRegression")]
    public void Parse_TypeLevelSuppressMessageForHfc1002_StillReportsHFC1002() {
        const string source = """
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            [SuppressMessage(
                "HexalithFrontComposer",
                "HFC1002:Unsupported field type",
                Justification = "All unsupported fields in this fixture are intentional.")]
            public partial class TypeLevelHfc1002FixtureProjection
            {
                public Dictionary<string, string> Suppressed { get; set; } = new();
            }

            [Projection]
            public partial class UnrelatedFixtureProjection
            {
                public Dictionary<string, string> StillReported { get; set; } = new();
            }
            """;
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
        Diagnostic[] diagnostics = driver.GetRunResult().Diagnostics.Where(diagnostic => diagnostic.Id == "HFC1002").ToArray();

        diagnostics.Length.ShouldBe(1);
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("StillReported");
    }

    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData("SuppressMessage", "member", "~P:TestDomain.GlobalSuppressionProjection.Targeted", 2)]
    [InlineData("UnconditionalSuppressMessage", "member", "P:TestDomain.GlobalSuppressionProjection.Targeted", 2)]
    [InlineData("UnconditionalSuppressMessage", "TYPE", "~T:TestDomain.GlobalSuppressionProjection", 1)]
    [InlineData("SuppressMessage", "member", "~P:TestDomain.GlobalSuppressionProjection.targeted", 3)]
    [InlineData("SuppressMessage", "type", "~P:TestDomain.GlobalSuppressionProjection.Targeted", 3)]
    [InlineData("SuppressMessage", "module", null, 3)]
    public void AssemblySuppressionMatchesOnlyExactTargets(
        string attribute,
        string scope,
        string? target,
        int expectedCount)
    {
        const string projections = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace TestDomain;

            [Projection]
            public partial class GlobalSuppressionProjection
            {
                public object Targeted { get; set; } = new();
                public object Sibling { get; set; } = new();
            }

            [Projection]
            public partial class UnrelatedFixtureProjection
            {
                public object Unrelated { get; set; } = new();
            }
            """;
        string targetArgument = target is null ? "null" : $"\"{target}\"";
        SyntaxTree globalSuppressions = CSharpSyntaxTree.ParseText(
            $$"""
            using System.Diagnostics.CodeAnalysis;

            [assembly: {{attribute}}("HexalithFrontComposer", "HFC1002:Unsupported field type",
                Scope = "{{scope}}", Target = {{targetArgument}}, Justification = "Intentional fixture field.")]
            """,
            path: "GlobalSuppressions.cs",
            cancellationToken: TestContext.Current.CancellationToken);
        CSharpCompilation compilation = CompilationHelper.CreateCompilation(projections);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator());

        driver = driver.RunGenerators(compilation, cancellationToken);
        GetWarnings(driver).Length.ShouldBe(3);

        driver = driver.RunGenerators(compilation.AddSyntaxTrees(globalSuppressions), cancellationToken);
        string[] warnings = GetWarnings(driver);
        warnings.Length.ShouldBe(expectedCount);
        warnings.ShouldContain(message => message.Contains("'Unrelated'", StringComparison.Ordinal));
        if (expectedCount == 2)
        {
            warnings.ShouldContain(message => message.Contains("'Sibling'", StringComparison.Ordinal));
        }

        driver = driver.RunGenerators(compilation, cancellationToken);
        GetWarnings(driver).Length.ShouldBe(3);

        static string[] GetWarnings(GeneratorDriver driver) =>
            driver.GetRunResult().Diagnostics
                .Where(diagnostic => diagnostic.Id == "HFC1002")
                .Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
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
