---
title: 'DW-1483 Anchor release evidence matching'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release evidence scanner matches wildcards against whole paths, so the documented one-level attestation rule also scans JSON from nested tooling directories. Recursive CycloneDX SBOM scanning is intentional, but its generic glob machinery obscures which paths form release evidence.

**Approach:** Match the fixed allowlist by evidence-root-relative path components. Keep the existing root files and fallback note, direct attestation JSON, and SBOM JSON at every depth under the root SBOM directory. Keep filesystem containment and scan bounds unchanged.

</frozen-after-approval>

## Implementation Notes

- Replaced whole-path wildcards with explicit component matching for the fixed scanner allowlist. Direct attestation JSON remains covered, SBOM JSON stays recursive, and incidental files in nested attestation tooling folders are excluded. This needs no new dependency or runner change.
- An explicitly selected nested attestation under the root `attestations` directory remains scannable. Translate the bundle identity from the manifest preparation root to the evidence root, then match the exact lexical file as the scanner walks it. The selected file still goes through the unchanged containment, link, and size checks.
- Bumped the release-evidence helper to 4.4.5. Existing helper hash and fallback approval checks remain fail-closed when evidence is stale.
- The new scanner fixture failed on both incidental nested attestation files before the change. The classification regression failed when the first narrowing omitted the selected bundle, then passed after exact selection was retained. Both focused fixtures pass together.
- The combined release evidence, prepublish, and disposition Python suite passed all 109 tests. `git diff --check` passed for the implementation and test files.
- Review caught that Windows path equality folds case even when a directory supports distinct names. Exact selection now compares the original path components case-sensitively. A portable Windows-path regression failed before this change and all three focused tests passed after it.

## Review Triage Log

- Medium, patched — selected files compare exact path components instead of native case-folded equality. The cross-platform path test failed before this change and passes afterward.
- Medium, deferred — preparation already accepts layouts beyond the scanner allowlist and classification does not detect a disappeared bundle. Reconcile selection with classification as a separate attestation contract change without weakening scan bounds.
- Low, not scoped — an additional selected-file bound test would cover the shared bounds rather than the changed path matcher. The exact selected nested file exercises the normal scan path, and the bounds remain unchanged.
