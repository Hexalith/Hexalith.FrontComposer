# Current-Fit & Web Reality-Check Review — `ARCHITECTURE-SPINE.md` (Post-Validate Update)

- **Reviewer:** Current-Fit & Web Reality-Check (`finalize_reviewers[0]`)
- **Date:** 2026-11-29
- **Target:** `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (updated `2026-11-29`, checkout `3534155e`)
- **Verdict:** **PASS WITH FINDINGS** — **0 Critical, 0 High, 2 Medium, 3 Low**

---

## Verification Matrix (Mandate Coverage)

| # | Mandate Area | Status | Notes |
| --- | --- | --- | --- |
| 1 | AD-9 `/approvals` + `GET /environments/production` (`can_admins_bypass`, server `Date` / `created_at <= observed_at <= expires_at`) | **PASS WITH FINDING (M-2)** | GitHub REST API `GET /repos/{owner}/{repo}/actions/runs/{run_id}/approvals` is `run_id`-scoped, omits approval timestamps, and its `environments[*]` entries do not carry `can_admins_bypass` (sampled separately from `GET /repos/{owner}/{repo}/environments/production`). However, allowing `run created_at` as an alternative to the API HTTP `Date` header in `observed_at` opens an expiry bypass during pending environment-approval waits (see **M-2**). |
| 2 | AD-19 `actions/attest@v4.2.0` SLSA v1 predicate + Fulcio X.509 extensions + TUF/Rekor/RFC 3161 + constant `governed-release-nuget-production` concurrency | **PASS (with L-3)** | Verified `actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` == `v4.2.0` (upstream `v4.2.2`, 2026-08-04); v4 defaults to SLSA v1 provenance (`https://slsa.dev/provenance/v1`) without requiring `predicate-type` (`actions/attest-build-provenance` v4 wraps `actions/attest`); inputs `subject-checksums`, `push-to-registry: false`, `create-storage-record: false`, `show-summary: false`, and single-bundle output (`bundle-path`, up to 1024 subjects) verified; `https://actions.github.io/buildtypes/workflow/v1` predicate fields (`externalParameters.workflow`, `internalParameters.github` with `runner_environment`, `resolvedDependencies`, `runDetails.builder.id = https://github.com/actions/runner/github-hosted`, `runDetails.metadata.invocationId`) verified; Fulcio OIDs (`1.3.6.1.4.1.57264.1.8/.9/.10/.11/.12/.13/.14/.15/.17/.18/.21`) and Rekor / RFC 3161 timestamping verified; job-level constant `concurrency` in `workflow_call` reusable workflow verified (and avoids the `github.workflow` caller-name pitfall). Minor ID string-type precision note in **L-3**. |
| 3 | AD-15 / Deferred GitHub Rulesets `{"type": "required_signatures"}`, `allowed_merge_methods: ["merge"]`, `GET /repos/<owner>/<repo>/commits/<M>/pulls`, `GET /environments/production/deployment-branch-policies` `{name, type}` | **PASS** | All four API/ruleset claims match current GitHub REST API docs: Rulesets rule `{"type": "required_signatures"}`; `pull_request` rule parameters `allowed_merge_methods: ["merge"]`, `required_approving_review_count: 0`, and `require_code_owner_review: false`; `GET /repos/{owner}/{repo}/commits/{commit_sha}/pulls` indexes 2-parent merge commits back to their merged PR (`pr.head.sha == M^2`); `GET /repos/{owner}/{repo}/environments/production/deployment-branch-policies` returns `branch_policies[*]` with `{name, type}` (`type` in `{"branch", "tag"}`). |
| 4 | `## Stack` Python `3.12.3` (`ubuntu-24.04`) / `3.14.4` local, Git `2.56.1`, .NET `11.0.100`, `actions/upload-artifact`, `actions/attest`, `NuGet/login` `v1.2.0` (`8d196754...`) | **PASS (with L-1)** | Local checkout verified at `3534155e`: `git 2.53.0` (upstream `2.56.1`, 2026-11-10), `python3 3.14.4` local, Ubuntu 24.04 runner `3.12.3`, upstream `3.15.2` (2026-10-25), `global.json` `.NET 11.0.100` GA (2026-11-10) with `rollForward: latestPatch`; `actions/upload-artifact@043fb46d1a93c77aae656e7c1c64a875d1fc6a0a` == `v7.0.1` (upstream `v7.0.2`, 2026-10-07; `archive: true` supported in v7+); `actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` == `v4.2.0` (upstream `v4.2.2`); `NuGet/login@8d196754b4036150537f80ac539e15c2f1028841` == `v1.2.0` (latest; `user` input verified; matches `.github/workflows/release-publish.yml:48`). Only Python `3.14.8` upstream is stale (see **L-1**). |
| 5 | AD-12 HTTP 302 storage host allowlist (`*.blob.core.windows.net`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`, `pipelinesghubeus*.actions.githubusercontent.com`) | **PASS WITH FINDING (M-1)** | `*.blob.core.windows.net` (backing `productionresultssa*.blob.core.windows.net` for Actions v4+ artifact zip 302 redirects), `objects.githubusercontent.com`, and `release-assets.githubusercontent.com` match GitHub's official docs. However, `pipelinesghubeus*.actions.githubusercontent.com` is East-US-only (`eus`) and reflects legacy v3/regional pipeline orchestration naming (see **M-1**). |
| 6 | Local repo cryptographic vectors, schemas, and brownfield state claims | **PASS (with L-2)** | AD-5 policy regression hashes at `8199bcf7def7d9ddb39b1704429ba611d59fc08e` (`ca0b7b72...` blob, `7a8cadff...` canonical) and all four AD-13 wire/policy golden vector hashes (`f4a568e1...`, `5efc337a...`, `24dce1ed...`, `27503380...`) recompute byte-exact. Brownfield claims (`3534155e`, `PUBLISHED_BASELINE_VERSION = "6.2.0"`, tags `v6.0.1`–`v6.3.0`, v3 manifest / v1 handoff, `publication_candidate.py` `domain-release.yml` check, missing G-8 policy keys, absent `release-incident-preservation.yml`) all match the workspace. Minor brownfield-vs-target phrasing gap in AD-12 file lists (see **L-2**). |

---

## Findings

### Medium

#### M-1 — AD-12 HTTP 302 storage host allowlist names an East-US-only legacy host pattern (`pipelinesghubeus*.actions.githubusercontent.com`)
- **Location:** `ARCHITECTURE-SPINE.md` AD-12, lines 551–556
- **Current text:** `...an explicit GitHub/Azure artifact or Release-asset storage hostname allowlist (*.blob.core.windows.net, objects.githubusercontent.com, release-assets.githubusercontent.com, pipelinesghubeus*.actions.githubusercontent.com / GitHub-documented artifact storage hosts)...`
- **Reality check:**
  1. The `eus` suffix in `pipelinesghubeus*.actions.githubusercontent.com` is Azure **East US only**. GitHub Actions uses multiple regional prefixes (`pipelinesghubweu*` for West Europe, `pipelinesghubcus*` for Central US, `pipelinesghubsea*` for Southeast Asia, `pipelinesghubeus*` for East US, etc.). Hardcoding `pipelinesghubeus*` will spuriously reject redirects if GitHub routes a repository or runner through another region.
  2. Under GitHub Actions v4+ artifacts (required by AD-18 / `actions/upload-artifact@v7.0.1`), `GET /repos/{owner}/{repo}/actions/artifacts/{artifact_id}/zip` redirects to Azure Blob Storage (`productionresultssa*.blob.core.windows.net`, covered by GitHub's documented `*.blob.core.windows.net` allowlist), while `pipelinesghub*` is GitHub's regional pipeline backend (and legacy v3 artifact host).
  3. GitHub Release asset downloads redirect to `objects.githubusercontent.com` and `release-assets.githubusercontent.com` (both accurately listed).
- **Recommended fix:** Replace `pipelinesghubeus*.actions.githubusercontent.com` with region-agnostic `pipelinesghub*.actions.githubusercontent.com` (or `*.actions.githubusercontent.com`, matching GitHub's official runner network allowlist docs), and note `productionresultssa*.blob.core.windows.net` under `*.blob.core.windows.net` as the current v4+ Actions artifact redirect target.

#### M-2 — AD-9 `observed_at` permits `run created_at` as an alternative to API HTTP `Date`, weakening the 24-hour fallback expiry gate
- **Location:** `ARCHITECTURE-SPINE.md` AD-9, lines 403–406
- **Current text:** `observed_at is the GitHub API server-authenticated observation time (from the API HTTP Date header or run created_at) and must satisfy created_at <= observed_at <= expires_at (blocking future-dated requests and runner clock skew).`
- **Reality check:**
  - `attestation-fallback-request` is supplied as a `workflow_dispatch` input before the Release run starts (`request.created_at <= run.created_at`), with a maximum validity window of 24 hours (`expires_at <= request.created_at + 24h`).
  - A GitHub Actions run paused at the `production` environment required-reviewer gate can remain pending for up to **30 days** before timing out.
  - If an implementation chooses `run.created_at` instead of the live post-approval API HTTP `Date` header, a fallback request approved *after* `expires_at` (e.g., at hour 48 of a 24-hour window) still satisfies `request.created_at <= run.created_at <= request.expires_at`, bypassing expiry enforcement.
  - `api.github.com` always sends the standard RFC 9110 `Date` response header on `GET /repos/{owner}/{repo}/actions/runs/{run_id}/approvals` and `GET /repos/{owner}/{repo}/environments/production`.
- **Recommended fix:** Require pre-publication `observed_at` to be parsed strictly from the authenticated GitHub API HTTP `Date` response header of the live post-approval `/approvals` (or `/environments/production`) call, failing closed if the header is missing or unparseable, and remove `or run created_at` as an accepted substitute for `observed_at` (optionally also asserting `run.created_at <= observed_at`).

---

### Low

#### L-1 — `## Stack` Python 3.14 upstream patch version is stale (`3.14.8` vs `3.14.10`)
- **Location:** `ARCHITECTURE-SPINE.md` `## Stack`, line 1662
- **Current text:** `Python | 3.12.3 on GitHub-hosted ubuntu-24.04 runners; 3.14.4 local (upstream 3.14.8 / 3.15.2; ...)`
- **Reality check:** Python `3.14.8` was released on 2026-09-30 and was superseded by `3.14.9` (2026-10-21) and **`3.14.10`** (2026-10-25, the same day as `3.15.2`). Because `## Stack` states "Refreshed against live upstream and the November 29 (`3534155e`) checkout", update `3.14.8` to `3.14.10`.

#### L-2 — AD-12 `FALLBACK_INVALIDATION_FILES` / `RELEASE_DEFINITION_FILES` sets do not note the brownfield delta at `3534155e`
- **Location:** `ARCHITECTURE-SPINE.md` AD-12, lines 570–580 (compare `eng/release_evidence.py`, lines 129–175)
- **Reality check:** AD-12 describes both closed sets in present tense ("is owned by `eng/release_evidence.py` and pinned by a Governance fixture"), whereas at `3534155e`, `eng/release_evidence.py` omits `eng/publication_candidate.py` from `RELEASE_DEFINITION_FILES` and omits both `.github/workflows/release-publish.yml` and `eng/publication_candidate.py` from `FALLBACK_INVALIDATION_FILES`. Annotate these as the G-8 target closed sets (matching how AD-1, AD-12 line 469, AD-14 line 791, and `Structural Seed` distinguish brownfield HEAD from G-8 cutover state).

#### L-3 — AD-19 SLSA v1 `internalParameters.github` & Fulcio repository/owner IDs are decimal strings, not REST API integers
- **Location:** `ARCHITECTURE-SPINE.md` AD-19, lines 1544–1545 and 1558–1560
- **Reality check:** In GitHub's `https://actions.github.io/buildtypes/workflow/v1` predicate emitted by `actions/attest` (and in Fulcio X.509 OIDs `1.3.6.1.4.1.57264.1.15` / `.1.17`), `repository_id` and `repository_owner_id` are JSON/UTF-8 decimal **strings** (e.g., `"123456789"`), whereas GitHub's REST API `/repos/{owner}/{repo}` returns integer `id` / `owner.id`. Clarify `<decimal string of API repository id>` / `<decimal string of API owner id>` to prevent type-comparison friction (already guarded before closure by the mandatory captured live golden bundle).
