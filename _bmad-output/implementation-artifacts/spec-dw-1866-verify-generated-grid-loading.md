---
title: 'Verify generated grid loading settles before snapshot comparison'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Counter generated grid snapshot tests scrub Fluent loading markers, making a permanently busy grid indistinguishable from a settled one.

**Approach:** Wait for the generated grid to settle and assert the rendered loading markers are absent. Compare the settled markup without removing those markers.

</frozen-after-approval>

## Implementation Notes

- Both generated grid snapshots now wait for the rendered grid to lose the Fluent `loading="true"` attribute and the `loading` CSS class while asserting the expected loaded content.
- Snapshot comparison uses the markup captured in the successful loading-and-content assertion, so a later render cannot change what is verified. Normalization no longer removes loading markers. Both checked-in snapshots remain unchanged.
- Verification: serialized Debug Shell test build passed with no warnings or errors. The two direct xUnit snapshot tests and the full `CounterStoryVerificationTests` class (41 tests) passed. The full class passed again after capturing the settled render during the assertion.

## Review Triage Log

- Medium, patched. Captured the markup in the successful loading assertion callback so Verify cannot sample a newer render.
