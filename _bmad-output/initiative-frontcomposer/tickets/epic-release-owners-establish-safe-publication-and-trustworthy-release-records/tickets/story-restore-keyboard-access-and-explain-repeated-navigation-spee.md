---
id: 30
type: "story"
title: "Restore keyboard access and explain repeated navigation speech"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: [28]
refined: true
hitl: true
risk: "medium"
---

# Restore keyboard access and explain repeated navigation speech

## Description

UX and QA check header reachability and attribute repeated context with the corrected palette and grid recovery paths. Operators can follow routes and dismiss overlays without losing their place.

Medium findings include missing header stops after Configure Counter, repeated palette and tab context, intermittent Settings repetition and drawer routes detouring through the trigger. A visible trigger and successful Ctrl+K did not establish Tab reachability.

## Requirements

- **R1** — When navigation completes, the Shell shall focus the destination heading without an intermediate drawer-trigger detour.
- **R2** — When the operator tabs after Configure Counter, the Shell shall expose both available header triggers in logical order.
- **R1** — When an overlay closes without routing, the Shell shall restore the valid invoker once.
- **R2** — When the palette opens, the palette shall focus the named search editor once.
- **R3** — When Projection becomes active, the tab strip shall expose a single selected tab.
- **R3** — When an eligible fresh row appears, the projection shall announce AM-21 once per scoped identity.
- **R1** — If repeated context persists, then UX and QA shall document its source and operator impact.

## Invariants & Boundaries

Use the corrected grid and palette when comparing route focus with recovery. Record failed reproductions, versions and a minimal trace for browser or reader behavior. Correct application defects and escalate missing actionable instructions to High.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Post-route | Type counter, Down, Enter. Tab from Configure Counter through Skip to content, header and form at both zooms. Try Shift+Tab, direct focus as a diagnostic and Ctrl+K separately. | Both palette and Settings reachable by keyboard before leaving the document. Reopen, dismiss and continue. Log each stop. A shortcut alone cannot pass. | Playwright and native |
| Drawer | At 900 and 320 px open Toggle navigation, establish entry focus, then route via Counter and More Counter pages → CounterProjection separately. Compare persistent desktop navigation. | Correct Overview or Projection selection and direct route-heading focus. Tab reaches Skip to content. Separate Escape test returns once to Toggle navigation, extra Escape quiet, next Tab Change theme. | Event-order test and native trace |
| Overlay context | First and repeat palette and Settings at all widths. Include nine Settings opens at 320 px to revisit the intermittent 1/9 observation. | Compare dialog/list/group/option, Settings heading and Display density, Skip to content and Browse mode against actual focus and live writes. One return per dismissal. No duplicate app-owned speech. | UX/QA attribution |
| Tabs | Reveal Projection before and after confirmation, switch away/back and let the cue expire. Exercise duplicate views, scope switches and expiry boundaries. | Tab focus remains until Tab reaches counters. One “Updated row: {EntityKey}.” per eligible tenant/user/entity/message, no replay. Distinguish repeated tab context from the cue. | Native and controlled-time tests |

Verify: Tab after Configure Counter, replay drawer routes and Escape, then compare palette, Settings and Projection focus, status and speech on first and repeated entries.

## References

- [Epic 17 requirements R1, R2, R3](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#interaction-primitives)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Responsive navigation](../../../ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html)

## Notes

Medium risk because redundant context can obscure the destination. Compare successful routes with failed navigation, denial and invalid-tab controls for AM-23, AM-26 and AM-31.
