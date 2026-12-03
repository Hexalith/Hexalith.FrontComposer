---
title: 'DW-1819 Confine legacy cleanup paths'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** BMAD's installed and generated cleanup scripts can derive deletion targets outside the configured legacy directory and can accept redirected installed skill paths outside the verification directory.

**Approach:** Resolve the caller-configured roots and preflight all deletion candidates as strict, nonredirected descendants. Verify installed skill candidates are strict descendants of the configured skills root before deleting anything. Preserve valid cleanup, its JSON result, missing-directory idempotence, and template parity. Do not change the separate skill-ownership rules tracked by DW-1820.

</frozen-after-approval>

## Implementation Notes

- The six installed and template script copies use the same containment checks. Configured root paths may themselves be explicit aliases, but a deletion target may not redirect. An installed alias verifies only when its resolved target stays under the installed root.
- `run-with-temp python3 -m unittest tests.eng.test_bmad_cleanup_legacy` passed all 11 tests, including the valid and idempotent invocation through every tracked copy.
- Review fixes preflight overlapping installed roots and aliases, preserve strict resolution failures and scan diagnostics, and recheck directory identity before traversal/deletion. File counts do not double-count nested targets. The script documents that callers must own both trees exclusively during cleanup.

## Review Triage Log

- Fixed installed-root and installed-alias overlap with removals.
- Fixed non-directory roots, broken and looping links, and incomplete scans. All targets are scanned before deletion and failures return structured diagnostics.
- The script checks the preflight directory identity directly before removal. Uncoordinated concurrent tree mutation remains outside the documented caller contract.
- Mirror parity is tested alongside positive and negative boundary checks.
