---
id: 23
type: "story"
title: "Explain and correct repeated or fragmented speech"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
after: [19, 20, 22]
refined: true
hitl: true
risk: "medium"
---

# Explain and correct repeated or fragmented speech

## Description

UX and QA investigate the native speech with the Framework maintainer. Severity is Medium pending attribution. Repeated context and a truncated validation prefix can mask the message. Escalate a lost actionable instruction to High.

Replay initial/repeated palette open, list/group/option narration, Projection tab selection, and the 900 px blank Create Counter submission. Include drawer/overlay return (Skip to content), Escape browse-mode speech, and the two-grid stale records as controls. [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363)

## Requirements

Matrix coverage — AE-09, AM-04/18/19/28 and SS-31.

- When replaying each observation, QA shall classify the speech against its triggering focus event, accessibility semantics and live-region writes.
- If the app emits duplicate context or focuses an incomplete summary, then the corrected interaction shall deliver one complete application-owned message per eligible transition.
- When attribution remains uncertain, QA shall record the reproduction attempts and residual impact for owner disposition.

## Verification

Use native traces during attribution. Story 17.24 independently repeats the affected journeys after code review.

| Check | Input | Expected result |
| --- | --- | --- |
| Native investigation | Capture at least three repeats of each reported transition at the observed size, including first vs repeated palette open at 400% and validation at 900 px. Correlate timestamps, focus target, DOM/accessible name, live writes and NVDA Speaking records. | Per case record expected channel, actual count/text, attribution and disposition. Distinguish built-in mode/role narration and one AM-04 per grid/epoch from repeated app writes. Keep traces outside the ticket tree. |
| Automated regression | For each app-owned cause, add the failing keyboard/event-count assertion before correcting it. Exercise repeat renders, query updates, selection and Escape. | One palette entry focus per open, one selected tab carrying context (SS-31), one fully populated non-live AM-18 summary focused per invalid attempt. Preserve linked-field recovery, AM-19 focus-only and AM-28’s single polite zero-result owner. |
| Disposition | Compare baseline and corrected native logs. For native-only behavior retain a minimal reproduction, version, user impact and named UX/QA assessment. | Each observation has evidence and a disposition. Outstanding material defects have a blocking fix and rerun before owner acceptance. |

## References

- [Epic 17 requirements R1, R2, R3, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) and [announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#interaction-primitives) and [design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Candidate history and prior scoped acceptances](../../../plan-oi-16-ux-f-post-eventstore.md)
- [Architecture and Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
