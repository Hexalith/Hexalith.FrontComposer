---
title: 'Use exact integer-tick arithmetic in generated FormatRelativeTime helper (DW-956)'
type: bugfix
ticket: 'DW-956'
created: '2026-12-13'
status: done
baseline_revision: '14d45f7017472659431f90d6a19249e3621fed5e'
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

**Problem:** The source-generated `FormatRelativeTime(DateTimeOffset, DateTimeOffset, int)` helper emitted by `RazorEmitter.EmitFormatters` (`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs`) compared `distance` against `TimeSpan.FromDays(relativeWindowDays)`, `TimeSpan.FromMinutes(1)`, `TimeSpan.FromHours(1)`, and `TimeSpan.FromDays(1)` and computed unit counts with floating-point `(int)Math.Floor(distance.TotalMinutes)`, `(int)Math.Floor(distance.TotalHours)`, and `(int)Math.Floor(distance.TotalDays)` (DW-956). Floating-point division at exact `1m`/`1h`/`1d` boundaries risked boundary flicker, and `TimeSpan.FromDays(relativeWindowDays)` threw uncaught `ArgumentOutOfRangeException` on extreme `relativeWindowDays` values (`int.MinValue`, `int.MaxValue`).

**Approach:** Replace floating-point `Math.Floor(distance.Total*)` and `TimeSpan.From*` comparisons with exact `long` integer-tick comparisons and integer division (`distanceTicks / TimeSpan.TicksPerMinute`, `distanceTicks / TimeSpan.TicksPerHour`, `distanceTicks / TimeSpan.TicksPerDay`), capture `distanceTicks = delta.Duration().Ticks` inside the existing `OverflowException` guard, and guard `relativeWindowDays` against negative and tick-multiplication overflow values (`relativeWindowDays < 0 || (relativeWindowDays <= long.MaxValue / TimeSpan.TicksPerDay && distanceTicks > (long)relativeWindowDays * TimeSpan.TicksPerDay)`). Keep the mirrored runtime contract helper in `tests/Hexalith.FrontComposer.Shell.Tests/Generated/Level1FormatRuntimeTests.cs` synchronized and verify both the emitted source and the compiled source-generated `CounterProjectionView.FormatRelativeTime` helper across 1-tick boundaries, window boundaries, and overflow/extreme `DateTimeOffset` inputs.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs`:
  - Updated `EmitFormatters` (`FormatRelativeTime(DateTimeOffset, DateTimeOffset, int)`) to compute `long distanceTicks = delta.Duration().Ticks;` inside the `try { ... } catch (OverflowException)` guard, perform overflow-safe `relativeWindowDays` tick comparison (`relativeWindowDays < 0 || (relativeWindowDays <= long.MaxValue / TimeSpan.TicksPerDay && distanceTicks > (long)relativeWindowDays * TimeSpan.TicksPerDay)`), and compare/divide using `TimeSpan.TicksPerMinute`, `TimeSpan.TicksPerHour`, and `TimeSpan.TicksPerDay`.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/Level1FormatEmitterTests.cs`:
  - Added `EmitRelativeTimeHelperUsesExactIntegerTickArithmeticWithoutFloatingPointFloor` verifying the emitted `FormatRelativeTime` body uses integer-tick arithmetic and omits `Math.Floor`, `TotalMinutes`, `TotalHours`, `TotalDays`, and `TimeSpan.From*`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Generated/Level1FormatRuntimeTests.cs`:
  - Updated the mirrored `FormatRelativeTime(DateTimeOffset, DateTimeOffset, int)` helper to stay in sync with `RazorEmitter.EmitFormatters`.
  - Added 5 PascalCase regression test methods (33 new test cases) asserting both the mirrored helper and the compiled source-generated `CounterProjectionView.FormatRelativeTime` method via reflection:
    - `RelativeTimeExactMinuteHourDayBoundariesFormatWithoutFlicker` (exact `0`, `±1m`, `±1h`, `±1d`)
    - `RelativeTimeOneTickBelowAndAboveEachBoundaryTransitionsDeterministically` (`±(1m ± 1 tick)`, `±(1h ± 1 tick)`, `±(1d ± 1 tick)`)
    - `RelativeTimeWindowBoundaryOneTickBelowExactAndAboveHonorsRelativeWindowDays` (`7d` and `365d` at `-1`, `0`, `+1` tick, past and future)
    - `RelativeTimeZeroNegativeAndOverflowingWindowDaysStayOverflowSafe` (`0`, `-1`, `int.MinValue`, `long.MaxValue / TimeSpan.TicksPerDay`, `int.MaxValue`, and extreme `DateTimeOffset` pairs)
    - `RelativeTimeExtremeDateTimeOffsetPairsAndMixedOffsetsAreExactAndFailSoft` (`MinValue`/`MaxValue` within normal window and mixed non-UTC offsets at exact `1d` and `1d - 1 tick`).
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Marked `DW-956` `status: done 2026-12-13` with resolution summary and verification counts.

## Review Triage Log

- Self-review verified:
  1. `distanceTicks = delta.Duration().Ticks` is inside the `try { ... } catch (OverflowException)` block, ensuring even a theoretical `TimeSpan.MinValue` duration cannot escape uncaught.
  2. `relativeWindowDays` overflow guard handles `< 0`, `0`, `1..365`, `10_675_199` (`long.MaxValue / TimeSpan.TicksPerDay`), and `int.MaxValue` without `OverflowException` or `ArgumentOutOfRangeException`.
  3. All new test methods use PascalCase without underscores; `eng/analyzer-identifier-inventory` confirmed the CA1707 seal (`3707` test / `90` contracts identifiers) is unchanged.
  4. Generated C# builds with 0 warnings under `AnalysisMode=Recommended` and `TreatWarningsAsErrors=true`, and contains no UTF-8 BOM.

## Verification

- `dotnet build-server shutdown && dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -c Release && dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests -class Hexalith.FrontComposer.SourceTools.Tests.Emitters.Level1FormatEmitterTests`: `17/17` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true dotnet test tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --no-build --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined"`: `2091/2091` passed (`0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Generated.Level1FormatRuntimeTests`: `63/63` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true dotnet test tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-build --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined"`: `4780/4780` passed (`0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`).
