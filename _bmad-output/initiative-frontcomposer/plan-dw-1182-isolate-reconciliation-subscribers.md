---
title: 'DW-1182 Keep reconciliation subscribers off the hub callback'
type: bugfix
ticket: ''
created: '2026-12-15'
status: built
baseline_revision: '8ac2fb1cbe14c1c7a9abee220c15f3db149be073'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

A Shell reconciliation-state subscriber can hold a SignalR reconnect callback before the coordinator starts its initial read, or before it returns the completed result. The built-in coordinator must keep advancing state and completing the callback while subscriber notifications drain independently. A deterministic test holding a notification listener through reconnection proves the behavior.

## Boundaries & Constraints

**Always.** Preserve epoch guards, atomic current-state updates, immediate subscription replay, ordered accepted snapshots, fault isolation, silent teardown, and existing direct synchronous state methods. Preserve adopter-supplied state behavior. Limit deferred delivery to built-in coordinator notifications and reuse the publisher's existing one-drainer mechanism.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Held start subscriber | Real subscription service reconnects and a reconciliation listener holds Reconciling | Rejoin, data refresh, and the reconnect callback complete before the listener is released. |
| Ordered drain | A completion is published while the start listener is held | After release, the subscriber receives Reconciling followed by the terminal snapshot for the same epoch. |
| Provider lifecycle | A stale epoch or teardown races delivery | State guards and the silent-reset generation prevent invalid publications. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs` captures the authoritative connection epoch after publishing Connected, then invokes the internal built-in coordinator path. `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs` passes the epoch through start and completion with the deferred drain enabled only on that hub path.
- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationStateService.cs` owns logical transitions and delegates delivery. Keep its direct public calls and shared connection publisher path synchronous.
- `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs` already serializes reservations and captures execution context. Set the current snapshot before returning and schedule only the ready queue's single drainer when requested. Preserve synchronous replay and reset generation mechanics.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/FaultInjection/ReconnectReconcileSubscriptionIntegrationTests.cs` wires the real reconnect chain. Use signals and a released-in-finally gate to prove progress and notification order. Existing state/coordinator tests cover epoch and teardown.

## Tasks & Acceptance

- [x] Add the narrow ordered drain option needed by the built-in reconciliation path.
- [x] Use it consistently for start and completion while preserving existing state validation and direct methods.
- [x] Verify deterministic held-listener progress and delivery, plus existing reconnect and state tests. Avoid test sleeps and leave no blocked tasks.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve any concurrent edit outside this item. Build in an isolated copy of the exact baseline with only the files for this plan overlaid so concurrent Shell work cannot affect the checks. If the callback never receives the new snapshot, diagnose before changing existing tests; notification order and stale epoch protections are part of the contract.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The real hub callback supplies its connection epoch directly at Connected publication. Manual calls keep synchronous delivery and no longer depend on a state DI constructor. |
| Medium | Patch | A stale completion is rejected. The banner also drops a locally displayed Reconciling snapshot when its stamped connection epoch expires. The held-terminal regression observes the previous banner before advancing the epoch. |
| Medium | Patch | Direct coordinator calls still drain synchronously. An immediate direct Reset is covered. |
| Medium | Patch | The subscriber checks the silent-reset generation at invocation, including after buffered replay restores its captured context. Both direct reset timing and context-restoration reset controls passed. |
| Medium | Patch | The held Refreshed test leaves the drainer idle before completion, then verifies that the hub callback settles while that terminal listener remains held. |

Initial isolated Release compilation and 174 focused cases passed. After review, isolated Release compilation and 131 scoped cases passed, with zero warnings, errors or skipped tests.

## Design Notes

The banner currently captures the connection epoch when it receives the Reconciling callback. Deferred delivery can occur after a newer connection publication. Capture the authoritative connection epoch on the producer path, preserve it for the matching completion, and use it in the banner's existing stale-connection guard. Keep a synchronous fallback for custom or directly-used state that has no producer epoch. Avoid a dependency cycle among state, scheduler and coordinator. Cover a deferred callback across a connection-epoch change or demonstrate that the existing deterministic stale result test now exercises that path. Server-side renderer updates continue to use the existing `InvokeAsync` boundary.

## Verification

- Build `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` in Release. Run the existing reconciliation state and coordinator test classes, SnapshotPublisher tests, and `ReconnectReconcileSubscriptionIntegrationTests` with `DiffEngine_Disabled=true`.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
