---
title: 'Implementation Readiness Gate — frontcomposer'
date: '2026-11-29'
reviewed_commit: 'fc0bdb93e185bc72ba8b19fee5180085966f9c8e'
verdict: 'FAIL'
sprint_tracking_updated: false
---

# Implementation Readiness Gate — frontcomposer

**Verdict: FAIL** · Assessed `2026-11-29` against `HEAD` `fc0bdb93e185bc72ba8b19fee5180085966f9c8e`.

Tracking regeneration (`_bmad-output/implementation-artifacts/sprint-status.yaml`) was skipped per the readiness gate stop rule.

## Scope and Artifact Inventory

Assessed the active planning corpus against the remaining open backlog (Story 16.3 `in-progress`, Story 17.2 `review`, Stories 17.3–17.16 `backlog`):

- **Product requirements:** [prd.md](prd.md), [prd-addendum-2026-09-08.md](prd-addendum-2026-09-08.md), [PRD post-approval validation (2026-11-20)](prds/prd-frontcomposer-2026-11-20/post-approval/validation-report.md)
- **Architecture:** [architecture.md](architecture.md), [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md), [Architecture validation (2026-11-21)](architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-21.md)
- **UX design:** [ux-design.md](ux-design.md), [DESIGN.md](ux-designs/ux-frontcomposer-2026-09-09/DESIGN.md), [EXPERIENCE.md](ux-designs/ux-frontcomposer-2026-09-09/EXPERIENCE.md), [UX recheck (2026-11-21)](ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md)
- **Epics and recent course corrections:** [epics.md](epics.md), [sprint-change-proposal-2026-11-20.md](sprint-change-proposal-2026-11-20.md), [sprint-change-proposal-2026-11-21.md](sprint-change-proposal-2026-11-21.md), [sprint-change-proposal-2026-11-22.md](sprint-change-proposal-2026-11-22.md)
- **Execution context checked for drift:** [sprint-status.yaml](../implementation-artifacts/sprint-status.yaml), [spec-16-3-approve-or-reject-the-exact-runtime-migration.md](../implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md), [epic-17-context.md](../implementation-artifacts/epic-17-context.md), [deferred-work.md](../implementation-artifacts/deferred-work.md), [eng/dependency_handoff.py](../../eng/dependency_handoff.py)

### Verified Passing Checks

- All 38 active FR identifiers (`FR1`–`FR30`, `FR19a`, `FR29.1`–`FR29.7`) trace cleanly across [epics.md](epics.md) Requirements Inventory, FR Coverage Map, and Epic List with zero orphan FRs.
- `python3 eng/dependency_graph.py validate --commit fc0bdb93e185bc72ba8b19fee5180085966f9c8e` exits `0` with 76 edges following the accepted and retired Story 16.3 dependency transition (`2abe157d`).

## Why the Gate Fails

A developer cannot implement the remaining Epic 17 GOV-1 stories (`17.5`, `17.6`, `17.8`, `17.10`, `17.13`) or close final product readiness (`17.16`) without inventing unrecorded decisions or contradicting recorded contracts. Four High-severity contradictions from the November 21 architecture validation remain unresolved in `ARCHITECTURE-SPINE.md`, and three reproducing UX/implementation defects from the November 21 UX recheck have no open story or residual owner.

## Findings Ordered by Severity

### High

#### 1. CI handoff `evaluator.caller` wire shape contradicts `eng/dependency_handoff.py`

- **Affected stories:** 17.5 (`GOV-D`), 17.6 (`GOV-E`), 17.10 (`GOV-J`)
- **Conflict:** [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) AD-12 (line 421) defines `caller` as 3 members (`{repository, workflow_path, blob_sha256}`), and AD-13 (lines 574–577) states that the CI handoff `evaluator` uses `{caller, reusable, actions, definition_digest}` in those AD-12 source shapes. However, [eng/dependency_handoff.py](../../eng/dependency_handoff.py) (lines 55–106, 131–143) requires a 4-member wire `caller` (`{repository, workflow_path, commit, blob_sha256}`), computes `definition_digest` over all 4 members, and projects down to 3 members only for policy lookup.
- **Remediation skill:** `bmad-architecture` — amend AD-12/AD-13 to distinguish the 4-member wire `caller` shape from the 3-member policy-lookup projection and pin a shared fixture.

