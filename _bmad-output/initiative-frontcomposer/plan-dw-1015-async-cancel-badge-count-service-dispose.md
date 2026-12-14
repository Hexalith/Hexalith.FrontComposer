---
title: 'Use asynchronous cancellation in BadgeCountService.DisposeAsync (DW-1015)'
type: bugfix
ticket: 'DW-1015'
created: '2026-12-14'
status: built
baseline_revision: '0173d02f2fb8a1f273c561b6519286b0d45e8015'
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

**Problem:** `BadgeCountService.DisposeAsync()` previously delegated directly to synchronous `Dispose()` and returned `ValueTask.CompletedTask`. Calling synchronous `_lifetimeCts.Cancel()` from an async disposal path executes registered cancellation callbacks synchronously on the caller's thread (potentially blocking a Blazor circuit or synchronization context), and a throwing cancellation callback skipped cleanup of `_lifetimeCts`, `_reconciliationRegistrations`, `_unresolvedTypes`, `_catalogLookup`, and `_subject`.

**Approach:** Implement a genuine asynchronous disposal path in `BadgeCountService.DisposeAsync()` that claims idempotent disposal via `Interlocked.Exchange(ref _disposedFlag, 1)`, unsubscribes `_notifier?.ProjectionChanged -= OnProjectionChanged`, cancels `_lifetimeCts` asynchronously via `await _lifetimeCts.CancelAsync().ConfigureAwait(false)` (handling `ObjectDisposedException`), and runs shared resource teardown (`DisposeResources()`) inside a `finally` block so `_lifetimeCts`, `_reconciliationRegistrations`, `_unresolvedTypes`, `_catalogLookup`, and `_subject` completion/disposal always finish even if a cancellation callback throws. Preserve synchronous `Dispose()` sharing `DisposeResources()`, preserve DW-1016 observer completion serialization, capture `_lifetimeToken = _lifetimeCts.Token` up front to avoid post-dispose `ObjectDisposedException` on token reads, and add deterministic regression tests. Keep `Hexalith.FrontComposer.Shell.csproj` and `System.Reactive` untouched (DW-1601).

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` (`public sealed class`, zero public API changes; no `GC.SuppressFinalize(this)` required on a sealed class with no finalizer):
  - Captured `private readonly CancellationToken _lifetimeToken` from `_lifetimeCts.Token` in the constructor and used `_lifetimeToken` in `InitializeCoreAsync` and `OnProjectionChanged` so late reads after `_lifetimeCts.Dispose()` observe a canceled token instead of throwing `ObjectDisposedException`.
  - Replaced `DisposeAsync()` stub with `public async ValueTask DisposeAsync()` that claims `Interlocked.Exchange(ref _disposedFlag, 1) != 0`, unsubscribes `_notifier`, awaits `_lifetimeCts.CancelAsync().ConfigureAwait(false)` (catching `ObjectDisposedException`), and runs `DisposeResources()` in `finally`.
  - Updated `Dispose()` to share `DisposeResources()` in `finally` around `_lifetimeCts.Cancel()` (catching `ObjectDisposedException`), preserving synchronous caller semantics while ensuring cleanup finishes if a callback throws.
  - Extracted `DisposeResources()` to dispose `_lifetimeCts` and all `_reconciliationRegistrations`, and in an inner `finally` block clear `_reconciliationRegistrations`, clear/trim `_unresolvedTypes` under `_unresolvedSync`, clear `_catalogLookup` under `_catalogLookupSync`, and preserve DW-1016 deferred completion under `_notificationGate` (`_completionPending = true` when `_notificationDepth != 0`, otherwise `CompleteNotifications()`).
- `tests/Hexalith.FrontComposer.Shell.Tests/Badges/BadgeCountServiceTests.cs` (all new test methods PascalCase without underscores to keep the CA1707 identifier inventory unchanged):
  - `DisposeAsyncCancelsInFlightRefreshAsynchronouslyAndTearsDownResources`: verifies `DisposeAsync()` returns an incomplete `ValueTask` while a cancellation callback is blocked (proving genuine `CancelAsync()` rather than blocking synchronous `Cancel()`), completes teardown once released, disposes lane registrations, clears unresolved types, unsubscribes from notifier, and completes observers once with no error.
  - `DisposeAsyncAndDisposeInterleavingsAreIdempotentAndCompleteObserverOnce`: covers repeated `DisposeAsync`, `DisposeAsync` -> `Dispose`, `Dispose` -> `DisposeAsync`, and 8 concurrent mixed `DisposeAsync`/`Dispose` callers racing behind a `ManualResetEventSlim` start gate; verifies zero exceptions, single `onCompleted`, and single lane registration disposal.
  - `DisposeAsyncCompletesTeardownWhenCancellationCallbackThrows`: verifies that when a cancellation callback throws `InvalidOperationException`, `DisposeAsync()` propagates the fault while its `finally` teardown still disposes `_lifetimeCts` and lane registrations, clears unresolved types, completes/disposes `_subject` once without `onError`, and leaves subsequent disposal idempotent.
  - `DisposeAsyncDuringCountNotificationCompletesAfterEveryObserverReceivesCount`: verifies DW-1016 observer completion serialization holds under `DisposeAsync()` when an observer is blocked inside `OnNext`.

## Review Triage Log

- Self-review verified:
  1. No public API changes; `Hexalith.FrontComposer.Shell.csproj` and `System.Reactive` untouched (DW-1601 remains separate).
  2. DW-1016 interleavings checked across all orderings of `OnNext` completion vs `DisposeAsync()` awaiting `CancelAsync()`: because `_disposedFlag = 1` is set before `CancelAsync()`, no new `PublishCountChanged` can be admitted once async disposal begins, and `_notificationGate` serializes `_notificationDepth` / `_completionPending` so `CompleteNotifications()` runs strictly once after all admitted notifications finish.
  3. Build-time fix: renamed the discarded lambda parameter in `DisposeAsyncCancelsInFlightRefreshAsynchronouslyAndTearsDownResources` from `(_, ct)` to `(projectionType, ct)` so `_ = Interlocked.Increment(...)` did not collide with lambda parameter `_`.
  4. Hygiene verified: all 4 DW-1015 files use pure CRLF line endings with no UTF-8 BOM, no `Debugger.Launch()`, CA1707 identifier inventory matches the ledger unchanged (`3767` / `e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`), unrelated working-tree changes remain untouched/unstaged, and `bash eng/check-committed-files.sh --staged` passed.

## Verification

- Release build: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-restore` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Badges namespace tests: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -namespace Hexalith.FrontComposer.Shell.Tests.Badges -notrait Category=GovernanceBuild` — `Total: 52, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- AnalyzerPolicy governance tests: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests -notrait Category=GovernanceBuild` — `Total: 62, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- Repeat stress run (10x): `BadgeCountServiceTests` — `37/37` passed on all 10 consecutive runs (`370/370`, `0` errors, `0` failed, `0` skipped).
- Downstream consumer tests (`CapabilityDiscoveryEffectsScopeTests`, `ScopeBoundaryServiceTests`, `ThemeEffectsTests`): `Total: 35, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- CA1707 inventory check: `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` — matched sealed values (`testPublicDeclarationIdentifiers: 3767`, `testInventorySha256: e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`).
