# Security & Supply-Chain Threat-Model Review — GOV-1 Architecture Spine

- **Target:** [`ARCHITECTURE-SPINE.md`](../ARCHITECTURE-SPINE.md) (1,652 lines, `updated: 2026-11-29`)
- **Context inspected:** [`spec-g8-split-publisher-credential-contract.md`](../../../../implementation-artifacts/spec-g8-split-publisher-credential-contract.md), [`.github/workflows/release.yml`](../../../../../.github/workflows/release.yml), [`.github/workflows/release-publish.yml`](../../../../../.github/workflows/release-publish.yml), [`.github/workflows/release-evidence.yml`](../../../../../.github/workflows/release-evidence.yml), [`eng/workflow_source_closure.py`](../../../../../eng/workflow_source_closure.py), [`eng/dependency-graph-policy.json`](../../../../../eng/dependency-graph-policy.json)
- **Lens:** Security & Supply-Chain Threat-Model (ad-hoc high-criticality gate)
- **Date:** 2026-11-29
- **Verdict:** **FAIL** — 1 Critical, 5 High, 4 Medium, 2 Low real architectural gaps identified.

---

## Executive Summary

The GOV-1 / G-8 spine establishes an unusually rigorous supply-chain architecture: closed-world committed-object graph collection, delayed prior-base policy activation, privilege-separated build/publication, streaming ZIP verification, and immutable post-release ledger accounting. However, migrating the protected publisher from a cross-repository `Hexalith.Builds` reusable workflow to a **same-repository `release-publish.yml` OIDC Trusted Publishing topology** (2026-11-19 amendment) fundamentally alters the workflow trust boundary in ways the spine has not yet fully closed.

The highest-risk architectural gaps are:
1. **Self-verification circularity during `release-publish.yml` rollout (`SEC-01`, Critical):** AD-12 requires new `release-publish.yml` revisions to land on `main` *before* policy authorization, yet relies on `release-publish.yml` to verify itself after entering `production`, without requiring a pre-environment gate in `release.yml`.
2. **`production` branch-restriction bypass (`SEC-02`, High):** AD-18 accepts `protected_branches: true` (which permits *any* protected branch, not only `main`) and fails to assert `type == "branch"` on custom deployment policies—allowing an off-`main` protected branch or `"main"` tag to obtain NuGet OIDC tokens while evading `release-evidence.yml`.
3. **Missing pre-publication enforcement of `environment_protection`, `approvers`, `run_attempt == 1`, and multi-owner separation of duties (`SEC-03`, High):** These checks are deferred to post-release verification, allowing irreversible NuGet/GitHub publication via admin bypass, non-owner reviewers, re-runs (`run_attempt > 1`), or brief `prevent_self_review` toggles.
4. **Builder-to-publisher trust leaks (`SEC-04`, High):** Untrusted builder outputs feed `concurrency: governed-release-nuget-<version>` without a closed `workflow_call` contract or `inputs.version == descriptor.release_plan.version` check; inner `.nupkg`/`.snupkg` ZIPs and `.nuspec` `<id>`/`<version>` are not scanned/bound against a prior-base package inventory; and `emit-verification-handoff` is not required to be candidate-free.
5. **Static workflow closure evasion (`SEC-05`, High)** and **first-parent rebase-merge bypass of AD-12 `head_sha^1` & AD-16 lineage (`SEC-06`, High).**

Findings below strictly separate **real architectural gaps in the spine** from **explicitly bounded residual trust assumptions** (summarized in the final section).

---

## Summary Table

| ID | Severity | Title | Spine Citations |
| --- | --- | --- | --- |
| `SEC-01` | **Critical** | Same-Repository `release-publish.yml` Self-Verification Circularity & Unprotected Rollout Window | Amendment L100–116, L126–134; AD-12 L463–484, L505–508; AD-13 L655, L681; AD-18 L1101–1108; AD-19 L1216–1217, L1252–1261; Deferred L1488–1495 |
| `SEC-02` | **High** | `production` Branch-Restriction Bypass via `protected_branches: true` and Unchecked Tag Policies | AD-18 L1101–1103, L1130–1135, L1177–1182; Deferred L1471–1473, L1592–1593 |
| `SEC-03` | **High** | Pre-Publication Publisher Omits Live `environment_protection`, `approvers`, `run_attempt == 1`, and Multi-Owner Self-Review Checks | AD-9 L354–362, L376–377; AD-15 L812–814; AD-18 L1122, L1137–1188; AD-19 L1252–1308 |
| `SEC-04` | **High** | Compromised Builder Can Spoof `workflow_call` Inputs / Bypass Concurrency Lock, Smuggle Rogue `.nupkg`/`.nuspec` Content, and Forge Handoff | AD-7 L261–275; AD-12 L505–508; AD-15 L706–713, L786–801; AD-19 L1216–1260, L1298–1318 |
| `SEC-05` | **High** | Static Workflow Closure Bypass via Raw-Text `.hexalith/builds-execution/` Regex Carve-Out and Unchecked `container:`/`services:` | AD-13 L662–682; AD-18 L1117–1120 |
| `SEC-06` | **High** | Prior-Base Activation (`head_sha^1`) and AD-16 First-Parent Lineage Bypass via Multi-Commit Rebase/Fast-Forward Merge | AD-12 L424–434; AD-16 L1053–1058; Deferred L1473–1475 |
| `SEC-07` | **Medium** | AD-9 Fallback Missing `created_at <= observed_at` Check, Mutable `release_owner_logins`, `helper_version` Scope Gap, and Single-Owner `web-flow` Signing Ambiguity | AD-9 L328–343, L357–362; AD-12 L419–420, L505–508; AD-15 L956–958, L992–1000; AD-18 L1128, L1167; Deferred L1633–1638 |
| `SEC-08` | **Medium** | Unbounded Non-Candidate Archives, Missing 302 Redirect Host/IP Allowlist & Release-Asset Redirect Gap, and Case-Insensitive `asset_name` Collisions | AD-7 L253–275; AD-12 L488–495; AD-15 L1030; AD-19 L1247–1255 |
| `SEC-09` | **Medium** | Closed-World Git Object Acquisition Hardening Gaps (Symlinked Blobs, Leading-Hyphen Injection, Ambient Git Config, `.gitmodules` Duplicate Keys) | AD-2 L149–156; AD-3 L158–174; AD-6 L229–240; AD-7 L264; AD-10 L392–403; Conventions L1341, L1344 |
| `SEC-10` | **Medium** | Incomplete Attestation Verification Contract: Unspecified Sigstore Trust Root / Timestamp Policy and Missing Fulcio X.509 Extensions | AD-19 L1263–1296 |
| `SEC-11` | **Low** | Legacy `issues: write` / `pull-requests: write` Delegated Scopes and Ungoverned Mutable `vars.NUGET_USER` | AD-18 L1103–1106; AD-19 L1256–1260, L1300; `.github/workflows/release-publish.yml` L16–17, L44, L50 |
| `SEC-12` | **Low** | Unbounded `consumer_projection_transition` Lifetime / `profiles` Scope and Unspecified `.github/release-evidence-recovery.json` Schema | AD-12a L537–548; AD-15; Structural Seed L1425 |

