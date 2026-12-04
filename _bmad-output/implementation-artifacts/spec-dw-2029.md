---
title: 'DW-2029 Prove fallback observes terminal reconciliation callback faults'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The existing callback-fault regression counts reads and checks propagation and disposal, but uses an inert fallback driver. It cannot catch a regression that faults the operation yet leaves the public fallback completion predicate false.

**Approach:** Exercise the production reconciler with a disconnected, tick-driven fallback loop that consumes the completion predicate. Given the fallback's first read encounters a throwing ReadFailed or Degraded callback, the driver must exit via its predicate and the caller must receive the original exception. Verify one read, one matching callback, one subscription disposal, and no read on a late confirmation. Do not change runtime code.

</frozen-after-approval>

## Implementation Notes

- Four cases cover ReadFailed and Degraded faults from an inline read and a gated asynchronous read. A single fallback tick can only finish the loop normally when the supplied completion predicate is true. The inline cases also replay a confirmation before operation-lifetime cancellation so cancellation cannot mask a missing terminal fence.
- All cases assert the original exception, one read and matching feedback, one subscription disposal, and no new reads from later confirmations. A timeout uses the test-owned linked source to cancel the operation, then drains it within a separate bound.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug -m:1` succeeded with zero warnings and errors. The resulting Debug assembly's `-class '*.FcOptimisticReconcilerTests'` run passed 42/42.
- Reproduce the negative control in a disposable net11.0 xUnit v3 console project by copying `FcOptimisticReconciler.cs`, the three freshness contract sources used by it, `DelayedReconcileSubscription.cs`, and the entire test class. Build with `dotnet build -c Release -m:1` and run the resulting assembly with `-method '*.FallbackCompletionPredicateStopsDriverAfterCallbackFault'`. Then remove only `done = true;` immediately above `completion.TrySetException(exception);` in the callback catch of the copied `TryReconcileAsync`, leaving the success flag write and exception propagation intact. Rebuild and re-run the same method. All four baseline cases passed and all four red cases failed at `stoppedThroughPredicate` after the original exception-identity assertion passed.
- The local shortcut is `run-with-temp bash artifacts/deferred-followthrough-20261204/DW-2029-mutation.sh`. Product code is unchanged.

## Review Triage Log

- Medium, patched: Both feedback faults now run after a real asynchronous read as well as an inline read.
- Medium, patched: Test-owned cancellation and a bounded drain handle timeout failures.
- Low, patched: The inline case invokes a late confirmation before cancellation and confirms it cannot trigger a second read.
- Low, patched: The spec records the exact mutation and reproduction steps.
