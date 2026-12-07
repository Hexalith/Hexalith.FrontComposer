---
title: 'Accept the Release-Ledger State Model'
type: chore
ticket: 13
created: '2026-12-07'
status: draft
baseline_revision: ''
route: full
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - _bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md
  - _bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md
  - _bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-29-epic-17-handoff-and-approval/sprint-change-proposal-2026-11-29-epic-17-handoff-and-approval.md
  - _bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-e-validate-handoff-v3-and-typed-append-only-attempt-st-plan.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R6

**Problem:** Story `17.6` (`GOV-E`) implemented the offline AD-15/AD-18 handoff v3 validator and typed `frontcomposer.release-ledger-record.v2` classifier, but Release Owner and Architect acceptance (`REL-LEDGER-1`) is unrecorded, leaving historical backfill (`17.14` / `REL-LEDGER-2`) blocked.

**Approach:** Record the explicit, dated Release Owner and Architect acceptance of the `17.6` offline release-ledger state model—citing exact schema/classifier versions, evaluator identity contract, permitted dispositions/transitions, immutable attempt/observation keys, append-only incident monotonicity, required evidence per disposition, and exact `17.6` implementation and test artifacts rather than duplicating them—and add a concise cross-reference in `owner-decisions.md`.

**Owner Decisions (2026-12-07, instructed via "apply recommended"):**
- **Disposition (`REL-LEDGER-1`):** **Accept** the implemented `17.6` offline release-ledger state model (`eng/release_handoff_v3.py`, `eng/release_attempt_ledger.py`, commit `1280d77803a71ea1ecec8e7272eeb5228dee4435`, merged via `d88ba1b3bc1ccd08fc9508e0ae5216b50be733e8`, 33/33 tests passing in Gate 2b), unblocking `17.14` (`REL-LEDGER-2`).
- **Named Approvers:** **Release Owner:** Jérôme Piquot (`jpiquot`; local git author `Jérôme Piquot <jpiquot@itaneo.com>`, session user `administrator`), explicitly confirmed on `2026-12-07`. **Architect:** Jérôme Piquot (`jpiquot`; local git author `Jérôme Piquot <jpiquot@itaneo.com>`, session user `administrator`), explicitly confirmed separately on `2026-12-07`. No additional governance role is inferred.
- **Scope Boundary:** Accepts the offline `17.6` implementation and AD-15/AD-18 `post_release` evaluator contract with disclosed limits: live `.github/workflows/{release,release-evidence}.yml` and `eng/dependency-graph-policy.json` cutover remains gated on `17.3`/`17.7`/`17.8`/`EXT-BUILDS-1`/`OD-3`, sign-off PRs remain ineligible pending `OD-5`, and 4 helper functions (`append_approval`, `append_signoff`, `summarize_attempt`, `summarize_run`) are Python-API-only today.
- **Storage Footprint:** Canonical signed receipt in this story plan file + concise dated pointer section in `_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md` (preserving `OD-1`–`OD-6` untouched; `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md` left untouched for `17.14`).

## Boundaries & Constraints

**Always:**
- R6: Record dated approver identities for both **Release Owner** and **Architect** separately, explicit **Accept** disposition, rationale, disclosed scope limits, and non-authorization boundaries.
- R6: Cite exact schema/contract versions (`hexalith.release-verification-handoff.v3`, `hexalith.release-verification-handoff-deferred.v1`, `hexalith.publication-started.v1`, `hexalith.publisher-result.v1`, `frontcomposer.release-ledger-record.v2`, `frontcomposer.release-ledger-approval.v1`, `frontcomposer.release-ledger-signoff.v1`, `frontcomposer.release-ledger-solo-signoff.v1`), evaluator identity (`validate_evaluator` / `verify_evaluator_authorized` for `post_release` with `reusable: null` and `.github/workflows/release-evidence.yml` caller), all 8 dispositions across AD-15 Priorities 1→6, the 9-phase tie-break order, immutable attempt key `(repository, workflow_path, run_id, run_attempt)` and observation key `{release, verification}`, append-only incident monotonicity, and evidence required per disposition.
- R6: State explicitly that `deferred-no-ci-handoff` is valid only as the sole normative deferred sentinel and remains terminal, incident-bearing, and permanent; that AD-15 Priority 1 preempts missing/malformed artifacts so any qualifying publication-start or external-effect failure (including `publication_started=true`, zero external bytes, missing required archive) is `partial-publish-incident` requiring immutable incident preservation; and that remaining missing/duplicate/malformed/unauthenticated handoff failures route to Priority 3 `missing-artifact`.
- R6: State explicitly that once an incident or partial publication is recorded, retries or later green observations append only and cannot replace, weaken, or relabel the incident, and sign-offs are forbidden on incident-bearing or non-`compliant-candidate` observations.
- R6: Cite exact `17.6` commit/blob/SHA-256 identities and Gate 2b test suites rather than copying schema definitions or test code; state that `17.14` (`REL-LEDGER-2`) is unblocked by this acceptance.

