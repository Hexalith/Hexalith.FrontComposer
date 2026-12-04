# FrontComposer architecture validation

29 November 2026 · GOV-1 dependency provenance and publication governance

> **Verdict: FAIL — revision required before G-8 implementation or `GOV-ACCEPT-2` source acceptance can proceed against this spine.** Five independent Reviewer Gate lenses identified **4 Critical, 14 High, 14 Medium, and 5 Low** findings after consolidation (deduplicated from 58 raw findings). All 7 High and both spine-relevant Medium findings from the November 21 validation closed cleanly, deterministic `lint_spine.py` passed with 0 findings, all 75 local links resolved, and all 6 cryptographic golden vectors verified bit-for-bit. However, the 2026-11-19 same-repository `release-publish.yml` OIDC cutover introduced Critical publisher-boundary, workflow-output, closed-schema, and fallback-digest gaps, alongside two live GitHub API/SLSA schema mismatches and four unrecorded post-November-19 release tags (`v6.0.1`–`v6.3.0`).

The validation inspected the working GOV-1 spine (`architecture-gov-1-2026-07-19.md`, updated `2026-11-29`), its planning/contract/spec/runtime companions, live external API documentation, and the brownfield repository at `HEAD` `3534155e6721b5f8b8ae2f8f7527eddba150ca6b`. No architecture or repository source files were modified.

## Reviewer Gate summary

| Lens | Verdict | Critical | High | Medium | Low | Full Review |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| Deterministic Lint (`lint_spine.py`) | **PASS** | 0 | 0 | 0 | 0 | 0 findings · 20 AD IDs valid |
| Rubric Walker (Good-Spine Checklist) | **REVISE** | 0 | 2 | 4 | 3 | [review-rubric-validate-2026-11-29.md](reviews/review-rubric-validate-2026-11-29.md) |
| Current-Fit & Web Reality-Check | **FAIL** | 0 | 2 | 3 | 2 | [review-current-fit-validate-2026-11-29.md](reviews/review-current-fit-validate-2026-11-29.md) |
| Adversarial Divergence | **FAIL** | 3 | 7 | 5 | 1 | [review-adversarial-validate-2026-11-29.md](reviews/review-adversarial-validate-2026-11-29.md) |
| Security & Supply-Chain Threat Model | **FAIL** | 1 | 5 | 4 | 2 | [review-security-validate-2026-11-29.md](reviews/review-security-validate-2026-11-29.md) |
| Companion & Brownfield Code-Drift | **REVISE** | 0 | 4 | 8 | 2 | [review-code-drift-validate-2026-11-29.md](reviews/review-code-drift-validate-2026-11-29.md) |
| **Consolidated (deduplicated)** | **FAIL** | **4** | **14** | **14** | **5** | **37 unique findings** |

## Critical findings

### C-1. Define publisher-owned run-bound artifacts across the `release-publish.yml` failure boundary

GitHub Actions drops `workflow_call.outputs` whenever a called job fails or is cancelled, and AD-15 Priority 1(e) forces `publish-publication-candidate` to exit non-`success` on every publisher-side `rejected-before-publication` and every mid-publication failure. Because the spine defines only four run-bound artifacts (none uploaded by `release-publish.yml`), `publication_started=true`, `prepublication_denial`, `release-evidence.json`, and `provenance-attestation.json` / `attestation-fallback-authorization.json` are lost on every failure path—breaking the mandatory Priority 1 zero-external-bytes regression case.

- **Action (Spine update):** Define two closed, publisher-owned run-bound Actions artifacts in AD-15/AD-18/AD-19: (1) `publication-started-<run_id>-<run_attempt>` (`hexalith.publication-started.v1`), uploaded immediately before the first external GitHub Release or NuGet write; and (2) `release-publisher-evidence-<run_id>-<run_attempt>`, uploaded under `if: always()` whenever `publish-publication-candidate` enters `production`, carrying `publisher-result.json` plus any generated manifest and attestation/fallback file. Bind its digest in `release-verification-handoff.v3` and consume via Actions Artifact REST rather than `workflow_call.outputs`.
- **Refs:** Spine L318–321, L370–372, L706–713, L789–801, L830–838, L883–911, L936–938, L1022–1030, L1298–1313, L1350. [Adversarial ADV-01](reviews/review-adversarial-validate-2026-11-29.md) · [Rubric RW-02](reviews/review-rubric-validate-2026-11-29.md)

### C-2. Close the same-repository `release-publish.yml` self-verification circularity and unprotected rollout window

