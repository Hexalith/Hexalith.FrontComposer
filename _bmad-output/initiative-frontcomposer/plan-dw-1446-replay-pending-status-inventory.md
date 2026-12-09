---
title: 'Replay the historical pending-status inventory from Git (DW-1446)'
type: bugfix
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: '2c954aedb6d4c0fbc851871313ba35ef06dda38d'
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

**Problem:** Story 12.3 reported the same four-row fingerprint before and after its disposition changes, but a digest of a fixed ID list does not show that the ledger actually contained those rows in that order.

**Approach:** Add a read-only replay that extracts the source-ordered row markers directly from pinned ledger snapshots before and after the disposition change. Reject missing, duplicate, malformed and reordered rows. Document the hash framing and what the fingerprint does not cover. Leave historical records and current release gates unchanged.

</frozen-after-approval>

## Implementation Notes

The legacy source has top-level finding bullets with inline reconciliation row markers. The replay scans the detailed sections, ignores the marker examples, and hashes only IDs found in those bullets. It separately checks the expected row order. The three selected snapshots capture creation, the parent of the first disposition change, and the story marked done.

## Verification

- Executed the exact shell block embedded in the companion. All three Git snapshots matched the published SHA-256 and had 666 unique numbered rows. All four in-memory negative controls were rejected, covering missing, duplicate, malformed and reordered rows.
- Checked the local companion link, the linked historical Git paths and anchor, the pre-mutation parent, and whitespace. No product build or runtime tests apply to the historical replay.

## Review Triage Log

- Independent integration review verified the digest input comes from scanned Git objects and that the expected list is used only for matching and validation.
