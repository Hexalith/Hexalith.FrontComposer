---
title: 'DW-1727 exact analyzer identifier re-seal evidence'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An analyzer identifier re-seal records counts and hashes without showing exactly which declaration identities changed.

**Approach:** Extend the existing shared census tool to compare against a checkout reproducing its sealed inventory. Output an exact, deterministic declaration delta and apply the current re-seal only after reviewing those identities. Preserve the analyzer policy and the existing identifier inventory algorithm.

</frozen-after-approval>

## Implementation Notes

- Comparison reads both scopes through the existing scanner and binds the baseline seal to the full Git HEAD in its output. It reads the ledger from that immutable commit with replacement objects disabled, not from the baseline working tree, and refuses to compute evidence when the baseline declarations do not reproduce the committed seal.
- The delta is ordinal and preserves multiplicity. A single removed overload still appears even when another overload contributes the same declaration identity.

The sealed baseline `07e487fc6f7797b252d611d5c521de5cd6ae0755` reproduced both scopes exactly. Comparing it with `eceed0d8f1e513ee1643327642e715ceac5b701b` produced the same JSON as comparing it with the current working tree. The [machine-readable comparison](spec-dw-1727-identifier-reseal-provenance.json) records eight additions and one removal in tests, with no change in Contracts.

- `45d4bd8f61c1dfb2620f9bf931847753e35fdb26` replaced the old UTF-8 BOM test and added the malformed-BOM regression.
- `e0370cac2377e32bf5d8a9b155ecc7a181d461a3` added duplicate-baseline diagnostic coverage for long and untrusted paths.
- `dd696c3607a7e217b7402286d5d43aed92af8120` added diagnostic-descriptor reuse coverage.
- `957b7a10ace7964f732d53b990e209b52ac3c760` added three property-matching order and classification regressions.

The archived receipt is independently pinned by a governance test over its canonical JSON, including the complete reviewed identifier lists. Future re-seals produce new evidence without rewriting this historical receipt.

## Review Triage Log

- Patched: comparison reads the committed seal at a canonical Git revision and rejects a counterfeit working-tree baseline.
- Patched: a governance fact pins the full reviewed historical delta, with a mutation control that changes one identifier.
- Not a defect: new test methods use PascalCase per the current Hexalith test baseline. The CA1707 policy and historical allowances remain intact.