---

## Detailed Findings (Real Architectural Gaps)

### `SEC-01` (`Critical`) — Same-Repository `release-publish.yml` Self-Verification Circularity & Unprotected Rollout Window

- **Spine Citations:** 2026-11-19 Amendment (L100–116, L126–134), AD-12 (L463–484, L505–508), AD-13 (L655, L681), AD-18 (L1101–1108), AD-19 (L1216–1217, L1252–1261), Deferred (L1469–1481, L1488–1495).
- **Threat / Attack Path:**
  Under the pre-amendment cross-repository topology, the protected publisher YAML lived in `Hexalith.Builds` at a pinned 40-hex commit; a commit to `Hexalith.FrontComposer` could never alter the publisher workflow itself without changing the `uses:` SHA in `release.yml`. Under the 2026-11-19 same-repository OIDC topology, `release.yml` calls `uses: ./.github/workflows/release-publish.yml`, which GitHub Actions loads **from the candidate commit `C`**.
  1. **Circular self-verification:** AD-12 (L478–482) explicitly requires a new `.github/workflows/release-publish.yml` to land on `main` *before* it is authorized in `eng/dependency-graph-policy.json` ("a new `release-publish.yml` lands first on `main` without release eligibility, is then authorized in a policy-only commit citing that merged commit, and activates for subsequent candidates once that policy becomes the active base"). Yet the spine relies on `release-publish.yml` to verify itself once invoked ("The FrontComposer publisher verifies its own actual commit and blob under AD-12", L681; L483). If a hostile or backdoored `release-publish.yml` lands on `main` during this rollout window (or in single-owner mode where `required_approving_review_count: 0`, L1477), the hostile `release-publish.yml` simply omits self-verification and `HEXALITH_RELEASE_PUBLISH_ENABLED` checks and calls `NuGet/login` directly. Because NuGet.org Trusted Publishing checks only `(repository, job_workflow_ref filename, environment)` and **never** checks workflow blob SHA-256 or `eng/dependency-graph-policy.json`, NuGet issues a live 1-hour publication key.
  2. **Missing pre-environment gate in `release.yml`:** When `release.yml` itself is untouched and only `release-publish.yml` changed on `main`, the spine does not mandate that `release.yml`'s unprotected pre-call job authenticate `candidate:.github/workflows/release-publish.yml` against `ci_handoff.dependency_policy.commit`'s `evaluator_authorizations.release` **and abort before scheduling the `release:` job**. Without that pre-call gate, dispatching `release.yml` on the intermediate rollout commit still queues a `production` deployment approval request in GitHub UI, where the Release Owner has no platform-enforced indicator that `release-publish.yml` is unauthorized in prior-base policy.
  3. **Omission from definition/invalidation lists:** `.github/workflows/release-publish.yml` is missing from `RELEASE_DEFINITION_FILES` and `FALLBACK_INVALIDATION_FILES` (AD-12 L505–508), and `frontcomposer.gov1-split-conformance.v1` binds `caller_blob_sha256` (`release.yml`) at top level without a corresponding `publisher_blob_sha256` (Deferred L1488–1495).
- **Trust-Boundary Impact:** Collapses the AD-12 delayed-activation guarantee for `release-publish.yml` whenever an unauthorized `release-publish.yml` commit reaches `main` and triggers a `production` approval; exposes OIDC NuGet credentials and `contents: write` / `attestations: write` to un-authorized workflow code.
- **Concrete Mitigation:**
  1. Require an explicit unprotected pre-call check in `release.yml` (executed using pinned Builds actions, before the `release:` job is eligible via `if:`) that authenticates both `candidate:.github/workflows/release.yml` and `candidate:.github/workflows/release-publish.yml` blob SHA-256 hashes against `ci_handoff.dependency_policy.commit`'s `evaluator_authorizations.release` row—ensuring an unauthorized `release-publish.yml` never even requests `production` approval.
  2. Explicitly re-state in AD-12/AD-13/AD-18 that self-verification inside `release-publish.yml` is **defense-in-depth against accidental drift**, not a cryptographic boundary against a compromised `release-publish.yml` commit on `main`; therefore require human inspection of the exact workflow diff on `main` before approving `production` whenever `.github/workflows/release*.yml` changed since the prior release.
  3. Add `.github/workflows/release-publish.yml` to `RELEASE_DEFINITION_FILES`, `FALLBACK_INVALIDATION_FILES`, and `frontcomposer.gov1-split-conformance.v1` (`publisher_blob_sha256`).

---

### `SEC-02` (`High`) — `production` Branch-Restriction Bypass via `protected_branches: true` and Unchecked Tag Policies

