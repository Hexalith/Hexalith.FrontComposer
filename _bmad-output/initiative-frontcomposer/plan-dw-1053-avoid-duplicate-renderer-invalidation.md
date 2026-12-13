---
title: 'Avoid duplicate command renderer invalidation (DW-1053)'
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
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'CONTRIBUTING.md', 'references/Hexalith.AI.Tools/hexalith-ux-instructions.md', '_bmad-output/project-docs/architecture.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1053 in the active deferred-work ledger.

Generated renderer OnFormEditContextReady requests StateHasChanged even though every generated wire-up is a synchronous EventCallback with the renderer as its receiver. Give the callback framework sole responsibility for scheduling that render and keep the EditContext binding active for validation and abandonment handling in all render modes.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs` — primary implementation entry.
- `CommandRendererEmitter.OnFormEditContextReady` emits the context assignment and redundant InvokeAsync(StateHasChanged); adjacent external-submit registration is not an EventCallback and has separate render behavior.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandRendererEmitterTests.cs` already verifies callback and guard integration in the emitted source.
- `tests/Hexalith.FrontComposer.Shell.Tests/Generated` has actual generated full-page and destructive renderer coverage.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandRendererEmitterTests.cs` — refine the existing wiring regression to require one framework invalidation path while preserving the captured context.
- WHEN the generated form provides an EditContext, the renderer shall capture it and use the owning EventCallback to render the guard.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

Release builds had zero warnings and errors. The revised emitter assertion failed against the earlier source and passed with the fix. All 35 renderer emitter tests and 169 generated Shell renderer tests passed.

## Verification

Build and run CommandRendererEmitterTests and corresponding generated Shell renderer tests in Release. Refresh exact owned golden records affected by the emitted code and run the complete generator tests that exercise those records.
