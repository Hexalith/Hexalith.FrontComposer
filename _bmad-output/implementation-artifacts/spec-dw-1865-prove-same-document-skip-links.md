---
title: 'Prove Shell skip links target the current document'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The bUnit assertions accept an unrelated URL that ends with the right fragment.

**Approach:** Resolve both rendered links using the real document base and assert the resulting scheme, authority, path, query, and fragment match the current document and intended in-page targets. Exercise a non-root document.

</frozen-after-approval>

## Implementation Notes

- A test navigation manager supplies a distinct application base and document route under a non-root app path, including a port, escaped query value and prior fragment.
- The content and navigation tests locate links by localized label, resolve rendered hrefs against the application base as a browser would, and verify scheme, authority, path, query, intended fragment and the single target's `tabindex="-1"`. Both links are verified again after a route change on the same interactive shell. The existing production hrefs pass unchanged.
- Verification: serialized Debug Shell test build passed with no warnings or errors. Direct xUnit execution passed all eight `Story13AccessibilityPrimitivesTests`.

## Review Triage Log

- Medium, patched. Both checks now navigate the existing shell and assert the current route and query again.
- Low, patched. Each expected fragment must match exactly one focusable target.
