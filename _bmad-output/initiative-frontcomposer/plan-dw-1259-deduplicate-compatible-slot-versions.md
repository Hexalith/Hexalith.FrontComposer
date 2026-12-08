---
title: 'Deduplicate compatible field-slot versions (DW-1259)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '200c4280a058841c571d9667018cda71db7cad05'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/contracts/fc-cust-level3-field-slot-contract-2026-06-05.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Two startup descriptor sources can register the same Level 3 slot and component at different compatible contract versions. Record equality sees a conflict and suppresses the valid override.

**Approach:** Coalesce registrations that differ only by a contract version already validated for selection. The result uses the installed version if present, or the highest accepted version otherwise, independent of source order. Keep genuine conflicts fail closed and retain existing version validation and diagnostics.

</frozen-after-approval>

## Implementation Notes

The registry constructor validates each descriptor before adding it to the keyed map, so both versions in the equivalence branch have passed the same compatibility check. Restrict equivalence to the same component and field types under the existing projection/role/field key. Preserve the ambiguity bit even when the representative descriptor changes. Update the published HFC1040 narrative and runtime contract for the new distinction. The narrow change needs no new public APIs.

## Verification

- `run-with-temp env DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*ProjectionSlotRegistryTests'` built and passed 48 tests with no failures or skips.
- `run-with-temp pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed the documentation source checks.
- `git diff --check` passed for the changed tracked files.

## Plan Change Log

## Review Triage Log

- Quick review, fixed. The two new test method names are covered by the resealed CA1707 inventory; an independent clean-baseline comparison reported exactly those two additions and no removals or Contracts changes. The Shell `AnalyzerPolicy_IdentifierInventory_MatchesSeal` test passed 1/1 against the new seal. No implementation findings remained.
