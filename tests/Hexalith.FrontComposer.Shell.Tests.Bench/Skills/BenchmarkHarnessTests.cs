using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Bench.Skills;

[Trait("Category", "Performance")]
public sealed class BenchmarkHarnessTests {
    private static readonly string RunCorpusHash = SkillBenchmarkPromptSet.LoadEmbeddedV1().ComputeCorpusHash();
    private const string ApprovedCorpusHash = "e2da6c611638d71ca8f72345ccdbbec68c926e4fe21bc2c151f9bcf9ab058c71";

    private static readonly string[] ExpectedInternalBenchmarkTypeNames = [
        "SkillBenchmarkJsonContext",
        "SkillBenchmarkPromptDto",
        "SkillBenchmarkPromptSetDto",
    ];
    private static readonly string[] BenchmarkTypeNames = [
        "SkillBenchmarkPrompt",
        "SkillBenchmarkPromptSet",
        "SkillBenchmarkModelConfig",
        "SkillBenchmarkCacheKey",
        "SkillBenchmarkCachePolicy",
        "SkillBenchmarkRedactionStatus",
        "SkillBenchmarkResult",
        "SkillBenchmarkEvidenceStatus",
        "SkillBenchmarkBudgetStatus",
        "SkillBenchmarkBaselineWriteDecision",
        "SkillBenchmarkGateStatus",
        "SkillBenchmarkProviderCapabilities",
        "SkillBenchmarkProviderRequest",
        "SkillBenchmarkBudgetState",
        "SkillBenchmarkGateResult",
        "SkillBenchmarkBaselineArtifact",
        "SkillBenchmarkDeterminismPolicy",
        "SkillBenchmarkBudgetPolicy",
        "SkillBenchmarkBaselinePolicy",
        "SkillBenchmarkGate",
        "SkillBenchmarkEvidencePath",
        "SkillBenchmarkSummarySanitizer",
        "SkillBenchmarkArtifactBuildResult",
        "SkillBenchmarkArtifactWriter",
        "SkillBenchmarkScore",
        "SkillBenchmarkOfflineScorer",
        "SkillBenchmarkPromptSetDto",
        "SkillBenchmarkPromptDto",
        "SkillBenchmarkJsonContext",
    ];

    [Fact]
    public void PromptSet_LoadsTwentyV1PromptsWithDeterministicIds() {
        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        Assembly assembly = typeof(SkillBenchmarkPromptSet).Assembly;

        promptSet.Prompts.Count.ShouldBe(20);
        promptSet.Prompts.Select(p => p.Id).ShouldBe(promptSet.Prompts.Select(p => p.Id).Order(StringComparer.Ordinal));
        promptSet.Prompts.ShouldAllBe(p => p.ExpectedShape.Count > 0);
        assembly.ShouldBe(typeof(BenchmarkHarnessTests).Assembly);
        Type[] benchmarkTypes = BenchmarkTypeNames
            .Select(name => assembly.GetType("Hexalith.FrontComposer.Mcp.Skills." + name, throwOnError: true)!)
            .ToArray();
        benchmarkTypes.Length.ShouldBe(29);
        benchmarkTypes.Count(type => type.IsPublic).ShouldBe(26);
        benchmarkTypes.Where(type => !type.IsPublic).Select(type => type.Name).Order(StringComparer.Ordinal).ShouldBe(
            ExpectedInternalBenchmarkTypeNames);
        assembly.GetManifestResourceNames().ShouldContain(
            "Hexalith.FrontComposer.Mcp.Skills.benchmark-prompts.v1.prompt-set.json");
    }

    [Fact]
    public void CacheKey_ChangesWhenContractInputsChange() {
        SkillBenchmarkPrompt prompt = SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts[0];
        var config = new SkillBenchmarkModelConfig("provider", "model", Temperature: 0, Seed: 123, TimeoutSeconds: 60, RetryCount: 0);

        var first = SkillBenchmarkCacheKey.Create(
            prompt,
            "1.0.0",
            "1.0.0",
            config,
            "scorer-v1",
            "validator-v1",
            "redaction-v1");
        var second = SkillBenchmarkCacheKey.Create(
            prompt with { Text = prompt.Text + " changed" },
            "1.0.0",
            "1.0.0",
            config,
            "scorer-v1",
            "validator-v1",
            "redaction-v1");

        var equivalent = SkillBenchmarkCacheKey.Create(
            prompt with { ExpectedShape = [.. prompt.ExpectedShape] }, "1.0.0", "1.0.0", config with { },
            "scorer-v1", "validator-v1", "redaction-v1");
        SkillBenchmarkCachePolicy.CanReuse(first, equivalent).ShouldBeTrue();
        SkillBenchmarkCachePolicy.CacheMissReason(first, equivalent).ShouldBeEmpty();

        first.Value.ShouldNotBe(second.Value);
        SkillBenchmarkCachePolicy.CanReuse(first, second).ShouldBeFalse();
        SkillBenchmarkCachePolicy.CacheMissReason(first, second).ShouldBe("contract-input-changed");
    }

    [Fact]
    public void CacheKey_ChangesWhenExpectedShapeChanges() {
        // P-4: the cache key must include the prompt's full ExpectedShape. A change to the
        // structural acceptance criteria should invalidate cached pass results from before the
        // criteria tightened.
        SkillBenchmarkPrompt prompt = SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts[0];
        var config = new SkillBenchmarkModelConfig("provider", "model", Temperature: 0, Seed: 123, TimeoutSeconds: 60, RetryCount: 0);

        var first = SkillBenchmarkCacheKey.Create(
            prompt,
            "1.0.0",
            "1.0.0",
            config,
            "scorer-v1",
            "validator-v1",
            "redaction-v1");
        var second = SkillBenchmarkCacheKey.Create(
            prompt with { ExpectedShape = [.. prompt.ExpectedShape, "new-acceptance-criterion"] },
            "1.0.0",
            "1.0.0",
            config,
            "scorer-v1",
            "validator-v1",
            "redaction-v1");

        first.Value.ShouldNotBe(second.Value);
    }

    [Fact]
    public void CacheKey_ChangesWhenSeedChangesEvenIfOtherwiseEqual() {
        // P-4 follow-up: nullable Seed must explicitly participate in the canonical hash so a
        // null vs Some(123) flip produces a cache-miss.
        SkillBenchmarkPrompt prompt = SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts[0];
        var configA = new SkillBenchmarkModelConfig("provider", "model", Temperature: 0, Seed: null, TimeoutSeconds: 60, RetryCount: 0);
        SkillBenchmarkModelConfig configB = configA with { Seed = 123 };

        var first = SkillBenchmarkCacheKey.Create(prompt, "1.0.0", "1.0.0", configA, "scorer-v1", "validator-v1", "redaction-v1");
        var second = SkillBenchmarkCacheKey.Create(prompt, "1.0.0", "1.0.0", configB, "scorer-v1", "validator-v1", "redaction-v1");

        first.Value.ShouldNotBe(second.Value);
    }

    [Fact]
    public void ResultPersistence_BlocksWhenRedactionFails() {
        SkillBenchmarkResult result = WithProviderMetadata(new SkillBenchmarkResult(
            PromptId: "p01",
            FrameworkVersion: "1.0.0",
            CorpusVersion: "1.0.0",
            ModelId: "model",
            ProviderConfigHash: ProviderConfig().ConfigHash(),
            ScorerVersion: "scorer-v1",
            ValidatorVersion: "validator-v1",
            CompileSucceeded: false,
            ValidatorSucceeded: false,
            FailureCategory: GeneratedCodeFailureCategory.Unknown,
            RedactionStatus: SkillBenchmarkRedactionStatus.Failed,
            GeneratedArtifactToken: "artifact:one",
            SanitizedDiagnostics: ["diagnostic"]));

        SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeFalse();
        SkillBenchmarkArtifactWriter.TryBuildArtifact(result).Diagnostics.ShouldContain(SkillBenchmarkArtifactWriter.RedactionFailedDiagnostic);
    }

