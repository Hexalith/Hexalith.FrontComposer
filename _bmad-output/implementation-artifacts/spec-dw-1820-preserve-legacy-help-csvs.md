---
title: 'DW-1820 Preserve unowned legacy help CSVs'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Setup's help merge can delete unregistered or customized installer-era help CSVs before the recursive cleanup can check their ownership. The merge does not import their custom rows.

**Approach:** Restrict the merge to refreshing the shared help registry. Keep legacy files intact until existing guarded cleanup verifies installer ownership and content.

</frozen-after-approval>

## Implementation Notes

- The installed BMB, setup-skill template, and standalone template copies of `merge-help-csv.py` no longer touch legacy files. Older commands can still supply the legacy options, and the JSON summary still carries the empty `legacy_csvs_deleted` field.
- Setup instructions no longer ask the merger to delete legacy files and distinguish help registry updates from guarded recursive cleanup. The ownership-based cleanup code is unchanged.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_bmad_cleanup_legacy` passed 27 tests. New coverage checks all nine copies, exercises verified cleanup after merge, and ensures invalid compatibility arguments or linked targets leave the legacy files unchanged.
- The module-builder scaffold and validator tests passed 52 cases. A disposable run using the actual pinned BMAD 6.12.4 manifests and help CSVs confirmed both CSVs survived merge and were subsequently removed by verified cleanup.
- Review found that the shared target itself could be a symbolic or hard link to a legacy CSV. The merge now rejects linked targets before reading and again before writing. Setup guidance explains how to preserve and deliberately migrate custom rows after rebuilding the shared registry.

## Review Triage Log

- **Patched:** The shared registry could alias a legacy CSV. Symbolic and hard links are rejected, with regression cases proving legacy bytes are retained.
- **Patched:** Guarded-cleanup docs now distinguish the decommissioned help merge behavior from earlier config migrations. Setup explains how to preserve and deliberately migrate unimported custom rows.
- **Not needed:** All nine copies run in focused coverage. The pinned real package probe covers the merge-to-guard sequence, and the scaffold suite proves files are delivered.
