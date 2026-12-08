---
title: "Preserve strict story commit attribution (DW-1891)"
type: bugfix
ticket: ""
created: "2026-12-08"
status: built
baseline_revision: "533683bbda8fd927270f5202d8aff737f39704b6"
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: []
review_loop_iteration: 0
context: ["AGENTS.md", "docs/reference/story-artifact-validation.md"]
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem:** A numbered story using the strict artifact gate can fail review when an implementation commit touches its File List without the Story ID in its subject. The attended build guidance did not explain this until review, if at all.

**Approach:** Preserve the artifact validator's existing commit-attribution and path rules throughout the full and oneshot attended build routes, including the context-free coding handoff. Require the story ID in authorized delivery commit subjects only when a plan uses the strict gate, and rerun that gate against the final commit. Do not change the validator, create new interim commits, or impose strict validation on other plans.

</frozen-after-approval>

## Implementation Notes

The full-route template puts the rule before the implementation handoff and
records the constraint in the plan for the implementer. The oneshot template
provides the rule before starting edits. Both completion paths apply the same
subject and path requirements and recheck strict plans after the final commit.
The Claude entry point is a tracked symlink to the canonical skill files.
Validate the rendered instructions locally for each route through each entry
point. This is agent-tooling verification, not an added product CI gate.

## Plan Change Log

## Review Triage Log

## Verification

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 .agents/skills/bmad-build/tests/test_story_commit_guidance.py -v` passed (1 test across four route/entry point combinations).
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest eng.tests.test_validate_story_artifacts` ran 268 tests (266 passed, 2 skipped).
- `git diff --check` passed for the item paths.
