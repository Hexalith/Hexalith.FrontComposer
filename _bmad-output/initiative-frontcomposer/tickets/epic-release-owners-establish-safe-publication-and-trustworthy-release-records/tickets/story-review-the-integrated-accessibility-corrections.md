---
id: 32
type: "story"
title: "Review the integrated accessibility corrections"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3", "R4", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: [26, 27, 28, 29, 30, 31]
refined: true
hitl: true
risk: "high"
---

# Review the integrated accessibility corrections

## Description

An independent reviewer checks the combined corrections and regression evidence from 17.26 through 17.31. QA receives one reviewed candidate for 17.33.

The previous local bundle has no matching hosted review or CI. Its automated passes coexisted with three native High findings. This review covers the replacement including test and fixture changes.

## Requirements

- **R1** — When corrections converge, the reviewer shall identify one immutable candidate by full source and Builds SHAs.
- **R2** — When reviewing the candidate, the reviewer shall check each changed journey against its regression evidence.
- **R3** — If a test can pass without exercising the transition, then the reviewer shall require a discriminating regression.
- **R4** — If review or CI provenance is missing or mismatched, then QA shall withhold the native handoff.
- **R5** — If a blocking finding remains, then the reviewer shall return it to its owning correction.
- **R1** — If the candidate changes, then the reviewer shall repeat review on the replacement.

## Invariants & Boundaries

Review integrated fixes after all six correction and coverage stories. Keep verification-only unknowns explicit for 17.33. A missing native result cannot become a pass during code review.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Scope | Inspect the integrated diff against the 17.24 baseline, including prior 17.19–23 behavior, specimens, generated paths, localization, focus and observer changes. | Each High, Medium and gap maps to an owner, evidence and disposition. Require a failing-before and passing-after demonstration for reproduced defects. Separate unverified risks from confirmed defects. | Independent code review |
| Regression | Run focused lifecycle, polling, surface status, grid, generated output, focus, filter and fresh-row tests. Run browser typecheck, palette, route, sidebar, speech, authorization, table, reconnect, projection and accessibility suites. | Record exact commands, environments, pass/fail/skip/retry counts and overlap. Include Chromium and Firefox, supported WebKit coverage and the governed CI lanes. No weakened checks or unexplained omissions. | Test records and hosted CI |
| Accessibility | Check AE-01–09 on changed states in light and dark themes. Include spacing overrides, 24 px targets, focus paint, contrast, forced colors, reduced motion, semantic keyboard checks and axe with wcag22aa. | No serious or critical axe impact. Identify unclassified results and capability limits. Remeasure each exception including density radios and breadcrumb spacing. | State matrix and visual review |
| Release to QA | Match review URL, reviewer, date, findings and resolutions to successful hosted CI run and attempt and both SHAs. Reconcile the unresolved critical npm audit report with the dependency owner. | Only a reviewed candidate with passing regressions and applicable gates goes to 17.33. No suppressed audit, inherited approval or unsupported waiver. Residual Medium items have named owners and impact. | Signed or attributed review record |

Verify: Match full source and Builds revisions to review and green hosted CI. Check the regression matrix, resolve blocking findings and document each residual.

## References

- [Epic 17 requirements R1, R2, R3, R4, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#accessibility-floor)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Command lifecycle](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)
- [Responsive navigation](../../../ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html)

## Notes

High risk because a green automated run missed all three failures. Independently challenge one negative control per High and compare the candidate identities across every receipt.
- Check the 17.26 Q1 delayed timer regression with Framework before QA handoff. At expiry a queued degraded tick can still publish AM-17 immediately before AM-24.
- 17.29: Review the six native body landings when focused Hide this message expires, default NVDA browse-mode focus-ring loss, and keyboard overlap with speech. See the 17.29 plan and deferred work. Keep audible completion unverified for the fresh run.
