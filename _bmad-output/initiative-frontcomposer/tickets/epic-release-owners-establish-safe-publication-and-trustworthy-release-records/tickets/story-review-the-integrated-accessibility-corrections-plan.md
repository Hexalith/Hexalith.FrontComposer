---
title: Review the integrated accessibility corrections
type: chore
ticket: 32
created: '2026-12-20'
status: built
baseline_revision: '355ebc88ee24190901f5caa564d031f258c1abda'
route: oneshot
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2, R3, R4, R5

Story 17.32 requires an independent decision on whether QA can begin 17.33. The pushed review covers an older source and Builds pair. Earlier automated passes missed three High findings.

Compare the replacement against 17.24, including preserved 17.19–23 behavior and the six correction stories. Challenge each High with a negative control and trace each finding to evidence, impact and owner. Repeat the regression and accessibility checks. Match review, audit disposition and green hosted CI to both full revisions. Withhold handoff on any blocker and return defects to their owners. Keep native delivery and Product acceptance separate.

</frozen-after-approval>

## Implementation Notes

The new review can use a short companion to [the previous record](../../../review-oi-16-story-17-32.md). The product, fixtures and tests are unchanged since that review. Keep its original findings and evidence intact. Run verification in isolated copies and record fresh results separately.

Added the [candidate review](../../../review-oi-16-story-17-32-recheck.md). The hosted run references the correct Builds pin. The critical audit and dependency graph checks still fail. New disposable controls exercise the generated provider and remove specimen assistance on reset.

The candidate remains fixed at the baseline revision above. Concurrent local commits `d429177780343e47e29566fa0b87d7385f9bae7f` and `47fe2f8036444455aaec3cc563ba2dddcb3fef63` recorded these two documents during verification. Neither changed product inputs. This review reports only on the tested pair. Any proposed replacement needs its own review and matching CI.

The serial Release run passed 9,418 tests after a partial parallel run. All three hosted browser jobs failed. The report retains the owner register and the unverified native checks. Completion of this plan records a hold on 17.33.

## Review Triage Log

- **Medium, patched (R2, R3).** Both rejection replays passed the initial focus and paint checks before failing at `responsive-accessibility.ts:1152`. Corrected the report to distinguish pre-removal focus from unverified recovery.
- **Medium, patched (R2, R4).** The Chromium validator excluded ten of 111 files. Matched all 15 missing state names to the separate replay and recorded 101 eligible initial states.
- **Medium, patched (R2, R5).** The Chromium failures at `responsive-accessibility.spec.ts:1203,1240` concern ArrowRight and a local popup. Assigned both to Framework and QA in 17.31 independently of the live 404.
- **Medium, patched (R2, R5).** Firefox observed a second scroll callback at `projection-command-announcements.spec.ts:462`. Assigned a controlled timing check to Framework and QA in 17.31 because dispatch can precede disposal after 33 ms.

## Verification

- Verify both Git revisions, the 17.24 bundle, hosted attempt and review attribution.
- Run the focused .NET classes and Release default lane. Run Node 24 installation, audit, typecheck, browser journeys and per-engine accessibility validation with unchanged limits.
- Inspect AE-01–09, AM-01–32, failing controls, omissions, owners and release gates against the [story](story-review-the-integrated-accessibility-corrections.md). Check links and run `git diff --check`.