**Never:**
- Modify `eng/release_handoff_v3.py`, `eng/release_attempt_ledger.py`, `tests/eng/test_release_*.py`, `.github/workflows/*`, `eng/dependency-graph-policy.json`, `references/Hexalith.*`, `docs/`, `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`, or any of the 9 reconciled `GOV-ACCEPT-2` source files.
- Absorb sibling Epic 17 scope: historical backfill (`17.14` / `REL-LEDGER-2`), workflow cutover (`17.3`, `17.7`, `17.8`), sandboxing (`17.4`), candidate archive (`17.5`), collision gate (`17.9`), conformance packet (`17.10`), or separate owner/readiness gates (`17.11`, `17.12`, `17.15`, `17.16`).
- Claim that `REL-LEDGER-1` closes `OD-1`–`OD-6`, `EXT-BUILDS-1`, `GOV-I`, `G-8`, enables ledger sign-off PRs (blocked on `OD-5`), or authorizes production publication.
- Create any `evidence/` directory or commit files > 1 MiB.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R6 | Acceptance receipt stored | Both Release Owner and Architect explicitly confirm Accept on `17.6` offline state model with disclosed scope limits | Dated receipt in this plan cites exact schema/classifier/test/commit/blob/SHA-256 identities and unblocks `17.14` (`REL-LEDGER-2`) only | No error expected |
| R6 | Priority 1 / Priority 2 / Priority 3 & monotonicity audit | Receipt documents `deferred-no-ci-handoff` (sole sentinel, terminal, permanent), Priority 1 (`publication_started=true`, zero external bytes, missing archive → `partial-publish-incident`), Priority 3 (`missing-artifact`), and append-only no-relabel rule | All 8 dispositions, 9-phase tie-break, attempt/observation keys, and sign-off prohibitions match `eng/release_attempt_ledger.py` & AD-15 verbatim | Any mismatch blocks receipt completion |
| R6 | `owner-decisions.md` cross-reference | Append concise `REL-LEDGER-1` pointer section below `OD-3` | `OD-1`–`OD-6` rows and open states remain verbatim intact; 9 `GOV-ACCEPT-2` sources remain untouched | Abort if any `OD-1`–`OD-6` row or reconciled source changes |

</frozen-after-approval>

## Code Map

- `eng/release_handoff_v3.py` (blob `bc3004b42c4c74a3990d659f73307cecf1c797f6`, SHA-256 `a0fba36e4031f933438183d6eddc347910d4133ac4f0af4e976253a606dac5c0`) -- Offline AD-5/AD-7/AD-15 handoff v3 (`L33`), deferred sentinel v1 (`L34`), `publication-started.v1` (`L35`), `publisher-result.v1` (`L36`), evaluator identity (`validate_evaluator` `L366`, `verify_evaluator_authorized` `L414`), and 3 skipped-publisher Jobs API shapes. Cite only; do not modify.
- `eng/release_attempt_ledger.py` (blob `1a3c4ecca7d8cb30cb680006463b530218e92860`, SHA-256 `c0512c238920dbfd20f98f103347e3fb0cb5c7be228b425246b5fedad7e67aa1`) -- `frontcomposer.release-ledger-record.v2` (`L26`, 19 keys `L81-101`), sign-off/approval schemas (`L27-29`), 8 `DISPOSITIONS` (`L31-40`), 9-phase `PHASE_ORDER` (`L54-64`), `classify_attempt` Priorities 1→6 (`L731-1310`), attempt/observation keys (`L1318-1356`), append-only `append_record` / `LedgerViolationError` (`L1467-1509`), `summarize_attempt` monotonicity (`L1413-1449`), and `verify_ledger` (`L1943-2157`). Cite only; do not modify.
- `tests/eng/test_release_handoff_v3.py` (blob `9cece2d98b012e76e665db5852a40057e4e91a9e`, SHA-256 `0eebe1ffd20074b0e82fa35c3558d215c9208e45eda16fb3bbb5c5a6234e3810`) -- 16 unit/CLI tests (`ReleaseHandoffV3Tests`) in `.github/workflows/quality.yml` Gate 2b (`L225`). Cite and re-verify; do not modify.
- `tests/eng/test_release_attempt_ledger.py` (blob `ee690c757cd150f1ff607c6e518265aa90b50695`, SHA-256 `8ee91b47ab893a6431a304c23f7fb4233361d4eee274108da0a743c1a493c57a`) -- 17 unit/CLI tests (`ReleaseAttemptLedgerTests`) in `.github/workflows/quality.yml` Gate 2b (`L226`). Cite and re-verify; do not modify.
- `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (`L783-1260` AD-15, `L1359-1508` AD-18) -- Normative state-model specification (part of 9-source `GOV-ACCEPT-2` set). Cite only; do not modify.
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-a-rel-ledger-1-accept-the-release-ledger-state-model-plan.md` -- Primary canonical `REL-LEDGER-1` decision receipt (this file).
- `_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md` (`L1-30`) -- Append concise dated `REL-LEDGER-1` cross-reference section below `OD-3` (outside 9-source `GOV-ACCEPT-2` set; preserve `OD-1`–`OD-6` untouched).

## Tasks & Acceptance

