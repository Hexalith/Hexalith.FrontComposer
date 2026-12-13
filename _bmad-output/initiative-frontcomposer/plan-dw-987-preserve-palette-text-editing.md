---
title: 'Preserve command palette text editing keys (DW-987)'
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

Resolve DW-987 in the active deferred-work ledger.

The command palette prevents browser caret movement for Up and Down even when a long search has no suggestions, and it intercepts modified arrows intended for selection or platform editing. Keep plain arrow navigation when suggestions are available and preserve native editing when the list is empty or the arrow is modified. Preserve Enter activation and Escape dismissal. The WAI-ARIA combobox pattern calls for browser-native single-line text editing.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` — primary implementation entry.
- `registerPaletteKeyFilter` in the JS module is the browser preventDefault boundary. Reuse the search host's existing data-fc-palette-expanded state, including the native shadow input and host compatibility paths.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs` dispatches selection actions. Keep its treatment of modified keys aligned with the JS decision.
- `tests/e2e/specs/palette-native-accessibility.spec.ts` covers normal navigation, the native input and empty results. Use the existing JS test harness if one is applicable and the existing component tests for dispatch.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` — implement the scoped behavior and verify adjacent callers.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs` — prevent modified editing arrows from dispatching navigation.
- [x] `tests/e2e/specs/palette-native-accessibility.spec.ts` or existing relevant test fixture — prove selection with plain arrows, unaffected modified arrows, and caret navigation after a long empty query.
- WHEN search results are open, unmodified arrow keys shall still move the active suggestion.
- WHEN there are no results or an editing modifier is held, arrow events shall preserve native editing behavior.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

The old browser path suppressed Shift+Down selection. The Release build had zero warnings and errors, all 24 focused Shell tests passed, and all 12 Playwright cases passed across Chromium, Firefox, and WebKit. TypeScript typecheck passed.

## Verification

Run scoped JS or browser regression coverage and Shell palette tests. Use the repository's Node 24 installation for browser tooling. The initial Debug AppHost baseline failed its existing Tenants dependency guard. If the integrated browser scenario is blocked, exercise the JS path with a real browser and repository module in an isolated harness with the same DOM contract.
