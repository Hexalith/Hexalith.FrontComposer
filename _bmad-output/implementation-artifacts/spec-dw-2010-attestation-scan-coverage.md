---
title: 'DW-2010: Require release attestation bundles to be covered by the redaction scan'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Manifest preparation can select an attestation bundle outside the classifier's redaction scan, and the classifier can silently miss a selected bundle that is gone or unreadable.

**Approach:** Use the same supported attestation placement at preparation and classification. Block release readiness unless the selected bundle is included in the existing bounded redaction scan.

</frozen-after-approval>

## Implementation Notes

- `eng/release_evidence.py` now requires a normalized `.json` bundle beneath `release-evidence/attestations` during preparation. It checks every evidence path component for links, reads at most one byte beyond the scanner's file cap, and seals the lexical path and the SHA-256 of the bytes read.
- A manifest-selected bundle must be read successfully by classification's bounded scanner. Missing, unreadable, out-of-layout, empty, oversized and linked selections make helper evidence partial. An absent configured scan root also blocks a selection. The scan does not add locations or extensions to its allowlist.
- The publisher's separately generated `.jsonl` artifact is not the preparation CLI input. No workflow, attestation digest verification, or release authorization policy changed.
- After blind review, reject component aliases before opening a prepared bundle and require the canonical evidence root when scanning a selected bundle. The raw-input classifier declines a linked root before reading any helper status there. The typed-input classifier uses the same scan for actual attested selections without changing precomputed facts, bundle-free fallback, or pure fixtures.
- The CLI round trip prepares and seals a synthetic attestation bundle, then classifies present, unreadable-by-absence and redaction-unsafe cases through both file-based and typed-evidence inputs. The tests use no real sensitive data.

## Review Triage Log

- Patched: preparation and both live classifier entry points now enforce the canonical selected-bundle contract.
- Patched: exact observed path spelling and normalization prevent preparation from accepting scanner-ineligible aliases.
- Patched: reject linked evidence roots before verification or inventory reads.
- Patched: CLI round trips cover present, missing and rejected redaction evidence in both raw and typed classifier modes.
