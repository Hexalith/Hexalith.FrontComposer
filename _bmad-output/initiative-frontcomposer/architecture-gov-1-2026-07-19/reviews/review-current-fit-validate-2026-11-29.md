# Current-Fit & Web Reality-Check Review (VALIDATE) — GOV-1 Architecture Spine

| Field | Value |
| --- | --- |
| **Lens** | Current-Fit & Web Reality-Check (`finalize_reviewers[0]`) |
| **Date** | 2026-11-29 |
| **Target** | `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (1,652 lines, `status: final`, `updated: 2026-11-29`) |
| **Local Baseline** | FrontComposer `HEAD` `3534155e6721b5f8b8ae2f8f7527eddba150ca6b` · Git `2.53.0` · Python `3.14.4` · .NET SDK `11.0.100` |
| **Verdict** | **FAIL** — 0 Critical, 2 High, 3 Medium, 2 Low |

## Summary

The core bounded committed-object graph architecture (Git plumbing, SHA-1 format, Python canonical JSON, all six AD-5/AD-13 cryptographic golden vectors), `.NET 11.0.100` GA alignment, GitHub immutable releases, `NuGet/login` same-repository OIDC exchange, and `actions/upload-artifact` / `actions/attest` commit pins are sound and verified against live sources and the local workspace. However, **two High live-API mismatches** (`CF-01`, `CF-02`) would cause a conformant verifier implementing the spine literally to fail closed against real GitHub responses and `actions/attest@v4.2.0` SLSA provenance bundles, alongside **three Medium** findings (wrong GitHub Rulesets API rule name `require_signed_commits` vs `required_signatures`, undocumented Python 3.12.3 runner vs Python 3.14 local mismatch under AD-12's no-install rule, and stale September 8 upstream versions + missing `NuGet/login` in `## Stack`) and **two Low** brownfield hygiene gaps.

---

## Verification Table

