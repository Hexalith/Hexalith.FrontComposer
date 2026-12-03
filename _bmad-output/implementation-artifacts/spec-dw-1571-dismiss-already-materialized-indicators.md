---
title: 'DW-1571: Dismiss fresh-row indicators for already materialized rows'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A typed material result can reach the circuit after its target row is already part of the current grid results. An edge-triggered dismissal will not run on this ordering, so the grid shows and announces a fresh-row cue for a row that was already present.

**Approach:** Match active indicator keys against the current generated grid's materialized rows on render and dismiss an exact match without rendering or announcing it. Preserve producer eligibility for both material confirmation forms, nonvisible-row cues, the existing expiry and producer deduplication, and scope boundaries.

</frozen-after-approval>

## Implementation Notes

- Generated grids match the same ordinal stable entity keys used by edge-triggered dismissal before mounting the visual and spoken cue. For provider grids, only the current viewport offset and successful result for the active request count. Grouped status rows are not individual projection rows.
- Dismiss outside render, rechecking tenant, user, scope generation, projection ownership and current materialization. Producer terminal and idempotency behavior, indicator expiry, and existing change-triggered dismissal remain intact.
- Generated bUnit coverage exercises late material confirmation and material idempotent confirmation, pre-mounted cues, current server results, stale server results, and unrelated cached offsets. The absent-row positive control still renders and announces.
- Regenerated 12 approval files. Inspected every output hunk and verified it changed only fresh-row materialization handling. The emitter and edited tests are outside the sealed finite mutation source and control inputs.

## Review Triage Log

- Medium, fixed. A completion-less refresh may overwrite the page cache without delivering those rows to the mounted grid. Only rows actually returned by that grid's ItemsProvider can now prove server-side materialization, and a cache overwrite alone neither promotes unserved rows nor discards genuinely delivered rows.
- Medium, fixed. A Level 2 template or Level 4 replacement can omit the default grid. Only the directly selected default body uses automatic materialization suppression. Custom bodies retain normal cues rather than making an unsupported assumption from projection state.
- Medium, fixed. Canceled, stale or failed page returns are excluded before choosing between overlapping viewport pages. A higher canceled offset cannot hide an overlapping usable return.

## Verification

- Release solution build succeeded without warnings or errors.
- The final Shell assembly passed 29 generated fresh-row tests and the existing Counter indicator mutation regression. The final SourceTools assembly passed 35 emitter/approval tests, including all 12 changed snapshots.
- The FC-NIP static Playwright contract passed all four cases. The Git whitespace check passed.
