---
title: 'DW-1670 Verify readiness evidence test counts'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A schema-only run artifact does not prove that the pinned readiness validator rejects contradictory test counts in a complete artifact.

**Approach:** Exercise the pinned Builds evidence CLI using a disposable copy of its passing matrix and complete artifact. Keep the matrix bound to the exact bytes for each case and assert that inconsistent counts fail with HXE148, while the control passes.

</frozen-after-approval>

## Implementation Notes

- Built and executed the pinned Builds evidence CLI at `fa2ee2f2b4cb4eefa64f240882b6bdec83689c7c`. The build outputs and copies of the upstream matrix, artifact, and module fixtures are disposable. No submodule, workflow, or production source changed.
- The original artifact and a reserialized artifact with a different, consistent count both pass. On the same serialization path, a contradictory total and unreported nonzero counts each produce exit code 6 and only HXE148 on the release-smoke artifact schema.
- `run-with-temp python3 -m unittest tests/eng/test_builds_readiness_evidence.py -v` passed both tests, with four executed CLI validations in 25.4 seconds including the isolated Debug build.

## Review Triage Log

- Patched: The test resolves the committed Builds gitlink dynamically and checks the Builds checkout before building and after capturing its fixtures. Both validation cases then use isolated fixture copies.
- Patched: `tests/README.md` documents the manual qualification command. No workflow changed.

## Review Triage Log

- Patched provenance checking to require the clean Builds checkout to match the root gitlink. Documented the manual qualification in the maintained test guide.
- The pinned CLI built successfully. Both tests passed across four CLI runs, including two positive controls and two negative count variants that failed only with HXE148.
