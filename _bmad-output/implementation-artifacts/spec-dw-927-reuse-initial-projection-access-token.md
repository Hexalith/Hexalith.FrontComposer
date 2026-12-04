---
title: 'Reuse the first projection handshake access token (DW-927)'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A required-auth projection subscription fetches a bearer during preflight and then makes a second provider call for the first transport request of the same start attempt.

**Approach:** Hand the validated token to the first transport callback of that attempt only. An absent, empty, or canceled token still prevents startup. Later callbacks, including reconnects, use the existing circuit-bound provider, and an interrupted start cannot leave a token available for any later attempt.

</frozen-after-approval>

## Implementation Notes

- The first callback during an explicit subscription start consumes the preflight token once. A cleared holder prevents flowed execution contexts from retaining an unused token after the start. Optional authentication, closed-connection recovery, automatic reconnect, and group revalidation keep their existing provider paths.
- The production SignalR test observes the actual `negotiate` request and the provider invocation count. The other tests cover follow-up callbacks, cancellation at preflight and during startup, a fresh retry with a delayed callback from the previous attempt, and circuit-bound token rotation and revocation.
- Isolated Debug build of `Hexalith.FrontComposer.Shell.Tests` with `-m:1 --artifacts-path "$TMPDIR/dw-927"` succeeded with zero warnings or errors. Direct xUnit execution passed `ProjectionSubscriptionServiceTests` (51), `SignalRProjectionHubConnectionFactoryTests` (15), and `FrontComposerCredentialIsolationTests` (21).
- The repository-wide `AnalyzerPolicy_IdentifierInventory_MatchesSeal` lane reports 3,683 declarations against the recorded 3,676. The tracked scanner returned the same declaration set and hash for the current inputs and the pre-task commit `ac99cea879785a9d7a35210ea95d17aca1775a4d` in a disposable checkout, so this change does not add to that pre-existing drift.

## Review Triage Log

- Medium, patched. SignalR's callback gets no cancellation token. The active handoff now checks the explicit start token even if the SDK supplies `CancellationToken.None`, and a regression exercises cancellation after startup begins.
- Medium, patched. The pre-canceled test only covered waiting for the subscription gate. The revised test cancels from inside the token provider and proves no transport start occurs even if the provider returns a bearer.
- Medium, patched. The prior failure test did not cover another start. The new retry test completes a successful start and join while proving its bearer cannot be consumed by the earlier attempt's delayed callback.
- Medium, patched. A configured delegate alone did not exercise the captured circuit resolver. The circuit test consumes the startup token, removes the ambient circuit context, rotates the original session's token, and verifies reconnect both reads the rotated token and rejects revocation.
