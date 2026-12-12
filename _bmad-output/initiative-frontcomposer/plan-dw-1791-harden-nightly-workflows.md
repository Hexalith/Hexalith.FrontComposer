---
title: 'Harden nightly benchmark, mutation, and CI-duration telemetry workflows (DW-1791)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'e049ea6ef85b8ade70bbbf7f87b11c8152416862'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 1
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** All three nightly workflows (`.github/workflows/nightly.yml`, `.github/workflows/mutation-property-nightly.yml`, and `.github/workflows/quarantine-governance-nightly.yml`) and their backing Python helpers (`.github/scripts/ci_governance.py`, `eng/llm_benchmark.py`, and `eng/run-lifecycle-property-suite.ps1`) contained deterministic failure, timeout, and telemetry-inflation defects:
- `quarantine-governance-nightly.yml` queried `gh run list --workflow CI` without `--status completed` or `startedAt`, computing `updatedAt - createdAt` (which turns retried or queued runs into multi-hour bogus durations and false 15-minute CI-diet breaches), crashed on empty/failed `gh run list` output or missing/malformed `quarantine-summary.json`, misclassified `"missing evidence"` / `"invalid evidence"` as `"no-quarantined-tests"`, duplicated `$GITHUB_STEP_SUMMARY` output, ran `gh auth setup-git` unconditionally, passed `--apply` on non-protected manual dispatches, and omitted `--no-artifact-post-processing` on SDK 11 solution-level `dotnet test`.
- `nightly.yml` lacked an explicit project-scoped Release restore/build step and `--no-artifact-post-processing` on benchmark contract tests, ran `dotnet test` under `if: always()` even on cancelled or failed setup, omitted artifact retention bounds, and `eng/llm_benchmark.py` exited via `SystemExit` without writing `--output` when a budget file or budget artifact was malformed JSON (and misclassified valid `<80%` runs as `invalid-evidence`).
- `mutation-property-nightly.yml` gave the non-mutating `source-tools-mutation` aggregate job a 6-hour (`360`-minute) timeout, validated the 3 `FRONTCOMPOSER_HAPPY_CONTROL_*` repo variables only *after* 10 minutes of checkout/apt/dotnet/Stryker compilation with no error message, re-restored inside `lifecycle-properties` (`eng/run-lifecycle-property-suite.ps1`), and ran `validate-property-artifacts.ps1` even on cancelled/failed setup.
- All three nightly workflows referenced mutable `Hexalith/Hexalith.Builds/Github/initialize-build@main` instead of the sealed `references/Hexalith.Builds` commit `e4c75d97deb0a22ea277dcffe4712f65ba62aad0`.

**Approach:** Harden `.github/scripts/ci_governance.py` (`build-reintroduction-evidence`, `normalize-gh-runs`, and `duration-monitor`), `eng/llm_benchmark.py` (`budget-status` and `run-benchmark`), `eng/run-lifecycle-property-suite.ps1` (`-NoRestore` and `--no-artifact-post-processing`), and all three nightly workflows (pinning `initialize-build` to `e4c75d97deb0a22ea277dcffe4712f65ba62aad0`, scoping step conditions, bounding timeouts, and removing fragile inline Python heredocs). Add comprehensive offline unit and workflow-contract regression tests in `tests/eng/test_ci_governance.py` and verify with `actionlint`, `eng/dependency_graph.py validate`, the `tests/eng/` suites, and the prebuilt `.NET` governance test suites without touching any AD-13 governed workflow (`ci.yml`, `release.yml`, `release-publish.yml`, `release-evidence.yml`) or `references/Hexalith.*` submodules.

</frozen-after-approval>

## Implementation Notes

- **`.github/scripts/ci_governance.py`**:
  - Added `NON_TERMINAL_OR_EXCLUDED_CONCLUSIONS` and `_parse_iso_utc()` to reject naive/invalid timestamps and exclude non-terminal/unknown conclusions (`""`, `cancelled`, `skipped`, `unknown`, `in_progress`, `queued`, `waiting`, `pending`, `stale`, `requested`) from full-CI breach evaluation.
  - Added `build-reintroduction-evidence` subcommand: deletes any stale `--output-evidence` before deciding; gracefully handles missing, malformed, or non-object `quarantine-summary.json`; never misclassifies `"missing evidence"` or `"invalid evidence"` as `"no-quarantined-tests"`; emits normalized `reintroduction-evidence.json` only for valid quarantine results.
  - Added `normalize-gh-runs` subcommand: handles collection failures and missing/empty/malformed raw `gh run list` JSON with structured diagnostics; filters out non-completed runs and non-terminal conclusions; prefers `startedAt` over `createdAt` (falling back to `createdAt` only when `startedAt` is absent); clamps negative durations to `0`.
  - Hardened `duration-monitor`: clamps `duration_seconds` to `>= 0` (rejecting booleans/non-integers), filters out `NON_TERMINAL_OR_EXCLUDED_CONCLUSIONS` case-insensitively, and surfaces collection diagnostics in JSON and Markdown summaries.
