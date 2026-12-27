---
type: "epic"
title: "Maintainers Verify and Approve Exact Runtime Compatibility"
status: "in-progress"
id: 16
parent: "initiative-frontcomposer"
covers: ["R38"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Maintainers Verify and Approve Exact Runtime Compatibility

## Description

FrontComposer, EventStore, and Release maintainers can bind one exact runtime tuple to live compatibility evidence and named approval without rewriting historical identities.

**Approved scheduling rule (2026-11-15).** Reserve one qualification/decision window of at most 24 hours, starting immediately before the separate seal push. Capture within two hours of the required same-attempt green results and schedule the three named migration decisions within that window. A repository-wide hold requires coordination with all active sessions and the workspace automation owner; a session-only hold does not satisfy or remove that prerequisite. Hold unrelated commits and dependency/catalog/policy changes only within the coordinated authority; external automation or coordination requires its owner's explicit authorization. An urgent fix ends the attempt. The Release Owner, with Architect involvement, records a bounded disposition within four working hours of drift, missing authority, failed qualification, timeout or a latest-main lineage conflict: schedule one fresh attempt, reject with corrective work, or request an explicit planning amendment. End the hold at decision or deadline; never extend it silently. G-3 stays open without exact evidence and the required decisions.

**Candidate lineage.** Approval covers only the exact tested commit C. Record/receipt descendants are distinct commits. A latest-main mismatch requires evidence or an explicitly approved planning resolution; no prior receipt transfers automatically. The record commit is not the tested tuple. No documentation exemption, semantic-compatibility exception or release-selector change is authorized.

**Current incident clarification (2026-11-15).** Repository-wide coordination was not achieved; it remains an open Release Owner action with Architect involvement, not a prerequisite silently removed by the session-only implementation. No working-hours calendar was supplied. Use conservative UTC disposition due time `2026-11-15T21:49:35Z`, no later than four elapsed hours after first drift `2026-11-15T17:49:35Z`; this defines no business calendar or named owner receipt and does not extend the outer deadline `2026-11-16T17:27:10Z`. Failed qualification means failed successor required steps; the expected seal-transition refusal under the previous policy is not itself a failed successor qualification. Other approved triggers, roles and deadlines remain unchanged.

## Outcome

FrontComposer, EventStore, and Release maintainers can bind one exact runtime tuple to live compatibility evidence and named approval without rewriting historical identities.

## Requirements

- R1 (parent R38, FR-29.7): Reconcile and approve the exact EventStore runtime identity.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)

## Notes

- Decision: 2026-12-26 Keep [16.3 runtime migration](tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#original-v6-story-requirements) in progress and G-3 open. The [17.32 accessibility review](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md#26-december-2026-replan) supplies no migration approval. This handoff starts no qualification window.

1. The FrontComposer maintainer and Architect decide how to address the [incomplete native mutation run](tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#fresh-native-mutation-outcome--2026-12-02). Stryker compatibility alone leaves the Happy-path report outstanding.
2. The Release Owner and Architect coordinate a separately authorized preflight, writer and automation acknowledgements, decision window and durable record ref in this repository under the [G-3 storage and timing rules](../../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16). Bind fresh 16.1 provider and AppHost evidence, same-attempt live checks and required CI and Quality to one exact runtime tuple.
3. The EventStore maintainer, FrontComposer maintainer and Release Owner each record a dated approval or rejection against the same capture digest on that ref. The Release Owner verifies reachability and compares the tuple with current main, dispatch and checkout before claiming approval. Missing, rejected, stale or mismatched evidence keeps G-3 open.
