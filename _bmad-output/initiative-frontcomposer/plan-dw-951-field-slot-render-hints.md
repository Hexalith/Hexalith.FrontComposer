---
title: 'DW-951 Generated field-slot rendering hints'
type: feature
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
  - references/Hexalith.AI.Tools/hexalith-ux-instructions.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem.** Generated projection slots receive a null `FieldDescriptor.Hints`, even when the stock renderer has badge, date, currency, or grid metadata.

**Approach.** Populate the shipped `RenderHints` from the generated field metadata wherever a slot is invoked. Use the same input and decisions as the stock renderer.

## Boundaries & Constraints

**Always.** Preserve stock rendering, slot precedence, component shape, schema fingerprints, and existing public contract signatures. A null value or unrecognized enum member has no selected badge. Report the selected slot of the current enum value, not one slot for the entire field. Carry only metadata the framework can establish. The resolved currency is culture-sensitive where the stock formatter is. Keep `Field.Format` and field description available.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Error handling |
| --- | --- | --- | --- | --- |
| DW-951 | Mapped enum | Current enum field has a badge annotation | The slot sees the selected badge | Unmapped or null values have no selected badge |
| DW-951 | Format | A field uses a date format or stock currency rendering | The slot sees the applicable format or currency hint | Inapplicable hints stay unset |
| DW-951 | Generated entry point | A selected slot is rendered by the stock or template field renderer | The slot observes the same hints for the same input | Stock fallback keeps its existing behavior |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` generates `RenderSlotField`, template field calls, stock rendering, and badge helpers. Identify every slot call by symbol text.
- `src/Hexalith.FrontComposer.SourceTools/Transforms/ColumnModel.cs` already contains format, supported filter, and enum badge metadata.
- `src/Hexalith.FrontComposer.Contracts/Rendering/RenderHints.cs` defines the destination contract. Derive sorting and filtering from the rendered affordance. A field without an icon source has an unset icon.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters` and the Shell generated projection tests cover output and runtime context. Reuse an existing fixture and test method if it directly covers the change.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` Wire available hints through all generated field-slot entry points.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters` and related generated rendering fixtures. Verify the three matrix cases and regenerate only Verify expectations affected by this change.
- [x] `_bmad-output/initiative-frontcomposer/deferred-work.md` Record closure for DW-951 after verification, without altering unrelated rows.

## Implementation Notes

Use `run-with-temp` for disposable verification. The parent owns Git commits and the final pass. If a necessary case cannot be implemented within the shipped contract, report the exact constraint.

Release SourceTools and Shell builds passed with zero warnings and errors. The final focused verification passed 91 SourceTools and 89 Shell cases. The stock and template paths use the same relative-time fallback classification. The Shell provides the Fluent icon name through the same status icon table used for rendering.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The stock relative-time formatter uses the short date pattern outside its configured window. The slot now needs the same effective metadata. |
| Medium | Patch | The generated badge uses the canonical Shell icon table. The mapped slot can expose that identifier through the same resolution path. |
| Medium | Patch | StatusOverview only reads a filter for its grouping property. The predicate must reflect that view's behavior. |
| Low | Patch | The added theory must use the repository test naming convention. The edited specimen needs one top-level type per file. |
| False | Close after verification | The plan deliberately schedules the ledger row for the commit after the behavior checks. |

## Verification

Build `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj` in Release, run the focused changed tests and affected Verify approvals with `DiffEngine_Disabled=true`, and run the matching Shell generated tests if changed.
