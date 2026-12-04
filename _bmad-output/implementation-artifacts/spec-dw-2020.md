---
title: 'Share route focus module acquisition across overlapping renders'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Route-focus renders that interleave while the JavaScript module is still importing can each acquire a module. A later result then overwrites the retained reference, leaving another reference undisposed.

**Approach:** Allow only one in-flight import per route-focus owner. On completion, use the currently requested route and honor disabled or disposed owners. Leave failed imports retryable, preserve the existing focus recovery behavior, and ensure the only acquired reference is disposed once.

</frozen-after-approval>

## Implementation Notes

- Mark the renderer's acquisition before awaiting interop and clear the marker even on failure. The active importer uses the latest route without creating a second reference.
- Skip focus after successful acquisition if focus was disabled in the meantime, and still release a late reference when disposed. Ownership and the existing failure recovery predicate remain unchanged.
- The held-import fixture gave overlapping renders two separately observable results. Before the fix, the overlap and disable regressions both failed; retry after a failed import remained available.
- Release Shell test project build completed with zero warnings and errors. The route-focus and fatal-guard governance classes passed all 39 tests.

## Review Triage Log

- Medium, fixed during review. A failed in-flight interop call continues settling an already-admitted owned activation if heading focus is disabled meanwhile. The disable flag gates new focus after successful import only.