Under the 2026-11-19 OIDC amendment, AD-12 requires a new `.github/workflows/release-publish.yml` to land on `main` *before* policy authorization, yet relies on `release-publish.yml` to verify itself inside `production`. Because NuGet.org Trusted Publishing checks only `(repository, filename, environment)` and never workflow blob SHA-256, an unauthorized or hostile `release-publish.yml` on `main` can skip self-verification and call `NuGet/login` directly. Furthermore, `release.yml` has no mandatory unprotected pre-call blob gate to stop queuing a `production` approval request for an unauthorized `release-publish.yml`, and `release-publish.yml` is omitted from AD-12 `RELEASE_DEFINITION_FILES`/`FALLBACK_INVALIDATION_FILES` and top-level `frontcomposer.gov1-split-conformance.v1`.

- **Action (Owner decision + spine update):** Require an unprotected pre-call gate in `release.yml` (pinned Builds action) verifying both `release.yml` and `release-publish.yml` blobs against `ci_handoff.dependency_policy.commit` before scheduling the `release:` job; document publisher self-verification as defense-in-depth alongside human diff review of workflow changes before `production` approval; and add `.github/workflows/release-publish.yml` to `RELEASE_DEFINITION_FILES`, `FALLBACK_INVALIDATION_FILES`, and conformance packet `publisher_blob_sha256`.
- **Refs:** Spine L100–134, L463–484, L505–508, L655, L681, L1101–1108, L1216–1261, L1488–1495. [Security SEC-01](reviews/review-security-validate-2026-11-29.md) · [Code-Drift CD-04](reviews/review-code-drift-validate-2026-11-29.md)

### C-3. Enumerate the complete closed top-level schema of `hexalith.release-evidence.v4`

AD-9, AD-14, and Consistency Conventions declare `hexalith.release-evidence.v4` strictly closed, duplicate-rejecting, and whole-object sealed (`seal.hash` over all non-`seal` members), yet AD-17 specifies only 5 GOV-1 members (`dependency_graph`, `dependency_policy`, `quality_run`, `attestation`, `workflow_provenance`). A `Hexalith.Builds` publisher action and FrontComposer's `eng/release_evidence.py` verifier will diverge on the remaining top-level members (packages, symbols, SBOM, checksums, checks, version, tag, candidate) and reject one another's `seal.hash` on every release.

- **Action (Spine update):** Enumerate the exact closed top-level member set (`exactly {...}`) and nested sub-schemas/sort keys of `hexalith.release-evidence.v4` in AD-17, paired with a mandatory shared golden manifest v4 fixture.
- **Refs:** Spine L322, L687–700, L1069–1088, L1240–1241, L1298–1300, L1349. [Adversarial ADV-02](reviews/review-adversarial-validate-2026-11-29.md)

### C-4. Close `package_set_fingerprint`, `FALLBACK_INVALIDATION_FILES`, and split-codebase `helper_version` in AD-9's fallback digest

AD-9's fallback approval digest fails across the split FrontComposer/Builds boundary on three independent inputs: (1) `package_set_fingerprint` has no defined canonical projection; (2) `FALLBACK_INVALIDATION_FILES` is open-ended and omits `.github/workflows/release-publish.yml` (present in `eng/release_evidence.py:132` `RELEASE_DEFINITION_FILES` but absent from `FALLBACK_INVALIDATION_FILES` L157–175); and (3) `helper_version` (`__version__`) is undefined across two separate codebases (FrontComposer `eng/release_evidence.py` vs candidate-free `Hexalith.Builds` publisher actions).

- **Action (Spine update):** Define `package_set_fingerprint` explicitly (closed projection and whether `.snupkg` rows are included/excluded), close `FALLBACK_INVALIDATION_FILES` and `RELEASE_DEFINITION_FILES` in AD-12 (including `.github/workflows/release-publish.yml` and stating `eng/publication_candidate.py` / `eng/release_compatibility.py` membership), pin one authoritative `helper_version` source in split mode, and add a cross-unit fallback-digest golden vector.
- **Refs:** Spine L324–345, L370–375, L505–509, L1256–1262; `eng/release_evidence.py` L129–175. [Adversarial ADV-03](reviews/review-adversarial-validate-2026-11-29.md) · [Code-Drift CD-04](reviews/review-code-drift-validate-2026-11-29.md) · [Rubric RW-05](reviews/review-rubric-validate-2026-11-29.md) · [Current-Fit CF-06](reviews/review-current-fit-validate-2026-11-29.md)

## High findings

