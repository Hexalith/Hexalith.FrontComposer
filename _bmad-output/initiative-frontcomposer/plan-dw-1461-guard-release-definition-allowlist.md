---
title: 'Guard release definition file allowlist against drift (DW-1461)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '176b4160ebc9e625635983441c4371807f4bc117'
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

**Problem:** `RELEASE_DEFINITION_FILES` in `eng/release_evidence.py` is an explicit hardcoded allowlist with no automated completeness or hygiene guard. Auditing `.github/workflows/release.yml`, `.github/workflows/release-publish.yml`, `.github/workflows/release-evidence.yml`, `.releaserc.json`, and their transitively invoked/imported scripts revealed 16 release-critical files missing from `RELEASE_DEFINITION_FILES` (plus `.github/workflows/release-publish.yml` previously omitted from `FALLBACK_INVALIDATION_FILES`), allowing release-pipeline drift to go undetected by manifest fingerprinting and fallback invalidation.

**Approach:** Expand `RELEASE_DEFINITION_FILES` (and keep `FALLBACK_INVALIDATION_FILES` in exact parity minus the two excluded package-version catalogs) to cover every genuinely release-critical file while keeping the fail-closed static list, bump `eng/release_evidence.py` `__version__` to `4.5.6`, add pure-stdlib transitive discovery and allowlist auditing helpers (`discover_release_definition_files` and `audit_release_definition_files`) with narrow exact-path-only exclusions, and enforce completeness, hygiene, Git tracking, fallback parity, and negative controls in `tests/eng/test_release_evidence_v2.py` (blocking Gate 2b).

</frozen-after-approval>

## Implementation Notes

- Audited `.github/workflows/release.yml`, `.github/workflows/release-publish.yml`, `.github/workflows/release-evidence.yml`, `.releaserc.json`, and all transitively imported/invoked scripts (`eng/*.py`, `eng/*.mjs`, `eng/verify-candidate-packages.cs`, `scripts/*.py`) and discovered **16 missing release-critical files**, all added to `RELEASE_DEFINITION_FILES` (36 total, grouped cleanly, zero duplicates, all regular Git-tracked files):
  - Workflows: `.github/workflows/quality.yml`, `.github/workflows/release-evidence.yml`
  - Release & tooling config: `.config/dotnet-tools.json`, `.gitmodules`, `global.json`
  - Engineering scripts: `eng/llm_benchmark.py`, `eng/release_compatibility.py`, `eng/release_disposition.py`, `eng/verify-candidate-packages.cs`
  - Packaging & consumer-validation scripts: `scripts/pack-release-packages.py`, `scripts/validate-consumer-package-references.py`, `scripts/validate-nuget-packages.py`
  - Compatibility & benchmark contracts: `docs/diagnostics/compatibility-suppressions.json`, `docs/skills/frontcomposer/benchmark-prompts/v1/prompt-set.json`
  - Solution & NuGet config: `Hexalith.FrontComposer.slnx`, `nuget.config`
- Reconciled `FALLBACK_INVALIDATION_FILES` (34 total) to exact parity with `RELEASE_DEFINITION_FILES` minus `Directory.Packages.props` and `references/Hexalith.Builds/Props/Directory.Packages.props` (also closing the pre-existing omission of `.github/workflows/release-publish.yml` from `FALLBACK_INVALIDATION_FILES`), while keeping `references/Hexalith.Builds/Props/Directory.Packages.props` outside the `FALLBACK_INVALIDATION_FILES`..`APPROVAL_MATRIX` slice checked by `CiGovernanceTests`.
- Bumped `eng/release_evidence.py` `__version__` from `4.5.5` to `4.5.6` and left `LEGACY_MANIFEST_RELEASE_DEFINITION_FILES` untouched so historical v2 fixtures remain valid.
- Added pure-stdlib helpers in `eng/release_evidence.py`:
  - `RELEASE_DEFINITION_ENTRYPOINTS`, `FALLBACK_EXCLUDED_PACKAGE_CATALOG_FILES`, `RELEASE_DEFINITION_EXCLUSIONS` (exact paths only with rationales; never wildcards — accounting for self-version-sealed `eng/release_evidence.py`, operational `.github/release-evidence-recovery.json`, and the 8 product + 7 test `.csproj` references).
  - `discover_release_definition_files`: BFS over release workflows (comment-stripped YAML/shell + workflow API refs + implicit `npm ci` / `npx semantic-release` / `dotnet tool restore`), `.releaserc.json` (JSON structural walk), Python scripts (`ast.parse` absolute + relative imports, `importlib.import_module` including relative `package=`, dynamic `Path`/`os.path.join` joins + top-level constant bindings, non-docstring string paths; scans only local imports of `eng/release_evidence.py` to avoid circular self-reference), and `.mjs`/`.js` local ES imports.
  - `audit_release_definition_files`: validates entrypoint existence, allowlist normalization/uniqueness/regular-file/Git-tracking (including root-declared `160000` submodule files), self-helper exclusion, exact-path-only exclusions, completeness against discovered files, and `FALLBACK_INVALIDATION_FILES` parity.
- Added `ReleaseDefinitionAllowlistDriftGuardTests` (5 test methods with subtests) in `tests/eng/test_release_evidence_v2.py` covering the live repository audit, comment/docstring non-false-positive checks, and fail-closed negative controls for synthetic workflow/releaserc additions, Python absolute/relative/dynamic imports, `Path`/`os.path.join` joins, `.mjs` relative imports, `release_evidence.py` self-helper local imports, missing/duplicate/unnormalized/symlink/untracked entries, wildcard exclusions, and fallback parity drift.
- Kept `.cs` files untouched per environment scope (upstream `NU1903` advisories on `System.Text.Json 11.0.0` / `Microsoft.Bcl.Cryptography 10.0.2` in central package pins).

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught four edge cases and fixed all of them before final verification:
  1. `_strip_yaml_or_shell_comment` could previously toggle single-quote state on mid-word apostrophes in unquoted YAML scalars (e.g., `Verify owner's config # comment`); restricted quote opening to whitespace/delimiter boundaries and handled YAML `''` escapes, with regression coverage in `test_drift_guard_ignores_comments_and_docstrings_without_false_positives`.
  2. `_resolve_python_local_imports` now resolves relative `importlib.import_module(".rel_dyn", package="eng")` calls, covered by `test_drift_guard_fails_closed_when_synthetic_script_adds_unlisted_import_or_path_join`.
  3. `_extract_python_code_path_candidates` now matches `["dotnet", "tool", "restore", ...]` prefixes rather than exact 3-element lists only.
  4. Workflow, `.releaserc.json`, and Python path/import scanners now preserve the referenced `normalized` path (while still confining `resolve()` inside `root`) rather than silently collapsing a symlink reference onto its target path.

## Verification

- `python3 -m unittest tests/eng/test_release_evidence_v2.py -v`: passed `121/121` tests (`0` failures, `0` skips).
- `python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py tests/eng/test_pack_release_packages.py tests/eng/test_ci_governance.py tests/eng/test_workflow_source_closure.py -v`: passed `338/338` tests (`0` failures, `0` skips).
- `python3 eng/release_evidence.py classify-fixtures --fixtures tests/ci-governance/fixtures/release-readiness-cases.json`, `verify-manifest --no-root` on `release-manifest-structure-valid.json`, and `tests/ci-governance/stage_release_state.py publish` + live `verify-manifest` round-trip: all passed.
- `git diff --check`, UTF-8 BOM check, `bash eng/check-committed-files.sh --staged`, and `npx --no -- commitlint --edit <tmp_file>`: all passed cleanly.
