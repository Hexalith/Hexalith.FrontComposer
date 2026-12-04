---
title: "Sprint Change Proposal for the November 29 readiness findings"
date: "2026-11-29"
scope: "Moderate"
status: "approved and applied to planning"
type: "change-proposal"
created: "2026-11-29"
---

# Sprint Change Proposal — November 29, 2026

## 1. Issue summary

The November 29 implementation-readiness assessment found three UX defects without an open story, a superseded dependency prerequisite for Story 17.3, and sprint tracking that lagged completed work. Story 17.12 also pointed to the November 22 governance-source snapshot, which predates the current architecture edits. [Implementation-readiness assessment](../implementation-readiness/implementation-readiness.md) · [November 21 Counter.Web recheck](../ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md#open-implementation-findings)

## 2. Impact analysis

- **Epic 17.** Story 17.17 owns the three UX defects and supplies their focused evidence to Story 17.16 through OI-16. Story 17.3 still depends on `EXT-BUILDS-1`. Story 17.12 uses a fresh source snapshot for the pending Product Owner and Release Owner decision. [Epic 17](../archive-v6/epics.md#epic-17-release-owners-establish-safe-publication-and-trustworthy-release-records)
- **Epics 13, 15 and 16.** The Epic 13 and 15 tracking rows now reflect completion of their stories and retrospectives. Their published retrospective verdicts and open follow-ups still govern their respective evidence. Story 16.2 closed after the Product Owner recorded the transfer as not invoked. Story 16.3 remains in progress and G-3 remains open. [Epic 13 retrospective](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md) · [Epic 15 retrospective](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md) · [Story 16.2 decision](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-xfer-1-conditional-transfer-migration-approval-ownersh-plan.md#not-invoked-record--2026-11-16)
- **PRD, architecture and UX.** FR-8, FR-10–FR-12, FR-15 and the OI-16/G-4 gate already cover the intended UX. The shell and lifecycle architecture and the UX contracts define the behavior that Story 17.17 must prove. The course correction fits the existing MVP. The future changes are bounded to the responsive shell navigation, generated status-cell rendering, and pending command summary, with focused tests in the existing lanes. [PRD gate register](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Architecture invariants](../architecture-frontcomposer/architecture-frontcomposer.md#ux-ia-and-route-invariants) · [UX evidence trail](../ux-frontcomposer/ux-frontcomposer.md#ux-oi16-1---oi-16-evidence-trail)

## 3. Recommended approach

Use direct adjustment within Epic 17. One bounded implementation story gives Framework, UX and QA a single place to record the three results before Product considers OI-16. The tracking and register edits are low effort. Product fixes and focused verification are medium effort because they span shell navigation, generated projection rendering, and command lifecycle behavior. The main risk is incomplete proof across viewport changes, forced colors, or the two polling-off settings. Schedule the focused checks with Story 17.17 and use their results before Story 17.16. A rollback would discard accepted dependency recovery or delivered evidence. A scope reduction would leave existing operator requirements unmet.

## 4. Detailed changes

| Artifact and section | Before | Applied change and rationale |
| --- | --- | --- |
| Finding 5 · Epic 17, Stories 17.16 and 17.17, Epic 17 context and sprint tracking | FL-1, FL-2 and F3 reproduced in Counter.Web and had no open story owner. Story 17.16 required OI-16 generally. | Added Story 17.17 as `backlog`, owned by the Framework maintainer with UX and QA verification. Story 17.16 explicitly requires its evidence before OI-16 can satisfy final readiness. [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text) |
| Finding 7 · Story 17.3, Epic 17 dependencies and sprint comment | The November 22 restoration failed, and the live prerequisite still called for an Architect and Release Owner recovery disposition. | The named owners accepted the hosted recovery, and `2abe157d` retired the consumed transition with hosted verification. `EXT-BUILDS-1` is the remaining external prerequisite for Story 17.3 and caller activation. [Story 17.3](../archive-v6/epics.md#story-173-i--gov-b-select-the-accepted-split-publication-topology) · [Story 16.3 recovery acceptance](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29) |
| Story 17.12 · Governance-source digest register | The acceptance criteria linked to the November 22 nine-source set. | Appended a November 29 snapshot of the same nine Git-clean sources and linked it from Story 17.12 and the Epic 17 context. Earlier tables retain their dated scope. The fresh set includes the local architecture and PRD edits and requires reproduction from the eventual reviewed commit before the owners decide. [Nine-source register](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-for-the-2026-11-29-course-correction) |
| Finding 9 · Dated Epic 16 disposition | The November 15 account showed Story 16.2 as `backlog`. Sprint tracking already marked it `done`. | Made the November 15 state explicit as history and cited the November 16 Product Owner closure. The current story is `done`, with EVT-XFER-1 `not-required` because the original EventStore maintainer remained available. [Story 16.2 closure](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-xfer-1-conditional-transfer-migration-approval-ownersh-plan.md#not-invoked-record--2026-11-16) |
| Finding 9 · Epic 13 and Epic 15 sprint status | Both epics were `in-progress` with every story and retrospective `done`. | Set both parent tracking rows to `done`. Their open evidence, residuals and owner decisions retain their own tracking. [Sprint tracking](../archive-v6/sprint-status.yaml) |

## 5. Implementation handoff

| Owner | Completion evidence |
| --- | --- |
| FrontComposer Framework maintainer | Implement the three Story 17.17 corrections using the existing shell, status and command lifecycle contracts. |
| UX and QA | Verify keyboard access to authorized Modules at cold Phone and Tablet widths and after Desktop-to-Phone resize, with the Counter default tab, heading focus and current item. Verify localized generated status text at rest in normal and forced colors with its accessible name. Exercise both polling-off settings independently, with truthful pending text, zero status queries and the existing acknowledgement-based timing. Record each result against its tested revision and cite applicable CI. |
| Hexalith.Builds owner and FrontComposer Release Owner | Keep Story 17.3 in backlog pending the immutable, owner-accepted Builds revision. Use the existing delayed-activation criteria for the caller. |
| Product Owner and Release Owner | Reproduce all nine source digests at the reviewed commit and record a dated Story 17.12 decision. Refresh the source set after further edits. |
| Product Owner | Use Story 17.17 evidence alongside the full OI-16 requirements and other open gates when assessing Story 17.16. |

## Planning approval receipt — 2026-11-29

The requesting user approved the full Sprint Change Proposal on November 29, 2026, with the reply “approve”. The approval adopts the recorded backlog and tracking changes for Findings 5, 7 and 9 and the refreshed Story 17.12 digest register.

The Product Owner coordinates the backlog and the FrontComposer Framework maintainer owns implementation of Story 17.17, with UX and QA responsible for the focused evidence. Story 17.17 is queued ahead of Story 17.16. Story 17.12 awaits the dated Product Owner and Release Owner decision on the exact committed sources. [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text) · [Sprint tracking](../archive-v6/sprint-status.yaml)

## Verification

Sprint YAML validation passed and the generator dry run reported `in_sync: true`, with 17 epics and 141 stories. Dependency-graph validation at `fc0bdb93e185bc72ba8b19fee5180085966f9c8e` passed with 76 edges. All nine Git blob IDs and SHA-256 values reproduced from the current working tree. Story 17.17 remains queued for runtime verification. A full readiness reassessment is separate from these checks.
