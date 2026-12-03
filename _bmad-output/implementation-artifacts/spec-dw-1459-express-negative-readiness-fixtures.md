---
title: 'DW-1459 Express negative release readiness fixtures'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Offline release readiness fixtures cannot remove an inherited field or replace an inherited object with an empty one.

**Approach:** Support explicit object clears and an exact object-member deletion marker in the fixture overlay. Retain the existing root no-override, null inheritance, and indexed list behavior. Do not change published-evidence input parsing or classification policy.

</frozen-after-approval>

## Implementation Notes

- Implemented nested empty objects and the exact `{"$delete": true}` member directive in the offline `classify-fixtures` merge. Kept omission, a root empty override, and `null` inheritance compatible. Documented fixture syntax beside the corpus.
- Added fixture cases and exact typed-diagnostic assertions for a removed test count and an empty approval object. The legacy merge leaked the deletion marker into classification as a nonnumeric value and ignored the empty approval override. All 56 previous fixture result records remain identical and the expanded 58-case corpus validates.
- `run-with-temp python3 -m unittest tests.eng.test_release_evidence_v2` passed all 50 tests. The release classifier and helper version are unchanged beyond the offline fixture code. No publication executed.

## Review Triage Log

- Compared all 56 previous merged fixtures against the original helper and found identical inputs. The reviewer independently verified the new exact blockers, singleton deletion marker, empty mapping, and that only offline fixture classification calls the merge.
