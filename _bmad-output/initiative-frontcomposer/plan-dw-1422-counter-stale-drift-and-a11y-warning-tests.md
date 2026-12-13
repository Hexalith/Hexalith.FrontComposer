---
title: 'Add Counter stale-contract-drift and accessibility-warning regression tests (DW-1422)'
type: test
ticket: 'DW-1422'
created: '2026-12-13'
status: built
baseline_revision: 'a5845ee20061553e7cd6002fcdef80692bc6e526'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** AC17 / DW-1422 noted that the Counter sample lacked explicit automated unit/integration regression tests for its stale-contract-drift customization paths and accessibility-warning customization paths, relying previously on historical Story 11.6 accepted-with-risk evidence and browser-only fixture probes.

**Approach:** Add focused, real automated regression tests in `Hexalith.FrontComposer.Shell.Tests` and `Hexalith.FrontComposer.SourceTools.Tests` exercising (1) Counter Level 2 template (`CounterCardLayoutTemplate`), Level 3 slot (`CounterCountSlot`), and Level 4 view override (`CounterFullViewReplacement`) stale major-version rejections (`HFC1035`, `HFC1041`, `HFC1045`) and source-compatible minor-version drift (`HFC1036`, `HFC1041`, `HFC1045`), and (2) Counter customization accessibility warnings (`HFC1050`–`HFC1055`), including compiling and analyzing the tracked `samples/Counter/Counter.Web/CustomizationFixtures/UnnamedCounterButton.cs` opt-in fixture alongside `samples/Counter/Counter.Domain/CounterProjection.cs`. Use PascalCase method names with no underscores so the CA1707 identifier inventory seal stays unchanged.

</frozen-after-approval>

## Implementation Notes

- Added six PascalCase Counter stale-contract-drift tests to `tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs` covering Level 2 (`CounterCardLayoutTemplate`), Level 3 (`CounterCountSlot`), and Level 4 (`CounterFullViewReplacement`) for both stale major mismatch (logging warning diagnostics with support-safe digests, recording `ICustomizationContractRejectionLog` / `IProjectionViewOverrideDiagnostics` rejections, and falling back cleanly to generated Counter rendering) and source-compatible minor drift (logging informational drift diagnostics, recording zero rejections, and rendering the Counter customization).
- Added `tests/Hexalith.FrontComposer.SourceTools.Tests/Integration/CounterCustomizationAccessibilityTests.cs` with four PascalCase tests covering:
  - Compiling the tracked `UnnamedCounterButton.cs` fixture with `COUNTER_ACCESSIBILITY_WARNING_FIXTURE` enabled and asserting `HFC1050` warning emission at `UnnamedCounterButton.cs` with complete teaching text.
  - Compiling `UnnamedCounterButton.cs` without `COUNTER_ACCESSIBILITY_WARNING_FIXTURE` and asserting zero warnings under default Counter builds.
  - Exercising all six customization accessibility warnings (`HFC1050`–`HFC1055`) on Counter Level 2/Level 3 customizations against real `CounterProjection.cs`.
  - Confirming accessible Counter Level 3/Level 4 customizations with accessible names, `aria-live`, `prefers-reduced-motion`, and `forced-colors` guards emit zero warnings.
- Preserved all tracked Counter sample source files unchanged.

## Plan Change Log

- Added symmetric Level 2 `CounterTemplateMinorContractDriftLogsHfc1036AndRendersCounterCardLayoutTemplate` during self-review so Level 2, Level 3, and Level 4 all cover both major-mismatch fallback and minor-drift selection on Counter.

## Review Triage Log

- Low, fixed: Initial draft of `CounterCustomizationAccessibilityTests.cs` called `.ConfigureAwait(false)` inside `[Fact]` methods, triggering `xUnit1030`. Removed `.ConfigureAwait(false)` from test methods.
- Low, fixed: Added symmetric Level 2 minor-drift test (`HFC1036`) and tightened `CounterCustomizationsWithAccessibilityGapsReportExpectedWarnings` to assert exact diagnostic ID set equality (`HFC1050`–`HFC1055`) and `DiagnosticSeverity.Warning` on every emitted diagnostic.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-restore`: succeeded (0 Warning(s), 0 Error(s)).
- `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --no-restore`: succeeded (0 Warning(s), 0 Error(s)).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class "*CounterStoryVerificationTests" -class "*CounterWebIntegrationTests"`: 54/54 passed (0 failed, 0 skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests -class "*CounterCustomizationAccessibilityTests" -class "*CounterDomainIntegrationTests" -class "*CustomizationAccessibilityAnalyzerTests"`: 19/19 passed (0 failed, 0 skipped).
- Staged all changes and verified CA1707 seal via `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` and `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`.
