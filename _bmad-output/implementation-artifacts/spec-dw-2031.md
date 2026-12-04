---
title: 'Preserve a Start over reload after another form guard vetoes'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An unrelated dirty form can correctly veto Start over, but its Leave anyway button retries the URL as ordinary navigation. The owning dirty form can then stop it, and even an unguarded retry can lose the document reload.

**Approach:** Bind an unrelated guard's confirmation to the exact framework-owned restart. Reissue the original fragment-free route and query as a forced reload, with a new one-use marker and only the owner and explicitly approved guards allowed to yield. Stay, later navigation, and changed edit state must not transfer approval. Leave ordinary navigation options alone because Blazor does not expose them to the guard.

</frozen-after-approval>

## Implementation Notes

- The form guard retains restart state only when the callback matches the actual framework request, navigation manager, source and destination, and opaque marker. Leave anyway reissues the exact fragment-free target and forced reload with a fresh marker. Approvals belong to a guard instance and edit revision. A wrapper snapshots its live matching guard profiles before callbacks, and every retry keeps the original owner’s snapshot. An owner that edits or rebinds while another guard is prompting must confirm again.
- Each veto gives only its guard the right to continue. A different observed navigation, Stay, rebinding the form, or disposal invalidates the pending restart. A vetoed marker cannot bypass the guards when replayed, even from a callback that inherited the vetoed restart’s execution context. The stock location-changing callback does not expose arbitrary navigation options, so ordinary navigation is unchanged.
- The Release Shell.Tests build with the five new test cases and original production sources passed with zero warnings and errors. The new tests reproduced four failures before the fix, while Stay already passed.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` passed with zero warnings and errors. The direct Release test runner via `run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class '*FcLifecycle*' -class '*FcFormAbandonmentGuardTests'` passed 141/141. This covers both guard registration orders and component compositions, asynchronous delivery, fragment removal and escaped query preservation, repeated vetoes, owner edits and rebinding, edits after approval on unrelated forms, Stay, competing navigation, and marker replay.

## Review Triage Log

- High, patched: Owner consent is snapshotted before any veto, so edits or a rebound model require fresh consent even when another guard runs first.
- Medium, patched: Tests cover both wrapper arrangements, callback orders and an inherited replay after a Shell veto.
- Low, patched: Documentation clarifies that only forms that prompt require confirmation.
- Low, deferred: A superseded inline prompt's Leave action is inert. Clearing it or restoring focus automatically needs cross-guard focus ownership.
- Maybe-false, deferred: No current production caller is known to replay a restart marker after a custom veto that runs before all Shell handlers. A host-level reproduction would settle that boundary.
