---
title: 'DW-1817'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The setup-skill scaffolder derives a destination from an unchecked module code before it can delete and replace an existing directory.

**Approach:** Require a single safe module code and a direct, non-aliasing child of the resolved skills root before either removing or creating the destination. Preserve valid replacement behavior and keep the three supported skill mirrors synchronized.

</frozen-after-approval>

## Implementation Notes

Resolve the selected skills root once. Accept a path-neutral module code, refuse any symlink or redirected destination, and reject an existing non-directory before any write or removal. Keep stable output for valid runs, including an explicitly selected root alias. Replacement atomicity remains DW-1818.

Python compilation and 12 focused tests passed in each of the three mirrors (36 passed, none skipped). The tests cover valid replacement, invalid codes, linked destinations inside and outside the root, a broken link, a selected-root alias, and a destination occupied by a regular file.

## Review Triage Log

- Medium, patched. Create-module instructions no longer interpolate the code into scratch paths before the scaffold validator runs. Each run uses its own temporary directory.
- Low, patched. The target-validator fixture preserves an outside sentinel at the path that a non-relative module code would otherwise select. It exercises only the read-only validation boundary.
- Medium, carried by DW-1818. Directory mountpoints are not reliably identified by lexical resolution. Move the old tree before cleanup so rename failure aborts before recursive removal.