#### 2. GOV-1 conformance equality map applies Release evaluator pins to CI handoffs

- **Affected stories:** 17.10 (`GOV-J`)
- **Conflict:** [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) AD-13 (line 580) permits CI and Release to use different Builds pins, yet the GOV-1 conformance equality map (lines 1254–1259) applies `builds_commit` and `caller_blob_sha256` to *"Every handoff"*. Because the CI handoff carries the CI evaluator, a literal conformance validator rejects valid CI handoffs whenever CI and Release pins differ.
- **Remediation skill:** `bmad-architecture` — scope conformance equality bindings by stage (CI handoff → CI evaluator; Release handoff → Release evaluator; verification → authenticated Release attempt).

#### 3. AD-18 mandatory nonempty `approvers` contradicts the required `gate-frozen` skipped-publisher fixture

- **Affected stories:** 17.6 (`GOV-E`), 17.8 (`GOV-G`), 17.10 (`GOV-J`), 17.13 (`REL-LEDGER-1`)
- **Conflict:** [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) AD-18 (lines 922–929) mandates that ledger `actors.environment.approvers` is a nonempty set containing at least one authorized Release Owner and classifies missing actor/environment state as `non-compliant`. Meanwhile, AD-15 (line 735) and the GOV-1 `gate_frozen_release` fixture (lines 1244–1249) require a skipped publisher (`publisher_conclusion: "skipped"`, `disposition: "gate-frozen"`, `incident: null`), which never requests a `production` environment deployment review.
- **Remediation skill:** `bmad-architecture` — define an explicit ledger representation for a verified skipped publisher separately from missing approval when the protected publisher actually ran.

#### 4. Conflicting disposition precedence for `publication_started=true`, zero external bytes, and a missing archive

- **Affected stories:** 17.6 (`GOV-E`), 17.8 (`GOV-G`), 17.13 (`REL-LEDGER-1`)
- **Conflict:** [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) AD-15's disposition table (line 740) and incident-recovery rule (line 802) route `publication_started=true` with incomplete/absent artifacts to `partial-publish-incident`, whereas the precedence prose (lines 745–751) prioritizes `partial-publish-incident` only when *"external NuGet/GitHub Release publication evidence"* exists and otherwise routes a missing required archive to `missing-artifact`.
- **Remediation skill:** `bmad-architecture` — establish one total ordered disposition precedence rule across the table, precedence prose, and incident-recovery clause.

#### 5. Open UX/implementation defects (`FL-1` High, `FL-2` Medium, `F3` Medium) have no open story owner

- **Affected stories:** Orphan gap before Story 17.16 (`PRD-APP-1`)
- **Gap:** The [November 21 UX recheck](ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md) records three reproducing `Counter.Web` defects against the revised UX contracts:
  - `FL-1` (High): narrow hamburger drawer exposes no Module destination.
  - `FL-2` (Medium): generated status cells omit visible text at rest.
  - `F3` (Medium): pending command summary claims status checking when polling is disabled.
  All Epic 13 stories (`13.1`–`13.9`) are `done`, and none of `FL-1`, `FL-2`, or `F3` is assigned to an open story in [epics.md](epics.md) or tracked in [deferred-work.md](../implementation-artifacts/deferred-work.md), even though Story 17.16 (`PRD-APP-1`) requires OI-16 / UX acceptance before product readiness.
- **Remediation skill:** `bmad-correct-course` — assign `FL-1`, `FL-2`, and `F3` to a bounded story/residual or record an explicit owner disposition prior to `PRD-APP-1`.

### Medium

