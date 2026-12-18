---
id: 19
type: "story"
title: "Keep the selected palette option in view"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: []
refined: true
hitl: false
risk: "high"
---

# Keep the selected palette option in view

## Description

High. A keyboard user sees a different destination from the one Enter will open.

At 400%, type `counter` in the palette and press Down. NVDA named ConfigureCounterCommand, but its bounds were y=232–280 in a 225 px viewport. Only CounterProjection was visible. The hint ended mid-word. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AE-01, AE-02, AE-05 and FM-03/04.

- When the operator moves selection, the palette shall expose the entire selected option and its selection indicator within both the results scrollport and viewport.
- While the palette is open, the query shall retain keyboard focus during arrow navigation.
- When results reflow, the palette shall keep the complete search hint readable.
- When Enter activates a result, the shell shall open the destination identified by the selected option.

## Verification

Implement and run the automated regressions with the fix. Story 17.24 owns the post-review native repeat on the integrated candidate.

| Check | Input | Expected result |
| --- | --- | --- |
| Playwright · palette-native-accessibility.spec.ts | At 320 × 225, open from the trigger, type `counter`, press Down/Up across results and reverse direction. Repeat after changing the query. | After each key, resolve the active descendant, compare its bounds with every clipping ancestor and viewport, and check its visible identity before Enter. No helper scroll or pointer input. |
| Navigation | Press Enter on ConfigureCounterCommand. Reopen, search and cancel. | Configure Counter opens with route-heading focus. Cancel restores the invoker. No horizontal page scroll, clipped hint or unreachable action. |
| Native repeat | Use Firefox browser zoom and NVDA as specified in 17.24. | Spoken selection, visible selection and activated destination agree at every step. |

## References

- [Epic 17 requirements R1, R2](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#interaction-primitives) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [Journey mockup](../../../ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html)

## Notes

Additional reviewer check — Repeat arrow navigation immediately after a resize with the palette already open.
