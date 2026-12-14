---
title: 'Synchronize location tracking state across registration, teardown, and handler reads (DW-985)'
type: task
ticket: 'DW-985'
created: '2026-12-14'
status: built
baseline_revision: '0a2dc9ec49517bf7a3fac85287afc9da4f8bc3c3'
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

**Problem:** Deferred-work item `DW-985` originally questioned whether `_locationTrackingSync` in `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor.cs` was ceremonial, noting it should be revisited if a real third-path reader of `_locationTrackingRegistered` ever appeared. On disk today, a real third-path reader exists in `HandleLocationChanged`, which reads the plain non-`volatile` `bool _locationTrackingRegistered` without acquiring `_locationTrackingSync` while `RegisterLocationTracking` and `DetachLocationTracking` mutate it under `lock (_locationTrackingSync)`. In addition, `HandleLocationChanged` did not guard against late invocation after detachment before queuing `InvokeAsync`, `DetachLocationTracking` did not invalidate queued location-change versions or record permanent detachment against a late `OnAfterRenderAsync` registration race, and the `DisposeAsync` comment still described only the two writers.

**Approach:** Retain `_locationTrackingSync` and synchronize every read and write of `_locationTrackingRegistered` through it via a private `IsLocationTrackingRegistered()` helper. Guard `HandleLocationChanged` both at entry and inside the queued `InvokeAsync` callback with `IsLocationTrackingRegistered()`, record permanent detachment (`_locationTrackingDetached`) and bump `_locationChangeVersion` inside `DetachLocationTracking()` under `_locationTrackingSync`, prevent `RegisterLocationTracking()` from attaching after detachment, update the stale `DisposeAsync` comment, and add focused regression tests covering post-dispose delivery, queued renderer handoff races, pre-registration disposal, direct late handler delivery, and repeated idempotent disposal.

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor.cs`:
  - Added `_locationTrackingDetached` alongside `_locationTrackingRegistered`, `_locationChangeVersion`, and `_locationTrackingSync`.
  - Added `IsLocationTrackingRegistered()` reading `_locationTrackingRegistered` under `lock (_locationTrackingSync)`.
  - Replaced `RegisterLocationTracking()` with `TryRegisterLocationTracking()` under `lock (_locationTrackingSync)`, refusing to subscribe `NavigationManager.LocationChanged += HandleLocationChanged` if `_locationTrackingDetached` is already set; `OnAfterRenderAsync` returns early when `TryRegisterLocationTracking()` returns `false` so post-dispose continuations do not dispatch `SyncCurrentBoundedContext` or complete first-render startup.
  - Updated `DetachLocationTracking()` under `lock (_locationTrackingSync)` to set `_locationTrackingDetached = true`, clear `_locationTrackingRegistered = false`, increment `_locationChangeVersion` via `Interlocked.Increment`, and detach `NavigationManager.LocationChanged -= HandleLocationChanged`.
  - Updated `HandleLocationChanged` to check `IsLocationTrackingRegistered()` both at entry (before incrementing `_locationChangeVersion` or queuing `InvokeAsync`) and inside the `InvokeAsync` callback (replacing the unsynchronized `_locationTrackingRegistered` read).
  - Updated the stale `DisposeAsync()` comment above `DetachLocationTracking()` to reflect all three synchronized paths.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FrontComposerShellLocationTrackingTests.cs`:
  - Placed DW-985 regression tests in a dedicated sibling test class (matching `FrontComposerShellContentLandmarkTests` / `FrontComposerShellParameterSurfaceTests` and avoiding unrelated working-tree edits in `FrontComposerShellTests.cs`), with PascalCase method names keeping the CA1707 seal unchanged.
  - `LocationChangedAfterDisposeAsyncIsIgnored`: verifies post-dispose navigations dispatch zero `BoundedContextChangedAction`s and do not resolve `NavigationFailureNotifier` confirmations.
  - `QueuedLocationChangedDiscardedWhenDisposeAsyncDetachesBeforeRendererRuns`: holds the renderer turn while a background navigation queues `HandleLocationChanged`'s `InvokeAsync` callback, then disposes before the queued callback runs and proves zero dispatches or failure observations occur.
  - `DirectPostDisposeHandleLocationChangedDeliveryIsNoOp`: simulates a multicast delegate snapshot delivering `HandleLocationChanged` after `DisposeAsync()` completed and verifies the entry guard short-circuits cleanly.
  - `RepeatedDisposeAsyncIsIdempotentAndDoesNotThrowOrDispatch`: invokes `DisposeAsync()` repeatedly (sequentially and concurrently) and proves idempotency with zero exceptions or post-dispose dispatches.
  - `DisposeAsyncBeforeFirstRenderCompletesPreventsLateLocationTrackingRegistration`: disposes while `OnAfterRenderAsync(firstRender: true)` is awaiting `registerShellKeyFilter`, resolves the JS interop, and verifies `TryRegisterLocationTracking()` refuses late registration and zero post-dispose dispatches occur.

## Review Triage Log

- Medium, caught and fixed during isolated test verification: `DisposeAsyncBeforeFirstRenderCompletesPreventsLateLocationTrackingRegistration` exposed a real continuation race where `OnAfterRenderAsync` resumed after `DisposeAsync()` on a thread-pool hop from `RegisterKeyboardInteropAsync().ConfigureAwait(false)` and proceeded past `RegisterLocationTracking()` to call `SyncCurrentBoundedContext(NavigationManager.Uri)`. Converted `RegisterLocationTracking()` to `TryRegisterLocationTracking()` returning `bool` and returned early in `OnAfterRenderAsync` when already detached, eliminating both the leaked subscription and the post-dispose dispatch; verified across 10 consecutive isolated runs (`50/50` passed).
- Low, patched during build verification: added `Xunit.TestContext.Current.CancellationToken` to `Task.Run` and `ManualResetEventSlim.Wait` calls in `FrontComposerShellLocationTrackingTests.cs` to satisfy `xUnit1051` under `TreatWarningsAsErrors=true`.
- Hygiene verified: all 4 DW-985 files (`FrontComposerShell.razor.cs`, `FrontComposerShellLocationTrackingTests.cs`, `deferred-work.md`, and this plan) use pure CRLF line endings with no UTF-8 BOM, no `Debugger.Launch()`, CA1707 identifier inventory matches seal unchanged (`3761` / `9f2c6bc3bcadb68710a772987deec7f5910d132e6ee8e3e90a6fb4e8ce486b26`), unrelated working-tree changes remain unstaged/untouched, and `bash eng/check-committed-files.sh --staged` passed.

## Verification

- Release build: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Repeat stress run of new regression tests (10x): `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellLocationTrackingTests` — `5/5` passed on all 10 consecutive runs (`50/50`, `0` errors, `0` failed, `0` skipped).
- Shell + AnalyzerPolicy governance tests (after staging new test file): `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellLocationTrackingTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellTests -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests` — `Total: 126, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- CA1707 inventory check: `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` — matched sealed values (`testPublicDeclarationIdentifiers: 3761`, `testInventorySha256: 9f2c6bc3bcadb68710a772987deec7f5910d132e6ee8e3e90a6fb4e8ce486b26`).
