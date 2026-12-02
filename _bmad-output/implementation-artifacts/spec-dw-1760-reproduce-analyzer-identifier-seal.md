---
title: 'DW-1760'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The identifier seal can drift when tests are added, but contributors cannot regenerate it with repository tooling.

**Approach:** Use one Roslyn-backed census implementation for the blocking governance test and a small CLI that prints recomputed values and optionally their declaration inventory.

</frozen-after-approval>

## Implementation Notes

Add a read-only contributor CLI sharing the governance census, document regeneration and review, reject incomplete inputs, and refresh the test seal after reconciling all three net declaration additions.

Independent diff review identified missing and unmerged sources, now rejected by the CLI. The recorded prior profile, starting revision and current inventory were reproduced and reconciled exactly. Both Release builds and all three focused Shell tests passed.
