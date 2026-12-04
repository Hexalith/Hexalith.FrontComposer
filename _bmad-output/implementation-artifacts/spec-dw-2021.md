---
title: 'DW-2021 Recognize historical governed release publishers'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The independent release disposition classifier accepts the historical Builds job name `release / governed-release` but never recognizes it as a publisher. A run with that publisher can be mistaken for a release that never attempted publication.

**Approach:** Classify the historical publisher when it was not skipped and has a terminal conclusion. Apply the same authenticated AD-15 candidate checks, reject conflicting publisher jobs, and preserve the historical pair of mutually exclusive legacy and governed sibling jobs when one was skipped. Do not change workflow permissions, publication behavior, or the topology schema.

</frozen-after-approval>

## Implementation Notes

- Builds `4eb33928a1d8c7775f97221cf9edc171db0cb5f8` defined `release` and `governed-release` as mutually exclusive reusable publisher jobs. Ignore a skipped legacy sibling when the historical governed publisher ran, but reject competing publisher identities and preserve the existing inverse pairing.
- Route the historical job into the unchanged AD-15 candidate and authenticated head checks. A skipped or null historical conclusion does not establish a publication attempt. No workflow or publication configuration changed.
- `run-with-temp python3 -m unittest discover -s tests/eng -p test_release_disposition.py` exhibited nine failing new subcases on baseline and passed all 18 tests after review. The review added a bounded diagnostic for non-string, non-null historical conclusions, including JSON arrays and objects.

## Review Triage Log

- Medium, fixed. Refuse an invalid JSON conclusion type with a bounded DispositionError before classifying a historical publisher, instead of throwing an unhandled TypeError.
