---
title: 'Restore generated projection grid header density'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Pinned Fluent renders generated table headers with a columnheader cell-type and without the column-header class. FrontComposer still keys its header density rules on that absent class.

**Approach:** Match the generated table’s rendered header cells, preserving the existing density declarations and preventing selectors from leaking into nested or adopter grids. Verify the effect on a generated projection.

</frozen-after-approval>

## Implementation Notes

- Scoped the existing density padding and overflow declarations to Fluent's `th[cell-type="columnheader"]` cells directly under the generated table's header row. The selector leaves nested and adopter headers alone. It does not change virtualized row sizing or the density values.
- Updated the Shell conformance guard and added a browser regression on the generated Counter grid. Chromium reproduced the unpatched inline padding of 2px against the expected 4px; with the change, Chromium's full FC-TBL lane passed 4 tests. The header regression and the existing generated row-metrics test passed across Chromium, Firefox, and WebKit (6 cases).
- The serialized Debug Shell test-project build completed with zero warnings and errors. The focused conformance check and rendered Counter snapshot passed (2 tests), as did TypeScript typechecking.
- The browser regression also checks the generated header's overflow treatment and confirms that a nested Fluent table retains its default 2px inline padding. Both checks passed in Chromium, Firefox, and WebKit.

## Review Triage Log

- Medium, patched. Added a nested-table negative control and checked the existing overflow behavior in the live generated-grid test on all three supported browsers.
