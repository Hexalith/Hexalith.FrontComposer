---
title: 'Disambiguate Home projection selectors with a shared label'
type: bugfix
created: '2026-12-08'
status: built
baseline_revision: 'c2ff68a528596aa92c99dcb1b644070511cfa52b'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Distinct registered projection types can share their simple name. The Home card then gives both rows, count badges, and New badges identical test selectors.

**Approach:** Assign deterministic selector suffixes only to colliding labels. Preserve visible labels, existing unique selectors, projection order, the current availability rules, and card navigation. Render two actual same-named projection types to prove the selectors are distinct and remain associated with the right counts and badges after a reorder or progressive hydration.

</frozen-after-approval>

## Implementation Notes

The Home directory passes the complete per-card projection list to the card, including entries not yet visible while hydration is seeding. Use that list to assign ordinals by full-name order within each shared simple label. A dot cannot occur in a label taken after the last dot, so the suffixed selectors cannot collide with an old short selector. The generated ordinals use the invariant culture and do not expose type namespaces.

## Review Triage Log

- Low, patched. The original fixture gave both Timer projections New badges, so it could not catch crossing seen state between their full names. Seeded one exact projection capability as seen and now verify that its New badge is absent before and after the reorder while the other Timer retains its badge.
- Low, patched. An assertion over visible Timer labels could not distinguish the two rows after reordering. The test now checks the exact row selector sequence, along with counts and New badge ownership.
- Low, patched. Put opening braces on their own lines in the added C# blocks without reformatting existing code.

## Verification

- Run focused Release `FcHomeDirectoryTests`, `CapabilityDiscoveryConsumerIntegrationTests`, and `LocalizationGovernanceTests` with native MTP filters and `DiffEngine_Disabled=true`.

The baseline rendered nine projection selectors with only six unique values. During progressive hydration, the first Timer selector matched both rows once seeding finished. Both new bUnit tests failed before the patch. After implementation and quick-review fixes, Release passed 34 of 34 targeted tests, with no failures or skips. `git diff --check` passed for all item files.
