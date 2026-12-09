---
title: 'Explain individual Story 12.2 split rows (DW-1450)'
type: chore
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: 'da427e98e90fb931f32ba9b311e743fa502f7dd4'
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

**Problem:** The historical Story 12.2 ledger repeats one split rationale for 142 distinct rows. The current handoff groups them by work set but still cannot explain each split.

**Approach:** Add a source-backed rationale for each original row in a companion to the current split handoff. Preserve the historical classification, owner, evidence and status records. Mark the explanations as a present-day reading of the historical findings, not new release or closure decisions.

**Success signal:** A maintainer can match every original split ID to a distinct explanation of the concern and why it was separable from certification or what it depended on.

</frozen-after-approval>

## Implementation Notes

The companion adds 142 distinct explanations keyed to the original IDs in source order. The handoff adds one link and leaves its existing work sets, routes and original-to-current ID inventory authoritative.

## Plan Change Log

## Review Triage Log

- Fixed independent review finding. DW-0085 now records that malformed UTF-16 was unreachable through historical path sources, making hardening conditional on those sources expanding to user input. A focused text check compared the corrected row with the pinned historical finding and confirmed the other 141 rationales were unchanged.

## Verification

- A repository-local assertion under `run-with-temp python3 -` verified that all 142 boilerplate rows at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f` match the handoff inventory and the companion in source order, with exactly one distinct nonempty rationale per ID. The reciprocal relative link and target heading resolved, the sealed source was present in Git, and the handoff matched its baseline with the link removed.
- Scoped `git diff --check` passed. A byte-level check confirmed CRLF UTF-8 without a BOM or trailing whitespace in all three Markdown files. No product build or runtime test applies to this planning-only change.

- Independent integration review spot-checked cross-category rationales against the historical source and confirmed that the companion distinguishes interpretation from the original certification and does not change disposition.
