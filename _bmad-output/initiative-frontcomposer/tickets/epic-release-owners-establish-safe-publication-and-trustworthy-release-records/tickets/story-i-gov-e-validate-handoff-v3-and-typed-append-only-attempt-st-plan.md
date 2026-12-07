---
title: 'Validate Handoff V3 and Typed Append-Only Attempt State'
type: feature
ticket: 6
created: '2026-12-07'
status: built
baseline_revision: 'e8a57495aef936c2a5d77450283b8d01f37555ce'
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
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R6

**Problem:** Current release tooling validates legacy v1 handoffs, classifies only three dispositions in `eng/release_disposition.py`, and constructs unvalidated `frontcomposer.release-ledger-record.v2` payloads inline without AD-15's total precedence, `publication_started` contract, or append-only incident monotonicity—blocking ledger-model acceptance (`17.13`) and historical backfill (`17.14`).

**Approach:** Add offline, stdlib-only Python 3.12+ validators and CLIs in `eng/release_handoff_v3.py` and `eng/release_attempt_ledger.py` implementing AD-15/AD-18 handoff v3, deferred sentinel, publisher-artifact, total ordered classification, extended `frontcomposer.release-ledger-record.v2`, and append-only attempt-ledger/sign-off rules, plus hostile-data and incident-preservation unit tests in CI Gate 2b.

## Boundaries & Constraints

**Always:**
- Enforce AD-5 canonical JSON (ASCII-only, no BOM/trailing newline, duplicate-key rejection, safe ints `0..9007199254740991`, no floats/NaN/Infinity, nonzero lowercase 40-hex commits, lowercase 64-hex SHA-256) and AD-7 governance archive caps (16 MiB raw, 16 members, 64 MiB uncompressed, depth `<= 8`, path `<= 240` bytes, ratio `<= 100:1`).
- Enforce strict XOR on `release-verification-handoff-<run_id>-<run_attempt>`: either `release-verification-handoff.json` (`hexalith.release-verification-handoff.v3`, 15 closed fields) + byte-exact `dependency-release-handoff.json`, or sole normative `release-verification-handoff.deferred.json` (`hexalith.release-verification-handoff-deferred.v1`, 8 closed fields).
- Enforce `publication_started` semantics (`hexalith.publication-started.v1`, `hexalith.publisher-result.v1`): builder execution, job start, `production` approval, or attestation minting alone never sets `publication_started=true`; `published=true` requires `publication_started=true` and publisher `conclusion == "success"`.
- Apply AD-15 Priorities 1→6 in strict order across the 8 permitted dispositions with deterministic `incident: {kind, phase}` (null only for `compliant-candidate`, `rejected-before-publication`, `gate-frozen`, `no-releasable-commits`; tie-break order `ci-authentication -> quality-authentication -> builder -> publisher -> handoff -> github-release -> nuget -> post-release -> ledger`).
- Extend `frontcomposer.release-ledger-record.v2` (19 closed fields) with immutable attempt key `(repository, workflow_path, run_id, run_attempt)` and observation key `{release, verification}`: byte-identical duplicates are idempotent, conflicting same-key writes fail closed (`non-compliant`, `phase: "ledger"`), and no retry, later green observation, or sign-off can delete, replace, weaken, or relabel an earlier incident.
- Keep both modules offline (no network/API calls) and Python 3.12+ stdlib-only.

