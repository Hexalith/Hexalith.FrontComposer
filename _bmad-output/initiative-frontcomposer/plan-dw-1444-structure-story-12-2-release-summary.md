---
title: 'DW-1444 — Structure the Story 12.2 release owner summary'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '9c752e37ea0da97a30b67d8ac81c3e5f09fbe8e0'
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

**Problem:** The historical Story 12.2 certification embeds 205 original row IDs in one long paragraph. The totals, evidence and risk boundaries are difficult to find, and there is no structured entry point for the current follow-up tables.

**Approach:** Build a compact index that links each historical disposition to an exact, row-addressable lookup. Keep the 205-row scope, row-ID-only fingerprint, risk and release-note boundaries, validation record and current publication authority distinct. Do not copy the full row inventory or change any underlying archival or live decision.

**Success signal:** A reader can find every original row, reproduce the historical audit counts and fingerprint, and distinguish the original MCP release-gate result from the live publication and compatibility gates.

</frozen-after-approval>

## Implementation Notes

- One-shot fits because the change is a small documentation index over already-reviewed artifacts. The three historical dispositions are mapped exactly once. The two additional accepted-constraint tables are supporting views, not additional rows.

## Review Triage Log

- Patched the trigger-matrix description to name its actual target story or gate column. The separate constraint evidence table contains the observed regression guards and evidence gaps.

## Verification

- A repository-local assertion under `run-with-temp python3 -` compared each linked table's row IDs and counts to the sealed May 14 paragraph at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f` and cross-checked the 205 detailed reconciliation classifications. The three cohorts were disjoint and matched 28 resolved, 35 accepted, 142 split, and zero historical gates. The 35 trigger rows and eight historically team-only owner rows matched their respective sets.
- Recomputed SHA-256 from the detailed IDs in ledger order, joined by LF without a trailing newline. The result matched the original `d0df4a8ff4f113e059c582a69ad2f67fa947d65d62baaff13190ce7d0c780e83` fingerprint. Replacing a split row with a resolved ID in memory failed both cohort equality and union coverage, despite preserving the number of table rows.
- All ten links resolve against the local repository or the named Git revision. No product build or test applies to the index. The test counts in the index are historical only.