### H-1. Move `can_admins_bypass: false` check off `/actions/runs/{run_id}/approvals`

AD-9 requires each `/approvals` row's `environments[*]` entry to match `can_admins_bypass: false`. Live GitHub REST API docs confirm `/approvals` `environments[*]` returns only `{id, node_id, name, url, html_url, created_at, updated_at}`; `can_admins_bypass` lives on `GET /repos/{owner}/{repo}/environments/production`. A literal fail-closed verifier rejects every live fallback approval.

- **Action (Spine update):** Match `/approvals` `environments[*].{id, name}` to the sampled `GET /environments/production` object and assert `can_admins_bypass == false` on that environment object.
- **Refs:** Spine L349–362 (L355–357). [Current-Fit CF-01](reviews/review-current-fit-validate-2026-11-29.md)

### H-2. Align AD-19 SLSA v1 provenance predicate, Fulcio X.509 extensions, and Sigstore root/timestamp checks with live `actions/attest`

AD-19 asserts `runDetails.builder.id` is the `release-publish.yml` workflow URI and rejects extra `externalParameters` fields. In GitHub's `workflow/v1` provenance, `runDetails.builder.id` typically identifies the runner (`https://github.com/actions/runner/github-hosted`), while the signing workflow URI/digest live in Fulcio X.509 extensions (`BuildSignerURI` / `BuildSignerDigest` / `RunInvocationURI` — critical under same-repo OIDC where every FrontComposer workflow shares `build-signer-digest == candidate`), and `workflow_dispatch` may emit `externalParameters.inputs`. Sigstore TUF root pinning and Rekor/RFC 3161 timestamping are also unspecified, and no live `actions/attest@v4.2.0` golden bundle exists.

- **Action (Spine update + golden bundle capture):** Capture a real `actions/attest` bundle from `workflow_dispatch` → `workflow_call` on `ubuntu-24.04`; explicitly bind Fulcio X.509 `SAN`/`BuildSignerURI`, `BuildConfigURI`, `SourceRepositoryID`, `RunInvocationURI`, TUF root/timestamping, actual `runDetails.builder.id`, and `workflow_dispatch` `inputs`.
- **Refs:** Spine L120–125, L1263–1296. [Current-Fit CF-02](reviews/review-current-fit-validate-2026-11-29.md) · [Security SEC-10](reviews/review-security-validate-2026-11-29.md)

### H-3. Reconcile AD-13 static closure local-reference rule with AD-12 same-repository `release-publish.yml` onboarding

On PR #2 (`C2 != C1`), a policy-only commit adds a `release` row citing `row.reusable.commit = C1` (an ancestor of `event_base`), optionally paired with a fixture caller under `tests/ci-governance/fixtures/`. AD-13 requires local `uses: ./.github/workflows/release-publish.yml` to resolve inside `caller`'s commit (`C2`), causing both AD-13 and `eng/workflow_source_closure.py:828–848` to fail closed on every onboarding PR. AD-13 also omits whether `.hexalith/builds-execution/` or local FrontComposer composite actions (`./.github/actions/...`) are permitted inside `release-publish.yml`.

- **Action (Spine update):** Resolve `.github/workflows/release-publish.yml` from `row.reusable.commit` during PR-gate policy validation (even for fixture callers) and from `candidate` at runtime; forbid local FrontComposer composite actions and `.hexalith/builds-execution/` inside `release-publish.yml`.
- **Refs:** Spine L463–484, L662–682; `eng/workflow_source_closure.py` L828–848. [Rubric RW-01](reviews/review-rubric-validate-2026-11-29.md) · [Adversarial ADV-04](reviews/review-adversarial-validate-2026-11-29.md)

### H-4. Close `production` branch-restriction bypass (`protected_branches: true` and `type: "tag"` policies)

AD-18 accepts `protected_branches == true` (allowing deployments from *any* protected branch, not only `main`) and omits `type == "branch"` on custom deployment branch policies (allowing `{name: "main", type: "tag"}`). Either path can mint NuGet OIDC tokens from off-`main` refs while evading `release-evidence.yml`'s `branches: [main]` trigger.

- **Action (Spine update):** Reject `protected_branches == true`; require `custom_branch_policies == true` and exactly one policy `{name: "main", type: "branch"}` with zero `type == "tag"` entries.
- **Refs:** Spine L1101–1103, L1130–1135, L1177–1182, L1471–1473, L1592–1593. [Security SEC-02](reviews/review-security-validate-2026-11-29.md) · [Adversarial ADV-16](reviews/review-adversarial-validate-2026-11-29.md)