**Never:**
- Edit `.github/workflows/{ci,release,release-publish,release-evidence}.yml`, `eng/dependency-graph-policy.json`, or `references/Hexalith.*`; keep Epic 1 closed, `HEXALITH_RELEASE_PUBLISH_ENABLED=false`, and the 2026-12-06 Builds base nomination (`2a7c80630e4fe2a13b322fd4c1d9410adf64fa9a`) unpinned pending `OD-3` / `EXT-BUILDS-1`.
- Mutate active v1/v2 contracts in `eng/{dependency_handoff,release_disposition,release_evidence}.py` or `tests/ci-governance/fixtures/release-verification-handoff-valid.json`.
- Absorb sibling tickets: workflow wiring (`17.3`), candidate sandboxing (`17.4`), candidate descriptor (`17.5`), protected publishing (`17.7`), `release-incident-preservation.yml` / 12-slot preservation (`17.8`), asset-collision gate (`17.9`), conformance packet (`17.10`), ledger-model acceptance (`17.13`), or historical backfill (`17.14`).
- Create any `evidence/` directory or commit files > 1 MiB.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R6 | Valid v3 archive | ZIP with v3 JSON + exact CI copy matching `ci_handoff.evidence_sha256` & API digest | Validates archive + 15-field payload; returns canonical digest | No error expected |
| R6 | Valid deferred sentinel | Sole normative deferred JSON (`deferred:true`, `publication_started:false`), `verify-source` failed, no CI handoff, publisher skipped, zero external bytes | Priority 2 → `deferred-no-ci-handoff`, `incident:{kind:"deferred-no-ci-handoff", phase:"ci-authentication"}` | `candidate:null` rejected if API `head_sha` is valid 40-hex |
| R6 | Mixed / squatted archive | Both v3 and deferred members, CI copy hash mismatch, unexpected artifact, or `created_at < producing_job.started_at` | Priority 3 → `missing-artifact` (`phase:"handoff"`) unless Priority 1 triggers | Rejects duplicate keys, floats, unsafe ints, oversized ZIPs |
| R6 | Shared Priority 1 regression | `publication_started=true`, zero external bytes, missing required archive | Priority 1 → `partial-publish-incident` (`phase:"publisher"`), never `missing-artifact` or `non-compliant` | Preempts concurrent artifact/API errors |
| R6 | Pre-mutation denial | Protected job starts & mints attestation, fails before mutation (`publication_started=false`, zero external bytes, closed `prepublication_denial`) | Priority 4 → `rejected-before-publication` (`incident:null`) | `publication_started=true` with failure routes to Priority 1 |
| R6 | Deferred + unexpected approval | Valid, coordinate-matched deferred sentinel with `review_state:"unexpected-approval"` | Priority 5 → `non-compliant` (`phase:"publisher"`) | Transient API outage (`actors:null`) does not preempt P2/P3 |
| R6 | Priority 6 disjoint states | `run_attempt==1`, zero external bytes, skipped publisher (all 3 Jobs API shapes), `review_state:"not-requested"`, valid `environment_protection`, gate `"false"` vs gate `"true"` + `release_plan:null` | `gate-frozen` or `no-releasable-commits` (`incident:null`); `run_attempt > 1` or builder failure/cancel → P5 `non-compliant` | Zero or multiple P6 matches fall back to `non-compliant` |
| R6 | Retry / overwrite after incident | Ledger holds incident for attempt `(repo, wf, id, att)`; later green observation, retry `att+1`, or conflicting same-key write arrives | Prior incident stays immutable; attempt stays permanently incident-bearing; conflicting same-key write fails closed (`phase:"ledger"`); byte-identical re-append is idempotent | Sign-offs rejected on incident-bearing or non-`compliant-candidate` observations; `solo-signoff.v1` rejected when `len(release_owner_logins) >= 2` |

</frozen-after-approval>

## Code Map

