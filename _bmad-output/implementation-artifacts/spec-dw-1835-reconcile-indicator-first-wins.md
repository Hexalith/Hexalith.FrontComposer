---
title: Reconcile historical and current indicator duplicate behavior
type: bugfix
created: '2026-12-03'
status: done
route: oneshot
review_loop_iteration: 0
baseline_commit: 7d56eb80dc786b2dd75cde77b828a2a956e495db
context: []
---

<frozen-after-approval reason="DW-1835 and the approved Story 9.6 first-wins decision">

## Intent

The row-identity producer contract presents an old replace-and-restart behavior as current.
State the shipped first-wins rule and keep the original seam observation as dated history.
Independently preserve the command resolver's per-message deduplication rule.

</frozen-after-approval>

## Implementation Notes

- Update both contradictory passages in the base record without changing its original approval
  chronology or successor authority.
- Use the existing shared C# and Playwright documentation manifest to pin the authoritative
  active-row rule and the historical observation, and reject the obsolete present-tense wording.
- No runtime code, C# declarations or analyzer inventory change.

## Review Triage Log

- Fixed: pinned the entire date-scoped historical observation, including its superseding rule,
  because two isolated date fragments could coexist with contradictory current prose.
- Fixed: documented and pinned that a suppressed eligible attempt consumes its command's
  indicator decision. A distinct eligible command may publish after the row reopens.

## Verification

- Browserless Playwright FC-NIP contract suite: 4 passed.
- Compiled SourceTools FC-NIP contract class: 8 passed.
