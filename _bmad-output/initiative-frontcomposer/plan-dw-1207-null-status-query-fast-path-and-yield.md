---
title: 'Fast-path NullPendingCommandStatusQuery with cooperative yielding in PendingCommandPollingCoordinator (DW-1207)'
type: fix
ticket: 'DW-1207'
created: '2026-12-13'
status: built
baseline_revision: '07676eec4d51dcf4930c3f82cf7ca9514586b37c'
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

**Problem:** When `PendingCommandPollingCoordinator` runs with the default standalone `NullPendingCommandStatusQuery` and a large `MaxPendingCommandPollingPerTick` (up to `1000`), `PollOnceAsync` executes `pending.Select(PollEntryAsync)` synchronously without yielding while still invoking `QueryBeforeDeadlineAsync` on every non-expired entry — allocating up to 1,000 linked `CancellationTokenSource` instances, 1,000 `TimeProvider` `WaitAsync` timers, and 1,000 `CompleteQueryCleanupAsync`/`ContinueWith` pipelines per tick only to receive a guaranteed `null` no-op (DW-1207).

**Approach:** Add a dedicated private fast path for `NullPendingCommandStatusQuery` inside `PendingCommandPollingCoordinator` without altering any public API or custom `IPendingCommandStatusQuery` behavior:
1. Short-circuit `pending.Length == 0` immediately after `ReservePendingEntries(budget)`.
2. When `_statusQuery is NullPendingCommandStatusQuery` (a `sealed` type), route reserved entries to `PollNullQueryEntriesAsync`, which preserves `IsCurrentPending`, fair-polling rotation (`MoveAttemptedEntryToBack`), cancellation checks, `_queriesInFlight` ownership cleanup in `finally`, and deadline expiration (`TryResolveExpiredEntry` shared with `PollOwnedEntryAsync`) while completely bypassing `QueryBeforeDeadlineAsync`.
3. Yield cooperatively via `await Task.Yield()` after every `NullQueryYieldBatchSize` (`64`) inspected entries whenever more entries remain, re-checking `cancellationToken.ThrowIfCancellationRequested()` before each entry and immediately after resumption.
4. Release all reserved entries from `_queriesInFlight` atomically in a single `finally` block under `_queryGate` so pre-cancellation, mid-tick cancellation, or resolution faults never leak in-flight ownership.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` (zero public API changes):
  - Added `private const int NullQueryYieldBatchSize = 64;`.
  - Updated `PollOnceAsync` to return `processed` immediately when `pending.Length == 0` and dispatch to `PollNullQueryEntriesAsync` when `_statusQuery is NullPendingCommandStatusQuery`.
  - Added `PollNullQueryEntriesAsync` to iterate reserved entries with cancellation checks, `IsCurrentPending`, `MoveAttemptedEntryToBack`, `TryResolveExpiredEntry`, periodic `await Task.Yield()` every 64 entries when more remain, and guaranteed `_queriesInFlight.ExceptWith(pending)` release in `finally`.
  - Extracted shared `private bool TryResolveExpiredEntry(PendingCommandEntry, out int)` used by both `PollOwnedEntryAsync` and `PollNullQueryEntriesAsync` to keep deadline expiry semantics identical.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/PendingCommands/PendingCommandPollingCoordinatorTests.cs`:
  - Added 4 focused regression tests plus private `CreateDeterministicUlid` and `QueuedSynchronizationContext` helpers:
    - `PollOnce_NullStatusQueryWithLargeBacklog_YieldsCooperativelyWithoutSchedulingQueryTimers`
    - `PollOnce_NullStatusQueryWithBacklogExceedingCap_PreservesFairRotationAndExpiresTimedOutEntries`
    - `PollOnce_NullStatusQueryPreCanceled_ThrowsWithoutRotatingOrLeakingOwnership`
    - `PollOnce_NullStatusQueryCanceledMidTick_LeavesRemainingEntriesUntouchedAndReleasesOwnership`

## Review Triage Log

- Self-review verified:
  1. Zero public or internal API surface changes (`NullQueryYieldBatchSize`, `PollNullQueryEntriesAsync`, and `TryResolveExpiredEntry` are all `private`).
  2. `_queriesInFlight` ownership is disjoint across concurrent ticks via `ReservePendingEntries`; `PollNullQueryEntriesAsync` releases all reserved entries in `finally` via `_queriesInFlight.ExceptWith(pending)` under `_queryGate`, preventing ownership leaks on pre-cancellation, mid-tick cancellation, or exceptions.
  3. Fair-polling order (`_pollingOrder`) matches the non-null path: attempted entries rotate to the back via `MoveAttemptedEntryToBack`, while unattempted entries after mid-tick cancellation stay at the front for the next tick.
  4. `NullPendingCommandStatusQuery` is `sealed`, so `_statusQuery is NullPendingCommandStatusQuery` cannot bypass a subclass override; custom and `EventStorePendingCommandStatusQuery` providers keep their exact `QueryBeforeDeadlineAsync` and `Task.WhenAll` behavior.
  5. Pure CRLF line endings, zero UTF-8 BOMs, Allman braces, and `0 Warning(s), 0 Error(s)` in Release.
  6. Note for coordinator: 4 new underscore-named test methods (`Subject_Scenario_Expectation`) were added to `PendingCommandPollingCoordinatorTests.cs`; re-seal `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` after staging in the coordinating commit.

## Verification

- `DiffEngine_Disabled=true dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandPollingCoordinatorTests`: `43/43` passed (`0` errors, `0` failed, `0` skipped, `0.555s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandPollingCoordinatorTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.PendingCommands.PendingCommandPollingDriverTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStorePendingCommandStatusQueryTests -class Hexalith.FrontComposer.Shell.Tests.Components.EventStore.FcPendingCommandSummaryTests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandStateServiceTests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandOutcomeResolverTests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandRegistrationTests -class Hexalith.FrontComposer.Shell.Tests.State.PendingCommands.PendingCommandPublicCompatibilityTests -class Hexalith.FrontComposer.Shell.Tests.Governance.PendingStatusReopenGovernanceTests`: `227/227` passed (`0` errors, `0` failed, `0` skipped, `0.792s`).
