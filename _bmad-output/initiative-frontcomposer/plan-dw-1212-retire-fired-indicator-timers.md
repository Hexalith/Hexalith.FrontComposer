---
title: 'Retire indicator timers safely from expiry callbacks (DW-1212)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '55f556f7de5d940b85dbde977d220104bccaa202'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'CONTRIBUTING.md', 'references/Hexalith.AI.Tools/hexalith-state-instructions.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1212 in the active deferred-work ledger.

The expiry callback calls synchronous Dispose on the timer currently executing it before notifying subscribers. A TimeProvider timer whose synchronous disposal waits for the callback to finish can deadlock the indicator, including subscribers that re-add the same row at expiry. Keep timer identity and removal atomic, notify subscribers immediately, and use nonblocking disposal for the fired timer while observing any teardown faults. Preserve removal, clear and service disposal semantics for other timers.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/NewItemIndicatorStateService.cs` — primary implementation entry.
- `NewItemIndicatorStateService.OnTimerFired` generation-checks and removes the current entry, then uses CompleteMutation to synchronously dispose the same timer before publishing. Other mutation paths dispose timers outside the state lock.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcNewItemIndicatorTests.cs` has deterministic TimeProvider doubles and generation/reentrancy coverage.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/NewItemIndicatorStateService.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcNewItemIndicatorTests.cs` — cover a timer reporting synchronous self-disposal and an on-expiry subscriber re-adding the same row; show the replacement survives and deferred disposal completes.
- WHEN an expiry callback is active, it shall not wait for its own timer to finish, and a reentrant same-row add shall retain its replacement.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

The old synchronous path and an inline async wrapper both reproduced self-disposal. The revised Release build had zero warnings and errors and all 143 scoped tests passed. Review confirmed off-stack cleanup, fault observation, and replacement identity.

## Verification

Build and run the complete FcNewItemIndicatorTests class in Release and exercise Core's existing timer and lifecycle regression tests if applicable. Prove the regression fails against the old synchronous callback disposal path.
