---
title: 'DW-1859'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The package release guard can accept intentional-major-break suppressions without a major-version transition.

**Approach:** Check the planned release line and the validated published baseline together before tolerating the approved breaking API diagnostic.

</frozen-after-approval>

## Implementation Notes

Require intentional-major-break assertions to target the candidate's next major-opening line relative to the validated published baseline. Retain expiry, baseline, and ledger/XML parity requirements.

Independent diff review found no actionable issue. All 75 release and packaging tests, the Release build, and the documentation validation passed. Ten new negative cases fail on the pre-fix code.