| # | Technology / API / Claim | Spine Ref | Evidence (Web Source / Local Check) | Status |
| --- | --- | --- | --- | --- |
| 1 | **Git CLI plumbing** (`ls-tree -r -z --full-tree`, `cat-file -s`, `config --blob`, `merge-base`, `diff-tree`) | AD-2, AD-7, AD-8, Deferred | Local `git --version` = `2.53.0`; live commands `git ls-tree -r -z --full-tree HEAD .github`, `git config --blob HEAD:.gitmodules --list`, `git cat-file -s HEAD:.gitmodules` (`1433`) all succeeded. Official [git-ls-tree](https://git-scm.com/docs/git-ls-tree) & [git-config](https://git-scm.com/docs/git-config). | **Pass** |
| 2 | **Git version & SHA-1 / Git 3.0 trigger** | Stack L1377, L1381; Deferred L1462 | Local `git --version` = `2.53.0`. Upstream live check: Git **2.56.0** shipped 2026-09-28, **2.56.1** shipped 2026-10-26 (`2.55.x` feature support ended Sep 2026; [git-scm.com](https://git-scm.com/) / [endoflife.date](https://endoflife.date/git)). Git 3.0 is not GA. Stack still says `upstream 2.55.0`. | **Issue** (`CF-05`) |
| 3 | **Python stdlib canonicalization & versions** (`3.14.4` local / `ubuntu-24.04` runner `python3`) | AD-5 L208–219; AD-12 L500–501; Stack L1373, L1378 | Local `python3 --version` = `3.14.4`; AST check confirms `eng/*.py` parses cleanly on Python 3.12. Live web check: [python.org](https://www.python.org/downloads/) shipped **3.14.8** (2026-10-01) and **3.15.0** (2026-10-09, now 3.15.2); [`actions/runner-images` `Ubuntu2404-Readme.md`](https://github.com/actions/runner-images/blob/main/images/ubuntu/Ubuntu2404-Readme.md) pre-installs **Python 3.12.3** as `python3`, and no local workflow runs `actions/setup-python`. | **Issue** (`CF-04`, `CF-05`) |
| 4 | **.NET SDK `11.0.100` (`rollForward: latestPatch`)** | Stack L1379 | Local `global.json` has `"version": "11.0.100"`, `"rollForward": "latestPatch"`; `dotnet --version` = `11.0.100`. Live web check: .NET 11 (`11.0.100`, STS) reached GA on 2026-11-10 ([microsoft.com](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)). | **Pass** |
| 5 | **AD-5 policy regression example** (`8199bcf7…`) | AD-5 L223 | Local `git show 8199bcf7def7d9ddb39b1704429ba611d59fc08e:eng/dependency-graph-policy.json` + Python 3.14.4: raw SHA-256 = `ca0b7b7210c592d8431f8042ab350cd360ff255ccada6181804cffb3cdf5d43f` (exact match); AD-5 canonical SHA-256 = `7a8cadff9a47a35c845fe7e65d3acd0f21d321dd5629f3e35ed565d656bdb023` (exact match). | **Pass** |
| 6 | **AD-13 CI & Release evaluator golden vectors** | AD-13 L652–653 | Computed locally in Python 3.14.4: CI wire `f4a568e1…0815` / policy `5efc337a…a5c5` and Release wire `24dce1ed…6d54` / policy `27503380…65b5` — all 4 hashes match byte-for-byte. | **Pass** |
| 7 | **`GET /repos/{owner}/{repo}/actions/runs/{run_id}/approvals`** | AD-9 L349–362; AD-18 L1137–1154 | Live check against [GitHub REST Docs — Workflow Runs](https://docs.github.com/en/rest/actions/workflow-runs#get-the-review-history-for-a-workflow-run): `state`, `comment`, `user.{login,id}`, `environments[*].{id,name}`, `run_id`-scoping, and absence of approval timestamp are accurate. However, `environments[*]` returns `{id, node_id, name, url, html_url, created_at, updated_at}` — **not `can_admins_bypass`**, which AD-9 L356 requires on the `/approvals` row. | **Issue** (`CF-01`) |
| 8 | **`GET /repos/{owner}/{repo}/environments/{name}` & `deployment-branch-policies`** | AD-18 L1122–1135 | Live check against [GitHub REST Docs — Environments](https://docs.github.com/en/rest/deployments/environments#get-an-environment): confirms `can_admins_bypass`, `protection_rules` (`required_reviewers`, `prevent_self_review`), and `deployment_branch_policy` (`protected_branches`, `custom_branch_policies`, sub-endpoint for branch patterns). | **Pass** |
| 9 | **`actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` (`v4.2.0`) & SLSA v1 predicate** | AD-19 L1263–1296; Stack L1380 | Live check ([github.com/actions/attest](https://github.com/actions/attest)): SHA matches `v4.2.0` (released 2026-06-26; latest upstream is **`v4.2.2`**); consolidates `actions/attest-build-provenance`; supports `subject-checksums`, `push-to-registry`, `create-storage-record`, `show-summary`, `bundle-path`, and defaults to SLSA provenance v1. However, AD-19 L1280–1296 asserts `runDetails.builder.id` is the workflow URI (whereas GitHub's `workflow/v1` build type typically emits `https://github.com/actions/runner/github-hosted` and carries signer workflow/digest in Fulcio cert extensions) and fails closed on extra `externalParameters` fields without accounting for `workflow_dispatch` `inputs`; no live `v4.2.0` golden bundle exists. | **Issue** (`CF-02`, `CF-05`) |
| 10 | **`actions/upload-artifact` (`v7.0.1`) & REST `GET .../artifacts/{id}/zip`** | AD-7 L265–267; AD-12 L490–494; AD-18 L1205–1208; Stack L1380 | Local workflows pin `043fb46d1a93c77aae656e7c1c64a875d1fc6a0a` (`v7.0.1`, Apr 2026). Live check ([github.com/actions/upload-artifact](https://github.com/actions/upload-artifact), [REST Artifacts Docs](https://docs.github.com/en/rest/actions/artifacts#download-an-artifact)): v4+ immutable/unique names, `archive: true` default, SHA-256 digest output, v4+ unsupported on GHES, and `302` redirect with 1-minute signed `Location` URL all confirmed. Latest upstream is **`v7.0.2`** (Oct 2026). | **Issue** (`CF-05`) |
| 11 | **GitHub Actions `job.workflow_*` & event SHA contexts** | AD-8 L283–288; AD-13; Stack L1380 | Live check ([GitHub Contexts Docs](https://docs.github.com/en/actions/reference/workflows-and-actions/contexts#job-context)): `job.workflow_ref`, `job.workflow_sha`, `job.workflow_repository`, `job.workflow_file_path` confirmed (with GHES unavailability caveat); `pull_request.base.sha`, `event.before`, `github.sha`, `head_sha`, `run_attempt` semantics confirmed. | **Pass** |
| 12 | **`NuGet/login` OIDC Trusted Publishing & NuGet.org repository signing** | Amendment L129–131; AD-18 L1106; AD-19 L1300–1318 | Live check ([github.com/NuGet/login](https://github.com/NuGet/login), [Microsoft Learn — NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing), [NuGet Package Signing](https://learn.microsoft.com/en-us/nuget/create-packages/sign-a-package)): `NuGet/login@8d196754b4036150537f80ac539e15c2f1028841` (`v1.2.0`, Apr 2026) exchanges GitHub OIDC (`id-token: write`) for a ~1-hour temporary `NUGET_API_KEY`; NuGet.org validates calling repo + `job_workflow_ref` (same-repo `release-publish.yml` fits; cross-repo blocked by `NuGet/NuGetGallery#11000`); NuGet.org repository-signs unsigned `.nupkg` by adding root `.signature.p7s`. Omitted from `## Stack`. | **Issue** (`CF-05`) |
| 13 | **GitHub Immutable Releases & release asset `digest`** | AD-15 L808, L859, L1007–1039; AD-19 L1304–1308 | Live check ([GitHub Immutable Releases](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/preventing-changes-to-your-releases), [REST Release Assets](https://docs.github.com/en/rest/releases/assets)): Immutable Releases reached GA late 2025 (`immutable: true`; draft-first upload then `PATCH draft: false` locks assets & tag); release assets expose `digest: "sha256:<64-hex>"`. | **Pass** |
| 14 | **GitHub PR self-approval HTTP 422 & Repository Rulesets API fields** | AD-15 L981–996; Deferred L1473–1481, L1628–1639 | Live check ([GitHub REST Docs — Repository Rulesets](https://docs.github.com/en/rest/repos/rules)): PR self-approval HTTP 422, `required_approving_review_count`, and `require_code_owner_review` are accurate. However, Rulesets enforce signed commits via rule `{"type": "required_signatures"}`, **not** `require_signed_commits: true`. | **Issue** (`CF-03`) |
| 15 | **Local brownfield files, runner labels, & definition lists** | AD-1 L147; AD-12 L505–509; AD-14 L688; Structural Seed L1385–1416 | Local check: `.github/workflows/release-publish.yml` is in `eng/release_evidence.py`'s `RELEASE_DEFINITION_FILES` (L132) but omitted from `FALLBACK_INVALIDATION_FILES` (L157–175) and spine AD-12 L505–509; committed workflows still use `ubuntu-latest` (target is `ubuntu-24.04`); `release-incident-preservation.yml` and `eng/validate_gov1_conformance.py` do not exist yet (disclosed as target); AD-1/AD-14 cite `61dcd07f` while `HEAD` is `3534155e`. | **Issue** (`CF-06`, `CF-07`) |

---

## Findings

### `CF-01` — **High** — AD-9 requires `can_admins_bypass: false` on `GET /actions/runs/{run_id}/approvals` `environments[*]` rows, where GitHub does not return that field

- **Location:** `ARCHITECTURE-SPINE.md`, AD-9, lines **349–362** (specifically lines **355–357**).
- **Problem:** AD-9 specifies that the protected publisher authenticates fallback deployment reviews from `GET /repos/{owner}/{repo}/actions/runs/{run_id}/approvals` and *"projects every response row with lower-case state `approved`, that exact comment, and one environment object whose positive safe-integer ID, name `production`, and `can_admins_bypass: false` match the sampled environment."*
- **Evidence:** GitHub's official REST API specification for [Get the review history for a workflow run](https://docs.github.com/en/rest/actions/workflow-runs#get-the-review-history-for-a-workflow-run) returns `environments[*]` summary objects with `{id, node_id, name, url, html_url, created_at, updated_at}` — **without `can_admins_bypass`**. The `can_admins_bypass` boolean is returned on the separate [Get an environment](https://docs.github.com/en/rest/deployments/environments#get-an-environment) endpoint (`GET /repos/{owner}/{repo}/environments/production`), which AD-18 (lines 1123–1126) already samples.
- **Impact:** A fail-closed fallback verifier following AD-9 lines 355–357 literally will reject every live GitHub `/approvals` response (finding zero qualifying approvers or treating the payload as malformed), breaking the only authorized `approved-unsupported` fallback path.
- **Concrete correction:** Update AD-9 lines 355–357 to match the `/approvals` row's single `environments[*]` entry on positive safe-integer `id` and `name == "production"` against the environment object sampled from `GET /repos/{owner}/{repo}/environments/production`, and assert `can_admins_bypass == false` on that sampled environment response rather than on the `/approvals` row.

---

### `CF-02` — **High** — AD-19 SLSA v1 provenance predicate contract conflates `runDetails.builder.id` with the Fulcio signer URI and omits `workflow_dispatch` `externalParameters.inputs`

- **Location:** `ARCHITECTURE-SPINE.md`, AD-19, lines **1280–1296** (and Amendment lines **123–125**).
- **Problem:** AD-19 pins strict exact-match checks on the decoded `actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` (`v4.2.0`) SLSA v1 in-toto statement:
  1. Line 1290 requires `runDetails.builder.id` to identify `https://github.com/Hexalith/Hexalith.FrontComposer/.github/workflows/release-publish.yml` at `reusable.commit` (or `@refs/heads/main` alias).
  2. Lines 1283–1285 and 1294–1295 constrain `buildDefinition.externalParameters.workflow.{repository,ref,path}` and fail closed on any *"Missing, duplicate, differently located, or extra signed identity/subject data."*
- **Evidence:**
  - In GitHub's `https://actions.github.io/buildtypes/workflow/v1` provenance generated by `actions/attest` / `@actions/attest`, GitHub Actions & SLSA v1 documentation shows `runDetails.builder.id` identifying the GitHub Actions runner platform (`https://github.com/actions/runner/github-hosted` or `https://github.com/actions/runner`), whereas the exact signing workflow ref and digest (`Hexalith/Hexalith.FrontComposer/.github/workflows/release-publish.yml@...` and `reusable.commit`) are carried in the Fulcio X.509 certificate extensions (`BuildSignerURI` / `BuildSignerDigest`) checked by `gh attestation verify --signer-workflow`. (Even where builder templates emit workflow URIs, the exact byte output of `actions/attest@f7c74d28…` for a same-repository `workflow_call` from a `workflow_dispatch` caller has not been verified against a real captured bundle — `tests/ci-governance/fixtures/` contains no `actions/attest` golden bundle.)
  - For `workflow_dispatch` runs, `buildDefinition.externalParameters` can include an `inputs` object (`externalParameters.inputs` or `externalParameters.workflow.inputs`) reflecting dispatch inputs such as `attestation-fallback-request`. A closed-object check that rejects `inputs` as "extra" will fail closed on valid live attestations.
- **Concrete correction:** Capture and commit a live golden Sigstore bundle emitted by `actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` from a same-repository `workflow_dispatch` → `workflow_call` job on `ubuntu-24.04` before freezing AD-19's predicate assertions; verify `BuildSignerURI` / `BuildSignerDigest` on the Fulcio certificate separately from `predicate.runDetails.builder.id` (matching the actual `v4.2.0` runner/builder URI), and explicitly define the allowed `workflow_dispatch` `inputs` projection in `buildDefinition.externalParameters`.

---

### `CF-03` — **Medium** — GitHub Repository Rulesets API uses rule `{"type": "required_signatures"}`, not `require_signed_commits: true`

- **Location:** `ARCHITECTURE-SPINE.md`, AD-15 line **984** and Deferred line **1477**.
- **Problem:** Both clauses specify `require_signed_commits: true` alongside `required_approving_review_count` and `require_code_owner_review` as the GitHub `main` ruleset configuration for single-owner mode.
- **Evidence:** Per [GitHub REST Docs — Repository Rulesets](https://docs.github.com/en/rest/repos/rules), `required_approving_review_count` and `require_code_owner_review` are properties under `{"type": "pull_request", "parameters": {...}}`, whereas verified commit signatures are enforced by a distinct ruleset rule object `{"type": "required_signatures"}`. No `require_signed_commits` field exists in the Repository Rulesets API.
- **Impact:** Ruleset automation or compliance verifiers checking the GitHub Rulesets REST API for `require_signed_commits: true` will fail to match valid rulesets or fail API submission.
- **Concrete correction:** Replace `require_signed_commits: true` at lines 984 and 1477 with the exact GitHub Rulesets rule type `required_signatures` (`{"type": "required_signatures"}`).

---

### `CF-04` — **Medium** — Undocumented Python runtime mismatch: AD-5/Stack pin Python 3.14 while GitHub-hosted `ubuntu-24.04` provides Python `3.12.3` and AD-12 forbids runtime installs

- **Location:** `ARCHITECTURE-SPINE.md`, AD-5 line **208**; AD-12 lines **500–501**; AD-18 lines **1111, 1118**; `## Stack` lines **1373, 1378, 1380**.
- **Problem:** AD-5 binds canonical bytes to *"Python 3.14 standard-library `json.dumps(...)`"*, `## Stack` records only `Python 3.14.4 local (upstream 3.14.7)` and notes *"CI invokes `python3`"*, and AD-12 forbids runtime downloads/installers in protected closures (restricting execution to *"the GitHub-hosted runner's declared platform runtimes"* on `ubuntu-24.04`).
- **Evidence:**
  - Official [`actions/runner-images` `Ubuntu2404-Readme.md`](https://github.com/actions/runner-images/blob/main/images/ubuntu/Ubuntu2404-Readme.md) pre-installs **Python 3.12.3** as system `python3`.
  - None of FrontComposer's workflows (`.github/workflows/{ci,quality,release,release-publish,release-evidence}.yml`) invokes `actions/setup-python`; all execute system `python3` directly.
  - Local AST validation confirms existing `eng/*.py` files currently parse under Python 3.12, and `json.dumps(..., ensure_ascii=True, allow_nan=False, sort_keys=True, separators=(",", ":"))` is byte-identical across 3.12 and 3.14 — but the spine does not declare Python 3.12 compatibility as a constraint.
- **Impact:** Implementers working locally on Python 3.14.4 who introduce any Python 3.13/3.14 syntax or stdlib feature (e.g., PEP 758 bare multi-exception syntax, `compression.zstd`) will pass local tests and fail on `ubuntu-24.04` runners, where `actions/setup-python` is disallowed in protected jobs by AD-12.
- **Concrete correction:** Document **Python 3.12.x (`3.12.3`)** as the `ubuntu-24.04` GitHub-hosted runner `python3` baseline in `## Stack` and AD-5, require all GOV-1 Python scripts/actions to remain compatible with Python 3.12+ standard library, and keep `3.14.4` labeled as the local developer runtime.

---

### `CF-05` — **Medium** — `## Stack` retains stale September 8 upstream versions and omits `NuGet/login`

- **Location:** `ARCHITECTURE-SPINE.md`, `## Stack` lines **1371–1381** (cross-ref Amendment L129, AD-18 L1106, AD-19 L1263, L1300).
- **Problem:** `## Stack` carries September 8 upstream observations that are out of date as of 2026-11-29 and omits `NuGet/login`, which became a mandatory publisher dependency in the 2026-11-19 Trusted Publishing amendment.
- **Evidence (live web + local repo):**
  - **Git** (L1377): cites `upstream 2.55.0`; current upstream is **Git 2.56.1** (2.56.0 shipped 2026-09-28, 2.56.1 shipped 2026-10-26; 2.55.x feature support ended Sep 2026).
  - **Python** (L1378): cites `upstream 3.14.7`; **3.14.8** shipped 2026-10-01 (with later 3.14.x bugfixes) and **Python 3.15.0** shipped 2026-10-09 (now 3.15.2).
  - **`actions/upload-artifact`** (L1380): cites `v7.0.1` (pinned locally at `043fb46d1a93c77aae656e7c1c64a875d1fc6a0a`); **`v7.0.2`** shipped October 2026 (`@actions/artifact` v6.3.1, HTTP 429 `Retry-After` retries).
  - **`actions/attest`** (L1263, L1380): pins `v4.2.0` (`f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6`, 2026-06-26); **`v4.2.1`** and **`v4.2.2`** have shipped since.
  - **`NuGet/login`**: absent from `## Stack`, even though AD-18/AD-19 mandate it and `.github/workflows/release-publish.yml:48` pins `NuGet/login@8d196754b4036150537f80ac539e15c2f1028841 # v1.2.0` (2026-04-24).
- **Concrete correction:** Refresh `## Stack` to 2026-11-29 live observations (preserving pinned vs upstream distinctions for `actions/upload-artifact` and `actions/attest`), add the `ubuntu-24.04` Python `3.12.3` runtime note (`CF-04`), and add `NuGet/login` (`v1.2.0` at `8d196754b4036150537f80ac539e15c2f1028841`, OIDC 1-hour key exchange).

---

### `CF-06` — **Low** — AD-12 shared definition/invalidation list omits `.github/workflows/release-publish.yml` after the 2026-11-19 amendment

- **Location:** `ARCHITECTURE-SPINE.md`, AD-12, lines **505–509**.
- **Problem:** AD-12 enumerates the required shared members of both `RELEASE_DEFINITION_FILES` and `FALLBACK_INVALIDATION_FILES` (`ci.yml`, `release.yml`, policy, and five `eng/*.py` helpers) without listing `.github/workflows/release-publish.yml`, which is now the FrontComposer-owned protected publisher workflow.
- **Evidence:** Local `eng/release_evidence.py:129–175` includes `.github/workflows/release-publish.yml` in `RELEASE_DEFINITION_FILES` (line 132) but omits it from `FALLBACK_INVALIDATION_FILES` (lines 157–175). Although `workflow_provenance.definition_digest` in AD-9 transitively hashes `release-publish.yml`'s blob, the omission creates an asymmetry between the spine's AD-12 list, `RELEASE_DEFINITION_FILES`, and `FALLBACK_INVALIDATION_FILES`.
- **Concrete correction:** Explicitly state in AD-12 lines 505–509 whether `.github/workflows/release-publish.yml` belongs in both lists (and align `eng/release_evidence.py` during G-8) or is intentionally covered only by `RELEASE_DEFINITION_FILES` and `workflow_provenance.definition_digest`.

---

### `CF-07` — **Low** — Brownfield baseline references (`61dcd07f`, "November 21 checkout") lag current `HEAD` (`3534155e`)

- **Location:** `ARCHITECTURE-SPINE.md`, AD-1 line **147**, AD-14 line **688**, `## Stack` line **1373**.
- **Problem:** The spine cites `61dcd07f` (November 21) as the observed implementation baseline, whereas current `HEAD` is `3534155e6721b5f8b8ae2f8f7527eddba150ca6b` (which already incorporates `consumer_projection_transition` in `eng/dependency-graph-policy.json`, while the G-8 target controls `release_owner_logins`, `attestation_capability`, `incident_recovery`, `release-incident-preservation.yml`, `eng/validate_gov1_conformance.py`, `ubuntu-24.04` runner pins, and `actions/attest@f7c74d28…` remain unimplemented as disclosed).
- **Concrete correction:** Update the observed baseline stamp from `61dcd07f` / November 21 to `3534155e` / November 29 when revising the spine for `CF-01`–`CF-06`.
