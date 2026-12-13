---
title: 'Close reconciliation startup disposal race (DW-1190 follow-up)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '12b43ebf406bfca4139d2f7097a252f2cf427a10'
route: full
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'CONTRIBUTING.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** DW-1190 silenced the `Idle` notification on disposal of an active reconciliation pass, but `Dispose()` can still overtake `ReconcileAsync` before `Reconciling` is published (before `lock (_sync)`, between epoch allocation and `_state.Start(epoch)`, inside `ReconnectionReconciliationStateService.Start` before `_publisher.Apply`, or before `SnapshotPublisher` delivers a reserved snapshot). When that happens, the coordinator can publish a late `Reconciling` notification, strand state in `Reconciling`, hit `ObjectDisposedException` on a disposed CTS, or start a refresh after disposal.

**Approach:** Synchronize coordinator disposal with epoch allocation, gate built-in `Start` publication under the publisher lock, cancel queued undelivered reservations on disposal reset, and short-circuit `ReconcileAsync` before starting a refresh when disposal or supersession overtakes startup.

**Success signal:** A deterministic regression that holds startup before `Reconciling` is published, disposes the coordinator, and releases startup verifies that state remains `Idle`, subscribers receive no late `Reconciling` notification, no refresh starts, and all focused Release reconciliation and snapshot publisher tests pass.

## Boundaries & Constraints

**Always:**
- Keep `IReconnectionReconciliationState`, `ReconnectionReconciliationStateService`, and `ReconnectionReconciliationCoordinator` public APIs unchanged (no new public members or breaking signatures).
- Preserve ordinary `Reset()` / `Reset(expectedEpoch)` subscriber notifications and same-epoch restart behavior.
- Preserve custom `IReconnectionReconciliationState` compatibility (including `LegacyReconciliationState`, which receives `Reset()` on disposal).
- Preserve cancellation of an active pass on `Dispose()`, post-dispose `ObjectDisposedException`, and superseded-epoch isolation.
- Never block `Dispose()` waiting for a paused startup call to resume (must remain deadlock-free when disposed synchronously while startup is held).

