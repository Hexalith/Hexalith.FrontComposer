---
id: 28
type: "story"
title: "Announce no matches and hidden details after filtering"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R3"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md"]
after: [27]
refined: true
hitl: true
risk: "high"
---

# Announce no matches and hidden details after filtering

## Description

Operators hear the filter outcome and can recover on specimen and generated grids. UX and QA use the 17.27 checks to reconcile hidden details on the specimen shared with 17.29.

After a capped result the specimen offered reset to “all 0 counters” and queued no matching speech before reset about 1.1 s later at either zoom. The short window leaves delayed delivery untested. The first hidden-detail result used focused Clear filter text instead of the AM-22 polite message.

## Requirements

- **R3** — When an active filter settles without matches over existing data, the grid shall announce localized AM-27 once through its polite status.
- **R3** — If the same normalized result renders again, then the grid shall remain silent.
- **R3** — If an earlier filter result arrives after replacement, then the grid shall discard its feedback.
- **R3** — When filters exclude all matches, the grid shall keep keyboard access to editing and reset.
- **R3** — If the unfiltered total is unavailable, then the grid shall omit unsupported count claims.
- **R3** — When a settled filter hides an expanded row, the grid shall announce AM-22 once per distinct row and result.
- **R3** — If filtering removes the focused detail, then the grid shall retain a reachable recovery target.

## Invariants & Boundaries

Use UX-AM-1 and SS-15/49. Document the first-focus discrepancy and subsequent result separately with UX. Any proposed channel or wording change needs a recorded UX decision before relying on it. Carry both corrected paths into recovery and native checks.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Separate surfaces | Start a held page, complete capped, apply no-match filter. Repeat independently on the specimen and supported generated paged and local grids with known data. | After AM-08 and AM-09, one polite “No counters match these filters.” with a matching complete NVDA record. No competing reset or count speech. Record behavior per implementation. | Generated output tests, bUnit, Playwright and native |
| Observation window | Reproduce reset at about 1.1 s, then hold a separate settled result for at least 3 s and through speech completion at both zooms. | Time write, speech and reset separately. Detect cancellation, delay or silence. No stale message after reset. Visible total, if supplied, matches the unfiltered source. | Settled-result observer from 17.27 and native trace |
| Identity | Rerender, normalize equivalent input, race a superseded request, reset by keyboard and reapply. Compare an unfiltered empty dataset and an operator load with rows. | Zero duplicate AM-27, one new notice for a new eligible operation. Reset restores data and logical focus. AM-02 identifies genuine empty data, AM-03 only eligible settled loads. | Controlled result order and keyboard |
| Hidden detail | Expand FC-1000, select Success, repeat the same result, settle a distinct still-hidden result, clear, then hide again. | One polite “The expanded row is hidden by the current filters.” per eligible row/result. No repeated focus or duplicate explanation. Verify Clear filter, Enter, returned focus and next Tab. | UX and QA compare focus, accessible description, writes and NVDA |

Verify: Compare capped then filtered results on each surface with true empty, reset and reapply. Count AM-27 per filter result and AM-22 per hidden row and result.

## References

- [Epic 17 requirements R3](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#projection-state-by-surface-matrix)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)

## Notes

High risk because users may miss the filter outcome. Independently compare two grids with different unfiltered totals for cross-surface leakage.

- 2026-12-24 — 17.32 returned a High defect after a single local row reconciled to zero. Follow the [grid regression and recovery checks](story-review-the-integrated-accessibility-corrections.md#1-empty-grid-after-reconciliation) before handing the specimen to command QA.
- 2026-12-26 — The [grid correction](story-announce-no-matches-and-hidden-details-after-filtering-result.md) removed the stale row after the grid reconciled to zero. The [development handoff](story-verify-terminal-command-feedback-in-flight-result.md#development-handoffs) passed 5/5 empty-state and 10/10 length checks. Keep this story in review for [F34–F36 and F39](story-review-the-integrated-accessibility-corrections.md#owner-acknowledgements-and-dispositions).
