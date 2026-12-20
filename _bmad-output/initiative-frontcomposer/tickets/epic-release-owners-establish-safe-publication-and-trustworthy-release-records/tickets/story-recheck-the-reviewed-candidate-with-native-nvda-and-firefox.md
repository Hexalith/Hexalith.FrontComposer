---
id: 33
type: "story"
title: "Recheck the reviewed candidate with native NVDA and Firefox"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3", "R4", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: [32]
refined: true
hitl: true
risk: "high"
---

# Recheck the reviewed candidate with native NVDA and Firefox

## Description

UX and QA independently repeat the corrected journeys on the exact candidate from 17.32. Product receives a new scoped receipt for 17.25.

Use the 17.24 receipt as a comparison baseline only. This is an evidence-only rerun on Windows. The reviewed source, fixtures and tests stay frozen.

## Requirements

- **R1** — Before testing, QA shall match the installed candidate to the full source and Builds revisions in the 17.32 review and CI.
- **R1** — When verifying accessibility, QA shall run native Windows NVDA with Firefox at ordinary and actual 400% browser zoom.
- **R2** — When replaying palette entry, QA shall measure the unfiltered choice before any navigation or typing.
- **R3** — When replaying filter results, QA shall record each grid implementation separately.
- **R4** — When replaying recovery, QA shall demonstrate completion before counting silent repeats.
- **R5** — When replaying commands, QA shall classify each terminal instruction by completeness and count.
- **R1** — If a required check fails or lacks evidence, then QA shall withhold a passing receipt.
- **R1** — If the candidate changes, then QA shall repeat native verification after renewed review.

## Invariants & Boundaries

Use /counter, /counter/counter-projection and /__frontcomposer/specimens/type?accessibilityScenarios=true with the grid and Retry variants in the report. Record listening only if performed. A failed or incomplete run returns to correction, 17.32 and a fresh run. Product alone decides OI-16.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Provenance | Record review and CI links, full SHAs, date, operator, device, OS, scaling, Firefox and NVDA versions, language, synth, actual voice per session, add-ons and settings. | Counter.Web Test host, scenario flags, routes, polling profiles, input method and versions reproducible. Identify simulated states and any assisted setup. No assumed voice or borrowed evidence. | New dated receipt |
| Zoom | Reset Firefox at 1280×900 CSS px and 100%. Use native zoom keys, visually confirm 400%, measure 320×225 and recheck indicator. Include 900×900 at 100%. | Record viewport, DPR, key sequence and zoom confirmation. Reject lost foreground, wrong viewport and intercepted input. No CSS zoom, emulation, helper scrolling or scripted focus as native proof. | Windows keyboard |
| High findings | Replay the operator journeys in 17.26–28 at both zooms. Cross-check controlled timing, mutation observers, opening races and forced colors against 17.32. Repeat each deadline profile and focus path, first/repeat/shortcut palette entry and both filter windows at least three times per size. | All eligible AM-17 and AM-24 instructions complete exactly once, zero clipped initial targets or outlines, one complete AM-27 per eligible result. No stale speech. Report denominators by case and zoom. | Timed native traces |
| Outstanding risks | Run 17.29–31, including all five in-flight outcomes, keyboard Dismiss, late Retry, settled loads, actual fallback tick, both epochs, onward Tab, repeated context and published help. | Repeat noisy and removal paths at least three times per size, retaining the longer Settings series. Record actual next Tab, effective clip, each ancestor, occlusion and ring paint. Include drawer and validation at 900 px. | Independent UX/QA replay |
| Regression scope | Replay 17.19–23 and the 17.24 matrix including narrow navigation, visible statuses, polling-off text, fresh-row and zero-field controls. Reconcile AE-01–09 and AM-01–32. | Separate native, automated, unsupported, failed and unexercised rows. Include offline, no registrations, startup failure, denial, navigation failure and tab fallback as distinct cases or documented gaps. | Matrix against 17.32 |
| Disposition | For each transition compare expected vs actual copy, count, timing, silence interval, focus, geometry, accessibility events and application writes with NVDA Speaking. | Attribute queued speech separately from audible completion, human listening and owner sign-off. List exclusions, severity, owner and next action. Preserve the old receipt. Store raw traces externally with digest and location. | Candidate-specific receipt |

Verify: Compare expected and actual focus, geometry, writes and NVDA records on Windows at 100%, actual 400% and the 900 px cases. Withhold acceptance on missing evidence or failures.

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

High risk because old receipts cannot support a replacement. Independently reconcile raw trial counts and manifest digest before handing the result to 17.25.
- Replay 17.30 desktop rail from Projection to Counter. NVDA queued a truncated Overview label without the Counter heading on 2/4 activations despite direct h1 focus. Compare Windows focus and cancellation against review-oi-16-story-17-30.md.
- Recheck the HFC1002 publication dependency in review-oi-16-story-17-31.md. Both native zooms and the public GET returned HTTP 404 on 20 December 2026. Require the final URL, HTTP 200, Unsupported field type title and remediation after publication.
