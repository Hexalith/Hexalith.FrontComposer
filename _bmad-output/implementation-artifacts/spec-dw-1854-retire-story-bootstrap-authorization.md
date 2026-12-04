---
title: 'DW-1854 Define Story 9.7 bootstrap authorization retirement'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The validator's exact Story 9.7 bootstrap authorization has no documented trigger or procedure for safe retirement.

**Approach:** Document an explicit maintainer decision, reproducible pinned replay, and the negative and compatibility checks to run when retiring the live authorization. Preserve the active authorization and the frozen story unchanged.

</frozen-after-approval>

## Implementation Notes

- The validator comment points to the retirement procedure in the story-artifact validation reference. Neither the live classifier nor its authorization tuple changed.
- Historical replay pins the story and candidate to delivery and the validator to a later immutable revision with full JSON reporting. Retirement moves historical clients to that replay before removing the live grant and verifies that the current gate then rejects the old declaration.
- The documented replay ran from a clean detached checkout and preserved 13 owned paths and one visible unowned path. Current bootstrap and independent historical-authorization regressions passed 28 tests, and the documentation validator passed with DocFX rendering and snippet compilation out of scope.

## Review Triage Log

- Reviewed: the exact pinned validator and delivery objects and required report are documented. Replay requires both Git objects, and missing history or a skipped test does not qualify as retirement evidence.
