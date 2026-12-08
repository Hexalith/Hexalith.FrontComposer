---
title: 'Explain historical accepted-with-risk reconciliation (DW-1452)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '56cb0885e3d23323f51fd2863a83285976faaf9e'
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

**Problem:** Story 12.3's historical reconciliation table reports only one acceptance bucket despite two distinct acceptance outcomes. Its printed count cannot be reconstructed by applying the implied mapping alone.

**Approach:** Add a read-side crosswalk that makes the mapping and discrepancy verifiable from the pinned ledger, without editing the historical record, changing live item status or granting approval.

</frozen-after-approval>

## Implementation Notes

The Story 12.3 snapshot's primary row markers and printed totals are independent evidence. The new reader note records both, never treats the 62 legacy markers as an additional bucket, and demonstrates that narrative mentions and secondary disposition notes do not count as primary markers.

## Verification

- Ran the replay embedded in the companion. It verified 666 unique row markers, 62 accepted-with-risk, 38 final accepted-constraint, 50 older Accepted constraint, and 376 split markers. The pinned summary still reports 147 accepted and 379 split.
- `git diff --check` passes and the companion's referenced historical Git object remains read-only.

## Review Triage Log

- No findings. The exact historical replay confirmed marker counts, the original printed counts, and the distinct primary and secondary markers.
