---
title: 'Stabilize Level 3 slot conflict diagnostics (DW-1256)'
type: bugfix
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: 'dc0b840c4f6b13cca337a3fc7f210c45206445b8'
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

**Problem:** Reordering valid slot descriptor sources changes the component digests and can change the number of HFC1040 warnings for the same conflicted projection, role, and field.

**Approach:** Report each distinct competing registration against the same ordinally first component for the tuple. Keep the existing structured event, safe digests, registration validation, compatible-version selection, and fail-closed lookup.

</frozen-after-approval>

## Implementation Notes

The constructor still validates and resolves contenders in the existing source traversal order. It collects distinct component/field-type identities only for keys that become ambiguous, then emits one warning per other identity against the ordinal first component. Compatible version repetitions are excluded, including repetitions of a non-anchor component. Event name, number, severity, and structured field names stay unchanged. Identically displayed CLR types from different assemblies remain genuine conflicts, with equal existing display-name digests as before.

## Plan Change Log

## Review Triage Log

- The exact fatal-filter census now accounts for the one added shared catch filter (100 to 101). The taxonomy and swallowing rules are unchanged. The focused Release run for fatal exception governance, security logging governance, and projection-slot registration passed 74/74 with no skips.
- Fixed startup robustness. The independent review found a proactive logger probe and unguarded HFC1040 dispatch could make registration depend on logging. A conflict-free registry does not probe warning logging. Each warning is now attempted independently, suppressing only nonfatal provider failures without retrying through another logging event. Tested a throwing warning probe, a first-event failure followed by a successful second warning, and retention of an unrelated healthy slot.
- Updated the exact residual-warning governance location for HFC1040 from `Register` to `ReportConflicts`. The requirement of one generated wrapper site per event is unchanged.

## Verification

- `run-with-temp env DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*ProjectionSlotRegistryTests' --filter-class '*ProjectionSlotRegistrySourceEnumerationTests' --filter-class '*ProjectionSlotServiceCollectionExtensionsTests' --filter-class '*FrontComposerWarningLogTests'` built and passed 79 tests with no failures or skips.
- `run-with-temp pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed.
- Scoped `git diff --check` passed. The existing public test method name was retained, so the CA1707 declaration inventory does not change.

- Independent integration review checked compatible-version coalescing, ambiguity preservation, redacted warning payloads, and stable ordering for two and three competing descriptors.
- Re-ran the focused Release lane after review. All 81 tests passed, including the added theory cases. A no-build Release run filtered to `ResidualWarningAndAboveLedger_DirectCalls_AreFullyMigrated` also passed (1/1).
