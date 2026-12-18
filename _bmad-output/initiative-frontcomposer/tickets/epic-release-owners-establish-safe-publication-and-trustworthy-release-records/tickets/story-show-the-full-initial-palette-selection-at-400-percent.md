---
id: 27
type: "story"
title: "Show the full initial palette selection at 400 percent"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: [26]
refined: true
hitl: false
risk: "high"
---

# Show the full initial palette selection at 400 percent

## Description

Operators can identify the selected command before typing on every open. The 17.26 observers establish settled search results for 17.28 and keyboard entry for 17.30.

At actual 400% the unfiltered Keyboard Shortcuts option lost about 13 CSS px and its lower outline in 12/12 measured entries. Neither 900 nor 1280 px reproduced it. Checking bounds after typing missed the defect.

## Requirements

- **R2** — When the palette first opens or reopens, the palette shall expose its entire active option and outline before input.
- **R1** — When layout changes, the palette shall keep the active target inside every clipping ancestor and the viewport.
- **R2** — When the search editor first receives focus, it shall expose the named combobox with valid list and active-option relationships.
- **R1** — If the operator moves before a delayed opening, then pending callbacks shall respect the newer intent within modal focus rules.
- **R2** — When Enter activates the selection, the Shell shall open the destination identified by the visible active option.
- **R2** — When a normalized zero-result search settles, the palette shall announce AM-28 once after its coalescing window.
- **R1** — When the palette handles Escape, the Shell shall restore the valid origin once.

## Invariants & Boundaries

Cover AE-01, AE-02 and AE-05. Hand the settled-result observation pattern to 17.28. Story 17.30 owns attribution of repeated native context.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Before typing | Enter on the trigger, dismiss, repeat, then Ctrl+K after command navigation. Test 1280×900, 900×900 and 320×225. Sample first active render, settled layout and held open. | Exactly one selected option matches the active descendant. Its label, edges and outline fit inside the results pane, all clips and viewport. Include hint, sticky occlusion and search ring. No test scrolling, pointer, typing or arrow before measurement. | Failing Playwright geometry test first, then native 100% and actual 400% |
| Reflow | Type counter, Down, Up, change to configure, restore counter, Down and Enter. Resize, wrap the hint, replace results and apply spacing and forced colors. | Only results scroll to expose the selection. No page overflow. ConfigureCounterCommand opens Configure Counter with heading focus. Next Tab reaches Skip to content. | Browser keyboard and paint |
| Opening races | Hold modal opening in both registration orders. Tab away before opening, then release. Replace the shadow editor before queued focus. | Inspect composed focus after inert clears and after framework callbacks. No focus theft, empty focus or extra entry stop. A fresh entry exposes correct name, role, list and selection at first focus before repairs. | Playwright event trace |
| Escape | Dispatch first Escape only on the search input at first focus. Latch its prevention result. Observe through return, extra Escape and Tab. | One handled dismissal. Later focus cannot overwrite the first result. Distinguish NVDA Browse mode from application handling. No extra return or status. | Event log and native keys |
| Zero results | Await completed search identity after debounce. Test zzx, trailing space, superseded zzz → counter, populated selection and reopening. | At 249 ms silent, at 250 ms one “No commands or pages match.” for an eligible result. No count, stale write or equivalent replay. Prove completion independently of input value or sleep. | Fake time and 17.26 observer |

Verify: Measure Keyboard Shortcuts and its outline on first open, repeat and Ctrl+K reopen before input. Check search, selection, activation and dismissal without assisted scrolling.

## References

- [Epic 17 requirements R1, R2](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#interaction-primitives)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Responsive navigation](../../../ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html)

## Notes

High risk because Enter can activate a partly hidden command. Independently compare a screenshot at actual zoom with the recorded lower clipping edge.
