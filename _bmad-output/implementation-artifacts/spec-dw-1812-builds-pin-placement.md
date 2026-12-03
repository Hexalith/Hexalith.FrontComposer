---
title: 'DW-1812 Verify active Builds pin placement'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release contract checks the spelling and SHA of the two Builds execution pins without confirming they belong to the release caller and publisher step. Matching text in the wrong mapping or in a multiline scalar can look like an active coordinate.

**Approach:** Bind both exact immutable pins to their active mapping positions using the existing workflow source scanner. Keep the catalog gitlink independent, keep useful mismatch diagnostics, and leave the workflow definitions unchanged.

</frozen-after-approval>

## Implementation Notes

- `eng/release_contract.py` retains the literal pin and gitlink checks and verifies that the accepted values are the active caller input and publisher action. It reuses the YAML source scanner and checks the publisher sequence item so duplicate step keys cannot satisfy the gate.
- `tests/eng/test_release_contract.py` exercises misplaced declarations, block scalar contents, duplicate mappings and step keys, folded pin values, and publisher step shape using synthetic inputs. Existing immutable-pin and diagnostics tests still pass.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest tests/eng/test_release_contract.py tests/eng/test_workflow_source_closure.py` passed all 49 tests.
- `python3 -B eng/release_contract.py builds --root . --commit "$(git rev-parse HEAD)" --approved 360a2b9c4e96809365a7de785be9a68152d5ac28` passed against the committed caller and publisher. It reported the independent catalog gitlink `fb30a00693d797c4063af0b6e573664b89c09570`. No workflow definitions changed.
- Review follow-up: coordinates now require plain block mapping keys in the original source. Quoted aliases of the critical key spellings are counted at their scanner-reported paths without treating quoted text in a block scalar as active. Standalone list markers are accepted for publisher steps. The shared scanner's narrow scalar-token subset remains intentional. The two-module command above passed all 50 tests after these changes, and the live gate remained green.

## Review Triage Log

- **Patched:** YAML sequence entries cannot stand in for critical mapping keys; checks now use the original source line.
- **Patched:** The scanner counts equivalent quoted spellings in the relevant mappings so they cannot conceal duplicate declarations.
- **Patched:** A publisher action may be introduced by a standalone step marker.
- **Low, documented:** The shared scanner intentionally supports the repository's static YAML subset. Unrelated scalar text under a key named `uses` must fit that subset, and current release sources pass.
