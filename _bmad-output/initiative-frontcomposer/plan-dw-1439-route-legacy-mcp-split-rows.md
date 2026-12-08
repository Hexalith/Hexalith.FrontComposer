---
title: 'DW-1439 — Route legacy MCP split rows'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'b3b113eb8e1ff7d606a54deb44b9930efe66af8d'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Historical Story 12.2 sent twelve MCP rows to the retired EventStore and release-governance Story 11.7. The existing handoff maps their IDs but gives no concrete route for the outstanding compatibility decision.

**Approach:** Add the exact cohort and current dispositions to the handoff. Route any remaining compatibility decision to its existing owning MCP gate. Preserve the archived evidence, the historic handoff inventory, the independent item statuses, and the approval limits on compatibility changes.

**Success signal:** A maintainer can locate all twelve rows, distinguish closed work from the one residual deprecation decision, and find the existing gate and the evidence it requires without following the obsolete Story 11.7 route.

</frozen-after-approval>

## Implementation Notes

- One-shot fits because one existing artifact needs a small, isolated routing correction. No runtime source, public contract, or underlying item status changes.
- The December 3 handoff snapshot remains untouched. `DW-1318` closed later, while `DW-801` still needs its own disposition. The remaining boolean is an ignored retained-host compatibility field, so the existing coupled G4 retirement review is the named route. It is not approval for deletion.

## Review Triage Log

- Quick review found no issues. Independently checked the twelve current mappings, G4 ownership and the difference between the remaining obsolete constructor argument and reliance on it.

## Verification

- A repository-local Python assertion under `run-with-temp python3 -` extracted the exact twelve IDs from the W4 finding in the sealed Story 12.2 ledger (`bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`) and confirmed that every row was routed to Story 11.7. All 12 current mappings and dispositions matched the lookup, live ledger and archive markers (11 done, 1 open). The live precedence fixture still supplies the obsolete property's constructor argument but has no `CS0618` suppression.
- Resolved the inserted links and checked the G4 heading. Compared the handoff against the baseline with the new section removed, confirming the prior instructions, work sets and inventory were unchanged. Scoped `git diff --check` passed. No product build or test applies to this planning-only change.