### H-5. Enforce `environment_protection`, `/approvals`, `run_attempt == 1`, and multi-owner `approver != actor` pre-publication

Deferring environment protection, deployment reviewer authorization, `run_attempt == 1`, and distinct-approver verification (`approver != dispatching_actor/triggering_actor` when `len >= 2`) to post-release lets an admin bypass, non-owner reviewer, re-run (`run_attempt > 1`), or transient `prevent_self_review` TOCTOU toggle publish irreversible NuGet packages and GitHub Releases (and produce a false-green `compliant-candidate` on a TOCTOU toggle).

- **Action (Spine update):** Require pinned publisher code in `release-publish.yml` to verify all four invariants before attestation and `NuGet/login`, and enforce `approver != actor` identically in `release-evidence.yml`.
- **Refs:** Spine L354–362, L376–377, L812–814, L1122, L1137–1188, L1252–1308. [Security SEC-03](reviews/review-security-validate-2026-11-29.md)

### H-6. Close builder-to-publisher trust leaks (`concurrency` / `workflow_call` inputs, inner `.nupkg`/`.nuspec` scanning, candidate-free handoff emitter)

GitHub evaluates `concurrency: governed-release-nuget-<version>` before any publisher step runs, conflicting with single-job topology and no candidate inputs; there is no closed `workflow_call` input contract, no `${{ }}`-in-`run:` ban, and no `inputs.version == descriptor.release_plan.version` assertion. In addition, inner `.nupkg`/`.snupkg` ZIPs and `.nuspec` `<id>`/`<version>` are not scanned/bound against a prior-base policy package inventory (`tools/release-packages.json` is candidate-controlled), and `emit-verification-handoff` is not mandated to be candidate-free.

- **Action (Spine update):** Define a closed `workflow_call` input contract (or static `governed-release-nuget-production` lock), require `inputs.version == descriptor.release_plan.version`, ban `${{ }}` interpolation in `run:` across governed workflows, move expected package IDs into prior-base policy and scan inner `.nupkg`/`.snupkg` + `.nuspec` (with DTD/XXE disabled and pre-existing `.signature.p7s` rejected), and mandate candidate-free `emit-verification-handoff`.
- **Refs:** Spine L261–275, L706–713, L815–818, L1216–1260, L1298–1318. [Security SEC-04](reviews/review-security-validate-2026-11-29.md) · [Adversarial ADV-09](reviews/review-adversarial-validate-2026-11-29.md)

### H-7. Eliminate raw-text `.hexalith/builds-execution/` closure carve-out and forbid job-level `container:`/`services:`

AD-13's 6-line raw-text regex carve-out for `.hexalith/builds-execution/` and literal-substring `run:` check can be bypassed by shell quoting, variable concatenation, or symlinks, while job-level `container:` and `services:` are unchecked (allowing mutable attacker-controlled containers on `ubuntu-24.04`).

- **Action (Spine update):** Remove `.hexalith/builds-execution/` from protected workflows in favor of external SHA-pinned `uses: Hexalith/Hexalith.Builds/...@<40-hex>`, explicitly forbid job-level `container:`, `services:`, and custom `defaults.run.shell`, and require strict YAML AST parsing.
- **Refs:** Spine L662–682, L1117–1120; `eng/workflow_source_closure.py` L4–10, L42–56. [Security SEC-05](reviews/review-security-validate-2026-11-29.md)

### H-8. Disable rebase and fast-forward merges on `main` to protect `head_sha^1` and AD-16 lineage

Deferred repository hardening forbids squash merges for governance records but leaves rebase-and-merge and fast-forward merges allowed on `main`. A single 2-commit PR rebase-merged onto `main` puts Commit 1 (policy change) directly at `head_sha^1` of Commit 2 (workflow change), defeating both AD-12 delayed activation and AD-16 first-parent lineage in one PR.

- **Action (Spine update):** Mandate merge-commits-only (`allowed_merge_methods: ["merge"]`) on `main` in AD-12, AD-16, and Deferred repository-control hardening.
- **Refs:** Spine L424–434, L1053–1058, L1473–1475. [Security SEC-06](reviews/review-security-validate-2026-11-29.md)

### H-9. Fix single-owner non-squashed PR commit-signature verification for GitHub `web-flow` merge commits

Under a no-bypass `main` ruleset with non-squashed merge commits, GitHub's merge commit `M` on `main`'s first-parent history always has `M.committer.login == "web-flow"`, never `signer`. A verifier checking `M` rejects 100% of valid single-owner ledger signoffs and G-8 conformance approvals that a `pr.head.sha` (`M^2`) verifier accepts.

