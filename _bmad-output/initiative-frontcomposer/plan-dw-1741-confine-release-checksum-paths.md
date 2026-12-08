---
title: 'Confine release checksum paths before reconciliation (DW-1741)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'fd9294a80781e51b54465ede1c5119205b9dcc17'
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

**Problem:** Reconciliation opens paths from downloaded `checksums.json`. The preceding live sealed-manifest verifier does not reject paths that are outside approved package and evidence asset locations or resolve through links.

**Approach:** During live manifest verification, validate the canonical checksum sidecar if present. Require canonical paths inside approved asset roots, rejecting filesystem aliases without reading checksum targets. Leave byte verification and incident reporting in reconciliation, and preserve offline and missing-sidecar verification behavior.

</frozen-after-approval>

## Implementation Notes

The existing Release Evidence workflow requires and copies the sidecar, runs live manifest verification from the exact candidate checkout, and only then reconciles the checksum rows. Returning a failed verifier result blocks the later step via its existing success condition. The workflow and manifest format do not change.

Verification allows direct package and evidence assets plus historical signed packages and nested SBOM JSON used by local evidence preparation. It checks path components before attempting resolution and never reads a checksum row's target. A structurally safe but missing target still reaches reconciliation's established diagnostic. Bounded strict JSON parsing applies only to the existing sidecar, not offline manifests or live historical fixtures without it. Helper version 4.5.3 records the behavior change under the existing manifest binding.

## Verification

- The CLI regression failed before implementation because live verification accepted a row pointing outside the release asset roots.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_evidence_v2.ReleaseEvidenceV2Tests.test_live_verify_rejects_checksum_outside_release_asset_roots tests.eng.test_release_evidence_v2.BoundedEvidencePathsTests` passed all 16 tests without skips.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py` passed all 140 tests without skips.
- Scoped `git diff --check` passed.

## Review Triage Log

- Independent scoped review found no issues with the live verification order or path confinement. The compatibility fixture covers all current `phase_checksums` outputs, the direct fallback explanation, and legacy signed and nested SBOM paths.