**Never:**
- Do not modify `PublicAPI.*.txt` baselines or add public members to `IReconnectionReconciliationState`.
- Do not brick `ReconnectionReconciliationStateService` permanently after `ResetForDisposal()` (it intentionally does not implement `IDisposable`).
- Do not skip or weaken existing tests, and do not touch the deferred Debug Aspire AppHost item.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R1 | Disposal overtakes `ReconcileAsync` inside `Start` before publication | Startup held at `HeldReconciliationTimeProvider.GetUtcNow()` inside `Start(1)`; `Dispose()` runs; startup released | `Current.Status == Idle`, zero subscriber notifications, zero refresh scheduler calls, returns `Empty` | No exception; linked CTS disposed cleanly |
| R2 | Disposal overtakes `ReconcileAsync` before `_state.Start` (built-in and custom state) | Active pass 1 cancelled by pass 2; `Dispose()` fires before pass 2 calls `_state.Start(2)` | Pass 2 skips `_state.Start(2)` and refresh scheduler, returns `Empty`, state stays `Idle` | No exception; linked CTS disposed cleanly |
| R3 | Disposal overtakes `Apply` after lock release before delivery | `SnapshotPublisher.Apply` held in `prepareDelivery`; `ApplySilently(..., clearPendingDeliveries: true)` runs; `deliver()` released | `Current` reflects silent reset; zero subscriber notifications delivered for the superseded reservation | No exception; subsequent `Publish` still delivers normally |
| R4 | Active pass disposal (built-in and legacy state) | Pass 1 blocked inside `TriggerReconciliationOnceAsync`; `Dispose()` runs | Pass 1 token cancelled, returns `Empty`, `Current == Idle`; built-in emits only `[Reconciling]`, legacy emits `[Reconciling, Idle]` | No `ObjectDisposedException` from prematurely disposed linked CTS |
| R5 | Ordinary `Reset()` and post-dispose `ReconcileAsync` | Normal `state.Reset(expectedEpoch)` or `sut.ReconcileAsync()` called after `Dispose()` | Ordinary `Reset` still notifies subscribers and allows same-epoch restart; post-dispose `ReconcileAsync` throws `ObjectDisposedException` | Exact `ObjectDisposedException(nameof(ReconnectionReconciliationCoordinator))` |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs` -- Owns `_sync`, `_disposed`, `_activeCts`, `_latestEpoch`, `ReconcileAsync` (L53-268), `Dispose` (L285-323), `IsCurrent` (L325-329), `DisposeCompletedCts` (L356-364), `ThrowIfDisposed` (L366-374). Reuse `IsCurrent(epoch)` and `DisposeCompletedCts(linked)`; keep `IReconnectionReconciliationCoordinator` untouched.
- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationStateService.cs` -- Owns `Start(long epoch)` (L35-44), `Reset(long?)` (L69), `ResetForDisposal()` (L72), and `Reset(long?, bool)` (L74-95). Add internal `Start(long epoch, Func<bool>? canStart)` checking `canStart` under `_publisher`'s lock, and pass `clearPendingDeliveries: true` from `ResetForDisposal()`.
- `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs` -- Internal shared publisher; owns `Apply` (L91-116), `ApplySilently` (L120-125), `CompleteDelivery` (L138-159), and `_pendingDeliveries` queue (L28). Extend `ApplySilently` with `bool clearPendingDeliveries = false` to suppress and clear queued undelivered reservations under `_sync`.
- `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/IReconnectionReconciliationState.cs` -- Public contract; do NOT modify.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinatorTests.cs` -- Existing reconciliation coordinator and state tests (`HeldReconciliationTimeProvider`, `LegacyReconciliationState`, `BlockingScheduler`, `TestScheduler`). Add deterministic startup-race regression tests here.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/ReconnectionReconciliation/HeldReconciliationTimeProvider.cs` -- Existing deterministic clock pause helper for holding `Start(epoch)` before `_publisher.Apply`; reuse directly.
- `tests/Hexalith.FrontComposer.Shell.Tests/Services/SnapshotPublisherTests.cs` -- Existing publisher unit tests; add deterministic `ApplySilently` pending-delivery suppression test here.

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs` -- Extend `ApplySilently` with `bool clearPendingDeliveries = false` so disposal resets mark every queued undelivered `SnapshotDelivery<T>` as `Handlers = []`, `Context = null`, `Ready = true` and clear `_pendingDeliveries` under `_sync` -- prevents a `Start` reservation from draining a late `Reconciling` notification after silent disposal reset.
- [x] `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationStateService.cs` -- Add `internal void Start(long epoch, Func<bool>? canStart)` delegating from public `Start(long epoch)` and evaluating `canStart` inside `_publisher.Apply` under the publisher lock; update `ResetForDisposal()` to call `_publisher.ApplySilently(TransitionToIdle, clearPendingDeliveries: true)` -- closes the pre-publication startup boundary without blocking `Dispose()` or permanently bricking the state service.
- [x] `src/Hexalith.FrontComposer.Shell/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs` -- Set `_disposed = 1` under `_sync` in `Dispose()` and cancel (without prematurely disposing) `toCancel`; re-check `ThrowIfDisposed()` inside `lock (_sync)` in `ReconcileAsync`; wrap post-allocation body in `try { ... } finally { DisposeCompletedCts(linked); }`; check `!IsCurrent(epoch)` before `_state.Start`, after `_state.Start`, and before `TriggerReconciliationOnceAsync`; call `builtInState.Start(epoch, () => IsCurrent(epoch))` for built-in state; defensively reset stranded custom state if `_disposed != 0` right after custom `_state.Start` -- seals every startup boundary and eliminates CTS `ObjectDisposedException` races.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/ReconnectionReconciliation/ReconnectionReconciliationCoordinatorTests.cs` and `tests/Hexalith.FrontComposer.Shell.Tests/Services/SnapshotPublisherTests.cs` -- Add deterministic regressions covering R1, R2 (built-in and legacy custom state), and R3, reproducing R1 red before the fix when practical -- verifies every boundary in the matrix without timing flakiness.
- [x] `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` -- Verify CA1707 identifier inventory with `eng/analyzer-identifier-inventory` and update only if new underscore-containing test identifiers change the seal -- keeps repository governance green.

**Acceptance Criteria:**
- AC1: WHEN `Dispose()` overtakes `ReconcileAsync` while startup is held before `Reconciling` is published, releasing startup shall leave `Current.Status` at `Idle`, deliver zero `Reconciling` notifications to subscribers, invoke zero refresh scheduler calls, and return `ProjectionReconciliationRefreshResult.Empty`.
- AC2: WHEN `Dispose()` overtakes `ReconcileAsync` after epoch allocation and before `_state.Start(epoch)` (for both built-in and custom `IReconnectionReconciliationState`), the coordinator shall skip `_state.Start`, skip the refresh scheduler, leave state `Idle`, and return `Empty`.
- AC3: WHEN `ApplySilently(..., clearPendingDeliveries: true)` runs while an earlier `Apply` delivery is pending before fan-out, releasing that delivery shall emit zero subscriber notifications while preserving subsequent `Publish` deliveries.
- AC4: WHEN ordinary `Reset()` is called outside disposal, subscribers shall still receive the `Idle` notification and same-epoch restart shall continue to work; WHEN `Dispose()` runs during an active pass, the active pass token shall be cancelled and custom `IReconnectionReconciliationState` shall still receive `Reset()`.

