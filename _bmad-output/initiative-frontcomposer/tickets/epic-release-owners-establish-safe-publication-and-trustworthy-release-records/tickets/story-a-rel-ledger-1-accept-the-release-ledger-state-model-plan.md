---
title: 'Accept the Release-Ledger State Model'
type: chore
ticket: 13
created: '2026-12-07'
status: built
baseline_revision: '650146623aa5e8fd2320130f0560576592deb0ca'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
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
- [x] `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-a-rel-ledger-1-accept-the-release-ledger-state-model-plan.md` -- Append a `## Release-Ledger State Model Decision Receipt (REL-LEDGER-1)` section recording the 2026-12-07 **Accept** decision signed separately as Release Owner and Architect (`Jérôme Piquot` / `jpiquot`), citing exact schema/classifier versions, evaluator identity contract, all 8 dispositions & AD-15 Priority 1→6 ordering, deferred-sentinel/Priority-1/Priority-3 rules, immutable attempt & observation keys, append-only incident monotonicity, required evidence per disposition, exact `17.6` commit/blob/SHA-256 & Gate 2b test citations, disclosed offline-vs-live scope limits, and non-authorization boundaries -- Satisfies `17.13` as the canonical `[A · REL-LEDGER-1]` acceptance record without copying schemas or tests.
- [x] `_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md` -- Append a concise `## REL-LEDGER-1 Release-Ledger State Model Acceptance` section below `OD-3` linking to the canonical receipt, stating the 2026-12-07 Accept disposition (unblocking `17.14` / `REL-LEDGER-2` only), and confirming `OD-1`–`OD-6`, `EXT-BUILDS-1`, `GOV-I`, `G-8`, and publication authorization remain unchanged -- Makes the decision immediately discoverable alongside GOV-1 owner tracking without altering `OD-1`–`OD-6` or any reconciled `GOV-ACCEPT-2` source.

**Acceptance Criteria:**
- R6: WHEN the `REL-LEDGER-1` decision receipt is stored, it shall identify the exact schema and classifier versions, evaluator identity contract, permitted dispositions and append-only transitions, immutable attempt/observation keys, append-only incident monotonicity rule, and required evidence for every disposition covering all failed, cancelled, deferred, no-releasable, partial-publication, blocked, and successful paths.
- R6: WHEN the receipt describes `deferred-no-ci-handoff`, Priority 1, and Priority 3, it shall confirm that `deferred-no-ci-handoff` is valid only as the sole deferred sentinel (terminal, incident-bearing, permanent), that any qualifying publication-start or external-effect failure (including `publication_started=true`, zero external bytes, and missing required archive) is `partial-publish-incident` requiring immutable incident preservation, and that remaining missing/duplicate/malformed/unauthenticated handoff evidence uses AD-15 Priority 3 `missing-artifact`.
- R6: WHEN an incident or partial publication has been recorded and a retry or later green verification occurs, the accepted model documented in the receipt shall permit only an appended observation and forbid replacing, weakening, or relabelling the incident.
- R6: WHEN the decision is stored, it shall cite the existing `17.6` schema implementation (`1280d77803a71ea1ecec8e7272eeb5228dee4435`, merged `d88ba1b3bc1ccd08fc9508e0ae5216b50be733e8`), classifier test suites (33 tests in Gate 2b), and AD-15/AD-18 spine rather than copying them, and shall explicitly state that `17.14` (`REL-LEDGER-2`) is unblocked while `OD-1`–`OD-6`, `EXT-BUILDS-1`, `GOV-I`, `G-8`, and publication authorization remain unchanged.

## Implementation Notes

