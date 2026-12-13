---
title: 'Cancel SignalR accessTokenProvider on hub connection disposal (DW-979)'
type: fix
ticket: 'DW-979'
created: '2026-12-13'
status: built
baseline_revision: 'aceec70c62d152482e20071bec08716f15fd380e'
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

**Problem:** `SignalRProjectionHubConnectionFactory.Create` wrapped `accessTokenProvider` with `CancellationToken.None`, so an in-flight token acquisition could not be canceled when the `IProjectionHubConnection` was disposed on navigation or Blazor circuit teardown (DW-979).

**Approach:** Bind `accessTokenProvider` to a connection-scoped `CancellationTokenSource` owned by `SignalRProjectionHubConnection` without changing any public API:
1. Allocate a connection-scoped `CancellationTokenSource` in `SignalRProjectionHubConnectionFactory.Create` when `accessTokenProvider` is non-null, capture `CancellationToken connectionToken = connectionCts.Token` once up front, pass `connectionToken` into `accessTokenProvider(connectionToken)`, and transfer ownership of `connectionCts` to `SignalRProjectionHubConnection` inside a `try/finally` block so any exception during `WithUrl`, `WithAutomaticReconnect`, `_configurationObserver?.Invoke`, or `Build` disposes the `CancellationTokenSource` cleanly.
2. Guard `SignalRProjectionHubConnection.DisposeAsync()` idempotently with `Interlocked.Exchange(ref _disposed, 1) != 0`, cancel `_connectionCts` via `await _connectionCts.CancelAsync().ConfigureAwait(false)` before `await _connection.DisposeAsync().ConfigureAwait(false)`, and wrap `_connection.DisposeAsync()` and `_connectionCts?.Dispose()` in nested `try/finally` blocks so both are always cleaned up even if cancellation callbacks throw.
3. Keep `StopAsync` unchanged so a stopped SignalR connection can still be restarted before disposal, and rely on the captured `CancellationToken` struct so any late `AccessTokenProvider` callback after disposal observes `IsCancellationRequested == true` instead of throwing `ObjectDisposedException`.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/SignalRProjectionHubConnectionFactory.cs` (`internal sealed class`, zero public API changes):
  - Updated `Create(Uri, Func<CancellationToken, ValueTask<string?>>?)` to allocate a connection-scoped `CancellationTokenSource` when `accessTokenProvider is not null`, capture `connectionToken = connectionCts.Token` up front, pass `connectionToken` to `accessTokenProvider`, transfer ownership to `SignalRProjectionHubConnection`, and dispose `connectionCts` in `finally` on failure paths before transfer.
  - Updated nested `SignalRProjectionHubConnection` to accept and own `CancellationTokenSource? connectionCts`, guard `DisposeAsync()` idempotently with `Interlocked.Exchange(ref _disposed, 1)`, cancel via `await _connectionCts.CancelAsync().ConfigureAwait(false)` prior to `await _connection.DisposeAsync().ConfigureAwait(false)`, and unconditionally dispose `_connection` and `_connectionCts` via nested `try/finally`.
  - Left `StopAsync` unchanged so stopped connections retain a live token until disposed.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/SignalRProjectionHubConnectionFactoryTests.cs`:
  - Added 6 focused regression tests covering cancellable token handoff and `StopAsync` non-cancellation (`Create_WithAccessTokenProvider_PassesCancellableTokenNotCanceledByStopAsync`), in-flight cancellation on disposal (`DisposeAsync_WithInFlightAccessTokenProvider_CancelsTokenAndCompletesCleanly`), post-disposal callback safety without `ObjectDisposedException` (`AccessTokenProvider_InvokedAfterDisposeAsync_PassesAlreadyCanceledTokenWithoutObjectDisposedException`), idempotent double disposal (`DisposeAsync_CalledTwice_IsIdempotentAndDoesNotThrow`), exception-path CTS disposal (`Create_WhenConfigurationObserverThrows_PropagatesExceptionAndDisposesCancellationSource`), and null URI exception preservation (`Create_WithNullHubUri_ThrowsArgumentNullException`).

## Review Triage Log

- Self-review verified:
  1. `SignalRProjectionHubConnectionFactory` and `SignalRProjectionHubConnection` are `internal`/`private`; zero public API or shipped-baseline changes.
  2. Exception-safe ownership transfer in `Create` passes Roslyn `CA2000` (`AnalysisMode=Recommended` + `TreatWarningsAsErrors=true`) with 0 warnings and disposes `connectionCts` on any pre-transfer failure (verified directly via `ObjectDisposedException` on `observedToken.WaitHandle`).
  3. `DisposeAsync()` cancels before disposing `_connection`, tolerates double disposal without `ObjectDisposedException`, isolates `_connection.DisposeAsync()` and `_connectionCts?.Dispose()` in nested `try/finally` blocks, and leaves `StopAsync` free to support reconnect/restart lifecycles.
  4. Capturing `CancellationToken connectionToken = connectionCts.Token` once up front avoids `ObjectDisposedException` if SignalR invokes the delegate after `_connectionCts.Dispose()`.
  5. Note for coordinator: 6 new underscore-named test methods (`Subject_Scenario_Expectation`) were added to `SignalRProjectionHubConnectionFactoryTests.cs`; re-seal `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` after staging in the coordinating commit.

## Verification

- `DiffEngine_Disabled=true dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.SignalRProjectionHubConnectionFactoryTests`: `21/21` passed (`0` errors, `0` failed, `0` skipped, `0.205s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.SignalRProjectionHubConnectionFactoryTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.ProjectionSubscriptionServiceTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.FaultInjection.FaultInjectingProjectionHubConnectionTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.FaultInjection.ProjectionSubscriptionServiceFaultTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `128/128` passed (`0` errors, `0` failed, `0` skipped, `14.542s`).
