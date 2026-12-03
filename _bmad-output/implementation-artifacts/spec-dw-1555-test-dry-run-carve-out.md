---
title: 'DW-1555 Cover the release dry-run carve-out exclusions'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Incomplete release inputs can keep all classifier results blocked even if the dry-run carve-out accidentally accepts a retry or clears a genuine failing check.

**Approach:** Exercise the production classifier with a fixture that can actually take the carve-out. Change only the relevant input for each negative case to pin that a hosted dry-run rerun, a non-dry local rerun, and a dry-run with an additional blocker remain blocked and cannot publish.

</frozen-after-approval>

## Implementation Notes

- `tests/eng/test_release_evidence_v2.py` reuses the established complete release-readiness evidence. The positive control asserts the advisory is populated on promotion. Each negative control asserts exactly which blockers are preserved, an empty carve-out advisory, and no authorization. No workflow or classifier behavior changes.
- `run-with-temp python3 -B -m unittest -v tests.eng.test_release_evidence_v2` passed all 48 tests. Independent in-memory mutations removing the dry-run, local context, and singleton-blocker conditions each failed the corresponding new subcase; the production source was not modified.

## Review Triage Log

- Blind Hunter confirmed all three requested combinations, positive control, exact blockers, and no authorization. Optional fallback-specific coverage is outside this focused item. All 48 release-evidence tests passed.
