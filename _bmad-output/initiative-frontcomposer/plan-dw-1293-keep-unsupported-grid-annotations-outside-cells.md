---
title: 'Keep unsupported grid annotations outside cells (DW-1293)'
type: bugfix
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: 'f946c8020721115ebfa5e4562ea5eb7004a7f1cd'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/project-docs/architecture.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A generated grid's unsupported stock field renderer still adds a focusable Dev Mode annotation to every row, although supported fields already expose their developer details through one marker per visible column outside the grid.

**Approach:** Render the same placeholder in the cell without a duplicate developer control. Make its unsupported-type details and Level 3 starter recommendation available through the existing keyboard-accessible marker outside the grid. Preserve explicitly invoked template annotations and independent per-instance active/faulted Level 3 slot controls covered by DW-1303 and DW-1421.

</frozen-after-approval>

## Implementation Notes

The generated stock cell fallback and the explicit template field use the same fallback method. Thread the opt-out through the stock unsupported column call only. Keep the existing annotation component, Fluent button, and hidden-column filter for grid-level details.

For an unsupported stock column, its outside-grid marker offers the Level 3 starter only if the existing role-aware slot resolver finds no override. A resolved override leaves the neutral column marker in place. If that override faults, its row-specific annotation still shows the field contract type and fallback diagnostic without suggesting a second registration.

## Verification

- `run-with-temp env DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*DevModeAnnotationInjectionTests' --filter-class '*FcFieldPlaceholderColumnEmissionTests'` built and passed 12 tests, with no failures or skips. This pins stock versus explicit fallback calls, the separate column marker, the retained placeholder and its metadata, and generated Debug syntax.
- `git diff --check` passed on the scoped source and tests. The modified test method retains its tracked name, so the public test declaration inventory is unchanged.

## Plan Change Log

## Review Triage Log

- Independent integration review checked the stock versus explicit fallback calls, the existing visible-column filter, and preservation of row-specific active and faulted override controls.
- Independent review found misleading starter advice when the stock renderer was unsupported but a slot was resolved. The emitted switch now checks the same role-aware resolver as cell rendering. The targeted Release command above still passed 12 tests after the fix and now checks both unsupported and neutral column marker paths.