- `eng/dependency_graph.py` -- Reuse `GraphError`, `canonical_bytes`, `canonical_digest`, `require_commit`, `normalize_identity`, `normalize_path`. Do not modify.
- `eng/dependency_handoff.py` -- Reuse `ROOT_REPOSITORY`, `CI_WORKFLOW_PATH`, `RELEASE_WORKFLOW_PATH`, `CI_HANDOFF_SCHEMA`, `validate_evaluator`, `validate_policy_projection`, `validate_ci_handoff`. Do not modify (in `RELEASE_DEFINITION_FILES`).
- `eng/publication_candidate.py` -- Mirror AD-5 JSON loader (`_json`, `_ad5`, `MAX_INTEGER`), `ASSET_RE`, `validate_version`, and bounded streaming ZIP reader. Do not modify.
- `eng/release_disposition.py` -- Legacy v2 3-state classifier pinned by `CiGovernanceTests` and `ReleaseModelGovernanceTests`. Do not modify.
- `eng/release_handoff_v3.py` -- New offline AD-15 handoff v3, deferred sentinel, `publication-started.v1`, `publisher-result.v1`, archive XOR/squatting, and skipped-publisher topology validator + CLI.
- `eng/release_attempt_ledger.py` -- New offline AD-15/AD-18 Priority 1→6 classifier, 19-field `frontcomposer.release-ledger-record.v2` builder/validator, append-only ledger store/verifier, and sign-off validators (`approval.v1`, `signoff.v1`, `solo-signoff.v1`) + CLI.
- `tests/eng/test_release_handoff_v3.py` -- New unit + CLI suite for handoff v3, deferred sentinel, publisher artifacts, archive XOR/squatting, and topology.
- `tests/eng/test_release_attempt_ledger.py` -- New unit + CLI suite for Priorities 1→6, shared Priority 1 fixture, append-only retry/incident preservation, and sign-off rules.
- `.github/workflows/quality.yml` -- Append both new unittest commands in `Gate 2b: Dependency graph semantic policy tests` (lines 210–225).

## Tasks & Acceptance

**Execution:**
- [x] `eng/release_handoff_v3.py` -- Implement offline AD-5/AD-7/AD-15 validators and CLI (`validate-handoff-archive`, `validate-handoff`, `validate-deferred`, `validate-publication-started`, `validate-publisher-result`) for v3 handoff, deferred sentinel, publisher artifacts, bounded ZIP XOR, artifact squatting defense, and 3 verified skipped-publisher Jobs API shapes -- Delivers the local handoff boundary without touching active v1/v2 release definitions.
- [x] `eng/release_attempt_ledger.py` -- Implement total ordered AD-15/AD-18 classifier (`classify`), 19-field `frontcomposer.release-ledger-record.v2` validator (`validate-record`), append-only ledger store/verifier (`append-record`, `verify-ledger`), and sign-off validators (`validate-signoff`) -- Enforces Priorities 1→6, 9-phase tie-break, and permanent incident monotonicity across retries.
- [x] `tests/eng/test_release_handoff_v3.py` -- Add unit and CLI tests covering v3 archive + exact CI copy, valid deferred sentinel, mixed/duplicate/malformed/squatted archives, `publication_started` pre-mutation timing, 3 skipped-publisher shapes, and hostile AD-5/AD-7 inputs -- Proves fail-closed handoff validation offline.
- [x] `tests/eng/test_release_attempt_ledger.py` -- Add unit, matrix, and CLI tests covering Priorities 1→6, all 8 dispositions, phase tie-breaks, shared Priority 1 regression fixture, AD-18 actor/environment checks, 19-field ledger records, append-only retry/overwrite incident preservation, and multi-owner vs solo sign-off rules -- Proves total classification and incident monotonicity for `17.13` and `17.14`.
- [x] `.github/workflows/quality.yml` -- Add `tests/eng/test_release_handoff_v3.py` and `tests/eng/test_release_attempt_ledger.py` under `Gate 2b: Dependency graph semantic policy tests` -- Runs both suites in CI without modifying protected release workflows.

**Acceptance Criteria:**
- R6: WHEN `eng/release_handoff_v3.py validate-handoff-archive` evaluates a `release-verification-handoff-<run_id>-<run_attempt>` archive, the validator shall enforce strict XOR between (a) valid v3 handoff + byte-identical `dependency-release-handoff.json` and (b) sole normative deferred sentinel v1, rejecting malformed JSON, duplicate members, hash mismatches, and run-scoped squatting.
- R6: WHEN `eng/release_attempt_ledger.py classify` evaluates handoff, publisher artifacts, Jobs API topology, external inspection, and AD-18 actor/environment state, the classifier shall execute AD-15 Priorities 1→6 in order, assign one of the 8 dispositions with deterministic `incident.{kind, phase}`, and emit a valid 19-field `frontcomposer.release-ledger-record.v2`.
- R6: WHEN a retry or later observation is appended for an attempt that already recorded an incident, `eng/release_attempt_ledger.py` shall preserve the original incident unmodified, keep the attempt permanently incident-bearing, fail closed (`non-compliant`, `phase:"ledger"`) on non-identical same-key overwrites, and reject sign-offs targeting any non-`compliant-candidate` or incident-bearing observation.

