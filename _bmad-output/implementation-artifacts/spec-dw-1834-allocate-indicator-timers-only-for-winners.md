---
title: 'Allocate row indicator timers only for accepted entries'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A duplicate notification for an occupied row creates and immediately disposes an unnecessary TTL timer even though the row already has an indicator.

**Approach:** Check occupancy under the same gate after respecting the scope boundary and before allocating a timer. Preserve first-wins behavior, timer generation safety, scope transitions, disposal, and observer delivery.

</frozen-after-approval>

## Implementation Notes

- `Add` applies the current scope under the state gate, then checks whether the row is still occupied before creating the timer and its generation. Suppressed duplicates leave the incumbent and its lifetime alone and still emit the existing diagnostic without notifying the view.
- A failed timer allocation still completes the prior scope's timer cleanup and view notifications. A custom clock that reenters during creation cannot replace an incumbent, publish into a different scope, or revive a disposed service. Timers that are not installed are disposed with the other cleanup.
- The recording-clock regressions cover duplicate and concurrent adds, scope reopening despite a previous timer's disposal failure, stale callbacks, expiration and re-add, timer creation failure, and reentrant creation. The Debug Shell test-project build completed successfully and all 64 tests in the indicator state, lane integration, and fresh-row component classes passed.

## Review Triage Log

- Low, rejected. A provider reentering Add for the same key before its outer CreateTimer returns overlaps two admissions. The insertion remains the first-wins point, as at baseline. Standard scheduled timers do not reenter during construction.
- Low, rejected. A provider synchronously orchestrating A-to-B-to-A inside construction could coincide with a stale outer admission at baseline too. The new implementation adds disposal and changed-scope checks and does not rely on a new scope-epoch contract.
- Low, rejected. Notification under an outer reentrant monitor was already possible for a provider synchronously calling service code during timer creation. Ordinary timer dispatch and notifications remain outside the monitor.
- False for the timer contract. The callback has a positive delay; a provider invoking it synchronously before that delay would already lose expiry at baseline.
