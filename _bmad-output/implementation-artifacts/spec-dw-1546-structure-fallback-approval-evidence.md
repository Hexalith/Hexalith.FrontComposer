---
title: 'DW-1546'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A release-readiness consumer must parse human prose in the attestation-fallback approval matrix row to find the required record fields.

**Approach:** Add a machine-readable list of required fallback-record fields to that matrix row, backed by the same definition used by validation and projection. Preserve the existing prose, decision contract, and approval requirements.

</frozen-after-approval>

## Implementation Notes

The ordered field definition stays private to the helper. The matrix emits it as a new JSON array, while the existing evidence string and other rows remain unchanged. Helper version 4.4.0 identifies the additive release-evidence contract, with existing resealing and owner re-approval rules unchanged.

All 118 tests passed across the release-evidence, prepublish, release-contract, and release-disposition suites. The production classification fixture preserved the matrix shape and old prose, matched the exact field array to the projected approval, and denied an old approval digest without changing its input.

## Review Triage Log

- Fixed: Give each Python decision independent matrix metadata so a caller cannot mutate the published field list on subsequent calls.
- Fixed: Exercise a 4.3.3 owner approval digest against current sealed evidence and verify that the CLI denies publication without rewriting the approval.
- Fixed: Describe the evidence filename as a default and point readers to the actual record field.
