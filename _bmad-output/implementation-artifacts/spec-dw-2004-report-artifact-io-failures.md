---
title: 'DW-2004 Report sealed artifact I/O failures'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A valid sealed package or symbol file can disappear or become unreadable during manifest verification. An unhandled filesystem exception stops verification instead of reporting which package failed, and suppresses diagnostics from later rows.

**Approach:** Translate expected filesystem errors while checking packages or symbols into package-level diagnostics. Keep failures blocking and keep verifying other eligible artifacts without changing path, link, or checksum rules.

</frozen-after-approval>

## Implementation Notes

- Catch OSError while resolving, inspecting, or hashing each otherwise eligible package or symbol. Report which check could not read its file without carrying absolute paths or exception text into the report.
- Preserve the existing malformed-path and link behavior, missing-file and checksum diagnostics, and fail-closed classification. A failed package read does not skip independent symbol validation, and no read error aborts validation of later rows.
- Bump the sealed release-evidence helper version to 4.4.6 so helper-version binding records this change.
- The mocks confirmed unhandled errors on the starting verifier. All seven artifact-path tests now pass, including stat-time removal, denied package/symbol reads in both archive layouts, and later-row diagnostics.
- The full release-evidence, prepublish, and disposition suites passed in the workspace (71, 27, and 14 tests).

## Review Triage Log

- Medium, patched — fixture paths are canonicalized so injected failures still fire when the temporary directory is reached through an alias. All seven tests pass with a symlinked TMPDIR.
- Low, not scoped — the existing reparse-point probe remains best effort. Subsequent artifact checks still produce a blocking diagnostic on an inaccessible file.
- Low, not scoped — verification and release classification already propagate all manifest diagnostics. Focused tests inject I/O failures at the manifest boundary and the complete verifier/prepublish suites pass.
