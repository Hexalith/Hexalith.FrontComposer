using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

[Trait("Category", "Governance")]
public sealed class CiGovernanceTests {
    private static readonly string[] ApprovedStrykerTargetRoots = [
        "src/Hexalith.FrontComposer.SourceTools/Parsing",
        "src/Hexalith.FrontComposer.SourceTools/Transforms",
    ];
    private static readonly string[] StrykerTriageActions = [
        "kill-test-added",
        "equivalent-accepted",
        "deferred-with-owner",
        "blocking",
    ];

    /// <summary>
    /// The isolated heavy lane is selected by trait but authenticated by a hard-coded identity
    /// allowlist in `quality.yml`. Pin both directions here so a renamed, added, or removed
    /// `GovernanceBuild` fact fails at test time instead of at the CI evidence step.
    /// </summary>
    [Fact]
    public void GovernanceBuildTraitedFacts_MatchTheWorkflowIdentityAllowlist() {
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));

        // Harvest only this lane's allowlist. Scanning the whole workflow would couple this pin to
        // any future step that pins identities for an unrelated trait.
        string evidenceStep = ExtractNamedStep(quality, "Gate 2b: Verify analyzer governance build MTP evidence");
        string[] allowlisted = [.. Regex.Matches(evidenceStep, @"--expected-test\s+(?<identity>\S+)")
            .Select(match => match.Groups["identity"].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

        string[] traited = [.. typeof(AnalyzerPolicyGovernanceTests).Assembly.GetTypes()
            .SelectMany(static type => type.GetMethods())
            .Where(static method => method.GetCustomAttributesData().Any(static attribute =>
                attribute.AttributeType.FullName == "Xunit.TraitAttribute"
                && attribute.ConstructorArguments.Count == 2
                && (string?)attribute.ConstructorArguments[0].Value == "Category"
                && (string?)attribute.ConstructorArguments[1].Value == "GovernanceBuild"))
            // Reflection spells a nested type `Outer+Inner`; MTP and the workflow allowlist spell
            // it `Outer.Inner`, so an unnormalized comparison would fail opaquely.
            .Select(static method => $"{method.DeclaringType!.FullName!.Replace('+', '.')}.{method.Name}")
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

        traited.ShouldNotBeEmpty("the isolated heavy lane must select at least one fact");
        traited.ShouldBe(
            allowlisted,
            "every GovernanceBuild fact must be named by a quality.yml --expected-test allowlist entry, and vice versa");
    }

    /// <summary>
    /// `Category=GovernanceBuild` is excluded solution-wide but selected only by the Shell-project
    /// heavy lane, so the trait applied anywhere else would run in no lane at all — and the
    /// reflection pin above, scoped to this assembly, would not see it. Pin the trait's home project
    /// at the source level, which is the only view that spans the other test assemblies.
    /// </summary>
    [Fact]
    public void GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns() {
        string root = RepositoryRoot();
        string heavyLaneProject = Path.Combine(root, "tests", "Hexalith.FrontComposer.Shell.Tests")
            + Path.DirectorySeparatorChar;

        string[] strays = [.. Directory
            .EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(heavyLaneProject, StringComparison.Ordinal))
            .Where(static file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(static file => Regex.IsMatch(
                File.ReadAllText(file),
                @"Trait\s*\(\s*""Category""\s*,\s*""GovernanceBuild""\s*\)"))
            .Order(StringComparer.Ordinal)];

        strays.ShouldBeEmpty(
            "GovernanceBuild is selected only by the Shell.Tests heavy lane; the trait outside that "
            + "project is excluded everywhere and selected nowhere");
    }

    [Fact]
    public void CommitlintJob_BlocksPrTitlesAndCommitMessagesUsedBySemanticRelease() {
        // REL-2 (2026-07-13): commitlint moved out of the inline ci.yml job into the dedicated
        // commitlint.yml reusable caller (Tenants parity). semantic-release derives versions from
        // commit messages and this repository pushes to main directly, so the gate MUST run on
        // both pull requests and pushes to main; the shared reusable owns the actual PR-title /
        // PR-commit-range / last-main-commit validation.
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/commitlint.yml"));

        WorkflowContinueOnErrorMatcher.MayContinueOnError(workflow).ShouldBeFalse();

        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(workflow);
        doc.HasTrigger("pull_request").ShouldBeTrue("commitlint.yml must run on pull requests.");
        doc.HasTrigger("push").ShouldBeTrue("commitlint.yml must run on pushes to main.");
        doc.TriggerCoversBranch("pull_request", "main").ShouldBeTrue(
            "commitlint.yml pull_request trigger must cover branch main.");
        doc.TriggerCoversBranch("push", "main").ShouldBeTrue(
            "commitlint.yml push trigger must cover branch main.");
    }

    [Fact]
    public void AgentEntryPoints_CommitMessageGuidance_IsSynchronizedAndFailClosed() {
        string root = RepositoryRoot();
        string agents = File.ReadAllText(Path.Combine(root, "AGENTS.md")).ReplaceLineEndings("\n");
        string claude = File.ReadAllText(Path.Combine(root, "CLAUDE.md")).ReplaceLineEndings("\n");
        string copilot = File.ReadAllText(Path.Combine(root, ".github/copilot-instructions.md")).ReplaceLineEndings("\n");

        claude.ShouldBe(agents);
        copilot.ShouldBe(agents);

        string expectedGitAndSubmodulesGuidance = """
            ## Git and Submodules

            - Before Git work, inspect the current repository's branch, working tree,
              remotes, and recent history.
            - Any commit message an assistant creates, suggests, or uses, including Claude,
              Codex, Cursor, GitHub Copilot, and supported Visual Studio Copilot commit-message
              generation, must follow Conventional Commits and satisfy both the owning
              repository's effective commitlint policy and its tracked Git guidance.
            - Before presenting or using a message, an assistant capable of running repository tooling must validate the exact full candidate with the owning repository's pinned commitlint CLI and preserve successful validation evidence.
              If validation rejects the candidate, report the rule violations, revise the message, and revalidate it; if the validator cannot run, report the exact command and blocker and do not present or use the candidate until validation succeeds. Never bypass commit validation.
            - When repository instructions are enabled, Visual Studio 2026 version 18.6 and later reads `.github/copilot-instructions.md`; older, disabled, or unsupported cases are not controlled by this file.
              These instructions guide generation but cannot execute commitlint or guarantee compliance; the installed commit-message hook and blocking CI commitlint gate remain enforcement layers.
            - In an umbrella workspace, initialize or update only dependencies declared by
              the top-level workspace `.gitmodules` file.
            - Never initialize or update a submodule's nested submodules unless the user
              explicitly requests that nested work. Never use recursive or remote submodule
              updates by default.
            - If nested submodules were initialized accidentally, deinitialize them before
              continuing.
            """.ReplaceLineEndings("\n");
        int guidanceStart = agents.IndexOf("## Git and Submodules\n", StringComparison.Ordinal);
        int guidanceEnd = agents.IndexOf("## Shared Entry Points\n", StringComparison.Ordinal);

        guidanceStart.ShouldBeGreaterThanOrEqualTo(0);
        guidanceEnd.ShouldBeGreaterThan(guidanceStart);
        guidanceStart.ShouldBe(agents.LastIndexOf("## Git and Submodules\n", StringComparison.Ordinal));
        guidanceEnd.ShouldBe(agents.LastIndexOf("## Shared Entry Points\n", StringComparison.Ordinal));
        agents[guidanceStart..guidanceEnd].TrimEnd().ShouldBe(expectedGitAndSubmodulesGuidance);
    }

    [Fact]
    public void BuildAndTestJob_IsBlockingAndHasGovernanceTelemetryGate() {
        // REL-2 (2026-07-13): the FrontComposer-only Gate 2b governance lane moved from the
        // inline ci.yml build-and-test job into the supplemental quality.yml (ci.yml now delegates
        // to the shared reusable domain-ci.yml). quality.yml is CI-authoritative for this gate.
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));

        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(workflow);
        WorkflowYamlNode buildJob = doc.GetRequiredJob("build-and-test");

        WorkflowYamlDocument.MayContinueOnError(buildJob).ShouldBeFalse();
        workflow.ShouldContain("Gate 2b: Infrastructure governance and telemetry contracts");
        workflow.ShouldContain("Category=Governance");
        workflow.ShouldContain("--results-directory ./TestResults/governance --report-xunit-trx");
        workflow.ShouldContain("Gate 2b: Analyzer governance build proofs");
        workflow.ShouldContain("Category=GovernanceBuild");
        workflow.ShouldContain("--results-directory ./TestResults/governance-build --report-xunit-trx");
    }

    [Fact]
    public void Gate2bGovernanceStep_IsNotMarkedAdvisory() {
        // F31 — verify the Gate 2b step itself never carries `continue-on-error: true`. The
        // job-header check above only proves the job is not advisory at job scope; a future
        // edit that marked the governance STEP advisory would slip through. Find the named
        // step body and assert its block does not contain a step-level continue-on-error flag.
        // REL-2 (2026-07-13): Gate 2b lives in the supplemental quality.yml after the CI migration.
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string gateName = "Gate 2b: Infrastructure governance and telemetry contracts";
        int idx = workflow.IndexOf(gateName, StringComparison.Ordinal);
        idx.ShouldBeGreaterThanOrEqualTo(0, $"workflow is missing the named step '{gateName}'.");

        // A step block ends at the next `      - name:` (six-space indented dash) or end of file.
        int nextStep = workflow.IndexOf("      - name:", idx + gateName.Length, StringComparison.Ordinal);
        string stepBody = nextStep < 0 ? workflow[idx..] : workflow[idx..nextStep];

        WorkflowContinueOnErrorMatcher.MayContinueOnError(stepBody).ShouldBeFalse();

        // Story 11.17d code review (2026-08-01 / 2026-08-02): the two catalog-compatibility
        // facts in this gate shell out to eng/dependency_graph.py, whose own semantic rules
        // -- the required-property and required-package checks -- are covered only by
        // tests/eng/test_dependency_graph.py. That suite ran in no workflow, so the entire
        // required-property loop could be deleted with every lane still green. Pin the named
        // Gate 2b step itself (comment-stripped, step-scoped) and refuse an advisory posture
        // on that block — a raw full-file ShouldContain would stay green on a YAML comment
        // or a sibling job while the blocking step was gone or marked continue-on-error.
        string stripped = StripYamlComments(workflow);
        string dependencyGraphStep = ExtractNamedStep(
            stripped,
            "Gate 2b: Dependency graph semantic policy tests");
        dependencyGraphStep.ShouldContain("python3 -m unittest tests/eng/test_dependency_graph.py");
        dependencyGraphStep.ShouldContain("python3 -m unittest tests/eng/test_dependency_handoff.py");
        dependencyGraphStep.ShouldContain("python3 -m unittest tests/eng/test_release_contract.py");
        dependencyGraphStep.ShouldContain("python3 -m unittest tests/eng/test_release_evidence_v2.py");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(dependencyGraphStep).ShouldBeFalse();

        string preparation = ExtractNamedStep(stripped, "Prepare exact governance catalog objects");
        preparation.ShouldContain("python3 eng/dependency_graph.py --root . acquire-catalogs --event-base \"$event_base\" --candidate \"$CANDIDATE\"");
        preparation.ShouldContain("event_base=\"$PULL_REQUEST_BASE\"");
        preparation.ShouldContain("event_base=\"$PUSH_BEFORE\"");
        preparation.ShouldContain("set -euo pipefail");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(preparation).ShouldBeFalse();
        preparation.ShouldNotContain("if:");
        stripped.IndexOf("Prepare exact governance catalog objects", StringComparison.Ordinal)
            .ShouldBeLessThan(stripped.IndexOf(gateName, StringComparison.Ordinal));
    }

    [Fact]
    public void StoryArtifactValidatorGate_IsBlockingAndExact() {
        string root = RepositoryRoot();
        string rawQuality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(rawQuality);
        WorkflowYamlNode blockingJob = doc.GetRequiredJob("build-and-test");
        WorkflowYamlDocument.MayContinueOnError(blockingJob).ShouldBeFalse();
        blockingJob.TryGetProperty("if", out _).ShouldBeFalse("build-and-test job must not be conditionally skipped.");

        IReadOnlyList<WorkflowYamlNode> matchingSteps = doc.FindNamedStepsAcrossWorkflow(
            "Gate 2b: Story artifact validator tests");
        matchingSteps.Count.ShouldBe(
            1,
            "the authoritative validator test step must not be shadowed by an advisory duplicate.");

        IReadOnlyList<WorkflowYamlNode> jobSteps = doc.FindNamedSteps(
            "build-and-test",
            "Gate 2b: Story artifact validator tests");
        jobSteps.Count.ShouldBe(1);
        WorkflowYamlNode blockingStep = jobSteps[0];
        blockingStep.TryGetScalar("run", out string? runScript).ShouldBeTrue(
            "the blocking validator step must define a scalar run command.");
        runScript!.Trim().ShouldBe(
            "python3 -m unittest eng.tests.test_validate_story_artifacts",
            "the blocking validator command must remain exact and unwrapped.");
        WorkflowYamlDocument.MayContinueOnError(blockingStep).ShouldBeFalse();
        blockingStep.TryGetProperty("if", out _).ShouldBeFalse();
        runScript.ShouldNotContain("|| true");
        runScript.ShouldNotContain("set +e");

        // "Blocking" was never actually pinned: every assertion above constrains the job
        // and the step, but none required the workflow to run on a pull request at all.
        // Dropping the trigger would leave this fact green while the gate stopped gating.
        // Without `pull_request` Gate 2b never blocks a merge; without `push` it never
        // covers the merged head.
        doc.HasTrigger("pull_request").ShouldBeTrue("quality.yml must declare a pull_request trigger.");
        doc.HasTrigger("push").ShouldBeTrue("quality.yml must declare a push trigger.");
        doc.TriggerCoversBranch("pull_request", "main").ShouldBeTrue("quality.yml pull_request trigger must cover main.");
        doc.TriggerCoversBranch("push", "main").ShouldBeTrue("quality.yml push trigger must cover main.");
    }

    [Fact]
    public void BlockingTestLanes_ExcludeQuarantinedTestsWithoutSkippingGovernance() {
        // REL-2 (2026-07-13): the trait-filtered test lanes moved from the inline ci.yml into the
        // supplemental quality.yml; the release path no longer re-runs tests (the reusable
        // domain-release.yml publishes and CI already gated the head). REL-3 (2026-07-18): the
        // release-lane test run moved from the supplemental evidence workflow into the
        // pre-publication orchestrator, which runs the release tests (Gate 3a filter)
        // against the exact candidates before any publication side effect.
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));

        string defaultLane = ExtractNamedStep(quality, "Gate 3a: Unit + bUnit (default lane)");
        foreach (string trait in new[] { "Governance", "GovernanceBuild", "Performance", "e2e-palette", "NightlyProperty", "Quarantined" }) {
            defaultLane.ShouldContain($"--filter-not-trait \"Category={trait}\"");
        }
        defaultLane.ShouldContain("--test-modules \"tests/Hexalith.FrontComposer.*.Tests/bin/Release/*/Hexalith.FrontComposer.*.Tests.dll\"");
        defaultLane.ShouldContain("--report-xunit-trx");
        defaultLane.ShouldContain("--coverage --coverage-output-format cobertura");
        defaultLane.ShouldContain("--results-directory ./TestResults/default");
        defaultLane.ShouldNotContain("--report-xunit-trx-filename");
        defaultLane.ShouldNotContain("--coverage-output ");
        defaultLane.ShouldNotContain("--ignore-exit-code");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(defaultLane).ShouldBeFalse();

        string governanceLane = ExtractNamedStep(quality, "Gate 2b: Infrastructure governance and telemetry contracts");
        governanceLane.ShouldContain("--filter-trait \"Category=Governance\"");
        governanceLane.ShouldContain("--filter-not-trait \"Category=GovernanceBuild\"");
        governanceLane.ShouldContain("--ignore-exit-code 8");
        governanceLane.ShouldContain("--results-directory ./TestResults/governance --report-xunit-trx");
        governanceLane.ShouldNotContain("--report-xunit-trx-filename");
        governanceLane.ShouldNotContain("--filter-not-trait \"Category=Quarantined\"");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(governanceLane).ShouldBeFalse();

        string analyzerBuildLane = ExtractNamedStep(quality, "Gate 2b: Analyzer governance build proofs");
        Regex.Count(
            quality,
            Regex.Escape("- name: 'Gate 2b: Analyzer governance build proofs'"))
            .ShouldBe(1);
        analyzerBuildLane.ShouldContain("dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj");
        analyzerBuildLane.ShouldContain("--configuration Release --no-build");
        analyzerBuildLane.ShouldContain("--filter-trait \"Category=GovernanceBuild\"");
        analyzerBuildLane.ShouldContain("--results-directory ./TestResults/governance-build --report-xunit-trx");
        analyzerBuildLane.ShouldNotContain("--ignore-exit-code");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(analyzerBuildLane).ShouldBeFalse();
        analyzerBuildLane.ShouldNotContain("\n        if:");

        string analyzerBuildEvidence = ExtractNamedStep(
            quality,
            "Gate 2b: Verify analyzer governance build MTP evidence");
        Regex.Count(
            quality,
            Regex.Escape("- name: 'Gate 2b: Verify analyzer governance build MTP evidence'"))
            .ShouldBe(1);
        analyzerBuildEvidence.ShouldContain("ci_governance.py validate-mtp-evidence");
        analyzerBuildEvidence.ShouldContain("--results-dir ./TestResults/governance-build");
        analyzerBuildEvidence.ShouldContain("--expected-trx-files 1");
        analyzerBuildEvidence.ShouldContain("--require-tests");
        analyzerBuildEvidence.ShouldContain(
            "--expected-test Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_ActivatedReleaseBuild_MatchesForcedRecommendedCandidate");
        analyzerBuildEvidence.ShouldContain(
            "--expected-test Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_Story1122RecordedProjects_RemainRecommendedClean");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(analyzerBuildEvidence).ShouldBeFalse();
        analyzerBuildEvidence.ShouldNotContain("\n        if:");

        // Pin the executable MTP argument pairs in the orchestrator's dotnet-test
        // invocation, not bare trait strings that comments could satisfy.
        foreach (string trait in new[] { "GovernanceBuild", "Performance", "e2e-palette", "NightlyProperty", "Quarantined" }) {
            orchestrator.ShouldContain($"\"--filter-not-trait\", \"Category={trait}\",");
        }
        orchestrator.ShouldContain("\"--report-xunit-trx\",");
        orchestrator.ShouldNotContain("\"--filter\",");
        orchestrator.ShouldNotContain("\"--logger\",");

        string performanceLane = ExtractNamedStep(quality, "Gate 3c: Performance bench (Performance lane)");
        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(performanceLane).ShouldBeTrue();
        performanceLane.ShouldContain("--filter-trait \"Category=Performance\"");
        performanceLane.ShouldContain("--ignore-exit-code 8");
        performanceLane.ShouldContain("--results-directory ./TestResults/performance --report-xunit-trx");
        performanceLane.ShouldNotContain("--report-xunit-trx-filename");

        string paletteLane = ExtractNamedStep(quality, "Gate 3b: Palette E2E (e2e-palette lane)");
        paletteLane.ShouldContain("--filter-trait \"Category=e2e-palette\"");
        paletteLane.ShouldContain("--ignore-exit-code 8");
        paletteLane.ShouldContain("--results-directory ./TestResults/e2e-palette --report-xunit-trx");
        paletteLane.ShouldNotContain("--report-xunit-trx-filename");
    }

    [Fact]
    public void QuarantineLane_IsWarningOnlyAndPublishesBoundedEvidence() {
        // REL-2 (2026-07-13): the advisory quarantine lane + telemetry moved to quality.yml.
        string root = RepositoryRoot();
        string ci = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));

        string quarantineLane = ExtractNamedStep(ci, "Gate 3d: Quarantined tests (warning-only)");
        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(quarantineLane).ShouldBeTrue();
        quarantineLane.ShouldContain("--filter-trait \"Category=Quarantined\"");
        quarantineLane.ShouldContain("--ignore-exit-code 8");
        quarantineLane.ShouldContain("--results-directory ./TestResults/quarantine --report-xunit-trx");
        quarantineLane.ShouldNotContain("--report-xunit-trx-filename");

        ci.ShouldContain("ci_governance.py summarize-quarantine");
        ci.ShouldContain("artifacts/quarantine/quarantine-summary.md");
        ci.ShouldContain("artifacts/quarantine/quarantine-summary.json");
        ci.ShouldContain("Upload quarantine artifacts");
    }

    [Fact]
    public void NightlyPropertyLane_IsAdvisoryInQualityWorkflowAndDocumented() {
        string root = RepositoryRoot();
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")));
        string developmentGuide = File.ReadAllText(Path.Combine(root, "_bmad-output/project-docs/development-guide.md"));
        string projectContext = File.ReadAllText(Path.Combine(root, "_bmad-output/project-context.md"));

        string defaultLane = ExtractNamedStep(quality, "Gate 3a: Unit + bUnit (default lane)");
        defaultLane.ShouldContain("--filter-not-trait \"Category=NightlyProperty\"");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(defaultLane).ShouldBeFalse();

        string nightlyPropertyLane = ExtractNamedStep(quality, "Gate 3e: Nightly property tests (NightlyProperty lane)");
        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(nightlyPropertyLane).ShouldBeTrue();
        nightlyPropertyLane.ShouldContain("DiffEngine_Disabled: true");
        nightlyPropertyLane.ShouldContain("--configuration Release --no-build");
        nightlyPropertyLane.ShouldContain("--filter-trait \"Category=NightlyProperty\"");
        nightlyPropertyLane.ShouldContain("--ignore-exit-code 8");
        nightlyPropertyLane.ShouldContain("--results-directory ./TestResults/nightly-property --report-xunit-trx");
        nightlyPropertyLane.ShouldNotContain("--report-xunit-trx-filename");

        developmentGuide.ShouldContain("nightly property (`NightlyProperty`), and quarantine (`Quarantined`) lanes are advisory");
        projectContext.ShouldContain("`e2e-palette`, `Performance`, `NightlyProperty`, and `Quarantined` are");
        projectContext.ShouldContain("advisory/warning-only");
    }

    [Fact]
    public void Gate3aDefaultLane_ExcludesGovernanceWhileGate2bRemainsAuthoritativeBlockingLane() {
        // DW-1789: Gate 2b is the authoritative blocking Governance lane in quality.yml (covering
        // both ordinary Category=Governance and isolated Category=GovernanceBuild proofs). Gate 3a
        // must exclude Category=Governance to prevent duplicate Governance execution while keeping
        // strict 7-module MTP evidence (Shell.Tests.Bench contains only Performance and Governance
        // tests) and keeping release_prepublish.py's standalone phase_tests() running Governance.
        string root = RepositoryRoot();
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")));
        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));

        string buildJob = ExtractJobBlock(quality, "build-and-test");
        buildJob.ShouldNotBeNullOrEmpty();

        string governanceLane = ExtractNamedStep(buildJob, "Gate 2b: Infrastructure governance and telemetry contracts");
        governanceLane.ShouldContain("--configuration Release --no-build");
        governanceLane.ShouldContain("--filter-trait \"Category=Governance\"");
        governanceLane.ShouldContain("--filter-not-trait \"Category=GovernanceBuild\"");
        governanceLane.ShouldContain("--results-directory ./TestResults/governance --report-xunit-trx");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(governanceLane).ShouldBeFalse();
        governanceLane.ShouldNotContain("\n        if:");

        string governanceEvidence = ExtractNamedStep(buildJob, "Gate 2b: Verify Governance MTP evidence");
        governanceEvidence.ShouldContain("ci_governance.py validate-mtp-evidence");
        governanceEvidence.ShouldContain("--results-dir ./TestResults/governance");
        governanceEvidence.ShouldContain("--minimum-trx-files 1");
        governanceEvidence.ShouldContain("--require-tests");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(governanceEvidence).ShouldBeFalse();
        governanceEvidence.ShouldNotContain("\n        if:");

        string analyzerBuildLane = ExtractNamedStep(buildJob, "Gate 2b: Analyzer governance build proofs");
        analyzerBuildLane.ShouldContain("--filter-trait \"Category=GovernanceBuild\"");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(analyzerBuildLane).ShouldBeFalse();
        analyzerBuildLane.ShouldNotContain("\n        if:");

        string defaultLane = ExtractNamedStep(buildJob, "Gate 3a: Unit + bUnit (default lane)");
        defaultLane.ShouldContain("--test-modules \"tests/Hexalith.FrontComposer.*.Tests/bin/Release/*/Hexalith.FrontComposer.*.Tests.dll\"");
        defaultLane.ShouldContain("--filter-not-trait \"Category=Governance\"");
        defaultLane.ShouldContain("--filter-not-trait \"Category=GovernanceBuild\"");
        defaultLane.ShouldContain("--results-directory ./TestResults/default");
        defaultLane.ShouldContain("--no-artifact-post-processing");
        defaultLane.ShouldNotContain("--ignore-exit-code");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(defaultLane).ShouldBeFalse();
        defaultLane.ShouldNotContain("\n        if:");

        string defaultEvidence = ExtractNamedStep(buildJob, "Gate 3a: Verify default MTP evidence");
        defaultEvidence.ShouldContain("--results-dir ./TestResults/default");
        defaultEvidence.ShouldContain("--expected-trx-files 7");
        defaultEvidence.ShouldContain("--require-tests");
        defaultEvidence.ShouldContain("--require-distinct-modules");
        defaultEvidence.ShouldContain("--coverage-dir ./TestResults/default");
        defaultEvidence.ShouldContain("--expected-coverage-files 7");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(defaultEvidence).ShouldBeFalse();
        defaultEvidence.ShouldNotContain("\n        if:");

        buildJob.IndexOf("Gate 2b: Infrastructure governance and telemetry contracts", StringComparison.Ordinal)
            .ShouldBeLessThan(buildJob.IndexOf("Gate 3a: Unit + bUnit (default lane)", StringComparison.Ordinal));
        orchestrator.ShouldNotContain("\"--filter-not-trait\", \"Category=Governance\",");
    }

    [Fact]
    public void QualityWorkflow_PinsContractPactStaleAndArtifactGates() {
        // REL-2 code-review P3 (2026-07-13): Gate 2c (Contract pacts + contract-artifact validation +
        // the stale-pact-diff guard) relocated from the inline ci.yml into the supplemental
        // quality.yml. Pin it at its new home so a future edit cannot silently drop the sole
        // enforcement that drifted EventStore consumer pacts are caught (AC8 / PRD NFR-11).
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));

        string pactLane = ExtractNamedStep(quality, "Gate 2c: Contract pacts");
        pactLane.ShouldContain("--filter-trait \"Category=Contract\"");
        pactLane.ShouldContain("--report-xunit-trx-filename test-results-contract.trx");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(pactLane).ShouldBeFalse();

        // EventStore-owned provider verification over real loopback TCP. Proof is the step's exit
        // code plus the uploaded CI report; nothing is written to a committed evidence folder.
        string providerLane = ExtractNamedStep(quality, "Gate 2c: Live EventStore provider verification");
        providerLane.ShouldContain("set -euo pipefail");
        providerLane.ShouldContain("-getProperty:TargetFramework");
        providerLane.ShouldContain("bin/Release/$provider_test_framework/Hexalith.EventStore.ProviderVerification.Tests.dll");
        providerLane.ShouldContain("bin/Release/$provider_framework/Hexalith.EventStore.ProviderVerification.dll");
        providerLane.ShouldNotContain("bin/Release/net10.0/");
        providerLane.ShouldNotContain("bin/Release/net11.0/");
        providerLane.ShouldContain("--verification-mode live-compatibility");
        providerLane.ShouldContain("--report-output \"$GITHUB_WORKSPACE/artifacts/contracts/provider-verification.json\"");
        providerLane.ShouldContain("test -s \"$GITHUB_WORKSPACE/artifacts/contracts/provider-verification.json\"");
        providerLane.ShouldNotContain("evidence/");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(providerLane).ShouldBeFalse();
        providerLane.ShouldNotContain("\n        if:");

        string artifactLane = ExtractNamedStep(quality, "Gate 2c: Validate contract artifacts");
        artifactLane.ShouldContain("shell: pwsh");
        // The switch makes the validator redaction-scan the provider report before it is uploaded.
        artifactLane.TrimEnd().ShouldEndWith("run: ./eng/validate-contract-artifacts.ps1 -RequireProviderVerification");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(artifactLane).ShouldBeFalse();

        string stalePactGuard = ExtractNamedStep(quality, "Gate 2c: Fail on stale pact diff");
        stalePactGuard.ShouldContain("git diff --exit-code -- tests/Hexalith.FrontComposer.Shell.Tests/Pact");
        stalePactGuard.ShouldContain("exit 1");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(stalePactGuard).ShouldBeFalse();

        int[] order = [
            quality.IndexOf(pactLane, StringComparison.Ordinal),
            quality.IndexOf(providerLane, StringComparison.Ordinal),
            quality.IndexOf(artifactLane, StringComparison.Ordinal),
            quality.IndexOf(stalePactGuard, StringComparison.Ordinal),
        ];
        order.ShouldAllBe(index => index >= 0);
        order.SequenceEqual(order.Order()).ShouldBeTrue(
            "Gate 2c must run pacts, provider verification, validation, then the stale diff guard.");

        string uploadLane = ExtractNamedStep(quality, "Upload contract artifacts");
        uploadLane.ShouldContain("if: success()");
        uploadLane.ShouldContain("artifacts/contracts/**");
        uploadLane.ShouldNotContain("_bmad-output/");
    }

    [Fact]
    public void QualityWorkflow_RunsAllPinnedBrowsersOnLinux() {
        string rawQuality = File.ReadAllText(Path.Combine(RepositoryRoot(), ".github/workflows/quality.yml"));
        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(rawQuality);
        WorkflowYamlNode job = doc.GetRequiredJob("browser-regressions-linux");

        job.TryGetScalar("runs-on", out string? runsOn).ShouldBeTrue();
        runsOn.ShouldBe("ubuntu-latest");
        job.TryGetScalar("timeout-minutes", out string? timeoutMinutes).ShouldBeTrue();
        timeoutMinutes.ShouldBe("45");
        job.TryGetProperty("if", out _).ShouldBeFalse("browser-regressions-linux job must run unconditionally");
        WorkflowYamlDocument.MayContinueOnError(job).ShouldBeFalse();

        doc.TryGetJobStrategy("browser-regressions-linux", out WorkflowYamlNode strategy)
            .ShouldBeTrue("all three engines must run in separate matrix jobs");
        strategy.MappingEntries.Keys.Order(StringComparer.Ordinal).ShouldBe(
            ["fail-fast", "matrix"],
            ignoreOrder: false,
            customMessage: "the browser strategy must keep fail-fast and matrix without unexpected overrides");
        WorkflowYamlNode failFast = strategy.GetRequiredProperty("fail-fast");
        failFast.Kind.ShouldBe(WorkflowYamlNodeKind.Scalar);
        failFast.IsPlainScalar.ShouldBeTrue();
        failFast.ScalarValue.ShouldBe("false");

        WorkflowYamlNode matrix = strategy.GetRequiredProperty("matrix");
        matrix.Kind.ShouldBe(WorkflowYamlNodeKind.Mapping);
        matrix.MappingEntries.Keys.Order(StringComparer.Ordinal).ShouldBe(
            ["engine"],
            ignoreOrder: false,
            customMessage: "the explicit engine matrix must not omit an engine or add include/exclude overrides");
        matrix.GetRequiredProperty("engine").GetSequenceScalars().ShouldBe(
            ["chromium", "firefox", "webkit"],
            ignoreOrder: false,
            customMessage: "the explicit engine matrix must not omit an engine or add include/exclude overrides");

        job.ContainsMappingKeyRecursive("include").ShouldBeFalse();
        job.ContainsMappingKeyRecursive("exclude").ShouldBeFalse();

        IReadOnlyList<WorkflowYamlNode> steps = doc.GetJobSteps("browser-regressions-linux");
        steps.ShouldNotBeEmpty();
        foreach (WorkflowYamlNode step in steps) {
            WorkflowYamlDocument.MayContinueOnError(step).ShouldBeFalse();
            if (step.TryGetScalar("run", out string? stepRun) && stepRun is not null) {
                stepRun.ShouldNotContain("--recursive");
            }
        }

        WorkflowYamlNode checkoutStep = steps.Single(static step =>
            step.TryGetScalar("uses", out string? uses)
            && uses is not null
            && uses.StartsWith("actions/checkout@", StringComparison.Ordinal));
        checkoutStep.GetRequiredProperty("with").GetRequiredScalar("submodules").ShouldBe("false");

        doc.FindNamedSteps("browser-regressions-linux", "Initialize root build submodule").Single()
            .GetRequiredScalar("run")
            .ShouldContain("git -c submodule.recurse=false submodule update --init references/Hexalith.Builds");
        doc.FindNamedSteps("browser-regressions-linux", "Install pinned Playwright workspace").Single()
            .GetRequiredScalar("run").ShouldContain("npm ci");
        // Some specs launch another engine explicitly, so each job still installs every pinned browser.
        doc.FindNamedSteps("browser-regressions-linux", "Install all pinned Playwright browsers").Single()
            .GetRequiredScalar("run").ShouldContain("npx playwright install --with-deps chromium firefox webkit");
        doc.FindNamedSteps("browser-regressions-linux", "Build Counter browser host").Single()
            .GetRequiredScalar("run").ShouldContain("dotnet build samples/Counter/Counter.Web/Counter.Web.csproj --configuration Release -m:1");
        doc.FindNamedSteps("browser-regressions-linux", "Build CLI browser fixture").Single()
            .GetRequiredScalar("run").ShouldContain("dotnet build src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj --configuration Release -m:1");
        doc.FindNamedSteps("browser-regressions-linux", "Build Debug Counter diagnostic host").Single()
            .GetRequiredScalar("run").ShouldContain("--configuration Debug --disable-build-servers -m:1");
        doc.FindNamedSteps("browser-regressions-linux", "Run browser launch and scroll regressions").Single()
            .GetRequiredScalar("run").ShouldContain("node --test scripts/owned-process.test.mjs scripts/expand-in-row.test.mjs scripts/run-epic9-live-proof.test.mjs");
        doc.FindNamedSteps("browser-regressions-linux", "Typecheck browser regressions").Single()
            .GetRequiredScalar("run").ShouldContain("npm run typecheck");
        doc.FindNamedSteps("browser-regressions-linux", "Test accessibility evidence attempt validation").Single()
            .GetRequiredScalar("run").ShouldContain("node --test scripts/a11y-state-evidence.test.mjs");

        const string evidenceRunId = "${{ github.run_id }}-${{ github.run_attempt }}-linux-${{ matrix.engine }}";
        WorkflowYamlNode runStep = doc.FindNamedSteps("browser-regressions-linux", "Run all specs for selected browser engine").Single();
        runStep.GetRequiredProperty("env").GetRequiredScalar("FC_A11Y_EVIDENCE_RUN_ID").ShouldBe(evidenceRunId);
        string runCommand = runStep.GetRequiredScalar("run");
        runCommand.Trim().ShouldBe("npx playwright test --project=${{ matrix.engine }} --workers 2");
        runCommand.ShouldNotContain("--grep");
        runCommand.ShouldNotContain("--shard");
        runStep.TryGetProperty("if", out _).ShouldBeFalse();

        WorkflowYamlNode evidenceStep = doc.FindNamedSteps("browser-regressions-linux", "Validate selected Linux accessibility engine and run").Single();
        evidenceStep.GetRequiredScalar("if").ShouldBe("always()");
        WorkflowYamlNode evidenceEnv = evidenceStep.GetRequiredProperty("env");
        evidenceEnv.GetRequiredScalar("FC_A11Y_EVIDENCE_RUN_ID").ShouldBe(evidenceRunId);
        evidenceEnv.GetRequiredScalar("FC_A11Y_EVIDENCE_ENGINE").ShouldBe("${{ matrix.engine }}");
        evidenceStep.GetRequiredScalar("run").Trim().ShouldBe("npm run validate:a11y-artifacts");

        doc.FindNamedSteps("browser-regressions-linux", "Validate Linux visual governance").Single()
            .GetRequiredScalar("run").ShouldContain("npm run validate:visual-governance");

        WorkflowYamlNode uploadStep = doc.FindNamedSteps("browser-regressions-linux", "Upload Linux browser results").Single();
        uploadStep.TryGetScalar("if", out string? uploadIf).ShouldBeTrue();
        uploadIf.ShouldBe("always()");
        WorkflowYamlNode uploadWith = uploadStep.GetRequiredProperty("with");
        uploadWith.TryGetScalar("name", out string? uploadName).ShouldBeTrue();
        uploadName.ShouldBe("browser-regressions-linux-results-${{ matrix.engine }}-${{ github.run_attempt }}");
        uploadWith.TryGetProperty("overwrite", out _).ShouldBeFalse();
        uploadWith.TryGetScalar("if-no-files-found", out string? ifNoFiles).ShouldBeTrue();
        ifNoFiles.ShouldBe("error");
    }

    [Fact]
    public void QualityWorkflow_RunsDebugGatedShellTestsInDebug() {
        // Story 15.2 review D1: Release lanes compile out `#if DEBUG` diagnostic gates and their
        // test branches. Pin the separate Debug job so it cannot silently become Release, advisory
        // or empty.
        string root = RepositoryRoot();
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        string job = ExtractJobBlock(quality, "debug-gated-tests");
        job.ShouldNotBeNullOrEmpty();
        string upload = ExtractNamedStep(job, "Upload DEBUG-gated test results");
        const string uploadCondition = "        if: always()\n";
        int conditionStart = upload.IndexOf(uploadCondition, StringComparison.Ordinal);
        conditionStart.ShouldBeGreaterThanOrEqualTo(0);
        string unconditionalJob = job.Remove(job.IndexOf(upload, StringComparison.Ordinal) + conditionStart, uploadCondition.Length);
        Regex.IsMatch(unconditionalJob, @"^[ \t]*if[ \t]*:", RegexOptions.Multiline).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(job).ShouldBeFalse();
        job.ShouldContain("git -c submodule.recurse=false submodule update --init references/Hexalith.Builds");
        job.ShouldNotContain("--recursive");
        string build = ExtractNamedStep(job, "Build Debug Shell tests");
        build.ShouldContain(
            "dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Debug");
        build.ShouldNotContain("\n        if:");
        string run = ExtractNamedStep(job, "Run DEBUG-gated Shell test classes");
        run.ShouldContain("DiffEngine_Disabled: true");
        run.ShouldContain("--configuration Debug --no-build");
        run.ShouldNotContain("--ignore-exit-code");
        run.ShouldNotContain("|| true");
        run.ShouldNotContain("\n        if:");
        string[] workflowClasses = [.. Regex.Matches(run, @"--filter-class\s+(?<identity>\S+)")
            .Select(match => match.Groups["identity"].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
        string testRoot = Path.Combine(root, "tests", "Hexalith.FrontComposer.Shell.Tests");
        string[] debugGatedClasses = [.. Directory
            .EnumerateFiles(testRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(testRoot, file).Split(Path.DirectorySeparatorChar)
                .Any(static segment => segment is "bin" or "obj"))
            .Select(File.ReadAllText)
            .Where(static source => Regex.IsMatch(source, @"^[ \t]*#if[ \t]+!?DEBUG\b", RegexOptions.Multiline | RegexOptions.CultureInvariant))
            // Parse both builds so a whole class inside either directive remains discoverable.
            .SelectMany(static source => new[] {
                CSharpSyntaxTree.ParseText(source).GetRoot(),
                CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(preprocessorSymbols: ["DEBUG"])).GetRoot(),
            })
            .SelectMany(static syntax => syntax.DescendantNodes().OfType<ClassDeclarationSyntax>())
            .Where(static declaration => !declaration.Ancestors().OfType<TypeDeclarationSyntax>().Any())
            .Select(static declaration => string.Join(".", declaration.Ancestors()
                .OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(static ns => ns.Name.ToString()))
                + "." + declaration.Identifier.ValueText)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
        debugGatedClasses.ShouldNotBeEmpty("the Debug lane must cover source classes with DEBUG-dependent assertions");
        workflowClasses.ShouldBe(debugGatedClasses,
            "every DEBUG-dependent Shell test class must be selected by the Debug lane, and vice versa");

        string evidence = ExtractNamedStep(job, "Verify DEBUG-gated MTP evidence");
        evidence.ShouldContain("--results-dir ./TestResults/debug-gated");
        evidence.ShouldContain("--expected-trx-files 1");
        evidence.ShouldContain("--require-tests");
        evidence.ShouldNotContain("\n        if:");

        upload.ShouldContain("uses: actions/upload-artifact@043fb46d1a93c77aae656e7c1c64a875d1fc6a0a");
        upload.ShouldContain("path: 'TestResults/debug-gated/**'");
    }

    [Fact]
    public void QualityWorkflow_PinsAccessibilityVisualGate() {
        // REL-2 code-review P3 (2026-07-13): the Playwright a11y/visual job (the sole automated
        // accessibility + visual-regression gate) relocated from ci.yml into quality.yml. Pin the job
        // and its non-advisory test step so it cannot be silently dropped or made advisory (AC8 / PRD
        // NFR-11 requires e2e a11y/visual for the changed surface).
        // Windows MAX_PATH (2026-08-05): accessibility-visual must initialize only
        // references/Hexalith.Builds — never EventStore evidence trees or a bare/full submodule init.
        string root = RepositoryRoot();
        string rawQuality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        WorkflowYamlDocument qualityDoc = WorkflowYamlDocument.Parse(rawQuality);
        WorkflowYamlNode a11yJobNode = qualityDoc.GetRequiredJob("accessibility-visual");
        WorkflowYamlDocument.MayContinueOnError(a11yJobNode).ShouldBeFalse();
        // Follow-up review (2026-09-02): a job-level `if:` skips every step below while each
        // step-scoped assertion still passes, so the job header itself must stay unconditional.
        a11yJobNode.TryGetProperty("if", out _)
            .ShouldBeFalse("the accessibility-visual job must not be conditionally skipped");

        string quality = StripYamlComments(rawQuality);
        string a11yJob = ExtractJobBlock(quality, "accessibility-visual");
        a11yJob.ShouldNotBeNullOrEmpty();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(a11yJob).ShouldBeFalse();

        quality.ShouldContain("accessibility-visual:");
        quality.ShouldContain("npm run validate:visual-governance");
        quality.ShouldContain("npm run validate:a11y-artifacts");

        string a11yStep = ExtractNamedStep(a11yJob, "Run accessibility, keyboard, media, zoom, and visual specimen gate");
        a11yStep.ShouldContain("npm run test:a11y");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(a11yStep).ShouldBeFalse();

        string legacyInstallStep = ExtractNamedStep(a11yJob, "Install legacy Story 2.2 Playwright dependencies");
        legacyInstallStep.ShouldContain("id: legacy_deps");
        legacyInstallStep.ShouldContain("working-directory: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd");
        legacyInstallStep.ShouldContain("run: npm ci");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(legacyInstallStep).ShouldBeFalse();

        string legacyResultContractStep = ExtractNamedStep(a11yJob, "Run legacy Story 2.2 result-contract tests");
        legacyResultContractStep.ShouldContain("id: legacy_contract");
        legacyResultContractStep.ShouldContain("working-directory: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd");
        legacyResultContractStep.ShouldContain("run: npm run test:runner");

        string legacyChromiumStep = ExtractNamedStep(a11yJob, "Install legacy Story 2.2 Chromium browser");
        legacyChromiumStep.ShouldContain("id: legacy_chromium");
        legacyChromiumStep.ShouldContain("working-directory: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd");
        legacyChromiumStep.ShouldContain("run: npx playwright install --with-deps chromium");
        foreach (string blockingLegacyStep in new[] { legacyResultContractStep, legacyChromiumStep }) {
            WorkflowContinueOnErrorMatcher.MayContinueOnError(blockingLegacyStep).ShouldBeFalse();
            Regex.IsMatch(
                    blockingLegacyStep,
                    @"^[ \t]*if[ \t]*:",
                    RegexOptions.Multiline | RegexOptions.CultureInvariant)
                .ShouldBeFalse("legacy Story 2.2 prerequisite and contract steps must run unconditionally");
        }

        string legacyBrowserStep = ExtractNamedStep(a11yJob, "Run legacy Story 2.2 live browser gate");
        legacyBrowserStep.ShouldContain("working-directory: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd");
        legacyBrowserStep.ShouldContain("FC_STORY_2_2_OUTPUT_DIR: artifacts/story-2-2-live");
        legacyBrowserStep.ShouldContain("run: npm run story2.2:e2e");
        legacyBrowserStep.ShouldContain("if: ${{ !cancelled()");
        legacyBrowserStep.ShouldContain("steps.legacy_deps.outcome == 'success'");
        legacyBrowserStep.ShouldContain("steps.legacy_contract.outcome == 'success'");
        legacyBrowserStep.ShouldContain("steps.legacy_chromium.outcome == 'success'");
        legacyBrowserStep.ShouldContain("steps.counter_build.outcome == 'success'");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(legacyBrowserStep).ShouldBeFalse();
        string counterBuildStep = ExtractNamedStep(a11yJob, "Build Counter specimen host");
        counterBuildStep.ShouldContain("id: counter_build");
        a11yJob.IndexOf(legacyInstallStep, StringComparison.Ordinal)
            .ShouldBeLessThan(a11yJob.IndexOf(legacyResultContractStep, StringComparison.Ordinal));
        a11yJob.IndexOf(legacyResultContractStep, StringComparison.Ordinal)
            .ShouldBeLessThan(a11yJob.IndexOf(legacyChromiumStep, StringComparison.Ordinal));
        a11yJob.IndexOf(legacyChromiumStep, StringComparison.Ordinal)
            .ShouldBeLessThan(a11yJob.IndexOf(legacyBrowserStep, StringComparison.Ordinal));
        a11yJob.IndexOf(a11yStep, StringComparison.Ordinal)
            .ShouldBeLessThan(a11yJob.IndexOf(legacyBrowserStep, StringComparison.Ordinal));

        string artifactUploadStep = ExtractNamedStep(a11yJob, "Upload accessibility and visual artifacts");
        artifactUploadStep.ShouldContain("artifacts/story-2-2-live/**");

        // Follow-up review (2026-09-02): bound the guard to its own step block. ExtractNamedStep
        // ends a slice only at the next `- name:`, so a bare `- uses:` neighbour would be absorbed
        // and turn the exit-code-tail assertion red for an unrelated workflow edit.
        string settingsPersistenceStep = FindStepBlockContaining(
            a11yJob,
            "run: npm run test:settings-persistence-storage-key");
        settingsPersistenceStep.ShouldNotBeEmpty();
        settingsPersistenceStep.ShouldContain(
            "- name: Run settings-persistence storage-key regression (browserless)");
        settingsPersistenceStep.ShouldContain("working-directory: tests/e2e");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(settingsPersistenceStep).ShouldBeFalse();
        Regex.IsMatch(
                settingsPersistenceStep,
                @"^[ \t]*if[ \t]*:",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBeFalse("the blocking settings-persistence guard must run unconditionally");
        settingsPersistenceStep.TrimEnd().ShouldEndWith(
            "run: npm run test:settings-persistence-storage-key");
        a11yJob.IndexOf(settingsPersistenceStep, StringComparison.Ordinal)
            .ShouldBeLessThan(a11yJob.IndexOf(a11yStep, StringComparison.Ordinal));

        int checkoutStart = a11yJob.IndexOf("      - uses: actions/checkout@", StringComparison.Ordinal);
        checkoutStart.ShouldBeGreaterThanOrEqualTo(0);
        int checkoutEnd = a11yJob.IndexOf("\n      - ", checkoutStart + 1, StringComparison.Ordinal);
        checkoutEnd.ShouldBeGreaterThan(checkoutStart);
        string checkoutStep = a11yJob[checkoutStart..checkoutEnd];
        checkoutStep.ShouldContain("GIT_CONFIG_COUNT: 1");
        checkoutStep.ShouldContain("GIT_CONFIG_KEY_0: core.longpaths");
        checkoutStep.ShouldContain("GIT_CONFIG_VALUE_0: 'true'");
        checkoutStep.ShouldNotContain("git config --global");

        string initializeBuildSubmodules = ExtractNamedStep(a11yJob, "Initialize build submodules");
        a11yJob.ShouldContain("fetch-depth: 0");
        initializeBuildSubmodules.ShouldContain("shell: bash");
        initializeBuildSubmodules.ShouldContain(
            "git -c submodule.recurse=false submodule update --init references/Hexalith.Builds");
        initializeBuildSubmodules.ShouldNotContain("initialize-build");
        initializeBuildSubmodules.ShouldNotContain("references/Hexalith.EventStore");
        initializeBuildSubmodules
            .Replace("submodule update --init references/Hexalith.Builds", string.Empty, StringComparison.Ordinal)
            .ShouldNotContain("submodule update --init");
        initializeBuildSubmodules.ShouldContain("GIT_CONFIG_COUNT: 2");
        initializeBuildSubmodules.ShouldContain("GIT_CONFIG_KEY_0: core.symlinks");
        initializeBuildSubmodules.ShouldContain("GIT_CONFIG_VALUE_0: 'false'");
        initializeBuildSubmodules.ShouldContain("GIT_CONFIG_KEY_1: core.longpaths");
        initializeBuildSubmodules.ShouldContain("GIT_CONFIG_VALUE_1: 'true'");
        initializeBuildSubmodules.ShouldNotContain("git config --global");
        a11yJob.Replace(checkoutStep, string.Empty, StringComparison.Ordinal)
            .Replace(initializeBuildSubmodules, string.Empty, StringComparison.Ordinal)
            .ShouldNotContain("core.longpaths");

        foreach (string stepName in new[] {
            "Typecheck Playwright accessibility lane",
            "Run FC-NIP contract guards (browserless)",
            "Run settings-persistence storage-key regression (browserless)",
            "Install legacy Story 2.2 Playwright dependencies",
            "Run legacy Story 2.2 result-contract tests",
            "Install legacy Story 2.2 Chromium browser",
            "Run legacy Story 2.2 live browser gate",
            "Validate visual baseline governance",
            "Validate accessibility artifacts",
        }) {
            WorkflowContinueOnErrorMatcher.MayContinueOnError(ExtractNamedStep(a11yJob, stepName)).ShouldBeFalse();
        }
    }

    [Fact]
    public void PlaywrightBrowserlessScripts_UseCrossPlatformEnvironmentAssignment() {
        string root = RepositoryRoot();
        using JsonDocument package = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests/e2e/package.json")));
        using JsonDocument packageLock = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests/e2e/package-lock.json")));
        string playwrightConfig = Regex.Replace(
            File.ReadAllText(Path.Combine(root, "tests/e2e/playwright.config.ts")),
            @"/\*.*?\*/",
            string.Empty,
            RegexOptions.Singleline | RegexOptions.CultureInvariant);
        string settingsPersistenceSpec = Regex.Replace(
            File.ReadAllText(Path.Combine(root, "tests/e2e/specs/settings-persistence.spec.ts")),
            @"/\*.*?\*/",
            string.Empty,
            RegexOptions.Singleline | RegexOptions.CultureInvariant);
        JsonElement scripts = package.RootElement.GetProperty("scripts");
        string[] expectedBrowserlessScriptNames = [
            "test:fc-level3",
            "test:fc-level4",
            "test:fc-a11y-diagnostics",
            "test:fc-diagnostics",
            "test:fc-nip",
            "test:epic-9",
            "test:settings-persistence-storage-key",
            "test:story-10-2",
            "test:story-10-3",
            "test:story-10-4",
        ];
        string[] actualBrowserlessScriptNames = scripts.EnumerateObject()
            .Where(property => property.Value.GetString()?.Contains("PLAYWRIGHT_SKIP_WEBSERVER=1", StringComparison.Ordinal) is true)
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        actualBrowserlessScriptNames.ShouldBe(expectedBrowserlessScriptNames.Order(StringComparer.Ordinal));
        foreach (string scriptName in expectedBrowserlessScriptNames) {
            scripts.GetProperty(scriptName).GetString().ShouldStartWith(
                "cross-env PLAYWRIGHT_SKIP_WEBSERVER=1 ");
        }
        scripts.GetProperty("test:fc-nip").GetString().ShouldNotBeNull().ShouldContain("FC_E2E_REPORT_SCOPE=fc-nip ");
        scripts.GetProperty("test:settings-persistence-storage-key").GetString().ShouldBe(
            "cross-env PLAYWRIGHT_SKIP_WEBSERVER=1 FC_E2E_REPORT_SCOPE=settings-storage-key playwright test specs/settings-persistence.spec.ts "
            + "--project=chromium --grep \"^chromium settings-persistence[.]spec[.]ts storage key helper matches "
            + "[.]NET invariant casing for Unicode email identities$\"");
        Regex.Count(
                playwrightConfig,
                @"^[ \t]*webServer:[ \t]*process\.env\.PLAYWRIGHT_SKIP_WEBSERVER[ \t]*\r?\n"
                + @"[ \t]*\?[ \t]*undefined[ \t]*\r?\n[ \t]*:[ \t]*\{[ \t]*\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "PLAYWRIGHT_SKIP_WEBSERVER must disable the configured web server");
        Regex.Count(
                settingsPersistenceSpec,
                @"^test\('storage key helper matches \.NET invariant casing for Unicode email identities', \(\) => \{\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "the focused target must be one active top-level test declaration");
        Regex.Count(
                settingsPersistenceSpec,
                @"^test(?:\.(?:skip|fixme|only))?\('storage key helper matches \.NET invariant casing for Unicode email identities', \(\) => \{\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "duplicate or non-running focused target declarations are forbidden");

        // Follow-up review (2026-09-02): pinning the declaration line proves neither that the
        // selected test still runs nor that it still asserts the frozen vector. Playwright exits 0
        // when its only selected test is skipped, so a body-level `test.skip()` would leave the
        // blocking guard green while guarding nothing; and a retuned expectation would let the
        // TypeScript mirror drift from the .NET authority that StorageKeysTests pins to the
        // identical literal. Pin both mirrors to one string so neither can move alone.
        const string unicodeStorageKeyGoldenVector = "tenant:%C4%B0%CF%83%40example.com:theme";
        const string unicodeStorageKeyGoldenInput = @"\u0130\u03A3@Example.COM";
        settingsPersistenceSpec.ShouldNotContain("test.skip(");
        settingsPersistenceSpec.ShouldNotContain("test.fixme(");
        settingsPersistenceSpec.ShouldNotContain("test.only(");
        Regex.Count(
                settingsPersistenceSpec,
                @"^[ \t]*expect\(key\)\.toBe\('"
                + Regex.Escape(unicodeStorageKeyGoldenVector)
                + @"'\);[ \t]*\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "the frozen Unicode golden vector must remain the executed assertion");

        // Second follow-up review (2026-09-02): the file-wide counts above prove the golden vector
        // and its declaration each occur once somewhere in the spec — not that they occur in the
        // *same* test. Moving the assertion into a differently titled sibling keeps both counts at
        // 1 while the `--grep`-selected test asserts nothing, and Playwright reports an
        // assertion-free body as passed. Bind the executed assertion, its input identity, and the
        // remaining body-level skip route (`test.info().skip()`, reachable because the pinned
        // signature takes no `testInfo` argument) to the selected test's own block.
        Match targetDeclaration = Regex.Match(
            settingsPersistenceSpec,
            @"^test\('storage key helper matches \.NET invariant casing for Unicode email identities', \(\) => \{\r?$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        targetDeclaration.Success.ShouldBeTrue();
        Match targetTerminator = Regex.Match(
            settingsPersistenceSpec[targetDeclaration.Index..],
            @"^\}\);[ \t]*\r?$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        targetTerminator.Success.ShouldBeTrue(
            "the focused regression must close at a top-level block boundary");
        string targetTestBlock = settingsPersistenceSpec[
            targetDeclaration.Index..(targetDeclaration.Index + targetTerminator.Index + targetTerminator.Length)];
        targetTestBlock.ShouldNotContain(
            "test.info(",
            customMessage: "the selected regression must not be able to skip itself at runtime");
        targetTestBlock.ShouldContain(
            unicodeStorageKeyGoldenInput,
            Case.Sensitive,
            "the selected regression must keep the frozen Unicode input identity");
        Regex.Count(
                targetTestBlock,
                @"^[ \t]*expect\(key\)\.toBe\('"
                + Regex.Escape(unicodeStorageKeyGoldenVector)
                + @"'\);[ \t]*\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "the golden-vector assertion must live inside the selected regression");

        // Second follow-up review (2026-09-02): a whole-file `ShouldContain` over StorageKeysTests
        // is satisfied by the literal surviving in a comment, an unused constant, or a
        // `[Fact(Skip = ...)]`, so the ".NET half" of the mirror pin could stop executing while
        // this fact stayed green. Bind the same input and vector to the body of a non-skipped
        // `[Fact]` instead, mirroring the liveness proof the TypeScript half already carries.
        string storageKeysSource = File.ReadAllText(
            Path.Combine(root, "tests/Hexalith.FrontComposer.Shell.Tests/State/StorageKeysTests.cs"));
        Match dotnetGoldenFact = Regex.Match(
            storageKeysSource,
            @"^    \[Fact\][ \t]*\r?\n"
            + @"    public void BuildKey_UnicodeEmailIdentity_MatchesInvariantRuntimeGoldenVector\(\) \{\r?$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        dotnetGoldenFact.Success.ShouldBeTrue(
            "the .NET runtime authority must stay an unconditional, non-skipped [Fact]");
        Match dotnetGoldenFactTerminator = Regex.Match(
            storageKeysSource[dotnetGoldenFact.Index..],
            @"^    \}[ \t]*\r?$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        dotnetGoldenFactTerminator.Success.ShouldBeTrue(
            "the .NET runtime authority must close at a member boundary");
        string dotnetGoldenFactBlock = storageKeysSource[
            dotnetGoldenFact.Index..(dotnetGoldenFact.Index + dotnetGoldenFactTerminator.Index + dotnetGoldenFactTerminator.Length)];
        dotnetGoldenFactBlock.ShouldContain(
            unicodeStorageKeyGoldenInput,
            Case.Sensitive,
            "the .NET runtime authority must pin the same Unicode input identity");
        Regex.Count(
                dotnetGoldenFactBlock,
                @"^[ \t]*key\.ShouldBe\("""
                + Regex.Escape(unicodeStorageKeyGoldenVector)
                + @"""\);[ \t]*\r?$",
                RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .ShouldBe(1, "the .NET runtime authority must pin the same golden vector");
        package.RootElement.GetProperty("devDependencies").GetProperty("cross-env").GetString()
            .ShouldBe("^10.1.0");
        packageLock.RootElement.GetProperty("packages").GetProperty(string.Empty)
            .GetProperty("devDependencies").GetProperty("cross-env").GetString()
            .ShouldBe("^10.1.0");
        packageLock.RootElement.GetProperty("packages").TryGetProperty("node_modules/cross-env", out _)
            .ShouldBeTrue("the regenerated lockfile must pin the cross-platform helper.");
    }

    [Fact]
    public void MicrosoftTestingPlatformEntrypoints_UseNativeFiltersReportsAndCoverage() {
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string quarantineNightly = File.ReadAllText(Path.Combine(
            root,
            ".github/workflows/quarantine-governance-nightly.yml"));
        string lifecycle = File.ReadAllText(Path.Combine(root, "eng/run-lifecycle-property-suite.ps1"));
        string prepublish = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));

        quality.ShouldContain("--filter-trait");
        quality.ShouldContain("--filter-not-trait");
        quality.ShouldContain("--report-xunit-trx");
        quality.ShouldContain("--coverage --coverage-output-format cobertura");
        quality.ShouldNotContain("--collect:\"XPlat Code Coverage\"");
        quality.ShouldNotContain("--logger \"trx;");

        quarantineNightly.ShouldContain("--filter-trait \"Category=Quarantined\"");
        quarantineNightly.ShouldContain("--ignore-exit-code 8");
        quarantineNightly.ShouldContain("--results-directory ./TestResults/quarantine --report-xunit-trx");
        quarantineNightly.ShouldNotContain("--report-xunit-trx-filename");
        quarantineNightly.ShouldNotContain("--logger \"trx;");

        lifecycle.ShouldContain("--filter-trait");
        lifecycle.ShouldContain("--filter-not-trait");
        lifecycle.ShouldContain("--report-xunit-trx-filename lifecycle-property.trx");
        lifecycle.ShouldNotContain("--logger \"trx;");

        prepublish.ShouldContain("\"--filter-not-trait\"");
        prepublish.ShouldContain("\"--report-xunit-trx\"");
        prepublish.ShouldNotContain("\"--logger\"");

        string governanceEvidence = ExtractNamedStep(quality, "Gate 2b: Verify Governance MTP evidence");
        governanceEvidence.ShouldContain("ci_governance.py validate-mtp-evidence");
        governanceEvidence.ShouldContain("--results-dir ./TestResults/governance");
        governanceEvidence.ShouldContain("--minimum-trx-files 1");
        governanceEvidence.ShouldContain("--require-tests");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(governanceEvidence).ShouldBeFalse();

        string analyzerBuildEvidence = ExtractNamedStep(
            quality,
            "Gate 2b: Verify analyzer governance build MTP evidence");
        analyzerBuildEvidence.ShouldContain("ci_governance.py validate-mtp-evidence");
        analyzerBuildEvidence.ShouldContain("--results-dir ./TestResults/governance-build");
        analyzerBuildEvidence.ShouldContain("--expected-trx-files 1");
        analyzerBuildEvidence.ShouldContain("--require-tests");
        analyzerBuildEvidence.ShouldContain(
            "--expected-test Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_ActivatedReleaseBuild_MatchesForcedRecommendedCandidate");
        analyzerBuildEvidence.ShouldContain(
            "--expected-test Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_Story1122RecordedProjects_RemainRecommendedClean");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(analyzerBuildEvidence).ShouldBeFalse();

        string defaultEvidence = ExtractNamedStep(quality, "Gate 3a: Verify default MTP evidence");
        defaultEvidence.ShouldContain("--results-dir ./TestResults/default");
        defaultEvidence.ShouldContain("--expected-trx-files 7");
        defaultEvidence.ShouldContain("--require-tests");
        defaultEvidence.ShouldContain("--require-distinct-modules");
        defaultEvidence.ShouldContain("--coverage-dir ./TestResults/default");
        defaultEvidence.ShouldContain("--expected-coverage-files 7");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(defaultEvidence).ShouldBeFalse();

        string trxUpload = ExtractNamedStep(quality, "Upload test results");
        trxUpload.ShouldContain("if: always()");
        trxUpload.ShouldContain("TestResults/**/*.trx");
        trxUpload.ShouldContain("retention-days: 14");

        string coverageSummary = ExtractNamedStep(quality, "Coverage Summary");
        coverageSummary.ShouldContain("raise SystemExit('No coverage files found.')");
        coverageSummary.ShouldContain("report contains no measured lines");
        coverageSummary.ShouldContain("Could not parse coverage report");
        coverageSummary.ShouldContain("f'Report {report_number}'");
        coverageSummary.ShouldNotContain("Project_{project_guid}");
    }

    [Fact]
    public void QualityWorkflow_PinsCliSmokeAndDocsGates() {
        // REL-2 code-review P3 (2026-07-13): Gate 2a (CLI tool package smoke) and Gate 2d (DocFX docs
        // validation) relocated from ci.yml into quality.yml. Pin both so neither is silently dropped
        // (AC8 / PRD NFR-11).
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));

        quality.ShouldContain("Gate 2a: CLI Tool Package Smoke");

        string docsGate = ExtractNamedStep(quality, "Gate 2d: Docs Validation");
        docsGate.ShouldContain("./eng/validate-docs.ps1");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(docsGate).ShouldBeFalse();
        docsGate.ShouldNotContain("-SkipDocFx");
        docsGate.ShouldNotContain("if:");

        string tools = ExtractNamedStep(quality, "Restore local .NET tools");
        tools.ShouldContain("run: dotnet tool restore");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(tools).ShouldBeFalse();
        tools.ShouldNotContain("if:");
        quality.IndexOf("- name: Restore local .NET tools", StringComparison.Ordinal)
            .ShouldBeLessThan(quality.IndexOf("- name: 'Gate 2b: Infrastructure governance and telemetry contracts'", StringComparison.Ordinal));
    }

    [Fact]
    public void QualityWorkflow_PinsBlockingDotnetToolsManifestSecurityAudit() {
        // DW-1584: GitHub's dependency graph does not review `.config/dotnet-tools.json`, so
        // quality.yml must keep a blocking Gate 2b step that runs both the validator unit suite
        // and the live NuGet VulnerabilityInfo audit (including bundled tool dependencies).
        string root = RepositoryRoot();
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")));
        string buildJob = ExtractJobBlock(quality, "build-and-test");
        buildJob.ShouldNotBeNullOrEmpty();

        const string stepName = "Gate 2b: Local .NET tool manifest security audit";
        Regex.Count(quality, Regex.Escape(stepName), RegexOptions.CultureInvariant)
            .ShouldBe(1, "the local .NET tool manifest security audit step must exist exactly once.");

        string auditStep = ExtractNamedStep(buildJob, stepName);
        WorkflowContinueOnErrorMatcher.MayContinueOnError(auditStep).ShouldBeFalse();
        auditStep.ShouldNotContain("if:");
        auditStep.ShouldNotContain("|| true");
        auditStep.ShouldNotContain("set +e");
        auditStep.ShouldContain("set -euo pipefail");
        auditStep.ShouldContain("python3 -m unittest tests/eng/test_check_dotnet_tools_security.py");
        auditStep.ShouldContain("python3 eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit");
        auditStep.ShouldNotContain("--manifest-only");
        auditStep.ShouldNotContain("--no-bundled-deps");

        buildJob.IndexOf("- name: Restore local .NET tools", StringComparison.Ordinal)
            .ShouldBeLessThan(buildJob.IndexOf(stepName, StringComparison.Ordinal));

        ProcessResult offlineCheck = RunPython(root, [
            "eng/check_dotnet_tools_security.py",
            "--manifest", ".config/dotnet-tools.json",
            "--manifest-only",
        ]);
        offlineCheck.ExitCode.ShouldBe(0, offlineCheck.Error);
        offlineCheck.Output.ShouldContain("PASSED");
    }

    [Fact]
    public void CiWorkflow_DelegatesToReusableDomainCiWithConsumerValidation() {
        // REL-2 code-review P3 (2026-07-13): AC2/AC6 — the primary CI job must delegate to the shared
        // reusable domain-ci.yml with FrontComposer's trait-clean unit-test-projects and
        // run-consumer-validation: true (the ONLY trigger for the FR24 scripts/ pack+validate+consumer
        // trio). Pin the delegation so a silent removal of the flag or a dropped project fails a test.
        string root = RepositoryRoot();
        string ci = File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml"));

        Match domainCiPin = Regex.Match(
            ci,
            @"uses: Hexalith/Hexalith\.Builds/\.github/workflows/domain-ci\.yml@(?<sha>[0-9a-f]{40})\b");
        domainCiPin.Success.ShouldBeTrue(
            "ci.yml must pin domain-ci.yml to an exact 40-hex lowercase Builds commit SHA (never @main).");
        ci.ShouldNotContain("domain-ci.yml@main");
        ci.ShouldContain("solution: Hexalith.FrontComposer.slnx");
        ci.ShouldNotContain("additional-sdk-version: '10.0.x'");
        ci.ShouldContain("test-platform: microsoft-testing-platform");
        ci.ShouldContain("run-consumer-validation: true");
        ci.ShouldContain("unit-test-projects:");
        ci.ShouldContain("tests/Hexalith.FrontComposer.Cli.Tests");
        ci.ShouldContain("tests/Hexalith.FrontComposer.Testing.Tests");

        using JsonDocument globalJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "global.json")));
        globalJson.RootElement.GetProperty("test").GetProperty("runner").GetString()
            .ShouldBe("Microsoft.Testing.Platform");
        string testProps = File.ReadAllText(Path.Combine(root, "tests/Directory.Build.props"));
        testProps.ShouldContain("Microsoft.Testing.Extensions.CodeCoverage");
    }

    [Fact]
    public void VerifySponsorship_OwnerApproval_IsAppliedThroughSharedTestConfiguration() {
        string root = RepositoryRoot();
        string testPropsPath = Path.Combine(root, "tests", "Directory.Build.props");
        XDocument testProps = XDocument.Load(testPropsPath);

        XElement sponsorship = testProps
            .Descendants("PropertyGroup")
            .Single(group => group.Element("Verify_GitHubSponsorAccount") is not null);

        sponsorship.Element("Verify_GitHubSponsorAccount")!.Value.ShouldBe("jpiquot");
        sponsorship.Element("Verify_SponsorshipStart")!.Value.ShouldBe("2026-09-17");
        sponsorship.Element("Verify_SponsorshipPrivateUntil")!.Value.ShouldBe("2027-09");
        string approvedUntil = sponsorship.Element("FrontComposerVerifySponsorshipApprovedUntil")!.Value;
        approvedUntil.ShouldBe("2031-09-17");
        DateOnly.ParseExact(approvedUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            .ShouldBeGreaterThanOrEqualTo(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "the owner-approved sponsorship assertion must not remain active after its recorded term.");

        string[] alternateSponsorModes = [
            "Verify_OpenCollectiveSponsorAccount",
            "Verify_PolarSponsorAccount",
            "Verify_SponsorshipExemption",
            "Verify_SponsorshipExemptionUntil",
            "Verify_SponsorshipLicenseIgnored",
            "Verify_SponsorshipLicensedUntil",
        ];
        foreach (string propertyName in alternateSponsorModes) {
            testProps.Descendants(propertyName).ShouldBeEmpty(
                $"the owner-approved GitHub sponsorship assertion does not authorize {propertyName}.");
        }

        string[] approvedSponsorProperties = [
            "Verify_GitHubSponsorAccount",
            "Verify_SponsorshipStart",
            "Verify_SponsorshipPrivateUntil",
            .. alternateSponsorModes,
        ];
        HashSet<string> approvedSponsorPropertyNames = new(approvedSponsorProperties, StringComparer.Ordinal);
        string[] projectOverrides = [.. EnumerateRepositoryOwnedBuildInputs(root)
            .Where(file => !string.Equals(file, testPropsPath, StringComparison.Ordinal))
            .Where(file => XDocument.Load(file)
                .Descendants()
                .Any(element => approvedSponsorPropertyNames.Contains(element.Name.LocalName)))
            .Select(file => Path.GetRelativePath(root, file))];
        projectOverrides.ShouldBeEmpty(
            "repository-owned projects and build inputs must inherit the owner-approved shared SponsorCheck assertion without local overrides.");
    }

    [Fact]
    public void DependencyGovernance_UsesExactRevisionsAndPolicyOwnedStaticModuleCommands() {
        string root = RepositoryRoot();
        string ci = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml")));
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")));
        string architecture = File.ReadAllText(Path.Combine(
            root,
            "_bmad-output",
            "initiative-frontcomposer",
            "architecture-gov-1-2026-07-19",
            "architecture-gov-1-2026-07-19.md"));

        ci.ShouldContain("dependency-governance:");
        ci.ShouldContain("needs: ci");
        ci.ShouldContain("PULL_REQUEST_BASE: ${{ github.event.pull_request.base.sha }}");
        ci.ShouldContain("PUSH_BEFORE: ${{ github.event.before }}");
        ci.ShouldContain("CANDIDATE: ${{ github.sha }}");
        ci.ShouldContain("eng/dependency_graph.py acquire");
        ci.ShouldContain("--destination \"$object_root\"");
        ci.ShouldContain("eng/dependency_graph.py --root \"$object_root\" diff");
        ci.ShouldContain("payload.get(\"error\")");
        ci.ShouldContain("eng/dependency_graph.py --root \"${{ steps.dependency-diff.outputs.object-root }}\" run-affected");
        ci.ShouldContain("dependency-graph-evidence-${{ github.run_id }}-${{ github.run_attempt }}");
        ci.ShouldContain("dependency_handoff.py --root \"$OBJECT_ROOT\" draft-evaluator");
        ci.ShouldContain("dependency_handoff.py --root \"$OBJECT_ROOT\" create-ci");
        ci.ShouldContain("dependency-release-handoff-${{ github.run_id }}-${{ github.run_attempt }}");
        ci.ShouldNotContain("submodule update --init --recursive");
        ci.ShouldNotContain("eval ");
        string dependencyDotnetStep = ExtractNamedStep(ci, "Initialize .NET");
        dependencyDotnetStep.ShouldContain(
            "actions/setup-dotnet@a98b56852c35b8e3190ac28c8c2271da59106c68");
        dependencyDotnetStep.ShouldContain("global-json-file: global.json");
        ci.IndexOf(dependencyDotnetStep, StringComparison.Ordinal).ShouldBeLessThan(
            ci.IndexOf("      - name: Build policy-authorized affected modules", StringComparison.Ordinal));

        string helperStep = ExtractNamedStep(quality, "Gate 2b: Dependency graph semantic policy tests");
        helperStep.ShouldContain("tests/eng/test_dependency_graph.py");
        helperStep.ShouldContain("tests/eng/test_workflow_source_closure.py");
        helperStep.ShouldContain("tests/eng/test_dependency_handoff.py");
        quality.ShouldContain("fetch-depth: 0");

        using JsonDocument policyDocument = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(root, "eng/dependency-graph-policy.json")));
        JsonElement policy = policyDocument.RootElement;
        policy.GetProperty("schema").GetString().ShouldBe("hexalith.dependency-graph-policy.v1");
        JsonElement registry = policy.GetProperty("module_build_registry");
        registry.EnumerateObject().Select(module => module.Name).Order(StringComparer.Ordinal).ShouldBe(
            policy.GetProperty("trusted_identities").EnumerateArray()
                .Select(module => module.GetProperty("identity").GetString()).Order(StringComparer.Ordinal));
        foreach (JsonProperty module in registry.EnumerateObject()) {
            JsonElement row = module.Value;
            string disposition = row.GetProperty("disposition").GetString().ShouldNotBeNull();
            if (disposition == "evidence-only") {
                row.GetProperty("restore_argv").ValueKind.ShouldBe(JsonValueKind.Null);
                row.GetProperty("build_argv").ValueKind.ShouldBe(JsonValueKind.Null);
            }
            else {
                row.GetProperty("restore_argv")[0].GetString().ShouldBe("dotnet");
                row.GetProperty("restore_argv")[1].GetString().ShouldBe("restore");
                row.GetProperty("build_argv")[0].GetString().ShouldBe("dotnet");
                row.GetProperty("build_argv")[1].GetString().ShouldBe("build");
                row.GetProperty("build_argv").EnumerateArray().Select(item => item.GetString()).ShouldContain("--no-restore");
            }
        }

        architecture.ShouldContain("eng/dependency-graph-policy.json");
        architecture.ShouldNotContain("\"restore_argv\"");
        architecture.ShouldNotContain("\"build_argv\"");
    }

    /// <summary>
    /// Verifies that the canonical Git-blob SHA-256 of each live governed caller workflow
    /// (<c>ci.yml</c>, <c>release.yml</c>, and <c>release-evidence.yml</c>) matches exactly one
    /// authorized <c>evaluator_authorizations</c> caller row in <c>eng/dependency-graph-policy.json</c>
    /// along with its pinned reusable / Builds execution coordinates, and fails closed on tampered
    /// or mis-staged blobs (DW-1809).
    /// </summary>
    [Fact]
    public void EvaluatorAuthorizations_LiveWorkflowBlobs_MatchAuthorizedCallerRows()
    {
        const string rootRepository = "github.com/hexalith/hexalith.frontcomposer";
        const string buildsRepository = "github.com/hexalith/hexalith.builds";

        string root = RepositoryRoot();
        using JsonDocument policyDocument = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(root, "eng/dependency-graph-policy.json")));
        JsonElement authorizations = policyDocument.RootElement.GetProperty("evaluator_authorizations");

        // 1. CI stage: .github/workflows/ci.yml -> Hexalith.Builds domain-ci.yml@<sha>
        byte[] ciRawBytes = File.ReadAllBytes(Path.Combine(root, ".github/workflows/ci.yml"));
        string ciBlobSha = CanonicalGitBlobSha256(ciRawBytes);
        JsonElement ciRow = FindMatchingEvaluatorAuthorizations(
                authorizations,
                "ci",
                rootRepository,
                ".github/workflows/ci.yml",
                ciBlobSha)
            .ShouldHaveSingleItem(
                $"live .github/workflows/ci.yml canonical blob SHA-256 ({ciBlobSha}) must match exactly one evaluator_authorizations.ci caller row.");
        ciRow.GetProperty("stage").GetString().ShouldBe("ci");

        string ciText = Encoding.UTF8.GetString(ciRawBytes);
        Match ciReusablePin = Regex.Match(
            ciText,
            @"uses:\s*Hexalith/Hexalith\.Builds/\.github/workflows/domain-ci\.yml@(?<sha>[0-9a-f]{40})\b",
            RegexOptions.CultureInvariant);
        ciReusablePin.Success.ShouldBeTrue("ci.yml must pin Hexalith.Builds domain-ci.yml to a 40-hex commit.");
        JsonElement ciReusable = ciRow.GetProperty("reusable");
        ciReusable.GetProperty("repository").GetString().ShouldBe(buildsRepository);
        ciReusable.GetProperty("workflow_path").GetString().ShouldBe(".github/workflows/domain-ci.yml");
        ciReusable.GetProperty("commit").GetString().ShouldBe(ciReusablePin.Groups["sha"].Value);

        // 2. Release stage: .github/workflows/release.yml -> local release-publish.yml + BUILDS_EXECUTION_SHA
        byte[] releaseRawBytes = File.ReadAllBytes(Path.Combine(root, ".github/workflows/release.yml"));
        string releaseBlobSha = CanonicalGitBlobSha256(releaseRawBytes);
        JsonElement releaseRow = FindMatchingEvaluatorAuthorizations(
                authorizations,
                "release",
                rootRepository,
                ".github/workflows/release.yml",
                releaseBlobSha)
            .ShouldHaveSingleItem(
                $"live .github/workflows/release.yml canonical blob SHA-256 ({releaseBlobSha}) must match exactly one evaluator_authorizations.release caller row.");
        releaseRow.GetProperty("stage").GetString().ShouldBe("release");

        string releasePublishBlobSha = CanonicalGitBlobSha256(
            File.ReadAllBytes(Path.Combine(root, ".github/workflows/release-publish.yml")));
        JsonElement releaseReusable = releaseRow.GetProperty("reusable");
        releaseReusable.GetProperty("repository").GetString().ShouldBe(rootRepository);
        releaseReusable.GetProperty("workflow_path").GetString().ShouldBe(".github/workflows/release-publish.yml");
        releaseReusable.GetProperty("blob_sha256").GetString().ShouldBe(releasePublishBlobSha);

        string releaseText = Encoding.UTF8.GetString(releaseRawBytes);
        string releaseBuildsSha = Regex.Matches(
                releaseText,
                @"(?m)^  BUILDS_EXECUTION_SHA:\s*(?<sha>[0-9a-f]{40})\s*$",
                RegexOptions.CultureInvariant)
            .Cast<Match>()
            .Select(static match => match.Groups["sha"].Value)
            .Distinct(StringComparer.Ordinal)
            .ShouldHaveSingleItem("release.yml must declare a single 40-hex BUILDS_EXECUTION_SHA.");
        releaseRow.GetProperty("actions").EnumerateArray().Any(action =>
                string.Equals(action.GetProperty("repository").GetString(), buildsRepository, StringComparison.Ordinal)
                && string.Equals(action.GetProperty("path").GetString(), "Github/prepare-domain-release/action.yml", StringComparison.Ordinal)
                && string.Equals(action.GetProperty("commit").GetString(), releaseBuildsSha, StringComparison.Ordinal))
            .ShouldBeTrue(
                $"evaluator_authorizations.release row for live release.yml must authorize Github/prepare-domain-release/action.yml at BUILDS_EXECUTION_SHA ({releaseBuildsSha}).");

        // 3. Post-release stage: .github/workflows/release-evidence.yml -> Hexalith.Builds domain-release.yml@<sha>
        byte[] evidenceRawBytes = File.ReadAllBytes(Path.Combine(root, ".github/workflows/release-evidence.yml"));
        string evidenceBlobSha = CanonicalGitBlobSha256(evidenceRawBytes);
        JsonElement evidenceRow = FindMatchingEvaluatorAuthorizations(
                authorizations,
                "post_release",
                rootRepository,
                ".github/workflows/release-evidence.yml",
                evidenceBlobSha)
            .ShouldHaveSingleItem(
                $"live .github/workflows/release-evidence.yml canonical blob SHA-256 ({evidenceBlobSha}) must match exactly one evaluator_authorizations.post_release caller row.");
        evidenceRow.GetProperty("stage").GetString().ShouldBe("post_release");

        string evidenceText = Encoding.UTF8.GetString(evidenceRawBytes);
        string evidenceBuildsSha = Regex.Matches(
                evidenceText,
                @"(?ms)repository:\s*Hexalith/Hexalith\.Builds\r?\n\s+ref:\s*(?<sha>[0-9a-f]{40})\r?\n\s+path:\s*\.hexalith/builds-execution\b",
                RegexOptions.CultureInvariant)
            .Cast<Match>()
            .Select(static match => match.Groups["sha"].Value)
            .Distinct(StringComparer.Ordinal)
            .ShouldHaveSingleItem("release-evidence.yml must pin a single 40-hex Builds checkout ref.");
        JsonElement evidenceReusable = evidenceRow.GetProperty("reusable");
        evidenceReusable.GetProperty("repository").GetString().ShouldBe(buildsRepository);
        evidenceReusable.GetProperty("workflow_path").GetString().ShouldBe(".github/workflows/domain-release.yml");
        evidenceReusable.GetProperty("commit").GetString().ShouldBe(evidenceBuildsSha);

        // Line-ending invariance: LF and CRLF checkouts of identical workflow text must hash identically.
        byte[] ciLfBytes = NormalizeCrlfToLf(ciRawBytes);
        byte[] ciCrlfBytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ciLfBytes).Replace("\n", "\r\n", StringComparison.Ordinal));
        CanonicalGitBlobSha256(ciLfBytes).ShouldBe(ciBlobSha);
        CanonicalGitBlobSha256(ciCrlfBytes).ShouldBe(ciBlobSha);

        // Negative controls: tampered workflow bytes, mistyped blob digests, or wrong stage/path must match zero rows.
        byte[] tamperedCiBytes = [.. ciLfBytes, .. Encoding.UTF8.GetBytes("\n# unauthorized-tamper\n")];
        string tamperedCiSha = CanonicalGitBlobSha256(tamperedCiBytes);
        tamperedCiSha.ShouldNotBe(ciBlobSha);
        FindMatchingEvaluatorAuthorizations(authorizations, "ci", rootRepository, ".github/workflows/ci.yml", tamperedCiSha)
            .ShouldBeEmpty("a tampered ci.yml blob must not match any authorized evaluator_authorizations.ci row.");
        FindMatchingEvaluatorAuthorizations(authorizations, "release", rootRepository, ".github/workflows/ci.yml", ciBlobSha)
            .ShouldBeEmpty("a valid ci.yml blob must not match under the release stage.");
        FindMatchingEvaluatorAuthorizations(authorizations, "ci", rootRepository, ".github/workflows/release.yml", ciBlobSha)
            .ShouldBeEmpty("a valid ci.yml blob must not match under a mismatched caller workflow_path.");
        FindMatchingEvaluatorAuthorizations(authorizations, "post_release", rootRepository, ".github/workflows/release-evidence.yml", new string('0', 64))
            .ShouldBeEmpty("a mistyped caller SHA-256 must not match any evaluator_authorizations row.");
    }

    [Fact]
    public void DependencyGovernance_CollectAndEnforceStepsPrintGraphErrorOnFailure() {
        string root = RepositoryRoot();
        string ci = File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml"));
        string collect = ExtractNamedStep(ci, "Collect exact graph diff and affected-module proof");
        string enforce = ExtractNamedStep(ci, "Enforce dependency-governance result");

        collect.ShouldContain("payload.get(\"error\")");
        collect.ShouldContain("::error::{error}");
        enforce.ShouldContain("payload.get(\"error\")");
        enforce.ShouldContain("::error::{error}");
        enforce.ShouldContain("exit 1");

        const string errorText = "EventStore System.CommandLine expected 2.0.10 found 2.0.11";
        string workDir = Path.Combine(Path.GetTempPath(), $"fc-gov-graph-error-{Guid.NewGuid():N}");
        string artifactDir = Path.Combine(workDir, "artifacts", "dependency-governance");
        Directory.CreateDirectory(artifactDir);
        try {
            File.WriteAllText(
                Path.Combine(artifactDir, "dependency-graph-diff.json"),
                """{"ok":false,"error":"EventStore System.CommandLine expected 2.0.10 found 2.0.11"}""");
            File.WriteAllText(Path.Combine(workDir, "collect-printer.py"), ExtractPythonHeredoc(collect));
            File.WriteAllText(
                Path.Combine(workDir, "enforce.sh"),
                ExtractRunScript(ci, "Enforce dependency-governance result"));

            Dictionary<string, string> collectEnvironment = new() {
                ["WORK_DIR"] = workDir,
            };
            ProcessResult collectResult = RunProcess(root, "bash", [
                "-c",
                "cd \"$WORK_DIR\" && python3 collect-printer.py",
            ], collectEnvironment);
            collectResult.ExitCode.ShouldBe(0, $"stdout={collectResult.Output} stderr={collectResult.Error}");
            collectResult.Output.ShouldContain("::error::");
            collectResult.Output.ShouldContain(errorText);

            Dictionary<string, string> enforceEnvironment = new() {
                ["WORK_DIR"] = workDir,
                ["DIFF_EXIT_CODE"] = "1",
            };
            ProcessResult enforceResult = RunProcess(root, "bash", [
                "-c",
                "cd \"$WORK_DIR\" && bash enforce.sh",
            ], enforceEnvironment);
            enforceResult.ExitCode.ShouldBe(1, $"stdout={enforceResult.Output} stderr={enforceResult.Error}");
            enforceResult.Output.ShouldContain("::error::");
            enforceResult.Output.ShouldContain(errorText);
        }
        finally {
            if (Directory.Exists(workDir)) {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ValidateNugetPackagesScript_FailsClosedOnEmptyPackageDirectory() {
        // REL-2 code-review P4 (2026-07-13): the scripts/ consumer-validation trio is the sole
        // enforcement of the 8-package inventory + kernel-split invariant (AC6), but had no automated
        // test — a validator logic error (e.g. a wrong forbidden-fragment, or the license/count check)
        // would let a broken package set pass CI silently. Negative pin: a package directory that is
        // NOT the 8 expected packages MUST exit non-zero so the reusable domain-ci lane fails closed
        // rather than green-lighting an incomplete pack.
        string root = RepositoryRoot();
        string emptyDir = Path.Combine(Path.GetTempPath(), $"fc-empty-nupkgs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(emptyDir);
        try {
            ProcessResult result = RunPython(root, ["scripts/validate-nuget-packages.py", emptyDir]);
            result.ExitCode.ShouldNotBe(
                0,
                $"validate-nuget-packages.py must fail closed on a package set that is not the 8 expected packages. stdout={result.Output} stderr={result.Error}");
            (result.Output + result.Error).ShouldContain(
                "Expected 8 packages",
                customMessage: "the failure must name the package-count mismatch so operators can act.");
        }
        finally {
            if (Directory.Exists(emptyDir)) {
                Directory.Delete(emptyDir, recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies that every repository GitHub Actions workflow (<c>.yml</c> and <c>.yaml</c>)
    /// uses root-level submodules only and never enables recursive submodule checkout or updates.
    /// </summary>
    [Fact]
    public void Workflows_UseRootLevelSubmodulesOnly()
    {
        string root = RepositoryRoot();
        string workflowsDirectory = Path.Combine(root, ".github", "workflows");
        string[] workflows = EnumerateWorkflowFiles(workflowsDirectory);
        workflows.ShouldNotBeEmpty("the repository must contain GitHub Actions workflow files.");

        string[] violations = FindRecursiveSubmoduleWorkflowViolations(workflowsDirectory);
        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that workflow discovery includes both <c>.yml</c> and <c>.yaml</c> files
    /// case-insensitively at the top level while ignoring non-workflow and nested files.
    /// </summary>
    [Fact]
    public void EnumerateWorkflowFiles_MixedExtensionsAndNonWorkflowFiles_ReturnsYmlAndYamlCaseInsensitively()
    {
        DirectoryInfo tempDir = Directory.CreateTempSubdirectory("fc-workflows-discovery-");
        try
        {
            File.WriteAllText(Path.Combine(tempDir.FullName, "ci.yml"), "name: CI\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "release.yaml"), "name: Release\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "NIGHTLY.YML"), "name: Nightly\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "DEPLOY.YAML"), "name: Deploy\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "README.md"), "# Workflows\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "notes.txt"), "notes\n");
            File.WriteAllText(Path.Combine(tempDir.FullName, "backup.yml.bak"), "name: Backup\n");

            string nestedDir = Path.Combine(tempDir.FullName, "nested");
            Directory.CreateDirectory(nestedDir);
            File.WriteAllText(Path.Combine(nestedDir, "ignored.yaml"), "name: Nested\n");

            string[] discovered = [.. EnumerateWorkflowFiles(tempDir.FullName).Select(Path.GetFileName)!];
            discovered.ShouldBe(["DEPLOY.YAML", "NIGHTLY.YML", "ci.yml", "release.yaml"]);
        }
        finally
        {
            if (tempDir.Exists)
            {
                tempDir.Delete(recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies that recursive submodule settings or commands in <c>.yaml</c> and <c>.yml</c>
    /// workflows fail validation.
    /// </summary>
    /// <param name="fileName">The workflow filename to create in a temporary workflows directory.</param>
    /// <param name="workflowContent">The workflow YAML content containing a disallowed recursive submodule directive.</param>
    /// <param name="expectedViolationFragment">The expected diagnostic substring in the reported violation.</param>
    [Theory]
    [InlineData("recursive-action.yaml", "steps:\n  - uses: actions/checkout@v4\n    with:\n      submodules: recursive\n", "submodules: recursive")]
    [InlineData("recursive-update.yaml", "steps:\n  - run: git submodule update --init --recursive\n", "recursive submodule updates")]
    [InlineData("recursive-flag-true.yaml", "steps:\n  - run: git pull --recurse-submodules=true\n", "--recurse-submodules")]
    [InlineData("recursive-flag-uppercase.YAML", "steps:\n  - run: git fetch --recurse-submodules origin\n", "--recurse-submodules")]
    [InlineData("recursive-action.yml", "steps:\n  - uses: actions/checkout@v4\n    with:\n      submodules: recursive\n", "submodules: recursive")]
    public void FindRecursiveSubmoduleWorkflowViolations_WorkflowWithRecursiveSubmodules_ReportsViolation(
        string fileName,
        string workflowContent,
        string expectedViolationFragment)
    {
        DirectoryInfo tempDir = Directory.CreateTempSubdirectory("fc-workflows-violation-");
        try
        {
            File.WriteAllText(Path.Combine(tempDir.FullName, fileName), workflowContent);

            string[] violations = FindRecursiveSubmoduleWorkflowViolations(tempDir.FullName);

            violations.Length.ShouldBe(1);
            violations[0].ShouldContain(fileName);
            violations[0].ShouldContain(expectedViolationFragment);
        }
        finally
        {
            if (tempDir.Exists)
            {
                tempDir.Delete(recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies that safe root-level submodule commands, explicit disable flags, YAML comments,
    /// and non-workflow files in the workflows directory do not produce violations.
    /// </summary>
    [Fact]
    public void FindRecursiveSubmoduleWorkflowViolations_SafeYamlWorkflowAndNonWorkflowFiles_ReturnsEmpty()
    {
        DirectoryInfo tempDir = Directory.CreateTempSubdirectory("fc-workflows-safe-");
        try
        {
            File.WriteAllText(
                Path.Combine(tempDir.FullName, "safe.yaml"),
                """
                name: Safe
                jobs:
                  build:
                    runs-on: ubuntu-latest
                    steps:
                      # Never enable submodules: recursive or git submodule update --recursive or --recurse-submodules=true
                      - uses: actions/checkout@v4
                        with:
                          submodules: true
                      - run: git submodule update --init
                      - run: git fetch --recurse-submodules=no
                """);
            File.WriteAllText(
                Path.Combine(tempDir.FullName, "safe.yml"),
                "name: SafeYml\njobs:\n  build:\n    steps:\n      - uses: actions/checkout@v4\n        with:\n          submodules: false\n");
            File.WriteAllText(
                Path.Combine(tempDir.FullName, "README.md"),
                "Do not use submodules: recursive or git submodule update --recursive.\n");
            File.WriteAllText(
                Path.Combine(tempDir.FullName, "notes.txt"),
                "git pull --recurse-submodules=true\n");

            string[] violations = FindRecursiveSubmoduleWorkflowViolations(tempDir.FullName);

            violations.ShouldBeEmpty();
        }
        finally
        {
            if (tempDir.Exists)
            {
                tempDir.Delete(recursive: true);
            }
        }
    }

    /// <summary>
    /// Enumerates GitHub Actions workflow files (<c>.yml</c> and <c>.yaml</c>, case-insensitively)
    /// in the specified top-level workflows directory in deterministic ordinal order.
    /// </summary>
    /// <param name="workflowsDirectory">The directory containing workflow files.</param>
    /// <returns>The sorted workflow file paths.</returns>
    internal static string[] EnumerateWorkflowFiles(string workflowsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowsDirectory);

        return [.. Directory.EnumerateFiles(workflowsDirectory, "*", SearchOption.TopDirectoryOnly)
            .Where(static path =>
            {
                string extension = Path.GetExtension(path);
                return extension.Equals(".yml", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".yaml", StringComparison.OrdinalIgnoreCase);
            })
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Finds recursive submodule policy violations across all GitHub Actions workflow files
    /// (<c>.yml</c> and <c>.yaml</c>) in the specified workflows directory.
    /// </summary>
    /// <param name="workflowsDirectory">The directory containing workflow files.</param>
    /// <returns>Violation messages for any non-compliant workflow files, or an empty array when all workflows comply.</returns>
    internal static string[] FindRecursiveSubmoduleWorkflowViolations(string workflowsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowsDirectory);

        // Story 11.7 code review P-7 — match enabling forms of recursive submodule commands
        // and flag values with whitespace tolerance. Explicitly allow disable-forms
        // (e.g. `--recurse-submodules=no`) and YAML comments that mention the flag.
        Regex recursiveCommand = new(
            @"\bgit\s+submodule\s+update\b(?:(?!\r?\n)[^\r\n])*?\s--recursive\b",
            RegexOptions.CultureInvariant);
        Regex recurseFlagEnabling = new(
            @"--recurse-submodules(?:\s|=(?:true|yes|on-demand))",
            RegexOptions.CultureInvariant);
        Regex submodulesRecursive = new(
            @"\bsubmodules\s*:\s*recursive\b",
            RegexOptions.CultureInvariant);

        List<string> violations = [];
        foreach (string workflow in EnumerateWorkflowFiles(workflowsDirectory))
        {
            string name = Path.GetFileName(workflow);
            string text = StripYamlComments(File.ReadAllText(workflow));
            if (recursiveCommand.IsMatch(text))
            {
                violations.Add($"{name} must not enable recursive submodule updates.");
            }

            if (recurseFlagEnabling.IsMatch(text))
            {
                violations.Add($"{name} must not enable --recurse-submodules.");
            }

            if (submodulesRecursive.IsMatch(text))
            {
                violations.Add($"{name} must not use submodules: recursive.");
            }
        }

        return [.. violations];
    }

    [Fact]
    public void HexalithDependencyMode_DefaultsToProjectReferencesForDebugAndPackagesForRelease() {
        string root = RepositoryRoot();
        string directoryBuildProps = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
        string appHostProject = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Hexalith.FrontComposer.AppHost.csproj"));
        string appHostProgram = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Program.cs"));

        directoryBuildProps.ShouldContain("UseHexalithProjectReferences");
        directoryBuildProps.ShouldContain("$(Configuration)' == 'Debug'\">true</UseHexalithProjectReferences>");
        directoryBuildProps.ShouldContain("<Import Project=\"deps.local.props\" Condition=\"'$(UseHexalithProjectReferences)' == 'true'");
        directoryBuildProps.ShouldContain("<Import Project=\"deps.nuget.props\" Condition=\"'$(UseHexalithProjectReferences)' != 'true'");
        directoryBuildProps.ShouldContain("UseNuGetDeps", customMessage: "the legacy inverse switch remains supported for existing scripts");

        File.Exists(Path.Combine(root, "deps.local.props")).ShouldBeTrue();
        File.Exists(Path.Combine(root, "deps.nuget.props")).ShouldBeTrue();
        appHostProject.ShouldContain("ProjectReference Include=\"$(EventStorePath)/src/Hexalith.EventStore.Aspire/Hexalith.EventStore.Aspire.csproj\"");
        appHostProject.ShouldContain("Condition=\"'$(HexalithEventStoreFromSource)' == 'true'\"");
        appHostProject.ShouldContain("PackageReference Include=\"Hexalith.EventStore.Aspire\"");
        appHostProject.ShouldContain("Condition=\"'$(HexalithEventStoreFromSource)' != 'true'\"");
        appHostProgram.ShouldNotContain(
            "Hexalith.Commons.Aspire",
            customMessage: "Hexalith.Commons.Aspire is not published as a NuGet package, so AppHost Release builds must not depend on it.");
    }

    /// <summary>
    /// Pins the AppHost's evaluated Release dependency to the independently evaluated Builds catalog.
    /// </summary>
    [Fact]
    public void AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog() {
        const string packageId = "Hexalith.EventStore.Aspire";
        const string catalogSelectors = "Hexalith1BuildPackageProps,Hexalith2BuildPackageProps,Hexalith3BuildPackageProps";
        string root = RepositoryRoot();
        string appHostPath = Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Hexalith.FrontComposer.AppHost.csproj");
        StringComparison pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        // Observe the natural wrapper resolution. Forcing DirectoryPackagesPropsPath here would
        // hide a relocation away from the owning wrapper. The wrapper's catalog selectors can
        // legitimately use an umbrella override or fall back to a sibling catalog.
        using JsonDocument appHost = EvaluateItems(appHostPath, [
            "-getItem:PackageVersion,PackageReference",
            $"-getProperty:DirectoryPackagesPropsPath,ManagePackageVersionsCentrally,{catalogSelectors}",
        ]);
        JsonElement properties = appHost.RootElement.GetProperty("Properties");
        string resolvedWrapper = properties.GetProperty("DirectoryPackagesPropsPath").GetString().ShouldNotBeNull();
        resolvedWrapper.ShouldNotBeNullOrWhiteSpace("The SDK must resolve FrontComposer's central package wrapper.");
        string packageWrapper = Path.Combine(root, "Directory.Packages.props");
        string.Equals(Path.GetFullPath(resolvedWrapper, Path.GetDirectoryName(appHostPath)!), packageWrapper, pathComparison)
            .ShouldBeTrue($"The Release AppHost must resolve the owning package wrapper '{packageWrapper}', not '{resolvedWrapper}'.");
        string.Equals(properties.GetProperty("ManagePackageVersionsCentrally").GetString(), "true", StringComparison.OrdinalIgnoreCase)
            .ShouldBeTrue("The Release AppHost must enforce the selected central package version.");
        string catalogPath = catalogSelectors.Split(',')
            .Select(name => properties.GetProperty(name).GetString())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => Path.GetFullPath(path!, root))
            .FirstOrDefault(File.Exists).ShouldNotBeNull("The repository or umbrella must supply the pinned Hexalith.Builds catalog.");

        // Evaluate the pin from Builds alone. Do not let an inherited EventStore override
        // change both the expected version and the observed AppHost version.
        using JsonDocument catalog = EvaluateItems(catalogPath, ["-getItem:PackageVersion"],
            ["HexalithEventStoreVersion", "HexalithCatalogEventStoreVersion"]);
        JsonElement baseline = SelectPackage(catalog, "PackageVersion", packageId);
        string expected = baseline.GetProperty("Version").GetString().ShouldNotBeNull();
        expected.ShouldNotBeNullOrWhiteSpace();

        JsonElement effective = SelectPackage(appHost, "PackageVersion", packageId);
        effective.GetProperty("Version").GetString().ShouldBe(expected,
            "The Release AppHost must use the Hexalith.Builds pin, not a local version preset or item override.");
        string expectedOrigin = baseline.GetProperty("DefiningProjectFullPath").GetString().ShouldNotBeNull();
        string definingProject = effective.GetProperty("DefiningProjectFullPath").GetString().ShouldNotBeNull();
        string.Equals(Path.GetFullPath(definingProject), Path.GetFullPath(expectedOrigin), pathComparison)
            .ShouldBeTrue($"The central item must originate in the pinned Builds catalog, not '{definingProject}'.");

        JsonElement reference = SelectPackage(appHost, "PackageReference", packageId);
        foreach (string metadataName in new[] { "Version", "VersionOverride" }) {
            if (reference.TryGetProperty(metadataName, out JsonElement value)) {
                string.IsNullOrEmpty(value.GetString()).ShouldBeTrue($"The Release AppHost must not set {metadataName} on {packageId}.");
            }
        }

        JsonDocument EvaluateItems(string path, IReadOnlyList<string> evaluationArguments, IReadOnlyList<string>? clearedEnvironment = null) {
            ProcessResult result = RunProcess(root, "dotnet", ["msbuild", path, "-p:Configuration=Release", "-nologo", .. evaluationArguments],
                clearedEnvironment: clearedEnvironment);
            result.ExitCode.ShouldBe(0, $"MSBuild could not evaluate '{path}'. {result.Error}");
            return JsonDocument.Parse(result.Output);
        }

        static JsonElement SelectPackage(JsonDocument project, string itemName, string packageId) =>
            project.RootElement.GetProperty("Items").GetProperty(itemName).EnumerateArray()
                .Where(item => string.Equals(item.GetProperty("Identity").GetString(), packageId, StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem($"Exactly one evaluated {itemName} for {packageId} is required.");
    }

    [Fact]
    public void CentralPackageManagement_EnablesTransitivePinningForImportedPackageVersions() {
        string root = RepositoryRoot();
        XDocument packages = XDocument.Load(Path.Combine(root, "Directory.Packages.props"));

        XElement? transitivePinning = packages
            .Descendants("CentralPackageTransitivePinningEnabled")
            .SingleOrDefault();

        transitivePinning.ShouldNotBeNull(
            "OpenIdConnect restores IdentityModel packages transitively; imported PackageVersion pins must apply to prevent split Microsoft.IdentityModel assemblies.");
        transitivePinning.Value.ShouldBe("true");
    }

    [Fact]
    public void ToolchainPins_MatchApprovedDotnetAndAspireVersions() {
        const string expectedDotnetSdk = "11.0.100";
        const string expectedAspire = "17.0.1";
        const string expectedAspireHosting = "17.0.1";
        const string expectedDaprCli = "1.19.1";
        const string expectedDaprRuntime = "1.19.3";
        string root = RepositoryRoot();

        using (JsonDocument globalJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "global.json")))) {
            globalJson.RootElement.GetProperty("sdk").GetProperty("version").GetString().ShouldBe(expectedDotnetSdk);
        }

        Regex globalJsonPin = new(
            @"(?m)^[ \t]*global-json-file[ \t]*:[ \t]*(?<quote>['""]?)global\.json\k<quote>[ \t]*(?:#.*)?\r?$",
            RegexOptions.CultureInvariant);
        Regex leftoverDotnetVersion = new(
            @"(?m)^[ \t]*dotnet-version[ \t]*:",
            RegexOptions.CultureInvariant);

        string workflowsRoot = Path.Combine(root, ".github", "workflows");
        string[] workflowPaths = Directory.EnumerateFiles(workflowsRoot, "*.yml", SearchOption.TopDirectoryOnly)
            .Concat(Directory.EnumerateFiles(workflowsRoot, "*.yaml", SearchOption.TopDirectoryOnly))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var globalJsonPins = workflowPaths
            .SelectMany(path => globalJsonPin.Matches(File.ReadAllText(path)).Cast<Match>()
                .Select(_ => Path.GetFileName(path)))
            .ToArray();
        globalJsonPins.ShouldNotBeEmpty("FrontComposer workflows must pin the SDK through global.json");
        foreach (string path in workflowPaths) {
            leftoverDotnetVersion.IsMatch(File.ReadAllText(path)).ShouldBeFalse(
                $"{Path.GetFileName(path)} must not install a second SDK with dotnet-version");
        }

        foreach (string workflowName in new[] { "quality.yml", "nightly.yml", "mutation-property-nightly.yml", "quarantine-governance-nightly.yml" }) {
            string workflow = File.ReadAllText(Path.Combine(workflowsRoot, workflowName));
            int sdkSetupCount = globalJsonPin.Count(workflow);
            Regex.Count(workflow, @"(?m)^      - name: Install \.NET 11 runtimes\r?$", RegexOptions.CultureInvariant)
                .ShouldBe(sdkSetupCount, $"Every SDK 11 lane in {workflowName} must explicitly install its net11.0 test runtimes.");
            workflow.ShouldContain("run: ./eng/install-net11-runtime.ps1");
        }
        string runtimeInstaller = File.ReadAllText(Path.Combine(root, "eng", "install-net11-runtime.ps1"));
        runtimeInstaller.ShouldContain("$versions = @('10.0.15', '11.0.0')");
        runtimeInstaller.ShouldContain("$runtimes = @('dotnet', 'aspnetcore')");
        runtimeInstaller.ShouldContain("--runtime $runtime --version $version");
        runtimeInstaller.ShouldContain("-Runtime $runtime -Version $version");
        runtimeInstaller.ShouldContain("--skip-non-versioned-files");
        runtimeInstaller.ShouldContain("-SkipNonVersionedFiles");

        string quality = File.ReadAllText(Path.Combine(workflowsRoot, "quality.yml"));
        quality.ShouldNotContain("Install source-resource compatibility SDK");
        quality.ShouldNotContain("Install dependency source-resource SDK");
        quality.ShouldNotContain("Verify root and source-resource SDKs");

        Regex aspireCliInstall = new(
            @"(?m)^[^#\r\n]*\bdotnet\s+tool\s+install\s+--global\s+Aspire\.Cli\s+--version\s+(?<quote>['""]?)(?<version>[^'""#\s]+)\k<quote>(?:\s|$)",
            RegexOptions.CultureInvariant);
        Match[] aspireInstalls = workflowPaths
            .SelectMany(path => aspireCliInstall.Matches(File.ReadAllText(path)).Cast<Match>())
            .ToArray();
        aspireInstalls.Length.ShouldBe(1, "active workflows must contain exactly one Aspire CLI installation command");
        aspireInstalls[0].Groups["version"].Value.ShouldBe(expectedAspire);

        quality.ShouldContain($"version: '{expectedDaprCli}'");
        quality.ShouldContain($"dapr init --runtime-version {expectedDaprRuntime}");

        string ideWorkflow = File.ReadAllText(
            Path.Combine(root, ".github", "workflows", "ide-parity-revalidation.yml"));
        ideWorkflow.ShouldContain($"Detected .NET SDK version (e.g. {expectedDotnetSdk})");
        string ideJob = File.ReadAllText(Path.Combine(root, "jobs", "ide-parity-version-revalidation.ps1"));
        ideJob.ShouldContain($"Minimum = \"{expectedDotnetSdk}\"");
        ideJob.ShouldContain("Maximum = \"11.0.200\"");

        XDocument appHost = XDocument.Load(
            Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Hexalith.FrontComposer.AppHost.csproj"));
        appHost.Root.ShouldNotBeNull().Attribute("Sdk").ShouldNotBeNull().Value
            .ShouldBe($"Aspire.AppHost.Sdk/{expectedAspireHosting}");
        appHost.Descendants("AspireUseCliBundle").Single().Value.ShouldBe("true");

        string nestedCatalogPath = Path.Combine(
            root,
            "references",
            "Hexalith.Builds",
            "Props",
            "Directory.Packages.props");
        string siblingCatalogPath = Path.Combine(
            Directory.GetParent(root).ShouldNotBeNull().FullName,
            "Hexalith.Builds",
            "Props",
            "Directory.Packages.props");
        XDocument catalog = XDocument.Load(File.Exists(nestedCatalogPath) ? nestedCatalogPath : siblingCatalogPath);
        string selectedAspire = catalog
            .Descendants("PackageVersion")
            .Single(element => string.Equals(
                (string?)element.Attribute("Include"),
                "Aspire.Hosting",
                StringComparison.Ordinal))
            .Attribute("Version")
            .ShouldNotBeNull()
            .Value;
        // The shared integration packages and the AppHost SDK/CLI have independent pins.
        selectedAspire.ShouldBe(expectedAspireHosting);
    }

    [Theory]
    [InlineData("10.0.302", 1)]
    [InlineData("10.0.400", 1)]
    [InlineData("10.0.401", 1)]
    [InlineData("10.0.402", 1)]
    [InlineData("10.0.403", 1)]
    [InlineData("10.0.499", 1)]
    [InlineData("10.0.500", 1)]
    [InlineData("11.0.099", 1)]
    [InlineData("11.0.100", 0)]
    [InlineData("11.0.199", 0)]
    [InlineData("11.0.200", 1)]
    [InlineData("11.0.100-preview.1", 1)]
    [InlineData("10.0.402-preview.1", 1)]
    [InlineData("10.0", 1)]
    [InlineData("10.0.402.1", 1)]
    [InlineData("11.0.99", 1)]
    [InlineData("12.0.100", 1)]
    [InlineData("11.0", 1)]
    [InlineData("11.0.100.1", 1)]
    public void IdeParityVersionRevalidation_DotnetSdkFeatureBand_FailsClosed(
        string detectedSdk,
        int expectedExitCode) {
        string root = RepositoryRoot();
        string artifactRelative = $"artifacts/ide-parity/.sdk-threshold-{Guid.NewGuid():N}.md";
        string artifactPath = Path.Combine(root, artifactRelative.Replace('/', Path.DirectorySeparatorChar));
        try {
            ProcessResult result = RunPwsh(
                root,
                [
                    "jobs/ide-parity-version-revalidation.ps1",
                    "-NoGithub",
                    "-OutPath",
                    artifactRelative,
                ],
                new Dictionary<string, string> {
                    ["FRONTCOMPOSER_DOTNET_SDK_VERSION"] = detectedSdk,
                    ["FRONTCOMPOSER_IDE_VERSION_VISUALSTUDIO"] = "17.13",
                    ["FRONTCOMPOSER_IDE_VERSION_RIDER"] = "2026.1",
                });

            result.ExitCode.ShouldBe(
                expectedExitCode,
                $"SDK {detectedSdk} threshold result was unexpected. stdout={result.Output} stderr={result.Error}");
            File.Exists(artifactPath).ShouldBe(
                expectedExitCode != 0,
                "fail-closed SDK values must produce a deterministic dry-run revalidation artifact");
        }
        finally {
            // A passing SDK writes no artifact, and a fresh checkout has no artifacts/ide-parity folder.
            if (File.Exists(artifactPath)) {
                File.Delete(artifactPath);
            }
        }
    }

    [Fact]
    public void SharedPackageCatalog_WhenChanged_InvalidatesCacheAndReleaseEvidenceOnly() {
        string root = RepositoryRoot();
        string qualityWorkflow = File.ReadAllText(Path.Combine(root, ".github", "workflows", "quality.yml"));
        qualityWorkflow.ShouldContain(
            "hashFiles('Directory.Packages.props', 'references/Hexalith.Builds/Props/Directory.Packages.props')");

        string releaseEvidence = File.ReadAllText(Path.Combine(root, "eng", "release_evidence.py"));
        int releaseDefinitionsStart = releaseEvidence.IndexOf("RELEASE_DEFINITION_FILES = [", StringComparison.Ordinal);
        int fallbackInvalidationStart = releaseEvidence.IndexOf("FALLBACK_INVALIDATION_FILES = [", StringComparison.Ordinal);
        int approvalMatrixStart = releaseEvidence.IndexOf("APPROVAL_MATRIX = [", StringComparison.Ordinal);
        releaseDefinitionsStart.ShouldBeGreaterThanOrEqualTo(0);
        fallbackInvalidationStart.ShouldBeGreaterThan(releaseDefinitionsStart);
        approvalMatrixStart.ShouldBeGreaterThan(fallbackInvalidationStart);

        const string sharedCatalog = "references/Hexalith.Builds/Props/Directory.Packages.props";
        string releaseDefinitions = releaseEvidence[releaseDefinitionsStart..fallbackInvalidationStart];
        string fallbackInvalidation = releaseEvidence[fallbackInvalidationStart..approvalMatrixStart];
        releaseDefinitions.ShouldContain(sharedCatalog);
        fallbackInvalidation.ShouldNotContain(
            sharedCatalog,
            customMessage: "routine shared package-version changes must not invalidate active fallback approvals");
    }

    [Fact]
    public void ReleaseSolutionBuild_ExcludesExternalHexalithReferenceProjects() {
        string root = RepositoryRoot();
        XDocument solution = XDocument.Load(Path.Combine(root, "Hexalith.FrontComposer.slnx"));

        List<string> offenders = [];
        int scanned = 0;
        foreach (XElement project in solution.Descendants("Project")) {
            string? path = project.Attribute("Path")?.Value;
            if (path is null || !path.StartsWith("references/Hexalith.", StringComparison.Ordinal)) {
                continue;
            }

            scanned++;
            bool disablesRelease = project
                .Elements("Build")
                .Any(static build =>
                    string.Equals((string?)build.Attribute("Solution"), "Release|*", StringComparison.Ordinal)
                    && string.Equals((string?)build.Attribute("Project"), "false", StringComparison.Ordinal));
            if (!disablesRelease) {
                offenders.Add(path);
            }
        }

        scanned.ShouldBeGreaterThan(0, "the solution should continue to expose external Hexalith projects for Debug/source navigation");
        offenders.ShouldBeEmpty(
            "references/Hexalith.* projects are source-debug conveniences only. Release solution builds must consume "
            + "published NuGet packages instead. Missing Release|* Project=false on: " + string.Join("; ", offenders));
    }

    internal static string StripYamlComments(string yaml) {
        // Remove YAML comments (anything from `#` to end-of-line) so a comment that mentions
        // a forbidden command cannot trigger the assertion. Preserves line numbering.
        StringBuilder sb = new(yaml.Length);
        foreach (string line in yaml.Split('\n')) {
            int hashIndex = -1;
            bool inSingleQuote = false;
            bool inDoubleQuote = false;
            for (int i = 0; i < line.Length; i++) {
                char ch = line[i];
                if (ch == '\'' && !inDoubleQuote) {
                    inSingleQuote = !inSingleQuote;
                }
                else if (ch == '"' && !inSingleQuote) {
                    inDoubleQuote = !inDoubleQuote;
                }
                else if (ch == '#' && !inSingleQuote && !inDoubleQuote) {
                    hashIndex = i;
                    break;
                }
            }

            sb.Append(hashIndex < 0 ? line : line[..hashIndex]);
            sb.Append('\n');
        }

        return sb.ToString();
    }

    [Fact]
    public void NightlyBenchmarkWorkflow_UsesEmbeddedPromptContractAndReadOnlyEvidence() {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/nightly.yml"));
        WorkflowYamlDocument workflowDoc = WorkflowYamlDocument.Parse(workflow);

        workflowDoc.HasTrigger("schedule").ShouldBeTrue();
        workflowDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        workflow.ShouldContain("contents: read");
        workflow.ShouldContain("submodules: false");
        workflow.ShouldContain("Initialize build submodules");
        workflow.ShouldContain("eng/llm_benchmark.py validate-prompt-set");
        workflow.ShouldContain("eng/llm_benchmark.py run-benchmark");
        workflow.ShouldContain("SkillBenchmarkPromptSet.LoadEmbeddedV1");
        workflow.ShouldContain("budget-status");
        workflow.ShouldContain("BenchmarkHarnessTests");
        workflow.ShouldContain("tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj");
        workflow.ShouldContain("--filter-trait \"Category=Performance\"");
        workflow.ShouldContain("--filter-method \"*BenchmarkHarnessTests*\"");
        workflow.ShouldContain("--report-xunit-trx-filename benchmark-results.trx");
        workflow.ShouldNotContain("tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release --filter FullyQualifiedName~BenchmarkHarnessTests");
        workflow.ShouldContain("candidate evidence only");
        workflow.ShouldContain("28-day ratchet");
        workflow.ShouldContain("--budget .github/benchmark-budget.json");
        workflow.ShouldNotContain("--provider-results");

        string budgetStep = ExtractNamedStep(workflow, "Check monthly LLM budget before provider spend");
        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(budgetStep).ShouldBeTrue();
        budgetStep.ShouldContain("--budget .github/benchmark-budget.json");

        string runBenchmarkStep = ExtractNamedStep(workflow, "Run 20-prompt LLM benchmark gate");
        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(runBenchmarkStep).ShouldBeTrue();
        runBenchmarkStep.ShouldContain("eng/llm_benchmark.py run-benchmark");
        runBenchmarkStep.ShouldNotContain("--provider-results");

        string requireSummaryStep = ExtractNamedStep(workflow, "Require benchmark run-summary artifact");
        requireSummaryStep.ShouldContain("test -f artifacts/benchmark/run-summary.json");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(requireSummaryStep).ShouldBeFalse();

        string budget = Path.Combine(Path.GetTempPath(), $"fc-budget-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-benchmark-run-{Guid.NewGuid():N}.json");
        File.WriteAllText(budget, """{"status":"budget-unknown","api_spend_allowed":false}""");
        ProcessResult run = RunPython(root, [
            "eng/llm_benchmark.py",
            "run-benchmark",
            "--root", ".",
            "--budget-artifact", budget,
            "--output", output,
        ]);
        run.ExitCode.ShouldNotBe(0);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("prompt_count").GetInt32().ShouldBe(20);
        doc.RootElement.GetProperty("classification").GetString().ShouldBe("budget-blocked");
    }

    [Fact]
    public void NightlyBenchmarkWorkflow_MissingBudgetFile_WritesUnknownNoSpendArtifact() {
        string root = RepositoryRoot();
        string missingBudget = Path.Combine(Path.GetTempPath(), $"fc-missing-budget-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-budget-unknown-{Guid.NewGuid():N}.json");

        File.Exists(missingBudget).ShouldBeFalse();
        ProcessResult result = RunPython(root, [
            "eng/llm_benchmark.py",
            "budget-status",
            "--budget", missingBudget,
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(2, result.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("budget-unknown");
        doc.RootElement.GetProperty("api_spend_allowed").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public void NightlyBenchmarkWorkflow_FailClosedPlaceholder_DeniesSpendAndWritesArtifact() {
        string root = RepositoryRoot();
        string budgetPath = Path.Combine(root, ".github/benchmark-budget.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-committed-budget-{Guid.NewGuid():N}.json");

        File.Exists(budgetPath).ShouldBeTrue();
        using (var budgetDoc = JsonDocument.Parse(File.ReadAllText(budgetPath))) {
            budgetDoc.RootElement.GetProperty("monthly_cap").GetInt32().ShouldBe(0);
            budgetDoc.RootElement.GetProperty("provider_cost_metadata_available").GetBoolean().ShouldBeFalse();
        }

        ProcessResult result = RunPython(root, [
            "eng/llm_benchmark.py",
            "budget-status",
            "--budget", ".github/benchmark-budget.json",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(2, result.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("budget-unknown");
        doc.RootElement.GetProperty("api_spend_allowed").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public void NightlyBenchmarkWorkflow_MissingBudgetArtifact_WritesBudgetBlockedSummary() {
        string root = RepositoryRoot();
        string missingArtifact = Path.Combine(Path.GetTempPath(), $"fc-missing-artifact-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-run-summary-{Guid.NewGuid():N}.json");

        File.Exists(missingArtifact).ShouldBeFalse();
        ProcessResult run = RunPython(root, [
            "eng/llm_benchmark.py",
            "run-benchmark",
            "--root", ".",
            "--budget-artifact", missingArtifact,
            "--output", output,
        ]);

        run.ExitCode.ShouldBe(2, run.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("prompt_count").GetInt32().ShouldBe(20);
        doc.RootElement.GetProperty("classification").GetString().ShouldBe("budget-blocked");
        doc.RootElement.GetProperty("provider_results_supplied").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public void QualityWorkflow_BuildsContractsNetStandard20InIsolation() {
        // REL-2 (2026-07-13): the Contracts netstandard2.0 isolation build (Gate 1) is a
        // FrontComposer-specific gate the shared reusable domain-ci.yml does not run, so it moved
        // from the bespoke release.yml into the supplemental quality.yml and runs before the full
        // solution build (Gate 2). The release path no longer builds/tests inline.
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string gate1 = ExtractNamedStep(workflow, "Gate 1: Contracts Build (netstandard2.0)");

        const string restoreCommand = "dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release";
        const string buildCommand = "dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj -f netstandard2.0 --configuration Release --no-restore";
        gate1.ShouldContain(restoreCommand);
        gate1.ShouldContain(buildCommand);
        gate1.ShouldNotContain("if:");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(gate1).ShouldBeFalse();

        workflow.IndexOf("Gate 1: Contracts Build (netstandard2.0)", StringComparison.Ordinal)
            .ShouldBeLessThan(workflow.IndexOf("Gate 2: Solution Build", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that the Gate 1 solution restore in <c>.github/workflows/quality.yml</c> mirrors
    /// the Gate 2a <c>dotnet pack --no-build</c> package-validation baseline properties so that
    /// restore-time defaults cannot diverge from pack-time properties when <c>--no-build</c>
    /// implies <c>--no-restore</c> (DW-1855).
    /// </summary>
    [Fact]
    public void QualityWorkflow_Gate1Restore_MirrorsGate2aPackageValidationBaselineProperties()
    {
        string root = RepositoryRoot();
        string quality = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml")));
        string buildJob = ExtractJobBlock(quality, "build-and-test");
        buildJob.ShouldNotBeNullOrEmpty();

        string publishedBaseline = PublishedPackageValidationBaseline(root);
        string resolvedBaseline = ResolveAuthoritativePublishedBaseline(root);
        resolvedBaseline.ShouldBe(publishedBaseline);

        string resolveStep = ExtractNamedStep(buildJob, "Resolve package-validation baseline");
        string gate1 = ExtractNamedStep(buildJob, "Gate 1: Contracts Build (netstandard2.0)");
        string gate2a = ExtractNamedStep(buildJob, "Gate 2a: CLI Tool Package Smoke");

        resolveStep.ShouldContain("python3 eng/release_compatibility.py published-baseline");
        resolveStep.ShouldContain("FC_PACKAGE_VALIDATION_BASELINE=");
        resolveStep.ShouldContain("GITHUB_ENV");

        buildJob.IndexOf("Resolve package-validation baseline", StringComparison.Ordinal)
            .ShouldBeLessThan(buildJob.IndexOf("Gate 1: Contracts Build (netstandard2.0)", StringComparison.Ordinal));
        buildJob.IndexOf("Gate 1: Contracts Build (netstandard2.0)", StringComparison.Ordinal)
            .ShouldBeLessThan(buildJob.IndexOf("Gate 2a: CLI Tool Package Smoke", StringComparison.Ordinal));

        string gate1Normalized = Regex.Replace(gate1, @"\\\r?\n[ \t]*", " ");
        string gate2aNormalized = Regex.Replace(gate2a, @"\\\r?\n[ \t]*", " ");

        string restoreCommand = Regex.Matches(gate1Normalized, @"(?m)^[ \t]*dotnet restore[^\r\n]*").Single().Value;
        string packCommand = Regex.Matches(gate2aNormalized, @"(?m)^[ \t]*dotnet pack[^\r\n]*").Single().Value;

        restoreCommand.ShouldContain("Hexalith.FrontComposer.slnx");
        packCommand.ShouldContain("--no-build");

        const string propertySwitch = @"(?:--?|/)(?i:p|property)(?::|=|[ \t]+)";
        static Dictionary<string, string> ExtractMsBuildProperties(string command)
        {
            Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in Regex.Matches(
                command,
                $@"(?<!\S)(?:""{propertySwitch}[^""]*""|'{propertySwitch}[^']*'|{propertySwitch}(?:[^\s""]|""[^""]*"")+)"))
            {
                string normalized = Regex.Replace(match.Value.Trim('"', '\''), $"^{propertySwitch}", string.Empty)
                    .Replace("\"", string.Empty, StringComparison.Ordinal);
                int separator = normalized.IndexOf('=', StringComparison.Ordinal);
                if (separator > 0)
                {
                    properties[normalized[..separator]] = normalized[(separator + 1)..];
                }
            }

            return properties;
        }

        Dictionary<string, string> restoreProperties = ExtractMsBuildProperties(restoreCommand);
        Dictionary<string, string> packProperties = ExtractMsBuildProperties(packCommand);

        (string Name, string ExpectedValue)[] expectedProperties =
        [
            ("EnableFrontComposerPackageValidation", "true"),
            ("FrontComposerPackageValidationBaselineVersion", "$FC_PACKAGE_VALIDATION_BASELINE"),
            ("FrontComposerPackageValidationSkipBaseline", "false"),
        ];

        foreach ((string name, string expectedValue) in expectedProperties)
        {
            packProperties.ShouldContainKey(name, $"Gate 2a dotnet pack must declare -p:{name}.");
            packProperties[name].ShouldBe(expectedValue, $"Gate 2a dotnet pack must set {name}={expectedValue}.");

            restoreProperties.ShouldContainKey(name, $"Gate 1 dotnet restore must mirror Gate 2a's -p:{name}.");
            restoreProperties[name].ShouldBe(
                packProperties[name],
                $"Gate 1 dotnet restore must mirror Gate 2a's {name} value so --no-build pack cannot diverge from restored baseline packages.");
        }
    }

    /// <summary>
    /// Verifies that <c>.github/workflows/quality.yml</c> resolves the published package-validation
    /// baseline once from <c>eng/release_compatibility.py</c> and passes that resolved environment
    /// variable across Gate 1, Gate 2a, and Gate 4 with zero duplicated hardcoded literals (DW-1867).
    /// </summary>
    [Fact]
    public void QualityWorkflow_PackageValidationBaseline_UsesSingleAuthoritativeSource()
    {
        string root = RepositoryRoot();
        string rawQuality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string quality = StripYamlComments(rawQuality);
        string buildJob = ExtractJobBlock(quality, "build-and-test");
        buildJob.ShouldNotBeNullOrEmpty();

        string authoritativeBaseline = ResolveAuthoritativePublishedBaseline(root);
        string publishedBaseline = PublishedPackageValidationBaseline(root);
        publishedBaseline.ShouldBe(authoritativeBaseline);

        string resolveStep = ExtractNamedStep(buildJob, "Resolve package-validation baseline");
        resolveStep.ShouldContain("python3 eng/release_compatibility.py published-baseline");
        resolveStep.ShouldContain("FC_PACKAGE_VALIDATION_BASELINE=");
        resolveStep.ShouldContain("GITHUB_ENV");
        resolveStep.ShouldNotContain("if:");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(resolveStep).ShouldBeFalse();

        int resolveIndex = buildJob.IndexOf("Resolve package-validation baseline", StringComparison.Ordinal);
        resolveIndex.ShouldBeGreaterThanOrEqualTo(0);
        resolveIndex.ShouldBeLessThan(buildJob.IndexOf("Gate 1: Contracts Build (netstandard2.0)", StringComparison.Ordinal));
        resolveIndex.ShouldBeLessThan(buildJob.IndexOf("Gate 2a: CLI Tool Package Smoke", StringComparison.Ordinal));
        resolveIndex.ShouldBeLessThan(buildJob.IndexOf("Gate 4: Library Package Validation (ApiCompat baseline)", StringComparison.Ordinal));

        MatchCollection baselineAssignments = Regex.Matches(
            quality,
            @"-p:FrontComposerPackageValidationBaselineVersion=(?<value>[^\s]+)");
        baselineAssignments.Count.ShouldBe(3, "Gate 1, Gate 2a, and Gate 4 must all pass FrontComposerPackageValidationBaselineVersion.");
        foreach (Match match in baselineAssignments)
        {
            string value = match.Groups["value"].Value.Trim('"', '\'');
            value.ShouldBe(
                "$FC_PACKAGE_VALIDATION_BASELINE",
                "quality.yml must consume the resolved FC_PACKAGE_VALIDATION_BASELINE env var instead of hardcoding a baseline version literal.");
        }

        quality.ShouldNotContain(
            $"-p:FrontComposerPackageValidationBaselineVersion={authoritativeBaseline}",
            customMessage: "quality.yml must not hardcode the published package-validation baseline literal.");

        string resolveScript = ExtractRunScript(rawQuality, "Resolve package-validation baseline");
        if (!OperatingSystem.IsWindows())
        {
            string envFile = Path.Combine(Path.GetTempPath(), $"fc-baseline-env-{Guid.NewGuid():N}");
            try
            {
                File.WriteAllText(envFile, string.Empty);
                ProcessResult liveRun = RunProcess(
                    root,
                    "bash",
                    ["-c", resolveScript],
                    new Dictionary<string, string>(StringComparer.Ordinal) { ["GITHUB_ENV"] = envFile });
                liveRun.ExitCode.ShouldBe(0, liveRun.Error);
                File.ReadAllText(envFile).Trim().ShouldBe($"FC_PACKAGE_VALIDATION_BASELINE={authoritativeBaseline}");
            }
            finally
            {
                if (File.Exists(envFile))
                {
                    File.Delete(envFile);
                }
            }
        }

        string tempRoot = Path.Combine(Path.GetTempPath(), $"fc-baseline-sot-{Guid.NewGuid():N}");
        try
        {
            string tempEng = Path.Combine(tempRoot, "eng");
            _ = Directory.CreateDirectory(tempEng);
            string policySource = File.ReadAllText(Path.Combine(root, "eng/release_compatibility.py"));
            const string mutatedBaseline = "7.2.0";
            string mutatedPolicy = Regex.Replace(
                policySource,
                @"(?m)^PUBLISHED_BASELINE_VERSION\s*=\s*""[^""]+""",
                $"PUBLISHED_BASELINE_VERSION = \"{mutatedBaseline}\"");
            mutatedPolicy.ShouldNotBe(policySource);
            File.WriteAllText(Path.Combine(tempEng, "release_compatibility.py"), mutatedPolicy);

            ProcessResult mutatedCli = RunPython(tempRoot, ["eng/release_compatibility.py", "published-baseline"]);
            mutatedCli.ExitCode.ShouldBe(0, mutatedCli.Error);
            mutatedCli.Output.Trim().ShouldBe(mutatedBaseline);

            if (!OperatingSystem.IsWindows())
            {
                string mutatedEnvFile = Path.Combine(tempRoot, "github.env");
                File.WriteAllText(mutatedEnvFile, string.Empty);
                ProcessResult mutatedRun = RunProcess(
                    tempRoot,
                    "bash",
                    ["-c", resolveScript],
                    new Dictionary<string, string>(StringComparer.Ordinal) { ["GITHUB_ENV"] = mutatedEnvFile });
                mutatedRun.ExitCode.ShouldBe(0, mutatedRun.Error);
                File.ReadAllText(mutatedEnvFile).Trim().ShouldBe($"FC_PACKAGE_VALIDATION_BASELINE={mutatedBaseline}");
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ReleaseWorkflow_DelegatesToCallerOwnedPublisherAfterCiGate() {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        string publisher = File.ReadAllText(Path.Combine(root, ".github/workflows/release-publish.yml"));
        string releaseEvidence = File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml"));
        string releaseConfig = File.ReadAllText(Path.Combine(root, ".releaserc.json"));
        string strippedWorkflow = StripYamlComments(workflow);
        string strippedPublisher = StripYamlComments(publisher);
        string strippedEvidence = StripYamlComments(releaseEvidence);

        workflow.ShouldContain("uses: ./.github/workflows/release-publish.yml");

        // Count every live occurrence of each pin site (not only 40-hex matches) so a
        // duplicate branch, expression, or `<sha>-suffix` value cannot slip past the gate.
        Regex.Count(strippedPublisher, @"(?m)^[ \t]*(?:-[ \t]+)?uses:[ \t]*Hexalith/Hexalith\.Builds/Github/prepare-domain-release@")
            .ShouldBe(1, "release-publish.yml must declare exactly one prepare-domain-release@ action reference.");
        MatchCollection publisherActionPins = Regex.Matches(
            strippedPublisher,
            @"(?m)^[ \t]*(?:-[ \t]+)?uses:[ \t]*Hexalith/Hexalith\.Builds/Github/prepare-domain-release@(?<sha>[0-9a-f]{40})[ \t]*\r?$");
        publisherActionPins.Count.ShouldBe(
            1,
            "release-publish.yml prepare-domain-release@ must pin an exact 40-hex lowercase Builds commit.");

        Regex.Count(strippedWorkflow, @"(?m)^[ \t]+BUILDS_EXECUTION_SHA:")
            .ShouldBe(1, "release.yml must declare exactly one BUILDS_EXECUTION_SHA env entry.");
        MatchCollection buildsExecutionEnvs = Regex.Matches(
            strippedWorkflow,
            @"(?m)^  BUILDS_EXECUTION_SHA: (?<sha>[0-9a-f]{40})[ \t]*\r?$");
        buildsExecutionEnvs.Count.ShouldBe(
            1,
            "release.yml must declare env.BUILDS_EXECUTION_SHA as an exact 40-hex lowercase Builds commit.");

        Regex.Count(strippedWorkflow, @"(?m)^[ \t]+HEXALITH_BUILDS_EXECUTION_SHA:")
            .ShouldBe(1, "release.yml must declare exactly one HEXALITH_BUILDS_EXECUTION_SHA env entry.");
        MatchCollection hexalithBuildsExecutionEnvs = Regex.Matches(
            strippedWorkflow,
            @"(?m)^          HEXALITH_BUILDS_EXECUTION_SHA: (?<sha>[0-9a-f]{40})[ \t]*\r?$");
        hexalithBuildsExecutionEnvs.Count.ShouldBe(
            1,
            "release.yml prepare-candidate must declare HEXALITH_BUILDS_EXECUTION_SHA as an exact 40-hex lowercase Builds commit.");

        Regex.Count(strippedWorkflow, @"(?m)^[ \t]+repository:[ \t]*Hexalith/Hexalith\.Builds[ \t]*\r?$")
            .ShouldBe(1, "release.yml must check out Hexalith/Hexalith.Builds exactly once.");
        Regex.Count(strippedWorkflow, @"(?m)^[ \t]+path:[ \t]*\.hexalith/builds-execution[ \t]*\r?$")
            .ShouldBe(1, "release.yml must check out into .hexalith/builds-execution exactly once.");
        MatchCollection prepareBuildsRefs = Regex.Matches(
            strippedWorkflow,
            @"(?ms)repository: Hexalith/Hexalith\.Builds\r?\n\s+ref: (?<sha>[0-9a-f]{40})[ \t]*\r?\n\s+path: \.hexalith/builds-execution[ \t]*\r?$");
        prepareBuildsRefs.Count.ShouldBe(
            1,
            "release.yml prepare-candidate must check out Hexalith.Builds at an exact 40-hex ref into .hexalith/builds-execution.");

        Regex.Count(strippedWorkflow, @"(?m)^[ \t]+builds-execution-sha:")
            .ShouldBe(1, "release.yml must declare exactly one builds-execution-sha input.");
        MatchCollection buildsExecutionShas = Regex.Matches(
            strippedWorkflow,
            @"(?m)^      builds-execution-sha: (?<sha>[0-9a-f]{40})[ \t]*\r?$");
        buildsExecutionShas.Count.ShouldBe(
            1,
            "release.yml release job must pass builds-execution-sha as an exact 40-hex lowercase Builds commit.");

        Regex.Count(strippedEvidence, @"(?m)^[ \t]+repository:[ \t]*Hexalith/Hexalith\.Builds[ \t]*\r?$")
            .ShouldBe(1, "release-evidence.yml must check out Hexalith/Hexalith.Builds exactly once.");
        Regex.Count(strippedEvidence, @"(?m)^[ \t]+path:[ \t]*\.hexalith/builds-execution[ \t]*\r?$")
            .ShouldBe(1, "release-evidence.yml must check out into .hexalith/builds-execution exactly once.");
        MatchCollection evidenceBuildsRefs = Regex.Matches(
            strippedEvidence,
            @"(?ms)repository: Hexalith/Hexalith\.Builds\r?\n\s+ref: (?<sha>[0-9a-f]{40})[ \t]*\r?\n\s+path: \.hexalith/builds-execution[ \t]*\r?$");
        evidenceBuildsRefs.Count.ShouldBe(
            1,
            "release-evidence.yml must check out Hexalith.Builds at an exact 40-hex ref into .hexalith/builds-execution.");

        // The selected package catalog (references/Hexalith.Builds gitlink) and the immutable
        // Release/post-release execution coordinate are separate contracts under AD-13 / Story 17.1.
        // A catalog-only gitlink move must not silently retarget CI or Release execution;
        // BUILDS_EXECUTION_SHA owns the Release + Release Evidence execution coordinate, while
        // the gitlink is independently verified as a 160000 40-hex submodule commit below.
        string approvedBuildsSha = buildsExecutionEnvs[0].Groups["sha"].Value;

        string[] releaseBuildsCoordinates =
        [
            .. publisherActionPins.Cast<Match>().Select(match => match.Groups["sha"].Value),
            .. buildsExecutionEnvs.Cast<Match>().Select(match => match.Groups["sha"].Value),
            .. hexalithBuildsExecutionEnvs.Cast<Match>().Select(match => match.Groups["sha"].Value),
            .. prepareBuildsRefs.Cast<Match>().Select(match => match.Groups["sha"].Value),
            .. buildsExecutionShas.Cast<Match>().Select(match => match.Groups["sha"].Value),
            .. evidenceBuildsRefs.Cast<Match>().Select(match => match.Groups["sha"].Value),
        ];
        releaseBuildsCoordinates.Length.ShouldBe(6);
        releaseBuildsCoordinates.ShouldAllBe(
            sha => sha == approvedBuildsSha,
            "all Release, prepare-candidate, publisher, and release-evidence Builds execution pins must equal env.BUILDS_EXECUTION_SHA.");

        ProcessResult gitlinkEntry = RunProcess(root, "git", ["ls-tree", "HEAD", "references/Hexalith.Builds"]);
        gitlinkEntry.ExitCode.ShouldBe(0, gitlinkEntry.Error);
        Match gitlinkMatch = Regex.Match(
            gitlinkEntry.Output.Trim(),
            @"^160000 commit (?<sha>[0-9a-f]{40})\treferences/Hexalith\.Builds$");
        gitlinkMatch.Success.ShouldBeTrue(
            $"references/Hexalith.Builds must resolve to a 160000 lowercase 40-hex gitlink commit; actual: {gitlinkEntry.Output.Trim()}");
        string catalogBuildsSha = gitlinkMatch.Groups["sha"].Value;

        ProcessResult releaseContractCheck = RunPython(
            root,
            [
                "-B",
                "-c",
                "import pathlib, sys; sys.path.insert(0, 'eng'); import release_contract as rc; "
                + "rc.validate_builds_identity("
                + "pathlib.Path('.github/workflows/release.yml').read_text(encoding='utf-8'), "
                + "pathlib.Path('.github/workflows/release-publish.yml').read_text(encoding='utf-8'), "
                + "pathlib.Path('.github/workflows/release-evidence.yml').read_text(encoding='utf-8'), "
                + "sys.argv[1], sys.argv[2])",
                catalogBuildsSha,
                approvedBuildsSha,
            ]);
        releaseContractCheck.ExitCode.ShouldBe(0, releaseContractCheck.Error);

        string ciWorkflow = File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml"));
        MatchCollection domainCiPins = Regex.Matches(
            ciWorkflow,
            @"uses: Hexalith/Hexalith\.Builds/\.github/workflows/domain-ci\.yml@(?<sha>[0-9a-f]{40})\b");
        domainCiPins.Count.ShouldBeGreaterThanOrEqualTo(
            1,
            "ci.yml must pin domain-ci.yml to an exact 40-hex lowercase Builds commit SHA (never @main).");
        domainCiPins.Cast<Match>().ShouldAllBe(match => match.Groups["sha"].Value.Length == 40);
        // The local reusable job needs OIDC and release write permissions; the caller
        // must grant them too because reusable permissions cannot be elevated.
        WorkflowYamlDocument releaseDoc = WorkflowYamlDocument.Parse(workflow);
        releaseDoc.TryGetJobPermissions("release", out WorkflowYamlNode releasePermissions).ShouldBeTrue();
        releasePermissions.TryGetScalar("actions", out string? releaseActionsPerm).ShouldBeTrue();
        releaseActionsPerm.ShouldBe("read");
        releasePermissions.TryGetScalar("id-token", out string? releaseIdTokenPerm).ShouldBeTrue();
        releaseIdTokenPerm.ShouldBe("write");
        publisher.ShouldContain("environment: production");
        publisher.ShouldContain("solution: Hexalith.FrontComposer.slnx");
        publisher.ShouldContain("expected-package-count: '8'");
        publisher.ShouldContain("uses: NuGet/login@8d196754b4036150537f80ac539e15c2f1028841");
        publisher.ShouldContain("user: ${{ vars.NUGET_USER }}");
        publisher.ShouldContain("NUGET_API_KEY: ${{ steps.nuget-login.outputs.NUGET_API_KEY }}");
        publisher.ShouldNotContain("secrets.NUGET_API_KEY");
        releasePermissions.TryGetScalar("contents", out string? releaseContentsPerm).ShouldBeTrue();
        releaseContentsPerm.ShouldBe("write");
        releasePermissions.TryGetScalar("issues", out string? releaseIssuesPerm).ShouldBeTrue();
        releaseIssuesPerm.ShouldBe("write");
        releasePermissions.TryGetScalar("pull-requests", out string? releasePullRequestsPerm).ShouldBeTrue();
        releasePullRequestsPerm.ShouldBe("write");
        workflow.ShouldNotContain("submodules: recursive");

        workflow.ShouldNotContain("attest-build-provenance");
        releaseDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();

        // REL-3 (2026-07-18): semantic-release delegates prepare/publish to the repository-owned
        // exact-artifact orchestrator (eng/release_prepublish.py) — pack-once, fail-closed FR24
        // gate before any side effect, and a publisher that pushes only the manifest-authorized
        // sealed bytes. Raw pack/push commands and inlined evidence commands stay out of the JSON.
        releaseConfig.ShouldContain("@semantic-release/commit-analyzer");
        releaseConfig.ShouldContain("@semantic-release/release-notes-generator");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py restore --version ${nextRelease.version}");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py verify-prepared --version ${nextRelease.version}");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py publish --version ${nextRelease.version}");
        releaseConfig.ShouldContain("nupkgs/*.nupkg");
        releaseConfig.ShouldContain("nupkgs/*.snupkg");
        releaseConfig.ShouldContain("release-evidence/*.json");
        releaseConfig.ShouldContain("release-evidence/*.txt");
        releaseConfig.ShouldContain("@semantic-release/github");
        releaseConfig.ShouldNotContain("\"@semantic-release/git\"");
        releaseConfig.ShouldNotContain("\"@semantic-release/changelog\"");
        releaseConfig.ShouldNotContain("pack_release_packages.py");
        releaseConfig.ShouldNotContain("dotnet nuget push");
        releaseConfig.ShouldNotContain("--skip-duplicate");
        releaseConfig.ShouldNotContain("CycloneDX");
        releaseConfig.ShouldNotContain("dotnet nuget sign");
        releaseConfig.ShouldNotContain("gh attestation");
    }

    [Fact]
    public void SemanticReleaseAnalyzer_ConventionalCommitsMatrix_SelectsExpectedReleaseTypes() {
        string root = RepositoryRoot();

        using (JsonDocument releaseConfig = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".releaserc.json")))) {
            JsonElement plugins = releaseConfig.RootElement.GetProperty("plugins");
            JsonElement analyzer = plugins.EnumerateArray().Single(static plugin =>
                plugin.ValueKind == JsonValueKind.Array
                && plugin.GetArrayLength() > 0
                && string.Equals(plugin[0].GetString(), "@semantic-release/commit-analyzer", StringComparison.Ordinal));
            JsonElement notes = plugins.EnumerateArray().Single(static plugin =>
                plugin.ValueKind == JsonValueKind.Array
                && plugin.GetArrayLength() > 0
                && string.Equals(plugin[0].GetString(), "@semantic-release/release-notes-generator", StringComparison.Ordinal));

            analyzer[1].GetProperty("preset").GetString().ShouldBe("conventionalcommits");
            notes[1].GetProperty("preset").GetString().ShouldBe("conventionalcommits");
        }

        using (JsonDocument package = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "package.json")))) {
            package.RootElement
                .GetProperty("devDependencies")
                .GetProperty("conventional-changelog-conventionalcommits")
                .GetString()
                .ShouldBe("^10.4.1");
        }

        using (JsonDocument packageLock = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "package-lock.json")))) {
            packageLock.RootElement
                .GetProperty("packages")
                .GetProperty(string.Empty)
                .GetProperty("devDependencies")
                .GetProperty("conventional-changelog-conventionalcommits")
                .GetString()
                .ShouldBe("^10.4.1");
        }

        const string analyzerHarness = """
            import { spawnSync } from 'node:child_process';
            import fs from 'node:fs/promises';
            import { analyzeCommits } from '@semantic-release/commit-analyzer';
            import { generateNotes } from '@semantic-release/release-notes-generator';

            const config = JSON.parse(await fs.readFile('.releaserc.json', 'utf8'));
            const analyzerEntry = config.plugins.find(entry =>
              Array.isArray(entry) && entry[0] === '@semantic-release/commit-analyzer');
            if (!analyzerEntry) {
              throw new Error('Configured semantic-release commit analyzer was not found.');
            }
            const notesEntry = config.plugins.find(entry =>
              Array.isArray(entry) && entry[0] === '@semantic-release/release-notes-generator');
            if (!notesEntry) {
              throw new Error('Configured semantic-release notes generator was not found.');
            }

            const cases = [
              { name: 'fixBreakingHeader', message: 'fix!: break the public API' },
              { name: 'featBreakingHeader', message: 'feat!: break the public API' },
              { name: 'scopedBreakingHeader', message: 'fix(release)!: break the scoped public API' },
              { name: 'breakingFooter', message: 'fix: adjust the public API\n\nBREAKING CHANGE: replace the public contract' },
              { name: 'ordinaryFix', message: 'fix: adjust the public API' },
              { name: 'ordinaryFeat', message: 'feat: add a public API' },
              { name: 'malformedBreakingSubject', message: 'BREAKING CHANGE: break the public API' },
              { name: 'headerMaxValid', message: 'fix: ' + 'a'.repeat(195) },
              { name: 'headerMaxExceeded', message: 'fix: ' + 'a'.repeat(196) },
              { name: 'bodyMaxValid', message: 'fix: subject\n\n' + 'b'.repeat(200) },
              { name: 'bodyMaxExceeded', message: 'fix: subject\n\n' + 'b'.repeat(201) },
              { name: 'footerMaxValid', message: 'fix: subject\n\nbody\n\n' + 'c'.repeat(200) },
              { name: 'footerMaxExceeded', message: 'fix: subject\n\nbody\n\n' + 'c'.repeat(201) },
            ];
            const releaseTypes = {};
            const commitlintValid = {};
            const logger = { log() {} };
            for (const testCase of cases) {
              const releaseType = await analyzeCommits(
                analyzerEntry[1],
                { commits: [{ message: testCase.message }], logger });
              releaseTypes[testCase.name] = releaseType ?? null;

              const lintResult = spawnSync(
                process.execPath,
                ['node_modules/@commitlint/cli/cli.js'],
                { cwd: process.cwd(), input: `${testCase.message}\n`, encoding: 'utf8' });
              if (lintResult.error) {
                throw lintResult.error;
              }
              commitlintValid[testCase.name] = lintResult.status === 0;
            }

            const releaseNotes = await generateNotes(
              notesEntry[1],
              {
                commits: [
                  { message: cases.find(testCase => testCase.name === 'fixBreakingHeader').message, hash: '1111111111111111' },
                  { message: cases.find(testCase => testCase.name === 'breakingFooter').message, hash: '2222222222222222' },
                  { message: cases.find(testCase => testCase.name === 'ordinaryFix').message, hash: '3333333333333333' },
                  { message: cases.find(testCase => testCase.name === 'ordinaryFeat').message, hash: '4444444444444444' },
                ],
                lastRelease: { gitTag: 'v2.0.4', gitHead: 'old' },
                nextRelease: { version: '3.0.0', gitTag: 'v3.0.0', gitHead: 'new' },
                options: { repositoryUrl: 'https://github.com/Hexalith/Hexalith.FrontComposer.git' },
                cwd: process.cwd(),
              });

            process.stdout.write(JSON.stringify({ releaseTypes, commitlintValid, releaseNotes }));
            """;
        ProcessResult result = RunProcess(root, "node", ["--input-type=module", "--eval", analyzerHarness]);
        result.ExitCode.ShouldBe(0, $"stdout={result.Output} stderr={result.Error}");

        using JsonDocument behavior = JsonDocument.Parse(result.Output);
        JsonElement releaseTypes = behavior.RootElement.GetProperty("releaseTypes");
        releaseTypes.GetProperty("fixBreakingHeader").GetString().ShouldBe("major");
        releaseTypes.GetProperty("featBreakingHeader").GetString().ShouldBe("major");
        releaseTypes.GetProperty("scopedBreakingHeader").GetString().ShouldBe("major");
        releaseTypes.GetProperty("breakingFooter").GetString().ShouldBe("major");
        releaseTypes.GetProperty("ordinaryFix").GetString().ShouldBe("patch");
        releaseTypes.GetProperty("ordinaryFeat").GetString().ShouldBe("minor");
        releaseTypes.GetProperty("malformedBreakingSubject").ValueKind.ShouldBe(JsonValueKind.Null);

        JsonElement commitlintValid = behavior.RootElement.GetProperty("commitlintValid");
        commitlintValid.GetProperty("fixBreakingHeader").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("featBreakingHeader").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("scopedBreakingHeader").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("breakingFooter").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("ordinaryFix").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("ordinaryFeat").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("malformedBreakingSubject").GetBoolean().ShouldBeFalse();
        commitlintValid.GetProperty("headerMaxValid").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("headerMaxExceeded").GetBoolean().ShouldBeFalse();
        commitlintValid.GetProperty("bodyMaxValid").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("bodyMaxExceeded").GetBoolean().ShouldBeFalse();
        commitlintValid.GetProperty("footerMaxValid").GetBoolean().ShouldBeTrue();
        commitlintValid.GetProperty("footerMaxExceeded").GetBoolean().ShouldBeFalse();

        string releaseNotes = behavior.RootElement.GetProperty("releaseNotes").GetString() ?? string.Empty;
        releaseNotes.ShouldContain("BREAKING CHANGES");
        releaseNotes.ShouldContain("break the public API");
        releaseNotes.ShouldContain("replace the public contract");
        releaseNotes.ShouldContain("### Bug Fixes");
        releaseNotes.ShouldContain("adjust the public API");
        releaseNotes.ShouldContain("### Features");
        releaseNotes.ShouldContain("add a public API");
    }

    [Fact]
    public void PackageInventory_IsExplicitLockstepAndReviewable() {
        string root = RepositoryRoot();
        string inventory = File.ReadAllText(Path.Combine(root, "eng/release-package-inventory.json"));
        string packScript = File.ReadAllText(Path.Combine(root, "scripts/pack-release-packages.py"));
        string compatibilityPolicy = File.ReadAllText(Path.Combine(root, "eng/release_compatibility.py"));
        string releasePrepublish = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));
        string directoryTargets = File.ReadAllText(Path.Combine(root, "Directory.Build.targets"));
        string qualityWorkflow = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string testingProject = File.ReadAllText(Path.Combine(root, "src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj"));

        inventory.ShouldContain("Hexalith.FrontComposer.Cli");
        inventory.ShouldContain("Hexalith.FrontComposer.Contracts");
        inventory.ShouldContain("Hexalith.FrontComposer.Contracts.UI");
        inventory.ShouldContain("Hexalith.FrontComposer.Mcp");
        inventory.ShouldContain("Hexalith.FrontComposer.Schema");
        inventory.ShouldContain("Hexalith.FrontComposer.Shell");
        inventory.ShouldContain("Hexalith.FrontComposer.Testing");
        inventory.ShouldContain("Hexalith.FrontComposer.SourceTools");
        inventory.ShouldContain("\"packable\": false");
        inventory.ShouldContain("exception");
        packScript.ShouldContain("release_properties(version)");
        compatibilityPolicy.ShouldContain("\"-p:EnableFrontComposerPackageValidation=true\"");
        compatibilityPolicy.ShouldContain("f\"-p:PackageVersion={version}\"");
        compatibilityPolicy.ShouldContain("\"-p:ContinuousIntegrationBuild=true\"");
        compatibilityPolicy.ShouldContain("-p:FrontComposerPackageValidationBaselineVersion={PUBLISHED_BASELINE_VERSION}");
        compatibilityPolicy.ShouldContain("\"-p:FrontComposerPackageValidationSkipBaseline=false\"");
        releasePrepublish.ShouldContain("scripts/pack-release-packages.py");
        releasePrepublish.ShouldContain("\"--release-policy\"");
        releasePrepublish.ShouldContain("eng/verify-candidate-packages.cs");

        // Bind the published baseline to the packer's own --plan output and the single
        // authoritative CLI query in eng/release_compatibility.py rather than a duplicated literal.
        string authoritativeBaseline = ResolveAuthoritativePublishedBaseline(root);
        string publishedBaseline = PublishedPackageValidationBaseline(root);
        publishedBaseline.ShouldBe(authoritativeBaseline);
        File.Exists(Path.Combine(root, "eng/pack_release_packages.py")).ShouldBeFalse(
            "the retired build-plus-pack lifecycle entrypoint must not coexist with the live packer.");
        qualityWorkflow.ShouldContain("python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py");
        qualityWorkflow.ShouldContain("python3 eng/release_compatibility.py published-baseline");
        qualityWorkflow.ShouldContain("dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release -p:EnableFrontComposerPackageValidation=true");
        qualityWorkflow.ShouldMatch(@"dotnet pack[^\r\n]+-p:EnableFrontComposerPackageValidation=true");
        qualityWorkflow.ShouldMatch(@"dotnet pack[^\r\n]+-p:FrontComposerPackageValidationBaselineVersion=""?\$FC_PACKAGE_VALIDATION_BASELINE""?");
        qualityWorkflow.ShouldMatch(@"dotnet pack[^\r\n]+-p:FrontComposerPackageValidationSkipBaseline=false");
        directoryTargets.ShouldContain("Condition=\"'$(IsPackable)' == 'true' AND '$(EnableFrontComposerPackageValidation)' == 'true'\"");
        directoryTargets.ShouldContain("<IncludeSymbols>true</IncludeSymbols>");
        directoryTargets.ShouldContain("<SymbolPackageFormat>snupkg</SymbolPackageFormat>");
        testingProject.ShouldNotContain("<Version>");

        string output = Path.Combine(Path.GetTempPath(), $"fc-release-inventory-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "inventory",
            "--root", ".",
            "--expected", "eng/release-package-inventory.json",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(0, result.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("valid");
        doc.RootElement.GetProperty("expected_version_source").GetString().ShouldBe("semantic-release");

        string unexpectedRoot = Path.Combine(Path.GetTempPath(), $"fc-release-inventory-root-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(unexpectedRoot, "src", "Unexpected"));
        File.Copy(Path.Combine(root, "eng", "release-package-inventory.json"), Path.Combine(unexpectedRoot, "expected.json"));
        File.WriteAllText(Path.Combine(unexpectedRoot, "src", "Unexpected", "Unexpected.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <IsPackable>true</IsPackable>
                <PackageId>Unexpected.Package</PackageId>
              </PropertyGroup>
            </Project>
            """);
        ProcessResult unexpectedInventory = RunPython(root, [
            "eng/release_evidence.py",
            "inventory",
            "--root", unexpectedRoot,
            "--expected", Path.Combine(unexpectedRoot, "expected.json"),
        ]);
        unexpectedInventory.ExitCode.ShouldNotBe(0);
        unexpectedInventory.Error.ShouldBeEmpty();
    }

    [Fact]
    public void SemanticReleasePack_EvaluatesThePublishedPackageValidationBaseline() {
        // The shared package-validation policy and the Contracts.UI explicit pin must both resolve
        // to the baseline the release policy itself reports, so a checked-in site that lags the
        // published release line cannot pass by restating its own literal.
        string root = RepositoryRoot();
        string publishedBaseline = PublishedPackageValidationBaseline(root);

        (string baseEnable, string baseBaseline) = EvaluatePackageValidation(
            root,
            Path.Combine(root, "src", "Hexalith.FrontComposer.Contracts", "Hexalith.FrontComposer.Contracts.csproj"));
        baseEnable.ShouldBe("true");
        baseBaseline.ShouldBe(publishedBaseline);

        (string uiEnable, string uiBaseline) = EvaluatePackageValidation(
            root,
            Path.Combine(root, "src", "Hexalith.FrontComposer.Contracts.UI", "Hexalith.FrontComposer.Contracts.UI.csproj"));
        uiEnable.ShouldBe("true");
        uiBaseline.ShouldBe(publishedBaseline);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("-p:{property}", "4.7.1")]
    [InlineData("/p:{property}", "4.7.1")]
    [InlineData("--property:{property}", "4.7.1")]
    [InlineData("-p {property}", "4.7.1")]
    [InlineData("-p={property}", "4.7.1")]
    [InlineData("\"-p:{property}\"", "4.7.1")]
    [InlineData("'-p:{property}'", "4.7.1")]
    [InlineData("--property {property}", "4.7.1")]
    [InlineData("-P:{property}", "4.7.1")]
    public void QualityWorkflow_Gate4ValidatesEveryPackableLibrary(string? overrideArgument, string? laterBaselineOverride) {
        // Spec "make the release compatibility gates actually enforce" (amended after review pass
        // 1): Gate 2a packs only Hexalith.FrontComposer.Cli, which is PackAsTool, and the SDK
        // disables package validation for tool layouts — those properties are inert there. Gate 4
        // must therefore cover EVERY packable library the release inventory declares, so a CP0002
        // break in Shell, Schema, SourceTools, Testing or Contracts.UI cannot pass CI. Bound to
        // the packed projects' evaluated validation behavior, not to the step name.
        string root = RepositoryRoot();
        string quality = File.ReadAllText(Path.Combine(root, ".github/workflows/quality.yml"));
        string publishedBaseline = PublishedPackageValidationBaseline(root);
        string resolvedBaseline = ResolveAuthoritativePublishedBaseline(root);
        resolvedBaseline.ShouldBe(publishedBaseline);
        JsonElement compatibility = JsonElement.Parse(File.ReadAllText(
            Path.Combine(root, "docs/diagnostics/compatibility-suppressions.json")));
        string currentRelease = compatibility.GetProperty("currentRelease").GetString() ?? string.Empty;
        currentRelease.ShouldMatch(@"^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$");
        string candidateVersion = currentRelease[1..] + ".0";

        string libraryGate = ExtractNamedStep(quality, "Gate 4: Library Package Validation (ApiCompat baseline)");
        libraryGate.ShouldContain("eng/release-package-inventory.json");
        libraryGate.ShouldContain("-p:EnableFrontComposerPackageValidation=true");
        libraryGate.ShouldContain("-p:FrontComposerPackageValidationBaselineVersion=\"$FC_PACKAGE_VALIDATION_BASELINE\"");
        libraryGate.ShouldContain("-p:FrontComposerPackageValidationSkipBaseline=false");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(libraryGate).ShouldBeFalse();

        // ApiCompat's CP0003 assembly-identity rule rejects the solution build's default 1.0.0.0
        // assembly version against the published baseline. The candidate follows the current
        // release ledger, including a planned major upgrade; the isolated BaseOutputPath keeps
        // the shared bin/ the solution build produced byte-identical for downstream `--no-build` steps.
        libraryGate.ShouldNotContain("--no-build");
        libraryGate.ShouldMatch(@"-p:Version=" + Regex.Escape(candidateVersion) + @"(?:-[^\s]+)?(?=\s|$)");
        libraryGate.ShouldMatch(@"-p:PackageVersion=" + Regex.Escape(candidateVersion) + @"(?:-[^\s]+)?(?=\s|$)");
        libraryGate.ShouldContain("-p:BaseOutputPath=");

        // The gate must also sit after every `--no-build` consumer in its own job, so a rebuild
        // here cannot restamp outputs a later step reads. Scope the search to build-and-test: a
        // `--no-build` step in any later job would otherwise decide this assertion.
        string buildJob = ExtractJobBlock(quality, "build-and-test");
        buildJob.ShouldNotBeNullOrEmpty();
        buildJob.ShouldContain("Gate 4: Library Package Validation (ApiCompat baseline)");
        buildJob.Contains("accessibility-visual", StringComparison.Ordinal).ShouldBeFalse(
            "the extracted block must stop at the next job, or the ordering check below is decided by an unrelated job.");
        int gateIndex = buildJob.IndexOf("- name: 'Gate 4: Library Package Validation (ApiCompat baseline)'", StringComparison.Ordinal);
        gateIndex.ShouldBeGreaterThan(
            buildJob.LastIndexOf("--no-build", StringComparison.Ordinal),
            "Gate 4 rebuilds packable libraries, so it must run after every --no-build consumer in its job.");

        // Each pack needs its own output tree; one shared BaseOutputPath lets seven sequential
        // packs intermingle and ApiCompat can then diff a stale sibling assembly.
        libraryGate.ShouldMatch(@"-p:BaseOutputPath=""[^""\r\n]*\$name[^""\r\n]*""");

        // The inventory is the source of truth for what the gate must cover.
        JsonElement inventory = JsonElement.Parse(
            File.ReadAllText(Path.Combine(root, "eng/release-package-inventory.json")));
        List<string> expectedLibraries = [];
        List<string> toolExceptions = [];
        foreach (JsonElement row in inventory.GetProperty("packages").EnumerateArray()) {
            if (!row.TryGetProperty("packable", out JsonElement packable) || !packable.GetBoolean()) {
                continue;
            }

            string project = row.GetProperty("project").GetString() ?? string.Empty;
            if (row.TryGetProperty("pack_as_tool", out JsonElement tool) && tool.GetBoolean()) {
                toolExceptions.Add(project);

                // `exception` means "why this project is not packable" and is consumed by
                // eng/release_evidence.py as the symbol_artifact stand-in, so the PackAsTool
                // opt-out documents itself in its own field.
                row.TryGetProperty("pack_as_tool_reason", out JsonElement documented).ShouldBeTrue(
                    "the PackAsTool row excluded from the library gate must document why.");
                (documented.GetString() ?? string.Empty).ShouldNotBeNullOrWhiteSpace();
                row.TryGetProperty("exception", out _).ShouldBeFalse(
                    "a packable row must not use `exception`, which means 'why this project is not packable'.");
                continue;
            }

            expectedLibraries.Add(project);
        }

        expectedLibraries.Count.ShouldBe(7);
        toolExceptions.ShouldBe(["src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj"]);

        // A later override is injected as a `\`-continued line, so the collector must join shell
        // continuations and accept the property-switch spellings `dotnet pack` applies: `-`, `--`
        // or `/`; `p` or `property` in any case; `:`, `=` or whitespace; optionally as one single-
        // or double-quoted argument. A quoted switch with whitespace before its value
        // (`"-p Name=Value"`) is collected although pack rejects it (MSB1001). It does not model a
        // switch quoted apart from its value (`"-p" Name=Value`), quoted text joined to an unquoted
        // suffix, or response files.
        string packScript = libraryGate;
        if (laterBaselineOverride is not null) {
            string overrideProperty = (overrideArgument ?? string.Empty).Replace(
                "{property}",
                $"FrontComposerPackageValidationBaselineVersion={laterBaselineOverride}",
                StringComparison.Ordinal);
            packScript = Regex.Replace(
                packScript,
                @"(?m)^([ \t]*dotnet pack[^\r\n]*)",
                $"$1 \\\n    {overrideProperty}");
        }

        // Preserve property order: MSBuild applies the last duplicate command-line property.
        packScript = Regex.Replace(packScript, @"\\\r?\n[ \t]*", " ");
        string packCommand = Regex.Matches(packScript, @"(?m)^[ \t]*dotnet pack[^\r\n]*").Single().Value;
        Match configuration = Regex.Match(packCommand, @"--configuration (?<value>[^\s]+)");
        configuration.Success.ShouldBeTrue("evaluate the same configuration as the live pack command.");
        const string propertySwitch = @"(?:--?|/)(?i:p|property)(?::|=|[ \t]+)";
        string[] packProperties = [
            $"-p:Configuration={configuration.Groups["value"].Value}",
            .. Regex.Matches(
                    packCommand,
                    $@"(?<!\S)(?:""{propertySwitch}[^""]*""|'{propertySwitch}[^']*'|{propertySwitch}(?:[^\s""]|""[^""]*"")+)")
                .Select(match => Regex.Replace(match.Value.Trim('"', '\''), $"^{propertySwitch}", "-p:")
                    .Replace("\"", string.Empty, StringComparison.Ordinal)),
        ];

        string[] PropertiesFor(string project) => [
            .. packProperties.Select(value => value
                .Replace("$GITHUB_WORKSPACE", root, StringComparison.Ordinal)
                .Replace("$FC_PACKAGE_VALIDATION_BASELINE", resolvedBaseline, StringComparison.Ordinal)
                .Replace("$name", Path.GetFileNameWithoutExtension(project), StringComparison.Ordinal)),
        ];

        // Evaluate the actual pack properties, including later overrides, instead of defaults.
        foreach (string project in expectedLibraries) {
            (string enable, string baseline) = EvaluatePackageValidation(root, Path.Combine(root, project), PropertiesFor(project));
            enable.ShouldBe("true", project);
            if (laterBaselineOverride is null) {
                baseline.ShouldBe(publishedBaseline, project);
            }
            else {
                baseline.ShouldBe(laterBaselineOverride, project);
                baseline.ShouldNotBe(publishedBaseline, project);
            }
        }

        foreach (string project in toolExceptions) {
            (string enable, _) = EvaluatePackageValidation(root, Path.Combine(root, project), PropertiesFor(project));
            enable.ShouldBe(
                "false",
                $"{project} is PackAsTool, so the SDK disables package validation and the CLI pack alone cannot enforce the gate.");
        }
    }

    private static (string Enable, string Baseline) EvaluatePackageValidation(
        string root,
        string project,
        IReadOnlyList<string>? propertyArguments = null) {
        ProcessResult result = RunProcess(root, "dotnet", [
            "msbuild",
            project,
            "-getProperty:EnablePackageValidation,PackageValidationBaselineVersion",
            .. propertyArguments ?? ["-p:EnableFrontComposerPackageValidation=true"],
            "-nologo",
        ]);
        result.ExitCode.ShouldBe(0, result.Error);
        using JsonDocument evaluated = JsonDocument.Parse(result.Output);
        JsonElement properties = evaluated.RootElement.GetProperty("Properties");
        return (
            properties.GetProperty("EnablePackageValidation").GetString() ?? string.Empty,
            properties.GetProperty("PackageValidationBaselineVersion").GetString() ?? string.Empty);
    }

    private static string ResolveAuthoritativePublishedBaseline(string root)
    {
        ProcessResult result = RunPython(root, [
            "eng/release_compatibility.py",
            "published-baseline",
        ]);
        result.ExitCode.ShouldBe(0, result.Error);
        string baseline = result.Output.Trim();
        baseline.ShouldMatch(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$");
        return baseline;
    }

    private static string PublishedPackageValidationBaseline(string root) {
        // Read the baseline from the live packer's own --plan contract. The policy validates that
        // value against the planned release line, so it cannot be a constant compared with itself.
        ProcessResult plan = RunPython(root, [
            "scripts/pack-release-packages.py",
            Path.Combine(Path.GetTempPath(), $"fc-plan-{Guid.NewGuid():N}"),
            "0.0.0-ci-test",
            "--plan",
        ]);
        plan.ExitCode.ShouldBe(0, plan.Error);
        using JsonDocument doc = JsonDocument.Parse(plan.Output);
        const string prefix = "-p:FrontComposerPackageValidationBaselineVersion=";
        HashSet<string> baselines = new(StringComparer.Ordinal);
        foreach (JsonElement command in doc.RootElement.GetProperty("commands").EnumerateArray()) {
            foreach (JsonElement argument in command.EnumerateArray()) {
                string value = argument.GetString() ?? string.Empty;
                if (value.StartsWith(prefix, StringComparison.Ordinal)) {
                    baselines.Add(value[prefix.Length..]);
                }
            }
        }

        baselines.Count.ShouldBe(1, "every live pack command must apply one identical package-validation baseline.");
        return baselines.Single();
    }

    [Fact]
    public void ReleaseEvidenceScript_VerifiesSealedManifestBudgetAndPathContainment() {
        string root = RepositoryRoot();
        string output = Path.Combine(Path.GetTempPath(), $"fc-release-budget-{Guid.NewGuid():N}.json");

        ProcessResult budget = RunPython(root, [
            "eng/release_evidence.py",
            "release-budget",
            "--evidence", "tests/ci-governance/fixtures/release-budget-three-breaches.json",
            "--output", output,
        ]);
        budget.ExitCode.ShouldBe(0, budget.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(output))) {
            (doc.RootElement.GetProperty("marker").GetString() ?? string.Empty).ShouldContain("frontcomposer:package-count-collapse");
            doc.RootElement.GetProperty("action").GetString().ShouldBe("open-or-update-package-count-collapse-issue");
            (doc.RootElement.GetProperty("recommendation").GetString() ?? string.Empty).ShouldContain("8 packages to 5");
        }

        ProcessResult untrustedApply = RunPython(root, [
            "eng/release_evidence.py",
            "release-budget",
            "--evidence", "tests/ci-governance/fixtures/release-budget-three-breaches.json",
            "--apply",
            "--event-name", "pull_request",
            "--ref", "refs/pull/1/merge",
            "--from-fork", "true",
        ]);
        untrustedApply.ExitCode.ShouldNotBe(0);
        untrustedApply.Error.ShouldContain("trusted release/main context required");

        ProcessResult structureValidManifest = RunPython(root, [
            "eng/release_evidence.py",
            "verify-manifest",
            "--manifest", "tests/ci-governance/fixtures/release-manifest-structure-valid.json",
            "--no-root",
        ]);
        structureValidManifest.ExitCode.ShouldBe(0, structureValidManifest.Error);

        ProcessResult invalidManifest = RunPython(root, [
            "eng/release_evidence.py",
            "verify-manifest",
            "--manifest", "tests/ci-governance/fixtures/release-manifest-invalid.json",
            "--no-root",
        ]);
        invalidManifest.ExitCode.ShouldNotBe(0);
        invalidManifest.Error.ShouldBeEmpty();

        string placeholderManifestPath = Path.Combine(Path.GetTempPath(), $"fc-release-placeholder-{Guid.NewGuid():N}.json");
        File.WriteAllText(placeholderManifestPath, """
            {
              "commit_sha": "abc123",
              "tag": "v1.2.3",
              "run_id": "42",
              "workflow_ref": "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/tags/v1.2.3",
              "sbom_hash": "pending-sbom-hash",
              "benchmark_summary_hash": "benchmark",
              "packages": [
                {
                  "package_id": "Hexalith.FrontComposer.Contracts",
                  "version": "1.2.3",
                  "commit_sha": "abc123",
                  "artifact_path": "nupkgs/Hexalith.FrontComposer.Contracts.1.2.3.nupkg",
                  "checksum": "pending-checksum",
                  "symbol_artifact": "nupkgs/Hexalith.FrontComposer.Contracts.1.2.3.snupkg",
                  "sbom_component": "Hexalith.FrontComposer.Contracts",
                  "attestation_status": "approved-unsupported",
                  "publish_status": "pending"
                }
              ]
            }
            """);
        ProcessResult placeholderManifest = RunPython(root, [
            "eng/release_evidence.py",
            "verify-manifest",
            "--manifest", placeholderManifestPath,
            "--no-root",
        ]);
        placeholderManifest.ExitCode.ShouldNotBe(0);

        DirectoryInfo nullPackageTempDirectory = Directory.CreateTempSubdirectory("fc-release-null-package-");
        try {
            string nullPackageManifestPath = Path.Combine(nullPackageTempDirectory.FullName, "manifest.json");
            string nullPackageVerificationPath = Path.Combine(nullPackageTempDirectory.FullName, "verification.json");
            File.WriteAllText(nullPackageManifestPath, """
                {
                  "commit_sha": "abc123",
                  "tag": "v1.2.3",
                  "run_id": "42",
                  "workflow_ref": "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/tags/v1.2.3",
                  "sbom_hash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                  "benchmark_summary_hash": "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc",
                  "packages": [null],
                  "seal": {
                    "algorithm": "sha256",
                    "hash": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
                  }
                }
                """);
            ProcessResult nullPackageManifest = RunPython(root, [
                "eng/release_evidence.py",
                "verify-manifest",
                "--manifest", nullPackageManifestPath,
                "--no-root",
                "--output", nullPackageVerificationPath,
            ]);
            nullPackageManifest.ExitCode.ShouldBe(1);
            nullPackageManifest.Error.ShouldBeEmpty();

            using var verification = JsonDocument.Parse(File.ReadAllText(nullPackageVerificationPath));
            verification.RootElement.GetProperty("status").GetString().ShouldBe("invalid");
            verification.RootElement.GetProperty("diagnostics").EnumerateArray()
                .Select(diagnostic => diagnostic.GetString())
                .ShouldContain("package rows must be objects");
        }
        finally {
            nullPackageTempDirectory.Delete(recursive: true);
        }

        string evidenceRoot = Path.Combine(Path.GetTempPath(), $"fc-evidence-{Guid.NewGuid():N}");
        ProcessResult pathEscape = RunPython(root, [
            "eng/release_evidence.py",
            "path-check",
            "--root", evidenceRoot,
            "--name", "../outside.json",
        ]);
        pathEscape.ExitCode.ShouldNotBe(0);
        pathEscape.Error.ShouldContain("escapes approved root");
    }

    [Fact]
    public void ReleaseEvidenceScript_DetectsPostSealArtifactMutationFromRealFiles() {
        string root = RepositoryRoot();
        string tempRoot = Path.Combine(Path.GetTempPath(), $"fc-release-post-seal-{Guid.NewGuid():N}");
        try {
            RunPython(root, [
                "tests/ci-governance/stage_release_state.py",
                "publish",
                root,
                tempRoot,
            ]).ExitCode.ShouldBe(0);

            string sealedManifest = Path.Combine(tempRoot, "release-evidence", "sealed-manifest.json");
            using (JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(sealedManifest))) {
                string artifactPath = manifest.RootElement.GetProperty("packages")[0]
                    .GetProperty("artifact_path").GetString()!;
                File.WriteAllText(Path.Combine(tempRoot, artifactPath), "mutated package bytes");
            }
            string output = Path.Combine(tempRoot, "verification.json");

            ProcessResult result = RunPython(root, [
                "eng/release_evidence.py",
                "verify-manifest",
                "--root", tempRoot,
                "--graph-root", tempRoot,
                "--manifest", sealedManifest,
                "--output", output,
            ]);

            result.ExitCode.ShouldBe(1);
            File.ReadAllText(output).ShouldContain("sealed artifact checksum does not match");
        }
        finally {
            if (Directory.Exists(tempRoot)) {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ReleaseEvidenceScript_DetectsReleaseDefinitionDriftFromRealFiles() {
        string root = RepositoryRoot();
        string tempRoot = Path.Combine(Path.GetTempPath(), $"fc-release-definition-drift-{Guid.NewGuid():N}");
        try {
            RunPython(root, [
                "tests/ci-governance/stage_release_state.py",
                "publish",
                root,
                tempRoot,
            ]).ExitCode.ShouldBe(0);

            File.WriteAllText(
                Path.Combine(tempRoot, "references", "Hexalith.Builds", "Props", "Directory.Packages.props"),
                "drifted shared package catalog");

            string sealedManifest = Path.Combine(tempRoot, "release-evidence", "sealed-manifest.json");
            string output = Path.Combine(tempRoot, "verification.json");

            ProcessResult result = RunPython(root, [
                "eng/release_evidence.py",
                "verify-manifest",
                "--root", tempRoot,
                "--graph-root", tempRoot,
                "--manifest", sealedManifest,
                "--output", output,
            ]);

            result.ExitCode.ShouldBe(1);
            File.ReadAllText(output).ShouldContain("release-definition drift");
        }
        finally {
            if (Directory.Exists(tempRoot)) {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ReleaseEvidenceScript_ClassifiesReleaseReadinessFixtures() {
        string root = RepositoryRoot();
        string fixtures = Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-release-readiness-{Guid.NewGuid():N}.json");

        // CR-12-4-P156 (round-7): parse the fixture JSON and assert each required case
        // name appears as a `cases[].name` key. The prior `fixtureJson.ShouldContain(...)`
        // would pass when the substring happened to appear anywhere in the document
        // (e.g., a `context_class: "local-candidate"` enum value elsewhere) even if the
        // CASE itself was missing.
        string fixtureJson = File.ReadAllText(fixtures);
        string[] requiredCases = [
            "trusted-ready",
            "approved-fallback",
            "string-false-approval",
            "dry-run-from-dispatch",
            "missing-inventory-package",
            "skipped-tests",
            "zero-tests",
            "legacy-v2-unsigned-package",
            "legacy-v2-missing-timestamp",
            "missing-sbom",
            "checksum-mismatch",
            "unsealed-manifest",
            "pr-same-repo",
            "fork-pr",
            "local-candidate",
            "recursive-submodule-command",
            "path-leakage",
            "token-like-leakage",
            "hostile-workflow-command",
            "dry-run-side-effect-attempt",
            "stale-release-definition-fingerprint",
            "post-seal-package-mutation",
            "concurrent-same-version-run",
            "stale-fallback-approval",
            "fallback-approved-against-drifted-definition",
            "partial-helper-output",
            "rerun-review",
        ];

        using (var fixtureDoc = JsonDocument.Parse(fixtureJson)) {
            HashSet<string> caseNames = [];
            foreach (JsonElement caseElement in fixtureDoc.RootElement.GetProperty("cases").EnumerateArray()) {
                if (caseElement.TryGetProperty("name", out JsonElement nameElement) && nameElement.ValueKind == JsonValueKind.String) {
                    string? caseName = nameElement.GetString();
                    if (!string.IsNullOrWhiteSpace(caseName)) {
                        caseNames.Add(caseName);
                    }
                }
            }
            foreach (string requiredCase in requiredCases) {
                caseNames.ShouldContain(requiredCase, $"fixture '{requiredCase}' must be present as a cases[].name entry");
            }
        }

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-fixtures",
            "--fixtures", fixtures,
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(0, result.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("valid");

        JsonElement trustedReady = doc.RootElement.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "trusted-ready");
        trustedReady.GetProperty("classification").GetString().ShouldBe("ready");
        trustedReady.GetProperty("publish_authorized").GetBoolean().ShouldBeTrue();

        JsonElement localCandidate = doc.RootElement.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "local-candidate");
        localCandidate.GetProperty("context_class").GetString().ShouldBe("local-candidate");
        localCandidate.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();

        JsonElement fallback = doc.RootElement.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "approved-fallback");
        fallback.GetProperty("classification").GetString().ShouldBe("fallback-approved");
        fallback.GetProperty("publish_authorized").GetBoolean().ShouldBeTrue();

        JsonElement rerun = doc.RootElement.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "rerun-review");
        (rerun.GetProperty("next_owner_action").GetString() ?? string.Empty)
            .ShouldContain("create a fresh dispatch or new tag");

        JsonElement stringFalseApproval = doc.RootElement.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "string-false-approval");
        stringFalseApproval.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public void ReleaseEvidenceScript_WritesTypedOutputForMalformedCliBooleans() {
        string root = RepositoryRoot();
        string manifest = Path.Combine(root, "tests/ci-governance/fixtures/release-manifest-structure-valid.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-release-malformed-cli-{Guid.NewGuid():N}.json");

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", ".",
            "--manifest", manifest,
            "--output", output,
            "--from-fork", "approved",
        ]);

        result.ExitCode.ShouldBe(2);
        result.Error.ShouldContain("invalid --from-fork");
        File.Exists(output).ShouldBeTrue();
        File.ReadAllText(output).ShouldContain("helper_state must be success");
    }

    [Fact]
    public void ReleaseWorkflow_RequiresManualExactSourceCiBeforeProduction() {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        string releaseConfig = File.ReadAllText(Path.Combine(root, ".releaserc.json"));
        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(workflow);

        doc.HasTrigger("workflow_dispatch").ShouldBeTrue("release.yml must be manually dispatched.");
        workflow.ShouldContain("DISPATCH_REF");
        workflow.ShouldContain("refs/heads/main");
        workflow.ShouldContain("release_contract.py select-ci");
        workflow.ShouldContain("dependency_handoff.py verify-ci");
        workflow.ShouldContain("dependency-release-handoff-");
        workflow.ShouldContain("emit-verification-handoff");
        workflow.ShouldContain("create-release");
        workflow.ShouldContain("release-verification-handoff-");
        workflow.ShouldContain("status=completed");
        workflow.ShouldContain(".immutable == true");
        workflow.ShouldContain("(.assets | length > 0)");
        workflow.ShouldContain("--require-immutable");
        workflow.ShouldContain("materialize-release-assets");
        workflow.ShouldContain("AD-15 create-release cannot soft-defer after publication");
        workflow.ShouldContain("AD-15 cannot soft-succeed after publication when AD-13 CI handoff is unavailable");
        File.ReadAllText(Path.Combine(root, "eng/release_contract.py")).ShouldContain("conclusion");
        workflow.ShouldContain("environment: production");
        WorkflowYamlNode releaseConcurrency = doc.Root.GetRequiredProperty("concurrency");
        releaseConcurrency.TryGetScalar("group", out string? concurrencyGroup).ShouldBeTrue();
        concurrencyGroup.ShouldBe("release-production");
        releaseConcurrency.TryGetScalar("cancel-in-progress", out string? cancelInProgress).ShouldBeTrue();
        cancelInProgress.ShouldBe("false");
        doc.HasTrigger("push").ShouldBeFalse("release.yml must not trigger on push.");
        doc.HasTrigger("workflow_run").ShouldBeFalse("release.yml must not trigger on workflow_run.");
        workflow.ShouldNotContain("HEXALITH_RELEASE_PUBLISH_ENABLED");

        releaseConfig.ShouldContain("\"branches\": [\"main\"]");
        releaseConfig.ShouldContain("\"tagFormat\": \"v${version}\"");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py restore --version ${nextRelease.version}");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py verify-prepared --version ${nextRelease.version}");
        releaseConfig.ShouldContain("python3 eng/release_prepublish.py publish --version ${nextRelease.version}");
        releaseConfig.ShouldContain("@semantic-release/github");
        releaseConfig.ShouldNotContain("\"@semantic-release/git\"");
        releaseConfig.ShouldNotContain("\"@semantic-release/changelog\"");
        releaseConfig.ShouldNotContain("pack_release_packages.py");
        releaseConfig.ShouldNotContain("dotnet nuget push");
        releaseConfig.ShouldNotContain("--skip-duplicate");
        releaseConfig.ShouldNotContain("RELEASE_DRY_RUN");
        releaseConfig.ShouldNotContain("gh attestation");
        releaseConfig.IndexOf("release_prepublish.py restore", StringComparison.Ordinal).ShouldBeLessThan(
            releaseConfig.IndexOf("release_prepublish.py publish", StringComparison.Ordinal));
    }

    [Fact]
    public void ReleaseWorkflow_UsesProtectedEnvironmentApprovalWithoutIssueReservation()
    {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        string publisher = File.ReadAllText(Path.Combine(root, ".github/workflows/release-publish.yml"));
        string prepareCandidateJob = ExtractJobBlock(workflow, "prepare-candidate");
        string releaseJob = ExtractJobBlock(workflow, "release");

        prepareCandidateJob.ShouldContain("environment: production");
        publisher.ShouldContain("environment: production");
        releaseJob.ShouldContain("uses: ./.github/workflows/release-publish.yml");
        publisher.ShouldNotContain("release-authority-issue-url:");
    }

    [Fact]
    public void ReleaseWorkflow_PinsTrustedPublisherAndPublicationFreezeContract() {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        string publisher = File.ReadAllText(Path.Combine(root, ".github/workflows/release-publish.yml"));
        Match actionPin = Regex.Match(publisher,
            @"uses: Hexalith/Hexalith\.Builds/Github/prepare-domain-release@(?<sha>[0-9a-f]{40})\b");
        actionPin.Success.ShouldBeTrue("the caller-owned publisher must pin the Builds preparation action");
        string buildsRoot = Path.Combine(root, "references", "Hexalith.Builds");
        if (!File.Exists(Path.Combine(buildsRoot, "Github", "prepare-domain-release", "action.yml"))) {
            buildsRoot = Path.Combine(root, "..", "Hexalith.Builds");
        }
        ProcessResult shown = RunProcess(buildsRoot, "git", [
            "show", $"{actionPin.Groups["sha"].Value}:Github/prepare-domain-release/action.yml",
        ]);
        shown.ExitCode.ShouldBe(0, shown.Error);
        string action = shown.Output.Replace("\r\n", "\n", StringComparison.Ordinal);
        action.ShouldContain("HEXALITH_RELEASE_PUBLISH_ENABLED: ${{ inputs.publication-flag }}");
        action.ShouldContain("if [ \"${HEXALITH_RELEASE_PUBLISH_ENABLED-}\" != \"true\" ]; then");
        action.ShouldContain("echo \"publish-enabled=false\" >> \"$GITHUB_OUTPUT\"");
        publisher.ShouldContain("publication-flag: ${{ vars.HEXALITH_RELEASE_PUBLISH_ENABLED }}");
        publisher.ShouldContain("if: steps.prepare.outputs.publish-enabled == 'true'");
        publisher.ShouldContain("uses: NuGet/login@8d196754b4036150537f80ac539e15c2f1028841");
        publisher.ShouldContain("run: npx semantic-release");
        publisher.ShouldContain("id-token: write");
        workflow.ShouldContain("uses: ./.github/workflows/release-publish.yml");
    }

    [Fact]
    public void ReleaseWorkflow_RetiresFreezeOnlyThroughOperatorProductionMigration() {
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        string normalized = workflow.Replace("\r\n", "\n", StringComparison.Ordinal);

        normalized.ShouldNotContain("freeze-guard:");
        normalized.ShouldNotContain("HEXALITH_RELEASE_PUBLISH_ENABLED");
        normalized.ShouldContain("workflow_dispatch:");
        normalized.ShouldContain("environment: production");
        normalized.ShouldContain("uses: ./.github/workflows/release-publish.yml");
        normalized.ShouldContain("Revalidate current main before using protected credentials");
        normalized.ShouldContain("No releasable commits were found");
        normalized.ShouldContain("Require a non-draft release tag resolving to the dispatched SHA");
    }

    [Fact]
    public void Workflows_HaveNoPublishPathOutsideGatedReleaseWorkflow() {
        // The former REL-4 caller-side freeze is historical. The pinned Builds preparation
        // action now gates publication in release-publish.yml. Scan both workflow extensions
        // to ensure release.yml remains the only caller of that protected publisher.
        string root = RepositoryRoot();
        string workflowsDir = Path.Combine(root, ".github/workflows");
        foreach (string workflowPath in Directory.EnumerateFiles(workflowsDir, "*.yml")
                     .Concat(Directory.EnumerateFiles(workflowsDir, "*.yaml"))) {
            string name = Path.GetFileName(workflowPath);
            string executable = StripYamlComments(File.ReadAllText(workflowPath));

            if (name == "release.yml") {
                executable.ShouldContain(
                    "release-publish.yml",
                    customMessage: "release.yml must delegate publication to release-publish.yml.");
            }
            else if (name != "release-publish.yml") {
                executable.ShouldNotContain(
                    "release-publish.yml",
                    customMessage: $"{name} must not reference the publish workflow.");
            }

            if (name == "release-publish.yml") {
                executable.ShouldContain("run: npx semantic-release");
                executable.ShouldContain("environment: production");
            }
            else {
                executable.ShouldNotContain("npx semantic-release");
            }
            executable.ShouldNotContain(
                "dotnet nuget push",
                customMessage: $"{name} must not push packages directly; publication happens only through the gated release.yml delegation.");
        }
    }

    private static string ExtractReleaseJobCondition(string normalizedWorkflow) {
        int releaseJob = normalizedWorkflow.IndexOf("\n  release:\n", StringComparison.Ordinal);
        releaseJob.ShouldBeGreaterThanOrEqualTo(0, "release.yml must define a release job.");
        int conditionStart = normalizedWorkflow.IndexOf("if: >-", releaseJob, StringComparison.Ordinal);
        conditionStart.ShouldBeGreaterThanOrEqualTo(0, "the release job must carry a multi-line if: condition.");
        int conditionEnd = normalizedWorkflow.IndexOf("permissions:", conditionStart, StringComparison.Ordinal);
        conditionEnd.ShouldBeGreaterThanOrEqualTo(0, "the release job condition must precede its permissions block.");
        return normalizedWorkflow[conditionStart..conditionEnd];
    }

    [Fact]
    public void ReleaseEvidenceWorkflow_IndependentlyVerifiesPublishedArtifacts() {
        // REL-3 (2026-07-18): the FR24 evidence chain moved into the pre-publication
        // orchestrator (eng/release_prepublish.py, via .releaserc.json), which packs once,
        // seals, and classifies with --require-publishable BEFORE any publication
        // side effect and attaches the durable evidence at initial GitHub Release creation
        // (AC12). The supplemental workflow is now the INDEPENDENT verifier: it downloads
        // the published GitHub Release assets and the published NuGet bytes, verifies
        // NuGet.org repository signatures, and compares the package payload with the
        // sealed candidate (AC13). It runs on Release completion regardless of
        // conclusion (AC19) and records partial-publication incidents (AC14). It must not
        // rebuild, repack, sign, classify, or attest — reconstructed evidence can never
        // establish the identity of published bytes (the v3.2.1/v3.2.2 lesson).
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml"));
        string releaseConfig = File.ReadAllText(Path.Combine(root, ".releaserc.json"));
        string executable = StripYamlComments(workflow);

        WorkflowYamlDocument workflowDoc = WorkflowYamlDocument.Parse(workflow);
        workflowDoc.TryGetTriggerConfig("workflow_run", out WorkflowYamlNode workflowRunConfig).ShouldBeTrue();
        workflowRunConfig.GetRequiredProperty("workflows").GetSequenceScalars().ShouldContain("Release");
        workflowRunConfig.GetRequiredProperty("types").GetSequenceScalars().ShouldContain("completed");
        executable.ShouldNotContain("github.event.workflow_run.conclusion == 'success'");
        workflow.ShouldContain("release_disposition.py classify");
        workflow.ShouldContain("ref: ${{ steps.disposition.outputs.candidate }}");
        workflow.ShouldNotContain("ref: ${{ github.event.workflow_run.head_sha }}");

        string dispositionHelper = File.ReadAllText(Path.Combine(root, "eng/release_disposition.py"));
        dispositionHelper.ShouldContain("no-releasable-commits");
        dispositionHelper.ShouldContain("rejected-before-publication");
        dispositionHelper.ShouldContain("governed-publication-attempt");
        dispositionHelper.ShouldContain("release / publish");

        // AC13: independent download + verification of the published bytes.
        executable.ShouldContain("gh release download");
        executable.ShouldContain("api.nuget.org/v3-flatcontainer");
        executable.ShouldContain("dotnet nuget verify");
        executable.ShouldContain("release_evidence.py verify-manifest");
        executable.ShouldContain("release_evidence.py partial-publish-incident");
        workflow.ShouldContain("published-byte-comparison.json");
        workflow.ShouldContain("ledger-record.json");

        // AC12 negative: the durable evidence chain must be present on the release itself;
        // a short-retention Actions artifact alone fails the criterion.
        workflow.ShouldContain("sealed-manifest.json");
        workflow.ShouldContain("release-readiness.json");
        workflow.ShouldContain("published-repository-signatures.txt");
        workflow.ShouldContain("published-repository-signatures.json");

        // No reconstruction: the verifier must not re-run any part of the evidence
        // production chain the pre-publication orchestrator owns.
        executable.ShouldNotContain("pack-release-packages.py");
        executable.ShouldNotContain("pack_release_packages.py");
        executable.ShouldNotContain("dotnet build");
        executable.ShouldNotContain("dotnet nuget sign");
        executable.ShouldNotContain("attest-build-provenance");
        executable.ShouldNotContain("CycloneDX");
        executable.ShouldNotContain("llm_benchmark.py");
        executable.ShouldNotContain("release_evidence.py prepare-manifest");
        executable.ShouldNotContain("release_evidence.py seal-manifest");
        executable.ShouldNotContain("release_evidence.py classify-release");
        executable.ShouldNotContain("--require-publishable");

        // Read-only lane: no release-mutation permissions or paths, no dispatch/dry-run,
        // no best-effort suppression.
        workflow.ShouldContain("permissions:");
        workflow.ShouldContain("contents: read");
        workflow.ShouldNotContain("contents: write");
        workflow.ShouldNotContain("attestations: write");
        workflow.ShouldNotContain("id-token: write");
        executable.ShouldNotContain("gh release upload");
        workflow.ShouldNotContain("workflow_dispatch:");
        workflow.ShouldNotContain("RELEASE_DRY_RUN");
        workflow.ShouldNotContain("|| true");
        WorkflowContinueOnErrorMatcher.MayContinueOnError(workflow).ShouldBeFalse();

        // Fail-closed forensic artifact upload + root-only submodule init (also enforced
        // by Workflows_UseRootLevelSubmodulesOnly).
        workflow.ShouldContain("Upload verification evidence artifact");
        workflow.ShouldContain("verification-evidence/**");
        workflow.ShouldContain("if-no-files-found: error");
        workflow.ShouldContain("submodules: false");
        workflow.ShouldContain("Initialize exact root-declared dependencies");

        workflow.ShouldContain("frontcomposer.release-run-disposition.v2");
        workflow.ShouldContain("release-verification-handoff-");
        workflow.ShouldContain("dependency_handoff.py verify-release");
        dispositionHelper.ShouldContain("emit-verification-handoff");
        workflow.ShouldContain("prepared-candidate.json");
        workflow.ShouldContain("GitHub Release tag does not resolve to the dispatched source SHA");
        releaseConfig.ShouldNotContain("classify-release");
        releaseConfig.ShouldNotContain("CycloneDX");

        // Runtime proof: completed release / publish topology must classify as governed.
        string sha = new string('a', 40);
        string workRoot = Path.Combine(Path.GetTempPath(), $"fc-disposition-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workRoot);
        try {
            string runPath = Path.Combine(workRoot, "upstream-run.json");
            string jobsPath = Path.Combine(workRoot, "upstream-jobs.json");
            string outputPath = Path.Combine(workRoot, "release-disposition.json");
            string handoffPath = Path.Combine(workRoot, "release-verification-handoff.json");
            File.Copy(Path.Combine(root, "tests/ci-governance/fixtures/release-verification-handoff-valid.json"), handoffPath);
            File.WriteAllText(runPath, $$"""
            {
              "id": 42,
              "run_attempt": 1,
              "event": "workflow_dispatch",
              "status": "completed",
              "conclusion": "success",
              "head_branch": "main",
              "head_sha": "{{sha}}",
              "path": ".github/workflows/release.yml",
              "repository": {"full_name": "Hexalith/Hexalith.FrontComposer"}
            }
            """);
            File.WriteAllText(jobsPath, $$"""
            {
              "total_count": 7,
              "jobs": [
                {"name":"verify-source","status":"completed","conclusion":"success"},
                {"name":"plan-release","status":"completed","conclusion":"success"},
                {"name":"prepare-candidate","status":"completed","conclusion":"success"},
                {"name":"release","status":"completed","conclusion":"success"},
                {"name":"release / publish","status":"completed","conclusion":"success"},
                {"name":"verify-publication","status":"completed","conclusion":"success"},
                {"name":"emit-verification-handoff","status":"completed","conclusion":"success"}
              ]
            }
            """);
            ProcessResult disposition = RunPython(root, [
                "eng/release_disposition.py",
                "classify",
                "--run", runPath,
                "--jobs", jobsPath,
                "--expected-run-id", "42",
                "--expected-run-attempt", "1",
                "--expected-conclusion", "success",
                "--expected-head-sha", sha,
                "--ad15-handoff", handoffPath,
                "--output", outputPath,
            ]);
            disposition.ExitCode.ShouldBe(0, disposition.Error);
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(outputPath));
            doc.RootElement.GetProperty("governed_attempt").GetBoolean().ShouldBeTrue();
            doc.RootElement.GetProperty("status").GetString().ShouldBe("governed-publication-attempt");
        }
        finally {
            Directory.Delete(workRoot, recursive: true);
        }
    }

    [Fact]
    public void ReleaseEvidenceWorkflow_MissingPublicationFailsGovernedAttemptClosed() {
        string root = RepositoryRoot();
        string workflow = StripYamlComments(
            File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml")));

        workflow.ShouldContain("if ! gh api \"repos/${GITHUB_REPOSITORY}/releases/tags/${RELEASE_TAG}\"");
        workflow.ShouldContain("A governed publication attempt produced no GitHub Release");
        workflow.ShouldContain("partial-publish-incident.json");
        workflow.ShouldContain("exit 1");
    }

    [Fact]
    public void ReleaseEvidenceWorkflow_TagResolverRequiresExactDispatchedSha() {
        string root = RepositoryRoot();
        string workflow = StripYamlComments(File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml")));
        workflow.ShouldContain("git/ref/tags/${RELEASE_TAG}");
        workflow.ShouldContain("object_type");
        workflow.ShouldContain("object_sha");
        workflow.ShouldContain("[ \"$object_sha\" != \"$EXPECTED_SHA\" ]");
        workflow.ShouldContain("failed_phase:$phase");
    }

    [Fact]
    public void ReleaseEvidenceScript_EmitsApprovalMatrixAndPackageSetFingerprint() {
        // CR-12-4-D7 (round-5): the AC26 approval matrix must be a machine-readable
        // top-level field of the classify-release output. CR-12-4-D8 (round-5): the
        // separate `package_set_fingerprint` field lets consumers tell "package set
        // changed" apart from generic release-definition drift.
        string root = RepositoryRoot();
        string fixtures = Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-classify-fixtures-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-fixtures",
            "--fixtures", fixtures,
            "--root", root,
            "--output", output,
        ]);
        result.ExitCode.ShouldBe(0);
        // Classify a single trusted-ready case via classify-release to inspect the
        // top-level payload that the workflow gates publish on.
        string evidence = Path.Combine(Path.GetTempPath(), $"fc-classify-trusted-{Guid.NewGuid():N}.json");
        string trusted = """
        {
          "approval": {"approved": true, "approver": "release-owner", "mechanism": "workflow_dispatch"},
          "attestation": {"status": "attested"},
          "checks": {
            "checksums_status": "valid", "concurrent_same_version": false,
            "dry_run_side_effect_attempt": false, "helper_state": "success",
            "inventory_status": "valid", "paths_status": "normalized",
            "post_seal_artifact_mutation": false, "recursive_submodule_command": false,
            "redaction_status": "passed", "release_definition_drift": false,
            "sbom_status": "present", "semantic_release_state": "matches",
            "test_count": 42, "test_status": "passed", "trx_present": true
          },
          "context": {
            "dry_run": false, "event_name": "workflow_dispatch", "from_fork": false,
            "partial_publish_state": "none", "ref": "refs/heads/main",
            "ref_protected": true, "run_attempt": 1
          },
          "manifest": {}
        }
        """;
        File.WriteAllText(evidence, trusted);
        string decisionPath = Path.Combine(Path.GetTempPath(), $"fc-decision-{Guid.NewGuid():N}.json");
        ProcessResult classify = RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", root,
            "--evidence", evidence,
            "--output", decisionPath,
        ]);
        // CR-12-4-P138 (round-6): expect either 0 (rejected unconditionally because
        // manifest is empty → `blocked`) or 1 (require-publishable rejection). Exit-2
        // would indicate a helper crash before the readiness JSON is written and the
        // test must NOT silently accept that. The prior assertion `File.Exists` alone
        // could pass even when classifier crashed before writing.
        classify.ExitCode.ShouldBeOneOf(0, 1);
        File.Exists(decisionPath).ShouldBeTrue();
        using var decision = JsonDocument.Parse(File.ReadAllText(decisionPath));
        JsonElement root_el = decision.RootElement;
        root_el.TryGetProperty("approval_matrix", out JsonElement matrix).ShouldBeTrue();
        matrix.ValueKind.ShouldBe(JsonValueKind.Array);
        matrix.GetArrayLength().ShouldBe(7);
        // Each row must carry the AC26-required fields plus the round-6 gate_id and
        // fallback_action additions (CR-12-4-P136/P140).
        foreach (JsonElement row in matrix.EnumerateArray()) {
            row.TryGetProperty("action", out _).ShouldBeTrue();
            row.TryGetProperty("gate_id", out _).ShouldBeTrue();
            row.TryGetProperty("owner", out _).ShouldBeTrue();
            row.TryGetProperty("mechanism", out _).ShouldBeTrue();
            row.TryGetProperty("evidence", out _).ShouldBeTrue();
            row.TryGetProperty("effect", out JsonElement effect).ShouldBeTrue();
            // Effect vocabulary must be one of the normalized set; old
            // `blocking-with-approved-unsupported-fallback` is gone (P140).
            effect.GetString().ShouldBeOneOf("blocking", "blocking-with-fallback", "fallback");
            row.TryGetProperty("fallback_action", out _).ShouldBeTrue();
            // CR-12-4-P179 (round-7): structured mechanism_inputs per row.
            row.TryGetProperty("mechanism_inputs", out JsonElement mechInputs).ShouldBeTrue();
            mechInputs.ValueKind.ShouldBe(JsonValueKind.Array);
            mechInputs.GetArrayLength().ShouldBeGreaterThan(0);
        }
        root_el.TryGetProperty("package_set_fingerprint", out JsonElement packageSet).ShouldBeTrue();
        // CR-12-4-P182 (round-7): the field may serialize to JSON null when the inventory
        // file is absent on disk; `.GetString()` on a JSON null raises
        // InvalidOperationException with a confusing error. Assert the value kind
        // explicitly first so the test produces a clean failure.
        packageSet.ValueKind.ShouldBeOneOf(JsonValueKind.String, JsonValueKind.Null);
        if (packageSet.ValueKind == JsonValueKind.String) {
            packageSet.GetString().ShouldNotBeNullOrEmpty();
        }
    }

    [Fact]
    public void ReleaseEvidenceScript_TestResults_FailsClosedOnTrxFailedCounter() {
        // CR-12-4-P92 (round-5): TRX `failed`/`error`/`aborted`/`timeout` counters now
        // fail closed. Previously only `executed <= 0` blocked, so a run with
        // `executed=100, failed=100` classified as `valid` and bypassed AC3.
        string root = RepositoryRoot();
        string trxDir = Path.Combine(Path.GetTempPath(), $"fc-trx-failed-{Guid.NewGuid():N}");
        Directory.CreateDirectory(trxDir);
        string trxBody = """
        <?xml version="1.0" encoding="UTF-8"?>
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <ResultSummary>
            <Counters total="3" executed="3" passed="2" failed="1" error="0" aborted="0" timeout="0" />
          </ResultSummary>
        </TestRun>
        """;
        File.WriteAllText(Path.Combine(trxDir, "release-results.trx"), trxBody);
        string output = Path.Combine(Path.GetTempPath(), $"fc-test-results-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "test-results",
            "--results-dir", trxDir,
            "--output", output,
        ]);
        result.ExitCode.ShouldNotBe(0);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("invalid");
        string diagnostics = doc.RootElement.GetProperty("diagnostics").ToString();
        diagnostics.ShouldContain("failed test");
    }

    [Theory]
    [InlineData("error", 1, 0, 0, "error test")]
    [InlineData("aborted", 0, 1, 0, "aborted test")]
    [InlineData("timeout", 0, 0, 1, "timed-out test")]
    public void ReleaseEvidenceScript_TestResults_FailsClosedOnTrxNonFailedCounters(
        string label, int errorCount, int abortedCount, int timeoutCount, string expectedDiag) {
        // CR-12-4-P176 (round-7): the prior `..._FailsClosedOnTrxFailedCounter` covered
        // only the `failed=1` axis. Lock the round-5 P92 contract for every other
        // counter that AC3 expects to fail closed (`error`/`aborted`/`timeout`).
        string root = RepositoryRoot();
        string trxDir = Path.Combine(Path.GetTempPath(), $"fc-trx-{label}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(trxDir);
        string trxBody = $$"""
        <?xml version="1.0" encoding="UTF-8"?>
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <ResultSummary>
            <Counters total="3" executed="3" passed="2" failed="0" error="{{errorCount}}" aborted="{{abortedCount}}" timeout="{{timeoutCount}}" />
          </ResultSummary>
        </TestRun>
        """;
        File.WriteAllText(Path.Combine(trxDir, "release-results.trx"), trxBody);
        string output = Path.Combine(Path.GetTempPath(), $"fc-test-results-{label}-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "test-results",
            "--results-dir", trxDir,
            "--output", output,
        ]);
        result.ExitCode.ShouldNotBe(0);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("invalid");
        string diagnostics = doc.RootElement.GetProperty("diagnostics").ToString();
        diagnostics.ShouldContain(expectedDiag);
        // CR-12-4-P167 (round-7): the typed per-category counter fields are now part
        // of the contract.
        doc.RootElement.GetProperty("error_count").GetInt32().ShouldBe(errorCount);
        doc.RootElement.GetProperty("aborted_count").GetInt32().ShouldBe(abortedCount);
        doc.RootElement.GetProperty("timeout_count").GetInt32().ShouldBe(timeoutCount);
    }

    [Fact]
    public void ReleaseEvidenceScript_TestResults_FailsClosedOnSkippedTests() {
        // CR-12-4-P226 (round-9, BH-037): lock the round-8 P196 skipped-test contract.
        // A TRX with executed < total (e.g., executed=50, total=100) used to classify
        // `test_status: passed` and `test_count: 50` because the per-counter gates only
        // checked failed/error/aborted/timeout. P196 added a typed diagnostic that
        // surfaces the skip count and folds it into blocking. A regression that drops
        // the executed-vs-total comparison would otherwise slip past CI.
        string root = RepositoryRoot();
        string trxDir = Path.Combine(Path.GetTempPath(), $"fc-trx-skipped-{Guid.NewGuid():N}");
        Directory.CreateDirectory(trxDir);
        const string trxBody = """
        <?xml version="1.0" encoding="UTF-8"?>
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <ResultSummary>
            <Counters total="100" executed="50" passed="50" failed="0" error="0" aborted="0" timeout="0" />
          </ResultSummary>
        </TestRun>
        """;
        File.WriteAllText(Path.Combine(trxDir, "release-results.trx"), trxBody);
        string output = Path.Combine(Path.GetTempPath(), $"fc-test-results-skipped-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "test-results",
            "--results-dir", trxDir,
            "--output", output,
        ]);
        result.ExitCode.ShouldNotBe(0);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("status").GetString().ShouldBe("invalid");
        string diagnostics = doc.RootElement.GetProperty("diagnostics").ToString();
        diagnostics.ShouldContain("skipped");
    }

    [Fact]
    public void ReleaseEvidenceScript_SealAndVerifyManifest_RoundTripsCleanly() {
        string root = RepositoryRoot();
        string tempRoot = Path.Combine(Path.GetTempPath(), $"fc-seal-roundtrip-{Guid.NewGuid():N}");
        try {
            RunPython(root, [
                "tests/ci-governance/stage_release_state.py",
                "publish",
                root,
                tempRoot,
            ]).ExitCode.ShouldBe(0);

            string preManifest = Path.Combine(tempRoot, "pre-manifest.json");
            string sealedManifest = Path.Combine(tempRoot, "release-evidence", "sealed-manifest.json");
            string output = Path.Combine(tempRoot, "verification.json");
            Dictionary<string, JsonElement> unsealed = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                File.ReadAllText(sealedManifest))!;
            unsealed.Remove("seal");
            File.WriteAllText(preManifest, JsonSerializer.Serialize(unsealed));

            RunPython(root, [
                "eng/release_evidence.py",
                "seal-manifest",
                "--manifest", preManifest,
                "--output", sealedManifest,
            ]).ExitCode.ShouldBe(0);

            ProcessResult result = RunPython(root, [
                "eng/release_evidence.py",
                "verify-manifest",
                "--root", tempRoot,
                "--graph-root", tempRoot,
                "--manifest", sealedManifest,
                "--output", output,
            ]);

            result.ExitCode.ShouldBe(0, $"verify-manifest must succeed for a clean round-trip; got: {File.ReadAllText(output)}");
            using var verification = JsonDocument.Parse(File.ReadAllText(output));
            verification.RootElement.GetProperty("status").GetString().ShouldBe("valid");
        }
        finally {
            if (Directory.Exists(tempRoot)) {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ReleaseEvidenceScript_FallbackComplete_RejectsMalformedDigest() {
        // CR-12-4-P108 (round-5): fallback `approved_against_fingerprints_sha256` must be
        // a well-formed 64-char hex sha256 string. A malformed value now produces a
        // typed `malformed-fallback-digest` reason instead of the generic "drifted
        // release definition" message.
        string root = RepositoryRoot();
        string fixtures = Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-classify-malformed-{Guid.NewGuid():N}.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-fixtures",
            "--fixtures", fixtures,
            "--root", root,
            "--output", output,
        ]);
        result.ExitCode.ShouldBe(0);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        JsonElement results = doc.RootElement.GetProperty("results");
        bool foundCase = false;
        foreach (JsonElement c in results.EnumerateArray()) {
            if (c.GetProperty("name").GetString() == "fallback-malformed-digest") {
                foundCase = true;
                c.GetProperty("classification").GetString().ShouldBe("blocked");
                c.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
            }
        }
        foundCase.ShouldBeTrue("fixture `fallback-malformed-digest` is required for CR-12-4-P108 coverage");
    }

    [Fact]
    public void ReleaseEvidenceScript_ClassifyRelease_FailsClosedOnConcurrencyGuardDiagnostics() {
        // CR-12-4-P225 (round-9, BH-006/BH-034/EC-30): the prior assertion
        // `ExitCode.ShouldBe(0)` did not exercise `--require-publishable`, so the exit
        // code was 0 unconditionally regardless of authorization. Add the flag and
        // assert exit 1 so a regression that drops the concurrency-probe-diagnostic
        // injection into `checks` would fail this test at the exit-code level (the
        // prior JSON-level `publish_authorized=false` assertion alone could pass even
        // if the helper returned `blocked` for a different reason).
        string root = RepositoryRoot();
        string fixtures = Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json");
        using var fixtureDoc = JsonDocument.Parse(File.ReadAllText(fixtures));
        string evidencePath = Path.Combine(Path.GetTempPath(), $"fc-classify-concurrency-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-classify-concurrency-out-{Guid.NewGuid():N}.json");
        File.WriteAllText(evidencePath, fixtureDoc.RootElement.GetProperty("base_evidence").GetRawText());

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", root,
            "--evidence", evidencePath,
            "--concurrency-guard", Path.Combine(Path.GetTempPath(), $"missing-guard-{Guid.NewGuid():N}.json"),
            "--require-publishable",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(1, result.Error);
        using var decision = JsonDocument.Parse(File.ReadAllText(output));
        decision.RootElement.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
        string blocking = string.Join('\n', decision.RootElement.GetProperty("grouped_reasons").GetProperty("blocking").EnumerateArray().Select(r => r.GetString()));
        blocking.ShouldContain("concurrency-probe");
    }

    [Fact]
    public void ReleaseEvidenceScript_DirectEvidenceMalformedSectionsFailClosed() {
        string root = RepositoryRoot();
        string evidence = Path.Combine(Path.GetTempPath(), $"fc-classify-malformed-sections-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-classify-malformed-sections-out-{Guid.NewGuid():N}.json");
        File.WriteAllText(evidence, """
        {
          "approval": true,
          "attestation": [],
          "checks": {
            "checksums_status": "valid",
            "concurrent_same_version": false,
            "dry_run_side_effect_attempt": false,
            "helper_state": "success",
            "inventory_status": "valid",
            "paths_status": "normalized",
            "post_seal_artifact_mutation": false,
            "recursive_submodule_command": false,
            "redaction_status": "passed",
            "release_definition_drift": false,
            "sbom_status": "present",
            "semantic_release_state": "matches",
            "test_count": "unknown",
            "test_status": "passed",
            "trx_present": true
          },
          "context": {
            "dry_run": false,
            "event_name": "workflow_dispatch",
            "from_fork": false,
            "partial_publish_state": "none",
            "ref": "refs/heads/main",
            "ref_protected": true,
            "run_attempt": 1
          },
          "manifest": {}
        }
        """);

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", root,
            "--evidence", evidence,
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(0, result.Error);
        using var decision = JsonDocument.Parse(File.ReadAllText(output));
        decision.RootElement.GetProperty("classification").GetString().ShouldBe("blocked");
        decision.RootElement.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
        AssertMalformedSectionBlockingReasons(decision.RootElement);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void MalformedSectionReasonsOutsideBlockingAreRejected(int misplaced)
    {
        string[] required =
        [
            "evidence: approval section must be an object",
            "evidence: attestation section must be an object",
            "evidence: test_count must be numeric; actual=unknown",
        ];

        AssertMalformedSectionBlockingReasons(Decision(required, []));
        JsonElement withoutOneBlocker = Decision(
            [.. required.Select((reason, index) => index == misplaced ? reason + " (advisory copy)" : reason)],
            [required[misplaced]]);

        Should.Throw<ShouldAssertException>(() => AssertMalformedSectionBlockingReasons(withoutOneBlocker))
            .Message.ShouldContain(required[misplaced]);

        static JsonElement Decision(string[] blocking, string[] fallback)
            => JsonSerializer.SerializeToElement(new Dictionary<string, Dictionary<string, string[]>>
            {
                ["grouped_reasons"] = new() { ["blocking"] = blocking, ["fallback"] = fallback },
            });
    }

    private static void AssertMalformedSectionBlockingReasons(JsonElement decision)
    {
        string?[] blocking = [.. decision.GetProperty("grouped_reasons").GetProperty("blocking")
            .EnumerateArray().Select(static reason => reason.GetString())];
        blocking.ShouldContain("evidence: approval section must be an object");
        blocking.ShouldContain("evidence: attestation section must be an object");
        blocking.ShouldContain("evidence: test_count must be numeric; actual=unknown");
    }

    [Fact]
    public void ReleaseEvidenceScript_ClassifyRelease_DryRunCleanExit_LocalCandidate_HealthyCarveOut_ReturnsExit0() {
        // CR-12-4-P252 (round-11): fixture-level coverage of the healthy carve-out
        // CLASSIFICATION (ready / publish_authorized=false) via `classify-fixtures`,
        // which calls `classify_release_payload` directly with verify_drift=False —
        // it does NOT traverse the CLI `--dry-run-clean-exit` exit gate itself
        // (review VG-1, 2026-07-18). The exit-code contract of that gate is pinned
        // by `ReleaseModelGovernanceTests.ClassifyRelease_HealthyDryRunEvidence_
        // CleanExitGate_ReturnsExit0`, which runs the real CLI over a hermetically
        // staged healthy evidence set.
        string root = RepositoryRoot();
        string fixturesPath = Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json");

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-fixtures",
            "--root", root,
            "--fixtures", fixturesPath,
        ]);

        // classify-fixtures returns exit 0 only when every case's expected_*
        // matches actual. The `dry-run-from-dispatch` and `local-candidate` cases
        // both expect `classification=ready` with `publish_authorized=false` —
        // exercising the carve-out arm. The `local-candidate-not-dry-run` case
        // (added by CR-12-4-P253) expects `classification=blocked`, exercising the
        // negative path. The `dry-run-from-dispatch-fallback-approved` case (added
        // by CR-12-4-P264) expects `classification=fallback-approved`, exercising
        // the second carve-out arm.
        result.ExitCode.ShouldBe(0, result.Error);
    }

    [Fact]
    public void ReleaseEvidenceScript_ClassifyRelease_DryRunCleanExit_RealBlocker_ReturnsExit1() {
        // CR-12-4-P252 (round-11): non-carve-out case must fail-loud at exit-code level
        // so a regression that broadens the allowlist is caught. Dry-run flag is true
        // but an additional blocker (zero tests) means the carve-out's `len(blocking)==1`
        // guard does not fire — classification stays blocked, gate exits 1.
        string root = RepositoryRoot();
        string evidence = Path.Combine(Path.GetTempPath(), $"fc-classify-carveout-block-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-classify-carveout-block-out-{Guid.NewGuid():N}.json");
        string fixtureContent = File.ReadAllText(Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json"));
        using var fixtureDoc = JsonDocument.Parse(fixtureContent);
        string baseText = fixtureDoc.RootElement.GetProperty("base_evidence").GetRawText();
        // Set dry_run=true AND test_count=0 to introduce a real blocker beyond the candidate blocker.
        string mutated = baseText
            .Replace("\"dry_run\": false", "\"dry_run\": true")
            .Replace("\"test_count\": 42", "\"test_count\": 0");
        File.WriteAllText(evidence, mutated);

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", root,
            "--evidence", evidence,
            "--require-publishable",
            "--dry-run-clean-exit",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(1, result.Error);
        using var decision = JsonDocument.Parse(File.ReadAllText(output));
        decision.RootElement.GetProperty("classification").GetString().ShouldBe("blocked");
        decision.RootElement.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public void ReleaseBudgetSkippedMarker_HasRequiredShape() {
        // CR-12-4-P252 (round-11): assert the typed `release-budget-skipped.json`
        // marker contract shape. The marker is emitted by `.github/workflows/release.yml`
        // when `RELEASE_STARTED_AT` is empty (CR-12-4-P239 round-10 / P250 round-11);
        // it satisfies AC19's "explicitly marked unavailable" requirement. The
        // workflow uses a `python3 -c` one-liner — verify the same logic produces
        // a marker with the four required keys plus `decision_contract`.
        string markerPath = Path.Combine(Path.GetTempPath(), $"fc-budget-skipped-{Guid.NewGuid():N}.json");
        try {
            var psi = new System.Diagnostics.ProcessStartInfo {
                FileName = "python3",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(
                "import datetime as dt, json, sys; " +
                "data = {'decision_contract': 'frontcomposer.release-budget-skipped.v1', " +
                "'classification': 'budget-unavailable', " +
                "'reason': 'RELEASE_STARTED_AT empty; release-budget monitor cannot compute elapsed minutes', " +
                "'skipped_at': dt.datetime.now(dt.timezone.utc).isoformat()}; " +
                $"open(r'{markerPath}', 'w', encoding='utf-8').write(json.dumps(data, sort_keys=True, separators=(',', ':')) + '\\n')"
            );
            using System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi)!;
            proc.WaitForExit();
            proc.ExitCode.ShouldBe(0, proc.StandardError.ReadToEnd());
            string content = File.ReadAllText(markerPath);
            using var marker = JsonDocument.Parse(content);
            marker.RootElement.GetProperty("decision_contract").GetString().ShouldBe("frontcomposer.release-budget-skipped.v1");
            marker.RootElement.GetProperty("classification").GetString().ShouldBe("budget-unavailable");
            string reason = marker.RootElement.GetProperty("reason").GetString() ?? string.Empty;
            reason.ShouldContain("RELEASE_STARTED_AT empty");
            marker.RootElement.TryGetProperty("skipped_at", out JsonElement skippedAt).ShouldBeTrue();
            skippedAt.GetString().ShouldNotBeNullOrEmpty();
        }
        finally {
            if (File.Exists(markerPath)) {
                File.Delete(markerPath);
            }
        }
    }

    [Fact]
    public void ReleaseEvidenceScript_ReleaseBudgetUsesManifestTagWhenAppending() {
        string root = RepositoryRoot();
        string manifest = Path.Combine(Path.GetTempPath(), $"fc-budget-manifest-{Guid.NewGuid():N}.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-budget-output-{Guid.NewGuid():N}.json");
        File.WriteAllText(manifest, """
        {
          "tag": "v9.9.9",
          "packages": [
            { "package_id": "Hexalith.FrontComposer.Contracts" }
          ]
        }
        """);

        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "release-budget",
            "--evidence", Path.Combine(Path.GetTempPath(), $"missing-budget-{Guid.NewGuid():N}.json"),
            "--append-current",
            "--started-at", "2026-05-19T00:00:00Z",
            "--ended-at", "2026-05-19T00:02:00Z",
            "--manifest", manifest,
            "--tag", "main",
            "--run-id", "42",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(0, result.Error);
        using var budget = JsonDocument.Parse(File.ReadAllText(output));
        JsonElement release = budget.RootElement.GetProperty("releases").EnumerateArray().Last();
        release.GetProperty("tag").GetString().ShouldBe("v9.9.9");
        release.GetProperty("package_count").GetInt32().ShouldBe(1);
    }

    [Fact]
    public void GovernanceAutomation_UsesTrustedWriteContextsAndStableMarkers() {
        string root = RepositoryRoot();
        string flaky = File.ReadAllText(Path.Combine(root, ".github/workflows/flaky-test-governance.yml"));
        string flakyExecutable = StripYamlComments(flaky);
        WorkflowYamlDocument flakyDoc = WorkflowYamlDocument.Parse(flaky);
        string nightly = File.ReadAllText(Path.Combine(root, ".github/workflows/quarantine-governance-nightly.yml"));
        WorkflowYamlDocument nightlyDoc = WorkflowYamlDocument.Parse(nightly);
        string script = File.ReadAllText(Path.Combine(root, ".github/scripts/ci_governance.py"));

        // DW-1790: automatic workflow_run execution stays disabled until CI produces
        // validated mixed pass/fail flake-evidence artifacts; manual workflow_dispatch
        // remains available with the same trusted write controls.
        flakyDoc.HasTrigger("workflow_run").ShouldBeFalse();
        flakyExecutable.ShouldNotContain("workflow_run:");
        flakyExecutable.ShouldNotContain("github.event.workflow_run");
        flakyExecutable.ShouldNotContain("github.event_name == 'workflow_run'");
        flakyDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        flakyDoc.TryGetTriggerConfig("workflow_dispatch", out WorkflowYamlNode flakyDispatchConfig).ShouldBeTrue();
        flakyDispatchConfig.GetRequiredProperty("inputs").TryGetProperty("evidence", out _).ShouldBeTrue();
        flakyExecutable.ShouldContain("if: github.event_name == 'workflow_dispatch'");
        flakyExecutable.ShouldContain("Evaluate flaky-test evidence");
        flakyExecutable.ShouldContain("no-evidence.md");
        flakyExecutable.ShouldContain("Upload flaky governance artifacts");
        flakyExecutable.ShouldContain("group: flaky-test-governance-${{ github.run_id }}");
        flakyExecutable.ShouldContain("cancel-in-progress: false");
        nightlyDoc.HasTrigger("schedule").ShouldBeTrue();
        nightlyDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        flakyExecutable.ShouldContain("actions: read");
        flakyExecutable.ShouldContain("contents: write");
        flakyExecutable.ShouldContain("issues: write");
        flakyExecutable.ShouldContain("pull-requests: write");
        nightly.ShouldContain("contents: write");
        nightly.ShouldContain("issues: write");
        nightly.ShouldContain("pull-requests: write");

        script.ShouldContain("frontcomposer:flaky-test-quarantine");
        script.ShouldContain("frontcomposer:quarantine-reintroduction");
        script.ShouldContain("frontcomposer:ci-diet");
        script.ShouldContain("trusted protected-branch, schedule, or manual context required");
        script.ShouldContain("missing labels");
    }

    [Fact]
    public void GovernanceScript_ProvidesFailClosedEvidenceDecisionsAndSanitization() {
        string root = RepositoryRoot();
        string script = File.ReadAllText(Path.Combine(root, ".github/scripts/ci_governance.py"));

        script.ShouldContain("summarize-quarantine");
        script.ShouldContain("classify-flake");
        script.ShouldContain("reintroduction");
        script.ShouldContain("duration-monitor");
        script.ShouldContain("validate-quarantine-metadata");
        script.ShouldContain("validate-mtp-evidence");
        script.ShouldContain("aggregate TRX total must be greater than zero");
        script.ShouldContain("No quarantine TRX files were found.");
        script.ShouldContain("malformed or empty Cobertura");
        script.ShouldContain("mixed pass/fail evidence");
        script.ShouldContain("Category=Quarantined");
        script.ShouldContain("Category!=Quarantined");
        script.ShouldContain("Bearer [REDACTED]");
        script.ShouldContain("html.escape");
        script.ShouldContain("MAX_SUMMARY_BYTES");
    }

    [Fact]
    public void GovernanceFixtures_CoverRequiredDryRunScenarios() {
        string root = RepositoryRoot();
        string fixtureRoot = Path.Combine(root, "tests/ci-governance/fixtures");
        string[] requiredFixtures = [
            "flake-pass-fail-same-sha.json",
            "flake-pass-fail-outside-window.json",
            "flake-approved-window.json",
            "flake-approved-window-outside.json",
            "reintroduction-valid-pass.json",
            "reintroduction-invalid-reset.json",
            "duration-breach-three-days.json",
            "duration-breach-nonconsecutive.json",
            "hostile-output-redaction.json",
            "ambiguous-source-mapping.json",
            "malformed-evidence.json",
            "permission-untrusted-context.json",
            "concurrent-update-marker.json",
            "reintroduction-batch-mixed.json",
            "contradictory-evidence.json",
            "missing-labels.json",
            "repeat-flake.json",
            "zero-quarantined-summary.json",
            "mtp-quarantine/nested-a/module-a.trx",
            "mtp-quarantine/nested-b/deeper/module-b.trx",
            "mtp-quarantine/zero/zero.trx",
            "mtp-quarantine/malformed/malformed.trx",
        ];

        foreach (string fixture in requiredFixtures) {
            File.Exists(Path.Combine(fixtureRoot, fixture)).ShouldBeTrue($"Missing CI governance fixture: {fixture}");
        }
    }

    [Fact]
    public void QuarantinedTests_RequireIssueOwnerReasonAndReintroductionMetadata() {
        string root = RepositoryRoot();
        foreach (string file in Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)) {
            string normalized = file.Replace(Path.DirectorySeparatorChar, '/');
            if (normalized.Contains("/bin/", StringComparison.Ordinal) || normalized.Contains("/obj/", StringComparison.Ordinal)) {
                continue;
            }

            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++) {
                if (!lines[i].Contains("[Trait(\"Category\", \"Quarantined\")]", StringComparison.Ordinal)) {
                    continue;
                }

                string context = string.Join('\n', lines.Skip(Math.Max(0, i - 3)).Take(4));
                context.ShouldContain("frontcomposer-quarantine:");
                context.ShouldContain("issue=");
                context.ShouldContain("owner=");
                context.ShouldContain("reason=");
                context.ShouldContain("reintroduction=");
            }
        }
    }

    [Fact]
    public void E2EGovernanceAndStoryTenFourBoundariesRemainExplicit() {
        string root = RepositoryRoot();
        string readme = File.ReadAllText(Path.Combine(root, "tests/README.md"));
        string ci = File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml"));
        string mutationNightly = File.ReadAllText(Path.Combine(root, ".github/workflows/mutation-property-nightly.yml"));

        readme.ShouldContain("happy path");
        readme.ShouldContain("disconnect/reconnect");
        readme.ShouldContain("rejection rollback");
        mutationNightly.ShouldContain("Validate strict mutation reports");
        mutationNightly.ShouldContain("Validate property artifacts");
        ci.ShouldNotContain("Category!=Mutation");
        ci.ShouldNotContain("Category!=Property");
    }

    [Fact]
    public void SourceToolsMutationConfigs_AreProjectScopedAndReleaseBuilt() {
        // spec-actions-30978026706-fix-source-tools-mutation: Stryker's initial build must
        // target the SourceTools project graph only (Release), never the umbrella .slnx, so
        // it cannot hit submodule UI project file locks (e.g. references/Hexalith.Tenants).
        string root = RepositoryRoot();
        foreach (string configPath in new[] {
            "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json",
            "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-error-handling.json",
        }) {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, configPath)));
            JsonElement strykerConfig = doc.RootElement.GetProperty("stryker-config");
            strykerConfig.TryGetProperty("solution", out _).ShouldBeFalse(
                $"{configPath} must stay project-scoped (no umbrella '.slnx' Stryker build).");
            strykerConfig.GetProperty("configuration").GetString().ShouldBe("Release");
            strykerConfig.GetProperty("project").GetString().ShouldBe(
                "src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj");
            JsonElement testProjects = strykerConfig.GetProperty("test-projects");
            testProjects.EnumerateArray().Select(element => element.GetString()).ShouldContain(
                "tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj");
        }
    }

    [Fact]
    public void ValidateStrykerReportsScript_RejectsReintroducedSolutionAndMissingConfiguration() {
        // Behavioral replacement for a brittle `ShouldNotContain("\"solution\"")` script-text
        // check: the script legitimately contains the word "solution" now (in the forbid-solution
        // Add-Failure message), so assert the actual validation outcome instead of raw script text.
        string root = RepositoryRoot();
        string workDir = Path.Combine(root, $"artifacts/mutation-governance-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);

        try {
            string mutatedConfigPath = Path.Combine(workDir, "stryker-happy-path-regressed.json");
            using (JsonDocument original = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(root, "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json")))) {
                Dictionary<string, object?> strykerConfig = original.RootElement.GetProperty("stryker-config")
                    .EnumerateObject()
                    .Where(property => property.Name != "configuration")
                    .ToDictionary(property => property.Name, property => (object?)JsonSerializer.Deserialize<JsonElement>(property.Value.GetRawText()));
                strykerConfig["solution"] = "Hexalith.FrontComposer.slnx";
                File.WriteAllText(mutatedConfigPath, JsonSerializer.Serialize(new Dictionary<string, object?> {
                    ["stryker-config"] = strykerConfig,
                }));
            }

            string manifestPath = Path.Combine(workDir, "manifest.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(new Dictionary<string, object?> {
                ["schemaVersion"] = "1.0",
                ["ownerStory"] = "governance-fixture",
                ["approvedTargetRoots"] = ApprovedStrykerTargetRoots,
                ["segments"] = new[] {
                    new Dictionary<string, object?> {
                        ["name"] = "happy-path",
                        ["config"] = Path.GetRelativePath(root, mutatedConfigPath).Replace('\\', '/'),
                        ["threshold"] = 80,
                        ["artifactPrefix"] = "source-tools-happy-path",
                        ["minimumMutantCount"] = 1,
                    },
                },
                ["explicitExclusions"] = Array.Empty<object>(),
                ["triageActions"] = StrykerTriageActions,
                ["problemMutantTriage"] = Array.Empty<object>(),
            }));

            ProcessResult result = RunPwsh(root, [
                "-NoProfile",
                "-NonInteractive",
                "-File", "eng/validate-stryker-reports.ps1",
                "-ManifestPath", Path.GetRelativePath(root, manifestPath).Replace('\\', '/'),
                "-ReportRoot", Path.GetRelativePath(root, workDir).Replace('\\', '/') + "/reports",
                "-OutputPath", Path.GetRelativePath(root, workDir).Replace('\\', '/') + "/job-summary.md",
                "-AllowMissingReports",
            ]);

            result.ExitCode.ShouldNotBe(0);
            string combined = Regex.Replace(result.Output + result.Error, @"\s+", " ");
            combined.ShouldContain("is missing 'configuration'");
            combined.ShouldContain("must not set 'solution'");
        }
        finally {
            if (Directory.Exists(workDir)) {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ValidateStrykerReportsScript_SkipsTargetDriftWhenAReportIsMissing() {
        string root = RepositoryRoot();
        string reportRoot = $"artifacts/mutation-governance-{Guid.NewGuid():N}";
        string reportRootFullPath = Path.Combine(root, reportRoot);
        Directory.CreateDirectory(Path.Combine(reportRootFullPath, "happy-path"));

        // Only the happy-path segment report is present; error-handling is deliberately missing
        // so validation must fail on the missing report without fabricating target drift for
        // every approved Parsing/Transforms file.
        File.WriteAllText(
            Path.Combine(reportRootFullPath, "happy-path", "source-tools-happy-path.json"),
            """
            {
              "schemaVersion": "1.0",
              "thresholds": { "high": 80, "low": 80 },
              "files": {
                "src/Hexalith.FrontComposer.SourceTools/Parsing/GovernanceFixture.cs": {
                  "language": "cs",
                  "mutants": [
                    { "id": "1", "mutatorName": "EqualityMutator", "status": "Killed", "location": {} }
                  ]
                }
              }
            }
            """);

        try {
            ProcessResult result = RunPwsh(root, [
                "-NoProfile",
                "-NonInteractive",
                "-File", "eng/validate-stryker-reports.ps1",
                "-ReportRoot", reportRoot,
                "-OutputPath", $"{reportRoot}/job-summary.md",
            ]);

            result.ExitCode.ShouldNotBe(0);
            // PowerShell wraps long error lines to the host width, so match the message in
            // pieces rather than as one contiguous substring.
            string combined = Regex.Replace(result.Output + result.Error, @"\s+", " ");
            combined.ShouldContain("Missing JSON mutation report for segment");
            combined.ShouldContain("'error-handling'");
            combined.ShouldNotContain("Target drift:");
        }
        finally {
            if (Directory.Exists(reportRootFullPath)) {
                Directory.Delete(reportRootFullPath, recursive: true);
            }
        }
    }

    [Fact]
    public void GovernanceScript_ClassifiesFlakeEvidenceFromFixtures() {
        string root = RepositoryRoot();
        string output = Path.Combine(Path.GetTempPath(), $"fc-flake-{Guid.NewGuid():N}.json");

        ProcessResult result = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/flake-pass-fail-same-sha.json",
            "--output", output,
            "--source-root", ".",
        ]);

        result.ExitCode.ShouldBe(0, result.Error);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("classification").GetString().ShouldBe("flaky");
        doc.RootElement.GetProperty("decision").GetString().ShouldBe("open-or-update-issue-and-pr");
        doc.RootElement.GetProperty("manual_patch_required").GetBoolean().ShouldBeTrue();

        ProcessResult approvedWindow = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/flake-approved-window.json",
            "--output", output,
        ]);
        approvedWindow.ExitCode.ShouldBe(0, approvedWindow.Error);
        using var approvedDoc = JsonDocument.Parse(File.ReadAllText(output));
        approvedDoc.RootElement.GetProperty("classification").GetString().ShouldBe("flaky");

        ProcessResult outsideApprovedWindow = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/flake-approved-window-outside.json",
            "--output", output,
        ]);
        outsideApprovedWindow.ExitCode.ShouldBe(0, outsideApprovedWindow.Error);
        using var outsideApprovedDoc = JsonDocument.Parse(File.ReadAllText(output));
        outsideApprovedDoc.RootElement.GetProperty("classification").GetString().ShouldBe("not-flaky");
    }

    [Fact]
    public void GovernanceScript_RejectsOutsideWindowContradictoryMalformedAndUntrustedEvidence() {
        string root = RepositoryRoot();
        string output = Path.Combine(Path.GetTempPath(), $"fc-flake-{Guid.NewGuid():N}.json");

        ProcessResult outsideWindow = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/flake-pass-fail-outside-window.json",
            "--output", output,
        ]);
        outsideWindow.ExitCode.ShouldBe(0, outsideWindow.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(output))) {
            doc.RootElement.GetProperty("classification").GetString().ShouldBe("not-flaky");
        }

        ProcessResult contradictory = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/contradictory-evidence.json",
        ]);
        contradictory.ExitCode.ShouldNotBe(0);
        contradictory.Error.ShouldContain("one stable test identity");

        ProcessResult malformed = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/malformed-evidence.json",
        ]);
        malformed.ExitCode.ShouldNotBe(0);
        malformed.Error.ShouldContain("requires identity, passed/failed outcome, and sha");

        ProcessResult untrusted = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/flake-pass-fail-same-sha.json",
            "--apply",
            "--event-name", "pull_request",
            "--ref", "refs/pull/5/merge",
            "--from-fork", "true",
        ]);
        untrusted.ExitCode.ShouldNotBe(0);
        untrusted.Error.ShouldContain("trusted protected-branch, schedule, or manual context required");
    }

    [Fact]
    public void GovernanceScript_HandlesReintroductionDurationAndRepeatFlakeFixtures() {
        string root = RepositoryRoot();
        string reintroOutput = Path.Combine(Path.GetTempPath(), $"fc-reintro-{Guid.NewGuid():N}.json");
        string stateOutput = Path.Combine(Path.GetTempPath(), $"fc-reintro-state-{Guid.NewGuid():N}.json");

        ProcessResult reintro = RunGovernance(root, [
            "reintroduction",
            "--evidence", "tests/ci-governance/fixtures/reintroduction-valid-pass.json",
            "--state", "tests/ci-governance/quarantine-reintroduction-state.json",
            "--output-state", stateOutput,
            "--output", reintroOutput,
        ]);
        reintro.ExitCode.ShouldBe(0, reintro.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(reintroOutput))) {
            doc.RootElement.GetProperty("action").GetString().ShouldBe("track");
        }

        string durationOutput = Path.Combine(Path.GetTempPath(), $"fc-duration-{Guid.NewGuid():N}.json");
        ProcessResult duration = RunGovernance(root, [
            "duration-monitor",
            "--evidence", "tests/ci-governance/fixtures/duration-breach-three-days.json",
            "--output", durationOutput,
        ]);
        duration.ExitCode.ShouldBe(0, duration.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(durationOutput))) {
            doc.RootElement.GetProperty("action").GetString().ShouldBe("open-or-update-ci-diet-issue");
        }

        ProcessResult nonconsecutiveDuration = RunGovernance(root, [
            "duration-monitor",
            "--evidence", "tests/ci-governance/fixtures/duration-breach-nonconsecutive.json",
            "--output", durationOutput,
        ]);
        nonconsecutiveDuration.ExitCode.ShouldBe(0, nonconsecutiveDuration.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(durationOutput))) {
            doc.RootElement.GetProperty("action").GetString().ShouldBe("record-only");
        }

        string batchOutput = Path.Combine(Path.GetTempPath(), $"fc-reintro-batch-{Guid.NewGuid():N}.json");
        string batchState = Path.Combine(Path.GetTempPath(), $"fc-reintro-batch-state-{Guid.NewGuid():N}.json");
        ProcessResult batchReintro = RunGovernance(root, [
            "reintroduction",
            "--evidence", "tests/ci-governance/fixtures/reintroduction-batch-mixed.json",
            "--output-state", batchState,
            "--output", batchOutput,
        ]);
        batchReintro.ExitCode.ShouldBe(0, batchReintro.Error);
        using (var doc = JsonDocument.Parse(File.ReadAllText(batchOutput))) {
            JsonElement items = doc.RootElement.GetProperty("items");
            items.GetArrayLength().ShouldBe(2);
        }
        string stateJson = File.ReadAllText(batchState);
        stateJson.ShouldContain("FirstQuarantined");
        stateJson.ShouldContain("SecondQuarantined");

        string repeatOutput = Path.Combine(Path.GetTempPath(), $"fc-repeat-{Guid.NewGuid():N}.json");
        ProcessResult repeat = RunGovernance(root, [
            "classify-flake",
            "--evidence", "tests/ci-governance/fixtures/repeat-flake.json",
            "--output", repeatOutput,
        ]);
        repeat.ExitCode.ShouldBe(0, repeat.Error);
        string issueBody = JsonElement.Parse(File.ReadAllText(repeatOutput)).GetProperty("issue_body").GetString() ?? string.Empty;
        issueBody.ShouldContain("Repeat flake");
        issueBody.ShouldContain("recurrence count: 2");
    }

    [Fact]
    public void Workflow_DoesNotUsePathFiltersThatCanSkipFrameworkGovernance() {
        // F24 — only the workflow `on:` trigger block can skip governance via path filters.
        // Forbidding any "paths:" substring across the entire workflow false-fires on legitimate
        // step inputs (e.g., `actions/upload-artifact paths:`). Restrict the assertion to the
        // parsed top-level `on:` trigger structure (DW-1549).
        string root = RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/ci.yml"));
        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(workflow);

        doc.GetTriggerNames().ShouldNotBeEmpty("ci.yml must declare workflow triggers.");
        doc.HasOnMappingKey("paths-ignore").ShouldBeFalse(
            "the on: trigger block must not use a paths-ignore: filter (D16).");
        doc.HasOnMappingKey("paths").ShouldBeFalse(
            "the on: trigger block must not use a paths: filter (D16).");
    }

    // ----------------------------------------------------------------------------
    // Story 12.4 red-phase ATDD scaffolds for genuinely-deferred Def items live in
    // the sibling `Story124RedPhaseDefTests` class below. They were moved out of
    // `CiGovernanceTests` because this class carries `[Trait("Category", "Governance")]`
    // at class level, which makes Gate 2b (`--filter "Category=Governance"`) match
    // every test in the class regardless of the per-method Quarantined trait. The
    // existing `BlockingTestLanes_ExcludeQuarantinedTestsWithoutSkippingGovernance`
    // contract forbids the governance lane from excluding quarantined tests by
    // design, so the only safe placement for quarantined-but-governance-adjacent
    // tests is outside the Governance class.
    // ----------------------------------------------------------------------------

    internal static string ExtractNamedStep(string workflow, string name) {
        string quotedNeedle = $"- name: '{name}'";
        string plainNeedle = $"- name: {name}";
        int idx = workflow.IndexOf(quotedNeedle, StringComparison.Ordinal);
        if (idx < 0) {
            idx = workflow.IndexOf(plainNeedle, StringComparison.Ordinal);
        }

        idx.ShouldBeGreaterThanOrEqualTo(0, $"workflow is missing the named step '{name}'.");
        int nextStep = workflow.IndexOf("      - name:", idx + name.Length, StringComparison.Ordinal);
        return nextStep < 0 ? workflow[idx..] : workflow[idx..nextStep];
    }

    internal static string FindStepBlockContaining(string workflow, string needle) {
        // F4 (Story 12.4 test review): return the step block that actually contains `needle`
        // as part of its `uses:`/`run:`/body text — not just any substring anywhere in the
        // file. Step blocks start at `      - name:` or `      - uses:` (six-space indent +
        // dash). The block ends at the next six-space `- name:`/`- uses:` boundary or EOF.
        Regex stepBoundary = new(@"^      - (name|uses):", RegexOptions.Multiline);
        MatchCollection matches = stepBoundary.Matches(workflow);
        for (int i = 0; i < matches.Count; i++) {
            int start = matches[i].Index;
            int end = i + 1 < matches.Count ? matches[i + 1].Index : workflow.Length;
            string block = workflow[start..end];
            if (block.Contains(needle, StringComparison.Ordinal)) {
                return block;
            }
        }

        return string.Empty;
    }

    internal static string ExtractJobBlock(string workflow, string jobId) {
        // Return one job's text. Job headers are two-space indented (`  build-and-test:`); the
        // block ends at the next two-space-indented key or at EOF.
        string jobNeedle = $"\n  {jobId}:";
        int start = workflow.IndexOf(jobNeedle, StringComparison.Ordinal);
        if (start < 0) {
            return string.Empty;
        }

        start += 1;
        Match next = Regex.Match(workflow[(start + jobNeedle.Length)..], @"^  [A-Za-z][\w-]*\s*:", RegexOptions.Multiline);
        return next.Success
            ? workflow.Substring(start, jobNeedle.Length + next.Index - 1)
            : workflow[start..];
    }

    [Fact]
    public void PrepareManifest_UnsignedCandidate_HasNoAuthorSigningContract() {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"fc-unsigned-candidate-{Guid.NewGuid():N}");
        try {
            const string version = "1.2.3";
            const string packageId = "Hexalith.FrontComposer.Contracts";
            (ProcessResult result, string preManifest, string diagnostics) =
                PrepareManifestWithoutAuthorSigning(tempRoot, packageId, version);

            result.ExitCode.ShouldBe(1, "missing exact-source provenance must remain fail-closed.");
            string preparationDiagnostics = File.ReadAllText(diagnostics);
            preparationDiagnostics.ShouldContain("CI handoff");
            preparationDiagnostics.ToLowerInvariant().ShouldNotContain("signing");
            preparationDiagnostics.ToLowerInvariant().ShouldNotContain("timestamp");
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(preManifest));
            doc.RootElement.GetProperty("manifest_schema").GetString().ShouldBe("hexalith.release-evidence.v3");
            JsonElement row = doc.RootElement.GetProperty("packages")[0];
            row.GetProperty("artifact_path").GetString().ShouldBe($"nupkgs/{packageId}.{version}.nupkg");
            row.TryGetProperty("signing_status", out _).ShouldBeFalse();
            row.TryGetProperty("timestamp_status", out _).ShouldBeFalse();
        }
        finally {
            if (Directory.Exists(tempRoot)) {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static (ProcessResult Result, string PreManifest, string Diagnostics) PrepareManifestWithoutAuthorSigning(
        string tempRoot, string packageId, string version) {
        string root = RepositoryRoot();
        Directory.CreateDirectory(Path.Combine(tempRoot, "nupkgs"));
        Directory.CreateDirectory(Path.Combine(tempRoot, "release-evidence"));

        string nupkg = Path.Combine(tempRoot, "nupkgs", $"{packageId}.{version}.nupkg");
        string snupkg = Path.Combine(tempRoot, "nupkgs", $"{packageId}.{version}.snupkg");
        string sbom = Path.Combine(tempRoot, "release-evidence", "sbom.json");
        File.WriteAllText(nupkg, "unsigned sealed package bytes");
        File.WriteAllText(snupkg, "symbol package bytes");
        File.WriteAllText(sbom, "{\"bomFormat\":\"CycloneDX\"}");

        string inventory = Path.Combine(tempRoot, "release-evidence", "package-inventory.json");
        File.WriteAllText(inventory, JsonSerializer.Serialize(new Dictionary<string, object?> {
            ["rows"] = new[] {
                new Dictionary<string, object?> {
                    ["package_id"] = packageId,
                    ["packable"] = true,
                    ["symbol_required"] = true,
                    ["exception"] = "not-required",
                },
            },
        }));

        string checksums = Path.Combine(tempRoot, "release-evidence", "checksums.json");
        File.WriteAllText(checksums, JsonSerializer.Serialize(new Dictionary<string, object?> {
            ["files"] = new[] {
                new Dictionary<string, object?> { ["path"] = $"nupkgs/{packageId}.{version}.nupkg", ["sha256"] = Sha256File(nupkg) },
                new Dictionary<string, object?> { ["path"] = $"nupkgs/{packageId}.{version}.snupkg", ["sha256"] = Sha256File(snupkg) },
                new Dictionary<string, object?> { ["path"] = "release-evidence/sbom.json", ["sha256"] = Sha256File(sbom) },
            },
        }));

        string preManifest = Path.Combine(tempRoot, "release-evidence", "pre-manifest.json");
        string diagnostics = Path.Combine(tempRoot, "release-evidence", "prep-diagnostics.json");
        ProcessResult result = RunPython(root, [
            "eng/release_evidence.py",
            "prepare-manifest",
            "--inventory", inventory,
            "--checksums", checksums,
            "--version", version,
            "--tag", $"v{version}",
            "--sbom-hash", Sha256File(sbom),
            "--root", tempRoot,
            "--diagnostics-output", diagnostics,
            "--output", preManifest,
        ]);
        return (result, preManifest, diagnostics);
    }

    internal static string RepositoryRoot() {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null) {
            if (File.Exists(Path.Combine(dir.FullName, "Hexalith.FrontComposer.slnx"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }

    private static IEnumerable<string> EnumerateRepositoryOwnedBuildInputs(string root) {
        HashSet<string> ignoredDirectories = new(StringComparer.OrdinalIgnoreCase) {
            ".git",
            ".idea",
            ".vs",
            "_bmad-output",
            "artifacts",
            "bin",
            "coverage",
            "generated",
            "node_modules",
            "obj",
            "references",
            "TestResults",
        };
        Stack<string> pending = new();
        pending.Push(root);

        while (pending.TryPop(out string? directory)) {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)) {
                string extension = Path.GetExtension(file);
                if (extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".props", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".targets", StringComparison.OrdinalIgnoreCase)) {
                    yield return file;
                }
            }

            foreach (string child in Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly)) {
                if (!ignoredDirectories.Contains(Path.GetFileName(child))) {
                    pending.Push(child);
                }
            }
        }
    }

    private static ProcessResult RunGovernance(string root, IReadOnlyList<string> arguments) {
        List<string> fullArguments = [".github/scripts/ci_governance.py", .. arguments];
        return RunPython(root, fullArguments);
    }

    internal static ProcessResult RunPython(string root, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string>? environment = null) {
        string executable = OperatingSystem.IsWindows() ? "python" : "python3";
        return RunProcess(root, executable, arguments, environment);
    }

    private static ProcessResult RunPwsh(string root, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string>? environment = null) =>
        RunProcess(root, "pwsh", arguments, environment);

    private static ProcessResult RunProcess(
        string root,
        string executable,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment = null,
        IReadOnlyList<string>? clearedEnvironment = null) {
        ProcessStartInfo startInfo = new(executable) {
            WorkingDirectory = root,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        foreach (string argument in arguments) {
            startInfo.ArgumentList.Add(argument);
        }

        if (clearedEnvironment is not null) {
            string[] inheritedNames = [.. startInfo.Environment.Keys
                .Where(name => clearedEnvironment.Contains(name, StringComparer.OrdinalIgnoreCase))];
            foreach (string name in inheritedNames) {
                _ = startInfo.Environment.Remove(name);
            }
        }

        foreach ((string name, string value) in environment ?? new Dictionary<string, string>()) {
            startInfo.Environment[name] = value;
        }

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start governance script.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(30_000)) {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            return new ProcessResult(-1, outputTask.GetAwaiter().GetResult(), $"{executable} timed out");
        }

        string output = outputTask.GetAwaiter().GetResult();
        string error = errorTask.GetAwaiter().GetResult();
        return new ProcessResult(process.ExitCode, output, error);
    }

    private static string Sha256File(string path) {
        using FileStream stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string Sha256Text(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string CanonicalGitBlobSha256(byte[] rawBytes) =>
        Convert.ToHexStringLower(SHA256.HashData(NormalizeCrlfToLf(rawBytes)));

    private static byte[] NormalizeCrlfToLf(byte[] rawBytes)
    {
        using MemoryStream normalized = new(rawBytes.Length);
        for (int index = 0; index < rawBytes.Length; index++)
        {
            if (rawBytes[index] == (byte)'\r'
                && index + 1 < rawBytes.Length
                && rawBytes[index + 1] == (byte)'\n')
            {
                continue;
            }

            normalized.WriteByte(rawBytes[index]);
        }

        return normalized.ToArray();
    }

    private static List<JsonElement> FindMatchingEvaluatorAuthorizations(
        JsonElement authorizations,
        string stage,
        string repository,
        string workflowPath,
        string blobSha256)
    {
        List<JsonElement> matches = [];
        foreach (JsonElement row in authorizations.GetProperty(stage).EnumerateArray())
        {
            JsonElement caller = row.GetProperty("caller");
            if (string.Equals(caller.GetProperty("repository").GetString(), repository, StringComparison.Ordinal)
                && string.Equals(caller.GetProperty("workflow_path").GetString(), workflowPath, StringComparison.Ordinal)
                && string.Equals(caller.GetProperty("blob_sha256").GetString(), blobSha256, StringComparison.Ordinal))
            {
                matches.Add(row);
            }
        }

        return matches;
    }

    private static string ExtractPythonHeredoc(string stepBlock) {
        Match match = Regex.Match(
            stepBlock,
            @"python3 - <<'PY'\r?\n(?<body>.*?)\r?\n[ \t]*PY\b",
            RegexOptions.Singleline);
        match.Success.ShouldBeTrue("step must contain a python3 <<'PY' printer heredoc.");
        return string.Join(
            '\n',
            match.Groups["body"].Value.Split('\n').Select(line => {
                string trimmed = line.TrimEnd('\r');
                return trimmed.StartsWith("          ", StringComparison.Ordinal) ? trimmed[10..] : trimmed;
            }));
    }

    private static string ExtractRunScript(string workflow, string stepName) {
        int stepStart = workflow.IndexOf($"      - name: {stepName}", StringComparison.Ordinal);
        stepStart.ShouldBeGreaterThanOrEqualTo(0, $"workflow is missing the named step '{stepName}'.");
        int runStart = workflow.IndexOf("        run: |", stepStart, StringComparison.Ordinal);
        runStart.ShouldBeGreaterThanOrEqualTo(0, $"step '{stepName}' must contain a run block.");
        int bodyStart = workflow.IndexOf('\n', runStart) + 1;
        int nextStep = workflow.IndexOf("\n      - name:", bodyStart, StringComparison.Ordinal);
        string body = workflow[bodyStart..(nextStep < 0 ? workflow.Length : nextStep)];
        return string.Join(
            '\n',
            body.Split('\n').Select(line => {
                string trimmed = line.TrimEnd('\r');
                return trimmed.StartsWith("          ", StringComparison.Ordinal) ? trimmed[10..] : trimmed;
            }));
    }

    internal sealed record ProcessResult(int ExitCode, string Output, string Error);
}
