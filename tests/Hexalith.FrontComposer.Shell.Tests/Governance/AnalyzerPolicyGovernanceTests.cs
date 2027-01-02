using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

[Collection(AnalyzerPolicyGovernanceTestGroup.Name)]
[Trait("Category", "Governance")]
public sealed partial class AnalyzerPolicyGovernanceTests
{
    private const string LedgerPath = "_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json";
    private const string TestSuppressionProps = "tests/Directory.Build.props";
    private const string TestSuppressionProject = "eng/test-naming-suppressor/TestNamingSuppressor.csproj";
    private const string TestSuppressionInclude = "$(MSBuildThisFileDirectory)../" + TestSuppressionProject;
    private const string TestSuppressionId = "CA1707";
    private const string ContractsProject = "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj";
    private const string SchemaProject = "src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj";
    private const string SourceToolsProject = "src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj";
    private const string Story1122ByLocationDigest = "3d3fdd71f06585b85307381775ae03172aeedc33cc6c8b6fc4bed77661f5a239";
    private const string Story1123PreActivationCensusCommand =
        "dotnet build Hexalith.FrontComposer.slnx -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0 -p:AnalysisMode=Recommended -p:TreatWarningsAsErrors=false";
    private const string Story1123PostActivationReleaseCommand =
        "dotnet build Hexalith.FrontComposer.slnx -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0";
    private const int DotnetTimeoutMilliseconds = 180_000;
    private const int ReviewWarningDays = 30;

    // The heavy proofs bound one whole-solution `--no-incremental` Release build, not the
    // single-project builds `DotnetTimeoutMilliseconds` was sized for, so they get their own
    // deadline. A shared CI runner is several times slower than the ~20s local build, but the
    // bound must stay small enough to fire: both heavy proofs share one `build-and-test` job
    // whose `timeout-minutes: 45` in `.github/workflows/quality.yml` also covers every other
    // gate. A deadline the job cannot outlive would be replaced by an undiagnosable job kill.
    private const int SolutionBuildTimeoutMilliseconds = 420_000;

    private static readonly TimeSpan DotnetTimeout = TimeSpan.FromMilliseconds(DotnetTimeoutMilliseconds);

    private static readonly TimeSpan SolutionBuildTimeout = TimeSpan.FromMilliseconds(SolutionBuildTimeoutMilliseconds);

    private static readonly string[] _requiredDispositionFields =
    [
        "key",
        "sourceKind",
        "exactScope",
        "mechanism",
        "decision",
        "rationale",
        "owner",
        "decisionDate",
        "reviewDate",
        "trigger",
        "evidence",
    ];

