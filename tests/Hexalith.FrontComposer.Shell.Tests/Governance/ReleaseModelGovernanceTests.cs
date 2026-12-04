using System.Text.Json;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

// ----------------------------------------------------------------------------
// REL-3 T5 (2026-07-18) — release-model negative coverage (AC16/AC18/AC20).
//
// These pins reverse the G1 "record-and-proceed" posture: the pre-publication
// orchestrator (eng/release_prepublish.py) must fail closed on every evidence
// gap BEFORE any publication side effect, the publisher must be unable to
// repack or substitute unsealed paths, post-publication evidence must never
// authorize a release retroactively, and the approval mechanism must be the
// exact-source operator dispatch + protected production approval everywhere.
//
// Reaches into CiGovernanceTests for the shared internal helpers
// (RepositoryRoot / RunPython / StripYamlComments / ProcessResult), same as
// Story12_4_RedPhaseDefTests.
// ----------------------------------------------------------------------------
[Trait("Category", "Governance")]
public sealed class ReleaseModelGovernanceTests {
    [Fact]
    public void PrepublishOrchestrator_AuthorSigningRequirements_AreAbsent() {
        string root = CiGovernanceTests.RepositoryRoot();
        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));
        string releaseWorkflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));

        foreach (string retiredRequirement in new[] {
            "NUGET_SIGNING_CERTIFICATE_BASE64",
            "NUGET_SIGNING_CERTIFICATE_PASSWORD",
            "NUGET_SIGNING_TIMESTAMPER",
            "dotnet\", \"nuget\", \"sign",
            "codesignctl.pem",
            "nupkgs-signed",
            "signing-verification.txt",
        }) {
            orchestrator.ShouldNotContain(
                retiredRequirement,
                customMessage: $"author-signing requirement `{retiredRequirement}` must be retired.");
            releaseWorkflow.ShouldNotContain(
                retiredRequirement,
                customMessage: $"Release must not require `{retiredRequirement}`.");
        }
        orchestrator.ShouldNotContain(
            "require_or_record",
            customMessage: "AC10: the G1 record-and-proceed helper must not exist in the pre-publication orchestrator.");
        orchestrator.ShouldNotContain(
            "recorded, not fatal",
            customMessage: "AC10: no evidence failure may be downgraded to a recorded-not-fatal warning.");
    }

    [Fact]
    public void PrepublishOrchestrator_PublishableClassification_IsRequiredBeforeSideEffects() {
        // AC9/AC10 (T5 "--require-publishable + authorized publish paths"): semantic-release
        // may only reach a publication side effect through the orchestrator, whose
        // classification phase demands classification=ready + publish_authorized=true.
        string root = CiGovernanceTests.RepositoryRoot();
        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));
        string releaseConfig = File.ReadAllText(Path.Combine(root, ".releaserc.json"));

        string releaseWorkflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml"));
        releaseWorkflow.ShouldContain(
            "eng/release_prepublish.py prepare --version",
            customMessage: "AC10: the protected preparation job must run the fail-closed pre-publication gate.");
        releaseConfig.ShouldContain(
            "eng/release_prepublish.py restore --version ${nextRelease.version}",
            customMessage: "AC10: verifyReleaseCmd must restore the run-bound pack-once candidate.");
        releaseConfig.ShouldContain(
            "eng/release_prepublish.py verify-prepared --version ${nextRelease.version}",
            customMessage: "AC10: prepareCmd must reverify restored bytes before publication.");
        releaseConfig.ShouldContain(
            "eng/release_prepublish.py publish --version ${nextRelease.version}",
            customMessage: "AC11: publishCmd must run the manifest-authorized publisher.");
        releaseConfig.ShouldNotContain(
            "dotnet nuget push",
            customMessage: "AC16: no raw push path may exist outside `release_prepublish.py publish`.");

        orchestrator.ShouldContain(
            "--require-publishable",
            customMessage: "AC9: classification must run with --require-publishable so every non-ready result exits non-zero.");
        orchestrator.ShouldContain(
            "refusing to push",
            customMessage: "AC10: the publisher must re-check readiness immediately before pushing and refuse otherwise.");
        // The classification phase is the LAST prepare phase — after the manifest is
        // sealed and verified (call order inside cmd_prepare).
        orchestrator.LastIndexOf("phase_manifest(", StringComparison.Ordinal).ShouldBeLessThan(
            orchestrator.LastIndexOf("phase_classify(", StringComparison.Ordinal),
            "AC8/AC9: classification must run over the sealed manifest, after seal + verify.");
    }

    [Fact]
    public void PrepublishPublisher_PushPlan_ConsumesOnlyManifestAuthorizedSealedPaths() {
        // AC11: the publish subcommand audits every manifest row (candidate path shape +
        // exact sha256) and never rebuilds, repacks, signs, or substitutes a candidate.
        string root = CiGovernanceTests.RepositoryRoot();
        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);

        int publishStart = orchestrator.IndexOf("def cmd_publish", StringComparison.Ordinal);
        publishStart.ShouldBeGreaterThanOrEqualTo(0, "the orchestrator must define cmd_publish.");
        int publishEnd = orchestrator.IndexOf("def main", publishStart, StringComparison.Ordinal);
        publishEnd.ShouldBeGreaterThanOrEqualTo(0, "cmd_publish must precede main().");
        string publishSection = orchestrator[publishStart..publishEnd];

        publishSection.ShouldNotContain(
            "pack-release-packages.py",
            customMessage: "AC11: the publisher must not repack.");
        publishSection.ShouldNotContain(
            "\"dotnet\", \"build\"",
            customMessage: "AC11: the publisher must not rebuild.");
        publishSection.ShouldNotContain(
            "\"dotnet\", \"pack\"",
            customMessage: "AC11: the publisher must not produce new artifacts.");
        publishSection.ShouldContain(
            "artifact_parts != (\"nupkgs\", f\"{package_id}.{expected_version}.nupkg\")",
            customMessage: "AC11: only an exact root-level sealed candidate path may be pushed.");
        publishSection.ShouldContain(
            "artifact path is not a sealed candidate path",
            customMessage: "AC11: a manifest row pointing outside nupkgs/ must fail the publish.");
        publishSection.ShouldContain(
            "endswith(\".snupkg\")",
            customMessage: "AC11: symbol pushes must be matched from the sealed manifest rows.");
        publishSection.ShouldContain(
            "checksum mismatch",
            customMessage: "AC11: pushed bytes must hash-match the sealed checksums (post-seal mutation fails).");
        orchestrator.ShouldNotContain(
            "--skip-duplicate",
            customMessage: "Guardrail: --skip-duplicate masks partial publication and is banned.");
    }

    [Fact]
    public void ReleaseConfig_GithubAssets_AttachDurableEvidenceChainAtCreation() {
        // AC12 (T5 "durable initial-release evidence assets"): the evidence chain must ride
        // the immutable initial GitHub Release, not a short-retention Actions artifact.
        string root = CiGovernanceTests.RepositoryRoot();
        string releaseConfig = File.ReadAllText(Path.Combine(root, ".releaserc.json"));

        int githubPlugin = releaseConfig.IndexOf("@semantic-release/github", StringComparison.Ordinal);
        githubPlugin.ShouldBeGreaterThanOrEqualTo(0, ".releaserc.json must configure @semantic-release/github.");
        string githubSection = releaseConfig[githubPlugin..];
        githubSection.ShouldContain("nupkgs/*.nupkg", customMessage: "AC12: sealed packages must be release assets.");
        githubSection.ShouldContain("nupkgs/*.snupkg", customMessage: "AC12: symbol packages must be release assets.");
        githubSection.ShouldContain("release-evidence/*.json", customMessage: "AC12: the JSON evidence chain must be release assets.");
        githubSection.ShouldContain("release-evidence/*.txt", customMessage: "AC12: any text evidence must be a release asset.");
    }

    [Fact]
    public void VerificationWorkflow_DownloadedEvidence_CannotAuthorizeReleaseRetroactively() {
        // AC16 (T5 "post-publication evidence cannot authorize retroactively"): the
        // independent verifier only DOWNLOADS and COMPARES. It never classifies, and it
        // fails when the downloaded readiness was not already publish-authorized before
        // publication. Runtime proof executes the shared readiness gate helper.
        string root = CiGovernanceTests.RepositoryRoot();
        string workflow = File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml"));
        string executable = CiGovernanceTests.StripYamlComments(workflow);

        executable.ShouldNotContain(
            "classify-release",
            customMessage: "AC16: the post-publication verifier must never run classification.");
        executable.ShouldContain(
            "release_disposition.py\", \"require-published-readiness",
            customMessage: "AC16: the verifier must invoke the shared readiness gate helper.");
        executable.ShouldContain(
            "was not authorized by its sealed readiness evidence",
            customMessage: "AC16: the verifier must fail when the published release lacked prior authorization.");
        executable.ShouldContain(
            "partial-publish-incident",
            customMessage: "AC14/AC19: observed divergence must produce a typed incident record.");

        string workRoot = Path.Combine(Path.GetTempPath(), $"fc-retroactive-auth-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workRoot);
        try {
            string unauthorized = Path.Combine(workRoot, "unauthorized-readiness.json");
            string authorized = Path.Combine(workRoot, "authorized-readiness.json");
            File.WriteAllText(unauthorized, """{"classification":"blocked","publish_authorized":false}""");
            File.WriteAllText(authorized, """{"classification":"ready","publish_authorized":true}""");

            CiGovernanceTests.ProcessResult blocked = CiGovernanceTests.RunPython(root, [
                "eng/release_disposition.py",
                "require-published-readiness",
                "--readiness", unauthorized,
            ]);
            blocked.ExitCode.ShouldBe(1, "unauthorized downloaded readiness must fail closed");
            blocked.Error.ShouldContain("was not authorized by its sealed readiness evidence");

            CiGovernanceTests.ProcessResult ready = CiGovernanceTests.RunPython(root, [
                "eng/release_disposition.py",
                "require-published-readiness",
                "--readiness", authorized,
            ]);
            ready.ExitCode.ShouldBe(0, ready.Error);
        }
        finally {
            Directory.Delete(workRoot, recursive: true);
        }
    }

    [Fact]
    public void VerificationWorkflow_NugetRepositorySignatureAndPayloadEquivalence_AreRequired() {
        string root = CiGovernanceTests.RepositoryRoot();
        string workflow = CiGovernanceTests.StripYamlComments(
            File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml")));
        string contract = File.ReadAllText(Path.Combine(root, "eng/release_contract.py"));

        workflow.ShouldContain(
            "release_contract.py\", \"package-content",
            customMessage: "NuGet.org downloads must be compared to the sealed candidate excluding only repository metadata.");
        workflow.ShouldContain(
            "release_contract.py repository-signatures",
            customMessage: "every downloaded package must have an independently verified NuGet.org repository signature.");
        workflow.ShouldContain("dotnet nuget verify downloaded/nuget/*.nupkg --all");
        contract.ShouldContain("NUGET_SIGNATURE_MEMBER = \".signature.p7s\"");
        contract.ShouldContain("require_repository_signature=False");
        contract.ShouldContain("require_repository_signature=True");
        contract.ShouldContain("successful verification is not a repository signature");
        contract.ShouldContain("https://api\\.nuget\\.org/v3/index\\.json");
        workflow.ShouldContain("repository_signatures_verified:$signatures");
        workflow.ShouldContain("$manifest and $bytes and $signatures");
    }

    [Fact]
    public void ClassifyRelease_AttestationNeitherAttestedNorSealedFallback_BlocksNonZero() {
        // AC18 (T5 "attestation-absent classification failure"): a manifest whose
        // attestation state is neither `attested` (with a bundle) nor a COMPLETE sealed
        // owner-approved fallback must classify blocked, unauthorized, and exit non-zero
        // under --require-publishable. The historical fixture is only structure-valid, so
        // other live checks also block. This test asserts the incomplete fallback reason
        // is reported, not that it is the only blocker.
        string root = CiGovernanceTests.RepositoryRoot();
        string manifest = Path.Combine(root, "tests/ci-governance/fixtures/release-manifest-structure-valid.json");
        string output = Path.Combine(Path.GetTempPath(), $"fc-release-attestation-negative-{Guid.NewGuid():N}.json");

        CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(root, [
            "eng/release_evidence.py",
            "classify-release",
            "--root", ".",
            "--manifest", manifest,
            "--require-publishable",
            "--event-name", "push",
            "--ref", "refs/heads/main",
            "--ref-protected", "true",
            "--output", output,
        ]);

        result.ExitCode.ShouldBe(1, "AC9/AC18: a blocked classification under --require-publishable must exit non-zero.");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("classification").GetString().ShouldBe("blocked");
        doc.RootElement.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse();
        string blockingReasons = string.Join("; ", doc.RootElement
            .GetProperty("grouped_reasons").GetProperty("blocking").EnumerateArray()
            .Select(reason => reason.GetString() ?? string.Empty));
        blockingReasons.ShouldContain(
            "fallback missing required field",
            customMessage: "AC18: an incomplete sealed fallback record must be a blocking reason.");

        // The classifier itself (not just fixture authorship) enforces the two attestation
        // negatives modeled in the fixture corpus: round-trip them through classify-fixtures.
        string fixturesOutput = Path.Combine(Path.GetTempPath(), $"fc-release-attestation-fixtures-{Guid.NewGuid():N}.json");
        CiGovernanceTests.ProcessResult fixturesRun = CiGovernanceTests.RunPython(root, [
            "eng/release_evidence.py",
            "classify-fixtures",
            "--root", ".",
            "--fixtures", Path.Combine(root, "tests/ci-governance/fixtures/release-readiness-cases.json"),
            "--output", fixturesOutput,
        ]);
        fixturesRun.ExitCode.ShouldBe(0, $"classify-fixtures must validate: {fixturesRun.Error}");
        using JsonDocument fixtures = JsonDocument.Parse(File.ReadAllText(fixturesOutput));
        foreach (string caseName in (string[])["attested-without-bundle", "discordant-attestation-status"]) {
            JsonElement item = fixtures.RootElement.GetProperty("results").EnumerateArray()
                .Single(entry => entry.GetProperty("name").GetString() == caseName);
            item.GetProperty("classification").GetString().ShouldBe(
                "blocked",
                $"AC18: fixture {caseName} must classify blocked.");
            item.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse(
                $"AC18: fixture {caseName} must not authorize publication.");
        }
    }

    [Fact]
    public void ApprovalMatrix_OperatorProductionBoundary_IsConsistentAcrossGovernance() {
        string root = CiGovernanceTests.RepositoryRoot();
        string helper = File.ReadAllText(Path.Combine(root, "eng/release_evidence.py"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);

        int matrixStart = helper.IndexOf("APPROVAL_MATRIX = [", StringComparison.Ordinal);
        matrixStart.ShouldBeGreaterThanOrEqualTo(0, "eng/release_evidence.py must define APPROVAL_MATRIX.");
        int matrixEnd = helper.IndexOf("\n]", matrixStart, StringComparison.Ordinal);
        matrixEnd.ShouldBeGreaterThanOrEqualTo(0, "APPROVAL_MATRIX must be a closed list literal.");
        string matrix = helper[matrixStart..matrixEnd];

        matrix.ShouldContain(
            "workflow_dispatch",
            customMessage: "AC20: the matrix must name the operator-controlled release entry point.");
        matrix.ShouldContain(
            "environment:production",
            customMessage: "AC20: the matrix must bind protected production approval to publication.");
        matrix.ShouldContain("release-readiness.publish_authorized");
        matrix.ShouldNotContain(
            "HEXALITH_RELEASE_PUBLISH_ENABLED",
            customMessage: "AC20: the retired freeze variable must not remain in the resulting architecture.");

        string releaseWorkflow = CiGovernanceTests.StripYamlComments(
            File.ReadAllText(Path.Combine(root, ".github/workflows/release.yml")));
        string publisherWorkflow = CiGovernanceTests.StripYamlComments(
            File.ReadAllText(Path.Combine(root, ".github/workflows/release-publish.yml")));
        releaseWorkflow.ShouldContain("workflow_dispatch:");
        releaseWorkflow.ShouldContain("environment: production");
        releaseWorkflow.ShouldContain("uses: ./.github/workflows/release-publish.yml");
        publisherWorkflow.ShouldContain("environment: production");
        releaseWorkflow.ShouldNotContain("HEXALITH_RELEASE_PUBLISH_ENABLED");
    }

    [Fact]
    public void PartialPublishIncident_TypedRecord_IsProducedAndWiredIntoPublishAndVerification() {
        // AC14/AC19 (T5 "partial-publication incident path"): the helper produces the typed
        // record (runtime proof), and both the publisher and the independent verifier are
        // wired to record observed divergence through it.
        string root = CiGovernanceTests.RepositoryRoot();
        string output = Path.Combine(Path.GetTempPath(), $"fc-partial-publish-incident-{Guid.NewGuid():N}.json");

        CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(root, [
            "eng/release_evidence.py",
            "partial-publish-incident",
            "--manifest", Path.Combine(root, "tests/ci-governance/fixtures/release-manifest-structure-valid.json"),
            "--output", output,
            "--phase", "package-push",
            "--tag", "v9.9.9-governance-probe",
        ]);

        result.ExitCode.ShouldBe(0, $"partial-publish-incident must produce the typed record: {result.Error}");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(output));
        doc.RootElement.GetProperty("decision_contract").GetString().ShouldBe("frontcomposer.partial-publish-incident.v1");
        doc.RootElement.GetProperty("failed_phase").GetString().ShouldBe("package-push");
        (doc.RootElement.GetProperty("next_owner_action").GetString() ?? string.Empty)
            .ShouldContain("reconcile", customMessage: "AC14: the incident must direct owner-led reconciliation.");

        string orchestrator = File.ReadAllText(Path.Combine(root, "eng/release_prepublish.py"));
        orchestrator.ShouldContain("_record_incident", customMessage: "AC14: the publisher must record incidents on push divergence.");
        orchestrator.ShouldContain("\"post-seal-verification\"", customMessage: "AC14: pre-push audit divergence must be a typed incident phase.");
        string verifier = CiGovernanceTests.StripYamlComments(
            File.ReadAllText(Path.Combine(root, ".github/workflows/release-evidence.yml")));
        verifier.ShouldContain("partial-publish-incident", customMessage: "AC19: the verifier must record incidents for observed divergence.");
    }

    [Fact]
    public void ClassifyRelease_HealthyDryRunEvidence_CleanExitGate_ReturnsExit0() {
        // Review VG-1 (2026-07-18): the `--dry-run-clean-exit` CLI exit gate is what
        // `prepare --non-publishing` (the only pre-CI proof of the full chain) depends on,
        // and the healthy carve-out empties the blocking list — the exact case the gate's
        // pre-review `and blocking` guard made unreachable. This traverses the REAL CLI
        // exit gate over a hermetically staged healthy evidence set (self-consistent
        // sealed manifest + on-disk artifacts under a temp work root, built by
        // tests/ci-governance/stage_release_state.py) and pins exit 0. Reverting the gate
        // to `... and blocking:` makes this test fail.
        string root = CiGovernanceTests.RepositoryRoot();
        string workRoot = Path.Combine(Path.GetTempPath(), $"fc-clean-exit-{Guid.NewGuid():N}");
        try {
            CiGovernanceTests.ProcessResult staging = CiGovernanceTests.RunPython(root, [
                "tests/ci-governance/stage_release_state.py", "evidence", root, workRoot,
            ]);
            staging.ExitCode.ShouldBe(0, $"staging must succeed: {staging.Error}");

            string output = Path.Combine(workRoot, "readiness.json");
            CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(root, [
                "eng/release_evidence.py",
                "classify-release",
                "--root", workRoot,
                "--evidence", Path.Combine(workRoot, "evidence.json"),
                "--evidence-root", Path.Combine(workRoot, "release-evidence"),
                "--require-publishable",
                "--dry-run-clean-exit",
                "--output", output,
            ]);

            result.ExitCode.ShouldBe(0, $"a HEALTHY dry-run must take the clean exit: {result.Error}");
            result.Error.ShouldContain(
                "would-be-publishable",
                customMessage: "the clean exit must announce the would-be-publishable dry-run classification.");
            using JsonDocument decision = JsonDocument.Parse(File.ReadAllText(output));
            decision.RootElement.GetProperty("classification").GetString().ShouldBeOneOf("ready", "fallback-approved");
            decision.RootElement.GetProperty("publish_authorized").GetBoolean().ShouldBeFalse(
                "a dry-run can never be publish-authorized, only would-be-publishable.");
        }
        finally {
            if (Directory.Exists(workRoot)) {
                Directory.Delete(workRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void PrepublishPublisher_PostSealArtifactMutation_FailsClosedBeforePush() {
        // Review VG-2 (2026-07-18): the publisher's exact-byte pre-push audit was only
        // source-string pinned; this is the runtime negative. A staged, fully authorized
        // release state (ready + publish_authorized=true) whose artifact bytes were
        // mutated AFTER sealing must fail closed at publish time — typed
        // post-seal-verification incident, no push attempted — even though every static
        // string pin would still pass.
        string root = CiGovernanceTests.RepositoryRoot();
        string workRoot = Path.Combine(Path.GetTempPath(), $"fc-publish-mutation-{Guid.NewGuid():N}");
        try {
            CiGovernanceTests.ProcessResult staging = CiGovernanceTests.RunPython(root, [
                "tests/ci-governance/stage_release_state.py", "publish", root, workRoot, "--corrupt-artifact",
            ]);
            staging.ExitCode.ShouldBe(0, $"staging must succeed: {staging.Error}");
            string stagedVersion = staging.Output.Trim().Split('\n')[^1].Trim();

            CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(
                root,
                ["eng/release_prepublish.py", "publish", "--version", stagedVersion, "--work-root", workRoot],
                new Dictionary<string, string> { ["NUGET_API_KEY"] = "governance-probe-not-a-key" });

            result.ExitCode.ShouldBe(1, "post-seal artifact mutation must fail the publish.");
            result.Output.ShouldContain("FAIL-CLOSED", customMessage: "the refusal must be an explicit fail-closed phase failure.");
            result.Output.ShouldNotContain("pushed ", customMessage: "no artifact may be pushed after a failed pre-push audit.");
            result.Output.ShouldNotContain("push failed", customMessage: "the failure must occur BEFORE the push loop, not inside it.");
            using JsonDocument incident = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(workRoot, "release-evidence", "partial-publish-incident.json")));
            incident.RootElement.GetProperty("decision_contract").GetString().ShouldBe("frontcomposer.partial-publish-incident.v1");
            incident.RootElement.GetProperty("failed_phase").GetString().ShouldBe(
                "post-seal-verification",
                "the divergence is pre-push post-seal mutation, not a push-phase failure.");
        }
        finally {
            if (Directory.Exists(workRoot)) {
                Directory.Delete(workRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void PrepublishPublisher_VersionAuditMismatch_FailsClosedBeforePush() {
        // Review VG-2 (2026-07-18): second runtime layer — an internally consistent,
        // authorized release state whose sealed rows carry a DIFFERENT version than the
        // one semantic-release supplies must trip the per-row audit (not the manifest
        // re-verification), record the typed incident, and never reach the push loop.
        // Inverting the audit's version comparison routes the failure into the push loop
        // (package-push incident), which the phase assertion below catches.
        string root = CiGovernanceTests.RepositoryRoot();
        string workRoot = Path.Combine(Path.GetTempPath(), $"fc-publish-version-audit-{Guid.NewGuid():N}");
        try {
            CiGovernanceTests.ProcessResult staging = CiGovernanceTests.RunPython(root, [
                "tests/ci-governance/stage_release_state.py", "publish", root, workRoot,
            ]);
            staging.ExitCode.ShouldBe(0, $"staging must succeed: {staging.Error}");

            CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(
                root,
                ["eng/release_prepublish.py", "publish", "--version", "9.9.9-governance-audit-mismatch", "--work-root", workRoot],
                new Dictionary<string, string> { ["NUGET_API_KEY"] = "governance-probe-not-a-key" });

            result.ExitCode.ShouldBe(1, "a manifest/semantic-release version divergence must fail the publish.");
            result.Output.ShouldContain(
                "manifest version differs from semantic-release version",
                customMessage: "the per-row version audit must be the tripped guard.");
            result.Output.ShouldNotContain("pushed ", customMessage: "no artifact may be pushed after a failed pre-push audit.");
            using JsonDocument incident = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(workRoot, "release-evidence", "partial-publish-incident.json")));
            incident.RootElement.GetProperty("failed_phase").GetString().ShouldBe(
                "post-seal-verification",
                "the audit failure is pre-push; a package-push phase here means the audit was bypassed.");
        }
        finally {
            if (Directory.Exists(workRoot)) {
                Directory.Delete(workRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void PrepublishPublisher_UnpreparedRepository_RefusesToPush() {
        // AC10/AC11 runtime negative: invoking the publisher outside a prepared, authorized
        // release context must fail closed before any push. Whichever guard trips first
        // (missing NUGET_API_KEY, missing sealed manifest, unauthorized readiness, or the
        // governance-probe version audit), the exit is non-zero and fail-closed — and no
        // `dotnet nuget push` is ever reached (the probe version can never match a sealed
        // manifest row).
        string root = CiGovernanceTests.RepositoryRoot();

        CiGovernanceTests.ProcessResult result = CiGovernanceTests.RunPython(root, [
            "eng/release_prepublish.py",
            "publish",
            "--version", "0.0.0-governance-probe",
        ]);

        result.ExitCode.ShouldBe(1, "the publisher must fail closed outside a prepared, authorized release context.");
        result.Output.ShouldContain("FAIL-CLOSED", customMessage: "AC10: the refusal must be an explicit fail-closed phase failure.");
    }
}
