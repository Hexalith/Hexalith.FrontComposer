---
id: 22
type: "story"
title: "Announce the fresh row on Projection reveal"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R3", "R4"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
after: []
refined: true
hitl: false
risk: "high"
---

# Announce the fresh row on Projection reveal

## Description

High. A screen-reader user misses the material row update when confirmation precedes tab selection.

From Overview create OI16. After “Command confirmed.” press Right to Projection. At both zoom levels the status appeared without AM-21. The OI16X update heard before materialization provides the positive control. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AM-21, FM-02 and AE-09.

- When Projection first reveals a still-active fresh cue, the shared polite projection status shall announce “Updated row: {EntityKey}.”
- During the active window, the projection shall announce once per tenant, user, EntityKey and MessageId across views.
- When the cue materializes, expires or is removed, the projection shall clear it silently.
- When the operator reveals Projection by keyboard, the selected tab shall retain focus.

## Verification

Implement and run the automated regressions with the fix. Story 17.24 owns the post-review native repeat on the integrated candidate.

| Check | Input | Expected result |
| --- | --- | --- |
| Browser · epic-9-fresh-row-acceptance.spec.ts | Exercise OI16 confirm-then-reveal and OI16X reveal-before-confirm. Observe the exposed live region before/after each event. | One localized AM-21 in each independent journey, stable tab focus. Row arrival, rerender, tab away/back and duplicate publication add zero. |
| Component · GeneratedFreshRowAnnouncementTests | Two views with the same scoped event, separate scoped identities, and reveal after the 10 s window using controlled time. | One publication across views, independent eligible events remain eligible, no stale cue on late reveal or cross-tenant disclosure. |
| Native repeat | Repeat both timing orders and silent removal in NVDA/Firefox. | Speaking log contains the complete expected row cue exactly once for each eligible event at both zoom levels. |

## References

- [Epic 17 requirements R3, R4](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#fresh-row-state) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)

## Notes

Additional reviewer check — Switch tenant during the active window and check that the prior key is absent from both status and speech.