- **Action (Spine update):** Specify authenticating the 2-parent merge commit `M` via `GET /repos/{owner}/{repo}/commits/{M}/pulls` with `M^2 == pr.head.sha` and `M.verification.verified == true`, while enforcing `verification.verified == true`, `verification.reason == "valid"`, and `author.login == committer.login == signer` (excluding `web-flow` auto-signing) on every commit in `M^1..M^2`.
- **Refs:** Spine L981–997, L1473–1478, L1628–1639. [Adversarial ADV-05](reviews/review-adversarial-validate-2026-11-29.md) · [Security SEC-07](reviews/review-security-validate-2026-11-29.md)

### H-10. Close AD-8 / AD-12a projected-owner build routing, Compile-blob materialization, and canonical digest shapes

Two coupled AD-12a seams remain under-specified: (1) AD-8 never routes a changed `consumer_source_projections` owner (whose disposition is `evidence-only`) to build `consumer_repository` (`FrontComposer`) or defines when the two sealed Compile blobs are materialized into isolated builds; and (2) AD-12a never defines the exact canonical JSON projection for `inventory_sha256` / `root_selectors_sha256` / `consumer_configuration_sha256`, the JSON types of `source_files` / `compile_links`, or whether `consumer_projection_transition.profiles` is an overlay vs full replacement.

- **Action (Spine update):** Define affected-consumer build routing and Compile-blob materialization in AD-8/AD-12a, pin exact AD-5 canonical projections and JSON types for all AD-12a fields, and declare `transition.profiles` a strict key-by-key overlay over existing top-level `profiles`.
- **Refs:** Spine L297–312, L524–576. [Adversarial ADV-06 & ADV-07](reviews/review-adversarial-validate-2026-11-29.md)

### H-11. Define a mechanical AD-16 `builds_execution_sha` action-path predicate and ancestry rule

AD-16 requires "exact owner-accepted Builds implementation-action coordinates" and excludes "unrelated actions" without enumerating which Builds `action.path` values qualify or stating whether Git commit ancestry in `Hexalith.Builds` from `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` is required alongside FrontComposer first-parent policy history.

- **Action (Spine update):** Name the exact closed Builds implementation-action `path` set that admits a FrontComposer Release `builds_execution_sha`, and state explicitly whether Builds Git ancestry from `a8a50859...` is required or policy-history membership alone governs.
- **Refs:** Spine L110–115, L1053–1059, L1579–1580. [Adversarial ADV-08](reviews/review-adversarial-validate-2026-11-29.md)

### H-12. Pin `release.yml` / `release-publish.yml` YAML job IDs, API display names, and Shape (iii) lookup keys

Moving `build-publication-candidate` directly into `release.yml` changes its default Jobs API display name from `release / build-publication-candidate` unless `name:` is explicitly set; YAML job IDs cannot contain `/` or spaces while Jobs API returns display names only; and Shape (iii) checks a publisher caller key in `release_run.job_results` without pinning the closed job IDs or clarifying how off-`main` deferred sentinels reconcile YAML keys with Jobs API names without reading the branch workflow.

- **Action (Spine update):** Pin exact YAML job IDs (`release` for the reusable call, explicit builder/auth IDs) and display `name`s in AD-15 and AD-19, and specify off-`main` Jobs API verification semantics.
- **Refs:** Spine L97–105, L722–729, L765–770, L815–828, L1155–1160, L1216–1217. [Adversarial ADV-10](reviews/review-adversarial-validate-2026-11-29.md) · [Rubric RW-03](reviews/review-rubric-validate-2026-11-29.md)

### H-13. Reconcile four post-2026-11-19 release tags (`v6.0.1`–`v6.3.0`) and `6.2.0` baseline against NC-35/NC-36 and G-1