- **Spine Citations:** AD-18 (L1101–1103, L1130–1135, L1177–1182), Deferred (L1471–1473, L1592–1593).
- **Threat / Attack Path:**
  AD-18 states `production` must allow deployments from "`main` only" (L1102–1103, L1472, L1593), but its machine compliance predicate (L1180–1181) accepts either:
  - `(protected_branches == true and custom_branch_policies == false)`, **or**
  - `(custom_branch_policies == true and branches == ["main"])`.
  This creates two platform bypasses:
  1. **Any other protected branch bypasses `main`:** In GitHub, `protected_branches: true` allows deployments to `production` from **any** branch matching any branch protection rule or ruleset (e.g., `release/*`, `staging`, or a branch with weaker review rules). An attacker with write access to any second protected branch can commit a hostile `.github/workflows/release.yml` + `.github/workflows/release-publish.yml` on that branch (removing `DISPATCH_REF == refs/heads/main` and all verification checks) and trigger `workflow_dispatch` on that branch.
  2. **Tag policy named `"main"`:** GitHub's `GET /environments/production/deployment-branch-policies` returns entries with `{id, name, type}` where `type` is `"branch"` or `"tag"`. Because AD-18 (L1134–1135) projects only string `branches` without checking `type == "branch"`, a tag policy `{name: "main", type: "tag"}` satisfies `branches == ["main"]` and permits deploying from a Git tag named `main`.
  3. **NuGet OIDC & ledger evasion:** NuGet.org's `GitHubTokenPolicyValidator` checks repository + workflow path (`release-publish.yml`) + environment (`production`), not `@refs/heads/main`. Moreover, `release-evidence.yml` triggers on `workflow_run: branches: [main]`, so an off-`main` `workflow_dispatch` publication **never even triggers post-release verification or records an incident in the ledger**.
- **Trust-Boundary Impact:** Full bypass of `main` branch protection, AD-12 prior-base policy, AD-13 CI handoff authentication, and AD-15 post-release incident detection.
- **Concrete Mitigation:**
  1. Tighten AD-18's compliance predicate to **reject `protected_branches == true`** and require strictly `protected_branches == false and custom_branch_policies == true`.
  2. Project `{name, type}` from `GET /environments/production/deployment-branch-policies` and require **exactly one** policy entry matching `{name: "main", type: "branch"}` with zero `type: "tag"` entries.

---

### `SEC-03` (`High`) — Pre-Publication Publisher Omits Live `environment_protection`, `approvers`, `run_attempt == 1`, and Multi-Owner Self-Review Checks

- **Spine Citations:** AD-9 (L354–362, L376–377), AD-15 (L812–814, L886–890), AD-18 (L1122, L1137–1188), AD-19 (L1252–1308).
- **Threat / Attack Path:**
  Three critical authorization invariants are enforced only *post-release* (after irreversible NuGet/GitHub publication) or omitted altogether:
  1. **Normal attested path skips `environments/production` and `/approvals` before `NuGet/login`:** AD-18 (L1122) defines `environment_protection` as state "sampled after the Release run completes", and AD-19 never instructs `release-publish.yml` to verify `environments/production` or `GET /actions/runs/<run_id>/approvals` before minting attestations or calling `NuGet/login`. If an admin temporarily enables `can_admins_bypass: true` (the current live baseline per L1470), removes `required_reviewers`, or adds a non-Release-Owner collaborator to `production` reviewers, `release-publish.yml` publishes immutable packages to NuGet.org and creates an immutable GitHub Release before `release-evidence.yml` flags the incident.
  2. **`run_attempt > 1` is not rejected pre-publication:** AD-18 (L1137–1142) rejects `run_attempt > 1` only at AD-15 Priority 5 (`non-compliant` / `partial-publish-incident`) during post-release classification (and AD-9 L376–377 even assumes attempt 2 can execute the publisher). Clicking "Re-run failed jobs" on a Release run lets `release-publish.yml` execute on `run_attempt == 2` and publish immutable packages while `GET /actions/runs/<run_id>/approvals` conflates attempt-1 and attempt-2 approvals.
  3. **TOCTOU self-review bypass in multi-owner mode:** Neither AD-9 (L354–360), AD-18 (L1166–1169), nor AD-19 checks that at least one authorized approver in `approvers` is **distinct from `dispatching_actor` and `triggering_actor`** (and `requested_by` for fallback) when `len(release_owner_logins) >= 2`. Because `environment_protection` is sampled only after the Release run completes, a rogue Release Owner with admin privileges (or colluding admin) can toggle `prevent_self_review: false`, self-dispatch and self-approve a release, publish to NuGet.org, and toggle `prevent_self_review: true` back before `release-evidence.yml` runs—resulting in a **false-green `compliant-candidate`** ledger record.
- **Trust-Boundary Impact:** Enables unauthorized single-actor or bypassed-review publication of immutable NuGet packages and GitHub Releases, violating the core invariant *"Only pre-publication authorization may authorize; post-publication verification never authorizes"* (L75).
- **Concrete Mitigation:**
  1. Mandate in AD-18 and AD-19 that pinned publisher code in `release-publish.yml` verifies **before attestation and before `NuGet/login`**: (a) `github.run_attempt == 1`; (b) live `GET /environments/production` + `deployment-branch-policies` satisfies the tightened AD-18 compliance predicate (`can_admins_bypass: false`, nonempty `required_reviewers`, `prevent_self_review: true` when `len(release_owner_logins) >= 2`, `main`-only branch policy); (c) live `GET /actions/runs/<run_id>/approvals` has at least one `approved` `production` review from `release_owner_logins`; and (d) when `len(release_owner_logins) >= 2`, at least one authorized approver is distinct from `dispatching_actor`, `triggering_actor`, and (for fallback) `requested_by`.
  2. Enforce check (d) identically in `release-evidence.yml`'s AD-18 `"approved"` predicate so a transient `prevent_self_review` toggle cannot produce `compliant-candidate`.

---

### `SEC-04` (`High`) — Compromised Builder Can Spoof `workflow_call` Inputs / Bypass Concurrency Lock, Smuggle Rogue `.nupkg`/`.nuspec` Content, and Forge Handoff

