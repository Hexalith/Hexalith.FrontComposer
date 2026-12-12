---
title: 'Run shipped module-builder validator tests in blocking Gate 2b (DW-1845)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '27c5bef465cd2c4aff88ec58a6593d094d152769'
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

**Problem:** The shipped `bmad-module-builder` validator (`validate-module.py`) has 21 focused tests in `test-validate-module.py` (tracked in both `.agents/skills/bmad-module-builder/scripts/` and `.agent/skills/bmad-module-builder/scripts/`), but repository CI workflows never execute them, allowing validator regressions or `.agents/` vs `.agent/` mirror drift to ship while all repository gates stay green.

**Approach:** Add an unconditional, non-continuing Gate 2b step (`'Gate 2b: Module-builder validator tests'`) to `jobs.build-and-test` in `.github/workflows/quality.yml` that enforces byte-for-byte parity between `.agents/` and `.agent/` copies of `validate-module.py` and `test-validate-module.py`, executes both test suites under `set -euo pipefail`, and runs a pure-stdlib structural YAML governance test suite (`tests/eng/test_module_builder_validator_gate.py`) that pins the blocking workflow gate and fails closed on regressions.

</frozen-after-approval>

## Implementation Notes

- Verified `.agents/skills/bmad-module-builder/scripts/validate-module.py`, `.agents/skills/bmad-module-builder/scripts/tests/test-validate-module.py`, and their `.agent/` mirrors are tracked in Git, byte-identical, and use Python 3.10+ standard library only (zero third-party package dependencies on `ubuntu-latest`).
- Added blocking Gate 2b step `'Gate 2b: Module-builder validator tests'` to `jobs.build-and-test` in `.github/workflows/quality.yml` (`shell: bash`, no `continue-on-error`, no `if:`), running:
  - `set -euo pipefail`
  - `diff -u .agents/skills/bmad-module-builder/scripts/validate-module.py .agent/skills/bmad-module-builder/scripts/validate-module.py`
  - `diff -u .agents/skills/bmad-module-builder/scripts/tests/test-validate-module.py .agent/skills/bmad-module-builder/scripts/tests/test-validate-module.py`
  - `python3 .agents/skills/bmad-module-builder/scripts/tests/test-validate-module.py`
  - `python3 .agent/skills/bmad-module-builder/scripts/tests/test-validate-module.py`
  - `python3 -m unittest tests/eng/test_module_builder_validator_gate.py`
- Added `tests/eng/test_module_builder_validator_gate.py` (pure Python stdlib structural YAML parser + `unittest` suite, avoiding any `.cs` changes while upstream `NU1903` advisories `GHSA-jhxf-6qff-p2jg` / `GHSA-mr7c-36pq-2g89` on `System.Text.Json 11.0.0` and `Microsoft.Bcl.Cryptography 10.0.2` are active in central package pins) asserting:
  - `pull_request` and `push` triggers cover `main` without `paths` or `paths-ignore` filters
  - `jobs.build-and-test` is unconditional and non-continuing
  - `'Gate 2b: Module-builder validator tests'` exists once, is unconditional and non-continuing, pins `shell: bash`, and matches the exact expected command sequence
  - both `validate-module.py` and `test-validate-module.py` exist on disk and are byte-identical across `.agents/` and `.agent/`
  - negative controls fail closed on missing triggers, negated `main` branch, `paths` filters, `continue-on-error` (including quoted `'false'`), `if:` conditions, wrong shell, swallowed exit codes (`|| true`), missing mirror diffs, duplicate steps, and file drift/deletion.

## Plan Change Log

- Switched the structural workflow governance test from `CiGovernanceTests.cs` to `tests/eng/test_module_builder_validator_gate.py` (invoked directly by the blocking Gate 2b step) because live upstream `NU1903` advisories (`GHSA-jhxf-6qff-p2jg` and `GHSA-mr7c-36pq-2g89`) block Release .NET builds without disabling `NuGetAudit` or bumping `references/Hexalith.Builds`; zero unverified `.cs` changes are committed and the CA1707 inventory seal remains untouched.

## Review Triage Log

- Self-review caught a single-quote escape (`''`) off-by-one skip in `_split_mapping_line` (rewrote as a `while` loop advancing by 2 on `''`), tightened `#` comment detection inside `_flow_is_balanced` to require leading whitespace or start-of-line, and added negative-control assertions for negated `main` branch, wrong `shell`, duplicate step across jobs, and `validate_shipped_validator_files` drift/missing-file failure modes.

## Verification

- Exact Gate 2b bash block (`diff -u` parity checks + both `test-validate-module.py` suites + `tests/eng/test_module_builder_validator_gate.py`): passed (`21 passed, 0 failed` for `.agents/...`, `21 passed, 0 failed` for `.agent/...`, `5 passed, 0 failed` for `test_module_builder_validator_gate.py`).
- `python3 -m unittest tests/eng/test_ci_governance.py tests/eng/test_workflow_source_closure.py tests/eng/test_module_builder_validator_gate.py -v`: passed `27/27` tests (`0` failures, `0` skips).
- `git diff --check`, UTF-8 BOM check, `bash eng/check-committed-files.sh --staged`, and `npx --no -- commitlint --edit <tmp_file>`: all passed cleanly.
