---
title: 'Name the historical Story 12.2 MCP decision records (DW-1442)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '200c4280a058841c571d9667018cda71db7cad05'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Eight historical Story 12.2 accepted constraints point to a team-level owner, contrary to AC18 and D13. The records do not distinguish the original decision from later implementation or continuing compatibility constraints.

**Approach:** Add a read-side index that maps the eight historical IDs to their current ledger IDs, an individually applicable named story decision or successor artifact, and current evidence. When the original generic owner is looked up, the reviewer shall find one named decision artifact per row without changing the historical release record or reclassifying the current row.

</frozen-after-approval>

## Implementation Notes

This documentation-only index is separate from the 28 resolved rows and the Story 11.6 accepted-risk cohort.

## Verification

- Replay the original Story 12.2 ledger at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f` and verify exactly eight rows have the generic owner. Compare their order, current IDs, and current states with the rendered index. Resolve each named artifact and relative link, including the archived body for DW-822.
- Run `git diff --check` and verify the source and archived evidence remain unmodified by this work.

## Review Triage Log

- The quick review confirmed named artifacts and current statuses for all eight rows and found no changes needed.