- **Spine Citations:** AD-7 (L261–275), AD-12 (L505–508), AD-15 (L706–713, L786–801), AD-19 (L1216–1260, L1298–1318).
- **Threat / Attack Path:**
  Because `build-publication-candidate` executes untrusted candidate MSBuild targets, `npm ci`, Semantic Release, and test code, a compromised candidate commit has arbitrary code execution inside the builder job. Three boundary leaks allow it to manipulate the protected publisher and post-release verifier:
  1. **Untrusted `workflow_call` inputs & concurrency lock bypass:** AD-19 (L1301) specifies `concurrency: governed-release-nuget-<version>` on the publisher job "with the already validated canonical version bytes". GitHub Actions evaluates `concurrency.group` *before* any publisher step runs, so `<version>` must arrive via a `workflow_call` input from `release.yml` sourced from the untrusted builder's outputs. The spine defines no closed `workflow_call` input contract, no ban on `${{ inputs.* }}` / `${{ needs.*.outputs.* }}` interpolation in `run:` scripts (current `release.yml` L301–302 interpolates `${{ needs.plan-release.outputs.version }}` directly inside `run:`), and no requirement that `release-publish.yml` assert `inputs.version == descriptor.release_plan.version`. A compromised builder can output a dummy `version` to bypass the `governed-release-nuget-<version>` concurrency lock while placing a colliding real version in `publication-candidate.json`.
  2. **Unscanned inner `.nupkg`/`.snupkg` ZIPs & candidate-controlled package inventory:** AD-7's strict ZIP scanner applies only to the outer `publication-candidate-*.zip` archive, not to the inner `.nupkg`/`.snupkg` ZIP archives. AD-19 does not require the candidate-free publisher to inspect each `.nupkg`'s `.nuspec` (with XXE/DTD disabled) to verify `<id>` and `<version>` against a **prior-base policy-declared package inventory** and `release_plan.version`, nor to reject duplicate member names, LFH-vs-CD mismatches, symlinks, path traversal, or pre-existing `.signature.p7s` inside `.nupkg`/`.snupkg`. Because `tools/release-packages.json` is neither in `eng/dependency-graph-policy.json` nor in `RELEASE_DEFINITION_FILES`, a compromised candidate can alter its own package inventory to publish a rogue package ID owned by the same NuGet account, or craft a `.nupkg` with duplicate ZIP entries that exploit parser differentials against AD-19's undefined "normalized ZIP members" check (L1317).
  3. **Candidate-executing `emit-verification-handoff` job:** AD-15 and AD-19 never specify that the `emit-verification-handoff` job in `release.yml` must be candidate-free. If it checks out `github.sha` and runs candidate `eng/dependency_handoff.py` (as current `release.yml` L410–550 does), a compromised candidate controls `release-verification-handoff.json`, including `publish_gate_variable` (which has no historical GitHub API for `release-evidence.yml` to independently verify) and `prepublication_denial`.
- **Trust-Boundary Impact:** Breaks AD-19's builder-to-publisher isolation, enabling script injection if `${{ }}` is interpolated, concurrency-lock bypass, unauthorized NuGet package ID/version publication, ZIP parser-differential smuggling inside `.nupkg`, and handoff forgery.
- **Concrete Mitigation:**
  1. Define a closed `workflow_call` input schema for `release-publish.yml`; forbid `${{ }}` expression interpolation in `run:` blocks across all governed workflows (mandate `env:` marshaling + strict regex validation); and require `release-publish.yml` to fail closed unless `inputs.version == descriptor.release_plan.version`.
  2. Move the expected NuGet package ID inventory (currently `tools/release-packages.json`) into prior-base `eng/dependency-graph-policy.json`. Require pinned publisher and post-release verifier code to run AD-7's ZIP scanner on every `.nupkg`/`.snupkg` (rejecting duplicate entries, LFH-vs-CD mismatches, unsafe paths, and pre-existing `.signature.p7s`), parse `.nuspec` with DTD/entity expansion disabled to assert `<id>` and `<version>` match the active policy inventory and `release_plan.version`, and formally specify exact byte-comparison semantics for "normalized ZIP members" in AD-19.
  3. Explicitly mandate in AD-15, AD-18, and AD-19 that `emit-verification-handoff` in `release.yml` is **candidate-free** (no FrontComposer checkout) and executes only closure-pinned Builds actions.

---

### `SEC-05` (`High`) — Static Workflow Closure Bypass via Raw-Text `.hexalith/builds-execution/` Regex Carve-Out and Unchecked `container:`/`services:`

- **Spine Citations:** AD-13 (L662–682), AD-18 (L1117–1120); implementation context: `eng/workflow_source_closure.py` (L4–10, L42–56).
- **Threat / Attack Path:**
  1. **Trivial bypass of `.hexalith/builds-execution/` static carve-out:** AD-13 (L665–673) resolves local `uses: ./.hexalith/builds-execution/...` by matching `repository: Hexalith/Hexalith.Builds`, `ref: <40-hex>`, and `path: .hexalith/builds-execution` over **raw blob text (comment lines included)** within six lines of each other, and relies on rejecting any `run:` step whose text contains the literal string `.hexalith/builds-execution`. An attacker can trivially evade the literal substring check using shell quoting, variable concatenation, or globs (e.g., `d=".hexalith/builds-""execution"; cp payload.yml "$d/Github/initialize-build/action.yml"` or `cd .hexalith && mv evil builds-execution`), or by committing a symlink at `.hexalith` in a candidate checkout before `actions/checkout` populates `.hexalith/builds-execution`. The static closure certifies the pinned Builds action bytes while runtime executes attacker-controlled YAML/code.
  2. **Unchecked job-level `container:` and `services:` images:** AD-13 (L680–681) rejects Docker *actions* (`action.yml` `runs.using: docker`), but neither AD-13 nor AD-18 forbids job-level `container:` or `services:` keys in workflow YAML. A job declaring `runs-on: ubuntu-24.04` plus `container: image: attacker/backdoor:latest` introduces zero `uses:` references, passes `workflow_source_closure.py` and runner-label assertions, and runs every step inside a mutable attacker-controlled container with full access to job tokens and OIDC endpoints.
  3. **Custom line-based YAML subset parser differentials:** Relying on regex/line scanning over raw text rather than a strict YAML 1.2 AST creates differential parsing risks against GitHub Actions' real YAML parser (e.g., flow-style mappings `{uses: ...}`, multi-line folded scalars, quoted keys beyond simple `'uses'`/`"uses"`, or comment-embedded regex matches inside block scalars).
