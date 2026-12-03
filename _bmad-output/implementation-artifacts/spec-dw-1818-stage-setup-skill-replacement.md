---
title: 'DW-1818'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: 'ffc52bbae0365506261d36428d6f710110ea5178'
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Setup-skill scaffolding deletes the live skill before generating its replacement. A generation or move failure can lose the working version.

**Approach:** Build and check the new tree in private same-filesystem staging. Keep the old contents until promotion succeeds, restore them if promotion fails, and leave the backup intact at a reported location if restoration fails. Preserve the existing CLI and destination rules across all three skill mirrors.

</frozen-after-approval>

## Implementation Notes

Generate and verify all documented setup files in private sibling scratch. Promote via a rename after the old directory is moved intact, restore on a failed move, and report a retained recovery path if rollback is blocked. An error moving a busy live directory does not trigger deletion. Two portable directory renames are not a lock for concurrent edits.

Python compilation and 20 focused tests passed per mirror (60 passed, none skipped). Failure fixtures cover incomplete generation from an unreadable input, busy live directory, failed promotion with restore, and a failed restore with a byte-identical retained backup. Scoped whitespace and mirror byte comparisons passed.

## Review Triage Log

- Medium, patched. Documented that staging checks the complete file set and UTF-8 I/O, not YAML or CSV semantics. The staged missing-helper test preserves the prior version.
- Medium, patched. Renames can briefly leave the live path absent. Documented recovery from .bmad-setup-*/previous after process death or SIGTERM, and tested that rollback does not overwrite an occupied destination. A promotion failure preserves POSIX execute permissions and links through directory rename.
- Medium, patched. Cleanup failure keeps a successful install successful and reports a structured workspace and backup location for investigation. The backup may be incomplete if removal had begun.
- Medium, patched for observable mounts. Scan the moved backup for ordinary mount boundaries without traversing directory aliases. If a mount is detected, preserve the old tree and report the path. Detection cannot cover every kind of mount, and concurrent filesystem or privilege changes remain unsupported.
