---
title: 'DW-1719'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Dependency catalog validation reports only the first semantic failure, requiring repeated policy checks to find independent failures.

**Approach:** Continue across independently evaluable selectors and validate owner checks before their dependent edges, while retaining the existing provenance gates.

</frozen-after-approval>

## Implementation Notes

Aggregate bounded, single-line semantic diagnostics after provenance validation succeeds. Continue checking independent selectors after malformed input, and fail without projections or partial success evidence.

Independent diff review led to CI-compatible annotations, bounded diagnostics, normalized XML parser errors, and a passing selector alongside failing ones. Forty focused tests passed. The full graph suite had 211 passes, two skips, and one catalog-fixture error reproduced on the starting revision. Live validation still stops on the existing Platform owner-pin mismatch.