**Execution:**
- [ ] `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-a-rel-ledger-1-accept-the-release-ledger-state-model-plan.md` -- Append a `## Release-Ledger State Model Decision Receipt (REL-LEDGER-1)` section recording the 2026-12-07 **Accept** decision signed separately as Release Owner and Architect (`Jérôme Piquot` / `jpiquot`), citing exact schema/classifier versions, evaluator identity contract, all 8 dispositions & AD-15 Priority 1→6 ordering, deferred-sentinel/Priority-1/Priority-3 rules, immutable attempt & observation keys, append-only incident monotonicity, required evidence per disposition, exact `17.6` commit/blob/SHA-256 & Gate 2b test citations, disclosed offline-vs-live scope limits, and non-authorization boundaries -- Satisfies `17.13` as the canonical `[A · REL-LEDGER-1]` acceptance record without copying schemas or tests.
- [ ] `_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md` -- Append a concise `## REL-LEDGER-1 Release-Ledger State Model Acceptance` section below `OD-3` linking to the canonical receipt, stating the 2026-12-07 Accept disposition (unblocking `17.14` / `REL-LEDGER-2` only), and confirming `OD-1`–`OD-6`, `EXT-BUILDS-1`, `GOV-I`, `G-8`, and publication authorization remain unchanged -- Makes the decision immediately discoverable alongside GOV-1 owner tracking without altering `OD-1`–`OD-6` or any reconciled `GOV-ACCEPT-2` source.

**Acceptance Criteria:**
- R6: WHEN the `REL-LEDGER-1` decision receipt is stored, it shall identify the exact schema and classifier versions, evaluator identity contract, permitted dispositions and append-only transitions, immutable attempt/observation keys, append-only incident monotonicity rule, and required evidence for every disposition covering all failed, cancelled, deferred, no-releasable, partial-publication, blocked, and successful paths.
- R6: WHEN the receipt describes `deferred-no-ci-handoff`, Priority 1, and Priority 3, it shall confirm that `deferred-no-ci-handoff` is valid only as the sole deferred sentinel (terminal, incident-bearing, permanent), that any qualifying publication-start or external-effect failure (including `publication_started=true`, zero external bytes, and missing required archive) is `partial-publish-incident` requiring immutable incident preservation, and that remaining missing/duplicate/malformed/unauthenticated handoff evidence uses AD-15 Priority 3 `missing-artifact`.
- R6: WHEN an incident or partial publication has been recorded and a retry or later green verification occurs, the accepted model documented in the receipt shall permit only an appended observation and forbid replacing, weakening, or relabelling the incident.
- R6: WHEN the decision is stored, it shall cite the existing `17.6` schema implementation (`1280d77803a71ea1ecec8e7272eeb5228dee4435`, merged `d88ba1b3bc1ccd08fc9508e0ae5216b50be733e8`), classifier test suites (33 tests in Gate 2b), and AD-15/AD-18 spine rather than copying them, and shall explicitly state that `17.14` (`REL-LEDGER-2`) is unblocked while `OD-1`–`OD-6`, `EXT-BUILDS-1`, `GOV-I`, `G-8`, and publication authorization remain unchanged.

## Implementation Notes

## Plan Change Log

## Review Triage Log

## Design Notes

- **Citation-first receipt pattern:** Mirrors prior `[A · ...]` acceptance records (`story-a-e9-app-1`) by storing the authoritative signed receipt inside this story plan with exact Git commit, blob, and SHA-256 citations to `eng/release_handoff_v3.py`, `eng/release_attempt_ledger.py`, and their Gate 2b suites, keeping the receipt compact and drift-proof.
- **Discoverability without ledger churn:** Appending a brief 5–8 line pointer section in `owner-decisions.md` mirrors the existing `## OD-3 Builds implementation-base nomination` pattern while keeping `OD-1`–`OD-6` intact and leaving `rel-ai-1-release-evidence-ledger.md` clean for `17.14`.

## Verification

**Commands:**
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py -v` -- expected: 33/33 tests pass (exit 0).
- `for f in eng/release_handoff_v3.py eng/release_attempt_ledger.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py; do printf "%s %s %s\n" "$f" "$(git hash-object "$f")" "$(sha256sum "$f" | awk '{print $1}')"; done` -- expected: all 4 blob and SHA-256 hashes match the values cited in the decision receipt.
- `bash eng/check-committed-files.sh` -- expected: exit 0 (no `evidence/` dirs or files > 1 MiB).
- `git status --short` -- expected: only this story plan and `_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md` modified/added (zero edits to workflows, `eng/`, `tests/`, `docs/`, `rel-ai-1-release-evidence-ledger.md`, or the 9 `GOV-ACCEPT-2` sources).

**Manual checks (if no CLI):**
- Confirm the receipt records dated Release Owner and Architect identities separately, explicit Accept disposition, all 8 dispositions and required evidence, deferred-sentinel/Priority-1/Priority-3 rules, immutable keys & append-only monotonicity, exact `17.6` commit/file/test citations, disclosed scope limits, and non-authorization boundaries; confirm `owner-decisions.md` preserves `OD-1`–`OD-6` verbatim.
