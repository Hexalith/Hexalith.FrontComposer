---
title: 'Record restored release manifest verification incidents'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A restored release candidate can fail live manifest verification without leaving an incident report because the verifier passes a phase the incident writer rejects.

**Approach:** Use the existing post-seal verification phase, preserve the verification failure and incident evidence, and leave the manifest schema and publication gate unchanged.

</frozen-after-approval>

## Implementation Notes


- `cmd_verify_prepared` in `eng/release_prepublish.py` now records the same `post-seal-verification` incident phase as the final pre-push check. The release evidence helper already accepts that phase. No manifest, incident schema, or authorization behavior changed.
- The regression in `tests/eng/test_release_prepublish.py` creates a candidate with a valid bundle descriptor and a bad seal. The real verifier rejects the seal, the incident writer replaces the placeholder with the typed incident and original seal/run coordinates, and verification still stops before authorization.
- `run-with-temp python3 -m unittest discover -s tests/eng -p test_release_prepublish.py -k persists_incident` failed before the patch because the writer rejected the phase and left the placeholder, then passed after the patch.
- `run-with-temp python3 -m unittest discover -s tests/eng -p test_release_prepublish.py` passed all 27 tests, including the .NET package verifier fixture.

- After review, the real child-process regression also asserted the durable incident log and proved an extra field from the rejected manifest seal stays out of that log. The on-disk forensic file remains unchanged. The 18 `ReleasePrepublishTests` passed after this patch.

## Review Triage Log

- **Patched:** The newly reachable restored-verification path logged unvalidated seal contents. The durable log now includes only a valid SHA-256 identifier and keeps the existing typed incident details.
- **Patched:** The regression now checks the incident log as well as the file, including exclusion of a unique untrusted sentinel.
- **Not needed:** The restored bundle has a valid descriptor, and the real verifier explicitly reports a seal hash mismatch. An unreadable or otherwise malformed manifest is not needed to prove that phase routing and incident persistence work.
