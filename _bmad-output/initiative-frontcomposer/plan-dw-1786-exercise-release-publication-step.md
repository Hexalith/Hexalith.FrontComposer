---
title: 'Exercise the release publication step end to end (DW-1786)'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '62bc6d7ebd2236f582e27385aaf751ec00d2ab05'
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

**Problem:** Publication has validator unit and CLI tests, but no fixture drives the real `verify-publication` Bash step through GitHub response handling, jq evidence, and Python validation together.

**Approach:** Load the step with the existing locked YAML parser, execute its Bash body in a disposable checkout-shaped directory, and replace only `gh` with a fixture responder. Require exact tag and immutable release proof before any success summary is written. Keep the workflow, runtime contract, and dependencies unchanged.

</frozen-after-approval>

## Implementation Notes

The existing Python release-contract suite is already called after root `npm ci` in Quality, so this needs no workflow or package changes. The workflow fixture runs real Bash, jq, and the repository CLI without inherited credentials or live GitHub access.

The original implementation baseline was `8ad08a9f7f212cb237ad2a73be1ee8453629e1a3`. The final history replays the same release test change after its equivalent commit with the verified configuration seal.

## Verification

- `run-with-temp python3 -m unittest -v tests.eng.test_release_contract.ReleasePublicationWorkflowTests` passed both test methods and all seven cases (two accepted, five rejected), with no skips.
- `run-with-temp python3 -m unittest tests/eng/test_release_contract.py` passed all 42 tests, with no skips.
- A negative control removed the Python invocation from the extracted Bash string in memory. Both jq/Bash-pass, validator-fail cases then failed their test assertions because the altered script returned success. The checked-in workflow bytes were not modified.
- Scoped `git diff --check` passed.
