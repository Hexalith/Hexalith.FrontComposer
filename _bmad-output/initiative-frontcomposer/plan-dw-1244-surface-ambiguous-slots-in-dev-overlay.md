---
title: 'DW-1244 Surface ambiguous slots in dev overlay'
type: feature
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: 'bb4490c936aec9891e15ff8973491169c2374342'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent">

## Intent

Duplicate Level 3 overrides fall back to default rendering while developer inspection hides the conflict. Surface HFC1040 by projection, role, and field in the existing development overlay, while preserving all current slot-selection rules.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs` — Capture an immutable internal conflict snapshot during built-in slot registration.
- `src/Hexalith.FrontComposer.Shell/Components/DevMode/FcDevModeOverlay.razor` — Display the conflict snapshot in the active development overlay so ordinary generated views can expose it even when the slot host is bypassed.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/FcFieldSlotHostTests.cs` — Exercise overlay inspection, disabled overlay, an ordinary miss and exact-role precedence.
- `references/Hexalith.AI.Tools/hexalith-ux-instructions.md` — Apply the existing development gating and Fluent layout rules.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs` — Capture an immutable internal conflict snapshot during built-in slot registration.
- [x] `src/Hexalith.FrontComposer.Shell/Components/DevMode/FcDevModeOverlay.razor` — Display the conflict snapshot in the active development overlay so ordinary generated views can expose it even when the slot host is bypassed.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/FcFieldSlotHostTests.cs` — Exercise overlay inspection, disabled overlay, an ordinary miss and exact-role precedence.
- [x] `references/Hexalith.AI.Tools/hexalith-ux-instructions.md` — Apply the existing development gating and Fluent layout rules.

When a registration is ambiguous and the development overlay is active, its HFC1040 conflict shall be visible in the overlay. An affected field shall retain default rendering. An ordinary miss or disabled overlay shall show no conflict diagnostics.

## Implementation Notes

- In Debug, the built-in registry captures one conflict per projection CLR type, registration role, and field in HFC1040 warning order. The immutable snapshot is internal, and both build configurations log registration warnings.
- The active developer overlay shows the global list in Debug on a Development host. The selected-field drawer shows conflicts for the same projection and field with a compatible role. The display uses the Shell's bounded type and identifier formatting.
- The standalone warning inherits pointer passthrough from the overlay. The scroll region remains keyboard-focusable, and the drawer remains interactive.
- Regression tests cover default rendering, exact-role precedence, selected ordinary misses, overlay toggling, bounded display for control characters and oversized names, English and French warnings, and the direct-mount build and environment gate.

## Plan Change Log

## Review Triage Log

- Medium, patched. Selected details filter warnings by projection, role, and field, while the active overlay without a selection shows all registered conflicts.
- Medium, patched. Reused bounded identifier formatting for warning text and preserved raw lookup keys.
- Medium, patched. Standalone warnings permit clicks through to annotations and remain keyboard-scrollable.
- Medium, patched. Direct mounts use the existing DEBUG and Development guard, and Release keeps the snapshot empty while still logging HFC1040.
- Low, patched. Tests explicitly select a culture and cover the French warning. Post-review checks passed 15 Debug cases, 9 Release cases, and the identifier seal.
- Release governance, patched. The default Release lane on `f58b2b31384250a0a58c161c29537cd7ebf58c02` reported 4,955 Shell passes and one failure in `SecurityLoggingGovernanceTests.ResidualWarningAndAboveLedger_DirectCalls_AreFullyMigrated`. The warning inventory expected `ProjectionSlotRegistry.cs:ReportConflicts` and found `ProjectionSlotRegistry.cs:CaptureAndReportConflicts`. Restored `ReportConflicts` at its declaration and constructor call, preserving the Debug conflict snapshot, Release empty snapshot, and HFC1040 warning wrapper. The failure is recorded in `artifacts/deferred-seven-20261214/final-release-tests.log`.

  Run this focused reproduction from the repository root with the pre-fix source and the Release Shell tests already built.

  ```bash
  run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests.ResidualWarningAndAboveLedger_DirectCalls_AreFullyMigrated
  ```

  The focused governance test passed after the correction (1/1).

## Implementation handoff

- Read the DW-1244 entry in `_bmad-output/initiative-frontcomposer/deferred-work.md` before editing.
- Read the applicable repository instructions and the Hexalith baseline. The existing untracked plans
  for other deferred items belong to the batch. Work only on this item and this plan.
