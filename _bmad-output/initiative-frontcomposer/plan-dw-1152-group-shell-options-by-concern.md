---
title: 'DW-1152 Group Shell options by concern'
type: refactor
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

Organize Shell lifecycle, form, and theme/locale settings into concern-specific option classes. Internal callers should be able to consume each concern as a group. Existing applications must continue to configure the same public `FcShellOptions` properties by object initializer, options delegate, or the flat configuration keys. A host bound and validated through the normal options pipeline proves compatibility.

## Boundaries & Constraints

**Always.** Preserve existing option properties, public setters and annotations, current defaults, flat configuration keys, options monitor behavior, and validator errors. Keep one storage location per grouped value. Keep cross-concern validation available through the existing root options type.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Default host | No configuration overrides | The grouped readers see the same defaults as former flat readers. |
| Existing adopter | Flat config keys and direct property setters | Updates are visible in the corresponding group without another bind or copy. |
| Invalid value | Out-of-range timing or invalid cross-field values | Existing option validators reject the same value and identify the same flat keys. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs` owns flat properties and their data annotations. Back the existing lifecycle, form and theme/locale properties with `FcLifecycleOptions`, `FcFormOptions`, and `FcThemingOptions` under the same options directory. The group accessors may stay internal to preserve existing binding, reflection, and serialization behavior.
- `src/Hexalith.FrontComposer.Shell/Options/FcShellOptionsThresholdValidator.cs` owns timing, culture, and cross-concern rules. Keep its failure reporting rooted in the existing names.
- `src/Hexalith.FrontComposer.Shell/Components/` and `src/Hexalith.FrontComposer.Shell/Services/` contain Shell consumers. Adopt the groups at coherent lifecycle, form, and theme/locale call sites. Preserve public consumers including emitted renderer source and existing settings monitor implementations.
- `tests/Hexalith.FrontComposer.Shell.Tests/Options/FcShellOptionsValidationTests.cs` covers values and the Shell configuration pipeline. Verify compatibility there.

## Tasks & Acceptance

- [x] Extract the three concern objects with their defaults and forward the corresponding existing public members.
- [x] Switch at least one cohesive Shell consumer for each group. Keep unrelated options and generated application APIs intact.
- [x] Exercise the flat binder and programmatic setters through the real options pipeline. Confirm grouped reads and validation describe the same values.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve any concurrent edit outside this item. Build in an isolated copy of the exact baseline with only the files for this plan overlaid so concurrent Shell work cannot affect the checks. The committed Builds pin is available in its local Git object database when verification needs a disposable copy at the exact pin.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The default scenario now starts an unconfigured host, reads the groups through its real options monitor and retains the direct validator assertions. The 68 options tests passed after this change. |
| Medium | Patch | The parent reseals the exact added and renamed test declarations. |

The original focused Release run passed 322 tests covering the options pipeline and the changed lifecycle, form, theme and settings consumers. The review rerun built cleanly and passed all 68 option tests.

## Verification

- Build `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` in Release. Run `FcShellOptionsValidationTests` and existing focused tests for any changed Shell consumer with `DiffEngine_Disabled=true`.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
