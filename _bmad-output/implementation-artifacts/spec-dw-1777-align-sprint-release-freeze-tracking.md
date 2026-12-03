---
title: 'DW-1777 Align sprint tracking with the relocated release freeze'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** REL-AI-1's live release-control field claims the publication flag retired with the old caller and omits the current exact-source Quality prerequisite. The dated REL-4 progress records describe the earlier caller-side gate.

**Approach:** Document the current operator dispatch, exact-source checks and Builds-hosted default-deny gate without presenting the flag as permission or as a live readback. Annotate the historical progress without rewriting it or changing any status.

</frozen-after-approval>

## Implementation Notes

- `_bmad-output/implementation-artifacts/sprint-status.yaml` distinguishes the retired `workflow_run` trigger and caller-side guard from the exact-value gate used by the protected FrontComposer publisher via the pinned Builds action. Added YAML comments distinguish the dated REL-4 evidence and later Story 17.1 supersession note from the current tracker field. All progress values and statuses remain unchanged.
- Parsed the original and updated tracker with PyYAML in `run-with-temp`; the sole semantic change is the REL-AI-1 `release_control` value. Compared the progress list and all statuses unchanged. Cross-checked the caller's manual trigger and CI/Quality gate, the protected publisher's flag binding and gated publication steps, and the exact-match shell check in the action at the pinned Builds revision. `git diff --check` passed. No build was needed for the tracking-only change.

## Review Triage Log

- Verified exact push workflow filters, the protected publisher and pinned exact-true gate. Parsed YAML changes only the release_control value, and recorded progress and statuses remain unchanged.
