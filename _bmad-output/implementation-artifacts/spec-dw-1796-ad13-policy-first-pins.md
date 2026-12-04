---
title: 'DW-1796 document AD-13 Builds execution pin activation'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The architecture separates catalog and execution identities but does not tell maintainers how to pre-authorize a future Builds execution pin. The incident that prompted the deferred entry recorded an older soft-deferral path.

**Approach:** Document separate policy and workflow landings, verification against the actual push base, and the current fail-closed behavior. Link the project context to that procedure without changing any pin, policy, workflow, or runtime behavior.

</frozen-after-approval>

## Implementation Notes

- Describe a policy-only push on `main` followed by a separately activated pin-change push. Verify both the existing and future exact closure under the policy selected by the prospective `github.event.before`. Check the draft's closure against the independently reviewed bytes rather than interpreting `draft-evaluator` exit 0 as approval.
- Keep catalog-only gitlink changes outside the execution-pin activation sequence. Mark the incident's soft-deferral as historical and document current `create-ci` exit 1 plus the workflow's failure on a legacy exit 2.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_dependency_handoff.py` passed all 24 cases, including exact base, unauthorized candidate-only policy, suppressed handoff, and nonzero workflow-exit fixtures. Focused story artifact validation, all three new local link targets, and `git diff --check` passed.
- After review, ran both the dependency-handoff and workflow-source-closure fixture modules in one `run-with-temp` job. All 35 tests passed. Rechecked four added documentation links and focused story-artifact hygiene.

## Review Triage Log

- Medium, fixed: scope the exact `before` selector and draft command to push CI. Release inherits the authenticated CI handoff's policy and post-release has a distinct adopted selector with NC-6 still open.
- Medium, fixed: explain AD-12's committed future-caller fixture and the no-fixture rule for a new same-repository reusable publisher blob. Label those requirements as adopted policy rather than completed runtime integration.
- Medium, fixed: use the exact-object workflow closure collector and projector to derive the reviewed CI row independently. The draft's stdout match signal is not proof of the closure it copies from policy.
