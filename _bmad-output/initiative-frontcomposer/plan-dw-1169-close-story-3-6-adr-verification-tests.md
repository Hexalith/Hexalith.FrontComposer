---
title: 'Close Story 3-6 ADR-049 and ADR-050 verification tests (DW-1169)'
type: task
ticket: 'DW-1169'
created: '2026-12-13'
status: built
baseline_revision: '6515689fc0c379c9b84b9442b3bdb717b3a3c561'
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

**Problem:** Story 3-6 left deferred-work item `DW-1169` tracking remaining ADR-049 and ADR-050 verification tests for `ScopeFlipObserverEffect`, `CommandPaletteEffects.HandleStorageReady`, `CapabilityDiscoveryEffects.HandleStorageReady`, and `DataGridNavigationEffects` debounce and `HandleStorageReady`, plus verification of Task 4.4 / 7.1 shell session-restore coverage.

**Approach:** Add focused, deterministic, non-flaky regression tests directly in the four owning existing test files (`ScopeReadinessGateTests.cs`, `CommandPaletteEffectsScopeTests.cs`, `CapabilityDiscoveryEffectsScopeTests.cs`, and `DataGridNavigationEffectsTests.cs`) without altering production code. Verify that Task 4.4 / 7.1 session-restore behaviors are already covered in `FrontComposerShellTests.cs` and `ScopeBlockedSurfaceTests.cs`, and validate in Release with zero warnings, zero errors, and 100% pass rate.

</frozen-after-approval>

## Implementation Notes

Added 15 underscore-named test methods (29 test executions including theory cases) across four existing test files with zero production edits:

- `tests/Hexalith.FrontComposer.Shell.Tests/State/Navigation/ScopeReadinessGateTests.cs` (ADR-049, +3 methods / +12 executions):
  - `ScopeFlipObserverEffect_DeclaredObservedActionTypes_MatchVerifiedAllowlist`: reflects over all `[EffectMethod]` handlers on `ScopeFlipObserverEffect` and asserts exact parity with the 10 verified observed action types (`AppInitializedAction`, `BoundedContextChangedAction`, `CapabilityVisitedAction`, `DensityChangedAction`, `NavGroupToggledAction`, `PaletteClosedAction`, `PaletteOpenedAction`, `ScopeChangedAction`, `SidebarToggledAction`, `ThemeChangedAction`).
  - `ScopeFlipObserverEffect_DispatchesStorageReadyOnEachObservedActionType` (10 theory cases): drives a live Fluxor store (`FrontComposerNavigationFeature`, `NavigationReducers`, `ScopeFlipObserverEffect`, real `ScopeReadinessGate`) from prerender-empty to ready scope and proves every observed action dispatches `StorageReadyAction` once and flips `StorageReady` to `true`, while a repeated dispatch remains a no-op.
  - `ScopeFlipObserverEffect_NonObservedActionType_DoesNotTriggerGate`: proves non-observed actions (`ViewportTierChangedAction`, `SidebarExpandedAction`, `PaletteSelectionMovedAction`, `LastActiveRouteChangedAction`) have no `[EffectMethod]` handler, never invoke `IScopeReadinessGate.EvaluateAsync` on a live store, and do not dispatch `StorageReadyAction` even when a real gate is armed (followed by an observed action confirming the gate is live).