#### 6. Unspecified schema for `release-verification-handoff.deferred.json` and AD-4/AD-8 self-reference diff key

- **Affected stories:** 17.5 (`GOV-D`), 17.6 (`GOV-E`), 17.13 (`REL-LEDGER-1`)
- **Gap:** [ARCHITECTURE-SPINE.md](architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) AD-15 (lines 633–637) names `release-verification-handoff.deferred.json` without defining its exact JSON members or coordinate checks, and AD-4/AD-8 leave logical edge-key identity ambiguous for root self-references at two depths (previously flagged in [validation-report-2026-11-21.md](architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-21.md)).
- **Remediation skill:** `bmad-architecture`.

#### 7. Stale dependency-recovery prerequisite in Story 17.3 and Epic 17 context

- **Affected stories:** 17.3 (`GOV-B`), 17.12 (`GOV-ACCEPT-2`)
- **Conflict:** [epics.md](epics.md) Story 17.3 (line 4225) and [epic-17-context.md](../implementation-artifacts/epic-17-context.md) (line 52) still block Story 17.3 on the November 22 failed restoration (`4cecae4e` → `a79cc810`/`8199bcf7`). Today's accepted and retired transition in [spec-16-3](../implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md) (`2abe157d`) resolved that dependency recovery, leaving `EXT-BUILDS-1` as the remaining external prerequisite for Story 17.3. Updating `ARCHITECTURE-SPINE.md`, `epics.md`, or `prd.md` will also require refreshing the nine-source digest register cited by Story 17.12.
- **Remediation skill:** `bmad-correct-course` (or `bmad-create-epics-and-stories` alongside the architecture/PRD updates).

#### 8. Unresolved Medium PRD validation gaps affecting Story 17.16 (`PRD-APP-1`)

- **Affected stories:** 17.16 (`PRD-APP-1`)
- **Gap:** Four Medium findings from the [November 20 PRD validation report](prds/prd-frontcomposer-2026-11-20/post-approval/validation-report.md) remain open in [prd.md](prd.md) and [prd-addendum-2026-09-08.md](prd-addendum-2026-09-08.md):
  - FR-12 / NFR-8 / SM-8 lack an acceptance case for disabled polling (`Interval = 0`).
  - FR-23 / OI-19 omit already-delivered DOC-A/DOC-B verification evidence.
  - PRD §8.2 still queues the completed Story 15.1 validator repair.
  - Addendum §2 leaves target policy JSON fields (`release_owner_logins`, `attestation_capability`) ambiguous relative to currently enforced fields.
- **Remediation skill:** `bmad-prd`.

### Low

#### 9. Minor tracking/planning state discrepancies (`16.2`, `epic-13`, `epic-15`)

- **Affected tracking:** [epics.md](epics.md) (line 4605) states *"16.2: not invoked; tracking remains backlog"*, whereas [sprint-status.yaml](../implementation-artifacts/sprint-status.yaml) (lines 277–278) marks `16-2` as `done` per the November 16 Product Owner closure. In addition, `epic-13` and `epic-15` remain `in-progress` in [sprint-status.yaml](../implementation-artifacts/sprint-status.yaml) (lines 200–253) even though all of their stories and retrospectives are `done`.
- **Remediation skill:** `bmad-correct-course` (reconcile the 16.2 note and Epic 13/15 closure state when applying the course correction).

## Recommended Remediation Order

1. Run `bmad-architecture` to resolve Findings 1–4 and 6 in `ARCHITECTURE-SPINE.md`.
2. Run `bmad-prd` to resolve Finding 8 in `prd.md` and `prd-addendum-2026-09-08.md`.
3. Run `bmad-correct-course` to route Finding 5 (`FL-1`, `FL-2`, `F3`), update Story 17.3's stale prerequisite (Finding 7), refresh the nine-source digest register for Story 17.12, and reconcile Finding 9.
4. Re-run `/bmad-sprint-planning` to verify a clean **PASS** and refresh `sprint-status.yaml`.
