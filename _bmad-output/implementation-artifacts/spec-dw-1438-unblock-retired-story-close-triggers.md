---
title: 'DW-1438'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The old Story 12.2 split-set close triggers point at retired story definitions. Their historical row numbers no longer identify the same items in the current ledger.

**Approach:** Publish a named handoff with a complete historical-to-current ID map and an independent closure rule for current items. Preserve original evidence, row status, and historical routing.

</frozen-after-approval>

## Implementation Notes

The handoff derives its 142 historical IDs from the pre-retirement release owner summary. Reconciliation markers in the live ledger and the archives provide the current IDs. The live ledger remains the source of truth for status, and no underlying item is closed by this handoff.

Validated all 142 pairs against the individual original markers, the current ledger and archived bodies. The check verified the five historical route totals, the 38 open and 104 done snapshot, the uniqueness of both ID sets, and all repository-relative links. No product build is needed for this documentation change.

## Review Triage Log

- Fixed: Use the latest decision by date, not printed order. Explain how to triage entries with no dated decision and where readers can find the preserved marker.
- Fixed: Add one discoverable handoff link in the ledger preamble while preserving the original row bodies.