Git contains four release tags created *after* the 2026-11-19 09:36/09:40 UTC NC-35 literal-`false` stop readbacks (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`), and `Directory.Build.targets:5` / `eng/release_compatibility.py:17` validate against published `6.2.0`. Spine L82, `nonconformance-register-2026-09-08.md`, `prd.md` (14 missing tags instead of 18), `prd-addendum-2026-09-08.md`, `gov-1`, `g2-request`, and `owner-decisions.md` all stop at `v6.0.0`.

- **Action (Owner decision + spine & companion update):** Record Release Owner accounting for `v6.0.1`–`v6.3.0` and the current live `HEXALITH_RELEASE_PUBLISH_ENABLED` state in NC-35/NC-36, then update Spine L82, the nonconformance register, PRD G-1 (18 tags), and affected companions.
- **Refs:** Spine L82; `nonconformance-register-2026-09-08.md` L49, L85–100; `prd.md` L19, L34, L39, L492, L633, L659; `Directory.Build.targets` L5; `eng/release_compatibility.py` L17. [Code-Drift CD-02](reviews/review-code-drift-validate-2026-11-29.md)

### H-14. Reconcile superseded cross-repo "split reusable", two-PR, and pre-Nov-19 halt wording in modified companions

Before `GOV-ACCEPT-2` seals companion digests, modified working-tree companions still contradict the 2026-11-29 spine: `FC-DEP-1` (L154, L170–172, L216–223, L235–236, L257) and `epics.md` (L666, L3112, L3195) still specify the rejected cross-repository Builds reusable topology; `spec-g8-split-publisher-credential-contract.md` (L55) still mandates unconditional two-PR conformance; and `gov-1`, `FC-DEP-1`, `g2-request`, and `epic-17-context.md` still report pre-Nov-19 NC-35 `true` / unapproved-runbook status.

- **Action (Companion sync):** Align `FC-DEP-1`, `epics.md`, `spec-g8-split-publisher-credential-contract.md`, `gov-1`, `g2-request`, and `epic-17-context.md` with the 2026-11-19 OIDC amendment, owner-count PR protocol, and dated Nov 19/29 receipts before `GOV-ACCEPT-2` digest capture.
- **Refs:** [Code-Drift CD-01 & CD-03](reviews/review-code-drift-validate-2026-11-29.md) · [Rubric RW-09](reviews/review-rubric-validate-2026-11-29.md)

## Medium and Low findings

| ID | Severity | Finding & Recommended Action | Sources |
| --- | --- | --- | --- |
| **M-1** | Medium | **`release-incident-preservation.yml` trigger/inputs/candidate fallback.** Define trigger (`workflow_dispatch` on `refs/heads/main` with live-`main` parity), closed run/attempt inputs, and fallback to Release API `head_sha` when handoffs are absent/quarantined. Spine L424–428, L1011–1039, L1110–1117. | [RW-04](reviews/review-rubric-validate-2026-11-29.md) · [SEC-06](reviews/review-security-validate-2026-11-29.md) |
| **M-2** | Medium | **GitHub Rulesets API rule name.** Replace `require_signed_commits: true` with `{"type": "required_signatures"}` at Spine L984, L1477. | [CF-03](reviews/review-current-fit-validate-2026-11-29.md) |
| **M-3** | Medium | **Python 3.14 vs `ubuntu-24.04` Python `3.12.3`.** Document `3.12.3` as the GitHub-hosted runner baseline in AD-5/`Stack` and mandate Python 3.12+ stdlib compatibility under AD-12's no-install rule. Spine L208, L500–501, L1373–1380. | [CF-04](reviews/review-current-fit-validate-2026-11-29.md) |
| **M-4** | Medium | **`Stack` refresh, `NuGet/login`, `NUGET_USER`, and OIDC containment.** Refresh stale Sep 8 upstream versions (Git `2.56.1`, Python `3.14.8`/`3.15.2`, `upload-artifact` `v7.0.2`, `attest` `v4.2.2`), add `NuGet/login` (`v1.2.0`, `8d196754…`), govern `NUGET_USER` source, and add Trusted Publishing policy revocation to AD-15/Deferred containment. Spine L1041–1046, L1106, L1371–1381, L1482. | [CF-05](reviews/review-current-fit-validate-2026-11-29.md) · [RW-06](reviews/review-rubric-validate-2026-11-29.md) · [SEC-11](reviews/review-security-validate-2026-11-29.md) |
| **M-5** | Medium | **Object-array sort keys.** Pin exact ordinal sort-key tuples for `required_reviewers`, `approval.approvers`, and `subject-checksums` / `statement.subject`. Spine L357–372, L946, L1127–1129, L1263–1279. | [ADV-11](reviews/review-adversarial-validate-2026-11-29.md) |
| **M-6** | Medium | **Ledger determinism (`incident.phase`, unpublished `version`/`tag`, `github_release_id`).** Add a closed `incident.phase` table with tie-breaking, specify `release.{version,tag}`/`ledger.tag` nullability when `published == false`, and type `github_release_id` as positive safe integer or `null`. Spine L785–789, L809, L866–879, L940–946. | [ADV-12](reviews/review-adversarial-validate-2026-11-29.md) |
| **M-7** | Medium | **`post_release` policy selection.** Clarify in AD-15 L850–852 & G-8 L1587–1589 that `ledger.evaluator` always authenticates against `verification.run.head_sha^1` (not `ci_handoff.dependency_policy.commit`). Spine L424–431, L850–852, L1581–1590. | [ADV-13](reviews/review-adversarial-validate-2026-11-29.md) |
| **M-8** | Medium | **G-8 conformance packet details.** Pin allowed `(workflow_path, job_name, event)` tuples, `hostile_candidate` 1-parent `workflow_run.head_sha`, and **unpadded** base64url for `<!-- bmad-review:... -->`. Spine L1502–1597. | [ADV-14](reviews/review-adversarial-validate-2026-11-29.md) |
| **M-9** | Medium | **`release_owner_logins` case/immutability.** Require ASCII-lowercase unique logins (or immutable `{login, user_id}` objects) and compare `api_login.lower()` consistently. Spine L358–359, L998–1003, L1152–1179, L1357. | [ADV-15](reviews/review-adversarial-validate-2026-11-29.md) · [SEC-07](reviews/review-security-validate-2026-11-29.md) |
| **M-10** | Medium | **AD-9 fallback `created_at <= observed_at` & server clock.** Require `created_at <= server_observed_at <= expires_at` using GitHub API server timestamps to block future-dated indefinite fallbacks. Spine L342, L361–362. | [SEC-07](reviews/review-security-validate-2026-11-29.md) |
| **M-11** | Medium | **Archive, 302 redirect, and `asset_name` hardening.** Extend AD-7 ZIP caps to non-candidate artifacts; add LFH==CD & anti-polyglot checks; restrict 302 targets to an HTTPS host allowlist (covering Release assets, blocking private/IP literals); require ASCII case-insensitive `asset_name` uniqueness. Spine L253–275, L488–495, L1030, L1247–1255. | [SEC-08](reviews/review-security-validate-2026-11-29.md) |
| **M-12** | Medium | **Git object acquisition hardening.** Enforce `100644` mode before reading blobs (reject `120000` symlinks); reject leading `-` / `:` and require `--`; mandate isolated Git env/flags (`fetch.fsckObjects=true`, `http.followRedirects=false`, `git config --no-includes --blob`). Spine L149–174, L264, L392–403, L1341–1344. | [SEC-09](reviews/review-security-validate-2026-11-29.md) |
| **M-13** | Medium | **Brownfield sync & register drift.** Add `eng/publication_candidate.py` & tests to Structural Seed; reconcile AD-7 archive `resource_limits` policy keys; track untracked 3-tuple diff key in `eng/dependency_graph.py:861` and `ubuntu-latest` drift; reconcile AD-12a same-`owner_commit` transition check (`eng/dependency_graph.py:2811`); refresh stale `61dcd07f`/`053b2008` notes. | [RW-05](reviews/review-rubric-validate-2026-11-29.md) · [CD-06–09](reviews/review-code-drift-validate-2026-11-29.md) · [CF-07](reviews/review-current-fit-validate-2026-11-29.md) |
| **M-14** | Medium | **Superseded Deferred receipt links & 4 open Nov 21 runtime-arch companion items.** Update Spine L1482–1483 to Nov 29 runbook/source-digest receipts; resolve schema fingerprints, quickstart registration, active navigation, and `QueryRequest` 3.0.0 target in `project-docs/architecture.md` & `planning-artifacts/architecture.md`. | [CD-05, CD-10–12](reviews/review-code-drift-validate-2026-11-29.md) · [RW-08](reviews/review-rubric-validate-2026-11-29.md) |
| **L-1** | Low | **Unused `issues: write` / `pull-requests: write` scopes.** Remove legacy Semantic Release scopes from AD-18 L1104 publisher delegation. | [SEC-11](reviews/review-security-validate-2026-11-29.md) |
| **L-2** | Low | **AD-18 `[ADOPTED]` badge, recovery schema & transition retirement bound.** Add `[ADOPTED]` to AD-18 L1090; specify `hexalith.release-evidence-recovery.v1` for `.github/release-evidence-recovery.json` (L1425) and retirement enforcement for `consumer_projection_transition` (L537–548). | [RW-07](reviews/review-rubric-validate-2026-11-29.md) · [SEC-12](reviews/review-security-validate-2026-11-29.md) |
| **L-3** | Low | **AD-7 archive `path depth` definition.** Specify segment count (`len(path.split("/")) <= 8`, max 7 `/`) vs slash count at Spine L262. | [ADV-16](reviews/review-adversarial-validate-2026-11-29.md) |
| **L-4** | Low | **Spine header & metadata hygiene.** Trim copy-pasted McpCli banner wording ("below") at L42, expand `companions:` at L34–37, and update `gov-1` frontmatter `updated:`. | [CD-14](reviews/review-code-drift-validate-2026-11-29.md) |
| **L-5** | Low | **Open Nov 21 runtime-arch diagnostic IDs.** Include `HFC0001` and `HFC4001` and link `docs/diagnostics/diagnostic-registry.json` in `project-docs/architecture.md` L355. | [CD-13](reviews/review-code-drift-validate-2026-11-29.md) |

## Closure of November 21 findings

All **7 High** findings and **both spine-relevant Medium** findings from [`validation-report-2026-11-21.md`](validation-report-2026-11-21.md) closed cleanly in the 2026-11-29 spine (AD-12a two-revision transition, CI-retained G-8 packet aligned with PRD §7, raw-vs-canonical digest rules + verified regression example, 4-member wire vs 3-member policy lookup + verified vectors, stage-scoped conformance equalities, `review_state: "not-requested"` skipped publisher, Priority 1–6 disposition precedence, deferred sentinel v1, and 4-tuple graph diff key), as did the `SPEC.md` / `owner-decisions.md` Low finding. Only the five runtime-architecture companion items (`M-14`, `L-5`) remain open in `project-docs/architecture.md` and `planning-artifacts/architecture.md`.

## Checks and reviewed sources

| Check | Result on 29 November 2026 |
| --- | --- |
| BMad spine lint (`lint_spine.py`) | **Pass** — 0 findings (`ok: true`), all 20 AD IDs (`AD-1`–`AD-19` + `AD-12a`) intact. |
| Local Markdown links & anchors | **Pass** — 75/75 local references resolved across `architecture-gov-1-2026-07-19.md` (11), `planning-artifacts/architecture.md` (32), and `project-docs/architecture.md` (32). |
| Cryptographic golden vectors | **Pass** — AD-5 policy example (`8199bcf7…`: raw `ca0b7b72…`, canonical `7a8cadff…`) and all 4 AD-13 CI/Release wire & policy digests reproduced bit-for-bit. |
| 9 governance-source LF digests | **Pass** — All 9 working-tree files match `spec-17-1` L576–584 bit-for-bit. |
| Committed dependency graph (`HEAD`) | **Pass** — `python3 eng/dependency_graph.py validate --commit 3534155e6721b5f8b8ae2f8f7527eddba150ca6b` exited 0 (`ok: true`, 76 edges, 9 selectors) under the staged `49d7a9f7` transition. |
| Focused Python unit regressions | **Pass** — 135 tests passed across `test_dependency_handoff`, `test_release_disposition`, `test_release_contract`, `test_publication_candidate`, and `test_workflow_source_closure`. |

| Reviewed document | Raw SHA-256 | LF-normalized SHA-256 |
| --- | --- | --- |
| [GOV-1 architecture spine](architecture-gov-1-2026-07-19.md) | `d9ddb6a8f9d83b32bfe86ef3bb422679a45214376d3da9aaa31454d9e676841f` | `b26a74f574e7ec622c42793c40a22f4b9e8b846dea4bfce9e10d11fb1826b79c` |
| [Planning architecture](../architecture-frontcomposer/architecture-frontcomposer.md) | `012f9b3fa7f9a434707734c6539adb9b3e7870a352c55e2f23af6044f3ecf1ed` | `19c4bdf975213ba869dc76448bfdef9bea5c0f4234c2d50ef3901498aacd0ff5` |
| [Runtime architecture](../../project-docs/architecture.md) | `10f799777c1db7d9a2d57b87056c6075b5277be28a5aa3c77a7fbf0e641a91cd` | `a4093bfa47cd209016c2f0d9a3f3053f09c6fb3cb1a9af829854499ddfaf5826` |

Evaluated against FrontComposer `HEAD` `3534155e6721b5f8b8ae2f8f7527eddba150ca6b` plus working-tree edits on 13 tracked planning/contract/implementation files. Individual lens reviews: [Rubric](reviews/review-rubric-validate-2026-11-29.md) · [Current-Fit](reviews/review-current-fit-validate-2026-11-29.md) · [Adversarial](reviews/review-adversarial-validate-2026-11-29.md) · [Security](reviews/review-security-validate-2026-11-29.md) · [Companion & Code-Drift](reviews/review-code-drift-validate-2026-11-29.md).
