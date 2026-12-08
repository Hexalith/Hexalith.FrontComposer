using System.Reflection;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Schema;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

/// <summary>
/// Verifies that <see cref="SchemaNegotiationRuntimeGate"/> narrows structured schema failure
/// mapping to <see cref="SchemaFailureCategory"/> so non-schema categories such as
/// <see cref="FrontComposerMcpFailureCategory.DownstreamFailed"/> cannot trigger a runtime throw
/// path (DW-1371).
/// </summary>
public sealed class SchemaNegotiationRuntimeGateFailureMappingTests
{
    private static readonly HashSet<FrontComposerMcpFailureCategory> ExpectedSchemaCategories =
    [
        FrontComposerMcpFailureCategory.SchemaMismatch,
        FrontComposerMcpFailureCategory.UnknownSchemaBaseline,
        FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm,
        FrontComposerMcpFailureCategory.UnsupportedSchema,
        FrontComposerMcpFailureCategory.SchemaIntegrityMismatch,
    ];

    /// <summary>
    /// Verifies each of the five closed schema failure categories maps to its exact wire category,
    /// agent taxonomy, docs code, and retry/refresh flags.
    /// </summary>
    /// <param name="category">The wire-level schema failure category.</param>
    /// <param name="expectedAgentCategory">The expected structured payload agent category.</param>
    /// <param name="expectedDocsCode">The expected structured payload documentation code.</param>
    [Theory]
    [InlineData(FrontComposerMcpFailureCategory.SchemaMismatch, "schema-mismatch", "HFC-SCHEMA-MISMATCH")]
    [InlineData(FrontComposerMcpFailureCategory.UnknownSchemaBaseline, "schema-unavailable", "HFC-SCHEMA-UNKNOWN-BASELINE")]
    [InlineData(FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm, "unsupported-schema-fingerprint", "HFC-SCHEMA-UNSUPPORTED-ALGORITHM")]
    [InlineData(FrontComposerMcpFailureCategory.UnsupportedSchema, "unsupported-schema-version", "HFC-SCHEMA-UNSUPPORTED-VERSION")]
    [InlineData(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch, "schema-unavailable", "HFC-SCHEMA-INTEGRITY-MISMATCH")]
    public void ToStructuredFailureMatchesExpectedContractForAllFiveSchemaCategories(
        FrontComposerMcpFailureCategory category,
        string expectedAgentCategory,
        string expectedDocsCode)
    {
        SchemaNegotiationRuntimeGate.TryAsSchemaFailureCategory(category, out SchemaFailureCategory narrowed)
            .ShouldBeTrue();
        SchemaNegotiationRuntimeGate.ToFailureCategory(narrowed).ShouldBe(category);

        FrontComposerMcpResult result = SchemaNegotiationRuntimeGate.ToStructuredFailure(narrowed);
        JsonObject payload = SchemaNegotiationRuntimeGate.BuildStructuredFailure(narrowed);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(category);
        result.Text.ShouldNotBeNullOrWhiteSpace();
        _ = result.StructuredContent.ShouldNotBeNull();

        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe(expectedAgentCategory);
        result.StructuredContent!["message"]!.GetValue<string>().ShouldBe(result.Text);
        result.StructuredContent!["docsCode"]!.GetValue<string>().ShouldBe(expectedDocsCode);
        result.StructuredContent!["retryable"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!["refreshResources"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!["isHiddenEquivalent"]!.GetValue<bool>().ShouldBeFalse();

        payload.ToJsonString().ShouldBe(result.StructuredContent.ToJsonString());
    }

    /// <summary>
    /// Verifies every defined <see cref="SchemaFailureCategory"/> member maps without throwing and
    /// round-trips cleanly through <see cref="FrontComposerMcpFailureCategory"/>.
    /// </summary>
    [Fact]
    public void EveryDefinedSchemaFailureCategoryMapsAndRoundTripsWithoutThrowing()
    {
        SchemaFailureCategory[] defined = Enum.GetValues<SchemaFailureCategory>();
        defined.Length.ShouldBe(ExpectedSchemaCategories.Count);

        foreach (SchemaFailureCategory schemaCategory in defined)
        {
            FrontComposerMcpFailureCategory wireCategory = SchemaNegotiationRuntimeGate.ToFailureCategory(schemaCategory);
            ExpectedSchemaCategories.ShouldContain(wireCategory);

            SchemaNegotiationRuntimeGate.TryAsSchemaFailureCategory(wireCategory, out SchemaFailureCategory roundTripped)
                .ShouldBeTrue();
            roundTripped.ShouldBe(schemaCategory);

            FrontComposerMcpResult result = SchemaNegotiationRuntimeGate.ToStructuredFailure(schemaCategory);
            JsonObject payload = SchemaNegotiationRuntimeGate.BuildStructuredFailure(schemaCategory);

            result.IsError.ShouldBeTrue();
            result.Category.ShouldBe(wireCategory);
            _ = result.StructuredContent.ShouldNotBeNull();
            payload.ToJsonString().ShouldBe(result.StructuredContent!.ToJsonString());
        }
    }

    /// <summary>
    /// Verifies that the non-throwing Try helpers classify every
    /// <see cref="FrontComposerMcpFailureCategory"/> cleanly and return <see langword="false"/>
    /// without throwing for all non-schema categories, including
    /// <see cref="FrontComposerMcpFailureCategory.DownstreamFailed"/>.
    /// </summary>
    [Fact]
    public void TryHelpersReturnFalseWithoutThrowingForAllNonSchemaCategories()
    {
        foreach (FrontComposerMcpFailureCategory category in Enum.GetValues<FrontComposerMcpFailureCategory>())
        {
            bool expectedMatch = ExpectedSchemaCategories.Contains(category);

            bool narrowedOk = SchemaNegotiationRuntimeGate.TryAsSchemaFailureCategory(category, out SchemaFailureCategory narrowed);
            bool resultOk = SchemaNegotiationRuntimeGate.TryToStructuredFailure(category, out FrontComposerMcpResult? result);
            bool payloadOk = SchemaNegotiationRuntimeGate.TryBuildStructuredFailure(category, out JsonObject? payload);

            narrowedOk.ShouldBe(expectedMatch, $"Category {category} mismatch in TryAsSchemaFailureCategory.");
            resultOk.ShouldBe(expectedMatch, $"Category {category} mismatch in TryToStructuredFailure.");
            payloadOk.ShouldBe(expectedMatch, $"Category {category} mismatch in TryBuildStructuredFailure.");

            if (expectedMatch)
            {
                SchemaNegotiationRuntimeGate.ToFailureCategory(narrowed).ShouldBe(category);
                _ = result.ShouldNotBeNull();
                result!.Category.ShouldBe(category);
                _ = payload.ShouldNotBeNull();
                payload!.ToJsonString().ShouldBe(result.StructuredContent!.ToJsonString());
            }
            else
            {
                narrowed.ShouldBe(default(SchemaFailureCategory));
                result.ShouldBeNull();
                payload.ShouldBeNull();
            }
        }
    }

    /// <summary>
    /// Verifies at the reflection boundary that <c>MapSchemaFailureStrict</c> is removed and that
    /// <see cref="SchemaNegotiationRuntimeGate.ToStructuredFailure(SchemaFailureCategory)"/> and
    /// <see cref="SchemaNegotiationRuntimeGate.BuildStructuredFailure(SchemaFailureCategory)"/>
    /// accept only <see cref="SchemaFailureCategory"/>, preventing compile-time calls with
    /// <see cref="FrontComposerMcpFailureCategory"/>.
    /// </summary>
    [Fact]
    public void StructuredFailureMethodsAcceptOnlyClosedSchemaFailureCategory()
    {
        Type gateType = typeof(SchemaNegotiationRuntimeGate);
        const BindingFlags AllStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        gateType.GetMethod("MapSchemaFailureStrict", AllStatic).ShouldBeNull();

        MethodInfo[] toStructuredOverloads = [.. gateType.GetMethods(AllStatic)
            .Where(static m => string.Equals(m.Name, nameof(SchemaNegotiationRuntimeGate.ToStructuredFailure), StringComparison.Ordinal))];
        MethodInfo toStructured = toStructuredOverloads.ShouldHaveSingleItem();
        toStructured.GetParameters().ShouldHaveSingleItem().ParameterType.ShouldBe(typeof(SchemaFailureCategory));

        MethodInfo[] buildStructuredOverloads = [.. gateType.GetMethods(AllStatic)
            .Where(static m => string.Equals(m.Name, nameof(SchemaNegotiationRuntimeGate.BuildStructuredFailure), StringComparison.Ordinal))];
        MethodInfo buildStructured = buildStructuredOverloads.ShouldHaveSingleItem();
        buildStructured.GetParameters().ShouldHaveSingleItem().ParameterType.ShouldBe(typeof(SchemaFailureCategory));
    }

    /// <summary>
    /// Verifies an out-of-range integer cast to <see cref="SchemaFailureCategory"/> fails fast
    /// with <see cref="ArgumentOutOfRangeException"/> instead of emitting an invalid wire enum.
    /// </summary>
    [Fact]
    public void UndefinedSchemaFailureCategoryCastThrowsArgumentOutOfRangeException()
    {
        const SchemaFailureCategory Invalid = (SchemaFailureCategory)999;

        _ = Should.Throw<ArgumentOutOfRangeException>(() => SchemaNegotiationRuntimeGate.ToFailureCategory(Invalid));
        _ = Should.Throw<ArgumentOutOfRangeException>(() => SchemaNegotiationRuntimeGate.ToStructuredFailure(Invalid));
        _ = Should.Throw<ArgumentOutOfRangeException>(() => SchemaNegotiationRuntimeGate.BuildStructuredFailure(Invalid));
    }

    /// <summary>
    /// Verifies that the structured agent taxonomy and remediation flags emitted by
    /// <see cref="SchemaNegotiationRuntimeGate"/> match
    /// <see cref="FrontComposerMcpProjectionFailureMapper"/> for all five schema failure categories.
    /// </summary>
    [Fact]
    public void SchemaFailureMappingMatchesProjectionFailureMapperParity()
    {
        foreach (SchemaFailureCategory schemaCategory in Enum.GetValues<SchemaFailureCategory>())
        {
            FrontComposerMcpFailureCategory wireCategory = SchemaNegotiationRuntimeGate.ToFailureCategory(schemaCategory);
            FrontComposerMcpResult commandResult = SchemaNegotiationRuntimeGate.ToStructuredFailure(schemaCategory);
            FrontComposerMcpResult projectionResult = FrontComposerMcpProjectionFailureMapper.ToResult(wireCategory);

            commandResult.Category.ShouldBe(projectionResult.Category);
            commandResult.StructuredContent!["category"]!.GetValue<string>()
                .ShouldBe(projectionResult.StructuredContent!["category"]!.GetValue<string>());
            commandResult.StructuredContent!["retryable"]!.GetValue<bool>()
                .ShouldBe(projectionResult.StructuredContent!["retryable"]!.GetValue<bool>());
            commandResult.StructuredContent!["refreshResources"]!.GetValue<bool>()
                .ShouldBe(projectionResult.StructuredContent!["refreshResources"]!.GetValue<bool>());
            commandResult.StructuredContent!["isHiddenEquivalent"]!.GetValue<bool>()
                .ShouldBe(projectionResult.StructuredContent!["isHiddenEquivalent"]!.GetValue<bool>());
        }
    }
}
