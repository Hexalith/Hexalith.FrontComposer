---
title: 'Invalid-tier log-spam circuit breaker in FcLayoutBreakpointWatcher (DW-1047)'
type: fix
ticket: 'DW-1047'
created: '2026-12-13'
status: done
baseline_revision: '6027a73f4c77b284a3f68f6787eca2028698159c'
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

**Problem:** `FcLayoutBreakpointWatcher.OnViewportTierChangedAsync(int tier)` (`src/Hexalith.FrontComposer.Shell/Components/Layout/FcLayoutBreakpointWatcher.razor.cs`) emitted `FrontComposerWarningLog.LayoutUnknownViewportTier(Logger, tier)` on every invalid viewport tier integer received from `fc-layout-breakpoints.js` or a malfunctioning/hostile browser client invoking the `[JSInvokable]` method repeatedly, with no per-instance cap to prevent warning log spam (DW-1047).

**Approach:** Add a deterministic, per-instance invalid-tier warning circuit breaker and post-dispose callback guard in `FcLayoutBreakpointWatcher` without modifying any public API or adding new warning event IDs:
1. Introduce `internal const int MaxInvalidTierWarnings = 5;` and an instance field `private int _invalidTierWarningCount;` (plus `private volatile bool _disposed;`).
2. Short-circuit `OnViewportTierChangedAsync` immediately when `_disposed` is `true` so late/in-flight callbacks after `DisposeAsync()` neither log nor dispatch.
3. For invalid tiers (`tier < byte.MinValue || tier > byte.MaxValue || !Enum.IsDefined((ViewportTier)(byte)tier)`), gate `FrontComposerWarningLog.LayoutUnknownViewportTier(Logger, tier)` behind a lock-free, overflow-proof `TryAcquireInvalidTierWarningSlot()` helper using `Volatile.Read` + `Interlocked.CompareExchange` capped monotonically at `MaxInvalidTierWarnings` per instance (never reset by valid tiers, preventing alternating valid/invalid spam bypass).
4. Keep valid tier transitions dispatching `ViewportTierChangedAction` normally even after the invalid-tier warning breaker has tripped.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcLayoutBreakpointWatcher.razor.cs`:
  - Added `internal const int MaxInvalidTierWarnings = 5;` with XML docs and `private int _invalidTierWarningCount;`.
  - Marked `_disposed` as `volatile` and added an early `_disposed` guard at the entry of `OnViewportTierChangedAsync`.
  - Switched invalid-tier check to generic non-boxing `Enum.IsDefined((ViewportTier)(byte)tier)` and gated `FrontComposerWarningLog.LayoutUnknownViewportTier(Logger, tier)` behind `TryAcquireInvalidTierWarningSlot()`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcLayoutBreakpointWatcherTests.cs`:
  - Wired `CapturingLogger<FcLayoutBreakpointWatcher>` into the test constructor before `EnsureStoreInitialized()`.
  - Added 5 PascalCase (underscore-free) bUnit tests:
    - `InvalidTiersUpToLimitLogWarningsWithoutDispatching`
    - `InvalidTiersBeyondLimitAreSuppressedWithoutDispatching`
    - `ValidTierStillDispatchesAfterInvalidTierBreakerTrips`
    - `DisposedWatcherIgnoresSubsequentTierCallbacks`
    - `SeparateWatcherInstancesTrackInvalidTierBudgetIndependently`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-1047` from `status: open` to `status: done 2026-12-13` with resolution summary and verification evidence.

## Review Triage Log

- Self-review verified:
  1. Zero public API changes (`PublicAPI.*.Shipped.txt` baselines untouched); `MaxInvalidTierWarnings` is `internal` with XML documentation.
  2. Single frozen `FrontComposerWarningLog.LayoutUnknownViewportTier` call site remains directly in `OnViewportTierChangedAsync`, preserving the 60-event `SecurityLoggingGovernanceTests` invariant.
  3. Lock-free `TryAcquireInvalidTierWarningSlot()` caps warnings monotonically at `MaxInvalidTierWarnings` without integer overflow risk under sustained bursts, does not reset on valid tiers, and leaves valid `ViewportTierChangedAction` dispatches fully operational.
  4. All new test methods use PascalCase without underscores; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcLayoutBreakpointWatcherTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.Story12PageLayoutTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry.FrontComposerWarningLogTests`: `30/30` passed (`0` errors, `0` failed, `0` skipped, `1.591s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcSystemThemeWatcherTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcHamburgerToggleTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcLayoutBreakpointWatcherTests`: `77/77` passed (`0` errors, `0` failed, `0` skipped, `6.314s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.FatalExceptionGuardGovernanceTests`: `23/23` passed (`0` errors, `0` failed, `0` skipped, `17.139s`).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