- `tests/Hexalith.FrontComposer.Shell.Tests/State/CommandPalette/CommandPaletteEffectsScopeTests.cs` (ADR-049, +3 methods / +6 executions):
  - `HandleStorageReady_WhenIdle_ReHydratesRecentRoutesAfterPrerenderEmptyScope`: verifies prerender empty scope fails closed and subsequent `StorageReadyAction` hydrates recent routes, labels, and `OriginScopeGeneration` while `HydrationState == Idle`.
  - `HandleStorageReady_WhenAlreadyHydratingOrHydrated_NoOps` (`Hydrating`, `Hydrated`): proves no storage reads or dispatches occur once hydration has started or completed.
  - `HandleStorageReady_WhenScopeUnavailable_FailsClosedWithoutStorageOrDispatch` (`null` tenant, whitespace user, malformed tenant): proves fail-closed scope guard prevents storage access and dispatch.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/CapabilityDiscovery/CapabilityDiscoveryEffectsScopeTests.cs` (ADR-049, +3 methods / +4 executions):
  - `HandleStorageReady_WhenIdle_ReHydratesSeenSetAndSeedsBadgeCounts`: verifies `StorageReadyAction` while `Idle` re-hydrates stored seen capabilities and initializes/seeds badge counts via `BadgeCountService` with matching `OriginScopeGeneration`.
  - `HandleStorageReady_WhenAlreadySeedingOrSeeded_NoOps` (`Seeding`, `Seeded`): proves no storage reads or dispatches occur when already seeding or seeded.
  - `HandleStorageReady_WhenIdleAndScopeUnavailable_FailsClosedAndUnblocksWithEmptySeenSet`: proves unavailable scope skips storage, logs `HFC2105` (`hydrate`), and unblocks rendering with empty `SeenCapabilitiesHydratedAction` and `BadgeCountsSeededAction`.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/DataGridNavigation/DataGridNavigationEffectsTests.cs` (ADR-050, +6 methods / +7 executions):
  - `HandleCaptureGridState_RapidCapturesSameViewKey_CoalescesToSingleLatestPersist`: uses `FakeTimeProvider` to prove three rapid captures for the same `viewKey` within 250 ms coalesce into a single `SetAsync` write carrying only the latest reducer snapshot at the exact 250 ms boundary.
  - `HandleCaptureGridState_RapidCapturesDifferentViewKeys_PersistIndependently`: uses `FakeTimeProvider` and `InMemoryStorageService` to prove staggered captures across distinct `viewKey`s persist independently on their own 250 ms timers without clobbering each other.
  - `HandleClearGridState_CancelsPendingDebouncedCaptureBeforeRemoving`: proves D16 A5 cancel-before-remove ordering prevents a pending debounced capture from re-persisting after clear.
  - `HandleStorageReady_WhenIdle_ReHydratesPersistedViewsAfterPrerenderEmptyScope`: proves prerender empty scope fails closed and subsequent `StorageReadyAction` hydrates stored grid views with `OriginScopeGeneration`.
  - `HandleStorageReady_WhenAlreadyHydratingOrHydrated_NoOps` (`Hydrating`, `Hydrated`): proves no `GetKeysAsync` or dispatches occur once hydrating or hydrated.
  - `HandleStorageReady_AfterDispose_NoOps`: proves the disposal barrier short-circuits `HandleStorageReady` cleanly.
- Task 4.4 / 7.1 (`FrontComposerShellSessionRestoreTests`) verification: already covered and verified passing in `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FrontComposerShellTests.cs` lines 901-951 (`LateHydratedSessionRoute_RestoresFromHomeAfterHydrationCompletes`, `DeepLinkRoute_IsNotOverriddenByLateSessionRestore`, `ExternalSessionRoute_IsRejectedDuringRestore`) and `tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/ScopeBlockedSurfaceTests.cs` lines 59-94 (`ScopeTransitionShellTests.ValidTenantSwitch_RearmsSessionRestoreWithoutOverridingNavigation`).

## Review Triage Log

- Low, patched during build: replaced NSubstitute `ValueTask` setup in `CapabilityDiscoveryEffectsScopeTests` with a deterministic `StubCountReader` (eliminating `CA2012`) and added `.ConfigureAwait(true)` on local `Task` awaits in `DataGridNavigationEffectsTests` (eliminating `CA2007`).
- Low, patched during test execution: registered `IUserContextAccessor` in the test `BadgeCountService` service provider so `BadgeCountService.Counts` exercises real scope validation instead of failing closed to empty.
- Hygiene verified: all four modified test files and this plan file use pure CRLF line endings with no UTF-8 BOM, no `Debugger.Launch()`, no unledgered pragmas, and zero production code modifications; 5 consecutive runs of the 4 modified classes passed 76/76 every run.

## Verification

- Build: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-restore` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Modified ADR-049 / ADR-050 classes: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.State.Navigation.ScopeReadinessGateTests -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.CommandPaletteEffectsScopeTests -class Hexalith.FrontComposer.Shell.Tests.State.CapabilityDiscovery.CapabilityDiscoveryEffectsScopeTests -class Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation.DataGridNavigationEffectsTests` — Total: 76, Errors: 0, Failed: 0, Skipped: 0 (verified 5 consecutive runs).
- Shell session-restore & NFR17 tripwires: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellTests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.ScopeBlockedSurfaceTests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.ScopeTransitionShellTests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.ThrowingScopeSurfaceTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.NFR17ComplianceTripwireTests` — Total: 65, Errors: 0, Failed: 0, Skipped: 0.
- Governance contract: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_GovernanceContract_FailsClosed` — Total: 1, Errors: 0, Failed: 0, Skipped: 0.
