---
title: 'DW-1823 Confine evaluation fixtures'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Fixture resolution and staging can accept paths outside trusted roots or paths that write outside the evaluation workspace.

**Approach:** Require fixture sources to stay in the selected skill or configured evaluation roots and destinations to stay in the per-case workspace. Reject escape attempts before adapter execution while preserving ordinary relative fixtures.

</frozen-after-approval>

## Implementation Notes

- The quality runner validates selected cases' fixture paths before adapter lookup, run-directory creation, or worker submission. The search order stays project then cases directory, with the primary skill directory as a final fallback. Baseline and variant configurations reuse one resolved plan per case.
- Fixture staging preserves relative filenames and nested directories. Rooted or traversing paths, symlinks out of the trusted source roots, and symlink redirects out of the case workspace fail closed. A safe but missing fixture keeps its warning.
- Updated the runner, eval-format reference, and identical regression tests in `.agent`, `.agents`, and `.claude`.
- Ran `run-with-temp bash -c 'set -e; for mirror in .agents .agent .claude; do PYTHONDONTWRITEBYTECODE=1 python3 -m pytest -q -p no:cacheprovider "$mirror/skills/bmad-eval-runner/scripts/tests"; done'`. Each mirror passed all 29 tests. Mirror byte comparison and `git diff --check` passed.

- Review follow-up: preflight rejects duplicate and file/directory destination conflicts. The runner stages every selected job before starting adapter workers, rechecks canonical source paths for redirects, and opens fixture destinations exclusively to avoid overwriting existing files or hard links.
- Added regressions for redirected sources and destinations, a late staging failure that blocks all worker creation, and a filtered variant run that sees identical fixture snapshots while preserving prompt composition. Reran the same command after these changes, with 38 tests passing per mirror. Mirror byte comparison and `git diff --check` passed.

## Review Triage Log

- High, patched — stage all selected fixture destinations before any adapter job and return an input failure on rejection.
- High, patched — recheck canonical source paths at staging and prepare all configurations before adapters can change the inputs. Arbitrary concurrent external filesystem changes are outside the runner's ownership.
- High, patched — create destinations exclusively so existing hard links or regular files cannot be overwritten.
- Medium, patched — reject duplicate and file/directory destination collisions in fixture preflight.
- Medium, deferred to DW-1824 — the existing skill staging helper can accept a directory created by fixtures. That item will make stage ownership explicit and reject collisions.
- Medium, patched — cover variant mode with primary-root inputs and selection that excludes an invalid fixture case.
