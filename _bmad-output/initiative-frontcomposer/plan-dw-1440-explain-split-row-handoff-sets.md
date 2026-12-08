---
title: 'DW-1440 Story 12.2 split-row set decisions'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '56cb0885e3d23323f51fd2863a83285976faaf9e'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The 142 split rows in the Story 12.2 certification share one deferral rationale and an ambiguous downstream impact. The later ID handoff restores navigation but still does not tell maintainers what decision or evidence each set needs.

**Approach:** Add a checkable thematic partition to the current handoff with an independent next decision, rationale and downstream effect for each set. Preserve the authoritative historical row universe, original-to-current mappings, snapshot statuses and individual row approval/closure rules.

</frozen-after-approval>

## Implementation Notes

The handoff is a lookup artifact. Keep its original-ID table intact. Place the
set decisions above the preserved December 3 inventory so the ID lookup and
historical counts retain their original meaning. The 15 sets distinguish
producer contracts, consumer behavior, verification and evidence, and
publication authority. For example, an emitted-fingerprint change may need
cross-package snapshot and migration checks, while a defensive fixture change
only affects evidence quality. A potential cross-circuit identity change is
not a documentation-only cleanup. The ledger’s individual owner, scope and
closure decisions continue to take precedence.

## Plan Change Log

## Review Triage Log

- Low, patched. Moved the rendering adapter assertion and correlation diagnostic to the appropriate sets. The rerun verified the exact 142-row partition and unchanged inventory.

- Low, patched. `DW-0068` pins the rendering adapter’s options, not query admission; `DW-0184` concerns safe diagnostic correlation, not tenant identity validation. Each now belongs to the corresponding set, with unchanged lookup and snapshot status.

## Verification

- Compared the inclusive set membership to the 142 `Split rows` IDs in the release-owner summary at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`. The partition assigns 142/142 exactly once across 15 sets, each with a distinct decision and impact.
- Compared the prior handoff guidance and full December 3 inventory against the baseline. Both were unchanged, including all 142 remapped IDs and snapshot statuses. A disposable negative control replaced the first set’s `DW-0058` with a second `DW-0069` and failed for both omissions and duplicates.
- `git diff --check` passed for the handoff and plan. No runtime source, published site, or build configuration changed.
