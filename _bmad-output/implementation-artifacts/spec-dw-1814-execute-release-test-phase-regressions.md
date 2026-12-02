---
title: 'DW-1814'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release test phase is guarded only by assertions about Python source text.

**Approach:** Call the real test phase in an isolated fixture, intercept SDK subprocesses, and run the real evidence collector against their TRX output.

</frozen-after-approval>

## Implementation Notes

Replace a source-text assertion with executable phase tests for stale TRX cleanup, all seven MTP invocations, environment sanitization, real TRX aggregation, and fail-closed exit handling.

Independent diff review found no actionable issue. All 62 release prepublish and evidence tests passed. A native .NET 11 smoke ran ten tests using the deployed argv and produced valid TRX evidence.
