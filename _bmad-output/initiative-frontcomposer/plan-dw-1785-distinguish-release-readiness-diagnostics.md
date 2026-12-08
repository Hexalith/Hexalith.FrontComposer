---
title: 'Distinguish release readiness evidence failures (DW-1785)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'f156e72d60d4eb67f05624d5af398a2ea35b5482'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release-evidence workflow preserves a specific missing-asset failure but reports malformed downloaded readiness using the same message as well-formed readiness that denies publication.

**Approach:** Use the same bounded readiness decoder at the live manifest diagnostic and publication authorization boundaries, with distinct safe messages for absent, unreadable, malformed, and unauthorized evidence. Leave the existing workflow, manifest report, authorization decisions, incident paths, and legitimately absent pre-classification readiness unchanged.

</frozen-after-approval>

## Implementation Notes

The live manifest check runs before reconciliation and also serves upstream operations that legitimately have no readiness file. Report malformed available evidence to the live diagnostics stream without changing the existing manifest result. The subsequent authorization gate remains the fail-closed decision point in the unchanged workflow.

## Review Triage Log

- Quick review, no findings. The independent coordinator confirmed that the readiness probe is advisory and that the CLI's strict authorization allowlist, legacy offline verification, manifest reports, and incident flow remain unchanged. The live diagnostic enhancement carries the release evidence helper patch identity 4.5.4.

## Verification

- The disposition regression confirmed distinct fixed diagnostics and unchanged JSON shape in eleven boundary cases, including missing, malformed, oversized, and unauthorized readiness. The prior implementation failed or threw in nine of those cases.
- The live manifest test exercised six cases through the real CLI and showed the prior verifier silently omitted both malformed-sidecar diagnostics. The final verifier reported both to stderr, kept valid withheld authorization silent, and preserved the original manifest report in every case.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_release_disposition tests.eng.test_release_contract tests.eng.test_release_evidence_v2 tests.eng.test_release_prepublish` passed (206 tests, no skips) with helper identity 4.5.4.
- Python syntax compilation of all five changed Python files and a scoped `git diff --check` passed.
