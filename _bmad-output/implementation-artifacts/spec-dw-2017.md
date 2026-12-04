---
title: 'Honor optimistic fallback read cancellation'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The optimistic fallback driver supplies a cancellation token to each re-read, but the reconciler ignores it and uses only the operation lifetime. A timed-out fallback attempt can keep running, hold up other reads, and announce a result.

**Approach:** Bind each fallback attempt to both its own token and the operation lifetime while keeping confirmation and timer reads on the operation token. Canceling an attempt must not end the operation, emit feedback, or prevent a later current read.

</frozen-after-approval>

## Implementation Notes

- `FcOptimisticReconciler` links an independent fallback token with the operation lifetime for the serialized gate, reader, and freshness witness. The normal confirmation and retry callbacks keep their existing token.
- Cancellation skips feedback and leaves the operation available for a later successful read. Results from callbacks that ignore cancellation are discarded.
- The request contract documents per-attempt cancellation. The focused Shell tests cover canceled, queued, in-flight, and retried reads.
- Release build of `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj`: passed with 0 warnings and 0 errors.
- Direct Release xUnit run of `FcOptimisticReconcilerTests`: 35 passed, including 5 new cases.
- Review hardening checks both original tokens before admitting a read or emitting feedback, even if a cancellation callback temporarily delays linked-token propagation. A canceled poll also bypasses the connectivity probe.
- Review verification: Release Shell test project rebuilt with 0 warnings and 0 errors. All 52 focused reconciler and fatal-exception governance tests passed, including three added review controls.

## Review Triage Log

- High, fixed. Check both original tokens at read and feedback boundaries, with deterministic delayed-propagation regressions.
- Low, fixed. Pre-canceled fallback attempts bypass connectivity callbacks.
- Verification gap, fixed. Operation cancellation reaches an independent active read and drains it.
- Contract clarification, fixed. The public remark describes cooperative cancellation and suppression of stale results.