- Use `run-with-temp` for disposable job workspaces, keep test evidence in
  `artifacts/deferred-seven-20261214/`, and record exact commands and pass/fail counts here.
- If test declarations are added or renamed, follow the repository identifier-inventory reseal
  procedure. Stage only owned new test paths where required for inventory discovery. The parent
  handles the commit.
- After verification, mark only this item done in the ledger with a factual resolution. Check off
  completed tasks and add implementation notes. Report any blocker before closing the ledger.
- Include the Hexalith UX baseline and architecture layout rules in implementation. Generated views
  can bypass FcFieldSlotHost on ambiguity, so render the internal snapshot in the active overlay.

- The batch Aspire baseline already started the AppHost and recorded Counter Web healthy in
  `artifacts/deferred-seven-20261214/aspire-resources.json`. Use the focused checks for this item;
  the parent runs the default solution test lane after all item commits.

## Verification

The Debug and Release builds used disposable checkouts of `bb4490c936aec9891e15ff8973491169c2374342` with the candidate files overlaid and Builds checked out at the pinned revision `fd265f672b1c6413aabc138ea89c6cf98c1ccd5a`. The builds and inventory comparison ran under `run-with-temp`. Logs are in `artifacts/deferred-seven-20261214/`.

```bash
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration "$dw1244_config" --artifacts-path "$dw1244_checkout/artifacts/build" -m:2 --nologo --disable-build-servers
DiffEngine_Disabled=true dotnet "artifacts/build/bin/Hexalith.FrontComposer.Shell.Tests/$dw1244_lane/Hexalith.FrontComposer.Shell.Tests.dll" -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests -class "Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistry*" -class Hexalith.FrontComposer.Shell.Tests.Components.DevMode.FcDevModeVisualReachabilityTests
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" --disable-build-servers -- . --compare "$TMPDIR/baseline"
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.FluentConformanceTests
git diff --check
```

- Debug and Release built with zero warnings and zero errors. The focused run passed 194 tests in Debug and 187 in Release with zero failures or skips.
- The CA1707 comparison reproduced the sealed inventories of 3,790 test declarations and 93 Contracts constants. The Debug-only declarations fall outside the inventory tool's default parse. The seal check passed one test and Fluent conformance passed 53 tests.
- The initial Debug build reported two CS0200 errors in test fixture setup. Using the descriptor constructor corrected both. The initial focused invocation used an xUnit filter with a wildcard in the middle and exited before running any tests. The trailing wildcard selects all four registry test classes and passed in both configurations.

### Review follow-up verification

The final review builds used the same disposable checkout and build command. Only the affected methods ran. Both builds passed with zero warnings and errors. Debug passed 15 tests, Release passed 9 tests, and the identifier seal check passed one test. No tests failed or skipped.

```bash
dw1244_t="Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests"
dw1244_r="Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTests"
dw1244_methods=(
    -method "$dw1244_t.Overlay_DirectMount_GatesConflictsByBuildAndEnvironment"
    -method "$dw1244_t.Render_NoDescriptor_FallsBackToRenderDefault"
    -method "$dw1244_r.Register_DuplicateExactSlot_LogsHfc1040_WithBothComponentTypes"
    -method "$dw1244_r.Resolve_DuplicateExactSlot_FailsClosed"
)
if [ "$dw1244_config" = Debug ]; then
    dw1244_methods+=(
        -method "$dw1244_t.Overlay_AmbiguousSlot_ShowsConflictWithoutFieldSlotHost"
        -method "$dw1244_t.Overlay_AnyRoleConflict_PreservesExactRoleOverride"
        -method "$dw1244_t.Overlay_UnsafeSlotName_BoundsDisplayAndMatchesRawField"
    )
fi
DiffEngine_Disabled=true dotnet "artifacts/build/bin/Hexalith.FrontComposer.Shell.Tests/$dw1244_lane/Hexalith.FrontComposer.Shell.Tests.dll" "${dw1244_methods[@]}"
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" --disable-build-servers -- . --compare "$TMPDIR/baseline"
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal
git diff --check
```

The comparison against the same sealed baseline recorded exactly one added declaration, `Overlay_DirectMount_GatesConflictsByBuildAndEnvironment`. The updated seal covers 3,791 test declarations and 93 Contracts declarations. Evidence uses the `dw-1244-review-final-*` prefix.