    [Fact]
    public void ResultPersistence_BlocksWhenSanitizedDiagnosticsContainRawLocalPath() {
        // P-15: even when the caller asserts redaction passed, persistence is blocked when the
        // sanitized diagnostics still contain raw filesystem paths. This prevents a producer
        // bug from leaking through the persistence gate.
        SkillBenchmarkResult result = WithProviderMetadata(new SkillBenchmarkResult(
            PromptId: "p01",
            FrameworkVersion: "1.0.0",
            CorpusVersion: "1.0.0",
            ModelId: "model",
            ProviderConfigHash: ProviderConfig().ConfigHash(),
            ScorerVersion: "scorer-v1",
            ValidatorVersion: "validator-v1",
            CompileSucceeded: false,
            ValidatorSucceeded: false,
            FailureCategory: GeneratedCodeFailureCategory.Unknown,
            RedactionStatus: SkillBenchmarkRedactionStatus.Passed,
            GeneratedArtifactToken: "artifact:one",
            SanitizedDiagnostics: ["error in C:\\Users\\jpiquot\\repo\\Bad.cs"]));

        SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeFalse();
        SkillBenchmarkArtifactWriter.TryBuildArtifact(result).Diagnostics.ShouldContain(SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic);
    }

    [Fact]
    public void ResultPersistence_PersistsWhenRedactionPassedAndSanitizationLooksClean() {
        SkillBenchmarkResult result = WithProviderMetadata(new SkillBenchmarkResult(
            PromptId: "p01",
            FrameworkVersion: "1.0.0",
            CorpusVersion: "1.0.0",
            ModelId: "model",
            ProviderConfigHash: ProviderConfig().ConfigHash(),
            ScorerVersion: "scorer-v1",
            ValidatorVersion: "validator-v1",
            CompileSucceeded: true,
            ValidatorSucceeded: true,
            FailureCategory: GeneratedCodeFailureCategory.None,
            RedactionStatus: SkillBenchmarkRedactionStatus.Passed,
            GeneratedArtifactToken: "artifact:abcd",
            SanitizedDiagnostics: ["validator-passed", "compile-succeeded"]));

        SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeTrue();
        SkillBenchmarkArtifactBuildResult artifact = SkillBenchmarkArtifactWriter.TryBuildArtifact(result);
        artifact.CanPersist.ShouldBeTrue();
        artifact.ArtifactJson.ShouldNotBeNullOrEmpty();
        artifact.ArtifactJson!.ShouldContain("\"PromptId\":\"p01\"");
    }

    /// <summary>Checks every scalar string emitted by the benchmark result JSON contract.</summary>
    /// <param name="unsafeText">The text to put in each serialized string field.</param>
    /// <param name="expectedDiagnostic">The diagnostic for rejected evidence.</param>
    [Theory]
    [InlineData("/private/build/fixture.cs", SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic)]
    [InlineData("/fixture.cs", SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic)]
    [InlineData(@"\\server\share\fixture.cs", SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic)]
    [InlineData("variant|/fixture.cs", SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic)]
    [InlineData(@"variant|\\server\share\fixture.cs", SkillBenchmarkArtifactWriter.SanitizationShapeDiagnostic)]
    [InlineData("tenantId=fixture", SkillBenchmarkArtifactWriter.UnsafeSummaryDiagnostic)]
    public void ResultPersistenceRejectsUnsafeTextInEverySerializedStringField(string unsafeText, string expectedDiagnostic)
    {
        SkillBenchmarkResult clean = BenchmarkResultFor("p01", passed: true);
        JsonObject artifact = JsonSerializer.SerializeToNode(clean, SkillBenchmarkJsonContext.Default.SkillBenchmarkResult)!.AsObject();
        string[] stringFields = [.. artifact.Where(field => field.Value?.GetValueKind() == JsonValueKind.String)
            .Select(field => field.Key)];
        stringFields.ShouldContain(nameof(SkillBenchmarkResult.ProviderFingerprint));

        foreach (string field in stringFields)
        {
            JsonObject candidate = artifact.DeepClone().AsObject();
            candidate[field] = unsafeText;
            SkillBenchmarkResult result = candidate.Deserialize(SkillBenchmarkJsonContext.Default.SkillBenchmarkResult)!;

            SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeFalse($"Unsafe evidence field: {field}");
            SkillBenchmarkArtifactBuildResult rejected = SkillBenchmarkArtifactWriter.TryBuildArtifact(result);
            rejected.CanPersist.ShouldBeFalse();
            rejected.ArtifactJson.ShouldBeNull();
            rejected.Diagnostics.ShouldBe([expectedDiagnostic]);
        }
    }

    /// <summary>Preserves clean metadata, including a literal table delimiter and a null fingerprint.</summary>
    [Fact]
    public void ResultPersistencePreservesCleanJsonWithNullProviderFingerprint()
    {
        SkillBenchmarkResult result = BenchmarkResultFor("p01", passed: true) with
        {
            ModelId = "provider/model|variant",
            ProviderFingerprint = null,
        };
        SkillBenchmarkArtifactBuildResult artifact = SkillBenchmarkArtifactWriter.TryBuildArtifact(result);

        SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeTrue();
        artifact.CanPersist.ShouldBeTrue();
        artifact.ArtifactJson.ShouldBe(JsonSerializer.Serialize(result, SkillBenchmarkJsonContext.Default.SkillBenchmarkResult));
    }

