---
title: 'DW-2023 Verify optimistic state application and rollback'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Optimistic reconciliation tests count rollback calls but their no-op apply callback cannot detect a missing optimistic update.

**Approach:** Use observable caller-owned state in the existing rejection and command-failure theory. Verify the optimistic value before dispatch and the original value after exactly one rollback, before the appropriate failure feedback. Do not change runtime code.

</frozen-after-approval>

## Implementation Notes

- The existing two-row theory now records the displayed count at Saving, dispatch, rollback, and terminal feedback. Assertions run after the operation so a failed assertion cannot be caught as a command fault.
- In a disposable exact-source xUnit harness, both rows passed with the unchanged reconciler and both failed when either optimistic application or rollback was independently removed. No working-tree production source was altered.
- The shared Release Shell build compiled the changed test with 0 warnings and 0 errors. The direct xUnit run of the full FcOptimisticReconcilerTests class passed all 38 tests.

## Review Triage Log

- No actionable findings. Both theory rows observe the actual value at dispatch and after rollback before rejection or failure feedback.
