---
title: 'DW-2015: Verify that local publisher ancestry gates release provenance'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release-evidence tests prove that the local reusable publisher can be pinned to an ancestor, but do not prove that byte-identical publisher evidence is rejected when its pinned commit lies outside the candidate's ancestry.

**Approach:** Run the existing provenance check against a real, resolvable sibling commit with the same workflow bytes, repository, and path. Require the exact publisher-source rejection and retain the ancestor acceptance control. Do not change production release policy or workflows.

</frozen-after-approval>

## Implementation Notes

- `tests/eng/test_release_evidence_v2.py` shares one valid caller and publisher fixture between the existing ancestor test and the new nonancestor test. The accepted publisher pin is strictly transitive. The alternative publisher is a sibling created with `git commit-tree` and reachable through a scratch ref in the disposable fixture, but Git confirms that it is not an ancestor of the candidate.
- The candidate and sibling publisher have the same Git blob at the same path. The same setup first proves the original evaluator succeeds. The negative evaluator changes only the reusable commit and the digest projecting that evaluator, so the exact publisher-source rejection is attributable to ancestry. No product file changed.

## Review Triage Log

- Patched: The sibling is reachable by a scratch fixture ref, but not from the candidate.
- Patched: The accepted unchanged publisher pin is a transitive ancestor, not the direct parent.
- Patched: The negative test first accepts its exact handoff before changing the pinned commit and derived evaluator digest.
