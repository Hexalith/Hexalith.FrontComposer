---
title: 'DW-1804 Restore the REL-5 review baseline'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** REL-5 names a nonexistent Git commit as its review baseline, preventing reviewers from diffing against the declared starting point.

**Approach:** Recover the exact baseline from the Git history that introduced the invalid value. Correct the story’s baseline and its tracking note while preserving all historical release outcomes, controls, and authorization.

</frozen-after-approval>

## Implementation Notes

- Commit `663a88ec647d6ea804dd3f4c900ff2a139488c50` first inserted the invalid value `874fe13ba4d2a979898fc9b10451827bab94988c`. Its direct parent `874fe13bbecc0bbebdbe765b081782381c93b3fa` is the uniquely resolvable commit with prefix `874fe13b` and contains the state of REL-5 immediately before the baseline declaration.
- Updated `rel-5-provision-signing-identity-and-first-governed-release.md` to use that canonical commit and to describe the previous review’s missing-baseline result as historical. No release outcomes, controls, or authorized actions changed.
- Verified the canonical commit, the introducing commit’s direct parent, review ancestry, and a Git diff against the recovered baseline. The repository’s story-artifact resolver parsed the corrected metadata and selected Git diff without fallback. Scoped `git diff --check` passed.

## Review Triage Log

- Independently confirmed the canonical parent, unique prefix, and readable baseline diff. The historical review failure remains documented and all release outcomes and controls are unchanged.
