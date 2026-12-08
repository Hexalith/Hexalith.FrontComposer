---
title: 'Check engineering projects for unintended package exports (DW-1500)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '533683bbda8fd927270f5202d8aff737f39704b6'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The release inventory excludes every project under `eng/` from unexpected-packable checks. That bypass can hide a new NuGet export even though the engineering tree now has a real, explicitly non-packable tool project.

**Approach:** Inspect engineering projects using the existing outside-`src` rule. The current tool must leave the published inventory unchanged. A candidate with an explicitly packable or default-packable engineering project must fail the inventory without adding a release row. Other project-tree exclusions and the inventory format stay unchanged.

</frozen-after-approval>

## Implementation Notes

The existing release inventory scans outside `src/` and already honors unconditional `IsPackable=false`. The sole repository-owned `eng/` project, `AnalyzerIdentifierInventory.csproj`, declares that opt-out. Removing the coarse exception lets the same evaluator enforce the rule without a per-project allowlist.

Release evidence helper version 4.5.2 records the deliberate change under the existing manifest version and content-digest binding. Inventory rows, schema, and all other exclusion rules are unchanged.

## Verification

- The new regression failed before the exemption was removed: inventory returned success after both packable engineering projects were added.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_evidence_v2.BuildsExecutionInventoryExclusionTests` passed all 4 tests without skips.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_evidence_v2.py` passed all 106 tests without skips.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/release_evidence.py inventory --root . --expected eng/release-package-inventory.json --output artifacts/deferred-batch-20261208-next/DW-1500-inventory.json` returned valid with 10 rows, 8 packable projects, and no diagnostics.
- Scoped `git diff --check` passed.

## Review Triage Log

- Independent scoped review found no issues. The change removes only the `eng` exclusion, preserves the real non-packable tool and published inventory, and rejects explicit and default packability in fixture engineering projects.
