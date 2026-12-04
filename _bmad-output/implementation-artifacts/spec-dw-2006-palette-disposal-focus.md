---
title: 'DW-2006 Cover palette disposal during focus setup'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** No component test proves that late browser interop completion cannot refocus the command palette after it has been removed. Reintroducing that race could steal focus from the destination that replaced the palette.

**Approach:** Render the real command palette with its focus-containment interop held pending. Dispose it through the renderer, resume the outstanding operation, and verify that no search focus is requested after teardown.

</frozen-after-approval>

## Implementation Notes

- Reused the bUnit layout fixture and the test suite’s awaitable-component pattern. The test pauses `containDialogFocus` on the real JS interop path, captures the first render task, and verifies renderer-driven disposal via `unregisterPaletteKeyFilter` before releasing the pause.
- The test awaits the captured first render before asserting that `focusElement` was never invoked. No product code or browser behavior changed.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug -m:1` passed with zero warnings and errors. Native xUnit passed the focused regression and all 24 cases in `FcCommandPaletteTests`.
- An isolated Debug compile redirected outputs to the disposable workspace and replaced only the palette compile input with a copy lacking the pre-focus disposal guard. The focused case failed because it recorded one `focusElement` call instead of zero. The normal compile inputs were unchanged.
- Independent review found that an unset bUnit invocation could time out before the test releases it. The focus module is now held by an explicit test-owned completion source. The runtime forwards all calls except that module’s import to bUnit, and the test checks that the first render remains pending after teardown before releasing it in `finally`.
- The final Debug build and all 24 palette cases passed after the review change. No analyzer was suppressed.

## Review Triage Log

- Medium, patched — replace the automatic bUnit invocation deadline with a test-controlled focus-module gate. The fake forwards every other interop call to bUnit, and test cleanup releases the gate even on failure.
