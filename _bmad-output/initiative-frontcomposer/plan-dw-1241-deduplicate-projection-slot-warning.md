---
title: 'DW-1241 Remove duplicate projection digest from HFC1039 text'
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
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

An invalid Level 3 projection slot produces HFC1039. The stock registry supplies the same projection identity as both the reported and expected identity. Render that digest once in the warning while preserving provider-visible structured logging fields. Success is a captured event with the existing two digest keys and a single projection digest in its formatted text.

## Boundaries & Constraints

**Always.** Preserve event ID 5826, its name and severity, all structured fields, reason categories, digest redaction, and the diagnostic help link. Preserve the expected-projection label used by existing diagnostics tests and readers.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Invalid component registration | The registry reports one declared projection as both identities | Formatted text includes that digest once. Both structured digest keys hold the same digest. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs` invokes the warning with both identities set to `descriptor.ProjectionType`.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerWarningLog.cs` provides the source-generated warning and hashes all values. Keep both data fields. The .NET logger generator retains an unreferenced parameter in structured state. If using this feature, scope the intentional SYSLIB1015 exception to the one declaration and verify behavior with a capturing logger.
- `tests/Hexalith.FrontComposer.Shell.Tests/Services/ProjectionSlots/ProjectionSlotRegistryTests.cs` already captures this warning. Extend a fitting test with assertions on the state and formatted text.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/FrontComposerWarningLogTests.cs` covers privacy, taxonomy, and event IDs. `CounterStoryVerificationTests` pins the expected-projection label.

## Tasks & Acceptance

- [x] Remove the duplicate presentation while preserving structured fields.
- [x] Assert event identity, both state keys, one digest in the human-readable text, and existing privacy behavior.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve any concurrent edit outside this item. Build in an isolated copy of the exact baseline with only the files for this plan overlaid so concurrent Shell work cannot affect the checks.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The production logging governance test now requires the existing `ProjectionTypeDigest` structured key for the exact event 5826 declaration. It also requires that the key stay out of the text template. All other keys retain exact placeholder matching and the existing redaction checks. |

The initial isolated Release run passed 70 focused registry, telemetry, Counter and analyzer cases. The final patch passed both the production security logging governance test and the HFC1039 state-and-text capture test. Both builds completed without warnings or errors.

## Verification

- Build `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` in Release. Run `ProjectionSlotRegistryTests` and `FrontComposerWarningLogTests` with `DiffEngine_Disabled=true`.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
