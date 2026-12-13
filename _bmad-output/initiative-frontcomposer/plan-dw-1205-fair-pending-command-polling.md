---
title: 'Poll pending command backlogs fairly within budget (DW-1205)'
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

Resolve DW-1205 in the active deferred-work ledger.

When the queue exceeds the per-tick budget, each tick restarts at the oldest pending entries. A provider returning no terminal observation for those entries can starve newer commands until the older ones expire. Give each eligible entry an opportunity on a subsequent tick while keeping the work cap and the existing oldest-first initial pass.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` — primary implementation entry.
- `PendingCommandPollingCoordinator.PollOnceAsync` reserves lifecycle convergence capacity before snapshot selection and runs selected queries concurrently. Preserve entry identity checks, timeout behavior, the single-slot convergence alternation, and in-flight deduplication.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs` covers the initial oldest-first cap, live resolution, deadlines and parallel queries.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs` — add a deterministic cap-one regression with an older unresolved entry and a newer terminal result, proving service on a subsequent tick and continued eligibility of the older command.
- WHEN earlier entries repeatedly return no terminal status, polling shall reach later eligible entries without exceeding the tick budget.
- WHEN an entry is replaced or resolved during a tick, polling shall still reconcile only the captured current entry.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

Release builds passed with zero warnings and errors. The 39 coordinator tests and 77 adjacent caller tests passed. Quick review found starvation under continuous arrivals and cancellation before polling. The revised queue and deterministic regressions cover both cases. The analyzer seal recorded exactly three new test methods.

## Verification

Build the Shell test project in Release and run the entire PendingCommandPollingCoordinatorTests class with DiffEngine_Disabled=true. Capture a red baseline for the new regression when practical.
