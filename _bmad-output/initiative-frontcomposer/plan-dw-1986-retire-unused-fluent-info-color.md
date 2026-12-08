---
title: 'Retire the unsupported Shell info color alias (DW-1986)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '56cb0885e3d23323f51fd2863a83285976faaf9e'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Shell declares an informational foreground alias backed by a Fluent token absent from the selected package. The alias has no runtime consumers but a regression snapshot treats it as supported.

**Approach:** Retire the unused alias without adding a replacement or changing any supported binding, package pin, lifecycle mapping, or the historical Fluent acceptance decision. Update the published guidance and protect the remaining mapping and the alias's absence with regression checks.

</frozen-after-approval>

## Implementation Notes

The bounded DW-1986 disposition is removal in this standalone deferred-work batch. The alias was explicitly unsupported in the Story 13.9 receipt and has no read sites anywhere in tracked Shell, generator, or sample code. It was scoped to the Shell layout, not a supported adopter-facing color contract. The other five aliases and lifecycle mappings are unchanged. No new role, palette, dependency selection, or Fluent posture approval is implied. The historical Story 13.9 receipt is unchanged.

## Verification

- Checked the actual Components 5.0.1 and 5.1.0 package theme modules. All five retained bindings and the 12 verified tokens in the contingency page are present, and neither package defines the Info foreground name. The exact starting revision selects Builds `e4c75d97deb0a22ea277dcffe4712f65ba62aad0` and Components/Icons 5.1.0.
- Built the Shell and SourceTools test projects with `dotnet build <project> -c Release -m:1 --disable-build-servers` in a `run-with-temp` checkout of the exact starting revision plus the five product/test/doc changes. Both builds completed with zero warnings and errors. The resulting Shell runner passed all 54 slot-mapping and Fluent conformance cases. The SourceTools runner passed all 14 Fluent contingency docs cases, including parity and publication controls.
- `run-with-temp pwsh ./eng/validate-docs.ps1` completed with two unrelated documented API-summary-baseline UID failures for `SchemaDelta` and `FrontComposerMcpRuntimeManifestAggregator`. The pristine starting revision reproduced both failures with `pwsh ./eng/validate-docs.ps1 -SkipSnippetBuild` in a disposable checkout. Neither UID nor the API baseline is changed by this item. `git diff --check` passed.
- Tightened the retired-alias assertion to match the property name, so CSS whitespace before `:` cannot evade it. Rebuilt the Release Shell tests using the existing project-reference outputs and reran `SlotMappingRegressionTests` (1/1 passed).

## Review Triage Log

- Low, patched. The regression checks for the unsupported alias name independent of declaration whitespace. Focused test rerun passed.
