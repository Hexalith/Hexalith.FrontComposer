---
title: 'Reset reconciliation state quietly during circuit teardown (DW-1190)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '55f556f7de5d940b85dbde977d220104bccaa202'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'CONTRIBUTING.md', 'references/Hexalith.AI.Tools/hexalith-state-instructions.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1190 in the active deferred-work ledger.

The default coordinator resets reconciliation state during disposal and publishes Idle from its disposing thread. This can enter renderer-owned subscriber callbacks while the circuit is shutting down. Reset default circuit state without publishing to subscribers on disposal, while preserving ordinary Reset notifications and custom state compatibility.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs` — primary implementation entry.
- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationStateService.cs` owns the Idle transition and shared SnapshotPublisher; reuse its epoch-guarded transition and keep the normal public Reset semantics.
- `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs` owns current and subscriber synchronization. If needed, add an internal state-only update using the same lock, without introducing a public interface member.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinatorTests.cs` already verifies that canceling during Dispose leaves the default state Idle.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinatorTests.cs` — verify a live default-state subscriber receives Reconciling and no Idle notification during disposal, while Current becomes Idle and normal Reset still publishes.
- WHEN the coordinator is disposed during an active pass, the built-in state shall return to Idle silently and the active work shall be canceled.
- WHEN state is reset during ordinary use, subscribers shall continue to receive notifications; custom state overrides shall preserve existing contract behavior.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

The old implementation reproduced the Idle notification and the lost operation cancellation. The Release build had zero warnings and errors, and all 70 focused tests passed. Review confirmed normal Reset still publishes. The earlier race where disposal overtakes Start before the pass begins is outside this fix.

## Verification

Build the Shell test project in Release and run ReconnectionReconciliationCoordinatorTests plus SnapshotPublisherTests if the shared implementation changes. Capture a red baseline for the regression when practical.
