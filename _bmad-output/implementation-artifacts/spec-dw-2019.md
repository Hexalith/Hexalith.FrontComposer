---
title: 'Refresh native field description proxies'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Explicit field descriptions can become stale in a Fluent editor's native shadow input when its caller changes the ID references or when a referenced element is inserted, replaced, or removed.

**Approach:** Refresh explicitly referenced elements when their identity or text changes. Keep generated fields' regular behavior, clean up observers when the root leaves the document, and verify the native input's accessible description in a browser.

</frozen-after-approval>

## Implementation Notes

- Track each opted-in field's current IDREF targets, including unresolved IDs. Rebind the external text observer when a target is replaced, and disconnect it on route removal.
- Preserve the caller's source relationship if an opt-in editor has not upgraded to its native shadow control yet.
- Gate deferred refreshes on the active observer installation as well as root connectivity. A queued upgrade callback from a removed installation cannot subscribe again after the same field root returns.
- Source-module Playwright regressions failed on the original Chromium behavior. The detached-upgrade regression also reproduced two replacement subscriptions before the ownership check. All 12 tests passed across Chromium, Firefox, and WebKit after the fix. TypeScript typecheck and JavaScript syntax check passed.

## Review Triage Log

- Medium, fixed. Delayed callbacks can no longer rebind a detached observer after a fresh owner attaches.
- Verification gap, fixed. Browser coverage checks external observer replacement and disconnection.
- Out of scope. First-time mounting of a different, unregistered editor after attachment has an existing separate deferred row.
- Low, no change. Opt-in marker attributes are static in the supported caller markup.
