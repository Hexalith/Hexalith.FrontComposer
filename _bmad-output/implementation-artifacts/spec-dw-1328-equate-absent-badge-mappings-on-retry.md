---
title: 'DW-1328'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A manually built command descriptor can omit its badge map, but the generated equivalent uses an empty map. A lifecycle retry rejects these different representations of the same descriptor.

**Approach:** Treat both representations as absent when comparing lifecycle retry descriptors, without changing public descriptors, generated output, fingerprints, wire results, or ownership and conflict rules.

</frozen-after-approval>

## Implementation Notes

The lifecycle store continues to compare non-empty maps by ordinal keys and values. The shared parameter contract clarifies the meaning of absent mappings, and the store regression covers both directions of a retry.

The Debug MCP test-project build completed with zero warnings or errors. The direct CommandLifecycleTests class run passed all 141 tests.

## Review Triage Log

- Medium, patched. Both accepted retry directions assert that the retained descriptor still distinguishes omitted and empty maps.
- Medium, patched. A populated map and an empty map conflict in both directions. The retry leaves the original descriptor and acknowledged state intact and does not subscribe.

The Debug MCP test-project rebuild completed with zero warnings or errors. The direct CommandLifecycleTests rerun passed all 143 tests.