## Implementation Notes

- Created standalone offline stdlib-only Python modules [eng/release_handoff_v3.py](../../../../../eng/release_handoff_v3.py) and [eng/release_attempt_ledger.py](../../../../../eng/release_attempt_ledger.py) plus unit/CLI test suites [tests/eng/test_release_handoff_v3.py](../../../../../tests/eng/test_release_handoff_v3.py) and [tests/eng/test_release_attempt_ledger.py](../../../../../tests/eng/test_release_attempt_ledger.py), and registered both suites in `.github/workflows/quality.yml` under Gate 2b.
- Kept `.github/workflows/{ci,release,release-publish,release-evidence}.yml`, `eng/dependency-graph-policy.json`, `eng/{dependency_handoff,release_disposition,release_evidence}.py`, and `references/Hexalith.*` untouched per `OD-3` / `EXT-BUILDS-1` hold.
- Applied 12 targeted review patches from Pass 1 (`quick`) covering malformed Priority 1 signals (`published`/`publication_started_artifact`), full `ExternalInspection` checks in `all_compliant`, fail-closed empty `release_owner_logins` + deferred `unexpected-approval`, job-conclusion & cancelled-denial enforcement, coordinate/candidate binding & `is_no_releasable` tag check, `validate_ledger_record` strict AD-15/AD-18 checks, hyphenated-login signoff prefix collision, `verify_ledger` hardening, v3 `expected_head_sha`, off-`main` deferred conclusion agreement, nonzero `ci_handoff` commits + `caller.commit` checks, and backward-scan dual-EOCD detection.
- Observed pre-existing baseline failures outside scope (unmodified files): 1 in `tests/eng/test_dependency_graph.py` (`Hexalith.FrontComposer.Bench` vs `dg._FRONTCOMPOSER_IMMUTABLE_PROJECTS`) and 3 in C# `Category=Governance` (`CentralPackageVersions`, `AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog`, `E2EGovernanceAndStoryTenFourBoundariesRemainExplicit`).

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — Verdicts: 8 high, 4 medium, 0 low, 0 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence |
|---|---|---|---|---|
| 1 | `eng/release_attempt_ledger.py:648-676` | high | patch | Verified: `inspect_handoff_archive` fallback only scans `publication_started: true`, discarding `release.published: true` and non-null `publication_started_artifact` on malformed v3 handoffs, shadowing AD-15 Priority 1 trigger (d)/(a) into Priority 3. |
| 2 | `eng/release_attempt_ledger.py:601-611,883-916` | high | patch | Verified: `all_compliant` never checks `external_inspection.{github_found,nuget_found,github_verified,nuget_bytes_verified,repository_signatures_verified}`, allowing `compliant-candidate` with zero/unverified external bytes if top-level flags are true. |
| 3 | `eng/release_attempt_ledger.py:836-862,883-916,1002-1008,1069-1084,1106-1112` | high | patch | Verified: gating `compute_review_state` on `and owners` skips `unexpected-approval` detection on deferred runs with empty `owners` and fails open for `pub_ran` when `release_owner_logins` is empty. |
| 4 | `eng/release_attempt_ledger.py:809-825,883-916,1052,1106-1112,1148-1159`; `eng/release_handoff_v3.py:1066-1070` | high | patch | Verified: `verify-source`/`verify-release-policy` conclusions are unchecked in P1/P5/P6, publisher denials accept `cancelled`, and `pub_ran` is `False` when `publisher_verified_skipped=False` with `publisher_conclusion=None`. |
| 5 | `eng/release_attempt_ledger.py:994-1008,1154-1196,2000-2061` | high | patch | Verified: `classify_attempt` does not check `sentinel`/`handoff` `release_run` or `candidate` against `release_run`/`candidate_head_sha` (including `candidate:null` with valid `head_sha`), and `is_no_releasable` omits `eff_tag is None` causing a `LedgerError` crash instead of P5 fallback. |
| 6 | `eng/release_attempt_ledger.py:515-580` | high | patch | Verified: `validate_ledger_record` allows `published=True` on `missing-artifact`/`non-compliant`, omits denial-to-`review_state`/env-compliance binding on `rejected-before-publication`, skips `compute_review_state` when `release_owner_logins` is passed, and omits `quality_run` success check on non-incident dispositions. |
| 7 | `eng/release_attempt_ledger.py:1794-1806` | high | patch | Verified: `startswith(f"{prefix}-")` collides distinct hyphenated GitHub logins (`alice` vs `alice-ops`), falsely raising `LedgerViolationError` when appending a second owner's sign-off. |
| 8 | `eng/release_attempt_ledger.py:1871-1968,2158-2208` | high | patch | Verified: `verify_ledger` fabricates `f"{signer}-peer"` (exceeding 39 chars on 35–39 char logins), skips companion-approval check and cross-file solo/multi-owner consistency when `policies_by_commit is None`, and calls `doc.get(...)` without checking `isinstance(doc, dict)`. |
| 9 | `eng/release_handoff_v3.py:1484-1579` | medium | patch | Verified: `validate_handoff_archive` forwards `expected_head_sha` on the deferred branch but ignores it on the v3 branch. |
| 10 | `eng/release_handoff_v3.py:1837-1868` | medium | patch | Verified: `validate_release_job_topology(..., off_main_deferred=True)` never verifies that aggregate 3-state job conclusion agrees with `handoff_job_results`. |
| 11 | `eng/release_handoff_v3.py:413-424,1099-1115` | medium | patch | Verified: `validate_handoff_v3` allows all-zero OIDs inside `ci_handoff` edges/evaluator (because `dg.require_commit` allows `"0"*40`), and `verify_evaluator_authorized` skips `caller["commit"] == candidate` for non-same-repo stages. |
| 12 | `eng/release_handoff_v3.py:1231-1246` | medium | patch | Verified: `tail[pos + 22:]` after `tail.rfind(b"PK\x05\x06")` can never contain `b"PK\x05\x06"`, making the dual-EOCD comment check dead code. |

