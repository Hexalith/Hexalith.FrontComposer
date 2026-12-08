---
title: 'Serialize badge observer completion (DW-1016)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '498faf07ff76dbda2729a08d443d770d440d05a2'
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

**Problem:** Badge count disposal may signal completion during an in-flight notification. A later subscriber can miss the admitted count or receive it after completion, and callback-initiated disposal can complete the stream before the callback returns.

**Approach:** Order terminal delivery after notifications already admitted and before any further changes. Disposal during a callback must not wait for that callback, whether invoked by it or concurrently. Preserve teardown, current scope checks, notification order and the public contract.

</frozen-after-approval>

## Implementation Notes

The change has two local touchpoints, `BadgeCountService` and its existing regression suite, and no new public API. The existing scope checks still govern publication. A brief notification gate commits the count and reserves delivery together. Neither `OnNext` nor `OnCompleted` runs under that new gate. `Dispose` retires the notifier, cancellation source and reconciliation registrations without waiting for an observer. It completes immediately when no notification is in flight. Otherwise, the publishing path drains completion after exiting the scope and initialization locks, including the outer lock held while starting a synchronous initial read.

## Review Triage Log

- Medium, patched: deferred completion initially ran inside the scope locks. The revised reentrant test runs a separate snapshot reader inside the completion callback and reproduced lock contention before the correction. Completion now drains at an outer operation exit.
- Low, patched: the original count update could write after disposal's terminal notification. Admission and the snapshot write now share the same brief gate, so completion cannot overtake the accepted write.
- Reentrant initialization registering later reconciliation lanes and arbitrary cancellation callback failures are existing teardown issues. The fix does not change registration or cancellation behavior.
- Throwing Rx observers retain the existing failure behavior. Terminal delivery now disposes the subject even when a completion callback throws. Replacing the subscription mechanism to isolate arbitrary observer exceptions is outside this item.

## Verification

- Red: Release Shell.Tests build succeeded. Native `-class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests` reported 22 passed and exactly 2 failures. Concurrent disposal observed `completed` while an observer was blocked. Reentrant disposal observed `completed` before `Dispose` returned and lost the second observer's count.
- Review red: native `-method "*Dispose_FromCountObserver_CompletesAfterNotificationAndOutsideStateLocks"` failed before moving deferred completion out of the state locks. The independent snapshot read did not finish during the terminal callback.
- Green: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore` passed with no warnings or errors. `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -namespace Hexalith.FrontComposer.Shell.Tests.Badges` passed 39 of 39 tests.
