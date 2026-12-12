---
title: 'Restore executability of ReviewVerifierTests via re-homed review_completion seam (DW-1708)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '11e0dd02cb308e68ce1efce7080f1c20b16f8458'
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

**Problem:** `ReviewVerifierTests` in `eng/tests/test_validate_story_artifacts.py` is the only test coverage verifying that a story artifact validation failure blocks review completion with `reason == "artifact_validation_failed"`. Both tests were unconditionally skipped via `@unittest.skipUnless` because `.agents/skills/bmad-story-automator/src/story_automator/core/success_verifiers.py` is no longer present in this repository, leaving promotion-blocking behavior completely unverified in local runs and CI Gate 2b.

**Approach:** Re-home the fail-closed `review_completion(project_root, story_key, ...)` verifier seam directly into `eng/validate-story-artifacts.py` using pure Python stdlib (strict `development_status:` parser for `sprint-status.yaml`, safe `story_key` / symlink / path-confinement checks, fail-closed artifact-validation subprocess gate routed through `run_subprocess`), remove the `@unittest.skipUnless` decorator and dead `STORY_AUTOMATOR_SRC` constant from `eng/tests/test_validate_story_artifacts.py`, wire `ReviewVerifierTests` to `VALIDATOR_MODULE.review_completion`, and expand `ReviewVerifierTests` with positive and fail-closed negative coverage.

</frozen-after-approval>

## Implementation Notes

- Re-homed `review_completion(project_root, story_key, *, timeout_seconds=120.0)` and its pure-stdlib helpers (`_is_safe_review_story_key`, `_contains_disallowed_yaml_control`, `_parse_review_yaml_scalar`, `_parse_review_yaml_key_row`, `_parse_review_sprint_status`, `_run_review_artifact_validation_gate`) into `eng/validate-story-artifacts.py`:
  - Rejects invalid, empty, whitespace, control-character, or path-traversal `story_key` values (`reason="invalid_story_key"`) and missing/non-directory `project_root` values (`reason="invalid_project_root"`).
  - Resolves `_bmad-output/implementation-artifacts/sprint-status.yaml` under `project_root` and fails closed on missing (`sprint_status_missing`), unreadable/directory/symlink-escaping (`sprint_status_unreadable`), or malformed (`sprint_status_invalid`) files.
  - Parses `development_status:` deterministically without external YAML dependencies, handling comments, single/double-quoted keys and values, `development_status:` section scoping, and failing closed on missing/duplicate `development_status:` mappings, duplicate keys (including quoted vs. unquoted duplicates), unsupported lifecycle statuses, empty/comment-only values, unterminated quotes, trailing non-comment text, tabs, inconsistent indentation, sequence items under `development_status:`, and garbled top-level YAML lines.
  - Returns `verified=False, reason="workflow_not_complete"` when the story key is absent from `development_status` or its lifecycle status is not `"done"` (including `review`, `in-progress`, `ready-for-dev`, `backlog`, `blocked`, and the `in-review` alias).
  - When status is `"done"`, runs `<project_root>/eng/validate-story-artifacts.py --project-root <root> --story _bmad-output/implementation-artifacts/<story_key>.md` via the module's single `run_subprocess` boundary (extended with an optional `timeout: float | None = None` keyword parameter) and fails closed with `reason="artifact_validation_failed"` on missing story markdown, missing validator script, symlink escapes outside `project_root` / implementation artifacts, non-zero exit codes, timeouts, or `OSError` execution failures. Returns `verified=True, reason="verified"` with `artifactValidationOutput` when the validator exits `0`.
- Updated `eng/tests/test_validate_story_artifacts.py`:
  - Removed the dead `STORY_AUTOMATOR_SRC` constant and the `@unittest.skipUnless(...)` decorator on `ReviewVerifierTests`.
  - Wired both original tests (`test_incomplete_review_reports_workflow_not_complete` and `test_artifact_validation_failure_prevents_done_review_completion`) to `VALIDATOR_MODULE.review_completion`, updating the latter fixture's `File List` to list the story file so the validator reports the unlisted `src/owned.txt` (matching the post-`76a166ae` empty-File-List contract already pinned by `test_absent_and_empty_file_lists_ignore_checkout_roots_and_dirty_paths`).
  - Added 10 additional tests in `ReviewVerifierTests` (12 total, 0 skipped): empty-File-List failure, positive `done` verification with comments/quoted values/section scoping, non-`done` statuses and absent story key, missing `sprint-status.yaml`, missing validator script, missing story markdown, malformed `sprint-status.yaml` and duplicate keys (17 subtests), invalid/path-traversal `story_key` (11 subtests), invalid `project_root` and symlink escapes, and validator timeout / `OSError` / invalid `timeout_seconds` handling.
- Confirmed `.github/workflows/quality.yml` Gate 2b already runs `python3 -m unittest eng.tests.test_validate_story_artifacts` (no workflow edits needed).

## Plan Change Log

- None.

## Review Triage Log

- Self-review and full-suite verification caught four issues, all fixed before final verification:
  1. `_run_review_artifact_validation_gate` initially called `subprocess.run` directly, violating `DocumentParsingHardeningTests.test_every_git_invocation_routes_through_the_module_boundary`; extended `run_subprocess` with optional `timeout: float | None = None` and routed the gate through `run_subprocess` (and mocked `VALIDATOR_MODULE.run_subprocess` in tests).
  2. `_parse_review_sprint_status` initially treated a column-0 YAML sequence item (`- 1-1-validator-fixture: done`) under `development_status:` or a garbled colon-less top-level line as the end of the mapping rather than malformed YAML; added explicit fail-closed checks and subtests for both.
  3. `review_completion` now rejects non-finite (`NaN`, `Inf`) and non-numeric `timeout_seconds` values in addition to `bool` and `<= 0`, with regression coverage.
  4. `test_artifact_validation_failure_prevents_done_review_completion` had rotted while skipped because commit `76a166ae` narrowed empty-File-List diagnostics to omit dirty paths; updated the fixture to provide a partial `File List` (asserting `"src/owned.txt"` in `artifactValidationOutput`) and added a dedicated `test_empty_file_list_prevents_done_review_completion` test for the empty-File-List failure path.

## Verification

- `python3 -m unittest eng.tests.test_validate_story_artifacts.ReviewVerifierTests -v`: passed `12/12` tests (`0` failures, `0` skipped).
- `python3 -m unittest eng.tests.test_validate_story_artifacts.ReviewVerifierTests eng.tests.test_validate_story_artifacts.DocumentParsingHardeningTests.test_every_git_invocation_routes_through_the_module_boundary -v`: passed `13/13` tests (`0` failures, `0` skipped).
- `python3 -m unittest eng/tests/test_validate_story_artifacts.py`: `277/278` passed, `0` skipped, `1` pre-existing unrelated failure (`RepositoryIntegrityTests.test_consistent_fixture_and_live_repository_pass` due to `tickets.py status` earlier initiative layout).
- `git diff --check` and UTF-8 BOM check on all modified/created files: passed cleanly.
