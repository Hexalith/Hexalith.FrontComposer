---
title: 'DW-1999 Unregister removed page tabs'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A removed `FcPageTab` remains registered with its owner. This leaves stale tabs and panels and can block a replacement that uses the same id.

**Approach:** Unregister the exact child instance on disposal and refresh the owner after the declarative tab set changes. Keep rejecting simultaneous duplicates and preserve controlled selection, routed fallback, and the Fluent tab/panel contract.

</frozen-after-approval>

## Implementation Notes

- Check duplicate ids when the owner renders its registered tabs rather than during child initialization. A keyed replacement can initialize before the renderer disposes its predecessor.
- Removing a child refreshes the tabs, drops stale locally selected ids, and leaves route selection to the existing fallback. The owner releases registrations on its own disposal without scheduling another render.
- Dropping the last tab also drops this tab set's retained route-fallback announcement. Recheck that the exact enabled instance is still registered after optional focus interop and the adopter's asynchronous callback before navigating.
- Added component tests for removal with route fallback and re-addition, same-id keyed replacement, mounted duplicate ids, caller-owned selection, an empty tab set, and removal during both callback awaits.
- Isolated Release build succeeded with no warnings or errors, all 35 FcPageTabsTests passed, and the documentation validator passed with DocFX rendering and snippet compilation out of scope.

## Review Triage Log

- Patched: exact instance is revalidated after focus interop and adopter callback awaits, with a deterministic test for each boundary.
- Patched: an empty tab set resets its fallback, while controlled selection remains caller-owned and is tested.
- Clarified: newly mounted tabs append in registration order. Same-render keyed replacements retain their position and no removed registrations are retained.