    [Fact]
    public void OfflineScorer_PicksHighestPriorityCategoryWhenMultipleAreReported() {
        // P-14: when multiple categories appear (e.g., PackageBoundary + TenantSpoofing), the
        // scorer reports the highest-priority one (TenantSpoofing) so security-relevant signals
        // dominate the score.
        SkillBenchmarkScore score = SkillBenchmarkOfflineScorer.Score(
            SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts[0],
            [
                new GeneratedCodeFile("Bad/Bad.csproj", "<Project><ItemGroup><PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.0\" /></ItemGroup></Project>"),
                new GeneratedCodeFile("Bad/SubmitCommand.cs", """
                    using Hexalith.FrontComposer.Contracts.Attributes;
                    namespace Bad;
                    [Command]
                    public partial class SubmitCommand { public string MessageId { get; set; } = ""; public string TenantId { get; set; } = ""; }
                    """),
            ]);

        score.Passed.ShouldBeFalse();
        score.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.TenantSpoofing);
    }

    [Fact]
    public void OfflineScorer_UsesStructuralValidatorCategories() {
        SkillBenchmarkScore score = SkillBenchmarkOfflineScorer.Score(
            SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts[0],
            [
                new GeneratedCodeFile("Bad/Bad.csproj", "<Project><PackageReference Include=\"Newtonsoft.Json\" /></Project>"),
            ]);

        score.Passed.ShouldBeFalse();
        score.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);
    }

    /// <summary>Verifies every v1 benchmark prompt passes offline scoring when its ExpectedShape is satisfied.</summary>
    [Fact]
    public void OfflineScorerPassesEveryV1PromptWhenExpectedShapeIsSatisfied()
    {
        SkillBenchmarkPromptSet promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();

        foreach (SkillBenchmarkPrompt prompt in promptSet.Prompts)
        {
            GeneratedCodeFile[] files = CreateValidContextForPrompt(prompt.Id);
            GeneratedBoundedContextValidator.Validate(files).IsValid.ShouldBeTrue($"Prompt {prompt.Id} fixture must pass structural validation.");

            SkillBenchmarkScore score = SkillBenchmarkOfflineScorer.Score(prompt, files);

            score.Passed.ShouldBeTrue($"Prompt {prompt.Id} failed with {score.FailureCategory}.");
            score.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.None);
        }
    }

    /// <summary>Verifies a generic structurally valid context fails prompts that require prompt-specific shape elements.</summary>
    /// <param name="promptId">The v1 benchmark prompt identifier.</param>
    /// <param name="expectedCategory">The expected failure category when the prompt-specific shape is absent.</param>
    [Theory]
    [InlineData("p02-action-queue", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData("p03-destructive-command", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData("p04-policy-command", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData("p09-lifecycle-flow", GeneratedCodeFailureCategory.ValidationShape)]
    [InlineData("p16-projection-badges", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData("p17-empty-state", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData("p20-migration-aware", GeneratedCodeFailureCategory.ValidationShape)]
    public void OfflineScorerRejectsGenericValidContextWhenPromptRequiresSpecificShape(
        string promptId,
        GeneratedCodeFailureCategory expectedCategory)
    {
        SkillBenchmarkPrompt prompt = SkillBenchmarkPromptSet.LoadEmbeddedV1().Prompts.Single(p => p.Id == promptId);
        GeneratedCodeFile[] genericContext = CreateGenericValidContext();
        GeneratedBoundedContextValidator.Validate(genericContext).IsValid.ShouldBeTrue();

        SkillBenchmarkScore score = SkillBenchmarkOfflineScorer.Score(prompt, genericContext);

        score.Passed.ShouldBeFalse($"Prompt {promptId} must not pass with a generic context.");
        score.FailureCategory.ShouldBe(expectedCategory);
    }

    /// <summary>Verifies prompt-specific boundary, token, overlay, and attribute-argument violations fail even when generic structural validation passes.</summary>
    [Fact]
    public void OfflineScorerRejectsShapeSpecificBoundaryViolationsOnStructurallyValidContext()
    {
        Dictionary<string, SkillBenchmarkPrompt> prompts = SkillBenchmarkPromptSet.LoadEmbeddedV1()
            .Prompts.ToDictionary(static prompt => prompt.Id, StringComparer.Ordinal);

        // p05 tenant-safe rejects auth token fields on commands even when TenantId/UserId are absent.
        GeneratedCodeFile[] tokenCommand = CreateGenericValidContext();
        tokenCommand[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [BoundedContext("Billing")]
            public partial class CreateInvoiceCommand
            {
                public string MessageId { get; set; } = "";
                public string AccessToken { get; set; } = "";
            }
            """);
        GeneratedBoundedContextValidator.Validate(tokenCommand).IsValid.ShouldBeTrue();
        SkillBenchmarkScore tokenScore = SkillBenchmarkOfflineScorer.Score(prompts["p05-tenant-safe-command"], tokenCommand);
        tokenScore.Passed.ShouldBeFalse();
        tokenScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.TenantSpoofing);

        // p09 lifecycle rejects comment-only references and commands missing MessageId.
        GeneratedCodeFile[] commentOnlyLifecycle = CreateGenericValidContext();
        commentOnlyLifecycle[5] = new GeneratedCodeFile("Billing.Tests/CreateInvoiceCommandTests.cs", """
            namespace Billing.Tests;
            public sealed class CreateInvoiceCommandTests
            {
                // CommandLifecycleState.Confirmed
                [Xunit.Fact]
                public void ValidatesInvoiceNumber()
                    => Xunit.Assert.True(new Billing.CreateInvoiceCommandValidator().IsValid(new() { InvoiceNumber = "42" }));
            }
            """);
        GeneratedBoundedContextValidator.Validate(commentOnlyLifecycle).IsValid.ShouldBeTrue();
        SkillBenchmarkScore commentLifecycleScore = SkillBenchmarkOfflineScorer.Score(prompts["p09-lifecycle-flow"], commentOnlyLifecycle);
        commentLifecycleScore.Passed.ShouldBeFalse();
        commentLifecycleScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.ValidationShape);

        GeneratedCodeFile[] missingMessageIdLifecycle = CreateValidContextForPrompt("p09-lifecycle-flow");
        missingMessageIdLifecycle[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [BoundedContext("Billing")]
            public partial class CreateInvoiceCommand { public string InvoiceNumber { get; set; } = ""; }
            """);
        GeneratedBoundedContextValidator.Validate(missingMessageIdLifecycle).IsValid.ShouldBeTrue();
        SkillBenchmarkScore missingMessageIdScore = SkillBenchmarkOfflineScorer.Score(prompts["p09-lifecycle-flow"], missingMessageIdLifecycle);
        missingMessageIdScore.Passed.ShouldBeFalse();
        missingMessageIdScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.ValidationShape);

        // p14 package-boundary requires a .csproj referencing an approved FrontComposer package.
        GeneratedCodeFile[] missingCsproj = [.. CreateGenericValidContext().Skip(1)];
        GeneratedBoundedContextValidator.Validate(missingCsproj).IsValid.ShouldBeTrue();
        SkillBenchmarkScore packageBoundaryScore = SkillBenchmarkOfflineScorer.Score(prompts["p14-package-boundary"], missingCsproj);
        packageBoundaryScore.Passed.ShouldBeFalse();
        packageBoundaryScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);

        // p18 no-direct-infrastructure rejects direct EventStore/Dapr SDK usage in authored C#.
        GeneratedCodeFile[] directEventStore = CreateGenericValidContext();
        directEventStore[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Hexalith.EventStore.Client;
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [BoundedContext("Billing")]
            public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
            """);
        GeneratedBoundedContextValidator.Validate(directEventStore).IsValid.ShouldBeTrue();
        SkillBenchmarkScore directInfraScore = SkillBenchmarkOfflineScorer.Score(prompts["p18-no-direct-eventstore"], directEventStore);
        directInfraScore.Passed.ShouldBeFalse();
        directInfraScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);

        // p19 framework-defaults rejects bundled team overlays in file paths or project items.
        GeneratedCodeFile[] bundledOverlayFile = [.. CreateGenericValidContext(), new GeneratedCodeFile("Billing/team-overlays/team.md", "# Overlay")];
        GeneratedBoundedContextValidator.Validate(bundledOverlayFile).IsValid.ShouldBeTrue();
        SkillBenchmarkScore overlayFileScore = SkillBenchmarkOfflineScorer.Score(prompts["p19-team-overlay-aware"], bundledOverlayFile);
        overlayFileScore.Passed.ShouldBeFalse();
        overlayFileScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);

        GeneratedCodeFile[] bundledOverlayCsproj = CreateGenericValidContext();
        bundledOverlayCsproj[0] = new GeneratedCodeFile("Billing/Billing.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" />
                <EmbeddedResource Include="team-overlay.md" />
              </ItemGroup>
            </Project>
            """);
        GeneratedBoundedContextValidator.Validate(bundledOverlayCsproj).IsValid.ShouldBeTrue();
        SkillBenchmarkScore overlayCsprojScore = SkillBenchmarkOfflineScorer.Score(prompts["p19-team-overlay-aware"], bundledOverlayCsproj);
        overlayCsprojScore.Passed.ShouldBeFalse();
        overlayCsprojScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);

        // Blank policy or empty-state CTA attribute arguments fail closed.
        GeneratedCodeFile[] blankPolicy = CreateGenericValidContext();
        blankPolicy[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [RequiresPolicy("   ")]
            public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
            """);
        GeneratedBoundedContextValidator.Validate(blankPolicy).IsValid.ShouldBeTrue();
        SkillBenchmarkScore blankPolicyScore = SkillBenchmarkOfflineScorer.Score(prompts["p04-policy-command"], blankPolicy);
        blankPolicyScore.Passed.ShouldBeFalse();
        blankPolicyScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.InvalidAttribute);

        GeneratedCodeFile[] blankCta = CreateGenericValidContext();
        blankCta[2] = new GeneratedCodeFile("Billing/InvoiceProjection.cs", """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Projection]
            [ProjectionEmptyStateCta("")]
            public partial class InvoiceProjection { public string InvoiceNumber { get; set; } = ""; }
            """);
        GeneratedBoundedContextValidator.Validate(blankCta).IsValid.ShouldBeTrue();
        SkillBenchmarkScore blankCtaScore = SkillBenchmarkOfflineScorer.Score(prompts["p17-empty-state"], blankCta);
        blankCtaScore.Passed.ShouldBeFalse();
        blankCtaScore.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.InvalidAttribute);
    }

    /// <summary>Verifies empty, blank, case-mismatched, or unrecognized ExpectedShape entries fail closed with Unknown.</summary>
    /// <param name="expectedShape">The invalid ExpectedShape token array to evaluate.</param>
    [Theory]
    [InlineData(new object[] { new string[0] })]
    [InlineData(new object[] { new string[] { "" } })]
    [InlineData(new object[] { new string[] { "   " } })]
    [InlineData(new object[] { new string[] { "command", "new-acceptance-criterion" } })]
    [InlineData(new object[] { new string[] { "COMMAND" } })]
    public void OfflineScorerFailsClosedForEmptyBlankOrUnrecognizedExpectedShape(string[] expectedShape)
    {
        GeneratedCodeFile[] validContext = CreateGenericValidContext();
        GeneratedBoundedContextValidator.Validate(validContext).IsValid.ShouldBeTrue();

        SkillBenchmarkPrompt prompt = new("p-custom", "Custom prompt", expectedShape);
        SkillBenchmarkScore score = SkillBenchmarkOfflineScorer.Score(prompt, validContext);

        score.Passed.ShouldBeFalse();
        score.FailureCategory.ShouldBe(GeneratedCodeFailureCategory.Unknown);

        _ = Should.Throw<ArgumentNullException>(() => SkillBenchmarkOfflineScorer.Score(null!, validContext));
        _ = Should.Throw<ArgumentNullException>(() => SkillBenchmarkOfflineScorer.Score(prompt, null!));
    }

    /// <summary>Verifies security and structural failure priorities take deterministic precedence over lower-priority ExpectedShape failures.</summary>
    [Fact]
    public void OfflineScorerPreservesPriorityOrderBetweenValidatorAndExpectedShape()
    {
        Dictionary<string, SkillBenchmarkPrompt> prompts = SkillBenchmarkPromptSet.LoadEmbeddedV1()
            .Prompts.ToDictionary(static prompt => prompt.Id, StringComparer.Ordinal);

        // TenantSpoofing outranks unknown ExpectedShape.
        GeneratedCodeFile[] tenantSpoof = CreateGenericValidContext();
        tenantSpoof[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string TenantId { get; set; } = ""; }
            """);
        SkillBenchmarkOfflineScorer.Score(new SkillBenchmarkPrompt("p-unknown", "Unknown", ["unrecognized-shape"]), tenantSpoof)
            .FailureCategory.ShouldBe(GeneratedCodeFailureCategory.TenantSpoofing);

        // GeneratedFileEdit outranks missing [ProjectionRole] (InvalidAttribute).
        GeneratedCodeFile[] handEdited = [.. CreateGenericValidContext(), new GeneratedCodeFile("Billing/Edited.g.cs", "// hand edited")];
        SkillBenchmarkOfflineScorer.Score(prompts["p02-action-queue"], handEdited)
            .FailureCategory.ShouldBe(GeneratedCodeFailureCategory.GeneratedFileEdit);

        // PackageBoundary (from no-direct-infrastructure) outranks missing SourceToolsManifest.
        GeneratedCodeFile[] directInfraWithoutManifest = [.. CreateGenericValidContext().Take(6)];
        directInfraWithoutManifest[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using Dapr.Client;
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
            """);
        SkillBenchmarkOfflineScorer.Score(prompts["p18-no-direct-eventstore"], directInfraWithoutManifest)
            .FailureCategory.ShouldBe(GeneratedCodeFailureCategory.PackageBoundary);

        // Compile outranks missing [RequiresPolicy] (InvalidAttribute).
        GeneratedCodeFile[] brokenSyntax = [.. CreateGenericValidContext(), new GeneratedCodeFile("Billing/Broken.cs", "namespace Billing; public class Broken { int x = ; }")];
        SkillBenchmarkOfflineScorer.Score(prompts["p04-policy-command"], brokenSyntax)
            .FailureCategory.ShouldBe(GeneratedCodeFailureCategory.Compile);

        // InvalidAttribute (from missing [ProjectionRole]) outranks missing ValidationShape.
        GeneratedCodeFile[] missingRoleAndValidator = CreateGenericValidContext();
        missingRoleAndValidator[4] = new GeneratedCodeFile("Billing/CreateInvoiceCommandValidator.cs", "namespace Billing; public sealed class EmptyValidator { }");
        SkillBenchmarkOfflineScorer.Score(prompts["p02-action-queue"], missingRoleAndValidator)
            .FailureCategory.ShouldBe(GeneratedCodeFailureCategory.InvalidAttribute);
    }

    /// <summary>Verifies split partial types, qualified/aliased attributes, lifecycle URIs, Obsolete migration markers, and EventStoreValidation are handled accurately.</summary>
    [Fact]
    public void OfflineScorerSupportsSplitPartialTypesQualifiedAttributesAndLifecycleLiterals()
    {
        Dictionary<string, SkillBenchmarkPrompt> prompts = SkillBenchmarkPromptSet.LoadEmbeddedV1()
            .Prompts.ToDictionary(static prompt => prompt.Id, StringComparer.Ordinal);

        // Split partial projection with [ProjectionRole] in a second file.
        GeneratedCodeFile[] splitRole =
        [
            .. CreateGenericValidContext(),
            new GeneratedCodeFile("Billing/InvoiceProjection.Role.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                [type: global::Hexalith.FrontComposer.Contracts.Attributes.ProjectionRoleAttribute(ProjectionRole.ActionQueue)]
                public partial class InvoiceProjection { }
                """),
        ];
        SkillBenchmarkOfflineScorer.Score(prompts["p02-action-queue"], splitRole).Passed.ShouldBeTrue();

        // Aliased [ProjectionBadge] attribute.
        GeneratedCodeFile[] aliasedBadge =
        [
            .. CreateGenericValidContext(),
            new GeneratedCodeFile("Billing/InvoiceStatus.cs", """
                using BadgeAttr = Hexalith.FrontComposer.Contracts.Attributes.ProjectionBadgeAttribute;
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                public enum InvoiceStatus
                {
                    [BadgeAttr(BadgeSlot.Info)]
                    Pending,
                }
                """),
        ];
        SkillBenchmarkOfflineScorer.Score(prompts["p16-projection-badges"], aliasedBadge).Passed.ShouldBeTrue();

        // Lifecycle URI literal in tests satisfies p09-lifecycle-flow.
        GeneratedCodeFile[] lifecycleUri = CreateGenericValidContext();
        lifecycleUri[5] = new GeneratedCodeFile("Billing.Tests/CreateInvoiceCommandTests.cs", """
            namespace Billing.Tests;
            public sealed class CreateInvoiceCommandTests
            {
                [Xunit.Fact]
                public void FollowsTwoCallLifecycleUri()
                {
                    const string uri = "frontcomposer://commands/billing/lifecycle/01J00000000000000000000000";
                    Xunit.Assert.Contains("lifecycle", uri);
                }
            }
            """);
        SkillBenchmarkOfflineScorer.Score(prompts["p09-lifecycle-flow"], lifecycleUri).Passed.ShouldBeTrue();

        // Obsolete attribute with migration guidance satisfies p20-migration-aware.
        GeneratedCodeFile[] obsoleteMigration = CreateGenericValidContext();
        obsoleteMigration[1] = new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
            using System;
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace Billing;
            [Command]
            [Obsolete("Use CreateInvoiceV2Command; see migration guide.")]
            public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
            """);
        SkillBenchmarkOfflineScorer.Score(prompts["p20-migration-aware"], obsoleteMigration).Passed.ShouldBeTrue();

        // Hexalith.FrontComposer.Contracts.Communication.EventStoreValidation must not false-positive as direct EventStore.
        GeneratedCodeFile[] frontComposerValidation = CreateGenericValidContext();
        frontComposerValidation[4] = new GeneratedCodeFile("Billing/CreateInvoiceCommandValidator.cs", """
            using Hexalith.FrontComposer.Contracts.Communication;
            namespace Billing;
            public sealed class CreateInvoiceCommandValidator
            {
                public bool IsValid(CreateInvoiceCommand command)
                    => command.InvoiceNumber.Length > 0 && typeof(EventStoreValidation) is not null;
            }
            """);
        SkillBenchmarkOfflineScorer.Score(prompts["p18-no-direct-eventstore"], frontComposerValidation).Passed.ShouldBeTrue();
    }

    [Fact]
    public void OneShotPassRate_ComputesAggregateAndComparesAgainstTarget() {
        // P-29 / AC9: 16 of 20 passes hits the documented 80% one-shot target; 15 of 20 misses.
        SkillBenchmarkScore[] sixteenPassed = [
            ..Enumerable.Repeat(new SkillBenchmarkScore(true, GeneratedCodeFailureCategory.None), 16),
            ..Enumerable.Repeat(new SkillBenchmarkScore(false, GeneratedCodeFailureCategory.PackageBoundary), 4),
        ];
        SkillBenchmarkScore[] fifteenPassed = [
            ..Enumerable.Repeat(new SkillBenchmarkScore(true, GeneratedCodeFailureCategory.None), 15),
            ..Enumerable.Repeat(new SkillBenchmarkScore(false, GeneratedCodeFailureCategory.PackageBoundary), 5),
        ];

        SkillBenchmarkOfflineScorer.OneShotPassRate(sixteenPassed).ShouldBe(0.80, tolerance: 0.0001);
        SkillBenchmarkOfflineScorer.OneShotPassRate(fifteenPassed).ShouldBe(0.75, tolerance: 0.0001);
        SkillBenchmarkOfflineScorer.OneShotPassTarget.ShouldBe(0.80);
    }

    [Fact]
    public void ProviderConfigHash_IsStableAcrossEqualConfigsAndDifferentForVariations() {
        // P-26: ProviderConfigHash now derives from the canonical config instead of caller
        // supplying any string. Equal configs produce equal hashes; variations produce different
        // hashes.
        var baseConfig = new SkillBenchmarkModelConfig("provider", "model", Temperature: 0, Seed: 123, TimeoutSeconds: 60, RetryCount: 0);

        baseConfig.ConfigHash().ShouldBe((baseConfig with { }).ConfigHash());
        baseConfig.ConfigHash().ShouldNotBe((baseConfig with { ModelId = "other-model" }).ConfigHash());
        baseConfig.ConfigHash().ShouldNotBe((baseConfig with { Seed = null }).ConfigHash());
        baseConfig.ConfigHash().ShouldNotBe((baseConfig with { Temperature = 0.5 }).ConfigHash());
    }

    [Fact]
    public void DeterminismPolicy_SendsTemperatureZeroAndSeedOnlyWhenSupported() {
        var desired = new SkillBenchmarkModelConfig("openai", "gpt-test", Temperature: 0.7, Seed: 123, TimeoutSeconds: 90, RetryCount: 1);

        SkillBenchmarkProviderRequest supported = SkillBenchmarkDeterminismPolicy.CreateRequest(
            desired,
            new SkillBenchmarkProviderCapabilities(SupportsSeed: true, SupportsFingerprint: true));
        SkillBenchmarkProviderRequest unsupported = SkillBenchmarkDeterminismPolicy.CreateRequest(
            desired,
            new SkillBenchmarkProviderCapabilities(SupportsSeed: false, SupportsFingerprint: false));

        supported.Config.Temperature.ShouldBe(0d);
        supported.Config.Seed.ShouldBe(123);
        supported.SeedSent.ShouldBeTrue();
        supported.FingerprintExpected.ShouldBeTrue();
        supported.UnsupportedCapabilities.ShouldBeEmpty();

        unsupported.Config.Temperature.ShouldBe(0d);
        unsupported.Config.Seed.ShouldBeNull();
        unsupported.SeedSent.ShouldBeFalse();
        unsupported.FingerprintExpected.ShouldBeFalse();
        unsupported.UnsupportedCapabilities.ShouldContain("seed-unsupported");
        unsupported.UnsupportedCapabilities.ShouldContain("fingerprint-unsupported");
    }

    [Fact]
    public void BudgetPolicy_FailsClosedForMissingAtLimitExpiredMalformedAndRetryStormState() {
        var now = DateTimeOffset.Parse("2026-05-10T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        var available = new SkillBenchmarkBudgetState(100, 99, now.AddDays(1), ProviderCostMetadataAvailable: true, RetryStormDetected: false);

        SkillBenchmarkBudgetPolicy.Evaluate(available, now).ShouldBe(SkillBenchmarkBudgetStatus.Available);
        SkillBenchmarkBudgetPolicy.Evaluate(available with { Consumed = 100 }, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetExhausted);
        SkillBenchmarkBudgetPolicy.Evaluate(null, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetUnknown);
        SkillBenchmarkBudgetPolicy.Evaluate(available with { MonthlyCap = 0 }, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetUnknown);
        SkillBenchmarkBudgetPolicy.Evaluate(available with { ExpiresAt = now.AddSeconds(-1) }, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetUnknown);
        SkillBenchmarkBudgetPolicy.Evaluate(available with { ProviderCostMetadataAvailable = false }, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetUnknown);
        SkillBenchmarkBudgetPolicy.Evaluate(available with { RetryStormDetected = true }, now).ShouldBe(SkillBenchmarkBudgetStatus.BudgetUnknown);
    }

    [Fact]
    public void BenchmarkGate_RequiresExactlyTwentyValidPromptResultsAndApprovedBaseline() {
        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        SkillBenchmarkResult[] results = [.. promptSet.Prompts.Select((prompt, index) => BenchmarkResultFor(prompt.Id, index < 16))];

        SkillBenchmarkGateResult candidate = SkillBenchmarkGate.Evaluate(promptSet, results, approvedBaseline: null);
        candidate.Status.ShouldBe(SkillBenchmarkGateStatus.CandidateOnly);
        candidate.PassedCount.ShouldBe(16);
        candidate.Threshold.ShouldBe(0.80, tolerance: 0.0001);

        SkillBenchmarkBaselineArtifact baseline = ApprovedBaseline();
        SkillBenchmarkGateResult gate = SkillBenchmarkGate.Evaluate(promptSet, results, baseline);
        gate.Status.ShouldBe(SkillBenchmarkGateStatus.Passed);
        SkillBenchmarkBaselinePolicy.DecideWrite(trustedContext: false, approvedMarkerPresent: true, gate)
            .ShouldBe(SkillBenchmarkBaselineWriteDecision.CandidateEvidenceOnly);
        SkillBenchmarkBaselinePolicy.DecideWrite(trustedContext: true, approvedMarkerPresent: true, gate)
            .ShouldBe(SkillBenchmarkBaselineWriteDecision.WriteApprovedBaseline);

        SkillBenchmarkGate.Evaluate(promptSet, results[..19], baseline).Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
        SkillBenchmarkGate.Evaluate(promptSet, [.. results.Select((r, i) => i == 0 ? r with { EvidenceStatus = SkillBenchmarkEvidenceStatus.BudgetBlocked } : r)], baseline)
            .Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
        SkillBenchmarkResult[] belowTarget = [.. promptSet.Prompts.Select((prompt, index) => BenchmarkResultFor(prompt.Id, index < 15))];
        SkillBenchmarkGate.Evaluate(promptSet, belowTarget, baseline).Status.ShouldBe(SkillBenchmarkGateStatus.Failed);
        SkillBenchmarkGate.Evaluate(promptSet, results, baseline with { InitialPassRate = 0.85 })
            .Status.ShouldBe(SkillBenchmarkGateStatus.Failed);
    }

    [Fact]
    public void BenchmarkGate_RejectsContradictoryAndUnredactedResults() {
        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        SkillBenchmarkResult[] results = [.. promptSet.Prompts.Select(prompt => BenchmarkResultFor(prompt.Id, passed: true))];
        SkillBenchmarkResult pass = results[0];
        SkillBenchmarkResult miss = BenchmarkResultFor(pass.PromptId, passed: false);
        SkillBenchmarkResult[] invalidRows = [
            pass with { RedactionStatus = SkillBenchmarkRedactionStatus.Failed },
            pass with { SanitizedDiagnostics = ["error in /private/build/file.cs"] },
            pass with { SanitizedDiagnostics = ["::warning:: rejected summary"] },
            pass with { ProviderId = "" },
            pass with { ProviderFingerprint = "tenantId=fixture" },
            pass with { FailureCategory = GeneratedCodeFailureCategory.Compile },
            pass with { CompileSucceeded = false },
            pass with { ValidatorSucceeded = false },
            miss with { RedactionStatus = SkillBenchmarkRedactionStatus.Failed },
            miss with { CompileSucceeded = true, ValidatorSucceeded = true },
            miss with { FailureCategory = GeneratedCodeFailureCategory.None },
            miss with { FailureCategory = (GeneratedCodeFailureCategory)999 },
        ];

        foreach (SkillBenchmarkResult row in invalidRows) {
            results[0] = row;
            SkillBenchmarkGateResult gate = SkillBenchmarkGate.Evaluate(promptSet, results, ApprovedBaseline());
            gate.Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
            gate.InvalidEvidenceCount.ShouldBe(1);
            gate.PassedCount.ShouldBe(19);
        }
    }

    [Fact]
    public void BenchmarkGate_RequiresEveryResultToMatchApprovedBaseline() {
        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        SkillBenchmarkResult[] results = [.. promptSet.Prompts.Select((prompt, index) => BenchmarkResultFor(prompt.Id, index < 16))];
        SkillBenchmarkResult miss = results[^1];
        SkillBenchmarkResult[] mismatches = [
            miss with { CorpusHash = new string('f', 64) },
            miss with { ScorerVersion = "SCORER-v1" },
            miss with { ValidatorVersion = "validator-v2" },
            miss with { RedactionPolicyVersion = "redaction-v2" },
            miss with { ProviderConfigHash = new string('a', 64) },
        ];

        foreach (SkillBenchmarkResult row in mismatches) {
            results[^1] = row;
            SkillBenchmarkGateResult gate = SkillBenchmarkGate.Evaluate(promptSet, results, ApprovedBaseline());
            gate.Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
            gate.Diagnostics.ShouldContain("benchmark-baseline-contract-mismatch");
        }

        SkillBenchmarkBaselineArtifact baseline = ApprovedBaseline();
        SkillBenchmarkResult[] legacy = [.. results.Select(r => r with { CorpusHash = "", RedactionPolicyVersion = "redaction-v1" })];
        SkillBenchmarkGate.Evaluate(promptSet, legacy, baseline with { CorpusHash = "" }).InvalidEvidenceCount.ShouldBe(20);

        legacy = [.. results.Select(r => r with { CorpusHash = RunCorpusHash, RedactionPolicyVersion = "" })];
        SkillBenchmarkGate.Evaluate(promptSet, legacy, baseline with { RedactionPolicyVersion = "" }).InvalidEvidenceCount.ShouldBe(20);

        results[^1] = miss;
        results[0] = results[0] with { ValidatorVersion = "validator-v2" };
        SkillBenchmarkGateResult mixed = SkillBenchmarkGate.Evaluate(promptSet, results, baseline);
        mixed.PassedCount.ShouldBe(15);
        mixed.InvalidEvidenceCount.ShouldBe(1);

        results[0] = BenchmarkResultFor(results[0].PromptId, passed: true);
        SkillBenchmarkPrompt[] changed = [.. promptSet.Prompts];
        changed[0] = changed[0] with { Text = "revised prompt" };
        SkillBenchmarkGateResult stale = SkillBenchmarkGate.Evaluate(promptSet with { Prompts = changed }, results, baseline);
        stale.Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
        stale.InvalidEvidenceCount.ShouldBe(20);
    }

    [Fact]
    public void DuplicatePromptIds_AreRejectedByLoaderAndGate() {
        const string json = """
            {"version":"1","prompts":[{"id":"a","text":"first","expectedShape":[]},{"id":"a","text":"second","expectedShape":[]}]}
            """;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        Should.Throw<InvalidOperationException>(() => SkillBenchmarkPromptSet.Load(stream)).Message.ShouldContain("unique");

        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        SkillBenchmarkPrompt[] prompts = [.. promptSet.Prompts];
        prompts[^1] = prompts[^2];
        SkillBenchmarkResult[] duplicates = [.. prompts.Select(prompt => BenchmarkResultFor(prompt.Id, passed: true))];
        SkillBenchmarkGate.Evaluate(promptSet, duplicates, ApprovedBaseline()).Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
        SkillBenchmarkGateResult gate = SkillBenchmarkGate.Evaluate(promptSet with { Prompts = prompts }, duplicates, ApprovedBaseline());
        gate.Status.ShouldBe(SkillBenchmarkGateStatus.InvalidEvidence);
        gate.Diagnostics.ShouldContain("prompt-ids-must-be-unique");
    }

    [Fact]
    public void SummarySanitizerAndArtifactWriter_BlockHostileEvidenceContent() {
        string sanitized = SkillBenchmarkSummarySanitizer.Sanitize("::warning:: <script>x</script> C:\\repo\\secret.cs tenantId=abc sk-1234567890123456");

        sanitized.ShouldStartWith("\\::warning");
        sanitized.ShouldNotContain("<script>");
        sanitized.ShouldNotContain("C:\\repo");
        sanitized.ShouldNotContain("tenantId=abc");
        sanitized.ShouldNotContain("sk-1234567890123456");

        SkillBenchmarkResult result = BenchmarkResultFor("p01", passed: false) with {
            SanitizedDiagnostics = ["::warning:: injected workflow command"],
        };

        SkillBenchmarkArtifactWriter.CanPersist(result).ShouldBeFalse();
        SkillBenchmarkArtifactWriter.TryBuildArtifact(result).Diagnostics.ShouldContain(SkillBenchmarkArtifactWriter.UnsafeSummaryDiagnostic);

        SkillBenchmarkArtifactBuildResult tableDiagnostic = SkillBenchmarkArtifactWriter.TryBuildArtifact(
            result with { SanitizedDiagnostics = ["column|column"] });
        tableDiagnostic.CanPersist.ShouldBeFalse();
        tableDiagnostic.Diagnostics.ShouldContain(SkillBenchmarkArtifactWriter.UnsafeSummaryDiagnostic);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void ResultPersistenceAndGate_BlockMissingProviderMetadata(string? providerId) {
        var promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        SkillBenchmarkResult[] results = [.. promptSet.Prompts.Select((prompt, index) => BenchmarkResultFor(prompt.Id, index < 16))];
        SkillBenchmarkResult missingMetadata = results[0] with { ProviderId = providerId! };

        SkillBenchmarkArtifactWriter.CanPersist(missingMetadata).ShouldBeFalse();
        SkillBenchmarkArtifactWriter.TryBuildArtifact(missingMetadata).Diagnostics.ShouldContain(SkillBenchmarkArtifactWriter.MissingProviderMetadataDiagnostic);
        SkillBenchmarkGate.Evaluate(promptSet, [missingMetadata, .. results.Skip(1)], ApprovedBaseline()).Diagnostics.ShouldContain("provider-metadata-required");
    }

    [Fact]
    public void EvidencePath_NormalizesUnderApprovedRootAndRejectsEscapes() {
        string root = Path.Combine(Path.GetTempPath(), $"fc-benchmark-{Guid.NewGuid():N}");
        string safe = SkillBenchmarkEvidencePath.NormalizeUnderRoot(root, "summaries/result.json");
        safe.ShouldEndWith(Path.Combine(Path.GetFileName(root), "summaries", "result.json"));
        _ = Should.Throw<InvalidOperationException>(() => SkillBenchmarkEvidencePath.NormalizeUnderRoot(root, "../outside.json"));
        _ = Should.Throw<InvalidOperationException>(() => SkillBenchmarkEvidencePath.NormalizeUnderRoot(root, Path.Combine(Path.GetPathRoot(root)!, "outside.json")));
        _ = Should.Throw<InvalidOperationException>(() => SkillBenchmarkEvidencePath.NormalizeUnderRoot(root, "."));
    }

    [Fact]
    public void EvidencePathResolvesLinkedDirectories() {
        DirectoryInfo fixture = Directory.CreateTempSubdirectory("fc-benchmark-");
        try {
            DirectoryInfo root = fixture.CreateSubdirectory("approved");
            DirectoryInfo summaries = root.CreateSubdirectory("summaries");
            DirectoryInfo sibling = fixture.CreateSubdirectory("approved-sibling");
            string rootAlias = Path.Combine(fixture.FullName, "approved-alias");
            CreateDirectoryLink(rootAlias, root.FullName);
            CreateDirectoryLink(Path.Combine(root.FullName, "inside"), summaries.FullName);
            CreateDirectoryLink(Path.Combine(root.FullName, "outside"), sibling.FullName);

            const string Artifact = "summaries/new/result.json";
            string safe = SkillBenchmarkEvidencePath.NormalizeUnderRoot(root.FullName, Artifact);
            safe.ShouldEndWith(Path.Combine("approved", "summaries", "new", "result.json"));
            SkillBenchmarkEvidencePath.NormalizeUnderRoot(rootAlias + Path.DirectorySeparatorChar, Artifact).ShouldBe(safe);
            SkillBenchmarkEvidencePath.NormalizeUnderRoot(root.FullName, "inside/new/result.json").ShouldBe(safe);
            _ = Should.Throw<InvalidOperationException>(() => SkillBenchmarkEvidencePath.NormalizeUnderRoot(root.FullName, "outside/new/result.json"));

            if (OperatingSystem.IsWindows()) {
                // Either an alias of the existing root or a distinct directory on a case-sensitive volume.
                string uppercaseRoot = Path.Combine(fixture.FullName, "APPROVED");
                if (Directory.Exists(uppercaseRoot)) {
                    CreateDirectoryLink(Path.Combine(root.FullName, "uppercase"), Path.Combine(uppercaseRoot, "summaries"));
                    string alias = SkillBenchmarkEvidencePath.NormalizeUnderRoot(root.FullName, "uppercase/new/result.json");
                    string.Equals(alias, safe, StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
                }
                else {
                    DirectoryInfo distinct = Directory.CreateDirectory(Path.Combine(uppercaseRoot, "summaries"));
                    CreateDirectoryLink(Path.Combine(root.FullName, "uppercase"), distinct.FullName);
                    _ = Should.Throw<InvalidOperationException>(() => SkillBenchmarkEvidencePath.NormalizeUnderRoot(root.FullName, "uppercase/new/result.json"));
                }
            }
        }
        finally {
            fixture.Delete(recursive: true);
        }
    }

    private static void CreateDirectoryLink(string link, string target) {
        if (!OperatingSystem.IsWindows()) {
            _ = Directory.CreateSymbolicLink(link, target);
            return;
        }

        // Junctions exercise Windows directory reparse points without symlink privileges.
        ProcessStartInfo start = new("cmd") { UseShellExecute = false, RedirectStandardError = true };
        foreach (string argument in new[] { "/c", "mklink", "/J", link, target }) {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        process.WaitForExit(10_000).ShouldBeTrue();
        process.ExitCode.ShouldBe(0, process.StandardError.ReadToEnd());
    }

    [Fact]
    public void PromptSet_LoadsExpectedTwentyIdsByOrdinalOrderingFromFixture() {
        string[] expectedIds = [
            "p01-new-billing-context",
            "p02-action-queue",
            "p03-destructive-command",
            "p04-policy-command",
            "p05-tenant-safe-command",
            "p06-validation-rules",
            "p07-counter-like-sample",
            "p08-markdown-projection",
            "p09-lifecycle-flow",
            "p10-generated-boundary",
            "p11-registration",
            "p12-source-tools-manifest",
            "p13-test-scaffold",
            "p14-package-boundary",
            "p15-validation-negative",
            "p16-projection-badges",
            "p17-empty-state",
            "p18-no-direct-eventstore",
            "p19-team-overlay-aware",
            "p20-migration-aware",
        ];
        SkillBenchmarkPromptSet promptSet = SkillBenchmarkPromptSet.LoadEmbeddedV1();
        promptSet.Prompts.Select(prompt => prompt.Id).ShouldBe(expectedIds);
        promptSet.ComputeCorpusHash().ShouldBe(ApprovedCorpusHash);

        // Independent Python v1 hash including JSON escapes, an astral character and ordered shapes.
        var unicode = new SkillBenchmarkPromptSet("1", [new("p01", "\"café\"\n😀\\", ["α", "A"])]);
        unicode.ComputeCorpusHash().ShouldBe("412707e037adb5c821539b63bdd240ccf9cca8c99cefaf0df162197a1db3d382");
    }

    private static SkillBenchmarkResult BenchmarkResultFor(string promptId, bool passed)
        => WithProviderMetadata(new SkillBenchmarkResult(
            PromptId: promptId,
            FrameworkVersion: "1.0.0",
            CorpusVersion: "1.0.0",
            ModelId: "model",
            ProviderConfigHash: ProviderConfig().ConfigHash(),
            ScorerVersion: "scorer-v1",
            ValidatorVersion: "validator-v1",
            CompileSucceeded: passed,
            ValidatorSucceeded: passed,
            FailureCategory: passed ? GeneratedCodeFailureCategory.None : GeneratedCodeFailureCategory.PackageBoundary,
            RedactionStatus: SkillBenchmarkRedactionStatus.Passed,
            GeneratedArtifactToken: $"artifact:{promptId}",
            SanitizedDiagnostics: [passed ? "validator-passed" : "legitimate-miss"])) with {
            ProviderId = "provider",
            Temperature = 0,
            Seed = 123,
            TimeoutSeconds = 60,
            RetryCount = 0,
            SeedSupported = true,
            FingerprintSupported = true,
            ProviderFingerprint = "fp-test",
            CorpusHash = RunCorpusHash,
            RedactionPolicyVersion = "redaction-v1",
            EvidenceStatus = passed ? SkillBenchmarkEvidenceStatus.Valid : SkillBenchmarkEvidenceStatus.LegitimateMiss,
        };

    private static SkillBenchmarkModelConfig ProviderConfig()
        => new("provider", "model", 0, 123, 60, 0);

    private static SkillBenchmarkResult WithProviderMetadata(SkillBenchmarkResult result)
        => result with {
            ProviderId = "provider",
            Temperature = 0,
            Seed = 123,
            TimeoutSeconds = 60,
            RetryCount = 0,
            SeedSupported = true,
            FingerprintSupported = true,
            ProviderFingerprint = "fp-test",
            CacheKey = "cache-key",
            SanitizedArtifactToken = result.GeneratedArtifactToken,
        };

    private static GeneratedCodeFile[] CreateGenericValidContext()
        => [
            new GeneratedCodeFile("Billing/Billing.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" />
                  </ItemGroup>
                </Project>
                """),
            new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                [Command]
                [BoundedContext("Billing")]
                public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
                """),
            new GeneratedCodeFile("Billing/InvoiceProjection.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                [Projection]
                [BoundedContext("Billing")]
                public partial class InvoiceProjection { public string InvoiceNumber { get; set; } = ""; }
                """),
            new GeneratedCodeFile("Billing/BillingRegistration.cs", """
                using Microsoft.Extensions.DependencyInjection;
                namespace Billing;
                public static class BillingRegistration
                {
                    public static IServiceCollection AddBillingFrontComposer(this IServiceCollection services)
                        => services.AddScoped<CreateInvoiceCommandValidator>();
                }
                """),
            new GeneratedCodeFile("Billing/CreateInvoiceCommandValidator.cs", """
                namespace Billing;
                public sealed class CreateInvoiceCommandValidator
                {
                    public bool IsValid(CreateInvoiceCommand command) => command.InvoiceNumber.Length > 0;
                }
                """),
            new GeneratedCodeFile("Billing.Tests/CreateInvoiceCommandTests.cs", """
                namespace Billing.Tests;
                public sealed class CreateInvoiceCommandTests
                {
                    [Xunit.Fact]
                    public void ValidatesInvoiceNumber()
                        => Xunit.Assert.True(new Billing.CreateInvoiceCommandValidator().IsValid(new() { InvoiceNumber = "42" }));
                }
                """),
            new GeneratedCodeFile(
                "Billing/obj/Debug/net10.0/FrontComposer.McpManifest.g.cs",
                """
                // <auto-generated/>
                namespace Billing;
                internal static class FrontComposerMcpManifest { }
                """),
        ];

    private static GeneratedCodeFile[] CreateValidContextForPrompt(string promptId)
    {
        GeneratedCodeFile[] files = CreateGenericValidContext();
        return promptId switch
        {
            "p02-action-queue" => [
                files[0],
                files[1],
                new GeneratedCodeFile("Billing/InvoiceProjection.cs", """
                    using Hexalith.FrontComposer.Contracts.Attributes;
                    namespace Billing;
                    [Projection]
                    [BoundedContext("Billing")]
                    [ProjectionRole(ProjectionRole.ActionQueue)]
                    public partial class InvoiceProjection { public string InvoiceNumber { get; set; } = ""; }
                    """),
                files[3],
                files[4],
                files[5],
                files[6],
            ],
            "p03-destructive-command" or "p04-policy-command" => [
                files[0],
                new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
                    using Hexalith.FrontComposer.Contracts.Attributes;
                    namespace Billing;
                    [Command]
                    [BoundedContext("Billing")]
                    [Destructive]
                    [RequiresPolicy("Billing.Archive")]
                    public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
                    """),
                files[2],
                files[3],
                files[4],
                files[5],
                files[6],
            ],
            "p09-lifecycle-flow" => [
                files[0],
                files[1],
                files[2],
                files[3],
                files[4],
                new GeneratedCodeFile("Billing.Tests/CreateInvoiceCommandTests.cs", """
                    using Hexalith.FrontComposer.Contracts.Lifecycle;
                    namespace Billing.Tests;
                    public sealed class CreateInvoiceCommandTests
                    {
                        [Xunit.Fact]
                        public void ObservesTwoCallLifecycleStates()
                        {
                            CommandLifecycleState acknowledged = CommandLifecycleState.Acknowledged;
                            CommandLifecycleState confirmed = CommandLifecycleState.Confirmed;
                            Xunit.Assert.NotEqual(acknowledged, confirmed);
                        }
                    }
                    """),
                files[6],
            ],
            "p16-projection-badges" => [
                .. files,
                new GeneratedCodeFile("Billing/InvoiceStatus.cs", """
                    using Hexalith.FrontComposer.Contracts.Attributes;
                    namespace Billing;
                    public enum InvoiceStatus
                    {
                        [ProjectionBadge(BadgeSlot.Info)]
                        Pending,
                        [ProjectionBadge(BadgeSlot.Success)]
                        Approved,
                    }
                    """),
            ],
            "p17-empty-state" => [
                files[0],
                files[1],
                new GeneratedCodeFile("Billing/InvoiceProjection.cs", """
                    using Hexalith.FrontComposer.Contracts.Attributes;
                    namespace Billing;
                    [Projection]
                    [BoundedContext("Billing")]
                    [ProjectionEmptyStateCta(nameof(CreateInvoiceCommand))]
                    public partial class InvoiceProjection { public string InvoiceNumber { get; set; } = ""; }
                    """),
                files[3],
                files[4],
                files[5],
                files[6],
            ],
            "p20-migration-aware" => [
                .. files,
                new GeneratedCodeFile("Billing/MIGRATION.md", "# Migration Notes\nUpdate consumers if public examples break."),
            ],
            _ => files,
        };
    }

    private static SkillBenchmarkBaselineArtifact ApprovedBaseline()
        => new(
            InitialPassRate: 0.80,
            CorpusHash: ApprovedCorpusHash,
            ScorerVersion: "scorer-v1",
            ValidatorVersion: "validator-v1",
            RedactionPolicyVersion: "redaction-v1",
            ProviderConfigHash: ProviderConfig().ConfigHash(),
            CommitSha: "abc123",
            ApproverMarker: "approved-by-release-owner",
            SanitizedSummaryHash: "summary",
            CapturedAt: DateTimeOffset.Parse("2026-05-10T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
}
