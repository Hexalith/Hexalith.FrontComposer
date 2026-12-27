---
id: 31
type: "story"
title: "Verify projection recovery and diagnostic help"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R3", "R4"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md"]
after: [29, 30]
refined: true
hitl: true
risk: "medium"
---

# Verify projection recovery and diagnostic help

## Description

QA checks projection recovery after the specimen and focus checks in 17.29 and 17.30. The documentation owner verifies the published help destination.

A scripted late Retry move, seeded data and a short fallback observation left native gaps. Metadata opened the intended HFC1002 URL twice, but both tabs reported Site not found. Desktop virtualization with varying neighbor widths remains unverified.

## Requirements

- **R3** — When Retry removes itself while focused, the grid shall move focus to its surviving heading.
- **R3** — If the operator moves before Retry disappears, then the grid shall preserve the newer focus.
- **R3** — When an operator load settles with data, the grid shall announce the eligible AM-03 result once.
- **R4** — When a connection epoch changes, each status owner shall publish only its eligible transition.
- **R4** — If fallback is disabled, then the connection shall remain free of automatic polling and restart requests.
- **R3** — When keyboard focus reaches Metadata or its link, the grid shall expose the whole target and ring.
- **R3** — When the operator follows diagnostic help, the documentation owner shall verify the published HFC1002 content.

## Invariants & Boundaries

Fix reproduced grid defects with regressions. For unavailable help record the failing URL, date, documentation owner and correction or tracked external dependency. Recheck after publication. An opened tab alone leaves the destination unverified.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Retry | Empty → failed → Retry by Tab and Enter. Repeat with a genuine keyboard move to Columns before removal at both zooms. | One request and AM-01 after AM-30. Counters heading then Tab to Columns, or Columns retained on late move. Record next Tab. No repeated request or message. A scripted move alone leaves native evidence open. | Playwright and native |
| Settled load | Complete an operator request with rows. Contrast a seed, unchanged background refresh, empty, offline, slow and capped results. | After the last eligible result in one operation, AM-03 stays silent at 249 ms and announces only that result at 250 ms. Check AM-01/02/08/09/30 independently and exclude seed-only evidence. | Request IDs, fake time and NVDA |
| Two cached grids | Run two fallback-off epochs. Repeat close, state, query and rerender. Confirm each completion via a fresh event or counter before timing silence. | Per epoch two AM-04, one shared AM-05, AM-32 and AM-07 each. No backoff chatter or expiry replay after 3 s. Check manual refresh, focus ring and onward Tab from Disconnected. | Request counts and speech |
| Fallback on | Hold a default connection loss through a confirmed 15 s fallback tick, repeat close and recover. | One AM-06, silent tick, one AM-07 and silent expiry. Keep this distinct from the disabled profile. | Fake clock and native log |
| Metadata | Move Right, Down, Up, Tab, Shift+Tab and Enter on the help link. Page long neighboring values in and out on desktop. Repeat compact geometry at 400%. | Compare widths, row height, remounts, focus and sticky clips. Link opens a new tab by keyboard. Verify https://hexalith.github.io/FrontComposer/diagnostics/HFC1002, final URL, successful response, HFC1002 title and content. | Geometry, keyboard and live destination |

Verify: Exercise late Retry, settled loads, two connection epochs, polling controls and virtualized Metadata. Follow the link by keyboard and verify the actual HFC1002 page.

## References

- [Epic 17 requirements R3, R4](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#projection-state-by-surface-matrix)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)

## Notes

- 2026-12-27 — [F25 publication and live QA](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) passed on both sources. Both issues closed. Keep F27 with QA and native replay on hold.

Medium risk because recovery or help can be unavailable. Confirm independently that a stale render cannot satisfy a repeated-result wait.

- 2026-12-24 — 17.32 returned [two independent checks](story-review-the-integrated-accessibility-corrections.md#3-metadata-navigation-and-live-help). Framework and QA own the desktop timeouts. Documentation owns the live 404 and QA verifies the deployed article at both sizes.
- 2026-12-26 — The [Metadata corrections](story-verify-projection-recovery-and-diagnostic-help-result.md#three-engine-verification-results) cleared F45. [Integrated verification](story-review-the-integrated-accessibility-corrections-result.md#26-december-2026-verification) recorded one recovered local Chromium retry and none hosted. Keep this story in review. Documentation and QA own [F25 publication and live checks](story-review-the-integrated-accessibility-corrections.md#f25--documentation-owner-and-qa). QA retains [F27 live SignalR recovery](story-review-the-integrated-accessibility-corrections.md#owner-acknowledgements-and-dispositions).
