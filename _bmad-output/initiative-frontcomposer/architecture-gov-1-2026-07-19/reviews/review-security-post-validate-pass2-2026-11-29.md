# Security & Supply-Chain Threat-Model Pass 2 Verification — GOV-1 Architecture Spine

- **Target:** [`ARCHITECTURE-SPINE.md`](../architecture-gov-1-2026-07-19.md) (2,050 lines, `updated: 2026-11-29`)
- **Baseline reviewed against:** [`review-security-post-validate-2026-11-29.md`](review-security-post-validate-2026-11-29.md) (`POST-SEC-01`–`POST-SEC-04`)
- **Lens:** Security & Supply-Chain Threat-Model (Finalize Reviewer Gate — Pass 2 Verification)
- **Date:** 2026-11-29
- **Verdict:** **PASS** — 0 Critical, 0 High, 0 Medium, 0 Low. All four prior findings (`POST-SEC-01`–`POST-SEC-04`) are cleanly and substantively closed, and adversarial probing of every newly introduced or edited mechanism found zero new trust-boundary holes.

---

## Executive Summary

The Pass 2 revision of `ARCHITECTURE-SPINE.md` closes all four findings from Pass 1 (`POST-SEC-01` High, `POST-SEC-02` Medium, `POST-SEC-03` Low, `POST-SEC-04` Low) without introducing new trust-boundary regressions or weakening prior closures (`SEC-01`–`SEC-12`):

1. **`POST-SEC-01` (High) — CLOSED:** AD-15 (L854–865) and AD-19 (L1585–1587) establish a triple-layered defense against run-scoped GitHub Actions artifact squatting by a compromised `build-publication-candidate`:
   - Pre-upload `GET /repos/<owner>/<repo>/actions/runs/<run_id>/artifacts` cleanliness checks in both `publish-publication-candidate` and `emit-verification-handoff`, failing closed on pre-squatted or unexpected artifact names.
   - Post-release `release-evidence.yml` verification that `emit-verification-handoff` concluded `success` and each publisher artifact-upload step concluded `success` when present (catching GitHub v4+ HTTP 409 Conflict unconditionally, with no clock dependency).
   - Closed run-artifact-name subset enforcement (`{publication-candidate-*, publication-started-*, release-publisher-evidence-*, release-verification-handoff-*}` matched to `<run_id>-<run_attempt>`) plus GitHub API server-timestamp causality (`artifact.created_at >= producing_job.started_at`).
