---
title: 'Guarantee typed partial-publish incident on verification and JSON parsing failures (DW-1739)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '33aec4b00467e40300a7024b39e3ed060ce162b6'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/implementation-artifacts/spec-remove-author-signing-requirement.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `.github/workflows/release-evidence.yml` could exit non-zero during downloaded sealed-manifest verification, GitHub release/tag validation, asset download, inline reconciliation JSON parsing (`sealed-manifest.json`, `checksums.json`, `package-content` stdout), or repository-signature manifest parsing (`jq -er`) before writing `verification-evidence/partial-publish-incident.json`, leaving post-publication failures without the intended forensic record and causing `Compose verification ledger record` to record `partial_publish_incident: false`.

**Approach:** Close every post-publication control-flow gap under `steps.disposition.outputs.governed-attempt == 'true'` in `.github/workflows/release-evidence.yml` so every failure in GitHub release/tag validation, durable asset download, downloaded manifest verification, NuGet byte/JSON reconciliation, and NuGet.org repository-signature verification guarantees a valid typed `verification-evidence/partial-publish-incident.json` (preferring `eng/release_evidence.py partial-publish-incident` with a fail-safe `frontcomposer.partial-publish-incident.v2` fallback if the helper exits non-zero or does not produce the file). Harden `eng/release_evidence.py partial-publish-incident` (`__version__ = "4.5.9"`) to normalize malformed non-object `seal` fields to `{}` with a typed diagnostic. Authorize the updated `.github/workflows/release-evidence.yml` canonical blob in `eng/dependency-graph-policy.json` (`evaluator_authorizations.post_release`) while leaving `.github/workflows/ci.yml`, `.github/workflows/release.yml`, Builds execution pins, and DW-1740's NuGet polling topology untouched. Add end-to-end execution tests over the verbatim workflow steps in `tests/eng/test_release_contract.py` and CLI unit tests in `tests/eng/test_release_evidence_v2.py`.

</frozen-after-approval>

## Implementation Notes

