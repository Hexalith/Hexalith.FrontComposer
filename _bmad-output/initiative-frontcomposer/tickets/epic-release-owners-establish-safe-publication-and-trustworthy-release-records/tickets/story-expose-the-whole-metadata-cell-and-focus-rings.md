---
id: 21
type: "story"
title: "Expose the whole Metadata cell and focus rings"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R3", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
after: [20]
refined: true
hitl: false
risk: "high"
---

# Expose the whole Metadata cell and focus rings

## Description

High. The current geometry test passes a cell whose keyboard focus target is mostly clipped.

In the generated grid, 248 of 800.9 CSS px of the focused Metadata cell were visible. Tab revealed its link. The lower Start over ring and parts of the Disconnected ring also clipped. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AE-01, AE-02 and AE-05.

- When keyboard navigation reaches Metadata, the grid shall expose the entire focused target and indicator within the labelled scrollport and active viewport.
- When Tab reaches the customization link, the grid shall expose its entire target and focus ring.
- While Start over or Disconnected holds focus, the surface shall keep its entire ring visible within the viewport and scrollport, clear of sticky content.

## Verification

Implement and run the automated regressions with the fix. Story 17.24 owns the post-review native repeat on the integrated candidate.

| Check | Input | Expected result |
| --- | --- | --- |
| Playwright · responsive-accessibility.spec.ts | Replace D2’s partial-cell expectation. On the accessibility specimen with generatedGrid=true, arrow to Metadata then Tab to Learn how to customize this field and traverse back. | Assert whole-target and ring containment before helper scrolling on both focus stops. The link opens by keyboard. Only the labelled grid or tab strip may scroll horizontally. |
| Lifecycle and connection controls | Tab to Start over before the deadline and Disconnected on the specimen. Test narrow and ordinary sizes. | No clipped edge or overlapping chrome. Use measured ring extents and inspect paint where geometry alone cannot resolve it. Preserve 17.20 focus continuity. |
| Native repeat | Traverse the same controls at actual Firefox 400%. | Record target, ring and clipping boundaries for each focus stop. |

## References

- [Epic 17 requirements R1, R3, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#accessibility-floor) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [Journey mockup](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)

## Notes

Additional reviewer check — Repeat traversal in forced colors and check all four edges against adjacent backgrounds.
