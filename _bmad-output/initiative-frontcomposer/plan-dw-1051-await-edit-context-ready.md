---
title: 'Observe generated form EditContext callback completion (DW-1051)'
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
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'CONTRIBUTING.md', 'references/Hexalith.AI.Tools/hexalith-ux-instructions.md', '_bmad-output/project-docs/architecture.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1051 in the active deferred-work ledger.

Generated forms launch the EditContext-ready callback during initialization and discard its Task. When an adopter callback faults after an asynchronous continuation, Blazor never receives that exception. Return the callback Task through the component lifecycle after all synchronous initialization. Keep EditContext creation, subscribers and first-render behavior consistent, including forms that supply no delegate.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs` — primary implementation entry.
- `CommandFormEmitter` emits synchronous OnInitialized and the authorization-specific OnParametersSetAsync. ASP.NET Core ComponentBase calls OnInitialized before OnInitializedAsync and observes the returned Task.
- `tests/Hexalith.FrontComposer.Shell.Tests/Generated/AsyncCommandFormValidationTests.cs` already renders TwoFieldCompactCommandForm and sets OnEditContextReady. The generator test project contains source snapshots and generated-code assertions.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Generated/AsyncCommandFormValidationTests.cs` — add a deterministic generated-form regression proving that the callback receives its initialized context once and a failure after suspension is reported by the renderer.
- WHEN a generated form receives an asynchronous EditContext-ready callback, the Blazor renderer shall observe completion and exceptions.
- WHEN the delegate is absent or completes synchronously, existing form initialization and validation shall continue.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

Two regression failures were reproduced before the fixes. Release builds had zero warnings and errors. The 534 generated Shell, 122 focused SourceTools, and 48 mutation-governance tests passed. Review covered initialized context, async error propagation, and disposal while the callback is pending.

## Verification

Build the Shell test project in Release and run AsyncCommandFormValidationTests plus relevant generated form and generator tests. Verify existing source snapshot expectations and mutation governance where affected.
