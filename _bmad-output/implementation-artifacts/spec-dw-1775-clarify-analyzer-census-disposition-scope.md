---
title: 'DW-1775 Clarify the Story 11.21 analyzer census scope'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The historical Story 11.21 census records more warnings than it dispositioned without explaining the difference.

**Approach:** Annotate the canonical census to distinguish the build-summary total from the source- and generated-location disposition scope. Keep the historical counts, commands, and dispositions intact, and do not infer diagnostic IDs or outcomes absent from the retained evidence.

</frozen-after-approval>

## Implementation Notes

- The original Story 11.21 evidence describes 778 owned and 342 deferred findings without listing identities for the five warnings outside that reconciliation. Added `story1121Census.dispositionScope` to `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` so the canonical census records that limitation.
- Checked the parsed ledger against its original `e1df79c5eb4523f7211afbeb54609c27b4f7d110` version under `run-with-temp`. The only difference is the scope note. Verified `275 + 503 = 778`, `778 + 342 = 1120`, and `1125 - 1120 = 5`. Scoped `git diff --check` passed.

## Review Triage Log

- Confirmed the note is the only evidence change and adds no unsupported diagnostic IDs or dispositions. The focused analyzer governance contract passed with the updated ledger.