    private static readonly Lazy<Task<SolutionBuildResult>> _canonicalReleaseBuild = new(
        () => RunSolutionBuildAsync(forceRecommended: false),
        LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<Task<SolutionBuildResult>> _forcedRecommendedReleaseBuild = new(
        () => RunSolutionBuildAsync(forceRecommended: true),
        LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly string[] Story1122StrictProjects =
    [
        "tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj",
        "tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj",
        "tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj",
        "tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj",
        "tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj",
        "tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj",
        "tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj",
        "tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj",
        "samples/Counter/Counter.Domain/Counter.Domain.csproj",
        "samples/Counter/Counter.Specimens.Domain/Counter.Specimens.Domain.csproj",
        "samples/Counter/Counter.Specimens/Counter.Specimens.csproj",
        "samples/Counter/Counter.Web/Counter.Web.csproj",
        "samples/IdeParityCounter/IdeParityCounter.csproj",
    ];

    private static readonly string[] Story1122ExecutedTestAssemblies =
    [
        "tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net10.0/Hexalith.FrontComposer.SourceTools.Tests",
        "tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests",
        "tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Mcp.Tests",
        "tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Testing.Tests",
        "tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Contracts.Tests",
        "tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests",
        "tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Cli.Tests",
        "tests/Hexalith.FrontComposer.Shell.Tests.Bench/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.Bench",
    ];

    private static readonly (string RelativePath, string Method, string DiagnosticId, string SyntaxDigest)[] Story1122FixturePragmaSpans =
    [
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "46acefd605194e61985cb5db9714d1734c36151aa024de2d5b1886fab9108cc9"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "858fd0f8535dee4371fd79d0fae28de2646a5e205fee036c2fb57f6253aab2ac"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "5050bcf4700f843fe935ebd7ca6a717191c6b496e1d69b36344b93f4b3f815dd"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "e9d9efb05b0caca023399945d3f0e3173b394df0576109628452e3e3d9c62556"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "7f4c652e7af9b4249d3e4fbacd36efef89cebe1d8a0a3d7a131ecbcd0bd98a02"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "MethodsReuseImportedKeyboardModule_AndDisposeItOnce", "CA2012", "7b42ffd418f2d78b35e21ecb2467f4bd5c8c821d6b92f8f26ecc5f4939021ea3"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "FaultedImport_IsClearedSoLaterCallCanRetry", "CA2012", "da7a4d048518a0034c96ddb1c95da76fbd8cc5601cd56b896d6dcfb089f08e23"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "FaultedImport_IsClearedSoLaterCallCanRetry", "CA2012", "858fd0f8535dee4371fd79d0fae28de2646a5e205fee036c2fb57f6253aab2ac"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs", "FaultedImport_IsClearedSoLaterCallCanRetry", "CA2012", "902b042a7b61380cfc7a3fb9200e813478390857276b0b78512ea2f9a7c5d102"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs", "PollOnce_ProcessesPendingCommandsOldestFirstWithinCap", "CA2012", "093ed87f1e0172954994115d22a6bdd7fe2a99bfcfa3d25667b58dd815c8d2b5"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs", "PollOnce_StatusQueryThrows_LogsAndContinues", "CA2012", "e750323b3aac474e90b1e057a2f469faf1dba28be5a77cd34e5016f9bb012f19"),
        // Story 13.4 continuation: preserve the historical spans and add only its approved callback fixture.
        ("tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs", "ConfirmationReturningAtThePollingBudgetClosesAsExhausted", "CA2012", "422a335b3c7670533de3825cb32f7514c2d929dc308a02dcf0367a1ca3ac44f7"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/ExceptionGuardTests.cs", "IsFatal_FourAuthoritativeFatalTypes_ReturnsTrue", "CA2201", "aeff26a709cbc1e82a3309dc208b5f87c1c43eb27eb930082860ab30fc4821e2"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/ExceptionGuardTests.cs", "IsFatal_FourAuthoritativeFatalTypes_ReturnsTrue", "CA2201", "ca19a7b9a86cfc3bfa63599b300818d20a125e0907cba3d18f8d2e8391f23ccb"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/ExceptionGuardTests.cs", "IsFatal_FourAuthoritativeFatalTypes_ReturnsTrue", "CA2201", "7f93abfbe352155a226382b86ebed10c64080d476061f4d24d4a7dbe088993a0"),
        ("tests/Hexalith.FrontComposer.Shell.Tests/Services/EmptyStateCtaResolverTests.cs", "RegistryThrowsAccessViolation_PropagatesFatalException", "CA2201", "031dd52f093fed96696625cf74275276da125bdb19d1faa1d94313d6d239d286"),
    ];

    [Fact]
    public void AnalyzerPolicy_GovernanceContract_FailsClosed()
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        AnalyzerPolicyRepositoryInputs inputs = ReadRepositoryInputs(root);
        string[] Validate(JsonObject document) => ValidateDocument(document, inputs);
        List<string> reviewWarnings = [];

        // Retain syntax only for the targeted checks. The census reuses these roots and
        // streams all other syntax, without retaining a repository-wide set of trees.
        string[] documentErrors = ValidateDocument(ledger, inputs, reviewWarnings.Add);
        string[] fixtureScopeErrors = ValidateStory1122FixtureSourceScopes(inputs);
        string[] configuredKeys = ConfiguredControlKeys(inputs);

        // Accumulate every positive lane before asserting so a single failing lane cannot
        // mask the others. The identifier seal and the executable proofs are separate facts
        // so that seal drift - historically the common failure - never skips them.
        List<string> errors =
        [
            .. documentErrors,
            .. ValidateControlParity(ledger, configuredKeys),
            .. ValidateRepositoryPolicy(inputs, ledger),
            .. ValidateConfigurationClosure(inputs.TrackedPaths),
            .. ValidateStory1122Evidence(ledger),
            .. ValidateStory1123Activation(ledger),
            .. fixtureScopeErrors,
        ];
        PublishReviewWarnings(reviewWarnings);
        errors.ShouldBeEmpty();

        JsonObject missingOwner = Clone(ledger);
        RequiredArray(missingOwner, "dispositions")[0]!["owner"] = string.Empty;
        Validate(missingOwner).ShouldContain(static error => error.Contains("owner", StringComparison.Ordinal));

        JsonObject expiredReview = Clone(ledger);
        RequiredArray(expiredReview, "dispositions")[0]!["reviewDate"] = "2026-01-01";
        Validate(expiredReview).ShouldContain(static error => error.Contains("expired", StringComparison.Ordinal));

        // A malformed review date must fail closed rather than silently skipping the expiry check.
        JsonObject unparseableReview = Clone(ledger);
        RequiredArray(unparseableReview, "dispositions")[0]!["reviewDate"] = "not-a-date";
        Validate(unparseableReview)
            .ShouldContain(static error => error.Contains("unparseable review date", StringComparison.Ordinal));

        // A culture-dependent parse would accept this on some machines; the invariant
        // yyyy-MM-dd contract must reject it everywhere.
        JsonObject localisedReview = Clone(ledger);
        RequiredArray(localisedReview, "dispositions")[0]!["reviewDate"] = "17/07/2027";
        Validate(localisedReview)
            .ShouldContain(static error => error.Contains("unparseable review date", StringComparison.Ordinal));

        JsonObject unparseableDecision = Clone(ledger);
        RequiredArray(unparseableDecision, "dispositions")[0]!["decisionDate"] = "07-17-2026";
        Validate(unparseableDecision)
            .ShouldContain(static error => error.Contains("unparseable decision date", StringComparison.Ordinal));

        JsonObject emptyDiagnosticIds = Clone(ledger);
        RequiredArray(emptyDiagnosticIds, "warningControls").Add(new JsonObject
        {
            ["key"] = "invalid-empty-diagnostic-ids",
            ["sourceKind"] = "msbuild",
            ["path"] = "Directory.Build.props",
            ["property"] = "NoWarn",
            ["diagnosticIds"] = new JsonArray(),
            ["mechanism"] = "NoWarn",
            ["dispositionKey"] = "policy-root-twae",
        });
        Validate(emptyDiagnosticIds)
            .ShouldContain(static error => error.Contains("missing or empty diagnosticIds", StringComparison.Ordinal));

        JsonObject blankDiagnosticId = Clone(ledger);
        FindWarningControl(blankDiagnosticId, "msbuild-source-doc-nowarn")["diagnosticIds"]
            = new JsonArray(string.Empty);
        Validate(blankDiagnosticId)
            .ShouldContain(static error => error.Contains("missing or empty diagnosticIds", StringComparison.Ordinal));

        JsonObject legacyScalarShape = Clone(ledger);
        JsonObject legacyScalarControl = FindWarningControl(legacyScalarShape, "msbuild-root-twae");
        _ = legacyScalarControl.Remove("propertyValue");
        legacyScalarControl["diagnosticIds"] = new JsonArray("true");
        Validate(legacyScalarShape)
            .ShouldContain(static error => error.Contains("scalar MSBuild shape", StringComparison.Ordinal));

        JsonObject ambiguousScalarShape = Clone(ledger);
        FindWarningControl(ambiguousScalarShape, "msbuild-root-analysis-mode")["diagnosticIds"]
            = new JsonArray("Recommended");
        Validate(ambiguousScalarShape)
            .ShouldContain(static error => error.Contains("scalar MSBuild shape", StringComparison.Ordinal));

        JsonObject unexpectedScalarField = Clone(ledger);
        FindWarningControl(unexpectedScalarField, "msbuild-root-twae")["section"] = "[*.cs]";
        Validate(unexpectedScalarField)
            .ShouldContain(static error => error.Contains("unexpected warning-control field", StringComparison.Ordinal));

        JsonObject emptyScalarValue = Clone(ledger);
        FindWarningControl(emptyScalarValue, "msbuild-root-analysis-mode")["propertyValue"] = string.Empty;
        Validate(emptyScalarValue)
            .ShouldContain(static error => error.Contains("missing or empty propertyValue", StringComparison.Ordinal));

        JsonObject propertyIncompatibleList = Clone(ledger);
        FindWarningControl(propertyIncompatibleList, "msbuild-source-doc-nowarn")["propertyValue"] = "0419";
        Validate(propertyIncompatibleList)
            .ShouldContain(static error => error.Contains("list MSBuild shape", StringComparison.Ordinal));

        JsonObject emptySourceControlDiagnosticIds = Clone(ledger);
        FindWarningControl(emptySourceControlDiagnosticIds, "source-pragmas")["diagnosticIds"] = new JsonArray();
        Validate(emptySourceControlDiagnosticIds)
            .ShouldContain(static error => error.Contains("entryCount, paths, and diagnosticIds disagree", StringComparison.Ordinal));

        JsonObject unbackedZeroSourceControl = Clone(ledger);
        JsonObject emitterPragmas = FindWarningControl(unbackedZeroSourceControl, "source-emitter-pragmas");
        emitterPragmas["paths"] = new JsonArray();
        emitterPragmas["entryCount"] = 0;
        emitterPragmas["diagnosticIds"] = new JsonArray("CA1822");
        Validate(unbackedZeroSourceControl)
            .ShouldContain(static error => error.Contains("entryCount, paths, and diagnosticIds disagree", StringComparison.Ordinal));

        JsonObject contradictoryEditorConfigDiagnostic = Clone(ledger);
        FindWarningControl(contradictoryEditorConfigDiagnostic, "editorconfig-ca1062")["diagnosticIds"]
            = new JsonArray("CA1822");
        Validate(contradictoryEditorConfigDiagnostic)
            .ShouldContain(static error => error.Contains("diagnosticIds/property mismatch", StringComparison.Ordinal));

        ValidateParity(configuredKeys.Skip(1), configuredKeys)
            .ShouldContain(static error => error.Contains("unledgered", StringComparison.Ordinal));
        ValidateParity(configuredKeys.Append("stale-control"), configuredKeys)
            .ShouldContain(static error => error.Contains("stale", StringComparison.Ordinal));

        JsonObject rootNoWarn = Clone(ledger);
        RequiredArray(rootNoWarn, "warningControls").Add(new JsonObject
        {
            ["key"] = "invalid-root-ca-nowarn",
            ["sourceKind"] = "msbuild",
            ["path"] = "Directory.Build.props",
            ["property"] = "NoWarn",
            ["diagnosticIds"] = new JsonArray("CA9999"),
            ["mechanism"] = "NoWarn",
            ["dispositionKey"] = "policy-root-twae",
        });
        Validate(rootNoWarn).ShouldContain(static error => error.Contains("root NoWarn", StringComparison.Ordinal));

        // WarningsNotAsErrors neutralises TreatWarningsAsErrors=true for a named CA rule, so a
        // root-scoped entry is a policy bypass even though the diagnostic still reports.
        foreach (string bypassProperty in new[] { "WarningsNotAsErrors", "WarningsAsErrors" })
        {
            JsonObject rootBypass = Clone(ledger);
            RequiredArray(rootBypass, "warningControls").Add(new JsonObject
            {
                ["key"] = "invalid-root-ca-" + bypassProperty,
                ["sourceKind"] = "msbuild",
                ["path"] = "Directory.Build.props",
                ["property"] = bypassProperty,
                ["diagnosticIds"] = new JsonArray("CA1707"),
                ["mechanism"] = bypassProperty,
                ["dispositionKey"] = "policy-root-twae",
            });
            Validate(rootBypass)
                .ShouldContain(error => error.Contains("root " + bypassProperty, StringComparison.Ordinal));
        }

        (string Section, string Property, string Value)[] categoryDisables =
        [
            ("[*.cs]", "dotnet_analyzer_diagnostic.category-Naming.severity", "none"),
            ("[**.cs]", "dotnet_analyzer_diagnostic.category-Naming.severity", "silent"),
            ("[*]", "dotnet_analyzer_diagnostic.category-Naming.severity", "none"),
            ("[*.cs]", "dotnet_analyzer_diagnostic.category-Naming.severity", "suggestion"),
            ("[*.cs]", "dotnet_analyzer_diagnostic.category-Naming.severity", "hidden"),
            ("[*.cs]", "dotnet_analyzer_diagnostic.severity", "none"),
            ("[*]", "dotnet_analyzer_diagnostic.severity", "suggestion"),
            ("[src/**/*.cs]", "dotnet_analyzer_diagnostic.category-Naming.severity", "none"),
            ("[tests/**.cs]", "dotnet_analyzer_diagnostic.severity", "hidden"),
        ];
        foreach ((string disableSection, string disableProperty, string disableValue) in categoryDisables)
        {
            JsonObject categoryDisable = Clone(ledger);
            RequiredArray(categoryDisable, "warningControls").Add(new JsonObject
            {
                ["key"] = $"invalid-category-disable|{disableSection}|{disableProperty}|{disableValue}",
                ["sourceKind"] = "editorconfig",
                ["path"] = ".editorconfig",
                ["section"] = disableSection,
                ["property"] = disableProperty,
                ["value"] = disableValue,
                ["diagnosticIds"] = new JsonArray("category-Naming"),
                ["mechanism"] = "EditorConfig severity",
                ["dispositionKey"] = "policy-root-twae",
            });
            Validate(categoryDisable)
                .ShouldContain(static error => error.Contains("category disable", StringComparison.Ordinal));
        }

        foreach (string broadenedSection in new[] { "[src/**.cs]", "[Directory.Build.props]" })
        {
            JsonObject broadenedEditorConfig = Clone(ledger);
            FindWarningControl(broadenedEditorConfig, "editorconfig-ca1707-contracts")["section"] = broadenedSection;
            Validate(broadenedEditorConfig)
                .ShouldContain(static error => error.Contains("invalid EditorConfig warning-control scope", StringComparison.Ordinal));
        }

        JsonObject broadenedPlatform = Clone(ledger);
        JsonObject platformControl = FindWarningControl(broadenedPlatform, "editorconfig-platform-mtls-ca1050");
        platformControl["property"] = "dotnet_diagnostic.CA1062.severity";
        platformControl["diagnosticIds"] = new JsonArray("CA1062");
        Validate(broadenedPlatform)
            .ShouldContain(static error => error.Contains(
                "invalid EditorConfig warning-control scope for editorconfig-platform-mtls-ca1050",
                StringComparison.Ordinal));

        JsonObject changedPlatformSeverity = Clone(ledger);
        FindWarningControl(changedPlatformSeverity, "editorconfig-platform-mtls-ca1859")["value"] = "silent";
        Validate(changedPlatformSeverity)
            .ShouldContain(static error => error.Contains(
                "invalid EditorConfig warning-control scope for editorconfig-platform-mtls-ca1859",
                StringComparison.Ordinal));

        JsonObject proseWarningControl = Clone(ledger);
        FindWarningControl(proseWarningControl, "msbuild-root-twae")["exactScope"] = "repository";
        Validate(proseWarningControl)
            .ShouldContain(static error => error.Contains("unexpected warning-control field exactScope", StringComparison.Ordinal));

        JsonObject countDrift = Clone(ledger);
        RequiredObject(countDrift, "implementationSnapshot")["namingFindings"] = 42;
        Validate(countDrift).ShouldContain(static error => error.Contains("count drift", StringComparison.Ordinal));

        JsonObject baselineCensusDrift = Clone(ledger);
        JsonObject baselineCensus = RequiredObject(baselineCensusDrift, "baseline");
        baselineCensus["recommendedFindings"] = IntValue(baselineCensus, "recommendedFindings") + 1;
        Validate(baselineCensusDrift).ShouldContain("approved Recommended census count drift");

        JsonObject invalidFindingCount = Clone(ledger);
        RequiredObject(RequiredArray(invalidFindingCount, "findings")[0], "finding")["baselineCount"] = -1;
        Validate(invalidFindingCount).ShouldContain(static error =>
            error.StartsWith("invalid baselineCount for finding ", StringComparison.Ordinal));

        JsonObject invalidFindingDiagnostic = Clone(ledger);
        RequiredObject(RequiredArray(invalidFindingDiagnostic, "findings")[0], "finding")["diagnosticId"] = 1707;
        Validate(invalidFindingDiagnostic).ShouldContain(static error =>
            error.StartsWith("invalid diagnosticId for finding ", StringComparison.Ordinal));

        JsonObject refreshedCensusDrift = Clone(ledger);
        JsonObject diagnosticCounts = RequiredObject(RequiredObject(refreshedCensusDrift, "refreshedCensus"), "diagnostics");
        diagnosticCounts["CA1707"] = IntValue(diagnosticCounts, "CA1707") + 1;
        diagnosticCounts["CA1711"] = IntValue(diagnosticCounts, "CA1711") - 1;
        Validate(refreshedCensusDrift).ShouldContain("refreshed diagnostic census does not match finding rows");

        JsonObject unmatchedFinding = Clone(ledger);
        RequiredObject(RequiredArray(unmatchedFinding, "findings")[0], "finding")["dispositionKey"] = "missing-disposition";
        Validate(unmatchedFinding)
            .ShouldContain(static error => error.Contains("unmatched finding disposition", StringComparison.Ordinal));

        JsonObject story1122CountDrift = Clone(ledger);
        RequiredObject(story1122CountDrift, "story1122Census")["visibleFindings"] = 344;
        ValidateStory1122Evidence(story1122CountDrift)
            .ShouldContain(static error => error.Contains("Story 11.22 census count drift", StringComparison.Ordinal));

        JsonObject broadenedFixtureScope = Clone(ledger);
        JsonObject broadenedDisposition = RequiredArray(broadenedFixtureScope, "dispositions")
            .Select(static item => RequiredObject(item, "disposition"))
            .Single(static disposition => StringValue(disposition, "key") == "story1122-ca2201-empty-state-fatal-fixture");
        broadenedDisposition["exactScope"] = new JsonObject
        {
            ["locations"] = new JsonArray("tests/Hexalith.FrontComposer.Shell.Tests/Services/EmptyStateCtaResolverTests.cs"),
        };
        ValidateStory1122Evidence(broadenedFixtureScope)
            .ShouldContain(static error => error.Contains("exact scope drift", StringComparison.Ordinal));

        JsonObject balancedByLocationDrift = Clone(ledger);
        JsonObject driftedLocations = RequiredObject(RequiredObject(balancedByLocationDrift, "story1122Census"), "byLocation");
        driftedLocations["tests/Hexalith.FrontComposer.Contracts.Tests/Communication/QueryRequestTests.cs"] = 4;
        driftedLocations["tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandInvokerTests.cs"] = 2;
        ValidateStory1122Evidence(balancedByLocationDrift)
            .ShouldContain(static error => error.Contains("by-location path/count seal drift", StringComparison.Ordinal));

        JsonObject missingStrictProject = Clone(ledger);
        RequiredArray(RequiredObject(missingStrictProject, "story1122Completion"), "strictProjects").RemoveAt(0);
        ValidateStory1122Evidence(missingStrictProject)
            .ShouldContain(static error => error.Contains("strict project matrix drift", StringComparison.Ordinal));

        XDocument solution = XDocument.Load(Path.Combine(root, "Hexalith.FrontComposer.slnx"));
        ValidateStory1122SolutionMembership(solution).ShouldBeEmpty();

        XDocument missingSolutionProject = XDocument.Parse(solution.ToString(SaveOptions.DisableFormatting));
        missingSolutionProject.Descendants("Project")
            .Single(project => (string?)project.Attribute("Path") == Story1122StrictProjects[0])
            .Remove();
        ValidateStory1122SolutionMembership(missingSolutionProject)
            .ShouldContain(static error => error.Contains("missing Release solution member", StringComparison.Ordinal));

        XDocument disabledSolutionProject = XDocument.Parse(solution.ToString(SaveOptions.DisableFormatting));
        disabledSolutionProject.Descendants("Project")
            .Single(project => (string?)project.Attribute("Path") == Story1122StrictProjects[0])
            .Add(new XElement(
                "Build",
                new XAttribute("Solution", "Release|*"),
                new XAttribute("Project", "false")));
        ValidateStory1122SolutionMembership(disabledSolutionProject)
            .ShouldContain(static error => error.Contains("disabled for Release", StringComparison.Ordinal));

        // Every `Build/@Solution` token whose configuration half covers Release must be caught,
        // including the wildcard-configuration and concrete-platform spellings the guard would
        // otherwise let through while the project silently leaves the Release solution build.
        foreach (string releaseDisablingToken in new[]
        {
            "*|*",
            "*|Any CPU",
            "Release|Any CPU",
            "release|x64",
            "Debug|*;*|Any CPU",
        })
        {
            XDocument wildcardDisabledSolutionProject = XDocument.Parse(solution.ToString(SaveOptions.DisableFormatting));
            wildcardDisabledSolutionProject.Descendants("Project")
                .Single(project => (string?)project.Attribute("Path") == Story1122StrictProjects[0])
                .Add(new XElement(
                    "Build",
                    new XAttribute("Solution", releaseDisablingToken),
                    new XAttribute("Project", "false")));
            ValidateStory1122SolutionMembership(wildcardDisabledSolutionProject)
                .ShouldContain(
                    error => error.Contains("disabled for Release", StringComparison.Ordinal),
                    $"Solution=\"{releaseDisablingToken}\" must be treated as a Release disable");
        }

        // A disable that names only another configuration must stay a non-finding, so the guard
        // cannot be satisfied by rejecting every Build element it sees.
        XDocument debugOnlyDisabledSolutionProject = XDocument.Parse(solution.ToString(SaveOptions.DisableFormatting));
        debugOnlyDisabledSolutionProject.Descendants("Project")
            .Single(project => (string?)project.Attribute("Path") == Story1122StrictProjects[0])
            .Add(new XElement(
                "Build",
                new XAttribute("Solution", "Debug|*"),
                new XAttribute("Project", "false")));
        ValidateStory1122SolutionMembership(debugOnlyDisabledSolutionProject).ShouldBeEmpty();

        JsonObject wrongTestAssembly = Clone(ledger);
        RequiredArray(RequiredObject(wrongTestAssembly, "story1122Completion"), "executedTestAssemblies")[5]
            = "tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Contracts.Tests";
        ValidateStory1122Evidence(wrongTestAssembly)
            .ShouldContain(static error => error.Contains("executed test assembly matrix drift", StringComparison.Ordinal));

        JsonObject testError = Clone(ledger);
        RequiredObject(testError, "story1122Completion")["testErrors"] = 1;
        ValidateStory1122Evidence(testError)
            .ShouldContain(static error => error.Contains("completion evidence drift", StringComparison.Ordinal));

        JsonObject mismatchedCoordinate = Clone(ledger);
        RequiredObject(mismatchedCoordinate, "story1122Completion")["baselineCommit"]
            = "0000000000000000000000000000000000000000";
        ValidateStory1122Evidence(mismatchedCoordinate)
            .ShouldContain(static error => error.Contains("census/completion coordinate drift", StringComparison.Ordinal));

        JsonObject malformedCoordinate = Clone(ledger);
        RequiredObject(malformedCoordinate, "story1122Completion")["sdk"] = "10.0-preview";
        ValidateStory1122Evidence(malformedCoordinate)
            .ShouldContain(static error => error.Contains("completion SDK has an invalid shape", StringComparison.Ordinal));

        JsonObject broadenedHiddenControl = Clone(ledger);
        JsonObject aspProbe = RequiredObject(
            RequiredObject(RequiredObject(broadenedHiddenControl, "story1122Census"), "hiddenControlProbes"),
            "ASP0006");
        aspProbe["command"] = StringValue(aspProbe, "command").Replace(
            "-p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734",
            "-p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734%3BASP0006",
            StringComparison.Ordinal);
        ValidateStory1122Evidence(broadenedHiddenControl)
            .ShouldContain(static error => error.Contains("hidden-control scope/command drift", StringComparison.Ordinal));

        JsonObject extraHiddenControl = Clone(ledger);
        RequiredObject(RequiredObject(extraHiddenControl, "story1122Census"), "hiddenControlProbes")["CA9999"]
            = new JsonObject
            {
                ["before"] = 0,
                ["after"] = 0,
                ["scope"] = "synthetic",
                ["command"] = "dotnet build -p:AnalysisMode=Recommended -p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734",
            };
        ValidateStory1122Evidence(extraHiddenControl)
            .ShouldContain(static error => error.Contains("hidden-control probe set is not closed", StringComparison.Ordinal));

        JsonObject missingMovedControlDisposition = Clone(ledger);
        JsonArray dispositions = RequiredArray(missingMovedControlDisposition, "dispositions");
        for (int index = dispositions.Count - 1; index >= 0; index--)
        {
            if (StringValue(RequiredObject(dispositions[index], "disposition"), "key") == "testing-ca2007-audit")
            {
                dispositions.RemoveAt(index);
            }
        }

        ValidateStory1122Evidence(missingMovedControlDisposition)
            .ShouldContain(static error => error.Contains("missing disposition testing-ca2007-audit", StringComparison.Ordinal));
    }

    /// <summary>Proves repeated operations reuse text, syntax, XML and the file list only within one fact.</summary>
    [Fact]
    public void AnalyzerPolicyReusesRepositoryInputsOnlyWithinOneFact()
    {
        string root = TestRepository.RepositoryRoot();
        AnalyzerPolicyRepositoryInputs inputs = ReadRepositoryInputs(root);
        AnalyzerPolicyRepositoryInputs separate = ReadRepositoryInputs(root);
        const string relativeSource = "src/Hexalith.FrontComposer.Contracts/Communication/QueryResult.cs";

        inputs.TrackedPaths.ShouldContain(relativeSource);
        ReferenceEquals(inputs.TrackedPaths, separate.TrackedPaths).ShouldBeFalse();

        string source = inputs.ReadText(relativeSource);
        inputs.ReadText(relativeSource).ShouldBeSameAs(source);
        SyntaxNode streamed = inputs.ReadSourceRootForScan(relativeSource);
        streamed.ToFullString().ShouldBe(source);
        ReferenceEquals(streamed, inputs.ReadSourceRootForScan(relativeSource)).ShouldBeFalse();
        SyntaxNode retained = inputs.ReadSourceRoot(relativeSource);
        inputs.ReadSourceRoot(relativeSource).ShouldBeSameAs(retained);
        inputs.ReadSourceRootForScan(relativeSource).ShouldBeSameAs(retained);
        ReferenceEquals(retained, separate.ReadSourceRoot(relativeSource)).ShouldBeFalse();

        inputs.ReadXml(ContractsProject).Root.ShouldNotBeNull().Name.LocalName.ShouldBe("Project");
        inputs.ReadXml(ContractsProject).ShouldBeSameAs(inputs.ReadXml(ContractsProject));
        ReferenceEquals(inputs.ReadXml(ContractsProject), separate.ReadXml(ContractsProject)).ShouldBeFalse();
    }

    /// <summary>
    /// Seals only underscore-bearing public or protected declarations within the two approved
    /// CA1707 scopes. Local tokens and source line numbers deliberately do not affect the seal.
    /// </summary>
    [Fact]
    public void AnalyzerPolicy_IdentifierInventory_MatchesSeal()
    {
        string root = TestRepository.RepositoryRoot();
        ValidateIdentifierInventory(root, LoadLedger(root)).ShouldBeEmpty();

        const string stableSource = """
            namespace Synthetic.Tests;

            public sealed class Public_Test_Surface
            {
                private string _private_field = string.Empty;

                public void Subject_Scenario_Expectation(string public_parameter)
                {
                    int local_token = 0;
                    _ = local_token;
                }

                protected string Protected_Name { get; set; } = string.Empty;
            }
            """;
        (int stableCount, string stableHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/PublicTestSurface.cs", stableSource)]);

        // Anchor the absolute scope so a regression that inventories nothing cannot satisfy the
        // relative assertions below: the public type, its public method, that method's public
        // parameter, and the protected property are in scope; the private field is not.
        stableCount.ShouldBe(4);
        (int localEditCount, string localEditHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/PublicTestSurface.cs", stableSource
                .Replace("int local_token = 0;", "// routine line-only churn\n\nint renamed_local = 0;", StringComparison.Ordinal)
                .Replace("_ = local_token;", "_ = renamed_local;", StringComparison.Ordinal)
                .Replace("_private_field", "_renamed_private", StringComparison.Ordinal))]);
        localEditCount.ShouldBe(stableCount);
        localEditHash.ShouldBe(stableHash);

        (int publicDriftCount, string publicDriftHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/PublicTestSurface.cs", stableSource.Replace(
                "Subject_Scenario_Expectation",
                "Subject_Scenario_Drifted",
                StringComparison.Ordinal))]);
        publicDriftCount.ShouldBe(stableCount);
        publicDriftHash.ShouldNotBe(stableHash);

        (int protectedDriftCount, string protectedDriftHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/PublicTestSurface.cs", stableSource.Replace(
                "Protected_Name",
                "Protected_Drifted",
                StringComparison.Ordinal))]);
        protectedDriftCount.ShouldBe(stableCount);
        protectedDriftHash.ShouldNotBe(stableHash);

        const string dottedNamespaceSource = "namespace Synthetic_With_Underscore.Valid; public sealed class Surface { }";
        (int dottedNamespaceCount, string dottedNamespaceHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/DottedNamespace.cs", dottedNamespaceSource)]);
        (int renamedNamespaceCount, string renamedNamespaceHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/DottedNamespace.cs", dottedNamespaceSource.Replace(
                "Synthetic_With_Underscore",
                "SyntheticWithoutUnderscore",
                StringComparison.Ordinal))]);
        dottedNamespaceCount.ShouldBe(1);
        renamedNamespaceCount.ShouldBe(0);
        renamedNamespaceHash.ShouldNotBe(dottedNamespaceHash);

        (int locationDriftCount, string locationDriftHash) = AnalyzerIdentifierInventory.FromSources(
            [("tests/Synthetic/MovedPublicTestSurface.cs", stableSource)]);
        locationDriftCount.ShouldBe(stableCount);
        locationDriftHash.ShouldNotBe(stableHash);
    }

    [Fact]
    public async Task AnalyzerPolicy_EffectiveBuildGraphs_MatchCanonicalPolicy()
        => await ValidateEffectiveBuildGraphsAsync(TestRepository.RepositoryRoot()).ConfigureAwait(true);

    [Fact]
    public async Task AnalyzerPolicy_CompileSpecimens_ProveExactCa1707Scopes()
        => await ValidateCompileSpecimensAsync(TestRepository.RepositoryRoot()).ConfigureAwait(true);

    [Fact]
    [Trait("Category", "GovernanceBuild")]
    public async Task AnalyzerPolicy_Story1122RecordedProjects_RemainRecommendedClean()
    {
        string root = TestRepository.RepositoryRoot();
        Story1122StrictProjects.Length.ShouldBe(13);
        ValidateStory1122SolutionMembership(XDocument.Load(Path.Combine(root, "Hexalith.FrontComposer.slnx")))
            .ShouldBeEmpty();

        SolutionBuildResult forced = await _forcedRecommendedReleaseBuild.Value.ConfigureAwait(true);
        AssertForcedRecommendedCommand(forced);
        AssertZeroWarningZeroErrorBuild(
            forced.ExitCode,
            forced.Output,
            "forced-Recommended Release solution build");
    }

    [Fact]
    [Trait("Category", "GovernanceBuild")]
    public async Task AnalyzerPolicy_Story1122HiddenControlNegativeProbes_RemainClean()
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        JsonObject hiddenControlProbes = RequiredObject(RequiredObject(ledger, "story1122Census"), "hiddenControlProbes");
        hiddenControlProbes.Count.ShouldBe(2);

        await Task.WhenAll(
            AssertNegativeControlProbeCleanAsync(
                root,
                RequiredObject(hiddenControlProbes, "ASP0006"),
                "tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj"),
            AssertNegativeControlProbeCleanAsync(
                root,
                RequiredObject(hiddenControlProbes, "CA2007"),
                "tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj")).ConfigureAwait(true);
    }

    [Fact]
    [Trait("Category", "GovernanceBuild")]
    public async Task AnalyzerPolicy_ActivatedReleaseBuild_MatchesForcedRecommendedCandidate()
    {
        SolutionBuildResult canonical = await _canonicalReleaseBuild.Value.ConfigureAwait(true);
        SolutionBuildResult forced = await _forcedRecommendedReleaseBuild.Value.ConfigureAwait(true);

        // Both legs are cached in adjacent, near-identical fields. Without binding each result to
        // the command that produced it, a one-token slip in either initializer would make this
        // comparison a self-comparison that passes while proving nothing.
        AssertCanonicalCommand(canonical);
        AssertForcedRecommendedCommand(forced);
        canonical.Command.ShouldNotBe(forced.Command);

        (string canonicalWarnings, string canonicalErrors) = AssertZeroWarningZeroErrorBuild(
            canonical.ExitCode,
            canonical.Output,
            "canonical Release solution build");
        (string forcedWarnings, string forcedErrors) = AssertZeroWarningZeroErrorBuild(
            forced.ExitCode,
            forced.Output,
            "forced-Recommended Release solution build");

        // After central activation the forced candidate is redundant for severity, but the summaries
        // must still match so a latent CLI-only gate cannot diverge from the activated Release gate.
        forcedWarnings.ShouldBe(canonicalWarnings);
        forcedErrors.ShouldBe(canonicalErrors);
    }

    /// <summary>
    /// The two heavy proofs compare build summaries, which stay identical if the "forced" leg
    /// silently stops forcing Recommended or starts demoting warnings. This cheap fact keeps the
    /// argument-level guards the deleted thirteen-project loop used to assert, without a build.
    /// </summary>
    [Fact]
    public void AnalyzerPolicy_SolutionBuildArguments_ForceRecommendedWithoutWeakeningWarnings()
    {
        string[] canonical = SolutionBuildArguments(forceRecommended: false);
        string[] forced = SolutionBuildArguments(forceRecommended: true);

        forced.ShouldContain("-p:AnalysisMode=Recommended");
        canonical.ShouldNotContain("-p:AnalysisMode=Recommended");
        forced.ShouldBe([.. canonical, "-p:AnalysisMode=Recommended"]);

        foreach (string[] arguments in new[] { canonical, forced })
        {
            arguments.ShouldContain("Hexalith.FrontComposer.slnx");
            arguments.ShouldContain("--no-incremental");
            arguments.ShouldBe(arguments.Where(static argument =>
                !argument.StartsWith("-p:TreatWarningsAsErrors=", StringComparison.Ordinal)
                && !argument.StartsWith("-p:WarningsNotAsErrors=", StringComparison.Ordinal)
                && !argument.StartsWith("-p:NoWarn=", StringComparison.Ordinal)).ToArray());
        }
    }

    private static void AssertCanonicalCommand(SolutionBuildResult result)
    {
        result.Command.ShouldBe(
            string.Join(' ', SolutionBuildArguments(forceRecommended: false)),
            "the canonical leg must be the build launched without -p:AnalysisMode=Recommended");
        result.Command.ShouldNotContain("-p:AnalysisMode=Recommended");
    }

    private static void AssertForcedRecommendedCommand(SolutionBuildResult result)
    {
        result.Command.ShouldBe(
            string.Join(' ', SolutionBuildArguments(forceRecommended: true)),
            "the forced leg must be the build launched with -p:AnalysisMode=Recommended");
        result.Command.ShouldContain("-p:AnalysisMode=Recommended");
    }

    [Theory]
    [InlineData("\"listed packable project files\"", "invalid exactScope")]
    [InlineData("\"three unsupported sample fixture properties\"", "invalid exactScope")]
    [InlineData("\"repository\"", "invalid exactScope")]
    [InlineData("{\"locations\":[\"repository\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"three unsupported sample fixture properties\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"../Directory.Build.props\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"/abs/path.cs\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"src\\\\Hexalith.FrontComposer.Contracts\\\\Diagnostics\\\\FcDiagnosticIds.cs\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"src/**.cs\"]}", "wildcard production scope")]
    [InlineData("{\"locations\":[\"src/**/*.cs\"]}", "wildcard production scope")]
    [InlineData("{\"locations\":[\"tests/**.cs\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[\"src/Hexalith.FrontComposer.Contracts/Communication/QueryResult.cs#Missing\"]}", "invalid exactScope location")]
    [InlineData("{\"locations\":[42]}", "invalid exactScope location")]
    [InlineData("{\"warningControls\":[\"msbuild-root-analysis-mode\"]}", "invalid exactScope warning-control reference")]
    [InlineData("{\"warningControls\":[\"msbuild-root-twae\",\"msbuild-root-twae\"]}", "invalid exactScope warning-control reference")]
    [InlineData("{\"locations\":[\"Directory.Build.props\"]}", "warning control absent from exactScope")]
    public void AnalyzerPolicyRejectsUnverifiableDispositionScope(string scopeJson, string reason)
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        RequiredArray(ledger, "dispositions")[0]!["exactScope"] = JsonNode.Parse(scopeJson);

        ValidateDocument(ledger, ReadRepositoryInputs(root))
            .ShouldContain(error => error.Contains(reason, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("three unsupported sample fixture properties")]
    [InlineData("listed packable project files")]
    [InlineData("repository")]
    [InlineData("../Directory.Build.props")]
    [InlineData("/abs/path.cs")]
    [InlineData("C:/abs/path.cs")]
    [InlineData("src\\Hexalith.FrontComposer.Contracts\\Diagnostics\\FcDiagnosticIds.cs")]
    [InlineData("src/**/*.cs")]
    [InlineData("src/**.cs")]
    [InlineData("src/?.cs")]
    [InlineData("**/*.cs")]
    [InlineData("tests/Foo .cs")]
    [InlineData("tests//Foo.cs")]
    [InlineData(".cs")]
    public void ValidateSafePath_FreeProseAndUnsafePaths_AreRejected(string path)
    {
        List<string> errors = [];

        ValidateSafePath(path, "test-subject", errors);

        errors.ShouldContain($"unsafe path for test-subject: {path}");
    }

    [Theory]
    [InlineData("src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs")]
    [InlineData("Directory.Build.props")]
    [InlineData(".editorconfig")]
    [InlineData("tests/Hexalith.FrontComposer.SourceTools.Tests/Drift/Regression/DriftCultureCollection.cs")]
    [InlineData("tests/**.cs")]
    [InlineData("tests/**/*.cs")]
    public void ValidateSafePath_ConcretePathsAndTestOnlyGlobs_Pass(string path)
    {
        List<string> errors = [];

        ValidateSafePath(path, "test-subject", errors);

        errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("three unsupported sample fixture properties")]
    [InlineData("listed packable project files")]
    [InlineData("repository")]
    [InlineData("src/**/*.cs")]
    public void FindingPath_FreeProseOrWildcardProductionPath_IsRejectedByLedgerValidator(string path)
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        RequiredObject(RequiredArray(ledger, "findings")[0], "finding")["path"] = path;

        ValidateDocument(ledger, ReadRepositoryInputs(root))
            .ShouldContain(error => error.Contains("unsafe path for finding ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("design-ca1000-generic-static-compatibility")]
    [InlineData("hfc1002-fixture-narrowing")]
    public void AnalyzerPolicyRejectsUnrelatedFilesForApprovedSuppressions(string key)
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        JsonObject disposition = RequiredArray(ledger, "dispositions")
            .Select(static item => RequiredObject(item, "disposition"))
            .Single(candidate => StringValue(candidate, "key") == key);
        disposition["exactScope"] = new JsonObject { ["locations"] = new JsonArray("Directory.Build.props") };

        ValidateDocument(ledger, ReadRepositoryInputs(root))
            .ShouldContain(error => error == $"approved suppression exact scope drift for {key}");
    }

    /// <summary>Checks advisory and blocking review-date boundaries without depending on the clock.</summary>
    [Theory]
    [InlineData("2027-02-01", null, null)]
    [InlineData("2027-01-31", 30, null)]
    [InlineData("2027-01-01", 0, null)]
    [InlineData("2026-12-31", null, "expired review date for example-control")]
    [InlineData("31/01/2027", null, "unparseable review date for example-control: 31/01/2027")]
    public void AnalyzerPolicyWarnsOnlyWithinTheUpcomingReviewWindow(
        string date,
        int? expectedDaysRemaining,
        string? expectedError)
    {
        JsonObject disposition = new()
        {
            ["reviewDate"] = date,
            ["owner"] = "Example Owner",
        };
        List<string> errors = [];
        List<string> warnings = [];

        ValidateReviewDate(disposition, "example-control", new DateOnly(2027, 1, 1), errors, warnings.Add);

        if (expectedDaysRemaining is int days)
        {
            warnings.ShouldBe(
                [$"Analyzer exception review due for example-control (owner: Example Owner, review date: {date}, UTC days remaining: {days})."]);
        }
        else
        {
            warnings.ShouldBeEmpty();
        }

        if (expectedError is not null)
        {
            errors.ShouldBe([expectedError]);
        }
        else
        {
            errors.ShouldBeEmpty();
        }
    }

    /// <summary>Verifies that the full ledger validator emits only the due row to the supplied reporter.</summary>
    [Fact]
    public void AnalyzerPolicyReportsDueReviewsFromTheLedger()
    {
        string root = TestRepository.RepositoryRoot();
        JsonObject ledger = LoadLedger(root);
        JsonArray dispositions = RequiredArray(ledger, "dispositions");
        foreach (JsonNode? item in dispositions)
        {
            RequiredObject(item, "disposition")["reviewDate"] = "2027-02-01";
        }

        JsonObject due = RequiredObject(dispositions[0], "disposition");
        due["reviewDate"] = "2027-01-31";
        List<string> warnings = [];

        string[] errors = ValidateDocument(
            ledger,
            ReadRepositoryInputs(root),
            warnings.Add,
            new DateOnly(2027, 1, 1));

        errors.ShouldBeEmpty();
        string key = StringValue(due, "key");
        string owner = StringValue(due, "owner");
        warnings.ShouldBe(
            [$"Analyzer exception review due for {key} (owner: {owner}, review date: 2027-01-31, UTC days remaining: 30)."]);
    }

    private static void PublishReviewWarnings(List<string> reviewWarnings)
    {
        if (reviewWarnings.Count == 0)
        {
            return;
        }

        foreach (string warning in reviewWarnings)
        {
            TestContext.Current.AddWarning(warning);
        }

        // Native dotnet test can hide successful xUnit result warnings in its terminal.
        // GitHub Actions renders the per-step summary directly without changing the runner.
        string? summaryPath = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (string.IsNullOrWhiteSpace(summaryPath))
        {
            return;
        }

        // Render ledger text inside an indented code block so it cannot change the Markdown structure.
        StringBuilder summary = new("\n### Upcoming analyzer exception reviews\n\n");
        foreach (string warning in reviewWarnings)
        {
            _ = summary.Append("    ").AppendLine(warning.ReplaceLineEndings(" "));
        }

        try
        {
            File.AppendAllText(summaryPath, summary.ToString());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TestContext.Current.AddWarning("Could not write analyzer exception advisories to the GitHub Actions step summary.");
        }
    }

    private static void ValidateReviewDate(
        JsonObject disposition,
        string key,
        DateOnly today,
        List<string> errors,
        Action<string>? reportWarning)
    {
        // Keep exact, invariant parsing and past-due failure independent of the warning sink.
        string date = StringValue(disposition, "reviewDate");
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly reviewDate))
        {
            errors.Add($"unparseable review date for {key}: {date}");
            return;
        }

        if (reviewDate < today)
        {
            errors.Add($"expired review date for {key}");
            return;
        }

        int daysRemaining = reviewDate.DayNumber - today.DayNumber;
        if (daysRemaining <= ReviewWarningDays && reportWarning is not null)
        {
            string owner = StringValue(disposition, "owner");
            reportWarning(FormattableString.Invariant(
                $"Analyzer exception review due for {key} (owner: {owner}, review date: {date}, UTC days remaining: {daysRemaining})."));
        }
    }

    /// <summary>Checks census totals against measured breakdowns, including coherent alternative counts.</summary>
    [Theory]
    [InlineData(null, 3, 5, 6, null)]
    [InlineData(null, 4, 5, 6, "approved Naming census count drift")]
    [InlineData(null, 3, 6, 6, "refreshed Naming census count drift")]
    [InlineData(null, 3, 5, 7, "refreshed Recommended census count drift")]
    [InlineData("{}", 3, 5, 6, "invalid approved census categories")]
    [InlineData("{\"Naming\":3,\"Performance\":\"1\"}", 3, 5, 6, "invalid approved census categories")]
    [InlineData("{\"Naming\":3,\"Performance\":-1}", 3, 5, 6, "invalid approved census categories")]
    [InlineData("{\"Performance\":4}", 3, 5, 6, "invalid approved census categories")]
    public void AnalyzerPolicyReconcilesCensusBreakdowns(
        string? categoryJson,
        int baselineNaming,
        int refreshedNaming,
        int refreshedRecommended,
        string? expectedError)
    {
        JsonObject baseline = new()
        {
            ["recommendedFindings"] = 4,
            ["namingFindings"] = baselineNaming,
            ["categories"] = categoryJson is null
                ? new JsonObject { ["Naming"] = 3, ["Performance"] = 1 }
                : JsonNode.Parse(categoryJson),
        };
        JsonObject refreshed = new()
        {
            ["recommendedFindings"] = refreshedRecommended,
            ["namingFindings"] = refreshedNaming,
            ["diagnostics"] = new JsonObject { ["CA1707"] = 4, ["CA1711"] = 1 },
        };
        Dictionary<string, long> refreshedByDiagnostic = new(StringComparer.Ordinal)
        {
            ["CA1707"] = 4,
            ["CA1711"] = 1,
        };
        List<string> errors = [];

        ValidateCensusBreakdowns(baseline, refreshed, refreshedByDiagnostic, errors);

        if (expectedError is null)
        {
            errors.ShouldBeEmpty();
        }
        else
        {
            errors.ShouldBe([expectedError]);
        }
    }

    private static void ValidateCensusBreakdowns(
        JsonObject baseline,
        JsonObject refreshed,
        Dictionary<string, long> refreshedByDiagnostic,
        List<string> errors)
    {
        Dictionary<string, int>? refreshedDiagnostics = ReadCensusBuckets(refreshed["diagnostics"]);
        long? refreshedNaming = null;
        if (refreshedDiagnostics is null)
        {
            errors.Add("invalid refreshed census diagnostics");
        }
        else
        {
            refreshedNaming = refreshedDiagnostics.Values.Sum(static value => (long)value);
            if (!CensusCountMatches(refreshed, "namingFindings", refreshedNaming.Value))
            {
                errors.Add("refreshed Naming census count drift");
            }

            if (refreshedDiagnostics.Count != refreshedByDiagnostic.Count
                || refreshedDiagnostics.Any(pair =>
                    !refreshedByDiagnostic.TryGetValue(pair.Key, out long count) || count != pair.Value))
            {
                errors.Add("refreshed diagnostic census does not match finding rows");
            }
        }

        Dictionary<string, int>? baselineCategories = ReadCensusBuckets(baseline["categories"]);
        if (baselineCategories is null || !baselineCategories.TryGetValue("Naming", out int baselineNaming))
        {
            errors.Add("invalid approved census categories");
            return;
        }

        long baselineRecommended = baselineCategories.Values.Sum(static value => (long)value);
        if (!CensusCountMatches(baseline, "recommendedFindings", baselineRecommended))
        {
            errors.Add("approved Recommended census count drift");
        }

        if (!CensusCountMatches(baseline, "namingFindings", baselineNaming))
        {
            errors.Add("approved Naming census count drift");
        }

        // Story 11.20 recorded unchanged non-Naming categories between the approved and refreshed builds.
        if (refreshedNaming is long named
            && !CensusCountMatches(refreshed, "recommendedFindings", baselineRecommended - baselineNaming + named))
        {
            errors.Add("refreshed Recommended census count drift");
        }
    }

    private static Dictionary<string, int>? ReadCensusBuckets(JsonNode? node)
    {
        if (node is not JsonObject breakdown || breakdown.Count == 0)
        {
            return null;
        }

        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        foreach ((string key, JsonNode? value) in breakdown)
        {
            if (string.IsNullOrWhiteSpace(key)
                || value is not JsonValue jsonValue
                || !jsonValue.TryGetValue(out int count)
                || count <= 0)
            {
                return null;
            }

            counts.Add(key, count);
        }

        return counts;
    }

    private static int ReadFindingCount(JsonObject finding, string key, string field, List<string> errors)
    {
        if (TryGetInt(finding, field, out int count) && count >= 0)
        {
            return count;
        }

        errors.Add($"invalid {field} for finding {key}: expected a non-negative integer");
        return 0;
    }

    private static bool CensusCountMatches(JsonObject census, string field, long expected)
        => TryGetInt(census, field, out int count) && count == expected;

    private static string[] ValidateDocument(
        JsonObject ledger,
        AnalyzerPolicyRepositoryInputs inputs,
        Action<string>? reportReviewWarning = null,
        DateOnly? utcDate = null)
    {
        IReadOnlySet<string> trackedFiles = inputs.TrackedFiles;
        List<string> errors = [];
        RequireValue(ledger, "schemaVersion", errors);
        RequireValue(ledger, "contractId", errors);
        RequireValue(ledger, "decision", errors);
        RequireValue(ledger, "owner", errors);
        RequireValue(ledger, "approval", errors);

        JsonObject baseline = RequiredObject(ledger, "baseline");
        JsonObject refreshed = RequiredObject(ledger, "refreshedCensus");
        JsonObject implementation = RequiredObject(ledger, "implementationSnapshot");
        JsonObject toolchain = RequiredObject(ledger, "toolchain");
        foreach (string field in new[] { "commit", "sdk", "msbuild", "roslyn", "utcDate", "command" })
        {
            RequireValue(refreshed, field, errors);
        }

        foreach (string field in new[] { "sdk", "msbuild", "roslyn" })
        {
            RequireValue(toolchain, field, errors);
        }

        JsonObject postPolicy = RequiredObject(ledger, "postPolicyCensus");
        foreach (string field in new[] { "sourceCommit", "utcDate", "command", "ownership" })
        {
            RequireValue(postPolicy, field, errors);
        }

        if (IntValue(postPolicy, "namingFindings") != 0)
        {
            errors.Add("postPolicyCensus namingFindings must be 0");
        }

        ValidateCommit(StringValue(postPolicy, "sourceCommit"), "postPolicyCensus sourceCommit", errors);

        if (!string.Equals(StringValue(ledger, "schemaVersion"), "2.0", StringComparison.Ordinal))
        {
            errors.Add("unsupported schemaVersion");
        }

        JsonArray dispositions = RequiredArray(ledger, "dispositions");
        HashSet<string> dispositionKeys = new(StringComparer.Ordinal);
        DateOnly today = utcDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (JsonNode? item in dispositions)
        {
            JsonObject disposition = RequiredObject(item, "disposition");
            foreach (string field in _requiredDispositionFields)
            {
                RequireValue(disposition, field, errors);
            }

            string key = StringValue(disposition, "key");
            if (!dispositionKeys.Add(key))
            {
                errors.Add($"duplicate disposition key {key}");
            }

            string decision = StringValue(disposition, "decision");
            if (decision is not ("remain" or "narrow" or "move" or "fix"))
            {
                errors.Add($"invalid decision for {key}");
            }

            ValidateReviewDate(disposition, key, today, errors, reportReviewWarning);

            string decisionDateText = StringValue(disposition, "decisionDate");
            if (!DateOnly.TryParseExact(
                    decisionDateText,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                errors.Add($"unparseable decision date for {key}: {decisionDateText}");
            }

            if (decision == "move" && string.IsNullOrWhiteSpace(StringValue(disposition, "followUpStory")))
            {
                errors.Add($"move disposition {key} has no follow-up story");
            }
        }

        JsonArray findings = RequiredArray(ledger, "findings");
        HashSet<string> findingKeys = new(StringComparer.Ordinal);
        long baselineCount = 0;
        long refreshedCount = 0;
        long implementationCount = 0;
        long outcomeCount = 0;
        Dictionary<string, long> refreshedByDiagnostic = new(StringComparer.Ordinal);
        foreach (JsonNode? item in findings)
        {
            JsonObject finding = RequiredObject(item, "finding");
            foreach (string field in new[]
            {
                "key", "diagnosticId", "project", "targetFramework", "path", "lineOrSymbol",
                "generatedSource", "dispositionKey", "baselineCount", "refreshedCount",
                "implementationCount", "policyOutcomeCount",
            })
            {
                RequireValue(finding, field, errors);
            }

            string key = StringValue(finding, "key");
            if (!findingKeys.Add(key))
            {
                errors.Add($"duplicate finding key {key}");
            }

            string dispositionKey = StringValue(finding, "dispositionKey");
            if (!dispositionKeys.Contains(dispositionKey))
            {
                errors.Add($"unmatched finding disposition {dispositionKey}");
            }

            ValidateSafePath(StringValue(finding, "path"), $"finding {key}", errors);
            baselineCount += ReadFindingCount(finding, key, "baselineCount", errors);
            int refreshedForFinding = ReadFindingCount(finding, key, "refreshedCount", errors);
            refreshedCount += refreshedForFinding;
            if (finding["diagnosticId"] is not JsonValue idNode
                || !idNode.TryGetValue(out string? diagnosticId)
                || string.IsNullOrWhiteSpace(diagnosticId))
            {
                errors.Add($"invalid diagnosticId for finding {key}: expected a non-empty string");
            }
            else if (refreshedForFinding > 0)
            {
                refreshedByDiagnostic[diagnosticId] = refreshedByDiagnostic.GetValueOrDefault(diagnosticId) + refreshedForFinding;
            }

            implementationCount += ReadFindingCount(finding, key, "implementationCount", errors);
            outcomeCount += ReadFindingCount(finding, key, "policyOutcomeCount", errors);
        }

        if (!CensusCountMatches(baseline, "namingFindings", baselineCount)
            || !CensusCountMatches(refreshed, "namingFindings", refreshedCount)
            || !CensusCountMatches(implementation, "namingFindings", implementationCount)
            || !CensusCountMatches(implementation, "policyOutcomeNamingFindings", outcomeCount))
        {
            errors.Add("finding count drift");
        }

        ValidateCensusBreakdowns(baseline, refreshed, refreshedByDiagnostic, errors);

        JsonArray controls = RequiredArray(ledger, "warningControls");
        Dictionary<string, string> controlOwners = new(StringComparer.Ordinal);
        foreach (JsonNode? item in controls)
        {
            JsonObject control = RequiredObject(item, "control");
            foreach (string field in new[]
            {
                "key", "sourceKind", "mechanism", "dispositionKey",
            })
            {
                RequireValue(control, field, errors);
            }

            string key = StringValue(control, "key");
            string dispositionKey = StringValue(control, "dispositionKey");
            if (!controlOwners.TryAdd(key, dispositionKey))
            {
                errors.Add($"duplicate warning control key {key}");
            }

            if (!dispositionKeys.Contains(dispositionKey))
            {
                errors.Add($"unmatched control disposition for {key}");
            }

            string sourceKind = StringValue(control, "sourceKind");
            string path = StringValue(control, "path");
            string property = StringValue(control, "property");
            string value = StringValue(control, "value");
            string[] diagnosticIds = StringArray(control, "diagnosticIds");
            if (sourceKind == "msbuild")
            {
                RequireValue(control, "path", errors);
                RequireValue(control, "property", errors);
                if (!trackedFiles.Contains(path) || !IsMsBuildFile(path))
                {
                    errors.Add($"invalid MSBuild warning-control path for {key}: {path}");
                }

                if (IsScalarMsBuildWarningProperty(property))
                {
                    RequireValue(control, "propertyValue", errors);
                    if (control.ContainsKey("diagnosticIds")
                        || control.ContainsKey("value")
                        || control.ContainsKey("section")
                        || control.ContainsKey("paths"))
                    {
                        errors.Add($"invalid scalar MSBuild shape for {key}");
                    }
                }
                else if (IsListMsBuildWarningProperty(property))
                {
                    if (diagnosticIds.Length == 0
                        || diagnosticIds.Any(static id => string.IsNullOrWhiteSpace(id)))
                    {
                        errors.Add($"missing or empty diagnosticIds for {key}");
                    }

                    if (control.ContainsKey("propertyValue")
                        || control.ContainsKey("value")
                        || control.ContainsKey("section")
                        || control.ContainsKey("paths"))
                    {
                        errors.Add($"invalid list MSBuild shape for {key}");
                    }
                }
                else
                {
                    errors.Add($"unsupported MSBuild warning-control property for {key}: {property}");
                }
            }
            else if (sourceKind == "editorconfig")
            {
                foreach (string field in new[] { "path", "section", "property", "value", "diagnosticIds" })
                {
                    RequireValue(control, field, errors);
                }

                string section = StringValue(control, "section");
                if (path != ".editorconfig" || !IsApprovedEditorConfigScope(section, property, value, trackedFiles))
                {
                    errors.Add($"invalid EditorConfig warning-control scope for {key}: {section}");
                }

                if (diagnosticIds.Length == 0
                    || diagnosticIds.Any(static id => string.IsNullOrWhiteSpace(id))
                    || control.ContainsKey("propertyValue"))
                {
                    errors.Add($"invalid diagnostic control shape for {key}");
                }

                Match diagnosticProperty = Regex.Match(
                    property,
                    @"^dotnet_diagnostic\.(?<id>[^.]+)\.severity$",
                    RegexOptions.CultureInvariant);
                // Ordinal throughout: the canonical parity key is built from these exact strings,
                // so a case-only difference would pass here and still drift the key.
                if (!diagnosticProperty.Success)
                {
                    // Skipping the agreement check for an unrecognized property would accept any
                    // diagnosticIds payload beside it. An editorconfig warning control is a
                    // per-diagnostic severity row or it is not this shape.
                    errors.Add($"unsupported editorconfig warning-control property for {key}: {property}");
                }
                else if (!diagnosticIds.SequenceEqual(
                    [diagnosticProperty.Groups["id"].Value],
                    StringComparer.Ordinal))
                {
                    errors.Add($"diagnosticIds/property mismatch for {key}");
                }
            }
            else if (sourceKind == "diagnostic-suppressor")
            {
                RequireValue(control, "project", errors);
                if (path != TestSuppressionProps
                    || StringValue(control, "project") != TestSuppressionProject
                    || !trackedFiles.Contains(TestSuppressionProject)
                    || !diagnosticIds.SequenceEqual([TestSuppressionId], StringComparer.Ordinal))
                {
                    errors.Add($"invalid test diagnostic suppressor scope for {key}");
                }
            }
            else if (sourceKind is "pragma" or "suppression-attribute" or "emitter-pragma")
            {
                foreach (string field in new[] { "paths", "entryCount", "diagnosticIds" })
                {
                    RequireValue(control, field, errors);
                }

                // A census row is either populated or an explicit zero row; `paths`, `entryCount`,
                // and `diagnosticIds` must agree in both directions. That closes the empty-array
                // hole the sibling shapes already reject without invalidating the deliberate
                // zero-entry rows that record the absence of a suppression mechanism.
                string[] controlPaths = StringArray(control, "paths");
                bool populated = IntValue(control, "entryCount") > 0;
                if (populated != (diagnosticIds.Length > 0) || populated != (controlPaths.Length > 0))
                {
                    errors.Add($"entryCount, paths, and diagnosticIds disagree for {key}");
                }

                if (diagnosticIds.Any(static id => string.IsNullOrWhiteSpace(id))
                    || controlPaths.Any(static path => string.IsNullOrWhiteSpace(path)))
                {
                    errors.Add($"missing or empty diagnosticIds for {key}");
                }

                foreach (string controlPath in controlPaths)
                {
                    if (!trackedFiles.Contains(controlPath) || !controlPath.EndsWith(".cs", StringComparison.Ordinal))
                    {
                        errors.Add($"invalid source warning-control path for {key}: {controlPath}");
                    }
                }

                if (control.ContainsKey("propertyValue") || control.ContainsKey("value"))
                {
                    errors.Add($"invalid source control shape for {key}");
                }
            }
            else
            {
                errors.Add($"unsupported warning-control sourceKind for {key}: {sourceKind}");
            }

            RejectUnexpectedWarningControlFields(control, key, sourceKind, property, errors);

            // NoWarn silences a CA rule; WarningsNotAsErrors demotes it back to a warning and so
            // neutralises the canonical TreatWarningsAsErrors=true; WarningsAsErrors re-manages
            // severity per rule at root scope. All three belong in EditorConfig at an exact scope,
            // never in root MSBuild policy, so all three are policed identically.
            if (sourceKind == "msbuild"
                && property is "NoWarn" or "WarningsNotAsErrors" or "WarningsAsErrors"
                && IsRootPolicyPath(path)
                && diagnosticIds.Any(static id => id.StartsWith("CA", StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add($"root {property} contains a CA entry in {key}");
            }

            // Catch every shape of bulk/category disable in any EditorConfig section. Path-scoped
            // category disables are still category-wide suppressions and are forbidden.
            if (sourceKind == "editorconfig"
                && (property.StartsWith("dotnet_analyzer_diagnostic.category-", StringComparison.Ordinal)
                    || property == "dotnet_analyzer_diagnostic.severity")
                && value is "none" or "silent" or "suggestion" or "hidden")
            {
                errors.Add($"root/category CA category disable in {key}");
            }
        }

        errors.AddRange(ValidateDispositionScopes(dispositions, controlOwners, inputs));
        ValidateSourceSuppressionDisposition(
            ledger,
            inputs,
            "design-ca1000-generic-static-compatibility",
            "CA1000",
            [
                "src/Hexalith.FrontComposer.Contracts/Communication/QueryResult.cs#NotModified",
                "src/Hexalith.FrontComposer.Contracts/Communication/QueryResult.cs#NotModifiedFromCache",
                "src/Hexalith.FrontComposer.Testing/ProjectionTestDataBuilder.cs#BuildMany",
            ],
            errors);
        ValidateSourceSuppressionDisposition(
            ledger,
            inputs,
            "hfc1002-fixture-narrowing",
            "HFC1002",
            [
                "samples/Counter/Counter.Domain/CounterProjection.cs#Metadata",
                "samples/Counter/Counter.Specimens.Domain/SpecimenFormattingProjection.cs#Approvers",
                "samples/Counter/Counter.Specimens.Domain/SpecimenFormattingProjection.cs#OpaquePayload",
                "tests/Hexalith.FrontComposer.Shell.Tests/Generated/BadgeProjection.cs#Metadata",
            ],
            errors);


        string[] approvedCa1707Sections =
        [
            "[src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs]",
        ];
        string[] ca1707Sections = controls
            .Select(static item => RequiredObject(item, "control"))
            .Where(static control =>
                string.Equals(StringValue(control, "sourceKind"), "editorconfig", StringComparison.Ordinal)
                && string.Equals(
                    StringValue(control, "property"),
                    "dotnet_diagnostic.CA1707.severity",
                    StringComparison.Ordinal))
            .Select(static control => StringValue(control, "section"))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (!ca1707Sections.SequenceEqual(approvedCa1707Sections.Order(StringComparer.Ordinal), StringComparer.Ordinal))
        {
            errors.Add(
                "CA1707 EditorConfig must contain only the exact Contracts exemption; found: "
                + string.Join(", ", ca1707Sections));
        }

        return [.. errors];
    }

    private static string[] ValidateDispositionScopes(
        JsonArray dispositions,
        Dictionary<string, string> controlOwners,
        AnalyzerPolicyRepositoryInputs inputs)
    {
        List<string> errors = [];
        HashSet<string> unreferencedControls = new(controlOwners.Keys, StringComparer.Ordinal);
        foreach (JsonNode? item in dispositions)
        {
            JsonObject disposition = RequiredObject(item, "disposition");
            string key = StringValue(disposition, "key");
            if (disposition["exactScope"] is not JsonObject { Count: > 0 } scope
                || scope.Any(static field =>
                    field.Key is not ("locations" or "warningControls")
                    || field.Value is not JsonArray { Count: > 0 }))
            {
                errors.Add($"invalid exactScope for {key}: expected nonempty locations or warningControls arrays");
                continue;
            }

            if (scope["locations"] is JsonArray locations)
            {
                HashSet<string> seen = new(StringComparer.Ordinal);
                foreach (JsonNode? locationNode in locations)
                {
                    string location = ReadScopeValue(locationNode) ?? string.Empty;
                    if (location.StartsWith("src/", StringComparison.Ordinal) && ContainsGlob(location))
                    {
                        errors.Add($"wildcard production scope for {key}: {location}");
                    }
                    else if (!seen.Add(location) || !IsExactLocation(location, inputs))
                    {
                        errors.Add($"invalid exactScope location for {key}: {location}");
                    }
                }
            }

            if (scope["warningControls"] is JsonArray warningControls)
            {
                foreach (JsonNode? controlNode in warningControls)
                {
                    string control = ReadScopeValue(controlNode) ?? string.Empty;
                    if (!controlOwners.TryGetValue(control, out string? owner)
                        || owner != key
                        || !unreferencedControls.Remove(control))
                    {
                        errors.Add($"invalid exactScope warning-control reference for {key}: {control}");
                    }
                }
            }
        }

        errors.AddRange(unreferencedControls.Select(static key => $"warning control absent from exactScope: {key}"));
        return [.. errors];
    }

    private static string? ReadScopeValue(JsonNode? node)
        => node is JsonValue value && value.TryGetValue<string>(out string? text) ? text : null;

    private static bool IsExactLocation(string location, AnalyzerPolicyRepositoryInputs inputs)
    {
        string[] parts = location.Split('#', 2);
        string path = parts[0];
        if (!inputs.TrackedFiles.Contains(path)
            || ContainsGlob(path)
            || path.Contains('\\')
            || path.Contains(':')
            || !(IsMsBuildFile(path) || path.EndsWith(".cs", StringComparison.Ordinal) || path == ".editorconfig"))
        {
            return false;
        }

        if (parts.Length == 1)
        {
            return true;
        }

        string member = parts[1];
        if (!path.EndsWith(".cs", StringComparison.Ordinal) || !SyntaxFacts.IsValidIdentifier(member))
        {
            return false;
        }

        return FindScopeMember(inputs, path, member) is not null;
    }

    private static MemberDeclarationSyntax? FindScopeMember(
        AnalyzerPolicyRepositoryInputs inputs,
        string path,
        string member)
    {
        SyntaxNode syntax = inputs.ReadSourceRoot(path);
        MemberDeclarationSyntax[] matches = syntax.DescendantNodes().OfType<MemberDeclarationSyntax>()
            .Where(node => node switch
            {
                MethodDeclarationSyntax method => method.Identifier.ValueText == member,
                PropertyDeclarationSyntax property => property.Identifier.ValueText == member,
                _ => false,
            })
            .Take(2)
            .ToArray();
        return matches is [MemberDeclarationSyntax match] ? match : null;
    }

    private static void ValidateSourceSuppressionDisposition(
        JsonObject ledger,
        AnalyzerPolicyRepositoryInputs inputs,
        string key,
        string diagnosticId,
        string[] exactLocations,
        List<string> errors)
    {
        if (!TryFindDisposition(ledger, key, errors, out JsonObject? disposition) || disposition is null)
        {
            return;
        }

        if (!HasExactScopeLocations(disposition, exactLocations))
        {
            errors.Add($"approved suppression exact scope drift for {key}");
            return;
        }

        foreach (string location in exactLocations)
        {
            string[] parts = location.Split('#', 2);
            MemberDeclarationSyntax? member = FindScopeMember(inputs, parts[0], parts[1]);
            if (member is null || member.AttributeLists.SelectMany(static list => list.Attributes)
                    .Count(attribute => SuppressionDiagnosticId(attribute) == diagnosticId) != 1)
            {
                errors.Add($"expected one direct {diagnosticId} suppression at {location} for {key}");
            }
        }
    }

    private static bool ContainsGlob(string path)
        => path.IndexOfAny(['*', '?', '[', '{']) >= 0;

    private static bool IsApprovedEditorConfigScope(
        string section,
        string property,
        string value,
        IReadOnlySet<string> trackedFiles)
    {
        if (section.Length < 3 || section[0] != '[' || section[^1] != ']')
        {
            return false;
        }

        string selector = section[1..^1];
        return selector switch
        {
            "*.cs" => (property, value) is
                ("dotnet_diagnostic.CA1062.severity", "warning")
                or ("dotnet_diagnostic.CA1822.severity", "warning")
                or ("dotnet_diagnostic.CA2007.severity", "warning")
                or ("dotnet_diagnostic.CA1014.severity", "none")
                or ("dotnet_diagnostic.CS1591.severity", "none"),
            "src/Hexalith.FrontComposer.Contracts/Attributes/**.cs"
                or "src/Hexalith.FrontComposer.Contracts/Rendering/**.cs"
                or "src/Hexalith.FrontComposer.Contracts/Mcp/**.cs"
                or "src/Hexalith.FrontComposer.Contracts/Conformance/**.cs"
                => property == "dotnet_diagnostic.CS1591.severity" && value == "warning",
            "references/Hexalith.Platform/DaprSelfHostedMtls.cs" => (property, value) is
                ("dotnet_diagnostic.CA1050.severity", "none")
                or ("dotnet_diagnostic.CA1859.severity", "none"),
            _ => selector.Contains('/') && !ContainsGlob(selector) && trackedFiles.Contains(selector),
        };
    }

    private static string[] ValidateControlParity(JsonObject ledger, string[] configuredKeys)
    {
        string[] ledgerKeys = RequiredArray(ledger, "warningControls")
            .Select(static item => CanonicalLedgerControl(RequiredObject(item, "control")))
            .Order(StringComparer.Ordinal)
            .ToArray();
        return ValidateParity(ledgerKeys, configuredKeys);
    }

    private static string[] ValidateStory1122Evidence(JsonObject ledger)
    {
        List<string> errors = [];
        JsonObject census = RequiredObject(ledger, "story1122Census");
        JsonObject completion = RequiredObject(ledger, "story1122Completion");
        foreach (string field in new[]
        {
            "commit", "historicalImplementationBaseline", "sdk", "msbuild", "roslyn", "utcDate",
            "command", "generatedCodeTreatment", "driftFromStory1121Handoff", "note",
        })
        {
            RequireValue(census, field, errors);
        }

        ValidateCommit(StringValue(census, "commit"), "Story 11.22 census commit", errors);
        ValidateCommit(StringValue(census, "historicalImplementationBaseline"), "Story 11.22 historical implementation baseline", errors);
        ValidateVersion(StringValue(census, "sdk"), threeComponents: true, "Story 11.22 census SDK", errors);
        ValidateVersion(StringValue(census, "msbuild"), threeComponents: false, "Story 11.22 census MSBuild", errors);
        ValidateVersion(StringValue(census, "roslyn"), threeComponents: true, "Story 11.22 census Roslyn", errors);
        ValidateUtcTimestamp(StringValue(census, "utcDate"), "Story 11.22 census UTC date", errors);

        JsonObject byProject = RequiredObject(census, "byProject");
        RequireCount(byProject, "Hexalith.FrontComposer.SourceTools.Tests", 229, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Shell.Tests", 70, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Mcp.Tests", 25, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Testing.Tests", 7, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Contracts.Tests", 6, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Shell.Tests.Bench", 4, errors);
        RequireCount(byProject, "Hexalith.FrontComposer.Cli.Tests", 2, errors);
        RequireCount(byProject, "Counter.Web", 2, errors);
        if (byProject.Count != 8)
        {
            errors.Add($"Story 11.22 project census is not closed: {byProject.Count} rows");
        }

        JsonObject byDiagnostic = RequiredObject(census, "byDiagnostic");
        RequireCount(byDiagnostic, "CA1305", 195, errors);
        RequireCount(byDiagnostic, "CA1859", 65, errors);
        RequireCount(byDiagnostic, "CA1861", 23, errors);
        RequireCount(byDiagnostic, "CA1875", 12, errors);
        RequireCount(byDiagnostic, "CA2012", 12, errors);
        RequireCount(byDiagnostic, "CA1826", 7, errors);
        RequireCount(byDiagnostic, "CA1865", 7, errors);
        RequireCount(byDiagnostic, "CA2201", 4, errors);
        RequireCount(byDiagnostic, "CA1863", 4, errors);
        RequireCount(byDiagnostic, "CA1869", 3, errors);
        RequireCount(byDiagnostic, "CA2263", 2, errors);
        RequireCount(byDiagnostic, "CA2249", 2, errors);
        RequireCount(byDiagnostic, "CA1512", 2, errors);
        RequireCount(byDiagnostic, "CA1310", 2, errors);
        RequireCount(byDiagnostic, "CA1854", 1, errors);
        RequireCount(byDiagnostic, "CA1848", 1, errors);
        RequireCount(byDiagnostic, "CA1827", 1, errors);
        RequireCount(byDiagnostic, "CA1513", 1, errors);
        RequireCount(byDiagnostic, "CA1507", 1, errors);
        if (byDiagnostic.Count != 19)
        {
            errors.Add($"Story 11.22 diagnostic census is not closed: {byDiagnostic.Count} rows");
        }

        JsonObject byOrigin = RequiredObject(census, "byOrigin");
        RequireCount(byOrigin, "handAuthoredTest", 339, errors);
        RequireCount(byOrigin, "handAuthoredBenchmark", 4, errors);
        RequireCount(byOrigin, "sample", 2, errors);
        RequireCount(byOrigin, "product", 0, errors);
        RequireCount(byOrigin, "generatedTree", 0, errors);
        if (byOrigin.Count != 5)
        {
            errors.Add($"Story 11.22 origin census is not closed: {byOrigin.Count} rows");
        }

        JsonObject byLocation = RequiredObject(census, "byLocation");
        foreach ((string path, JsonNode? count) in byLocation)
        {
            ValidateSafePath(path, "Story 11.22 census location", errors);
            if (!TryGetInt(count, out int locationCount) || locationCount <= 0)
            {
                errors.Add(
                    TryGetInt(count, out _)
                        ? $"Story 11.22 census location has no findings: {path}"
                        : $"Story 11.22 non-integer count for byLocation:{path}");
            }
        }

        string recordedByLocationDigest = StringValue(census, "byLocationDigest");
        if (recordedByLocationDigest != Story1122ByLocationDigest
            || CanonicalCountDigest(byLocation) != Story1122ByLocationDigest)
        {
            errors.Add("Story 11.22 by-location path/count seal drift");
        }

        int visibleFindings = IntValue(census, "visibleFindings");
        bool projectSumOk = TrySumCounts(byProject, "byProject", errors, out int projectSum);
        bool diagnosticSumOk = TrySumCounts(byDiagnostic, "byDiagnostic", errors, out int diagnosticSum);
        bool originSumOk = TrySumCounts(byOrigin, "byOrigin", errors, out int originSum);
        bool locationSumOk = TrySumCounts(byLocation, "byLocation", errors, out int locationSum);
        if (visibleFindings != 345
            || !projectSumOk
            || !diagnosticSumOk
            || !originSumOk
            || !locationSumOk
            || projectSum != visibleFindings
            || diagnosticSum != visibleFindings
            || originSum != visibleFindings
            || locationSum != visibleFindings)
        {
            errors.Add("Story 11.22 census count drift");
        }

        JsonObject hiddenControlProbes = RequiredObject(census, "hiddenControlProbes");
        if (hiddenControlProbes.Count != 2
            || !hiddenControlProbes.ContainsKey("ASP0006")
            || !hiddenControlProbes.ContainsKey("CA2007"))
        {
            errors.Add("Story 11.22 hidden-control probe set is not closed");
        }

        ValidateHiddenControlProbe(
            hiddenControlProbes,
            "ASP0006",
            17,
            "Shell.Tests hand-authored render fragments",
            "dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0 -p:AnalysisMode=Recommended -p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734",
            errors);
        ValidateHiddenControlProbe(
            hiddenControlProbes,
            "CA2007",
            6,
            "Testing.Tests async-disposal sites",
            "dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0 -p:AnalysisMode=Recommended -p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734",
            errors);

        bool foundTestingDisposition = TryFindDisposition(
            ledger,
            "testing-ca2007-audit",
            errors,
            out JsonObject? testingDisposition);
        bool foundAspDisposition = TryFindDisposition(
            ledger,
            "asp0006-hand-authored-fixture-debt",
            errors,
            out JsonObject? aspDisposition);
        if (foundTestingDisposition
            && foundAspDisposition
            && testingDisposition is not null
            && aspDisposition is not null
            && (StringValue(testingDisposition, "decision") != "fix"
                || !HasExactScopeLocations(testingDisposition, ["tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj"])
                || !string.IsNullOrWhiteSpace(StringValue(testingDisposition, "followUpStory"))
                || StringValue(aspDisposition, "decision") != "fix"
                || !HasExactScopeLocations(aspDisposition, ["tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj"])
                || !string.IsNullOrWhiteSpace(StringValue(aspDisposition, "followUpStory"))))
        {
            errors.Add("Story 11.22 moved-control dispositions are not closed as fixes");
        }

        string[] warningControlKeys = RequiredArray(ledger, "warningControls")
            .Select(static item => StringValue(RequiredObject(item, "control"), "key"))
            .ToArray();
        if (warningControlKeys.Contains("msbuild-testing-tests-nowarn", StringComparer.Ordinal)
            || warningControlKeys.Contains("msbuild-shell-tests-nowarn", StringComparer.Ordinal))
        {
            errors.Add("Story 11.22 removed project control still has a ledger row");
        }

        ValidateFixtureDisposition(
            ledger,
            "story1122-ca2012-datagrid-focus-valuetask-fixtures",
            "CA2012",
            [
                "tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs#MethodsReuseImportedKeyboardModule_AndDisposeItOnce",
                "tests/Hexalith.FrontComposer.Shell.Tests/Services/DataGridFocusScopeTests.cs#FaultedImport_IsClearedSoLaterCallCanRetry",
            ],
            errors);
        ValidateFixtureDisposition(
            ledger,
            "story1122-ca2012-pending-poll-valuetask-fixtures",
            "CA2012",
            [
                "tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs#PollOnce_ProcessesPendingCommandsOldestFirstWithinCap",
                "tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs#PollOnce_StatusQueryThrows_LogsAndContinues",
            ],
            errors);
        ValidateFixtureDisposition(
            ledger,
            "story134-ca2012-polling-budget-valuetask-fixture",
            "CA2012",
            ["tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs#ConfirmationReturningAtThePollingBudgetClosesAsExhausted"],
            errors);
        ValidateFixtureDisposition(
            ledger,
            "story1122-ca2201-exception-guard-fatal-fixtures",
            "CA2201",
            ["tests/Hexalith.FrontComposer.Shell.Tests/Services/ExceptionGuardTests.cs#IsFatal_FourAuthoritativeFatalTypes_ReturnsTrue"],
            errors);
        ValidateFixtureDisposition(
            ledger,
            "story1122-ca2201-empty-state-fatal-fixture",
            "CA2201",
            ["tests/Hexalith.FrontComposer.Shell.Tests/Services/EmptyStateCtaResolverTests.cs#RegistryThrowsAccessViolation_PropagatesFatalException"],
            errors);

        if (IntValue(completion, "visibleFindingsBefore") != 345
            || IntValue(completion, "visibleFindingsAfter") != 0
            || IntValue(completion, "ownedProductFindingsAfter") != 0
            || IntValue(completion, "ownedGeneratedFindingsAfter") != 0
            || IntValue(completion, "asp0006NegativeControlAfter") != 0
            || IntValue(completion, "ca2007NegativeControlAfter") != 0
            || IntValue(completion, "strictProjectCount") != 13
            || IntValue(completion, "strictProjectWarnings") != 0
            || IntValue(completion, "strictProjectErrors") != 0
            || IntValue(completion, "changedTestAssemblyCount") != 8
            || IntValue(completion, "testTotal") != 4339
            || IntValue(completion, "testErrors") != 0
            || IntValue(completion, "testFailures") != 0
            || IntValue(completion, "testSkips") != 0
            || IntValue(completion, "testNotRun") != 0
            || IntValue(completion, "normalReleaseWarnings") != 0
            || IntValue(completion, "normalReleaseErrors") != 0)
        {
            errors.Add("Story 11.22 completion evidence drift");
        }

        foreach (string field in new[]
        {
            "baselineCommit", "sdk", "msbuild", "roslyn", "utcDate", "strictGate", "removedControlEvidence",
            "testEvidence", "protectedArtifactEvidence",
        })
        {
            RequireValue(completion, field, errors);
        }

        if (!StringArray(completion, "strictProjects").SequenceEqual(Story1122StrictProjects, StringComparer.Ordinal)
            || IntValue(completion, "strictProjectCount") != Story1122StrictProjects.Length)
        {
            errors.Add("Story 11.22 strict project matrix drift");
        }

        if (!StringArray(completion, "executedTestAssemblies").SequenceEqual(Story1122ExecutedTestAssemblies, StringComparer.Ordinal)
            || IntValue(completion, "changedTestAssemblyCount") != Story1122ExecutedTestAssemblies.Length)
        {
            errors.Add("Story 11.22 executed test assembly matrix drift");
        }

        ValidateCommit(StringValue(completion, "baselineCommit"), "Story 11.22 completion baseline commit", errors);
        ValidateVersion(StringValue(completion, "sdk"), threeComponents: true, "Story 11.22 completion SDK", errors);
        ValidateVersion(StringValue(completion, "msbuild"), threeComponents: false, "Story 11.22 completion MSBuild", errors);
        ValidateVersion(StringValue(completion, "roslyn"), threeComponents: true, "Story 11.22 completion Roslyn", errors);
        ValidateUtcTimestamp(StringValue(completion, "utcDate"), "Story 11.22 completion UTC date", errors);
        if (StringValue(census, "commit") != StringValue(completion, "baselineCommit")
            || StringValue(census, "sdk") != StringValue(completion, "sdk")
            || StringValue(census, "msbuild") != StringValue(completion, "msbuild")
            || StringValue(census, "roslyn") != StringValue(completion, "roslyn"))
        {
            errors.Add("Story 11.22 census/completion coordinate drift");
        }

        return [.. errors];
    }

    private static string[] ValidateStory1123Activation(JsonObject ledger)
    {
        List<string> errors = [];
        JsonObject activation = RequiredObject(ledger, "story1123Activation");
        foreach (string field in new[]
        {
            "baselineCommit", "sdk", "msbuild", "roslyn", "utcDate", "preActivationCensusCommand",
            "postActivationReleaseCommand", "buildParity", "contractArtifacts", "docsValidation",
            "activation", "rollback",
        })
        {
            RequireValue(activation, field, errors);
        }

        ValidateCommit(StringValue(activation, "baselineCommit"), "Story 11.23 baseline commit", errors);
        ValidateVersion(StringValue(activation, "sdk"), threeComponents: true, "Story 11.23 SDK", errors);
        ValidateVersion(StringValue(activation, "msbuild"), threeComponents: false, "Story 11.23 MSBuild", errors);
        ValidateVersion(StringValue(activation, "roslyn"), threeComponents: true, "Story 11.23 Roslyn", errors);
        ValidateUtcTimestamp(StringValue(activation, "utcDate"), "Story 11.23 UTC date", errors);

        RequireExactInt(activation, "preActivationWarnings", 0, errors);
        RequireExactInt(activation, "preActivationErrors", 0, errors);
        RequireExactInt(activation, "postActivationWarnings", 0, errors);
        RequireExactInt(activation, "postActivationErrors", 0, errors);
        RequireExactInt(activation, "defaultTests", 4328, errors);
        RequireExactInt(activation, "contractTests", 3, errors);
        if (!TryGetInt(activation, "governanceTests", out int governanceTests) || governanceTests < 7)
        {
            errors.Add(
                TryGetInt(activation, "governanceTests", out _)
                    ? "Story 11.23 governanceTests must be at least 7"
                    : "Story 11.23 governanceTests must be an integer");
        }

        if (StringValue(activation, "preActivationCensusCommand") != Story1123PreActivationCensusCommand)
        {
            errors.Add("Story 11.23 preActivationCensusCommand drift");
        }

        if (StringValue(activation, "postActivationReleaseCommand") != Story1123PostActivationReleaseCommand)
        {
            errors.Add("Story 11.23 postActivationReleaseCommand drift");
        }

        if (!StringValue(activation, "buildParity").Contains(
                "-p:AnalysisMode=Recommended",
                StringComparison.Ordinal))
        {
            errors.Add("Story 11.23 buildParity must reference the forced Recommended candidate");
        }

        if (StringValue(activation, "contractArtifacts") != "passed")
        {
            errors.Add("Story 11.23 contractArtifacts must be passed");
        }

        if (StringValue(activation, "docsValidation") != "passed")
        {
            errors.Add("Story 11.23 docsValidation must be passed");
        }

        if (!StringValue(activation, "activation").Contains(
                "AnalysisMode=Recommended",
                StringComparison.Ordinal))
        {
            errors.Add("Story 11.23 activation must name AnalysisMode=Recommended");
        }

        if (!StringValue(activation, "rollback").Contains(
                "only the root AnalysisMode declaration",
                StringComparison.Ordinal))
        {
            errors.Add("Story 11.23 rollback must limit emergency revert to AnalysisMode only");
        }

        return [.. errors];
    }

    private static string[] ValidateStory1122FixtureSourceScopes(AnalyzerPolicyRepositoryInputs inputs)
    {
        List<string> errors = [];
        string[] expected = Story1122FixturePragmaSpans
            .Select(static span => PragmaSpanKey(span.RelativePath, span.Method, span.DiagnosticId, span.SyntaxDigest))
            .Order(StringComparer.Ordinal)
            .ToArray();
        List<string> actual = [];

        // Closed-world: every tracked root-owned .cs CA2012/CA2201 pragma span must equal the sealed
        // allow-list. Scanning only the allow-listed files would let a new fixture suppression land
        // after a routine source-pragmas reseal without a Story 11.22 disposition/digest update.
        foreach (string relativePath in inputs.TrackedPaths
            .Where(static path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            string source = inputs.ReadText(relativePath);
            if (!source.Contains("#pragma warning disable CA2012", StringComparison.Ordinal)
                && !source.Contains("#pragma warning disable CA2201", StringComparison.Ordinal))
            {
                continue;
            }

            string[] lines = source.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            MethodDeclarationSyntax[] methods = inputs.ReadSourceRoot(relativePath)
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .ToArray();

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                Match disable = Regex.Match(
                    lines[lineIndex],
                    @"^\s*#pragma\s+warning\s+disable\s+(CA2012|CA2201)\b(?:\s+//.*)?$",
                    RegexOptions.CultureInvariant);
                if (!disable.Success)
                {
                    continue;
                }

                string diagnosticId = disable.Groups[1].Value;
                int restoreIndex = lineIndex + 1;
                while (restoreIndex < lines.Length
                    && !Regex.IsMatch(
                        lines[restoreIndex],
                        @"^\s*#pragma\s+warning\s+restore\s+" + Regex.Escape(diagnosticId) + @"\b(?:\s+//.*)?$",
                        RegexOptions.CultureInvariant))
                {
                    restoreIndex++;
                }

                if (restoreIndex >= lines.Length
                    || restoreIndex == lineIndex + 1
                    || string.IsNullOrWhiteSpace(lines[lineIndex + 1])
                    || string.IsNullOrWhiteSpace(lines[restoreIndex - 1])
                    || lines[(lineIndex + 1)..restoreIndex].Any(string.IsNullOrWhiteSpace))
                {
                    errors.Add($"Story 11.22 {diagnosticId} directives are not immediately adjacent to one approved syntax span in {relativePath}:{lineIndex + 1}");
                    continue;
                }

                MethodDeclarationSyntax? method = methods.SingleOrDefault(candidate =>
                {
                    FileLinePositionSpan span = candidate.GetLocation().GetLineSpan();
                    return span.StartLinePosition.Line <= lineIndex && span.EndLinePosition.Line >= restoreIndex;
                });
                if (method is null)
                {
                    errors.Add($"Story 11.22 {diagnosticId} pragma is outside an approved method in {relativePath}:{lineIndex + 1}");
                    continue;
                }

                string normalizedSyntax = Regex.Replace(
                    string.Join(' ', lines[(lineIndex + 1)..restoreIndex].Select(static line => line.Trim())),
                    @"\s+",
                    " ",
                    RegexOptions.CultureInvariant);
                string syntaxDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSyntax))).ToLowerInvariant();
                actual.Add(PragmaSpanKey(relativePath, method.Identifier.ValueText, diagnosticId, syntaxDigest));
                lineIndex = restoreIndex;
            }
        }

        if (!actual.Order(StringComparer.Ordinal).SequenceEqual(expected, StringComparer.Ordinal))
        {
            errors.Add("Story 11.22 fixture pragma directive-adjacent syntax/span/count seal drift");
        }

        return [.. errors];
    }

    private static string PragmaSpanKey(string relativePath, string method, string diagnosticId, string syntaxDigest)
        => $"{relativePath}|{method}|{diagnosticId}|{syntaxDigest}";

    private static void RequireCount(JsonObject counts, string key, int expected, List<string> errors)
    {
        if (!counts.TryGetPropertyValue(key, out JsonNode? node) || !TryGetInt(node, out int actual))
        {
            errors.Add($"Story 11.22 non-integer count for {key}");
            return;
        }

        if (actual != expected)
        {
            errors.Add($"Story 11.22 count drift for {key}");
        }
    }

    private static bool TrySumCounts(JsonObject counts, string subject, List<string> errors, out int sum)
    {
        sum = 0;
        bool ok = true;
        foreach ((string key, JsonNode? value) in counts)
        {
            if (!TryGetInt(value, out int count))
            {
                errors.Add($"Story 11.22 non-integer count for {subject}:{key}");
                ok = false;
                continue;
            }

            sum += count;
        }

        return ok;
    }

    private static bool TryGetInt(JsonNode? node, out int value)
    {
        if (node is JsonValue jsonValue && jsonValue.TryGetValue(out value))
        {
            return true;
        }

        value = 0;
        return false;
    }

    private static string CanonicalCountDigest(JsonObject counts)
    {
        string canonical = string.Concat(
            counts.OrderBy(static item => item.Key, StringComparer.Ordinal)
                .Select(static item => $"{item.Key}={(TryGetInt(item.Value, out int count) ? count : 0)}\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    private static void ValidateCommit(string value, string coordinate, List<string> errors)
    {
        if (!Regex.IsMatch(value, "^[0-9a-f]{40}$", RegexOptions.CultureInvariant))
        {
            errors.Add($"{coordinate} has an invalid shape");
        }
    }

    private static void ValidateVersion(string value, bool threeComponents, string coordinate, List<string> errors)
    {
        string pattern = threeComponents ? @"^\d+\.\d+\.\d+$" : @"^\d+\.\d+\.\d+\.\d+$";
        if (!Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant))
        {
            errors.Add($"{coordinate} has an invalid shape");
        }
    }

    private static void ValidateUtcTimestamp(string value, string coordinate, List<string> errors)
    {
        if (!DateTimeOffset.TryParseExact(
            value,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out _))
        {
            errors.Add($"{coordinate} has an invalid shape");
        }
    }

    private static void ValidateHiddenControlProbe(
        JsonObject hiddenControlProbes,
        string diagnosticId,
        int expectedBefore,
        string expectedScope,
        string expectedCommand,
        List<string> errors)
    {
        JsonObject probe = RequiredObject(hiddenControlProbes, diagnosticId);
        if (IntValue(probe, "before") != expectedBefore || IntValue(probe, "after") != 0)
        {
            errors.Add($"Story 11.22 {diagnosticId} hidden-control probe drift");
        }

        string scope = StringValue(probe, "scope");
        string command = StringValue(probe, "command");
        if (scope != expectedScope || command != expectedCommand)
        {
            errors.Add($"Story 11.22 {diagnosticId} hidden-control scope/command drift");
        }

        if (!command.Contains("-p:AnalysisMode=Recommended", StringComparison.Ordinal)
            || !command.Contains("-p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734", StringComparison.Ordinal)
            || command.Contains("TreatWarningsAsErrors", StringComparison.Ordinal))
        {
            errors.Add($"Story 11.22 {diagnosticId} hidden-control command does not preserve the strict candidate policy while clearing only the intended project control");
        }
    }

    private static bool TryFindDisposition(
        JsonObject ledger,
        string key,
        List<string> errors,
        out JsonObject? disposition)
    {
        JsonObject[] matches = RequiredArray(ledger, "dispositions")
            .Select(static item => RequiredObject(item, "disposition"))
            .Where(candidate => StringValue(candidate, "key") == key)
            .ToArray();
        if (matches.Length != 1)
        {
            errors.Add(
                matches.Length == 0
                    ? $"missing disposition {key}"
                    : $"duplicate disposition {key}");
            disposition = null;
            return false;
        }

        disposition = matches[0];
        return true;
    }

    private static void ValidateFixtureDisposition(
        JsonObject ledger,
        string key,
        string diagnosticId,
        string[] exactLocations,
        List<string> errors)
    {
        if (!TryFindDisposition(ledger, key, errors, out JsonObject? disposition) || disposition is null)
        {
            return;
        }

        if (!HasExactScopeLocations(disposition, exactLocations))
        {
            errors.Add($"Story 11.22 exact scope drift for {key}");
        }

        if (StringValue(disposition, "decision") != "remain"
            || !StringArray(disposition, "diagnosticIds").SequenceEqual([diagnosticId], StringComparer.Ordinal))
        {
            errors.Add($"Story 11.22 diagnostic disposition drift for {key}");
        }
    }

    private static bool HasExactScopeLocations(JsonObject disposition, string[] exactLocations)
        => disposition["exactScope"] is JsonObject { Count: 1 } scope
            && scope["locations"] is JsonArray locations
            && locations.Select(ReadScopeValue).SequenceEqual(exactLocations, StringComparer.Ordinal);

    private static async Task AssertNegativeControlProbeCleanAsync(
        string root,
        JsonObject probe,
        string project)
    {
        string expectedCommand =
            $"dotnet build {project} -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0 -p:AnalysisMode=Recommended -p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734";
        StringValue(probe, "command").ShouldBe(expectedCommand);
        IntValue(probe, "after").ShouldBe(0);

        (int exitCode, string output) = await RunDotnetResultAsync(
            root,
            "build",
            project,
            "-c",
            "Release",
            "--no-restore",
            "--no-dependencies",
            "--no-incremental",
            "-p:NuGetAudit=false",
            "-p:MinVerVersionOverride=4.0.0",
            "-p:AnalysisMode=Recommended",
            "-p:NoWarn=0419%3B1570%3B1572%3B1573%3B1574%3B1734").ConfigureAwait(true);
        exitCode.ShouldBe(0, $"Story 11.22 negative-control probe failed for {project}:{Environment.NewLine}{output}");
        Regex.IsMatch(output, @"^\s*0 Warning\(s\)\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBeTrue($"Story 11.22 negative-control probe did not prove zero warnings for {project}:{Environment.NewLine}{output}");
        Regex.IsMatch(output, @"^\s*0 Error\(s\)\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBeTrue($"Story 11.22 negative-control probe did not prove zero errors for {project}:{Environment.NewLine}{output}");
    }

    private static (string WarningSummary, string ErrorSummary) AssertZeroWarningZeroErrorBuild(
        int exitCode,
        string output,
        string description)
    {
        exitCode.ShouldBe(0, $"{description} failed:{Environment.NewLine}{output}");
        Match warning = Regex.Match(
            output,
            @"^\s*0 Warning\(s\)\s*$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        Match error = Regex.Match(
            output,
            @"^\s*0 Error\(s\)\s*$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        warning.Success.ShouldBeTrue($"{description} did not prove zero warnings:{Environment.NewLine}{output}");
        error.Success.ShouldBeTrue($"{description} did not prove zero errors:{Environment.NewLine}{output}");
        return (warning.Value.Trim(), error.Value.Trim());
    }

    private static string[] ValidateStory1122SolutionMembership(XDocument solution)
    {
        List<string> errors = [];
        foreach (string expectedPath in Story1122StrictProjects)
        {
            XElement[] matches = solution.Descendants("Project")
                .Where(project => string.Equals(
                    Normalize((string?)project.Attribute("Path") ?? string.Empty),
                    expectedPath,
                    StringComparison.Ordinal))
                .ToArray();
            if (matches.Length != 1)
            {
                errors.Add($"Story 11.22 missing Release solution member or duplicate path: {expectedPath}");
                continue;
            }

            bool disabledForRelease = matches[0].Elements("Build").Any(static build =>
            {
                string solutionConfiguration = (string?)build.Attribute("Solution") ?? string.Empty;
                string projectEnabled = (string?)build.Attribute("Project") ?? string.Empty;
                return string.Equals(projectEnabled, "false", StringComparison.OrdinalIgnoreCase)
                    && (string.IsNullOrWhiteSpace(solutionConfiguration)
                        || solutionConfiguration.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Any(DisablesRelease));
            });
            if (disabledForRelease)
            {
                errors.Add($"Story 11.22 solution member is disabled for Release: {expectedPath}");
            }
        }

        return [.. errors];
    }

    /// <summary>
    /// Decides whether one `.slnx` `Build/@Solution` token disables its project for Release. The
    /// token is `&lt;configuration&gt;|&lt;platform&gt;`; a wildcard or absent configuration half covers
    /// Release on every platform, so only a token that names a different configuration is safe.
    /// </summary>
    private static bool DisablesRelease(string solutionConfiguration)
    {
        string configuration = solutionConfiguration.Split('|', 2)[0].Trim();
        return configuration.Length == 0
            || configuration == "*"
            || string.Equals(configuration, "Release", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] ValidateParity(IEnumerable<string> ledgerKeys, IEnumerable<string> configuredKeys)
    {
        string[] ledger = ledgerKeys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        string[] configured = configuredKeys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        List<string> errors = [];
        errors.AddRange(configured.Except(ledger, StringComparer.Ordinal).Select(static key => $"unledgered control: {key}"));
        errors.AddRange(ledger.Except(configured, StringComparer.Ordinal).Select(static key => $"stale ledger row: {key}"));
        return [.. errors];
    }

    private static string[] ConfiguredControlKeys(AnalyzerPolicyRepositoryInputs inputs)
    {
        List<string> controls = [];
        foreach (string relativePath in inputs.TrackedPaths.Where(IsMsBuildFile))
        {
            XDocument document = inputs.ReadXml(relativePath);
            foreach (XElement reference in document.Descendants("ProjectReference"))
            {
                string include = (string?)reference.Attribute("Include") ?? string.Empty;
                if (Normalize(include).EndsWith("/TestNamingSuppressor.csproj", StringComparison.OrdinalIgnoreCase))
                {
                    controls.Add(IsApprovedTestNamingSuppressor(relativePath, reference)
                        ? CanonicalDiagnosticSuppressor(relativePath, TestSuppressionProject, [TestSuppressionId])
                        : $"invalid-test-suppressor-reference|{relativePath}|{include}");
                }
            }

            foreach (XElement property in document.Descendants().Where(static element => IsWarningProperty(element.Name.LocalName)))
            {
                string propertyName = property.Name.LocalName;
                string[] values = propertyName == "NoWarn"
                    ? SplitDiagnosticIds(property.Value)
                    : [property.Value.Trim()];
                controls.Add(CanonicalMsBuild(relativePath, propertyName, values));
            }
        }

        if (!inputs.Exists(".editorconfig"))
        {
            throw new InvalidDataException("missing root .editorconfig");
        }

        string section = string.Empty;
        using StringReader reader = new(inputs.ReadText(".editorconfig"));
        while (reader.ReadLine() is { } rawLine)
        {
            string line = rawLine.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line;
            }
            else if (line.StartsWith("dotnet_diagnostic.", StringComparison.Ordinal)
                || line.StartsWith("dotnet_analyzer_diagnostic.", StringComparison.Ordinal))
            {
                string[] parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
                if (parts.Length < 2)
                {
                    throw new InvalidDataException($"malformed EditorConfig analyzer line without '=': {line}");
                }

                controls.Add(CanonicalEditorConfig(section, parts[0], parts[1]));
            }
        }

        // Archived evidence preserves prior source snapshots; it is not compiled live source.
        // Keep active tooling (including eng/*.cs) and every other tracked source in the census.
        IEnumerable<string> sourceFiles = inputs.TrackedPaths
            .Where(static path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                && !Normalize(path).StartsWith("_bmad-output/implementation-artifacts/evidence/", StringComparison.Ordinal));
        controls.AddRange(CanonicalSourceSummaries(inputs, sourceFiles));
        return [.. controls.Order(StringComparer.Ordinal)];
    }

    private static string CanonicalLedgerControl(JsonObject control)
    {
        string sourceKind = StringValue(control, "sourceKind");
        if (sourceKind == "msbuild")
        {
            string property = StringValue(control, "property");
            return CanonicalMsBuild(
                StringValue(control, "path"),
                property,
                IsScalarMsBuildWarningProperty(property)
                    ? [StringValue(control, "propertyValue")]
                    : StringArray(control, "diagnosticIds"));
        }

        if (sourceKind == "editorconfig")
        {
            return CanonicalEditorConfig(
                StringValue(control, "section"),
                StringValue(control, "property"),
                StringValue(control, "value"));
        }

        if (sourceKind == "diagnostic-suppressor")
        {
            return CanonicalDiagnosticSuppressor(
                StringValue(control, "path"), StringValue(control, "project"), StringArray(control, "diagnosticIds"));
        }

        string[] paths = StringArray(control, "paths");
        string[] diagnosticIds = StringArray(control, "diagnosticIds");
        return CanonicalSourceSummary(
            sourceKind,
            IntValue(control, "entryCount"),
            paths,
            diagnosticIds);
    }

    private static string CanonicalMsBuild(string path, string property, IEnumerable<string> values)
        => $"msbuild|{Normalize(path)}|{property}|{string.Join(',', values.Where(static value => !string.IsNullOrWhiteSpace(value)).Order(StringComparer.OrdinalIgnoreCase))}";

    private static bool IsApprovedTestNamingSuppressor(string path, XElement reference)
        => path == TestSuppressionProps
            && (string?)reference.Attribute("Include") == TestSuppressionInclude
            && (string?)reference.Attribute("OutputItemType") == "Analyzer"
            && (string?)reference.Attribute("ReferenceOutputAssembly") == "false"
            && reference.Attribute("Condition") is null
            && reference.Ancestors("ItemGroup").All(static group => group.Attribute("Condition") is null);

    private static string CanonicalDiagnosticSuppressor(string path, string project, IEnumerable<string> ids)
        => $"diagnostic-suppressor|{path}|{project}|{string.Join(',', ids)}";

    private static string CanonicalEditorConfig(string section, string property, string value)
        => $"editorconfig|{section}|{property}|{value}";

    private static string[] CanonicalSourceSummaries(
        AnalyzerPolicyRepositoryInputs inputs,
        IEnumerable<string> sourceFiles)
    {
        List<(string Path, string DiagnosticId)> pragmas = [];
        List<(string Path, string DiagnosticId)> emitterPragmas = [];
        List<(string Path, string DiagnosticId)> attributes = [];

        foreach (string relativePath in sourceFiles)
        {
            string path = Normalize(relativePath);
            string text = inputs.ReadText(relativePath);
            AddDirectiveMatches(pragmas, path, PragmaRegex().Matches(text));
            AddDirectiveMatches(emitterPragmas, path, EmitterPragmaRegex().Matches(text));

            foreach (AttributeSyntax attribute in inputs.ReadSourceRootForScan(relativePath).DescendantNodes().OfType<AttributeSyntax>())
            {
                if (SuppressionDiagnosticId(attribute) is { } diagnosticId)
                {
                    attributes.Add((path, diagnosticId));
                }
            }
        }

        return
        [
            SourceControlKey("pragma", pragmas),
            SourceControlKey("suppression-attribute", attributes),
            SourceControlKey("emitter-pragma", emitterPragmas),
        ];

        static string SourceControlKey(string kind, List<(string Path, string DiagnosticId)> entries)
            => CanonicalSourceSummary(
                kind,
                entries.Count,
                entries.Select(static entry => entry.Path),
                entries.Select(static entry => entry.DiagnosticId));
    }

    private static void AddDirectiveMatches(
        List<(string Path, string DiagnosticId)> controls,
        string path,
        MatchCollection matches)
    {
        foreach (Match match in matches)
        {
            foreach (string diagnosticId in SplitDiagnosticIds(match.Groups["ids"].Value))
            {
                controls.Add((path, diagnosticId));
            }
        }
    }

    [GeneratedRegex(@"^\s*#pragma\s+warning\s+disable\s+(?<ids>[^/\r\n]+)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex PragmaRegex();

    [GeneratedRegex(@"AppendLine\(""#pragma warning disable (?<ids>[^""/]+)", RegexOptions.CultureInvariant)]
    private static partial Regex EmitterPragmaRegex();

    private static string? SuppressionDiagnosticId(AttributeSyntax attribute)
    {
        string attributeName = attribute.Name switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            _ => string.Empty,
        };
        if (attributeName is not ("SuppressMessage" or "SuppressMessageAttribute"
            or "UnconditionalSuppressMessage" or "UnconditionalSuppressMessageAttribute"))
        {
            return null;
        }

        AttributeArgumentSyntax? checkIdArgument = attribute.ArgumentList?.Arguments
            .FirstOrDefault(static argument =>
                argument.NameEquals?.Name.Identifier.ValueText == "CheckId"
                || argument.NameColon?.Name.Identifier.ValueText is "CheckId" or "checkId")
            ?? attribute.ArgumentList?.Arguments.ElementAtOrDefault(1);
        if (checkIdArgument?.Expression is not LiteralExpressionSyntax literal
            || !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return null;
        }

        string diagnosticId = literal.Token.ValueText.Split(':', 2)[0];
        return Regex.IsMatch(diagnosticId, @"^[A-Za-z]+\d+\z", RegexOptions.CultureInvariant) ? diagnosticId : null;
    }

    private static string CanonicalSourceSummary(
        string sourceKind,
        int count,
        IEnumerable<string> paths,
        IEnumerable<string> diagnosticIds)
        => $"{sourceKind}|{count}|{string.Join(',', diagnosticIds.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase))}|{string.Join(',', paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))}";

    private static string[] ValidateRepositoryPolicy(AnalyzerPolicyRepositoryInputs inputs, JsonObject ledger)
    {
        List<string> errors = [];
        string editorConfig = inputs.ReadText(".editorconfig");
        string contractsSection = EditorConfigSection(
            editorConfig,
            "[src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs]");
        if (!contractsSection.Contains("dotnet_diagnostic.CA1707.severity = none", StringComparison.Ordinal))
        {
            errors.Add("the exact Contracts CA1707 scope is missing");
        }

        MatchCollection ca1707SeverityEntries = Regex.Matches(
            editorConfig,
            @"^dotnet_diagnostic\.CA1707\.severity\s*=",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        if (ca1707SeverityEntries.Count != 1)
        {
            errors.Add(
                "CA1707 EditorConfig severity entries must be exactly one approved scope; found "
                + ca1707SeverityEntries.Count.ToString(CultureInfo.InvariantCulture));
        }

        string counterFixture = inputs.ReadText("samples/Counter/Counter.Domain/CounterProjection.cs");
        string specimenFixture = inputs.ReadText("samples/Counter/Counter.Specimens.Domain/SpecimenFormattingProjection.cs");
        if (Regex.Count(counterFixture, "Dictionary<string, string>", RegexOptions.CultureInvariant) != 1
            || Regex.Count(specimenFixture, "string\\[\\]|Dictionary<string, string>", RegexOptions.CultureInvariant) != 2)
        {
            errors.Add("the exact HFC1002 fixture count drifted from Metadata plus Approvers/OpaquePayload");
        }

        if (Regex.Count(counterFixture, "SuppressMessage\\(", RegexOptions.CultureInvariant) != 1
            || Regex.Count(specimenFixture, "SuppressMessage\\(", RegexOptions.CultureInvariant) != 2)
        {
            errors.Add("the HFC1002 sample fixture suppressions must cover exactly three properties");
        }

        if (EditorConfigSection(editorConfig, "[*.cs]").Contains("dotnet_diagnostic.CA1707", StringComparison.Ordinal))
        {
            errors.Add("CA1707 is disabled at repository scope");
        }

        string[] trackedTests = inputs.TrackedPaths
            .Where(static path => path.StartsWith("tests/", StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal))
            .ToArray();
        if (trackedTests.Length == 0 || trackedTests.Any(static path => !path.StartsWith("tests/", StringComparison.Ordinal)))
        {
            errors.Add("the test CA1707 scope is vacuous or escapes tests");
        }

        if (!inputs.Exists("src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs"))
        {
            errors.Add("the FcDiagnosticIds CA1707 scope is vacuous");
        }

        XDocument rootProps = inputs.ReadXml("Directory.Build.props");
        XElement[] rootTreatWarningsAsErrors = rootProps
            .Descendants()
            .Where(static element => element.Name.LocalName == "TreatWarningsAsErrors")
            .ToArray();
        if (rootTreatWarningsAsErrors.Length != 1)
        {
            // Report rather than throw: 0 or 2+ declarations is itself a policy failure and must
            // surface as a named error alongside the other findings.
            errors.Add(
                "expected exactly one root TreatWarningsAsErrors declaration, found "
                + rootTreatWarningsAsErrors.Length.ToString(CultureInfo.InvariantCulture));
        }
        else if (rootTreatWarningsAsErrors[0].Value.Trim() != "true")
        {
            errors.Add("TreatWarningsAsErrors is not canonically true");
        }

        XElement[] rootAnalysisModes = rootProps
            .Descendants()
            .Where(static element => element.Name.LocalName == "AnalysisMode")
            .ToArray();
        if (rootAnalysisModes.Length != 1 || rootAnalysisModes[0].Value.Trim() != "Recommended")
        {
            errors.Add("root AnalysisMode must be exactly Recommended");
        }

        string[] trackedProjects = inputs.TrackedPaths.Where(IsMsBuildFile).ToArray();
        foreach (string relativePath in trackedProjects)
        {
            XDocument project = inputs.ReadXml(relativePath);
            foreach (XElement reference in project.Descendants().Where(static element => element.Name.LocalName == "PackageReference"))
            {
                string package = reference.Attribute("Include")?.Value ?? string.Empty;
                if (package.StartsWith("SonarAnalyzer", StringComparison.OrdinalIgnoreCase)
                    || package.StartsWith("StyleCop", StringComparison.OrdinalIgnoreCase)
                    || package.StartsWith("Roslynator", StringComparison.OrdinalIgnoreCase)
                    || package.Equals("Microsoft.CodeAnalysis.NetAnalyzers", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"third-party analyzer package {package} in {relativePath}");
                }
            }

            foreach (XElement reference in project.Descendants().Where(static element => element.Name.LocalName == "ProjectReference"))
            {
                string outputType = reference.Attribute("OutputItemType")?.Value ?? string.Empty;
                string include = reference.Attribute("Include")?.Value ?? string.Empty;
                if (outputType == "Analyzer"
                    && !include.Contains("Hexalith.FrontComposer.SourceTools", StringComparison.Ordinal)
                    && !IsApprovedTestNamingSuppressor(relativePath, reference))
                {
                    errors.Add($"unapproved analyzer project reference {include} in {relativePath}");
                }
            }
        }

        int falseTreatWarningsAsErrors = trackedProjects
            .Select(inputs.ReadXml)
            .SelectMany(static document => document.Descendants())
            .Count(static element => element.Name.LocalName == "TreatWarningsAsErrors" && element.Value.Trim() == "false");
        if (falseTreatWarningsAsErrors != 0)
        {
            errors.Add($"TreatWarningsAsErrors=false is forbidden after activation; found {falseTreatWarningsAsErrors}");
        }

        if (IntValue(RequiredObject(ledger, "implementationSnapshot"), "policyOutcomeNamingFindings") != 0)
        {
            errors.Add("the ledger does not require zero post-policy Naming findings");
        }

        return [.. errors];
    }

    /// <summary>
    /// The control-parity contract is a closed world over the root <c>.editorconfig</c> alone.
    /// EditorConfig and globalconfig files layer, so any additional analyzer-configuration file
    /// outside <c>references/**</c> could re-severity a rule without appearing in the ledger.
    /// Fail closed on discovery rather than silently reading only the root file.
    /// <c>references/Hexalith.Builds/Hexalith.globalconfig</c> stays excluded: it is external
    /// submodule configuration, not root FrontComposer analyzer policy.
    /// </summary>
    private static string[] ValidateConfigurationClosure(IReadOnlyList<string> trackedPaths)
    {
        string[] configurationFiles = trackedPaths
            .Where(static path =>
                path.EndsWith(".editorconfig", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".globalconfig", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".ruleset", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToArray();
        List<string> errors = [];
        if (!configurationFiles.Contains(".editorconfig", StringComparer.Ordinal))
        {
            errors.Add("the root .editorconfig is missing");
        }

        errors.AddRange(configurationFiles
            .Where(static path => !string.Equals(path, ".editorconfig", StringComparison.Ordinal))
            .Select(static path =>
                "unledgered analyzer configuration file outside the root .editorconfig closed world: "
                + path));
        return [.. errors];
    }

    private static string[] ValidateIdentifierInventory(string root, JsonObject ledger)
    {
        JsonObject inventory = RequiredObject(ledger, "identifierInventory");
        (AnalyzerIdentifierInventory tests, AnalyzerIdentifierInventory contracts) =
            AnalyzerIdentifierInventory.ReadTrackedScopes(root, cancellationToken: TestContext.Current.CancellationToken);
        (int testCount, string testHash) = tests;
        (int contractsCount, string contractsHash) = contracts;
        List<string> errors = [];
        if (testCount != IntValue(inventory, "testPublicDeclarationIdentifiers")
            || !string.Equals(testHash, StringValue(inventory, "testInventorySha256"), StringComparison.Ordinal))
        {
            errors.Add($"test CA1707 scope identifier inventory drift: count={testCount}, sha256={testHash}");
        }

        if (contractsCount != IntValue(inventory, "contractsPublicDeclarationIdentifiers")
            || !string.Equals(contractsHash, StringValue(inventory, "contractsInventorySha256"), StringComparison.Ordinal))
        {
            errors.Add($"FcDiagnosticIds CA1707 scope identifier inventory drift: count={contractsCount}, sha256={contractsHash}");
        }

        if (errors.Count != 0)
        {
            errors.Add("Review the declaration changes with dotnet run --project eng/analyzer-identifier-inventory -c Release -- . --compare <sealed-baseline-root>");
        }

        return [.. errors];
    }

    private static async Task ValidateEffectiveBuildGraphsAsync(string root)
    {
        foreach (string targetFramework in new[] { "net11.0", "netstandard2.0" })
        {
            await AssertRecommendedTwaePropertiesAsync(
                root,
                ContractsProject,
                targetFramework,
                expectSourceDocNoWarn: true).ConfigureAwait(true);
        }

        await AssertRecommendedTwaePropertiesAsync(
            root,
            SchemaProject,
            "netstandard2.0",
            expectSourceDocNoWarn: true).ConfigureAwait(true);
        await AssertRecommendedTwaePropertiesAsync(
            root,
            SourceToolsProject,
            "netstandard2.0",
            expectSourceDocNoWarn: true).ConfigureAwait(true);
        await AssertRecommendedTwaePropertiesAsync(
            root,
            "tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj",
            targetFramework: null,
            expectSourceDocNoWarn: false).ConfigureAwait(true);
    }

    private static async Task AssertRecommendedTwaePropertiesAsync(
        string root,
        string project,
        string? targetFramework,
        bool expectSourceDocNoWarn)
    {
        List<string> arguments =
        [
            "msbuild",
            project,
            "-p:Configuration=Release",
        ];
        if (targetFramework is not null)
        {
            arguments.Add($"-p:TargetFramework={targetFramework}");
        }

        arguments.Add("-getProperty:NoWarn,TreatWarningsAsErrors,AnalysisMode,AnalysisModeNaming");
        arguments.Add("-nologo");

        (int exitCode, string standardOutput, string standardError) = await RunDotnetWithSeparateOutputAsync(
            root,
            [.. arguments],
            DotnetTimeout,
            TestContext.Current.CancellationToken).ConfigureAwait(true);
        string diagnostics = $"dotnet {string.Join(' ', arguments)} exited with code {exitCode}.{Environment.NewLine}"
            + $"Standard output:{Environment.NewLine}{standardOutput}{Environment.NewLine}"
            + $"Standard error:{Environment.NewLine}{standardError}";
        exitCode.ShouldBe(0, diagnostics);

        JsonNode? evaluation;
        try
        {
            evaluation = JsonNode.Parse(standardOutput);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"MSBuild did not return valid JSON on standard output.{Environment.NewLine}{diagnostics}",
                exception);
        }

        JsonObject properties = RequiredObject(RequiredObject(evaluation, "evaluation"), "Properties");
        StringValue(properties, "TreatWarningsAsErrors").ShouldBe("true");
        StringValue(properties, "AnalysisMode").ShouldBe("Recommended");
        if (expectSourceDocNoWarn)
        {
            // Effective MSBuild properties can include SDK and package suppressions.
            // ConfiguredControlKeys checks repository-authored controls separately.
            string[] effectiveNoWarn = SplitDiagnosticIds(StringValue(properties, "NoWarn"));
            string[] requiredNoWarn = ["0419", "1570", "1572", "1573", "1574", "1734"];
            requiredNoWarn.Except(effectiveNoWarn, StringComparer.Ordinal).ShouldBeEmpty(
                $"{project} ({targetFramework}) must retain all source documentation suppressions.");
            effectiveNoWarn.ShouldNotContain(
                static id => IsMissingDocumentationWarning(id),
                "CS1591 must remain controlled by the approved EditorConfig scopes.");
        }
    }

    private static bool IsMissingDocumentationWarning(string warningId)
        => warningId.Equals("CS1591", StringComparison.OrdinalIgnoreCase)
            || (int.TryParse(warningId, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int warningNumber)
                && warningNumber == 1591);

    private static async Task ValidateCompileSpecimensAsync(string root)
    {
        string temporaryRoot = Path.Combine(Path.GetTempPath(), "fc-analyzer-policy-" + Guid.NewGuid().ToString("N"));
        string testDirectory = Path.Combine(temporaryRoot, "tests", "Synthetic");
        string contractsDirectory = Path.Combine(
            temporaryRoot,
            "src",
            "Hexalith.FrontComposer.Contracts",
            "Diagnostics");
        string productDirectory = Path.Combine(temporaryRoot, "src", "Product");
        try
        {
            _ = Directory.CreateDirectory(testDirectory);
            _ = Directory.CreateDirectory(contractsDirectory);
            _ = Directory.CreateDirectory(productDirectory);
            File.Copy(Path.Combine(root, ".editorconfig"), Path.Combine(temporaryRoot, ".editorconfig"));
            await File.WriteAllTextAsync(
                Path.Combine(temporaryRoot, "Directory.Build.props"),
                """
                <Project>
                  <PropertyGroup>
                    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                    <AnalysisMode>Recommended</AnalysisMode>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """,
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            // Resolve the current build artifact without building or restoring the live analyzer
            // project. Every compiler run below consumes the same scratch-local analyzer bytes.
            string configuration = typeof(AnalyzerPolicyGovernanceTests).Assembly
                .GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? "Release";
            (int resolveExitCode, string analyzerTargetPath, string resolveError) = await RunDotnetWithSeparateOutputAsync(
                root,
                ["msbuild", TestSuppressionProject, "-getProperty:TargetPath", $"-p:Configuration={configuration}"],
                DotnetTimeout,
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            resolveExitCode.ShouldBe(0, resolveError);
            string analyzerAssembly = Path.Combine(temporaryRoot, "TestNamingSuppressor.dll");
            File.Copy(analyzerTargetPath.Trim(), analyzerAssembly);

            // Use the already restored repository xUnit assemblies. Construct XML instead of
            // interpolating paths containing spaces or XML-special characters.
            XElement project = new("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
                new XElement("PropertyGroup",
                    new XElement("TargetFramework", "net11.0"),
                    new XElement("IsPackable", "false")),
                new XElement("ItemGroup",
                    new XElement("Reference", new XAttribute("Include", "xunit.v3.core"),
                        new XElement("HintPath", typeof(FactAttribute).Assembly.Location)),
                    new XElement("Reference", new XAttribute("Include", "xunit.v3.common"),
                        new XElement("HintPath", typeof(Xunit.Sdk.ITestCase).Assembly.Location)),
                    new XElement("Analyzer", new XAttribute("Include", analyzerAssembly))));
            await File.WriteAllTextAsync(
                Path.Combine(temporaryRoot, "Synthetic.csproj"),
                project.ToString(),
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            await File.WriteAllTextAsync(
                Path.Combine(testDirectory, "NamingPolicyTests.cs"),
                """
                using Xunit;
                namespace Synthetic.Tests;
                public sealed class NamingPolicyTests
                {
                    [Fact]
                    public static void Subject_Scenario_Expectation() { }
                    [Theory]
                    [InlineData(0)]
                    public static void Subject_Theory_Expectation(int value) => _ = value;
                    [CustomFact]
                    public static void Subject_InterfaceFact_Expectation() { }
                }
                """,
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            await File.WriteAllTextAsync(
                Path.Combine(testDirectory, "CustomFactAttribute.cs"),
                """
                using System;
                using Xunit.v3;
                namespace Synthetic.Tests;
                [AttributeUsage(AttributeTargets.Method)]
                [XunitTestCaseDiscoverer(typeof(FactDiscoverer))]
                public sealed class CustomFactAttribute : Attribute, IFactAttribute
                {
                    bool IFactAttribute.DisableParallelization => false;
                    string? IFactAttribute.DisplayName => null;
                    bool IFactAttribute.Explicit => false;
                    string? IFactAttribute.Skip => null;
                    Type[]? IFactAttribute.SkipExceptions => null;
                    Type? IFactAttribute.SkipType => null;
                    string? IFactAttribute.SkipUnless => null;
                    string? IFactAttribute.SkipWhen => null;
                    string? IFactAttribute.SourceFilePath => null;
                    int? IFactAttribute.SourceLineNumber => null;
                    int IFactAttribute.Timeout => 0;
                }
                """,
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            await File.WriteAllTextAsync(
                Path.Combine(contractsDirectory, "FcDiagnosticIds.cs"),
                "namespace Synthetic.Contracts; public static class FcDiagnosticIds { public const string HFC0001_Compatibility_Name = \"HFC0001\"; }",
                TestContext.Current.CancellationToken).ConfigureAwait(true);

            (int positiveExitCode, string positiveOutput) = await RunDotnetResultAsync(
                temporaryRoot,
                "build",
                "Synthetic.csproj",
                "-c",
                "Release",
                "-m:1",
                "/nr:false").ConfigureAwait(true);
            positiveExitCode.ShouldBe(0, positiveOutput);

            string otherIdentifierPath = Path.Combine(testDirectory, "OtherIdentifier.cs");
            await File.WriteAllTextAsync(
                otherIdentifierPath,
                """
                using Xunit;
                namespace Synthetic.Tests;
                public sealed class Bad_Type
                {
                    public const int Bad_Field = 0;
                    public static void Bad_Helper() { }
                    [Fact]
                    public static void Allowed_Test_Name(int bad_parameter) => _ = bad_parameter;
                }
                """,
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            (int otherExitCode, string otherOutput) = await RunDotnetResultAsync(
                temporaryRoot,
                "build",
                "Synthetic.csproj",
                "-c",
                "Release",
                "--no-restore",
                "--no-incremental",
                "-m:1",
                "/nr:false").ConfigureAwait(true);
            otherExitCode.ShouldNotBe(0);
            foreach (string identifier in new[] { "Bad_Type", "Bad_Field", "Bad_Helper", "bad_parameter" })
            {
                otherOutput.Split('\n').ShouldContain(line =>
                    line.Contains("error CA1707", StringComparison.Ordinal)
                    && line.Contains(identifier, StringComparison.Ordinal));
            }

            otherOutput.Split('\n').ShouldNotContain(line => line.Contains("error CA1707", StringComparison.Ordinal)
                && line.Contains("Allowed_Test_Name", StringComparison.Ordinal)
                && !line.Contains("bad_parameter", StringComparison.Ordinal));
            File.Delete(otherIdentifierPath);

            string ca1711Path = Path.Combine(testDirectory, "CollectionName.cs");
            await File.WriteAllTextAsync(
                ca1711Path,
                "namespace Synthetic.Tests; public sealed class SyntheticCollection { }",
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            (int ca1711ExitCode, string ca1711Output) = await RunDotnetResultAsync(
                temporaryRoot,
                "build",
                "Synthetic.csproj",
                "-c",
                "Release",
                "--no-restore",
                "--no-incremental",
                "-m:1",
                "/nr:false").ConfigureAwait(true);
            ca1711ExitCode.ShouldNotBe(0);
            ca1711Output.ShouldContain("error CA1711");
            File.Delete(ca1711Path);

            await File.WriteAllTextAsync(
                Path.Combine(productDirectory, "ProductionApi.cs"),
                "namespace Synthetic.Product; public sealed class ProductionApi { public void Bad_Name() { } }",
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            (int ca1707ExitCode, string ca1707Output) = await RunDotnetResultAsync(
                temporaryRoot,
                "build",
                "Synthetic.csproj",
                "-c",
                "Release",
                "--no-restore",
                "--no-incremental",
                "-m:1",
                "/nr:false").ConfigureAwait(true);
            ca1707ExitCode.ShouldNotBe(0);
            ca1707Output.ShouldContain("error CA1707");
            File.Delete(Path.Combine(productDirectory, "ProductionApi.cs"));

            string contractsSiblingDirectory = Path.Combine(
                temporaryRoot,
                "src",
                "Hexalith.FrontComposer.Contracts");
            await File.WriteAllTextAsync(
                Path.Combine(contractsSiblingDirectory, "SiblingApi.cs"),
                "namespace Synthetic.Contracts; public sealed class SiblingApi { public void Bad_Name() { } }",
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            (int siblingExitCode, string siblingOutput) = await RunDotnetResultAsync(
                temporaryRoot,
                "build",
                "Synthetic.csproj",
                "-c",
                "Release",
                "--no-restore",
                "--no-incremental",
                "-m:1",
                "/nr:false").ConfigureAwait(true);
            siblingExitCode.ShouldNotBe(0);
            siblingOutput.ShouldContain("error CA1707");
        }
        finally
        {
            if (Directory.Exists(temporaryRoot))
            {
                Directory.Delete(temporaryRoot, recursive: true);
            }
        }
    }

    private static JsonObject LoadLedger(string root)
    {
        string path = Path.Combine(root, LedgerPath);
        File.Exists(path).ShouldBeTrue($"missing canonical analyzer-policy ledger {LedgerPath}");
        return RequiredObject(JsonNode.Parse(File.ReadAllText(path)), "ledger");
    }

    private static JsonObject Clone(JsonObject value)
        => RequiredObject(JsonNode.Parse(value.ToJsonString()), "clone");

    private static JsonObject FindWarningControl(JsonObject ledger, string key)
        => RequiredArray(ledger, "warningControls")
            .Select(static item => RequiredObject(item, "control"))
            .Single(control => string.Equals(StringValue(control, "key"), key, StringComparison.Ordinal));

    private static JsonObject RequiredObject(JsonNode? node, string name)
        => node as JsonObject ?? throw new InvalidDataException($"Expected object {name}.");

    private static JsonArray RequiredArray(JsonNode? node, string name)
        => RequiredObject(node, name)[name] as JsonArray
            ?? throw new InvalidDataException($"Expected array {name}.");

    private static JsonObject RequiredObject(JsonObject parent, string name)
        => parent[name] as JsonObject ?? throw new InvalidDataException($"Expected object {name}.");

    private static string StringValue(JsonObject value, string name)
        => value[name]?.GetValue<string>() ?? string.Empty;

    private static int IntValue(JsonObject value, string name)
        => value[name]?.GetValue<int>() ?? 0;

    private static bool TryGetInt(JsonObject value, string name, out int number)
    {
        number = 0;
        return value[name] is JsonValue jsonValue && jsonValue.TryGetValue(out number);
    }

    private static void RequireExactInt(JsonObject value, string name, int expected, List<string> errors)
    {
        if (!TryGetInt(value, name, out int actual))
        {
            errors.Add($"Story 11.23 {name} must be an integer");
            return;
        }

        if (actual != expected)
        {
            errors.Add(
                $"Story 11.23 {name} must be {expected.ToString(CultureInfo.InvariantCulture)}, found {actual.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    private static string[] StringArray(JsonObject value, string name)
        => value[name] is JsonArray array
            ? array.Select(static item => item?.GetValue<string>() ?? string.Empty).ToArray()
            : [];

    private static void RejectUnexpectedWarningControlFields(
        JsonObject control,
        string key,
        string sourceKind,
        string property,
        List<string> errors)
    {
        string[] shapeFields = sourceKind switch
        {
            "msbuild" when IsScalarMsBuildWarningProperty(property) => ["path", "property", "propertyValue"],
            "msbuild" when IsListMsBuildWarningProperty(property) => ["path", "property", "diagnosticIds"],
            "editorconfig" => ["path", "section", "property", "value", "diagnosticIds"],
            "diagnostic-suppressor" => ["path", "project", "diagnosticIds"],
            "pragma" or "suppression-attribute" or "emitter-pragma" => ["paths", "entryCount", "diagnosticIds"],
            _ => [],
        };
        if (shapeFields.Length == 0)
        {
            // The shape itself is already reported as unsupported. Sweeping fields against an empty
            // allow-list would additionally flag every legitimately required field as unexpected.
            return;
        }

        HashSet<string> allowed = new(StringComparer.Ordinal)
        {
            "key",
            "sourceKind",
            "mechanism",
            "dispositionKey",
        };
        allowed.UnionWith(shapeFields);
        foreach (string field in control.Select(static pair => pair.Key).Where(field => !allowed.Contains(field)))
        {
            errors.Add($"unexpected warning-control field {field} for {key}");
        }
    }

    private static void RequireValue(JsonObject value, string name, List<string> errors)
    {
        JsonNode? node = value[name];
        if (node is null
            || (node is JsonValue jsonValue
                && jsonValue.TryGetValue<string>(out string? text)
                && string.IsNullOrWhiteSpace(text)))
        {
            errors.Add($"missing or empty {name}");
        }
    }

    private static void ValidateSafePath(string path, string subject, List<string> errors)
    {
        // A wildcard is permitted only under tests/; every other scope must be an exact repo-relative
        // source, MSBuild, or root .editorconfig path with no whitespace, traversal, or prose.
        string fileName = path.Length == 0 ? string.Empty : path[(path.LastIndexOf('/') + 1)..];
        bool hasKnownFileShape = path == ".editorconfig"
            || ((IsMsBuildFile(path) || path.EndsWith(".cs", StringComparison.Ordinal))
                && fileName.Length > Path.GetExtension(fileName).Length);
        if (string.IsNullOrWhiteSpace(path)
            || path.Any(static ch => char.IsWhiteSpace(ch) || char.IsControl(ch))
            || Path.IsPathRooted(path)
            || path.StartsWith('/')
            || path.EndsWith('/')
            || path.Contains(':', StringComparison.Ordinal)
            || path.Contains('\\', StringComparison.Ordinal)
            || path.Contains("..", StringComparison.Ordinal)
            || path.Split('/').Any(static segment => segment.Length == 0 || segment is "." or "..")
            || (ContainsGlob(path) && !path.StartsWith("tests/", StringComparison.Ordinal))
            || !hasKnownFileShape)
        {
            errors.Add($"unsafe path for {subject}: {path}");
        }
    }

    private static AnalyzerPolicyRepositoryInputs ReadRepositoryInputs(string root)
        => new(root, TestContext.Current.CancellationToken);

    private static string[] SplitDiagnosticIds(string value)
        => value.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static item => !item.StartsWith("$(", StringComparison.Ordinal))
            .ToArray();

    private static bool IsWarningProperty(string name)
        => name is "NoWarn" or "WarningsAsErrors" or "WarningsNotAsErrors" or "TreatWarningsAsErrors"
            || name.StartsWith("AnalysisMode", StringComparison.Ordinal);

    private static bool IsScalarMsBuildWarningProperty(string name)
        => name == "TreatWarningsAsErrors" || name.StartsWith("AnalysisMode", StringComparison.Ordinal);

    private static bool IsListMsBuildWarningProperty(string name)
        => name is "NoWarn" or "WarningsAsErrors" or "WarningsNotAsErrors";

    private static bool IsMsBuildFile(string path)
        => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".targets", StringComparison.OrdinalIgnoreCase);

    private static bool IsRootPolicyPath(string path)
        => path is "Directory.Build.props" or "Directory.Build.targets" or "src/Directory.Build.props";

    /// <summary>
    /// Returns the concatenation of every section whose header matches exactly. A first-match-only
    /// lookup would let a second, later section with the same header evade the repository-scope
    /// CA1707 check. Matching is line-anchored so a header cannot be found inside another header.
    /// </summary>
    private static string EditorConfigSection(string editorConfig, string header)
    {
        StringBuilder builder = new();
        bool inSection = false;
        foreach (string rawLine in editorConfig.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inSection = string.Equals(line, header, StringComparison.Ordinal);
            }

            if (inSection)
            {
                _ = builder.Append(line).Append('\n');
            }
        }

        return builder.ToString();
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');

    /// <summary>
    /// One cached whole-solution build, carrying the argument vector it was launched with so the
    /// consuming proofs can bind their claim ("canonical" or "forced-Recommended") to the command
    /// that produced the summary instead of trusting the field they awaited.
    /// </summary>
    private static async Task<SolutionBuildResult> RunSolutionBuildAsync(bool forceRecommended)
    {
        string[] arguments = SolutionBuildArguments(forceRecommended);

        // The two heavy facts share this result, so it must not inherit whichever test happened to
        // force the `Lazy` first. Binding the build to that test's `TestContext` token would let one
        // test's cancellation surface inside the other, and would cache the cancelled task forever.
        // `SolutionBuildTimeout` remains the only bound, which is what the shared evidence needs.
        (int exitCode, string output) = await RunDotnetResultAsync(
            TestRepository.RepositoryRoot(),
            arguments,
            SolutionBuildTimeout,
            CancellationToken.None).ConfigureAwait(false);
        return new SolutionBuildResult(exitCode, output, string.Join(' ', arguments));
    }

    private static string[] SolutionBuildArguments(bool forceRecommended)
    {
        List<string> arguments =
        [
            "build",
            "Hexalith.FrontComposer.slnx",
            "-c",
            "Release",
            "--no-restore",
            "--no-incremental",
            "/nr:false",
            "-p:NuGetAudit=false",
            "-p:MinVerVersionOverride=4.0.0",
        ];
        if (forceRecommended)
        {
            arguments.Add("-p:AnalysisMode=Recommended");
        }

        return [.. arguments];
    }

    private static Task<(int ExitCode, string Output)> RunDotnetResultAsync(
        string workingDirectory,
        params string[] arguments)
        => RunDotnetResultAsync(workingDirectory, arguments, DotnetTimeout);

    private static Task<(int ExitCode, string Output)> RunDotnetResultAsync(
        string workingDirectory,
        string[] arguments,
        TimeSpan deadline)
        => RunDotnetResultAsync(workingDirectory, arguments, deadline, TestContext.Current.CancellationToken);

    private static async Task<(int ExitCode, string Output)> RunDotnetResultAsync(
        string workingDirectory,
        string[] arguments,
        TimeSpan deadline,
        CancellationToken cancellationToken)
    {
        (int exitCode, string standardOutput, string standardError) = await RunDotnetWithSeparateOutputAsync(
            workingDirectory,
            arguments,
            deadline,
            cancellationToken).ConfigureAwait(true);
        return (exitCode, standardOutput + standardError);
    }

    private static Task<(int ExitCode, string StandardOutput, string StandardError)> RunDotnetWithSeparateOutputAsync(
        string workingDirectory,
        string[] arguments,
        TimeSpan deadline,
        CancellationToken cancellationToken)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = "dotnet",
            WorkingDirectory = workingDirectory,
        };
        startInfo.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return GovernanceProcessRunner.RunAsync(startInfo, deadline, cancellationToken);
    }

    /// <summary>
    /// One shared whole-solution build: its exit code, combined output, and the exact command line
    /// that produced them.
    /// </summary>
    private sealed record SolutionBuildResult(int ExitCode, string Output, string Command);
}
