---
title: Verify installer ownership before legacy cleanup
type: bugfix
created: '2026-12-03'
status: in-review
route: oneshot
review_loop_iteration: 0
baseline_commit: 8c28e8a69dc7f069c5a494826bf6bcd7f6211224
context: []
---

<frozen-after-approval reason="DW-1820">

## Intent

The legacy cleanup helper can remove unrelated trees based on directory names alone. Authorize cleanup only for paths and contents owned by the legacy installer. Preserve safe post-merge and missing-target behavior, and retain shared ownership evidence until the final registered legacy module is removed.

</frozen-after-approval>

## Implementation Notes

- Use the existing BMAD 6.12.4 file manifest's module, root-relative path and SHA-256 columns. Present files and directory ancestry must be owned. Missing entries are normal after migration. Reject ambiguous records, redirected paths, and changed or unlisted contents before any directory is removed.
- The legacy installer generates three unlisted CSV registries in `_config`. Permit only their reserved paths alongside the verified installer manifest, and validate registry headers and records before removal.
- Keep the six installed and template copies synchronized and retain existing separately verified installed-skill checks. The setup instructions explain the preflight and the retained metadata result.

## Review Triage Log

- Fixed scope to the selected module in the installer's module inventory, registered core, and reserved installer metadata. Other modules and BMAD runtime scaffolding are not deletion candidates.
- Compare exact raw digests first and only accept CRLF transport for known UTF-8 installer text. Unchanged bytes, user edits, binary changes, and standalone carriage returns are distinct.
- Resolve real installed skill copies through the registry's exact paths and canonical IDs. Packaged assets have no independent installed identity. Reject unrelated help-registry entries before removing metadata.
- Retain the shared metadata before scanning deletion targets whenever a registered module directory remains. Unrelated contents in metadata do not block an earlier cleanup, but they prevent its eventual removal.

## Verification

- All 23 focused tests passed with `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_bmad_cleanup_legacy`.
- A disposable `git checkout-index` copy exercised the actual 6.12.4 installer registry and CRLF checkout. Two SHA-matched legacy skill files proved the canonical installed copy and template distinction. Five consecutive post-merge module cleanups retained shared metadata until the last run and kept project config, runtime scripts and installed skills intact.
