---
title: 'Size SBOM evidence caps from measured CycloneDX output (DW-1561)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '3bd6bc9f3994ca025ec660e602b21c0acf549f4f'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `eng/release_evidence.py` sized `_EVIDENCE_MAX_BYTES` (1 MiB) and `EVIDENCE_AGGREGATE_BYTES` (8 MiB) without measuring the actual CycloneDX SBOM produced for `Hexalith.FrontComposer.slnx`. In addition, `USER_FACING_EVIDENCE_FILES` omitted top-level `sbom.json` even though `eng/release_prepublish.py` writes `release-evidence/sbom.json`, leaving the primary SBOM uncovered by `read_bounded_evidence` size and redaction checks.

**Approach:** Measure the real CycloneDX SBOM output for `Hexalith.FrontComposer.slnx` in a temporary directory outside the repository, size `_EVIDENCE_MAX_BYTES` and `EVIDENCE_AGGREGATE_BYTES` with at least 4x margin, add top-level `sbom.json` to `USER_FACING_EVIDENCE_FILES` (preserving `sbom/**/*.json` compatibility), bump `eng/release_evidence.py` `__version__`, and add focused regression tests covering measured-shape SBOMs, 4x-margin acceptance, fail-closed cap enforcement, and top-level `sbom.json` redaction.

</frozen-after-approval>

## Implementation Notes

- Measured CycloneDX output on 2026-12-12 using `dotnet CycloneDX Hexalith.FrontComposer.slnx -o <tmp_dir> -fn sbom.json -j -dpr` (CycloneDX 5.5.0, spec 1.6) across all 51/51 solution projects (349 packages, 315 components, 316 dependency entries): `sbom.json` = 436,443 bytes raw and decoded UTF-8 (~426.2 KiB). A 4x margin is 1,745,772 bytes (~1.66 MiB), exceeding the previous 1 MiB per-file cap.
- Raised `_EVIDENCE_MAX_BYTES` from 1 MiB to 2 MiB (`2,097,152` bytes; ~4.80x measured SBOM size) and `EVIDENCE_AGGREGATE_BYTES` from 8 MiB to 16 MiB (`16,777,216` bytes; preserves the 8x aggregate-to-per-file cap ratio and aligns with `MAX_MANIFEST_BYTES`), documenting the measurement date, tool/input scope, and sizing rationale next to both constants.
- Added `"sbom.json"` to `USER_FACING_EVIDENCE_FILES` so top-level `release-evidence/sbom.json` is scanned by `read_bounded_evidence` while retaining `sbom/**/*.json` compatibility and root-relative anchoring, and updated `prepare_manifest`'s `--sbom-hash` fallback to check `release-evidence/sbom.json` before `release-evidence/sbom/`.
- Bumped `eng/release_evidence.py` `__version__` from `4.5.4` to `4.5.5` under the existing manifest helper-binding contract.

## Plan Change Log

## Review Triage Log

- End-to-end verification against the real generated `sbom.json` caught a false positive in `DANGEROUS_EVIDENCE_PATTERNS[0]` (`(?i)bearer\s+[A-Za-z0-9._~+/=-]+`): the official NuGet package description for `Microsoft.AspNetCore.Authentication.JwtBearer@11.0.0` contains `"OpenID Connect bearer token."`, which would mark every real release candidate `redaction_status=unsafe` once top-level `sbom.json` entered the scan. Tightened both `DANGEROUS_EVIDENCE_PATTERNS[0]` and `_redact_sensitive_text` to `(?i)\bbearer\s+[A-Za-z0-9._~+/=-]{12,}` (matching `eng/mutation-artifact-policy.ps1` and the adjacent token-prefix pattern), verified zero matches on the real 436,443-byte SBOM, and added regression assertions for both the real package description and secret bearer tokens.
- Self-review of `SbomEvidenceCapTests` caught an overly loose `if output.exists():` guard in `test_prepare_manifest_resolves_top_level_sbom_checksum_fallback` and an initial synthetic SBOM batch divisor (`420`) that overshot the 2 MiB cap when building the 4x-margin fixture. Tightened the batch divisor (`700`), made `output.is_file()` an unconditional assertion, and added the missing-SBOM negative case.

## Verification

- Verified the real generated 436,443-byte CycloneDX `sbom.json` in `/tmp/` directly against `eng/release_evidence.py` (`read_bounded_evidence` returned 0 diagnostics, full 436,443 bytes scanned, `contains_dangerous_evidence == False`; temporary directory deleted immediately after).
- `python3 -m unittest tests/eng/test_release_evidence_v2.py -v` passed 116/116 tests (0 failures, 0 skips).
- `python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py tests/eng/test_ci_governance.py -v` passed 254/254 tests (0 failures, 0 skips).
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*CiGovernanceTests'` passed 121/121 tests (0 failures, 0 skips).
- `git diff --check` and BOM/committed-file hygiene checks passed with no stray files or `evidence/` directories.