- **Trust-Boundary Impact:** Allows arbitrary un-audited code execution inside a workflow blob certified by `eng/workflow_source_closure.py`, subverting AD-12/AD-13 evaluator closure integrity.
- **Concrete Mitigation:**
  1. Remove the `.hexalith/builds-execution/` local checkout carve-out from `release-publish.yml`, `release-evidence.yml`, and `release-incident-preservation.yml` entirely—invoke pinned Builds composite actions directly via external SHA-pinned `uses: Hexalith/Hexalith.Builds/Github/<action>@<40-hex-sha>`. If retained for `ci.yml`/builder, forbid any `run:` step preceding the `.hexalith/builds-execution/` usage and reject symlinks at `.hexalith` / `.hexalith/builds-execution`.
  2. Explicitly forbid job-level `container:`, `services:`, and custom `defaults.run.shell` in AD-13 and AD-18 static governance assertions.
  3. Mandate strict YAML AST parsing (rejecting duplicate keys, anchors, aliases, merge keys, custom tags, and flow-style mappings in job/step definitions) instead of raw-text regex matching.

---

### `SEC-06` (`High`) — Prior-Base Activation (`head_sha^1`) and AD-16 First-Parent Lineage Bypass via Multi-Commit Rebase/Fast-Forward Merge

- **Spine Citations:** AD-12 (L424–434), AD-16 (L1053–1058), Deferred (L1473–1475).
- **Threat / Attack Path:**
  1. **Single-PR delayed-activation & AD-16 lineage bypass via rebase-merge:** AD-12 (L424–428) resolves the active policy for `post_release` (`release-evidence.yml`) and `incident_recovery` (`release-incident-preservation.yml`) from `head_sha^1` ("preserving prior-base activation"). Similarly, AD-16 (L1054–1055) admits Builds commits by walking the first-parent history of `main` and requiring each policy revision to have become the active base of a later `main` commit. However, Deferred (L1474) only requires *"non-squashed merge for governance records"*—it does **not** disable **rebase-and-merge** or **fast-forward merge** on `main`. If a single PR containing two commits—Commit 1 modifying `eng/dependency-graph-policy.json` (adding an unauthorized Builds pin, `post_release`/`incident_recovery` closure, or `release_owner_logins`) and Commit 2 modifying `release-evidence.yml` / `release-incident-preservation.yml`—is rebase-merged onto `main`, Commit 1 lands directly as `head_sha^1` of Commit 2 on `main`'s first-parent chain. This allows **one PR to both introduce and immediately activate** a policy change, defeating both AD-12 `head_sha^1` delayed activation and AD-16 lineage admission.
  2. **Unspecified ref/head freshness for `release-incident-preservation.yml`:** AD-12/AD-15/AD-18 do not specify `release-incident-preservation.yml`'s trigger event or mandate that `github.ref == 'refs/heads/main'` and `github.sha == live main` before evaluating `head_sha^1`. Dispatching `incident_recovery` against a stale commit or non-`main` ref (especially combined with `SEC-02`) could evaluate a retired `head_sha^1` policy containing a revoked `incident_recovery` closure or former `release_owner_logins`.
- **Trust-Boundary Impact:** Breaks the foundational invariant *"every trust input activates only from an already-merged revision, never from the candidate under evaluation"* (L52–53) for `post_release`, `incident_recovery`, and AD-16 lineage admission.
- **Concrete Mitigation:**
  1. Mandate in AD-12, AD-16, and Deferred repository-control hardening that `main` enforces **merge-commits-only** (`allowed_merge_methods: ["merge"]`—explicitly disabling squash merge, rebase merge, and fast-forward merge in repository settings and ruleset), so every merged PR advances `main`'s first-parent chain by exactly one commit.
  2. Explicitly specify `release-incident-preservation.yml`'s trigger (`workflow_dispatch` on `refs/heads/main` only) and require live `github.sha == refs/heads/main` authentication before resolving `head_sha^1`.

---

### `SEC-07` (`Medium`) — AD-9 Fallback Missing `created_at <= observed_at` Check, Mutable `release_owner_logins`, `helper_version` Scope Gap, and Single-Owner `web-flow` Signing Ambiguity

- **Spine Citations:** AD-9 (L328–343, L357–362), AD-12 (L419–420, L505–508), AD-15 (L956–958, L992–1000), AD-18 (L1128, L1167), Deferred (L1633–1638).
- **Threat / Attack Path:**
  1. **Future-dated `created_at` creates an indefinite fallback window:** AD-9 checks `expires_at > created_at`, `expires_at - created_at <= 24h` (L342), and `observed_at <= expires_at` (L361–362), but omits **`created_at <= observed_at`** (and any bound against GitHub server-side `run.created_at`). A request with `created_at: "2099-12-31T00:00:00Z"` and `expires_at: "2099-12-31T23:59:59Z"` passes all stated rules and remains valid for decades. Additionally, `observed_at` relies on the runner's local clock rather than a GitHub server-authenticated timestamp (e.g., `run.created_at` or API HTTP `Date`).
  2. **Mutable GitHub logins in `release_owner_logins`:** `eng/dependency-graph-policy.json` binds only GitHub username strings (L1357), which are mutable (renameable) and matched case-insensitively by GitHub, even though AD-9 (L357) and AD-18 (L1128) already receive immutable numeric GitHub `user_id`s from the API. A renamed or recycled username could misbind Release Owner authority.
  3. **`eng/release_evidence.py` excluded from `FALLBACK_INVALIDATION_FILES` on a false premise:** AD-9 (L331–334) excludes `eng/release_evidence.py` content from `FALLBACK_INVALIDATION_FILES` because "helper content is outside the digest by design, covered by the exact AD-12/AD-18/AD-19 evaluator closure." In fact, `workflow_source_closure.py` covers only YAML `uses:` workflow/action blobs, not FrontComposer's `eng/release_evidence.py` (which still executes in CI/builder).
  4. **Single-owner `web-flow` commit signing ambiguity:** AD-15 (L993–995) and Deferred (L1634–1635) require `verification.verified == true` with "GitHub author/committer equal to `signer`", without clarifying whether GitHub Web UI / GraphQL API `createCommitOnBranch` auto-signing (`committer.login == "web-flow"`, which requires only a compromised PAT/session rather than a local signing key) is rejected.
