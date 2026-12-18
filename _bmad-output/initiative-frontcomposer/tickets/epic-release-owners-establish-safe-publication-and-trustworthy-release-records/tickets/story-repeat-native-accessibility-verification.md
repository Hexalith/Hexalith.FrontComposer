---
id: 24
type: "story"
title: "Repeat native accessibility verification"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3", "R4", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
after: [19, 20, 21, 22, 23]
refined: true
hitl: true
risk: "high"
---

# Repeat native accessibility verification

## Description

Verification gate. UX and QA need the integrated, code-reviewed fixes on one immutable candidate.

A green automated matrix (30/30) and responsive/sidebar suite (14/14) coexisted with the December 18 native failures. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AE-01 through AE-09 and applicable UX-AM-1 transitions.

- Before native verification, the reviewer shall record code-review disposition and passing focused regressions for every integrated correction.
- When testing the reviewed candidate, QA shall run native NVDA with Firefox on Windows at both ordinary and actual 400% browser zoom.
- If a correction changes the tested candidate, then QA shall repeat verification on the reviewed replacement.

## Verification

| Check | Input | Expected result |
| --- | --- | --- |
| Identity and setup | Use Counter.Web Test host, /counter, /counter/counter-projection and /__frontcomposer/specimens/type?accessibilityScenarios=true (add generatedGrid=true for Metadata). Start Firefox at 1280 × 900 CSS px at 100%, then use browser zoom to reach 400% (320 × 225). Include the 900 px validation/drawer repro. | Record full source/Builds SHAs, review/CI links, date, operator, device, display scaling, OS, NVDA/voice/add-ons and Firefox versions, viewport, DPR and zoom method. Distinguish Speaking logs from human listening and owner sign-off. |
| Keyboard and speech | Repeat every verification case in 17.19–17.23, drawer route-heading/Escape, linked validation, mapped rejection, zero-field attempts and overlay entry/return. Repeat AM-17/24 with polling enabled and each zero setting independently, AM-32 across two epochs, repeated closes and retry. | Record expected vs actual speech/count, silence windows, focus/next Tab and geometry by journey. AM-17/24 once per operation at their thresholds, AM-32 once per surface/epoch. Report every mismatch with severity. |
| Matrix | Exercise AE-01–09 on changed surfaces, including spacing, targets, contrast, forced colors, reduced motion and semantic/axe checks (wcag22aa, zero serious/critical). | Attach dated candidate-specific results and scoped exceptions with authority. Narrow viewport and DOM checks supplement the fresh native speech and actual zoom runs. |

## References

- [Epic 17 requirements R1, R2, R3, R4, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#accessibility-floor) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)

## Notes

Additional reviewer check — Compare the source and Builds SHAs in the review, CI and native receipt before presenting the results to Product.
