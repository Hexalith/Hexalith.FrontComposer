---
title: 'DW-1196 Discard polling terminals from an expired reconnect epoch'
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

**Problem.** An in-flight status query begun in an older connection epoch can apply its terminal result after reconnect, while the very same pending entry remains active.

**Approach.** Bind provider-backed observations to the framework's existing local projection connection generation. Ignore observations whose query outlives that generation and keep the pending entry eligible for its next query.

## Boundaries & Constraints

**Always.** Keep first-terminal and captured-entry rules, lock ownership, wire contracts, and cancellation and deadline behavior. Scope epoch checks to acquisition of asynchronous external evidence. Local exhaustion must still converge, and normal current-epoch polling must work. Multiple circuits remain isolated. If the code cannot reliably guarantee the epoch boundary using an existing local seam, report the exact missing dependency instead of claiming stale protection.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionSnapshot.cs` and `IProjectionConnectionState.cs` expose the existing circuit generation.
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` captures the selected pending entry, awaits provider data, and delegates to the outcome resolver.
- `src/Hexalith.FrontComposer.Shell/Extensions/ServiceCollectionExtensions.cs` constructs the scoped coordinator and already registers the scoped connection state.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs` provides held-query patterns and tests current entry identity and terminal behavior.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` associate provider status with its captured generation and discard stale evidence before applying a terminal.
- [x] `src/Hexalith.FrontComposer.Shell/Extensions/ServiceCollectionExtensions.cs` wire the existing scoped generation, preserving public constructor compatibility.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs` delay a terminal until reconnection begins, prove it is discarded, then prove a current query can resolve that entry.

## Implementation Notes

Use private disposable build output under `run-with-temp`. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required. Scope edits to this item.

The scoped provider result carries the generation captured immediately before the query. Admission checks generation after local deadline handling. The isolated Release build and all 76 polling, registration, and service-graph cases passed.

The reviewed patch checks the provider epoch at the framework pending-state mutation boundary. Custom resolvers receive the final check before their public resolver entry point. The isolated Release build and all 173 polling coordinator, resolver, and pending state tests passed.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The resolver can wait after the caller reads the generation. The framework commit must admit the epoch while the pending entry remains locked. |
| Medium | Patch | Advancing the test clock inside a synchronous provider call only covers the existing early timeout branch. The late deadline regression needs post-await evidence. |
| Medium | Patch | The new tracked test declarations require an identifier inventory reseal scoped to this item. |

## Verification

Run the Release Shell tests in `PendingCommandPollingCoordinatorTests` and the service collection registration tests with `DiffEngine_Disabled=true`.
