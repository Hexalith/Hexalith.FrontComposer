---
title: 'Complete Story 12.2 MCP constraint trigger fields (DW-1441)'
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
context: ['AGENTS.md', 'docs/release-trusted-publishing.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 12.2 recorded 35 historically accepted MCP constraints but omitted the T5.5 instructions needed when a review trigger fires.

**Approach:** Add a read-side matrix for the exact historical cohort. For each row, identify the affected behavior, watcher, trigger, artifact to update, named story or validation gate, and release-note and package-promotion consequences. Preserve the frozen evidence, current ledger decisions, and existing publication and retirement authority.

</frozen-after-approval>

## Implementation Notes

The release-owner summary and detailed May 14, 2026 markers agree on the exact cohort. The current ledger and archive bodies map historical IDs to present IDs. Watchers are review roles inferred from artifact ownership, not new personal assignments. Gate and consequence fields direct the reviewer to existing evidence and policy without changing them.

## Verification

- A `run-with-temp python3` check reconciled all 35 matrix IDs in exact order against release-owner summary membership and detailed May 14 markers, read with `git show` at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`.
- The check mapped all 35 former IDs one-to-one to the baseline ledger (10 open and 25 done), verified eight nonempty columns per row and found 35 distinct triggers, target gates, release-note impacts, and package-promotion impacts.
- The check resolved 40 references, including the pinned historical line and Markdown heading fragments, and confirmed both new files have no trailing whitespace. `git diff --check` passed. No runtime source was changed.

## Plan Change Log

## Review Triage Log

- Patched three evidence precision findings. Linked DW-0593 to the actual SDK-boundary and mapper checks, linked DW-0599 failures to the renderer result fixture, and clarified that DW-0610 concerns the truncation marker's aggregate severity. Also pinned the historical summary link to its exact line because the summary is prose, not a heading.
