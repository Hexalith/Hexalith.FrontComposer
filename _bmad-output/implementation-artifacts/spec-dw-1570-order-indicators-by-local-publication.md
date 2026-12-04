---
title: 'DW-1570: Order fresh-row indicators by local publication'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Fresh-row snapshots sort by a timestamp that can come from either EventStore or the browser host. Clock skew or tied source times can make the snapshot disagree with the order in which the circuit accepted the indicators.

**Approach:** Order active entries within each view by local acceptance into the state service. Keep the original CreatedAt provenance, first-wins occupancy, and existing expiry and scope behavior.

</frozen-after-approval>

## Implementation Notes

- The state service records a private publication sequence inside its lock after timer creation. The timer generation remains independent so a reentrant add is ordered by its actual insertion. Snapshot filters by view and orders by publication sequence without changing the returned entries.
- Regression cases cover clock skew, tied timestamps, expiry, a reopened row, and insertion during timer reentrancy.
- With run-with-temp, the Debug Shell test project built using `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Debug -m:1 --artifacts-path "$TMPDIR/dw-1570"` with zero warnings and errors. The isolated test assembly passed `FcNewItemIndicatorTests` (23 tests) and `PendingCommandOutcomeResolverTests` (65 tests).

- After review, a fresh Debug Shell.Tests build passed with zero warnings and errors. The rebuilt assembly passed all 24 indicator-state tests and all 66 resolver tests.

## Review Triage Log

- Medium, fixed. The interface previously described lock entry as the winner, but custom timers can reenter before installation. It now documents successful installation as the boundary and the built-in snapshot's acceptance order.
- Medium, fixed. Added a same-row reentrancy case proving the nested publication is the sole winner, the outer timer is disposed, and its stale callback cannot notify or evict the winner.
- Low, fixed. The state-unit test uses a one-second timestamp difference within supported eligibility. A resolver-to-state test proves the local fallback and a skewed server observation are both eligible and keep their original timestamps in acceptance order.
