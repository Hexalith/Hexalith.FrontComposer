---
title: 'DW-1825 follow-up Reject ambiguous eval case ID properties'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** JSON decoding silently chooses the last case ID when an eval case object repeats the property. A repeated root cases property can hide an entire case list.

**Approach:** Reject ambiguous identity-bearing properties in the raw manifest before filtering, adapter lookup, or artifact creation. Preserve valid list and wrapped formats and leave unrelated fields and adapter JSON unchanged.

</frozen-after-approval>

## Implementation Notes


- A manifest-only JSON object hook records repeated decoded `id` and `cases` keys. `load_cases` rejects a repeated root `cases` before selecting an array and a repeated row `id` before checking its value. This keeps case selection from hiding either ambiguity, does not echo the member values, and does not change nested metadata or adapter decoding.
- Six new negative cases initially failed on the old loader. They now pass in both literal and escaped-key forms. A positive compatibility case confirms unrelated duplicate properties retain their existing decoding.
- The full eval-runner suite passed 234 tests in each of `.agents`, `.agent`, and `.claude`, using `run-with-temp uv run --with pytest python -B -m pytest -q -p no:cacheprovider <mirror>/skills/bmad-eval-runner/scripts/tests`. The shipped runner, tests, and reference are identical across the three mirrors.
- Review follow-up carries repeat markers on flagged dicts instead of holding a side table, so overwritten unrelated object trees are freed normally. A lone escaped key is valid, and neither duplicate ID value is echoed. After this change the focused ID tests passed 52 cases and the full `.agents` eval-runner suite passed 249 cases. All changed mirror files were checked byte-for-byte.

## Review Triage Log

- **Patched:** Per-object markers avoid retaining overwritten nested metadata until after validation.
- **Patched:** Retained regression coverage now accepts a lone escaped spelling and verifies neither repeated ID value is included in the diagnostic.
- **Patched:** Manifest wrapper constraints have their own reference paragraph and are distinguished from the case-row rule.