- Appended the canonical dated `REL-LEDGER-1` decision receipt (`## Release-Ledger State Model Decision Receipt (REL-LEDGER-1)`) below and added the concise `## REL-LEDGER-1 Release-Ledger State Model Acceptance` cross-reference pointer to [`_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md`](../../../spec-gov-1/owner-decisions.md#rel-ledger-1-release-ledger-state-model-acceptance) without modifying `OD-1`–`OD-6`, `eng/`, `tests/`, `.github/workflows/`, `docs/`, `rel-ai-1-release-evidence-ledger.md`, or any of the 9 reconciled `GOV-ACCEPT-2` source files.
- Re-verified all four `17.6` (`GOV-E`) implementation/test blob and SHA-256 hashes, all 33/33 Gate 2b offline tests, and `bash eng/check-committed-files.sh`.

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — Verdicts: 1 high, 2 medium, 1 low, 0 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence |
|---|---|---|---|---|
| 1 | `story-a-rel-ledger-1-...-plan.md:146` | high | patch | Verified against `eng/release_handoff_v3.py:1566-1581` and AD-15 `L790-795`: wording implied v3 handoff and `dependency-release-handoff.json` were mutually exclusive instead of required together and strictly XOR with `release-verification-handoff.deferred.json`. Patched wording. |
| 2 | `story-a-rel-ledger-1-...-plan.md:159-160` | medium | patch | Verified against `eng/release_attempt_ledger.py:488-502,780-785,1310,1403,1469`: `classify_attempt` calls `validate_evaluator` only and consumes caller-evaluated `verifier_closure_valid`/`policy_evaluator_valid`; `validate_ledger_record` calls `verify_evaluator_authorized` only when `policy` is supplied; `verification.run.head_sha^1` / `github.event.before` authentication is a live-workflow AD-15 requirement. Patched lines 159–160. |
| 3 | `story-a-rel-ledger-1-...-plan.md:136-141` | medium | patch | Verified via `git show 1280d778...:<path> | sha256sum` vs working tree: unlabelled `SHA-256` column held CRLF working-tree hashes beside LF Git blob IDs. Relabelled `CRLF SHA-256 (working tree)` and added explicit `LF SHA-256 (Git blob)` column with verified digests. |
| 4 | `story-a-rel-ledger-1-...-plan.md:1-208` | low | patch | Verified against `.editorconfig:5-8` (`end_of_line = crlf`) and `.gitattributes:1` (`* text=auto eol=crlf`): plan file was LF-only while sibling files and `owner-decisions.md` are CRLF. Converted plan file to CRLF without altering `<frozen-after-approval>` content. |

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

## Release-Ledger State Model Decision Receipt (REL-LEDGER-1)

### Decision & Named Approvers

- **Ticket / Gate:** Story `17.13` (`[A · REL-LEDGER-1] Accept the Release-Ledger State Model`, traces `R6`).
- **Decision Date:** `2026-12-07`.
- **Disposition:** **Accept** the implemented Story `17.6` (`GOV-E`) offline release-ledger state model within the disclosed scope limits and non-authorization boundaries below.
- **Authority:** Recorded pursuant to the explicit `2026-12-07` owner instruction ("apply recommended") captured in the frozen intent of this plan. Executing this story and passing automated tests do not themselves supply approval.
- **Release Owner Approval:** **Jérôme Piquot** (`jpiquot`; local git author `Jérôme Piquot <jpiquot@itaneo.com>`, session user `administrator`), explicitly confirmed **Accept** on `2026-12-07`.
- **Architect Approval:** **Jérôme Piquot** (`jpiquot`; local git author `Jérôme Piquot <jpiquot@itaneo.com>`, session user `administrator`), explicitly confirmed **Accept** separately on `2026-12-07`.
- **Role-Inference Boundary:** No additional governance role (Product Owner, Security reviewer, `Hexalith.Builds` owner, or repository administrator) is inferred from these two approvals.

### Rationale

Story `17.6` (`GOV-E`) delivers the offline, Python 3.12+ stdlib-only AD-5/AD-7/AD-15/AD-18 validators, total ordered attempt classifier, 19-field ledger record schema, append-only store/verifier, and multi-owner/solo sign-off validators, backed by 33 passing unit and CLI tests registered in `.github/workflows/quality.yml` Gate 2b (`L225-226`). All 8 dispositions, AD-15 Priorities 1→6, the 9-phase tie-break order, deferred-sentinel/Priority-1/Priority-3 precedence, immutable keys, and append-only incident monotonicity align verbatim with the normative GOV-1 architecture spine (`AD-15` and `AD-18`). Accepting this offline state model satisfies `REL-LEDGER-1` and unblocks historical backfill in Story `17.14` (`REL-LEDGER-2`) without prematurely cutting over live release workflows or weakening open governance gates.

### Exact Accepted Contracts & Citations

All normative definitions live in the cited Story `17.6` implementation, Gate 2b test suites, and GOV-1 architecture spine; this receipt cites their exact verified identities rather than duplicating schema definitions or test code.

#### Implementation, Test & Architecture Spine Identities

- **Story `17.6` (`GOV-E`) implementation commit:** `1280d77803a71ea1ecec8e7272eeb5228dee4435`, merged via `d88ba1b3bc1ccd08fc9508e0ae5216b50be733e8` (PR #128; Story `17.6` plan: [`story-i-gov-e-validate-handoff-v3-and-typed-append-only-attempt-st-plan.md`](story-i-gov-e-validate-handoff-v3-and-typed-append-only-attempt-st-plan.md)).
- **Normative architecture spine:** [`architecture-gov-1-2026-07-19.md`](../../../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md) — AD-15 (`L783-1260`) and AD-18 (`L1359-1508`); working-tree Git blob `4da66b855ec2a56e887fb2649f98880ca5de70a0`, LF SHA-256 `d87a3dc30ccfaf678079eb0ffc7e332e70005a333c7f99c6618b2fd0ef4e32e7`.
- **Implementation & Gate 2b test artifacts (33/33 tests passing):**

| File | Git Blob | LF SHA-256 (Git blob) | CRLF SHA-256 (working tree) | Role / Gate 2b Registration |
| --- | --- | --- | --- | --- |
| `eng/release_handoff_v3.py` | `bc3004b42c4c74a3990d659f73307cecf1c797f6` | `6772806603805ab855d6437b320e3c7dd31b18cbfa02c3a62854a2891d512c42` | `a0fba36e4031f933438183d6eddc347910d4133ac4f0af4e976253a606dac5c0` | Offline AD-5/AD-7/AD-15 handoff v3, deferred sentinel, publisher-artifact, archive XOR/squatting, evaluator identity, and skipped-publisher topology validator + CLI |
| `eng/release_attempt_ledger.py` | `1a3c4ecca7d8cb30cb680006463b530218e92860` | `3a551415194efcbfe045243eebf7ca1e93d85415a45ba2ad761b50e30004eea7` | `c0512c238920dbfd20f98f103347e3fb0cb5c7be228b425246b5fedad7e67aa1` | Offline AD-15/AD-18 Priority 1→6 classifier (`classify_attempt`), 19-field ledger record validator, append-only store/verifier, and sign-off validators + CLI |
| `tests/eng/test_release_handoff_v3.py` | `9cece2d98b012e76e665db5852a40057e4e91a9e` | `bfff02433a470b3346c4cb7a808f5aeebaf596eaceb4581fba9a1bf6732bf478` | `0eebe1ffd20074b0e82fa35c3558d215c9208e45eda16fb3bbb5c5a6234e3810` | `ReleaseHandoffV3Tests` — 16 unit/CLI tests (`.github/workflows/quality.yml:225`) |
| `tests/eng/test_release_attempt_ledger.py` | `ee690c757cd150f1ff607c6e518265aa90b50695` | `747974c0ac3e7f28a33bb8239f5873cf623f564d252df783e94d34b122c842c9` | `8ee91b47ab893a6431a304c23f7fb4233361d4eee274108da0a743c1a493c57a` | `ReleaseAttemptLedgerTests` — 17 unit/CLI tests (`.github/workflows/quality.yml:226`) |

#### Schema & Classifier Versions

- **Handoff & publisher-artifact schemas (`eng/release_handoff_v3.py:33-37`):**
  - `hexalith.release-verification-handoff.v3` (`L33`, 15 closed members; `release-verification-handoff.json` requires byte-exact `dependency-release-handoff.json` and binds manifest schema `hexalith.release-evidence.v4` at `L37`; that pair is in strict XOR with the sole normative deferred sentinel `release-verification-handoff.deferred.json`).
  - `hexalith.release-verification-handoff-deferred.v1` (`L34`, 8 closed members; sole normative deferred sentinel).
  - `hexalith.publication-started.v1` (`L35`, 6 closed members; crash- and handoff-loss-surviving pre-mutation marker).
  - `hexalith.publisher-result.v1` (`L36`, 10 closed members; terminal `if: always()` publisher evidence).
- **Ledger & sign-off schemas (`eng/release_attempt_ledger.py:26-29,81-101`):**
  - `frontcomposer.release-ledger-record.v2` (`L26`, 19 closed members `L81-101`).
  - `frontcomposer.release-ledger-approval.v1` (`L27`, 6 closed members; multi-owner approval PR payload, `len(release_owner_logins) >= 2`).
  - `frontcomposer.release-ledger-signoff.v1` (`L28`, 7 closed members; multi-owner projection PR sign-off, `len(release_owner_logins) >= 2`).
  - `frontcomposer.release-ledger-solo-signoff.v1` (`L29`, 6 closed members; single-owner PR sign-off, strictly `len(release_owner_logins) == 1`).
- **Encoding & archive bounds:** AD-5 canonical JSON (ASCII-only, no BOM/trailing newline, duplicate-key rejection, safe ints `0..9007199254740991`, no floats, nonzero lowercase 40-hex commits, lowercase 64-hex SHA-256) and AD-7 non-candidate archive ceilings (`16 MiB` raw, `16` members, `64 MiB` uncompressed, depth `<= 8`, path `<= 240` bytes, ratio `<= 100:1`).

#### Evaluator Identity Contract (`post_release`)

- **Offline shape & caller-identity validation (unconditional):** `validate_evaluator` (`eng/release_handoff_v3.py:366`, invoked unconditionally by `validate_ledger_record` at `eng/release_attempt_ledger.py:488-500` and `classify_attempt` at `L780-785`) enforces the AD-13 4-member-caller wire evaluator `{caller, reusable, actions, definition_digest}` with `reusable: null`, ordinally sorted unique `actions`, and matching canonical `definition_digest`; `validate_ledger_record` (`L494-500`) additionally requires `caller.repository == "github.com/hexalith/hexalith.frontcomposer"` and `caller.workflow_path == ".github/workflows/release-evidence.yml"`.
- **Offline policy authorization & AD-15 live-workflow boundary:** `verify_evaluator_authorized` (`eng/release_handoff_v3.py:414`) checks `evaluator` against active policy `evaluator_authorizations["post_release"]` when `validate_ledger_record` is called with the optional `policy` argument (`eng/release_attempt_ledger.py:501-502`, omitted by `append_record` and `_load_all_observations`); `classify_attempt` consumes caller-evaluated `verifier_closure_valid` and `policy_evaluator_valid` booleans rather than fetching or authorizing policies itself. Loading and authenticating the `post_release` policy commit against `verification.run.head_sha^1` / `github.event.before` (independent of `ci_handoff.dependency_policy.commit`) is an AD-15 live-workflow requirement enforced by `.github/workflows/release-evidence.yml` rather than an offline function check.

#### Permitted Dispositions, AD-15 Priority 1→6 Precedence, 9-Phase Tie-Break & Required Evidence

Total ordered precedence (`classify_attempt`, `eng/release_attempt_ledger.py:731-1310`; `DISPOSITIONS`, `L31-40`; `PHASE_ORDER`, `L54-64`; `ALLOWED_PHASES_BY_DISPOSITION`, `L67-72`), evaluated strictly in order **Priority 1 → Priority 6**:

- **9-phase tie-break order (earliest wins within the same disposition):** `ci-authentication` → `quality-authentication` → `builder` → `publisher` → `handoff` → `github-release` → `nuget` → `post-release` → `ledger`.
- **Non-incident dispositions (`incident: null`):** `compliant-candidate`, `rejected-before-publication`, `gate-frozen`, `no-releasable-commits`.
- **Incident-bearing dispositions (`incident: {kind, phase}` with `kind == disposition`):** `partial-publish-incident`, `deferred-no-ci-handoff`, `missing-artifact`, `non-compliant`.

| Precedence | Disposition | Incident / Allowed Phases | Required Evidence & Conditions (Failed, Cancelled, Deferred, No-Releasable, Partial-Publication, Blocked, Successful Paths) |
| --- | --- | --- | --- |
| Priority 1 | `partial-publish-incident` | `{kind: "partial-publish-incident", phase}` in `{publisher, github-release, nuget}` | Any closed Priority 1 trigger holds — (a) `publication_started=true` (including with zero external bytes and/or a concurrent missing/expired/unauthenticated required archive), (b) any external GitHub Release/draft/tag/asset or NuGet evidence exists, (c) external inspection is inconclusive after `publication_started=true` or any non-`skipped` publisher job, (d) `published=true` while `publication_started=false` or publisher did not conclude `success`, or (e) publisher concluded `success` with non-null `release_plan` and `publish_gate_variable == "true"` while `publication_started=false` or `published=false` — AND full `compliant-candidate` verification does not succeed. Requires immutable AD-15 `incident_recovery` preservation. |
| Priority 1 (all checks pass) | `compliant-candidate` | `null` | `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; non-null `release_plan`, `candidate`, and `tag`; authenticated `quality_run` (`conclusion == "success"`); publisher concluded `success`; `publication_started=true`; `published=true`; `prepublication_denial=null`; AD-18 `review_state == "approved"` (authorized Release Owner, distinct from dispatching/triggering actor when `len(release_owner_logins) >= 2`) and compliant `environment_protection`; and `manifest_verified`, `attestation_verified`, `published_bytes_verified`, `repository_signatures_verified`, and external GitHub/NuGet verification all `true`. |
| Priority 2 | `deferred-no-ci-handoff` | `{kind: "deferred-no-ci-handoff", phase: "ci-authentication"}` | Priority 1 does not match; `release-verification-handoff.deferred.json` (`hexalith.release-verification-handoff-deferred.v1`) is the sole normative archive member (`deferred: true`, `reason: "ci-handoff-not-authenticated"`, `publication_started: false`), matching authenticated `release_run` coordinates and `candidate` (`null` rejected whenever Release API `head_sha` is valid 40-hex); `verify-source` did not succeed and no valid push `ci.yml` handoff exists for `candidate` on `main`; publisher verified skipped; zero external bytes; and `review_state != "unexpected-approval"`. Terminal, incident-bearing, permanent. |
| Priority 3 | `missing-artifact` | `{kind: "missing-artifact", phase}` in `{ci-authentication, builder, publisher, handoff}` | Priorities 1–2 do not match; any phase-required artifact (`release-verification-handoff-*`, `dependency-release-handoff.json`, `publication-candidate-*` after builder success, `release-publisher-evidence-*`, post-authorization manifest/attestation), normative archive member (including mixed/duplicate/squatted archives or malformed/coordinate-mismatched deferred sentinels, excluding a valid coordinate-matched deferred sentinel disqualified solely by `unexpected-approval`), or required job topology (outside the 3 verified skipped-publisher Jobs API shapes) is absent, duplicate, malformed, or unauthenticated. |
| Priority 4 | `rejected-before-publication` | `null` | Priorities 1–3 do not match; `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; `publication_started=false`; `published=false`; zero external bytes; authenticated `quality_run` (`success`); all reached-phase contract/authorization checks pass; one closed `prepublication_denial` in `{builder-failed, attestation-unavailable, fallback-not-authorized, manifest-invalid, live-verification-failed, classification-blocked}` agrees with job results & `publisher-result.json`; AD-18 `review_state == "not-requested"` with non-null `environment_protection` for `builder-failed`, or `review_state == "approved"` with compliant `environment_protection` for post-entry publisher denials. (Builder `cancelled` under `"true"` gate records `prepublication_denial: null` and routes to Priority 5 `non-compliant`.) |
| Priority 5 | `non-compliant` | `{kind: "non-compliant", phase}` in any of the 9 `PHASE_ORDER` phases | Priorities 1–4 do not match; any other authenticated contract, policy, evaluator, authorization, verification, `run_attempt > 1` re-run, builder `failure`/`cancelled` under non-`"true"` gate, builder `cancelled` under `"true"` gate, `verify-release-policy` rejection, human `production` rejection/cancellation before runner entry, non-`skipped` publisher under non-`"true"` gate or null `release_plan` with verified zero external bytes, structurally valid deferred sentinel with `review_state: "unexpected-approval"`, AD-18 actor/environment failure (`actors: null`, `actors.environment: null`, `environment_protection: null`, `missing-approval`, `unexpected-approval`, non-compliant protection), verifier closure failure, ledger violation (`phase: "ledger"`), or zero/multiple Priority 6 matches. |
| Priority 6 | `gate-frozen` | `null` | Priorities 1–5 do not match; `release_run.run_attempt == 1`; `publish_gate_variable` is not literal `"true"` (nonempty string or `null`, never JSON boolean); authenticated `quality_run` (`success`); builder concluded `success` or `skipped`; publisher verified `skipped` (any of the 3 AD-15 Jobs API caller-skip shapes); `publication_started=false`; `published=false`; `prepublication_denial=null`; zero external bytes; non-null `environment_protection`; and AD-18 `review_state == "not-requested"` with `approvers: []`. |
| Priority 6 | `no-releasable-commits` | `null` | Priorities 1–5 do not match; `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; authenticated `quality_run` (`success`); builder succeeded with authenticated descriptor `release_plan: null` (`tag: null`); publisher verified `skipped` (any of the 3 AD-15 Jobs API caller-skip shapes); `publication_started=false`; `published=false`; `prepublication_denial=null`; zero external bytes; non-null `environment_protection`; and AD-18 `review_state == "not-requested"` with `approvers: []`. |

#### Normative Precedence Confirmations (Deferred Sentinel, Priority 1 & Priority 3)

- **Sole deferred sentinel (`deferred-no-ci-handoff`):** Valid **only** as the sole normative `release-verification-handoff.deferred.json` member when no CI handoff was authenticated and no Priority 1 trigger or `unexpected-approval` applies; it remains **terminal, incident-bearing, and permanent**. A structurally valid, coordinate-matched deferred sentinel whose sole disqualification is an observed `production` approval (`review_state: "unexpected-approval"`) routes deterministically to Priority 5 `non-compliant` (`phase: "publisher"`), unless Priority 1 applies.
- **Priority 1 preemption (`partial-publish-incident`):** AD-15 Priority 1 preempts missing, expired, squatted, or malformed artifacts and transient API errors. Any qualifying publication-start or external-effect failure — explicitly including the shared regression case `publication_started=true`, zero external bytes, and a missing required archive (`test_shared_priority1_regression_fixture`) — ALWAYS classifies as **`partial-publish-incident`** requiring immutable AD-15 `incident_recovery` preservation, never `missing-artifact` or `non-compliant`.
- **Priority 3 routing (`missing-artifact`):** All remaining missing, duplicate, mixed/XOR-violating, squatted, malformed, or unauthenticated handoff, artifact, deferred-sentinel, or job-topology failures route deterministically to AD-15 Priority 3 **`missing-artifact`**.

#### Immutable Keys, Append-Only Transitions, Incident Monotonicity & Sign-Off Rules

- **Immutable attempt key:** `(repository, workflow_path, run_id, run_attempt)` (`attempt_key_from_record`, `eng/release_attempt_ledger.py:1318-1320`).
- **Immutable observation key:** `{release: {repository, workflow_path, run_id, run_attempt}, verification: {repository, workflow_path, run_id, run_attempt}}` (`observation_key_from_record` / `validate_observation_key`, `eng/release_attempt_ledger.py:1323-1356`).
- **Append-only storage & conflict rejection:** Machine observations append canonically to `<root>/observations/<rel_id>-<rel_att>-<ver_id>-<ver_att>.json` (`append_record`, `L1467-1509`). Byte-identical same-key re-appends are idempotent; any non-identical same-key overwrite fails closed with `LedgerViolationError(disposition="non-compliant", phase="ledger")`. `verify_ledger` (`L1943-2157`) verifies canonical bytes, key-filename parity, sign-off eligibility, and mode consistency across the ledger directory.
- **Append-only incident monotonicity:** Once an incident or partial publication is recorded for a Release attempt, any retry (`run_attempt > 1`, itself ineligible for non-incident dispositions under AD-18) or later green verification observation may **append only** as a separate observation and can **never** delete, replace, weaken, hide, or relabel the recorded incident (`summarize_attempt` / `summarize_run`, `L1413-1464`, preserving `incident_bearing: true` monotonically).
- **Sign-off prohibitions:** Sign-off records (`approval.v1`, `signoff.v1`, `solo-signoff.v1`) never mutate machine observations, are strictly **forbidden** on any incident-bearing attempt or any non-`compliant-candidate` observation (`_validate_signoff_common`, `L1524-1563`), and enforce strict owner-count binding (`solo-signoff.v1` strictly `len(release_owner_logins) == 1`; `approval.v1` + `signoff.v1` strictly `len(release_owner_logins) >= 2`).

### Disclosed Scope Limits & Non-Authorization Boundaries

- **Unblocked downstream work (only):** This acceptance unblocks **Story `17.14` (`REL-LEDGER-2`)** — historical backfill of `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md` (which remains untouched by this receipt).
- **Disclosed offline-vs-live limits:**
  1. This acceptance covers the offline Story `17.6` implementation and the AD-15/AD-18 `post_release` evaluator contract only.
  2. Live workflow and policy cutover (`.github/workflows/release.yml`, `.github/workflows/release-publish.yml`, `.github/workflows/release-evidence.yml`, `.github/workflows/release-incident-preservation.yml`, and `eng/dependency-graph-policy.json`) remains gated on Stories `17.3`, `17.7`, `17.8`, `EXT-BUILDS-1`, and `OD-3`.
  3. Repository-tracked ledger sign-off PRs remain implementation-ineligible pending `OD-5` (no-bypass protected-`main` ruleset and `production` environment protection).
  4. Four helper functions in `eng/release_attempt_ledger.py` — `append_approval` (`L1820`), `append_signoff` (`L1863`), `summarize_attempt` (`L1413`), and `summarize_run` (`L1452`) — are Python-API-only today; the CLI exposes `classify`, `validate-record`, `append-record`, `verify-ledger`, and `validate-signoff`.
- **Non-authorization boundaries:**
  - `REL-LEDGER-1` does **not** close `OD-1`, `OD-2`, `OD-3`, `OD-4`, `OD-5`, or `OD-6`.
  - `REL-LEDGER-1` does **not** close `EXT-BUILDS-1`, `GOV-I`, or `G-8`.
  - `REL-LEDGER-1` does **not** enable ledger sign-off PRs (blocked on `OD-5`) or authorize production publication / re-enablement of `HEXALITH_RELEASE_PUBLISH_ENABLED`.
  - `REL-LEDGER-1` does **not** absorb or close sibling Epic 17 stories (`17.3`, `17.4`, `17.5`, `17.7`, `17.8`, `17.9`, `17.10`, `17.11`, `17.12`, `17.14`, `17.15`, `17.16`).
- **Cross-reference:** Concise dated pointer recorded at [`owner-decisions.md#rel-ledger-1-release-ledger-state-model-acceptance`](../../../spec-gov-1/owner-decisions.md#rel-ledger-1-release-ledger-state-model-acceptance) with `OD-1`–`OD-6` preserved verbatim.