- Updated `.github/workflows/release-evidence.yml` (preserving the exact `Hexalith/Hexalith.Builds` checkout ref `360a2b9c4e96809365a7de785be9a68152d5ac28`, all governance-pinned checks, no `|| true` or `continue-on-error`, and keeping DW-1740's polling deadline untouched):
  - `Require exact immutable GitHub Release`: guarded `gh api` tag-ref and annotated-tag fetches, `jq -er` tag-ref/tag-object parsing, `jq --slurpfile` aggregation, and `eng/release_contract.py publication --require-immutable` so every failure invokes `incident tag-push` / `incident github-release` before `exit 1`.
  - `Download durable release assets`: added `shell: bash`, `EXPECTED_SHA`, and `record_incident()` (invoking `eng/release_evidence.py partial-publish-incident` with a `jq` `frontcomposer.partial-publish-incident.v2` fallback when the helper exits non-zero or leaves no file); guarded `gh release download` as well as the required-asset check.
  - `Verify sealed manifest over downloaded bytes`: added `shell: bash`, `RELEASE_TAG`, and `EXPECTED_SHA`; wrapped `eng/release_evidence.py verify-manifest` so any non-zero exit writes `verification-evidence/partial-publish-incident.json` (`--phase post-seal-verification`, with `jq` fallback) before `exit 1`.
  - `Download NuGet bytes and verify exact publication`: added strict `load_json_object` (rejecting unreadable files, invalid UTF-8, invalid JSON, duplicate keys, non-finite constants, and non-object top-level values), per-row `isinstance(row, dict)` validation, guarded `package-content` stdout JSON parsing and object-shape validation, `safe_digest` (`OSError`-safe), and an outer `try / except Exception / finally` block that always writes `verification-evidence/published-byte-comparison.json` and guarantees `verification-evidence/partial-publish-incident.json` (with typed `.v2` fallback) whenever `failures` is non-empty.
  - `Verify NuGet.org repository signatures of served bytes`: added `EXPECTED_SHA`; moved `jq -er` manifest parsing inside `if [ "$status" -eq 0 ]` with captured exit status and strict validation of all 8 non-empty single-line `package_id` strings so malformed/missing/short manifests never crash before the `if [ "$status" -ne 0 ]` incident writer (also backed by a `jq` fallback).
- Updated `eng/release_evidence.py` (`__version__ = "4.5.9"`): normalized missing/null/non-object `manifest["seal"]` values in `partial_publish_incident` to `{}` with diagnostic `"manifest seal is not an object"` when a malformed `seal` member is present.
- Updated `eng/dependency-graph-policy.json`: appended the ordinally sorted `evaluator_authorizations.post_release` row for the new `.github/workflows/release-evidence.yml` canonical LF blob SHA-256 (`6df7babed728abe5a5c317e29a8cb725217c114805b1ac035085860fbee3497c`) with unchanged `reusable` / `actions` coordinates and recomputed `closure_digest`, keeping all 7 historical `post_release` rows intact.
- Added comprehensive regression tests:
  - `tests/eng/test_release_contract.py` (`ReleaseEvidenceWorkflowIncidentTests`): extracts and runs the verbatim steps from `.github/workflows/release-evidence.yml` (`Require exact immutable GitHub Release`, `Download durable release assets`, `Verify sealed manifest over downloaded bytes`, `Download NuGet bytes and verify exact publication`, `Verify NuGet.org repository signatures of served bytes`, and `Compose verification ledger record`) across missing/malformed/non-object/duplicate-key JSON, malformed `package-content` stdout, invalid `manifest.packages` rows, signature manifest errors, `gh` API/download failures, and helper-crash fallbacks.
  - `tests/eng/test_release_evidence_v2.py` (`ReleaseEvidenceCliInputTests.test_partial_publish_incident_tolerates_missing_malformed_and_bad_seal_manifests`): verifies missing, malformed, non-object, and non-object-`seal` manifests all produce valid `frontcomposer.partial-publish-incident.v1` JSON with `manifest_seal == {}` and typed diagnostics.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught and hardened two subtle edge cases before final verification:
  1. Added `|| [ ! -f verification-evidence/partial-publish-incident.json ]` to all three bash helper-fallback guards in `.github/workflows/release-evidence.yml` so the typed `frontcomposer.partial-publish-incident.v2` fallback also runs if the helper exits `0` without materializing the output file.
  2. Verified `eng/dependency-graph-policy.json` was regenerated cleanly from `HEAD` with only the final `.github/workflows/release-evidence.yml` blob SHA-256 row (no stale intermediate SHA) and preserved CRLF line endings without a UTF-8 BOM.

## Verification

- `actionlint .github/workflows/release-evidence.yml`: exited `0` with no diagnostics.
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_contract.ReleaseEvidenceWorkflowIncidentTests tests.eng.test_release_evidence_v2.ReleaseEvidenceCliInputTests.test_partial_publish_incident_tolerates_missing_malformed_and_bad_seal_manifests`: passed `6/6` test methods (all subtests green).
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_workflow_source_closure.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_release_disposition.py tests/eng/test_release_prepublish.py tests/eng/test_dependency_graph.py tests/eng/test_dependency_handoff.py`: passed `496` tests (`OK (skipped=2)` — 2 Windows-only subtests in `test_dependency_graph.py`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.ReleaseModelGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.Story124RedPhaseDefTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`: passed `146/146` (`0` errors, `0` failures, `0` skips). (Note: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore` fails solely due to the pre-existing upstream `NU1903` NuGet audit advisory on `Microsoft.Bcl.Cryptography 10.0.2`; no C# files were modified, so the existing Release test binary was executed directly per fallback validation policy.)
- `python3 eng/dependency_graph.py validate --commit <commit>` and `git diff --check` + UTF-8 BOM check: passed cleanly.
