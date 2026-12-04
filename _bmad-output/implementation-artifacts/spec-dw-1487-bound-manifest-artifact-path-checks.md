---
title: 'DW-1487 Bound manifest artifact path checks'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release-evidence verifier reports a malformed package path and then still probes that path and walks its parents. The manifest only allows a package file directly inside its approved directory.

**Approach:** Reject invalid path shapes before touching the artifact filesystem. For valid shapes, inspect only the approved package directory and package before resolving the artifact under the evidence root. Preserve symbol verification, both manifest schemas, and fail-closed authorization.

</frozen-after-approval>

## Implementation Notes

- Check for the appropriate package directory, exactly one separator, the package suffix, and the existing normalized ASCII path rules before creating an on-disk artifact path.
- Inspect the package directory before the leaf. Do not follow symlinks or NTFS junctions, and keep the root-containment check before reading file contents.
- Use the validated normalized path for checks on all platforms. Both current unsigned and historical signed rows retain package and symbol checksum verification. A malformed package path does not prevent validation of a separately valid symbol path. Rows with a linked artifact still stop before checking the symbol.
- Bumped the release-evidence helper to 4.4.4. Existing helper hash and fallback approval checks remain fail-closed.
- The new regressions exposed filesystem probes for rejected paths before the fix. The regressions passed after implementation, covering untouched invalid paths, the bounded link guard, independent symbol verification, and both archive layouts and separator forms.
- After expanding lexical coverage for both manifest schemas, real file and directory symlink controls passed on Linux alongside the portable probe mocks.

## Review Triage Log

- Patched the lexical and link coverage. Both schema variants reject unsafe filenames without filesystem probes, and in-root symlink fixtures demonstrate rejection independently of containment.
- Direct verifier tests isolate the path rule, and the complete 107-test release evidence, prepublish, and disposition suite passed. No duplicate CLI fixture was needed to exercise the already-covered report wrapper.
- Deferred filesystem read errors caused by concurrent removal or permissions changes. This predates the path-check change and needs a separate diagnostic contract.
