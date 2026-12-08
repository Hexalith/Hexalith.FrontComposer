---
title: 'DW-1984 Historical lifecycle subscriber fault investigation'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '56cb0885e3d23323f51fd2863a83285976faaf9e'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The accepted Story 9.8 browser run delivered fresh rows but logged four lifecycle subscriber exceptions. The log taxonomy does not identify which subscriber failed or at which point.

**Approach:** Reproduce the historical failure with a method-only trace, isolate the cause and link it to an existing correction or make a bounded change if still needed. Preserve the accepted proof and its limitations. Protect the current off-renderer confirmation path with a regression test that checks dispatcher ownership and the order of dirty-state cleanup.

</frozen-after-approval>

## Implementation Notes

The archived evidence was recovered read-only from revision
`172a60666f4bb09f427a9719acfe5699a4bb373a` at `_bmad-output/implementation-artifacts/evidence/story-13-8/9-8-live-proof-7a573763.tar.gz`.
Its SHA-256 `43abe6796dcca77ba929ca33777b0816d249f840718f37c716268ebbfdca02bd`
matched the Story 13.8 receipt. The four Event 5740 errors contain neither a
subscriber name nor a stack trace. The archive and acceptance record are unchanged.

A disposable reproduction built accepted source revision
`7a5737630611b4d54b0180a3fa4c9c4ccd23a28c` and its pinned Builds revision
`5c3ff35c590cfae9f3a9784b75d08dd065c55cef` with the historical SDK. Temporary
instrumentation of `LifecycleStateService.InvokeSubscribers` recorded the
callback and stack method names, with no exception message or operation values.
The archived candidate’s Chromium scenario reproduced the four errors:
`CreateCounterCommandLifecycleBridge.OnLifecycleTransition` once and
`UpdateCounterCommandLifecycleBridge.OnLifecycleTransition` three times.
Each bridge dispatched `Confirmed` through Fluxor off the Blazor renderer.
The generated form’s `OnStateChanged` invoked `OnConfirmed` directly; Blazor
attempted `StateHasChanged` in `IHandleEvent.HandleEventAsync` and threw at
`Dispatcher.AssertAccess`. The exception interrupted the form’s state-change
callback after the lifecycle transition and Fluxor update. It did not prevent
separate projection catch-up; all four terminal commands completed and the
browser fresh-row proof passed even with the faults. The trace does not show
which success-handler side effects, if any, ran before the exception.

[`b3744b3e69cdcc8ccee510602544c0743acbaf06`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b3744b3e69cdcc8ccee510602544c0743acbaf06)
already corrected the generated callback: it uses the form’s `InvokeAsync`
to mark the edit context clean and then invoke `OnConfirmed`. Applying just
that change in the disposable historical reproduction removed all four faults
with the same successful browser outcome. This investigation changes no runtime
code and does not reopen G-5/E9-APP-1, DW-679, or the three Story 9.8 fallback
residuals. A scoped generated-form regression verifies that a Confirmed
transition from outside the renderer reaches its callback on the renderer
with a clean edit context, a cleared generated dirty flag, and no Event 5740.

## Plan Change Log

## Review Triage Log

- Low, patched. The test asserts both dirty flags before confirmation and both clean flags from inside the dispatcher-owned callback. Focused rerun passed.

- Low, patched. The new fact uses the repository’s three-part naming convention, and the archive recovery uses the full canonical revision.
- Medium, patched. The regression proves both dirty indicators still hold after acknowledgement, then checks them inside `OnConfirmed` so clearing either one only after callback delivery cannot pass.

## Verification

- Historical archive SHA-256 and four archived Event 5740 `Confirmed` and `InvalidOperationException` records matched the Story 13.8 receipt. No new evidence archive was added.
- Disposable historical Counter.Web Release build (`dotnet build samples/Counter/Counter.Web/Counter.Web.csproj --configuration Release -m:1 -p:MinVerVersionOverride=1.0.0`) had no warnings or errors. The candidate-era Chromium acceptance scenario passed 1/1 against the local Counter stub host, with four terminal commands and four Event 5740 entries.
- The isolated historical `InvokeAsync` control repeated the same build and browser test, also 1/1 and four terminal commands, with zero Event 5740 entries.
- The current Release Counter.Web and `specs/epic-9-fresh-row-acceptance.spec.ts --project=chromium --workers=1` passed 1/1 against the standalone Counter stub host, with four terminal commands and zero Event 5740 entries. These are app-level reproductions and do not claim new full Aspire topology evidence.
- Release Shell test project build (`dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release -m:1`) passed with 0 warnings and 0 errors. The direct xUnit runner with `-method "*Confirmation_FromBackground_CleansFormOnRenderer"` passed 1/1.
- The CA1707 comparison against `0ecd3efb604f5b258c5006dee9115c596869cbc6` detected exactly one test identifier addition. The Contracts seal is unchanged.
