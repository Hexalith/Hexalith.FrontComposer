---
title: 'DW-1372'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The stale-descriptor schema negotiation category changed before FrontComposer 1.0, but its release notes did not tell prerelease consumers which key to use.

**Approach:** Document the historical key change in the 1.0.0 changelog, distinguish it from the projection-read failure category, and leave the shipped behavior unchanged.

</frozen-after-approval>

## Implementation Notes

The 1.0.0 tag contains the old-to-new switch in commit e468fcd9060211c56db5c4a113cfd0e539662d2f. The changelog notes the before/after keys, stable diagnostics code for negotiation, and the separate resource-read category.

Git verified the change is an ancestor of v1.0.0. The direct Debug SchemaNegotiationPrecedenceMatrixTests and ProjectionReaderTaxonomyTests run passed all 49 cases.

## Review Triage Log

- Medium, patched. The retrospective note names consumers of the direct negotiator result, distinguishes the ordinary projection-resource wire category, and links the exact prerelease code change without asserting a new release.