## Implementation Notes

- Reproduced R1 red (`DisposeDuringHeldStartLeavesStateIdleWithoutNotificationOrRefresh` left `Current.Status == Reconciling` before the fix).
- Implemented coordinator disposal synchronization (`_sync` + single-owner CTS disposal), publisher-lock `Start(epoch, canStart)`, silent disposal queue/generation suppression (`SnapshotDelivery.Generation` + `SnapshotPublisher._silentResetGeneration`), and deterministic regressions across `ReconnectionReconciliationCoordinatorTests` and `SnapshotPublisherTests`.
- Release build: 0 warnings, 0 errors; focused suites: 51/51 passed (0.618s); CA1707 identifier inventory unchanged (`3714` / `05b2885ae0d7f15abb8bb03055a31f3f79be1d13c70a60c2a25adfadabe626af`).

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — Verdicts: 0 high, 1 medium, 1 low, 1 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence |
|---|----------|---------|-------|----------|
| 1 | `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs:124-136, 186-226` | `medium` | `patch` | Verified: `Drain()` dequeues `delivery` under `_sync` (`L198`) and releases `_sync` before `DeliverCaptured` invokes subscriber callbacks (`L221-226`). If `ApplySilently(..., clearPendingDeliveries: true)` runs in that window, `_pendingDeliveries` is already empty and `DeliverCaptured` still delivers the late `Reconciling` notification after disposal returned. Fix by tracking a silent-reset generation incremented under `_sync` on `clearPendingDeliveries` and aborting `DeliverCaptured` when `delivery.Generation` is stale, with a deterministic test in `SnapshotPublisherTests.cs`. |
| 2 | `_bmad-output/initiative-frontcomposer/deferred-work.md:9602-9604` | `false` | rejected | Disproved: `.agents/skills/bmad-loop-sweep/deferred-work-format.md:13-18` explicitly defines flat `- source_plan:` entries as the attended `bmad-build` format (mandated by `step-01-clarify-and-route.md`), normalized later by `bmad-loop sweep --migrate`. |
| 3 | `SnapshotPublisher.cs:124-136`, `ReconnectionReconciliationStateService.cs:43-58`, `ReconnectionReconciliationCoordinator.cs:69-129, 326-343`, `SnapshotPublisherTests.cs:237-280` | `low` | `patch` | Verified: `.editorconfig:52` (`csharp_new_line_before_open_brace = all:warning`) and `hexalith-llm-instructions.md:172` require Allman braces on newly added C# blocks/methods. Direct formatting correction with zero added complexity. |

## Design Notes

- **Lock order is strictly acyclic:** `Start(epoch, () => IsCurrent(epoch))` acquires `SnapshotPublisher._sync` then `Coordinator._sync`. `Dispose()` acquires and releases `Coordinator._sync` before calling `builtInState.ResetForDisposal()`, which acquires `SnapshotPublisher._sync`. `ReconcileAsync` never holds `Coordinator._sync` while calling `_state`. Thus `Dispose()` never blocks on a held `Start`.
- **Single-owner CTS disposal:** `ReconcileAsync` allocates `linked` and always disposes it in `finally { DisposeCompletedCts(linked); }`. `Dispose()` detaches and cancels `_activeCts` (matching supersession's `previous.Cancel()`), preventing `ObjectDisposedException` when `ReconcileAsync` accesses `linked.Token` concurrently with disposal.
- **Test naming:** Use PascalCase test names without underscores in `ReconnectionReconciliationCoordinatorTests.cs` (consistent with recent tests there) and verify `eng/analyzer-identifier-inventory` so the CA1707 seal stays exact.

## Verification

**Commands:**
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release` -- expected: 0 warnings, 0 errors.
- `run-with-temp env DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.State.ReconnectionReconciliation.ReconnectionReconciliationCoordinatorTests -class Hexalith.FrontComposer.Shell.Tests.State.ReconnectionReconciliation.ReconnectReconcileStatusIntegrationTests -class Hexalith.FrontComposer.Shell.Tests.State.ReconnectionReconciliation.ReconciliationSweepReducersTests -class Hexalith.FrontComposer.Shell.Tests.Services.SnapshotPublisherTests -class Hexalith.FrontComposer.Shell.Tests.Services.SnapshotPublisherOwnerLoggingTests` -- expected: all tests pass, 0 failed.
- `run-with-temp dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` -- expected: matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` (or update ledger if an underscore test identifier is added).
- Commit message validation via the repository's pinned commitlint / `python3 references/Hexalith.Builds/check.py` before committing.
