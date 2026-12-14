---
title: 'DW-962 Report expired reconnect suppression counts'
type: bugfix
created: '2026-12-14'
status: built
baseline_revision: 'e4032a45fefe381cd90bd9dc38ac2c5443d1b27a'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - CONTRIBUTING.md
  - _bmad-output/project-docs/architecture.md
  - references/Hexalith.AI.Tools/hexalith-llm-instructions.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem.** A reconnect bucket with suppressed transitions is reported only when a later state transition, eviction, or teardown arrives. While the circuit remains active, the last window's suppression count can stay invisible indefinitely.

**Approach.** Report an expired reconnect bucket once at its window boundary using the circuit time provider. Preserve existing per-window suppression, logs and teardown accounting.

## Boundaries & Constraints

**Always.** Retain bounded bucket count, circuit scope, fail-safe disposal, and existing structured fields. No polling loop or persistent timer per bucket. Schedule only when suppressed counts exist. A window expiry, transition, eviction, or teardown shall each be able to drain counts without duplicating them under overlap. Infrastructure stays unchanged.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStateService.cs` owns the dictionary, locking, suppression counts and flush. Reuse its time provider, existing bounded fields and structured logging.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs` already uses FakeTimeProvider and captures transition logs. Extend its existing assertions for expiry and race-safe accounting.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStateService.cs` schedule reporting for idle windows and retire scheduled work safely on disposal.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs` verify idle expiry before connection recovery, rollover without double-counting, and disposal with pending suppression.

## Implementation Notes

Use private disposable build output under `run-with-temp`. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required. Scope edits to this item.

The isolated Release Shell test build passed with zero warnings and errors. The eight telemetry tests passed, including idle expiry, staggered buckets, rollover and disposal with a queued callback.

The reviewed Release build passed with zero warnings and errors. The final telemetry class passed ten tests, and the logging inventory and ID uniqueness check passed for event 5624. Monotonic elapsed time controls expiry. Failed arm or disposal operations retain pending counts so a later report can drain them.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | A timer disposal exception can interrupt the flush and prevent publishing a connection update. |
| Medium | Patch | A failed arm can leave pending counts unscheduled. A failed re-arm must leave already drained counts eligible for reporting. |
| Medium | Patch | Deferred reports describe an expired window. Their message must distinguish them from actual connection transitions. |
| Medium | Patch | Window aging must use elapsed time so a wall-clock adjustment cannot postpone the report. |
| Medium | Patch | Changed test declarations require a scoped identifier inventory reseal. |

## Verification

Run the Release Shell tests in `ProjectionConnectionTelemetryTests` with `DiffEngine_Disabled=true`.
