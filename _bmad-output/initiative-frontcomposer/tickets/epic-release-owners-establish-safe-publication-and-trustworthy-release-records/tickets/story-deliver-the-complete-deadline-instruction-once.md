---
id: 26
type: "story"
title: "Deliver the complete deadline instruction once"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
after: [24]
refined: true
hitl: true
risk: "high"
---

# Deliver the complete deadline instruction once

## Description

Framework restores the terminal instruction for accepted commands and supplies shared live-write checks for the palette, grid and form stories. QA correlates the failure with native speech.

The failed candidate wrote AM-24 in 16/16 trials. NVDA queued a complete instruction in 0/8 at 100% and 2/8 at 400%, across removed, surviving and late-moved focus. Neither removal nor disabled polling alone explains the failure.

## Requirements

- **R5** — When a command remains unresolved 10 seconds after acknowledgement with time left, the command surface shall announce AM-17 once.
- **R5** — When the local deadline expires unresolved, the surface shall immediately publish one complete localized AM-24 through its single polite owner.
- **R5** — When AM-24 fires, NVDA shall queue the entire terminal instruction once per operation.
- **R5** — If polling is disabled by either setting, then the command service shall issue zero status requests.
- **R5** — If the deadline closes the local lifecycle, then the surface shall suppress subsequent announcements for that lifecycle.
- **R5** — If focused Start over disappears at exhaustion in Batch Increment, then the form shall restore focus to Amount.
- **R5** — If the operator retains or moves focus to a surviving control, then the form shall preserve that focus.

## Invariants & Boundaries

AM-17 reads “Confirmation is taking longer than expected. Review status or continue working.” AM-24 reads “Confirmation was not received. Review status later or continue working.” A DOM write alone cannot pass delivery. Keep later authoritative reconciliation separate from this closed local lifecycle. Preserve the immediate polite channel without forced focus, duplicate announcements, arbitrary delays or extended deadlines.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Attribution | Reproduce Batch Increment with Amount 2, Note OI16. Correlate timestamps from acknowledgement, owner identity, mutations, browser accessibility events, focus, cancellation and NVDA Speaking. | Separate missing, partial, duplicated and intact records. Demonstrate the failing path before correction. Preserve evidence of unavailable events or unresolved attribution. | Native before/after trace |
| Timing | Drive acknowledgement + 9,999/10,000 ms and deadline −1/at/after for 17 s and default 120 s. Resolve before expiry as a control. Separately validate a deadline at or below the 10 s threshold. | Reject invalid deadline settings. With valid settings, one eligible AM-12 after coalescing, one eligible AM-17 and one terminal AM-24 only on exhaustion. No premature notice, spurious polling copy, overlap or replay. | Fake clock and bUnit |
| Observation | Insert a populated live owner, replace it, edit text in place, write then clear in one batch, repeat identical revisions and render unchanged. | Count each real write in order, including transient writes. Detect owner loss or duplication. Count a nested insertion once and an unchanged render zero times. Reuse these controls in palette, form and grid tests. | Playwright observer controls |
| Delivery | Cross interval ms / limit (1000/25, 0/25, 1000/0) with Start over removal, untouched submit and late Shift+Tab back to submit at 100% and actual 400% in Windows Firefox with NVDA. Use the 17 s deadline and delay confirmation to 20.5 s. | One write and one complete NVDA record for each eligible instruction. Observe through at least 24 s after submit. Polls, rerenders and late confirmation add nothing. | Playwright plus native Firefox |
| Focus | Tab after deadline on each path in normal and forced colors. | Amount retains 2, then Note retains OI16. Surviving Batch Increment leads to Inline + popover. Whole target and ring visible, no body landing. | Keyboard and geometry |

Verify: Submit Batch Increment across three polling profiles and three focus paths. Compare complete AM-17 and AM-24 records and silence through late confirmation at both zooms.

## References

- [Epic 17 requirements R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#command-authorization-validation-and-lifecycle)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Command lifecycle](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)

## Notes

High risk because a user can miss the unconfirmed outcome. Independently compare two successive operations with identical text and different identities to catch suppression across operations.
