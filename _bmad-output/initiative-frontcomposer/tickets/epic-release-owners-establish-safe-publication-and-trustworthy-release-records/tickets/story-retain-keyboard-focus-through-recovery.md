---
id: 20
type: "story"
title: "Retain keyboard focus through recovery"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R3", "R4", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
after: []
refined: true
hitl: false
risk: "high"
---

# Retain keyboard focus through recovery

## Description

High. Both recovery paths can drop keyboard focus to the document and restart navigation outside the task.

At 400%, Tab to Start over after AM-17 and wait for AM-24. Focus fell to body in 3/3 runs. Activating Retry removed the error card and lost focus at both zoom levels. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AE-05, AE-09 and AM-17/24/30.

- If AM-24 removes the focused Start over button, then the shell shall move focus to a visible, named target in the surviving command context.
- When Retry removes its focused error card, the projection shall place focus on a persistent named target within the same projection.
- If focus already rests on a surviving control, then the transition shall preserve that focus.

## Verification

Implement and run the automated regressions with the fix. Story 17.24 owns the post-review native repeat on the integrated candidate.

| Check | Input | Expected result |
| --- | --- | --- |
| Keyboard regression · projection-command-announcements.spec.ts | On the 10 s / 17 s fixture, Tab to Start over between thresholds. In a separate run retain focus on Batch Increment. | After deadline assert the specific surviving target by role/name, full ring visibility and logical next Tab. Batch Increment retains focus in the control run. AM-17 and AM-24 each fire once. |
| Recovery | Focus Retry on a failed projection and activate by keyboard. Check immediately after replacement, while loading, and after a repeat render. | Exactly one requested retry, focus stays in projection, next Tab continues locally, one loading message and zero idle repeats. Run at ordinary and zoom-equivalent viewports. |
| Native repeat | Repeat both removals with NVDA at 100% and actual 400%. | Record active element, speech and next Tab. Zero body landings in three attempts per path per zoom. |

## References

- [Epic 17 requirements R3, R4, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#command-authorization-validation-and-lifecycle) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [Journey mockup](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)

## Notes

Additional reviewer check — Move focus elsewhere immediately before the deadline and check that delayed focus restoration leaves it there.
