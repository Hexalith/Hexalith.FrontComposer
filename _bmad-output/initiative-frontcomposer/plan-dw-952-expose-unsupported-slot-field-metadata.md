---
title: 'DW-952 Expose unsupported field metadata to projection slots'
type: bugfix
ticket: ''
created: '2026-12-15'
status: built
baseline_revision: '8ac2fb1cbe14c1c7a9abee220c15f3db149be073'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md, references/Hexalith.AI.Tools/hexalith-ux-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

A reusable projection field slot can receive fields handled by the stock renderer and fields that would normally show its unsupported placeholder. The CLR type and the render hints alone do not tell the slot what the generator classified as unsupported. Expose that classification and its existing generated type name through the field descriptor passed to the slot. Success is a generated slot receiving the unsupported name for a field that uses the stock placeholder and no unsupported marker for an ordinary field.

## Boundaries & Constraints

**Always.** Reuse the generator's existing unsupported type classification. Keep the existing field descriptor constructor and deconstruction, stock rendering, HFC1002, and custom slot resolution behavior. Keep the fallback callback intact. The optional new metadata must remain absent for older/hand-authored descriptors and supported generated fields.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Custom slot on unsupported field | Projection field with no stock formatter | Slot sees the generated unsupported type name and can still render the default placeholder. |
| Supported field or legacy descriptor | Ordinary field, or descriptor created with the existing constructor | Slot sees no unsupported marker. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Contracts/Rendering/FieldDescriptor.cs` is the metadata held by `FieldSlotContext.Field`. Add optional non-positional metadata so existing API users retain their signatures.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` creates `__field` in `EmitSlotFieldRenderer`; it already classifies unsupported columns and emits their `UnsupportedTypeFullyQualifiedName` in placeholder/annotation paths. Reuse this information for the shared generated slot renderer.
- `src/Hexalith.FrontComposer.Contracts.UI/Rendering/FieldSlotContext.cs` can document the field metadata without changing its signatures. The DW-951 plan and focused emitter/runtime tests identify the current slot-context path.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/` and `tests/Hexalith.FrontComposer.Shell.Tests/Generated/` contain generated renderer verification and runtime slot probes. Extend a fixture to assert both supported and unsupported field descriptors.

## Tasks & Acceptance

- [x] Add the backward-compatible field metadata and populate it for generated unsupported slot fields.
- [x] Exercise the generated path and the supported/legacy default. Verify the default renderer and existing unsupported diagnostic still apply.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve any concurrent edit outside this item. Read the relevant sections of `_bmad-output/project-docs/architecture.md` if touching rendering layout. An implementation should use existing layouts.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The controlled `BadgeProjection.Metadata` fixture suppression is listed at the exact member in the existing narrow HFC1002 disposition and source inventory. The focused governance tests passed. |
| Low | Patch | The SourceTools regression now observes HFC1002 and both generated slot metadata and the stock callback for the same property. Runtime tests cover stock and template slots and the default placeholder. |
| Low | Patch | New blocks use Allman braces. The async Shell theory uses the `Async` suffix and documents its coverage. |

## Verification

- Build in Release and run the relevant existing SourceTools emitter and Shell generated slot tests with `DiffEngine_Disabled=true`. Run existing positional API checks for `FieldDescriptor` if available.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
