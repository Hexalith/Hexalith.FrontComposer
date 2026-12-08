---
title: 'Reconcile row-specific Story 12.2 MCP evidence (DW-1436)'
type: chore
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

**Problem:** Story 12.2 reused the same generic evidence paragraph for 28 MCP ledger rows classified as `resolved`. The paragraph does not identify which claims were verified, which had only related coverage, and which remain unsupported.

**Approach:** Capture the exact historical cohort in a current evidence index. Give each row specific current sources and an explicit evidence boundary. Preserve historical classifications, accepted constraints, and successor ticket decisions.

</frozen-after-approval>

## Implementation Notes

The cohort uses the exact classification marker in the immutable Story 12.2 source, not a title search or present-day open status. Distinguish runtime, structural, and source evidence from partial coverage and known remaining gaps. Code changes and new release sign-off do not belong in this documentation repair. The index records 18 covered claims, eight partial claims, and two explicit open gaps against the original 28-row cohort.

## Review Triage Log

- Six quick-review findings patched. The index distinguishes catalog and emitted evidence, decision and test evidence, result metadata and telemetry, and pins the closed failure-category and release-note evidence. Exact row and link validation passed.

- Quick review, fixed. Distinguished the shared canonical lifecycle string set from reflected CLR field names and types, recorded Schema's intentionally different compatibility-package ownership, cited the shipped stale-category upgrade note, and tied visible schema mismatch to the DW-1351 decision rather than hidden/unknown tests. Distinguished admission result-field correlation from unproved telemetry and wire behavior, and cited the reflection guard for removal of `MapSchemaFailureStrict`.

## Verification

- Compared the 28 exact, unique ordered IDs against `Reconciliation: Row` and the `resolved` marker at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`. All 30 reference targets resolved, including both immutable Git tree paths, the DW-1351 decision commit, and the published upgrade-note section.
- Both MCP and SourceTools Release test project builds passed with zero warnings and errors. The cited MCP test classes passed 289 cases and the three cited SourceTools schema-delta classes passed 94 cases. No failures or skips in either focused run. No host or production release was invoked.
