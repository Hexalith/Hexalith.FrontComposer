---
title: 'DW-2011 Keep reconnection reconciliation epochs monotonic'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Concurrent reconciliation passes can publish their starts out of allocation order. A delayed older start replaces the newer epoch, so the newer pass cannot complete its reconciliation state.

**Approach:** Reject older starts atomically at the reconciliation state boundary. Keep current and newer epoch behavior unchanged, and verify that stale starts neither notify subscribers nor prevent the active epoch from completing.

</frozen-after-approval>

## Implementation Notes

- `ReconnectionReconciliationStateService.Start` now rejects epochs lower than the current epoch inside the existing atomic publisher transition. Equal-epoch deduplication and the completion/reset contracts are unchanged.
- `ReconnectionReconciliationCoordinatorTests.StaleStartDoesNotReplaceNewerReconciliation` places the older start after the newer one and again after completion, checking the current snapshot and subscriber delivery without depending on thread timing.
- The focused Shell test project built in Release with zero warnings and errors. The direct xUnit runner passed all 17 reconnection coordinator tests.
- A held test clock pauses the older start before publication while a newer epoch both publishes and completes. An additional regression checks duplicate suppression and restart at the retained epoch after reset.
- Documented older starts, repeated active starts, and reset semantics on the existing state interface with implementation inheritance. The post-review Release build passed with zero warnings and errors, and all 19 focused tests passed.

## Review Triage Log

- Patched: The clock-gated test now verifies atomic stale-start rejection under a real start/completion interleave.
- Patched: Same-epoch duplication and restart after Reset are covered without changing accepted behavior.
- Patched: The state interface documents the retained epoch and silent treatment of stale starts.
