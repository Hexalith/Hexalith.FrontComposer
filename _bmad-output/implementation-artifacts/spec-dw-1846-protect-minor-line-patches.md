---
title: 'DW-1846 Protect minor-line patch compatibility'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A patch prepared on a nonzero minor line can still use the previous minor's baseline. That misses removals of public APIs first shipped on the candidate's own minor line.

**Approach:** Require real nonzero-minor patch candidates to use a checked-in, stable baseline on the same line with a lower patch number. Keep opening releases, the major-opening suppression policy, synthetic CI, and published package pins unchanged.

</frozen-after-approval>

## Implementation Notes

- Both prepublish and the release packer already call the shared policy. The patch check reuses the strict SemVer match and applies to any supplied version with nonzero minor and patch components, whether or not the packer matches the candidate to the ledger. It does not change the pinned baseline, package properties, planned-line check, or approval of major-opening suppressions.
- Regression fixtures cover a previous line, a prerelease baseline, equal and forward patches, earlier stable patches, prerelease candidate versions, and the synthetic policy boundary. Patches are compared using canonical decimal tokens rather than bounded integer conversion. Existing opening-release and major-opening cases still pass.
- The focused `minor_line_patch` test produced four expected red subcase failures before the fix and passed afterward.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_pack_release_packages tests.eng.test_release_prepublish` passed 88 tests after the review fix, including the pack compatibility fixtures. `git diff --check` passed.
- Independent review identified that flagless packing retained the shared CI invocation path and skipped the first patch check. The new subprocess fixture reproduced that false acceptance before the patch. It now rejects the ordinary patch plan before output and still allows the real `0.0.0-ci-test` plan. Five focused tests passed after these changes.

## Review Triage Log

- **Patch:** Apply the candidate patch baseline regardless of optional release-line matching, including direct pack regression coverage.
- **Patch:** Compare canonical patch numbers without conversion limits and verify stale baselines are rejected for prerelease patches.
- **Patch:** Document the opening release, synthetic CI, same-line and major-transition rules, including the coordinated baseline pins.