- **Trust-Boundary Impact:** Weakens time-bounding of attestation fallbacks, weakens actor identity pinning against username changes, creates an unhashed helper gap in fallback invalidation, and leaves single-owner commit-signing strength ambiguous.
- **Concrete Mitigation:**
  1. Require `created_at <= server_run_created_at + 300s` (or `created_at <= server_observed_at <= expires_at`) using GitHub API server timestamps rather than solely the runner's local clock.
  2. Upgrade `release_owner_logins` to bind immutable `{login, user_id}` objects (matching authoritatively on `user_id` and recording canonical `login`).
  3. Clarify whether `helper_version` comes from the Builds-pinned publisher helper (already bound by `builds_execution_sha`) and add `eng/release_evidence.py` to `FALLBACK_INVALIDATION_FILES` if candidate-side logic remains relevant.
  4. Specify strictly `author.login == signer AND committer.login == signer AND verification.reason == "valid"` (explicitly disallowing `web-flow` auto-signing if local GPG/SSH key proof is required).

---

### `SEC-08` (`Medium`) — Unbounded Non-Candidate Archives, Missing 302 Redirect Host/IP Allowlist & Release-Asset Redirect Gap, and Case-Insensitive `asset_name` Collisions

- **Spine Citations:** AD-7 (L253–275), AD-12 (L488–495), AD-15 (L1030), AD-19 (L1247–1255).
- **Threat / Attack Path:**
  1. **Unbounded non-candidate ZIP archives & outer ZIP polyglot gaps:** AD-7's streaming 512 MiB cap, member/ratio limits, overlap rejection, and `actions/download-artifact` prohibition apply only to "Publication-candidate archive" (L261–267). `dependency-release-handoff-*.zip`, `release-verification-handoff-*.zip`, `release-ledger-record-*.zip`, and conformance packet ZIPs have no AD-7 decompression/bomb ceilings (current `release.yml` L127 and `release-evidence.yml` L169 call `extractall()` directly). Additionally, AD-7's outer ZIP scanner verifies CRC/sizes/ZIP64/overlap but omits explicit **Local File Header (LFH) vs. Central Directory (CD) filename, compression-method, and bit-flag byte-equality** and **rejection of unreferenced prepended/inter-entry/trailing polyglot bytes** (or dual EOCD records).
  2. **HTTP 302 redirect missing host/IP allowlist & Release asset redirect gap:** AD-12 (L490–495) permits following one HTTP 302 `Location` to *any* HTTPS URL without userinfo or non-default port—without an explicit host allowlist (GitHub/Azure artifact storage domains) or rejection of private/link-local/loopback IP literals (`127.0.0.1`, `169.254.169.254`, `[::1]`, RFC 1918). Conversely, "No other redirect target is permitted" (L495) conflicts with GitHub Release asset downloads (`/releases/assets/{id}`), which also return HTTP 302 to `objects.githubusercontent.com` / `release-assets.githubusercontent.com` and require the same `Authorization`-header stripping so GitHub tokens are never leaked to object storage.
  3. **Case-insensitive `asset_name` collisions:** AD-19 (L1248–1250) and AD-15 (L1030) enforce only *ordinal* (case-sensitive) uniqueness on GitHub Release `asset_name`s. A compromised builder emitting `Foo.nupkg` and `foo.nupkg` (or `Release-Evidence.json` and `release-evidence.json`) passes ordinal uniqueness but collides on GitHub Releases / Windows consumers, inducing a mid-publish `partial-publish-incident` or silent overwrite.
- **Trust-Boundary Impact:** DoS via ZIP bombs in handoff archives, ZIP polyglot/parser-differential smuggling, SSRF/credential-leak risk on HTTP 302 handling, and builder-induced partial-publish incidents via case collisions.
- **Concrete Mitigation:**
  1. Extend AD-7's streaming ZIP scanner (with smaller ceilings, e.g., 16 MiB raw / 16 members / 64 MiB uncompressed for handoff & ledger archives) to every downloaded Actions artifact, and add LFH==CD filename/method/flag equality plus strict rejection of unreferenced prepended/inter-record/trailing bytes (no polyglots).
  2. Restrict 302 `Location` targets to an explicit HTTPS hostname allowlist (GitHub Actions artifact storage and GitHub Release asset storage domains), reject IP literals and private/link-local/loopback resolutions, and explicitly include GitHub Release asset downloads under the same single-hop credential-stripped 302 policy.
  3. Require **ASCII case-insensitive uniqueness** for all `asset_name` values in AD-19 and AD-15.

---

### `SEC-09` (`Medium`) — Closed-World Git Object Acquisition Hardening Gaps (Symlinked Blobs, Leading-Hyphen Injection, Ambient Git Config, `.gitmodules` Duplicate Keys)

