---
title: 'DW-1821'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The standalone module scaffolder replaces a marketplace manifest wholesale, losing other modules and hand-maintained metadata.

**Approach:** Safely merge a valid existing manifest, refuse malformed or conflicting data, and keep the three supported skill mirrors synchronized.

</frozen-after-approval>

## Implementation Notes

Merge the standalone module registration without rewriting unrelated entries or marketplace metadata. Validate before scaffolding, replace changed manifests atomically, and leave an unchanged manifest byte-identical.

Independent diff review identified nonfinite JSON acceptance, which was corrected and regression tested. Each mirror passed all 11 scaffold tests, scoped whitespace checks passed, and the mirrored payloads are byte-identical.
