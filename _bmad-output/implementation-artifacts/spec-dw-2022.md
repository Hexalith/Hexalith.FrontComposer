---
title: 'Compile the 9.1 to 9.2 dev-mode migration example'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The 9.1 to 9.2 migration's New Code example does not import the Shell extension namespace, so the extension does not bind even when the host correctly references Shell.

**Approach:** Import the extension's namespace and let the existing docs compiler validate the complete example. Keep the companion how-to, producer fingerprint, and documented Development prerequisites consistent.

</frozen-after-approval>

## Implementation Notes

- The versioned example now runs under the existing docs snippet compiler. The companion how-to identifies the same import without turning its method-body fragment into a standalone example.
- Updated the versioned guide's normalized SHA-256 producer baseline after the documentation edit.
- The exact extracted New Code fence failed on the original guide with CS1061 and compiled with no warnings or errors after the correction, using the Debug Shell assembly and ASP.NET Core framework reference in a temporary project. Docs metadata and migration parity passed, as did three focused SourceTools documentation tests.

## Review Triage Log

- No content defect. The producer fingerprint matches the normalized document. Verification is the extracted fence against the actual Shell assembly plus metadata and migration parity, not a full snippet-enabled DocFX run.
