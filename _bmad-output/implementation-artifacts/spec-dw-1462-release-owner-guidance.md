---
title: 'DW-1462 Explain how to recover from blocked release contexts'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Blocked fork PR, same-repository PR, and ordinary local candidate checks all report the same generic owner action even though their next steps differ.

**Approach:** Explain the next step for each blocked context without granting publish authorization, changing other readiness output, or performing any release action. Preserve trusted, rerun, fallback, and dry-run guidance.

</frozen-after-approval>

## Implementation Notes

- The classifier separates the three blocked, non-dry-run contexts. Fork PR guidance points to maintainer review and a fresh trusted run. Same-repository PR guidance points to the normal review and merge process. Local evidence remains advisory with owner-approved validation required on a trusted ref.
- The guidance is informational and does not change classification, blockers, or publish authorization. The helper version advances to 4.4.2 because manifests bind the helper bytes.
- The classifier fixture command, `run-with-temp python3 eng/release_evidence.py classify-fixtures --fixtures tests/ci-governance/fixtures/release-readiness-cases.json`, failed only the three new guidance assertions before the change and passed all 53 fixtures afterward. A before-and-after comparison found only the three intended guidance strings changed, with all fixture classifications, blocker groups, and authorization values identical.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -q tests.eng.test_release_evidence_v2 tests.eng.test_release_disposition` passed 61 tests.

- Review follow-up: fork guidance now requires maintainer review and merge into main before fresh validation on trusted main. Candidate guidance treats local failures as conditional and applies equally to untrusted hosted candidates. Added separate fixtures for untrusted hosted candidate evidence and both PR dry-run contexts.
- Final before-and-after comparison across all 56 fixtures found only the owner guidance changed in four blocked cases (both PR types and both local and hosted candidate forms). Classification, blockers, and publication authorization remained identical, including for both blocked PR dry-runs.

## Review Triage Log

- **Patch:** Require the fork guidance to point to a fresh trusted run after the reviewed change lands on main.
- **Patch:** Make local failure remediation conditional and evidence advisory for both local and untrusted hosted candidates.
- **Patch:** Assert unchanged guidance and authorization for fork and same-repository PR dry runs.
