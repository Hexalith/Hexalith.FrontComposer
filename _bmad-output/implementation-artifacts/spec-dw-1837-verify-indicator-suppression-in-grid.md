---
title: 'DW-1837'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The service tests verify suppression, but the generated-grid coverage does not isolate a suppressed publication from unrelated rerenders.

**Approach:** Measure the live grid and announcement region before and after a duplicate publication on separately awaited renderer turns.

</frozen-after-approval>

## Implementation Notes

Add a generated-grid integration test proving a same-row second publication preserves the first entry without a grid render, polite live-region update, or repeated speech.

Independent review prompted a separate renderer turn to drain queued renders before the negative assertion. The Shell test project built in Release and all 19 focused xUnit tests passed.