- **`.github/workflows/quarantine-governance-nightly.yml`**:
  - Pinned `Hexalith/Hexalith.Builds/Github/initialize-build@e4c75d97deb0a22ea277dcffe4712f65ba62aad0`.
  - Added `id: restore_build` and gated `Run quarantined tests for reintroduction evidence` on `!cancelled() && steps.restore_build.outcome == 'success'`, adding `--no-artifact-post-processing` after `--report-xunit-trx`.
  - Removed duplicate `cat artifacts/quarantine/quarantine-summary.md >> "$GITHUB_STEP_SUMMARY"` (`summarize-quarantine` already writes `$GITHUB_STEP_SUMMARY` before returning exit code 1).
  - Replaced fragile inline Python heredocs with `ci_governance.py build-reintroduction-evidence` and `ci_governance.py normalize-gh-runs`, querying `gh run list --workflow ci.yml --branch main --status completed --limit 20 --json databaseId,headSha,createdAt,startedAt,updatedAt,status,conclusion` with `set -euo pipefail`, error capture, trusted-branch-gated `--apply` and `gh auth setup-git`, safe `nightly-evidence.json` generation with non-negative duration clamping, and `if-no-files-found: warn` on artifact upload.
- **`eng/llm_benchmark.py` and `.github/workflows/nightly.yml`**:
  - Hardened `budget_status` and `run_benchmark` so malformed/non-object budget JSON or budget artifacts fail closed (`budget-unknown` / `budget-blocked`, exit `2`) while still writing `--output`; added finite-float, strict-boolean, and timezone-aware checks; classified valid runs below 80% pass rate as `below-target`.
  - Pinned `Hexalith/Hexalith.Builds/Github/initialize-build@e4c75d97deb0a22ea277dcffe4712f65ba62aad0`, added explicit project-scoped Release restore + build before `--no-build --no-artifact-post-processing` benchmark contract tests, gated test execution on `!cancelled() && steps.build_benchmark_tests.outcome == 'success'`, appended budget/classification metrics to `$GITHUB_STEP_SUMMARY`, and added `retention-days: 14` + `if-no-files-found: warn`.
- **`.github/workflows/mutation-property-nightly.yml` and `eng/run-lifecycle-property-suite.ps1`**:
  - Pinned all three `Hexalith/Hexalith.Builds/Github/initialize-build` references to `e4c75d97deb0a22ea277dcffe4712f65ba62aad0`.
  - Bounded `source-tools-mutation` aggregate job `timeout-minutes` from `360` to `45` and moved `Require a reviewed candidate control pointer` ahead of checkout/apt/dotnet/Stryker compilation with explicit stderr diagnostics.
  - Added `[switch] $NoRestore` and `--no-artifact-post-processing` to `eng/run-lifecycle-property-suite.ps1`, passed `-NoRestore` from `lifecycle-properties`, gated `Validate property artifacts` / `Property Summary` on `!cancelled() && steps.restore_packages.outcome == 'success'`, and set `if-no-files-found: warn` on `Upload property artifacts`.
- **`tests/eng/test_ci_governance.py`**:
  - Added 4 regression test classes (`QuarantineReintroductionEvidenceBuilderTests`, `CiDurationTelemetryNormalizationTests`, `LlmBenchmarkResilienceTests`, `NightlyWorkflowReliabilityContractTests`) covering all failure modes, negative controls, and workflow pins.

## Review Triage Log

- Self-review found a fail-open edge case in `eng/llm_benchmark.py`: checking `data.get("retry_storm_detected") is True` would treat non-boolean truthy values (e.g. `"true"` or `1`) as no retry storm. Tightened to require `data.get("retry_storm_detected", False) is False` (strict literal `False` when present) and added the `non-boolean-retry-storm` negative-control subtest in `tests/eng/test_ci_governance.py`.
- Verified CRLF line endings and zero UTF-8 BOMs across all modified files, and confirmed no AD-13 governed workflow (`ci.yml`, `release.yml`, `release-publish.yml`, `release-evidence.yml`) or `references/Hexalith.*` submodule was modified.

## Verification

- `actionlint .github/workflows/nightly.yml .github/workflows/mutation-property-nightly.yml .github/workflows/quarantine-governance-nightly.yml`: passed (`0` errors).
- `python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"`: passed (`ok: true`, `76` edges, `9` selectors validated).
- `python3 -m unittest tests/eng/test_ci_governance.py tests/eng/test_mutation_artifact_publication.py tests/eng/test_stryker_compat.py tests/eng/test_trace_mutation_run.py tests/eng/test_workflow_source_closure.py tests/eng/test_release_contract.py tests/eng/test_release_prepublish.py`: passed (`181/181` tests, `0` failures).
- `python3 -m unittest tests/eng/test_dependency_graph.py`: passed (`225` tests run, `0` failures, `2` pre-existing skips).
- Re-run after self-review refinement (`python3 -m unittest tests/eng/test_ci_governance.py tests/eng/test_release_prepublish.py` + targeted `CiGovernanceTests`): passed (`58/58` Python tests, `0` failures; targeted C# tests all passed).
- Prebuilt `.NET` governance suites (`DiffEngine_Disabled=true dotnet exec tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll`):
  - `ReleaseModelGovernanceTests`: `13/13` passed (`0` errors, `0` failed, `0` skipped).
  - `Story124RedPhaseDefTests`: `11/11` passed (`0` errors, `0` failed, `0` skipped).
  - `CiGovernanceTests`: `122/122` passed (`0` errors, `0` failed, `0` skipped).
- Note on `tests/eng/test_mutation_triage.py`: unrelated local gitignored `artifacts/mutation/replay-3297cbdc-20261128T084753Z/` scratch files in the workspace trigger a pre-existing `setUpClass` replay-commit mismatch against the committed `a131f8bb` ledger; untouched because preserving user workspace artifacts is required and clean CI checkouts do not contain `artifacts/`.
- `git diff --check`, `bash eng/check-committed-files.sh --staged`, and `npx --no -- commitlint --edit <tmpfile>`: all passed cleanly.