- **Spine Citations:** AD-2 (L149–156), AD-3 (L158–174), AD-6 (L229–240), AD-7 (L264), AD-10 (L392–403), Consistency Conventions (L1341, L1344).
- **Threat / Attack Path:**
  1. **Symlinked `.gitmodules` / catalog / policy / workflow blobs:** AD-7 (L264) rejects symlinks (`120000`) only during contract-tree materialization, not when reading `.gitmodules`, `Directory.Packages.props`, `eng/dependency-graph-policy.json`, or workflow blobs from committed trees. A `120000` symlink entry read via `git cat-file blob <commit>:<path>` returns symlink-target text as if it were regular file content.
  2. **Leading-hyphen argument & revspec injection:** AD-3 and Consistency Conventions (L1341, L1344) forbid absolute paths, backslashes, `.`, `..`, and control characters, but allow leading `-` on repository owner/name segments and gitlink paths (and `:` in paths). Passing unguarded candidate gitlink paths to `git` commands without `--` end-of-options separators risks Git option/revspec injection.
  3. **Ambient Git config, missing `fetch.fsckObjects=true`, and Git HTTP redirects:** AD-10 (L401–402) forbids `http.sslVerify=false`, credential helpers, and protocol widening, but does not require isolating the Git process from ambient runner configuration (`GIT_CONFIG_NOSYSTEM=1`, `GIT_CONFIG_GLOBAL=/dev/null`, `-c core.hooksPath=/dev/null`, `-c core.fsmonitor=false`), enabling object/collision integrity verification (`-c transfer.fsckObjects=true -c fetch.fsckObjects=true`), explicitly restricting protocols (`-c protocol.allow=never -c protocol.https.allow=always`), and disabling Git HTTP redirects (`-c http.followRedirects=false`, since Git's default `initial` follows redirects on the initial fetch).
  4. **`.gitmodules` `git config --blob` parser edge cases:** Missing explicit `--no-includes` requirement (preventing `[include]`/`[includeIf]` config injection) and explicit rejection of duplicate `url` or `path` keys within a single `[submodule "..."]` section or orphaned `.gitmodules` sections lacking a corresponding gitlink.
- **Trust-Boundary Impact:** Compromised candidate or submodule commits (or ambient runner state in candidate-executing jobs) can confuse `.gitmodules`/catalog parsing, trigger Git option/config injection, or contaminate bare-store acquisition.
- **Concrete Mitigation:**
  1. Require tree-mode verification (`100644` regular file only; reject `120000` symlinks, `160000` gitlinks, `040000` trees) before reading `.gitmodules`, catalogs, policies, or workflow blobs.
  2. Reject leading `-` in repository owner/name segments and path segments (and `:` in gitlink/workflow paths where revspec syntax applies), and require `--` end-of-options separators in all Git CLI calls.
  3. Mandate isolated Git execution flags in AD-10 (`GIT_CONFIG_NOSYSTEM=1`, `GIT_CONFIG_GLOBAL=/dev/null`, `-c core.hooksPath=/dev/null`, `-c core.fsmonitor=false`, `-c transfer.fsckObjects=true`, `-c fetch.fsckObjects=true`, `-c protocol.allow=never`, `-c protocol.https.allow=always`, `-c http.followRedirects=false`) and fresh per-identity bare stores with no `alternates`.
  4. Mandate `git config --no-includes --blob`, reject duplicate `url`/`path` keys within one submodule section, and require a strict 1:1 bijection between `.gitmodules` entries and tree gitlinks.

---

### `SEC-10` (`Medium`) — Incomplete Attestation Verification Contract: Unspecified Sigstore Trust Root / Timestamp Policy and Missing Fulcio X.509 Extensions

- **Spine Citations:** AD-19 (L1263–1296), 2026-11-19 Amendment (L120–125).
- **Threat / Attack Path:**
  1. **Unspecified Sigstore trust root & transparency-log/timestamp verification:** AD-19 requires a closure-pinned verifier ("semantic equivalent of `gh attestation verify`") and states "After signature/certificate policy succeeds" (L1272–1273), but never specifies: (a) which Sigstore/GitHub TUF trusted root is embedded/pinned or how root rotation/expiry is governed; or (b) mandatory verification of a Rekor transparency-log inclusion proof (SET/checkpoint) or RFC 3161 trusted timestamp inside the ~10-minute Fulcio leaf certificate validity window. Without this requirement, either post-release/audit verification breaks after certificate expiry, or an implementation disables expiry/timestamp checks and weakens non-repudiation.
  2. **Same-repo `build-signer-digest` ambiguity without explicit X.509 `Build Signer URI` / `Build Config URI` binding:** In GitHub OIDC / Fulcio X.509 certificates, `build-signer-digest` (OID `1.3.6.1.4.1.57264.1.10`) is the **commit SHA of the repository containing the called workflow**, NOT a digest of the workflow file. Under the same-repository topology, **every workflow in `Hexalith/Hexalith.FrontComposer` at commit `candidate`** (e.g., `ci.yml`, `quality.yml`, or any future workflow) shares the identical `build-signer-digest == candidate`. AD-19's certificate-field checklist (L1273–1276) checks `issuer`, `source-repository URI`, `source digest`, `source ref`, `build-signer digest`, and `runner environment`, omitting explicit verification of the X.509 Fulcio `SAN` / `Build Signer URI` (OID `.1.9`, exact path `.../.github/workflows/release-publish.yml@...`), `Build Config URI`/digest (`release.yml`), `Source Repository ID` / `Owner ID`, and `Run Invocation URI` (OID `.1.21`). This is especially critical when accepting the provider-emitted `@refs/heads/main` alias in `runDetails.builder.id` (L1290–1291).
  3. **Unattested `.snupkg` symbol packages:** AD-19 (L1264, L1279) attests only `.nupkg` package digests, leaving `.snupkg` symbols covered only by the unsigned SHA-256-sealed manifest.
- **Trust-Boundary Impact:** Potential attestation verifier misconfiguration (accepting a certificate minted by another workflow at the same commit, or accepting an untrusted/un-timestamped root), plus unattested symbol packages.
- **Concrete Mitigation:**
  1. Explicitly bind the pinned Sigstore/GitHub TUF trusted root (or immutable root JSON bundled inside the pinned verifier action) and mandate Rekor log inclusion / RFC 3161 signed timestamp verification within the Fulcio leaf certificate's validity window.
  2. Explicitly add X.509 Fulcio `SAN` / `Build Signer URI` (`https://github.com/Hexalith/Hexalith.FrontComposer/.github/workflows/release-publish.yml@refs/heads/main` or `@<candidate>`), `Build Config URI` (`release.yml`), `Source Repository ID` / `Owner ID`, and `Run Invocation URI` (`.../actions/runs/<run_id>/attempts/<run_attempt>`) to AD-19's mandatory certificate-verification checklist.
  3. Consider including `.snupkg` symbol digests in `subject-checksums` (or explicitly document `.snupkg` exclusion as a bounded design decision).

---

### `SEC-11` (`Low`) — Legacy `issues: write` / `pull-requests: write` Delegated Scopes and Ungoverned Mutable `vars.NUGET_USER`

- **Spine Citations:** AD-18 (L1103–1106), AD-19 (L1256–1260, L1300); workflow context: `.github/workflows/release-publish.yml` (L16–17, L44, L50).
- **Threat / Attack Path:**
  1. **Unused write permissions:** AD-18 (L1104) permits delegating `{contents, id-token, attestations, issues, pull-requests}` write scopes to the protected publisher. `issues: write` and `pull-requests: write` were legacy Semantic Release requirements; the split AD-19 publisher never runs Semantic Release and needs only `actions: read`, `contents: write`, `id-token: write`, and `attestations: write`. Retaining `pull-requests: write` needlessly widens blast radius in a repository where PR reviews/comments carry governance sign-off semantics.
  2. **Ungoverned mutable `vars.NUGET_USER`:** The spine does not specify where `NuGet/login`'s `user` parameter originates. In the current `release-publish.yml` (L50), it is read from the mutable repository variable `vars.NUGET_USER`, which is outside `eng/dependency-graph-policy.json`, outside `workflow_provenance`, and unrecorded in the ledger—allowing a repository variable editor to redirect OIDC login to another NuGet.org account without Git audit history.
- **Trust-Boundary Impact:** Violates least privilege (AD-18) and introduces an un-audited mutable control-plane input into the OIDC token exchange.
- **Concrete Mitigation:**
  1. Remove `issues` and `pull-requests` from the AD-18 permitted write-scope delegation list for `release-publish.yml` (restrict to `{contents, id-token, attestations}` write + `actions: read`).
  2. Pin the authorized NuGet account identifier in prior-base `eng/dependency-graph-policy.json` (or literally in the pre-authorized `release-publish.yml` blob) and assert equality before calling `NuGet/login`.

---

### `SEC-12` (`Low`) — Unbounded `consumer_projection_transition` Lifetime / `profiles` Scope and Unspecified `.github/release-evidence-recovery.json` Schema

- **Spine Citations:** AD-12a (L537–548), AD-15, Structural Seed (L1425).
- **Threat / Attack Path:**
  1. **Unretired `consumer_projection_transition` & ambiguous `profiles` override scope:** AD-12a (L537–548) specifies retiring a transition "in a policy-only change at the new selection", but defines no automated enforcement or expiry bound preventing a transition from lingering indefinitely (keeping two complete consumer projections and profile sets simultaneously valid). It also does not specify whether `transition.profiles` is a full replacement or partial overlay of `policy.profiles`, nor whether it may modify unrelated profiles outside `owner_repository`.
  2. **Unspecified `.github/release-evidence-recovery.json` schema:** L1425 lists `.github/release-evidence-recovery.json` as a push-triggered recovery input for `release-evidence.yml`, but AD-15 never specifies its closed schema, duplicate-key rejection, or conflict rules when a recovery PR also modifies workflows/policy.
- **Trust-Boundary Impact:** Expanded policy-evaluation surface during prolonged transitions and an un-specified push-trigger input surface on `release-evidence.yml`.
- **Concrete Mitigation:**
  1. In AD-12a, explicitly state `transition.profiles` overlay/scoping rules, specify the exact root selection key, and fail closed if a non-policy-retirement PR runs while `base` is already at `to.owner_commit` with `consumer_projection_transition` still present.
  2. Document the closed `hexalith.release-evidence-recovery.v1` schema and its single-purpose PR constraints in AD-15 (mirroring current `release-evidence.yml` L56–64 plus duplicate-member rejection).

---

## Explicitly Bounded Residual Trust Assumptions (Audited — Not Architectural Gaps)

The following residual risks were threat-modeled and confirmed to be **explicitly acknowledged and bounded** by the spine (no finding raised unless an un-bounded gap existed above):

| Residual Trust Assumption | Spine Basis | Bounding Controls |
| --- | --- | --- |
| **Compromised `main` commit modifying both `release.yml` and `release-publish.yml` + approved in `production`** | 2026-11-19 Amendment (L88–134), Deferred (L1469–1481) | Inherent to same-repo OIDC Trusted Publishing (NuGet.org cannot pin workflow blob SHA-256). Bounded by no-bypass `main` ruleset, CODEOWNERS, `production` required Release Owner approval, and post-release ledger audit (subject to closing `SEC-01`, `SEC-02`, `SEC-03`, `SEC-06`). |
| **Git SHA-1 object collision posture** | AD-5 (L219–221), Deferred (L1462–1463) | Explicitly accepted for v1 until Git 3.0 GA / GitHub SHA-256 hosting; catalog, policy, workflow, and artifact bytes are additionally SHA-256-bound (`SEC-09` recommends explicitly mandating `fetch.fsckObjects=true`). |
| **Compromised candidate commit altering compiled `.NET` library code within expected packages** | AD-19 (L1215–1225) | Inherent to building candidate source; bounded by PR review, CI/Quality tests, and Release Owner approval (AD-19 isolates candidate execution from publication credentials, not from its own compiled source; `SEC-04` closes package-ID/version smuggling outside expected packages). |
| **GitHub platform delivery of 40-hex pinned actions & GitHub Actions runner/API integrity** | AD-12 (L495–497), AD-18 (L1189) | Explicitly accepted as platform trust root on GitHub-hosted `ubuntu-24.04` runners. |
| **Single-owner mode (`len(release_owner_logins) == 1`) lacks two-person separation of duties** | AD-15 (L981–996), Deferred (L1475–1478, L1628–1639) | Explicitly accepted due to GitHub HTTP 422 on PR self-approval; compensated by `require_signed_commits: true` and automatic escalation to multi-owner rules once `len >= 2` (`SEC-07` clarifies `web-flow` exclusion). |
| **Mutable `HEXALITH_RELEASE_PUBLISH_ENABLED` repository variable** | Adoption (L84), AD-12 (L516–518), Named Identifiers (L1424) | Strictly deny-only; toggling can only cause fail-closed denial (availability), never authorize publication. |
| **Unbounded network acquisition bytes & short-retention artifact expiry** | AD-7 (L276–277), Deferred (L1647–1650) | Explicitly deferred; bounded by closed-world trusted remote set and job `timeout-minutes`. |
