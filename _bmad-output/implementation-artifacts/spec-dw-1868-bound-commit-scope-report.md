---
title: 'Bound strict story commit-scope reporting cost'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Strict reports spawn a separate Git diff process for every commit and emit an unbounded copy of all detected evidence in human-readable output.

**Approach:** Batch compatible Git diff operations and bound the human-readable commit-scope report with explicit omission counts and a full-evidence path. Preserve the completeness of strict validation, full JSON, merge handling, Git path safety, and exit status.

</frozen-after-approval>

## Implementation Notes

- Strict commit scope paths use a single `git diff-tree --stdin` batch. Keep combined merge diffs, disable rename pairing, and require a NUL-delimited SHA header for every requested commit. The status/filename grammar distinguishes SHA-shaped filenames from headers. Invalid or incomplete output fails validation.
- The default strict text notices are bounded. The commit scope notice retains up to 12 rows per section, six paths per shown commit and 350 characters per detail line. The separate documented-unrelated notice uses the same row and line limits. Both count omissions and point to full `--json` evidence. Oversized details are omitted whole so escaped values cannot be cut in half, with the commit SHA and classification retained when present. Validation and diagnostics remain complete.
- Historic ownership assertions now inspect full JSON, preserving their exhaustive expected paths and classification checks. New regressions cover one diff process, empty/merge rows, SHA-shaped filenames, malformed batch framing, and validation of a commit beyond the text cap.
- Compared path lists to the original per-commit commands across 120 current history commits, including two merges and one pathless commit. Every path list matched. The probe used one diff process instead of 120.
- Ran the commit scope, bootstrap ownership, and historical ownership unittest classes. All 91 tests passed. The scoped Git whitespace check also passed.
- A real submodule fixture proved that the former diff and status commands both hid an advanced gitlink under `.gitmodules` ignore=all. Strict mode now pins `--ignore-submodules=none` for both. Legacy lookup still honors configured ignore behavior. Invalid batch framing returns null JSON evidence and a failing diagnostic.
- After review changes, the commit scope and classified-unrelated unittest classes passed all 77 tests.

## Review Triage Log

- Medium, patched. Strict Git collection explicitly includes submodules even when local configuration ignores them. A real Git fixture covers both the committed and workspace pointers.
- Low, rejected. Altering the grammar for combinations that real Git cannot emit provides no additional path classification or ownership protection. Missing, invalid and reordered frame records already fail closed.
- Medium, patched. A validation-level test confirms malformed batch output fails and emits null JSON evidence.
- Medium, patched. Bounded the separate strict unrelated-dirty notice as well, preserving legacy output and complete JSON.
- Low, patched. Preserve the SHA, story match and disposition when the detail is oversized.
- Low, patched. Document that the complete evidence includes excluded paths even when the text preview omits them.
