---
title: 'DW-1829 Validate trigger thresholds'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The trigger runner accepts non-finite and out-of-range values as score thresholds.

**Approach:** Validate that the threshold is finite and in the inclusive interval from zero to one before staging or running queries.

</frozen-after-approval>

## Implementation Notes

- The trigger CLI rejects non-finite and out-of-range values before skill, query, or adapter discovery and before creating run artifacts. The default remains `0.5`, and the scoring comparisons are unchanged.
- Regression tests exercise invalid values including overflow-to-infinity, plus both valid endpoints and the default using complete adapter evidence. The option help and description-optimization guide state the inclusive range.
- The parser checks the exact decimal input before converting it to the existing float representation. Tests reject literals that would otherwise round or underflow onto an endpoint and confirm should-trigger results at exactly the upper endpoint and the default threshold.

## Review Triage Log

- Medium, patched — validate the decimal token before float conversion so rounding or underflow cannot conceal an out-of-range value.
- Medium, patched — positive queries at rates of exactly one and exactly the default 0.5 still pass, pinning inclusive comparison.
- Medium, patched — invalid thresholds are verified to stop before skill reads, query loading, adapter discovery, or output creation.
