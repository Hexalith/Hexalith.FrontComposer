---
title: 'Require valid versions in NuGet signature evidence (DW-1485)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '533683bbda8fd927270f5202d8aff737f39704b6'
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

**Problem:** The old signing-verification parser was retired, but its active successor uses a permissive version check. It can accept a verification transcript when the supplied candidate and reported package both use the same invalid dotted prerelease or build identifier.

**Approach:** Require the existing strict release-candidate version grammar and match each quoted success coordinate against the exact validated version. Valid stable and prerelease coordinates remain verifiable, while a malformed expected version or an invalid/unexpected coordinate cannot satisfy the signature-evidence gate.

</frozen-after-approval>

## Implementation Notes

Keep the tool at its existing repository-signature verification boundary. Recognize each complete quoted coordinate, then match the exact validated version suffix, leaving the full package ID intact. No workflow, signature requirement, artifact format, or dependency changes.

## Review Triage Log

- Quick review, 1 medium finding, patched. An initial direct import from the release-compatibility policy would have changed the standalone and authenticated source closure. The independent coordinator review confirmed the fixture break. The final script validates locally, and tests check the independent grammars against the same examples. Both standalone publication workflow fixtures now pass.

## Verification

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_contract.ReleaseContractTests.test_repository_signature_transcript_requires_exact_valid_versions` passed (1 test, 13 cases). The old parser failed the same test, accepting four malformed expected versions and rejecting three valid dotted package coordinates.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_release_contract` passed (43 tests, no skips).
- Python syntax compilation of both changed Python files and a scoped `git diff --check` passed.
