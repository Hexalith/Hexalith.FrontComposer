---
title: 'DW-1824 Confine evaluation adapter skill staging'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The quality evaluation runner uses the adapter's skill directory as a path without validating its containment.

**Approach:** Require the configured skill staging directory and the staged skill entry to remain under the case workspace. Reject invalid adapter paths before loading or invoking the runtime.

</frozen-after-approval>

## Implementation Notes

- The quality runner validates the adapter's portable slash-separated `skill_dir` before generating output, creates the run directory exclusively with a randomly suffixed ID outside both skill sources, and checks the resolved run, case, and discovery roots for symlinks or non-directory ancestors. All configurations finish staging before any adapter jobs run.
- Each staged skill is a fresh local copy rather than a writable alias to the source. Existing entries, fixture collisions, and source links that are external, dangling, or cyclic are rejected. Contained source links are copied as contents.
- Baseline validates both configurations and passes the same configured fixtures into both, omitting only the selected evaluation skill from the bare workspace. Same-named primary and variant skill directories are copied independently. No-adapter mode is unchanged.
- Verified the whole eval-runner test directory in each shipped mirror with `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m pytest -q -p no:cacheprovider <mirror>/skills/bmad-eval-runner/scripts/tests` (82 passed each). Mirror comparison and `git diff --check` passed.

## Review Triage Log

- Medium, patched — validate every existing discovery-path component, including the bare configuration where no copy exercises mkdir.
- Medium, patched — reject a run workspace beneath either selected source before any output is written.
- Medium, patched — run IDs have a random suffix and the runner still creates the directory exclusively.
- Medium, patched — adapter discovery paths use portable forward-slash components and reject platform-specific root spellings.
- Maybe-false, rejected as low — staging completes before any adapter runs. Reaching the remaining source check-to-copy race would require concurrent external modification of an explicitly selected source tree.
- Low, rejected — a failed copy can leave diagnostics in the owned run directory, but is never passed to an adapter or reused. Transactional publication is not justified for these retained failed-run artifacts.
- Medium, clarified — bare omits the selected skill only and retains the same explicitly requested fixtures as its comparator.
- Medium, patched — verify independently staged primary and variant contents even for source trees with the same basename.