2. **`POST-SEC-02` (Medium) — CLOSED:** AD-13 (L687–690) and AD-15 (L925–927, L996–1000) explicitly mandate that `verify-source` is **candidate-free** (no FrontComposer checkout; executes only closure-pinned `Hexalith.Builds` actions) and split the pre-call workflow-blob policy check into a dedicated candidate-free `verify-release-policy` job in `release.yml` (AD-12 L537–543) scheduled after `verify-source` and before `build-publication-candidate` and `release:`. AD-15 (L903–906, L1156) additionally ensures a `verify-release-policy` rejection after CI authentication never routes to `deferred-no-ci-handoff` or `gate-frozen`, always classifying Priority 5 `non-compliant` (`phase: "publisher"`).
3. **`POST-SEC-03` (Low) — CLOSED:** AD-19 (L1592–1599) specifies publication-candidate ZIP caps (`256 members, 128 MiB/member, 1 GiB total`) for every inner `.nupkg` and `.snupkg`, requires exactly one root `<id>.nuspec` per `.nupkg` and `.snupkg`, disables XML DTD/entity expansion, asserts a strict 1:1 bijection with prior-base `release_package_ids` and `<version>` byte-equality with `descriptor.release_plan.version`, and rejects pre-existing `.signature.p7s`. AD-15 (L1233–1239) applies pre-write AD-18 `production` environment/approvals verification and workflow-path authentication to `release-incident-preservation.yml` (`incident_recovery`).
4. **`POST-SEC-04` (Low) — CLOSED:** Executable Policy Authority (L1725) pins the closed optional sibling `release_owner_user_ids: {lowercase_login: positive_safe_int}`; AD-15 (L1036–1040) enumerates the exact closed `hexalith.release-evidence-recovery.v1` members `{schema, release_run: {repository, workflow_path, run_id, run_attempt}, reason}`; and AD-12 (L554–560) replaces the region-locked `eus` hostname with the closed GitHub/Azure artifact & Release-asset wildcard allowlist (`*.blob.core.windows.net`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`, `pipelinesghub*.actions.githubusercontent.com` / `*.actions.githubusercontent.com`).

---

## Part 1: Verification Matrix for `POST-SEC-01` through `POST-SEC-04`

| ID | Prior Severity | Closure Status | Exact Verification Evidence in Updated `ARCHITECTURE-SPINE.md` | Residual / New Issues |
| --- | --- | --- | --- | --- |
| `POST-SEC-01` | **High** | **CLOSED** | AD-15 L854–865 (run-scoped artifact squatting defense: pre-upload `/artifacts` cleanliness check in `publish-publication-candidate` and `emit-verification-handoff`, post-release `emit-verification-handoff` `success` check, publisher upload-step `success` check when present, closed run-artifact subset, and `created_at >= producing_job.started_at`); AD-19 L1585–1587 (Step 1 pre-publication & artifact anti-squatting check). | None. |
| `POST-SEC-02` | **Medium** | **CLOSED** | AD-12 L537–543 (dedicated candidate-free `verify-release-policy` job via pinned Builds actions after `verify-source` and before `build-publication-candidate` / `release:`); AD-13 L687–690 (candidate-free `verify-source` with no FrontComposer checkout, closure-pinned Builds actions only); AD-15 L903–906, L925–927, L996–1000, L1156 (pinned job topology, deferred-sentinel exclusion of `verify-release-policy` failures, deterministic Priority 5 `non-compliant` `phase: "publisher"` routing). | None. |
| `POST-SEC-03` | **Low** | **CLOSED** | AD-19 L1592–1599 (publication-candidate ZIP caps on inner `.nupkg`/`.snupkg`, single root `<id>.nuspec` per `.nupkg`/`.snupkg`, DTD/XXE-disabled XML parse, strict 1:1 `release_package_ids` bijection, `<version>` byte-equality, pre-existing `.signature.p7s` rejection); AD-15 L1233–1239 (`incident_recovery` pre-write AD-18 `production` environment/approvals verification and workflow-path authentication). | None. |
| `POST-SEC-04` | **Low** | **CLOSED** | Policy Authority L1725 (closed optional sibling `release_owner_user_ids: {lowercase_login: positive_safe_int}`); AD-15 L1036–1040 (closed `hexalith.release-evidence-recovery.v1` members `{schema, release_run: {repository, workflow_path, run_id, run_attempt}, reason}`); AD-12 L554–560 (non-region-locked closed GitHub/Azure 302 storage host allowlist). | None. |

---

## Part 2: Adversarial Regression Check of Pass-2 Edits

Every new and edited mechanism was probed for potential bypasses or side-effect regressions:

1. **Pre-squatting under skipped vs. executed publisher (`POST-SEC-01`):**
   - *Squatted `release-verification-handoff-*`:* Caught by pre-upload check in `emit-verification-handoff`, GitHub v4+ HTTP 409 Conflict (forcing `emit-verification-handoff.conclusion != "success"`), and `created_at < emit_verification_handoff.started_at`. Cannot suppress a Priority 5 `non-compliant` incident into `rejected-before-publication` or `gate-frozen`.
   - *Squatted `release-publisher-evidence-*` (publisher executed):* Caught by `publish-publication-candidate` Step 1 cleanliness check, HTTP 409 on terminal `if: always()` upload (failing the upload step), and `created_at < publish_publication_candidate.started_at`.
   - *Squatted `release-publisher-evidence-*` (publisher skipped):* Caught by `release-evidence.yml` because `publish-publication-candidate` never ran (no successful upload step, no producing-job `started_at`).
   - *Squatted `publication-started-*`:* Either fails closed as `missing-artifact` / `non-compliant` (failed upload step + timestamp violation) or escalates to Priority 1 `partial-publish-incident` — strictly incident-bearing in all cases; never suppresses an incident or authorizes publication.
   - *Extra/unexpected artifact names (including mismatched run/attempt coordinates):* Rejected by pre-upload checks and `release-evidence.yml`'s closed run-bound artifact subset.
   - *Mid-publish runner crash between `publication-started-*` and `release-publisher-evidence-*`:* Handled cleanly by top-level nullable `publication_started_artifact` vs. `publisher_evidence` (AD-15 L931–939) and "when present" upload-step verification (L861), routing deterministically to Priority 1 `partial-publish-incident`.
2. **`verify-source` → `verify-release-policy` split (`POST-SEC-02`):**
   - Both jobs are candidate-free, execute only closure-pinned Builds actions covered by `evaluator_authorizations.release`, and precede `build-publication-candidate` and `release:`.
   - A `verify-release-policy` rejection cannot fall into `deferred-no-ci-handoff` (blocked by AD-15 L903–906 checking `verify-source` failure + absence of valid push CI handoff on `main`) or `gate-frozen` (Priority 5 `non-compliant` strictly precedes Priority 6 `gate-frozen`).
   - Human `production` rejection (`state: "rejected"`) or runner-entry cancellation with zero executed publisher steps and zero external mutations routes cleanly to Priority 5 `non-compliant` (`phase: "publisher"`, `review_state: "missing-approval"`, L939–943).
3. **Inner `.nupkg`/`.snupkg` verification & `incident_recovery` pre-write checks (`POST-SEC-03`):**
   - Inner archive ZIP caps explicitly match publication-candidate caps (avoiding unintended false-rejection under the 16-member governance-archive cap) while enforcing AD-7 LFH==CD, polyglot/overlap/symlink rejection, and single-root-`.nuspec` 1:1 `release_package_ids` bijection.
   - `release-incident-preservation.yml` enforces live-`main` parity (`github.sha == live main`), AD-18 pre-write `production` environment/approvals checks (including `run_attempt == 1`, `can_admins_bypass == false`, `main`-only policy, authorized Release Owner approval, and multi-owner `approver != actor`), and target workflow-path authentication before creating any `release-evidence/incident/` prerelease.
4. **Policy schemas and 302 allowlist (`POST-SEC-04`):**
   - `release_owner_user_ids` and `hexalith.release-evidence-recovery.v1` conform to AD-5 closed duplicate-rejecting schema discipline.
   - Single-hop credential-stripped 302 downloads remain restricted to GitHub's own authenticated REST API redirect targets over HTTPS on the explicit GitHub/Azure allowlist, with IP literals, userinfo, non-default ports, and private/loopback/link-local resolutions rejected, and all bytes authenticated by coordinate plus SHA-256 digest.

---

## Remaining Findings

None (0 Critical, 0 High, 0 Medium, 0 Low).
