---
title: 'Supply row-specific Story 11.6 accepted-risk evidence (DW-1425)'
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

**Problem:** Story 11.6 recorded a one-size-fits-all rationale across 62 accepted-with-risk entries. It does not show per-row likelihood, downstream effects, or the conditions that would warrant another review.

**Approach:** Add a read-side companion keyed to the exact historical cohort and current ledger IDs. Use the original row's evidence to explain the specific risk, downstream consequence, and observable revalidation condition. Preserve the source matrix and original decisions, and do not claim new test evidence.

</frozen-after-approval>

## Implementation Notes

The frozen matrix at `fd47b9cac8a823da4de144fc31d931911fe6250a` and original ledger primary markers select the same 62 rows. Current entries are looked up using their literal old reconciliation marker, including archive bodies for live stubs. The current ledger remains authoritative. Proposed revalidation conditions are review aids rather than new owner decisions.

## Verification

- Replayed both historical sources with `git show`, verifying the same 62 unique original rows in exact matrix order. Each current ID resolves uniquely via the original marker using the live ledger plus both archives at the starting revision. The snapshot contains 25 open and 37 done rows.
- Checked that every one of the 186 individual likelihood, downstream-effect and revalidation cells is nonempty and each column has 62 distinct entries. Checked both new files for trailing whitespace and ran `git diff --check`.

## Review Triage Log

- Three low findings patched. The supplement distinguishes loss of span error status, the reducer minimum-cap guard, and a fire-and-forget write outliving teardown. All 62 rows were rechecked.
