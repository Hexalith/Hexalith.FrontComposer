---
title: 'DW-1825 Validate evaluation case IDs'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Case IDs flow into result and artifact paths without uniqueness or path-safety checks.

**Approach:** Validate required unique portable path-segment IDs for the whole cases manifest before filtering, creating outputs, or running jobs.

</frozen-after-approval>

## Implementation Notes

- Validate the manifest's object rows and IDs in `load_cases` before applying `--case-ids`, planning fixtures, looking up the adapter, or creating output. Malformed manifests return input error 2.
- Limit IDs to portable single path segments, reuse Windows device-name detection, and reject case-fold collisions while preserving the original ID in filters, directories, timing, and results.
- Updated the eval-format reference and added regression tests for invalid filtered-out rows, duplicate IDs, portable length boundaries, and exact artifact names in repeated runs. The runner, docs, and tests match across all three shipped mirrors.
- Each mirror's eval-runner suite passed 111 tests using `run-with-temp uv run --with pytest python -B -m pytest -q -p no:cacheprovider <mirror>/skills/bmad-eval-runner/scripts/tests`. `git diff --check` passed.
- Review follow-up: reject empty comma-separated selectors and IDs that do not exactly match the manifest before staging. Error messages identify the offending row or selector position and report the violated rule without echoing invalid manifest ID contents. The same full suites passed 126 tests in each mirror after this follow-up.

## Review Triage Log

- Medium, patched — each explicit selector must be nonempty and exactly match a manifest ID before outputs or adapter discovery.
- Medium, deferred — the existing JSON decoder takes the last member when an object repeats a key. Manifest row uniqueness is now checked on decoded rows, and changing duplicate-property handling is a separate input-format decision.
- Medium, patched — invalid ID errors state the specific rejected rule and row without echoing unbounded input.
