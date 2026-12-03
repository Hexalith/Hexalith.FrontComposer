---
title: 'DW-1470 Assert the null package manifest diagnostic'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The null-package manifest regression only checks for exit 1 and empty standard error. It passes even if the verifier reports only an unrelated manifest defect.

**Approach:** Require the verifier's structured output to classify a null package row as invalid and include the exact row-shape diagnostic, while keeping the exit-code and stderr assertions.

</frozen-after-approval>

## Implementation Notes

- `CiGovernanceTests.ReleaseEvidenceScript_VerifiesSealedManifestBudgetAndPathContainment` requests `verify-manifest --output`, parses the JSON document, and checks for the exact `package rows must be objects` diagnostic. It leaves the verifier and the other manifest scenarios unchanged.
- The null-package manifest and its verification report share a disposable directory that is deleted even if an assertion fails.
- A `run-with-temp python3` check extracted the exact embedded fixture and ran `verify-manifest --no-root --output`. The null row returned exit 1, empty stderr, invalid status, and the exact diagnostic. An empty package array still returned exit 1, empty stderr, and invalid status, but lacked the diagnostic, demonstrating the added assertion rejects an unrelated failure.

- The focused Shell test project built in Debug with zero warnings and errors. The xUnit v3 `-method "*.CiGovernanceTests.ReleaseEvidenceScript_VerifiesSealedManifestBudgetAndPathContainment"` run passed (1/1).

## Review Triage Log

- **Low, no change:** A permanent second invalid manifest fixture is outside this assertion gap. The reproducible empty-array control shows that the new assertion distinguishes null rows from another failure with the very same process result.