## Design Notes

- **Standalone offline modules (mirrors `eng/publication_candidate.py`):** Leaves `eng/dependency_handoff.py` (in `RELEASE_DEFINITION_FILES`) and `eng/release_disposition.py` (pinned by `CiGovernanceTests`) untouched until AD-13/AD-16 two-phase activation (`17.3`/`17.7`/`17.8`).
- **Ledger directory layout:** Canonical observations at `<root>/observations/<rel_id>-<rel_att>-<ver_id>-<ver_att>.json`, multi-owner approvals at `<root>/approvals/...-<signer_lower>.json`, signoffs at `<root>/signoffs/...-<signer_lower>[-<review_id>].json`. `append_record` is idempotent on byte-identical same-key writes and raises `LedgerViolationError(disposition="non-compliant", phase="ledger")` on conflicting same-key overwrites; `summarize_attempt` preserves `incident_bearing=True` across retries and later green observations.

```python
# Shared Priority 1 regression fixture (reusable by 17.8):
rec = classify_attempt(
    handoff_state=HandoffArchiveState(status="missing", error="archive missing"),
    publication_started=True,
    external_inspection=ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
    ...
)
assert rec["disposition"] == "partial-publish-incident"
assert rec["incident"] == {"kind": "partial-publish-incident", "phase": "publisher"}
```

## Verification

**Commands:**
- `PYTHONDONTWRITEBYTECODE=1 python3 -m py_compile eng/release_handoff_v3.py eng/release_attempt_ledger.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py` -- expected: exit 0.
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py -v` -- expected: all new tests pass.
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_dependency_graph.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_handoff.py tests/eng/test_publication_candidate.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_release_evidence_v2.py` -- expected: all existing Gate 2b Python suites pass.
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --filter-trait "Category=Governance" --filter-not-trait "Category=GovernanceBuild" --no-artifact-post-processing` -- expected: all C# Governance tests pass.
- `bash eng/check-committed-files.sh` -- expected: exit 0.
