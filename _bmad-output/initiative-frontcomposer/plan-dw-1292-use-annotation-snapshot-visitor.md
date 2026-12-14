---
title: 'DW-1292 Use the annotation snapshot visitor for starter templates'
type: refactor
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

**Problem.** The registered development-only annotation snapshot visitor is a marker, while the actual snapshot walk is private to the Razor starter-template emitter.

**Approach.** Give the visitor a bounded snapshot traversal and use it to render the existing tree comments in the starter-template path. Preserve the existing public constructor and provide a default traversal for existing marker implementations.

## Boundaries & Constraints

**Always.** Preserve development-only DI registration, emitted output including order and exact duplicate, depth and fan-out markers, and all current gates. Keep formatted Razor output in the emitter and traversal in the visitor. Existing implementations of the empty interface and direct RazorEmitter construction shall continue to work.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Services/DevMode/RazorEmitter.cs` contains the production `AppendTree` and `AppendNode` traversal. Use this existing depth-first algorithm and preserve first-visit identity by annotation key with existing fallback.
- `src/Hexalith.FrontComposer.Shell/Services/DevMode/IDevModeAnnotationSnapshotVisitor.cs` and `DevModeAnnotationSnapshotVisitor.cs` are the shipped marker and implementation. A default interface method can preserve source and binary compatibility for old marker implementations.
- `src/Hexalith.FrontComposer.Shell/Extensions/AddFrontComposerDevModeExtensions.cs` registers the visitor only for DEBUG development. Wire the emitter through this existing DI path without changing availability elsewhere.
- `tests/Hexalith.FrontComposer.Shell.Tests/Services/DevMode/RazorEmitterTests.cs` verifies starter output and traversal constraints.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/Services/DevMode/` Use the registered visitor to visit the snapshot when starter-template source is emitted. Keep public construction source- and binary-compatible.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Services/DevMode/RazorEmitterTests.cs` prove visitor use and preservation of old behavior for valid, repeated and truncated nodes.

## Implementation Notes

Use private disposable build output under `run-with-temp`. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required. Scope edits to this item.

The final Release emitter lane passed 13 tests and the Debug emitter and service registration lane passed 21 tests. A consumer compiled against the old empty interface and constructor produced the expected starter snapshot when run with the new Shell assembly.

The reviewed implementation preserves the original empty marker and resolves the traversal companion separately. It caps direct traversal at the existing depth limit and documents synchronous callbacks. The final focused Release and Debug lanes passed 14 and 23 cases. The Debug tests include legacy marker registration that depends on the emitter.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | Eagerly activating an existing marker registration introduces a cycle when that legacy marker depends on IRazorEmitter. |
| Medium | Patch | Adding a default member to the marker breaks recompilation for existing ref struct implementations. |
| Medium | Patch | Starter source closes its comment when Visit returns, so traversal callbacks need a synchronous contract. |
| Medium | Patch | Public document traversal must bound depth for direct callers as well as validated options. |
| Medium | Patch | The new public test declaration requires the scoped identifier reseal. |

## Verification

Run the Release Shell tests for `RazorEmitterTests` and the Debug development DI registration tests with `DiffEngine_Disabled=true`. If Debug is blocked, document the command and exact dependency or environment failure.
