---
title: 'DW-1557 Type release dry-run carve-out eligibility'
type: 'refactor'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Release-readiness code reparses the dry-run flag, discards the second parse diagnostic, and checks formatted blocker text before granting a non-publishing dry-run carve-out.

**Approach:** Use the validated context and absence of independent blockers to determine eligibility explicitly. Preserve existing context, diagnostics and their order, ready and fallback-approved dry-runs, clean exit behavior, and the publication deny boundary. Do not change maintained workflow or manifest fields.

</frozen-after-approval>

## Implementation Notes

- `classify_context` returns the context class, the validated dry-run flag, and diagnostics in an immutable typed result. Missing or invalid flags remain distinct from `False`. Evidence-mode classification parses the flag once. CLI transport still separately validates raw flag text to keep exit 2 for malformed input.
- The classifier separates the candidate-context blocker from independent blocking reasons until eligibility is known. Its original position is preserved in blocked reports. The CLI enables a clean dry-run exit only for a matching carve-out state, local-candidate context, and no remaining blockers.
- The focused tests failed before the refactor for duplicate parsing and unsupported clean exits. `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m pytest -q -p no:cacheprovider tests/eng/test_release_evidence_v2.py` passed 59 tests and 161 subtests. A disposable differential comparison with the previous helper produced identical complete readiness dictionaries for all 58 checked-in fixture cases.
- This refactor preserves the readiness contract, manifest schema, helper semantic version, and fallback approval digest inputs. The modified helper bytes still change the manifest content hash, and live verification rejects a manifest sealed against different helper bytes.

- After review, the same full release-evidence suite passed 61 tests and 167 subtests, including the staged approved fallback with and without explicit clean-exit opt-in.

## Review Triage Log

- Low, fixed: scoped the single-parse claim to evidence classification and documented separate CLI transport validation. A malformed `--dry-run` still writes blocked evidence and exits 2.
- False: the CLI recognizes the existing structured `helper_state` contract together with classification and context, with both sides sharing `_DRY_RUN_CARVE_OUT_STATES`. No human-facing diagnostic drives eligibility and no new result field is needed.
- Medium, fixed: a direct context test verifies missing, null, and invalid values remain `None`, distinct from valid `False` and `True`.
- Medium, fixed: the staged approved fallback with clean exit omitted exits 1, writes the same readiness JSON, and emits no success guidance.
- Medium, fixed: a subprocess validates the staged sealed manifest and classifies it with separate test results and `--dry-run true`. Explicit opt-in exits 0, keeps `publish_authorized: false`, and preserves the owner digest and input manifest.
- Low, fixed: clarified that unchanged helper semantic version and readiness shape do not freeze the live manifest's helper content SHA-256.
