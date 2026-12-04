---
title: 'DW-1519 Stabilize fallback date-only diagnostics'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="DW-1519 delegated implementation">

## Intent

**Problem:** The release-evidence fallback timestamp validators use Python's version-dependent date parser to identify date-only input. A complete basic date such as `20260519` receives the intended date-only diagnostic on Python 3.11 and later, but reports a generic timestamp error on Python 3.10.

**Approach:** Explicitly identify and validate the basic and extended ISO calendar and week-date forms already recognized by the newer runtime. Preserve malformed and timezone-naive diagnostics, normalization to UTC, and the five-minute future tolerance for approval timestamps. Keep approval and expiry validation aligned without changing the budget parser or the accepted datetime syntax.

</frozen-after-approval>

## Implementation Notes

- `eng/release_evidence.py` matches date-only forms with ASCII digits and consistent separators, then validates actual calendar dates and ISO weeks. Both fallback timestamp validators use the same test and keep their existing field-specific diagnostic text. The release-evidence helper advances to 4.4.8 because sealed manifests bind its version and bytes.
- `tests/eng/test_release_evidence_v2.py` covers dashed and basic dates, ISO week dates, valid and invalid leap days, malformed shapes, true timezone-bearing timestamps, UTC offsets and the exact approval-skew boundary. Before the fix, Python 3.10 reproduced the generic error for basic and week dates.
- The focused `ReleaseTimestampParsingTests` passed on Python 3.10.20, 3.12.13 and 3.14.4 (three tests per runtime). `run-with-temp python3.12 -m unittest tests.eng.test_release_evidence_v2` passed all 84 tests. Python 3.12 `py_compile` and `git diff --check` passed.
- Review follow-through covers valid week 53 spilling into the next calendar year, invalid week 53 and overflow beyond year 9999, and authorization denial when either fallback timestamp is date-only. On Python 3.12 the simulated legacy date parser rejected both focused inputs with the unmodified baseline helper, while all five focused tests passed with the patch on Python 3.10, 3.12 and 3.14. The final Python 3.12 release-evidence module passed all 86 tests. Python compilation and patch whitespace checks passed.

## Review Triage Log

- Medium, patched: The legacy-parser simulation rejects the old helper even when the suite runs on Python 3.12.
- Low, patched: Classifier controls verify each timestamp independently blocks otherwise authorized publication.
- Low, patched: Valid ISO week 53 rollover and invalid week 53 controls verify calendar boundaries.
