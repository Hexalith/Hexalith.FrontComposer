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

## Code Review

### 2026-12-20

**Code review complete.** 0 decision-needed, 23 patch, 20 defer, 1 rejected.

**Hold 17.33.** [Hosted CI attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50636199348/attempts/1) failed on the pinned pair. Independent review by OpenAI Codex with four BMAD reviewers. See the [verification record](../../../review-oi-16-story-17-32.md) for the frozen revisions, negative controls, test results, audit and hosted CI. Product acceptance remains with Story 17.25. A checked deferral records routing only. An unresolved blocker still prevents handoff.

The requester selected the following five recommended defaults as Framework action items on 20 December 2026. All remain open.

- [ ] [Review][Patch] F2 · Conflicting offset totals (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1389,2778–2781] — Use one settled result for both the empty state and speech. Replay changing totals at nonzero offsets through the provider.
- [ ] [Review][Patch] F3 · Filtered exclusion inferred from cache (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:537–553] — Require proof that the filter excludes the expanded row. Test an evicted matching row before claiming it is hidden.
- [ ] [Review][Patch] F15 · Local expansion uses remote cache (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:539–541] — Resolve expansion from the same data displayed by the grid. Test a background fallback read over local rows.
- [ ] [Review][Patch] F18 · Fallback filter metadata (medium, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:863–878] — Carry the actual fallback request’s filter classification into its outcome. Test a restored search without a previous request.
- [ ] [Review][Patch] F20 · Deleted expanded row on Clear (medium, Framework 17.28) [src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcExpandedRowHiddenBanner.razor.cs:144–150] — When Clear disappears after row deletion, focus the missing-row heading. Check the ring and next Tab.

Remaining corrections and regression tests

- [ ] [Review][Patch] F1 · Silent remounted result (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1405,1432] — Use a shared, scoped transition identity and test remount after reset with a different filter.
- [ ] [Review][Patch] F4 · Capped total described as all (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:312–315] — Omit an exact total when capped and add a 10001-row control.
- [ ] [Review][Patch] F5 · Recovery crosses same-key grids (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:795–807,842–850] — Bind restoration to the initiating physical grid before dispatch, including Clear.
- [ ] [Review][Patch] F6 · Recovery takes a later focus (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:788–807] — Reject a late call if a different reset or banner has focus.
- [ ] [Review][Patch] F12 · Premature no-match publication (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1424–1435,2346] — Suppress no-match feedback through registration and pending or failed reads, then announce the settled success exactly once.
- [ ] [Review][Patch] F14 · Absent data called empty (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2777–2781] — Distinguish unknown data from a settled empty result in the rendering predicate.
- [ ] [Review][Patch] F16 · Override context inconsistent (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2816–2873] — Keep template and replacement lifecycle consistent with the items provided.
- [ ] [Review][Patch] F17 · Header count uses local seed (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2946–2949] — Display only authoritative counts and avoid competing labels.
- [ ] [Review][Patch] F19 · Reset supplied by specimen (medium, Framework and QA 17.28) [tests/e2e/specs/filter-announcements.spec.ts:48–70] — Require the generated provider to reload without the specimen subscriber. Verify returned row identity.
- [ ] [Review][Patch] F21 · Clear target unproven (medium, Framework and QA 17.28) [tests/e2e/specs/filter-announcements.spec.ts:126–145] — Assert the exact restored row and the expected following stop via real keyboard input.
- [ ] [Review][Patch] F22 · Pending and failed AM-27 unobserved (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedProjectionAnnouncementTests.cs:2412–2474] — Subscribe before filtering, assert no early speech and check one eligible write after a successful retry.
- [ ] [Review][Patch] F23 · Replacement contents untested (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:1385–1481] — Check full-view cards, detail and context on zero and reset with retained seed.
- [ ] [Review][Patch] F24 · Whitespace normalization untested (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/RoleSpecificProjections/RoleSpecificProjectionApprovalTests.cs:154–160] — Render a padded persisted status and replay its normalized form without another notice.
- [ ] [Review][Patch] F28 · Nested announcement missed (medium, QA 17.26) [tests/e2e/helpers/announcement-observers.ts:38–92] — Add an inserted nested-owner negative control that fails until the observer counts the inner alert.

- [ ] [Review][Patch] F40 · Drawer key can reach the dialog (medium, Framework and QA 17.30) [tests/e2e/specs/sidebar-responsive.spec.ts:424–445] — Wait for drawer readiness and exact tile focus. Record the incidental key and destination URL before checking heading and next Tab.
- [ ] [Review][Patch] F41 · Poll and recovery checks sample too late (medium, QA 17.31) [tests/e2e/specs/speech-transitions.spec.ts:238–261] — Timestamp poll, paint and removal at their sources. Assert duration and order against those events with early-tick and early-expiry controls. Keep the actual fallback tick.
- [ ] [Review][Patch] F42 · Palette pending-state assertion races the render (medium, Framework and QA 17.27) [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:514] — Synchronize the test with the pending render before supplying results. Preserve the 249/250 ms boundary and assert the live write history.
- [ ] [Review][Patch] F43 · Reconnect test inherits the 30-second notice (high, Framework and QA 17.31) [tests/e2e/specs/speech-transitions.spec.ts:185–189,257–261] — Declare 3,000 ms on the dedicated host and assert the effective duration. Retain the 30,000 ms visual host and revalidate the complete browser lanes with unchanged evidence limits.
- [x] [Review][Defer] F7 · Candidate provenance (high, Release owner and QA) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-31.md:142,176] — deferred. The Actions API matches both SHAs on attempt 1 but the commit has no associated PR or hosted independent review URL. The native handoff lacks required provenance.
- [x] [Review][Defer] F8 · Dependency disposition (high, FrontComposer E2E dependency owner) [tests/e2e/package-lock.json:456] — deferred. The unchanged E2E development lock resolves cross-spawn 7.0.6. npm audit exits 1 with one critical package. No owner disposition is evidenced.
- [x] [Review][Defer] F9 · Delayed deadline warning (high, Framework 17.26) [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:625–647] — deferred. Holding both callbacks until expiry at 17 and 120 seconds produced AM-17 immediately before AM-24 in both warning-first cases. This can obscure the final instruction.
- [x] [Review][Defer] F10 · Speech cancellation (high, Framework and UX 17.26) [_bmad-output/initiative-frontcomposer/deferred-work.md:9746–9749] — deferred. Six prior cancellations within 124–174 ms of queueing coincide with Amount recovery. Hearing the entire outcome is unverified. Treat as open risk, not six proven inaudible instructions.
- [x] [Review][Defer] F11 · Confirmation expiry drops focus (high, Framework 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:1026–1034] — deferred. Chromium and Firefox lost focus on both confirmation types when Hide expired, four of four. All eight submit and move-away controls retained focus.
- [x] [Review][Defer] F13 · Builds qualification (medium, Dependency governance) [eng/dependency-graph-policy.json:3760] — deferred. Pinned graph validation returned “consumer projection root source selectors changed” at the first check. The next comparison would also encounter the stale Builds value. Dependency qualification needs its owner even if the CI guard succeeds.
- [x] [Review][Defer] F25 · Published help fails (medium, Documentation owner 17.31) [tests/e2e/specs/responsive-accessibility.spec.ts:1238–1248] — deferred. Both live Firefox activations and a direct GET returned HTTP 404. Operators have no published fix instructions.
- [x] [Review][Defer] F26 · Integrated accessibility matrix (medium, QA 17.32) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md:41] — deferred. The baseline measurements cannot transfer. This review remeasures the changed candidate, with native zoom and platform limits explicit.
- [x] [Review][Defer] F27 · Connection simulation (medium, QA 17.31) [samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor:245–267] — deferred. Direct state events prove the handlers and announcements. They leave live transport recovery unverified. Keep this explicit as a scope limit.
- [x] [Review][Defer] F29 · Browse-mode focus paint (medium, UX and QA 17.29) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-verify-terminal-command-feedback-in-flight-plan.md:99] — deferred. Earlier pass-through trials cannot settle focus paint in default NVDA browse mode. Missing ring can obscure the current control.
- [x] [Review][Defer] F30 · Keyboard overlap (medium, UX and QA 17.29) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-verify-terminal-command-feedback-in-flight-plan.md:140] — deferred. Prior queue records overlapped keyboard speech. UX and QA need to separate overlap from loss or cancellation.
- [x] [Review][Defer] F31 · Repeated native context (medium, UX and QA 17.30) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-30.md:32] — deferred. Repeated platform context can slow navigation. The previous single app writes and returns do not establish duplicate app speech or current audibility.
- [x] [Review][Defer] F32 · Repeated stale context (medium, UX and QA 17.31) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-31.md:61] — deferred. Separate stale owners are expected but listening cost is unresolved. Keep manual refresh and off/on epochs distinct.
- [x] [Review][Defer] F33 · Fixed mounts and transition attribution (medium, QA 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:926–1034] — deferred. A mounted status and a write to an existing owner differ. The submitted cases exercise a new outcome, but silent fixed mounts and real-reader delivery require separate results.
- [x] [Review][Defer] F34 · A to pending B to A (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1383–1401] — deferred. A controlled switch through ReduceLoadPage returned two notices. The path that would silently reuse A still needs a discriminating provider-level trace, since changing a request removes retained results and can advance the session.
- [x] [Review][Defer] F35 · Pending same-request refresh (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1389–1424] — deferred. A same-request read retains the last page, but the normalized key and page group also deduplicate. A new component receiving that retained page mid-refresh would distinguish these cases.
- [x] [Review][Defer] F36 · Recovery stops before settlement (medium unverified, Framework 17.28) [src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcFilterResetButton.razor.cs:49–57] — deferred. A 300 ms limit exists, but grid fallback can survive a slow read. Prove a late focus loss with a delayed provider and a disappearing early target.
- [x] [Review][Defer] F37 · Malformed request length (medium unverified, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:915–920] — deferred. The length addition is unchecked but normal request identities are emitted from actual string lengths. No malformed-identity producer was found. A standalone caller would have to provide one.
- [x] [Review][Defer] F38 · Vetoed navigation (medium unverified, Framework 17.30) [_bmad-output/initiative-frontcomposer/deferred-work.md:9777–9778] — deferred. The built-in guard focuses Stay. An adopter veto without focus handling still needs a controlled test before this can be called a product defect.
- [x] [Review][Defer] F39 · Virtualized provider missing (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:577–584] — deferred. The empty-state return precedes provider registration. Establish whether the server-side seed can omit matching badges on a supported restored snapshot by tracing the initial request.

#### Rejected

- R47 · Overlapping palette import during disposal (false for the claimed sequence). Late imports are released at [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:414–418] and the caller checks disposal again before registering containment at lines 110–116. This does not resolve other potential import races.

### 2026-12-20 · Recheck after Builds v6.22.4 push

**Hold 17.33.** Companion recheck on candidate `355ebc88ee24190901f5caa564d031f258c1abda` with Builds `27a6f6b1123fdc961388b149a0145ffa406a9f97` (`v6.22.4`); [hosted CI #2046 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/attempts/1) failed all three browser jobs. See [the companion recheck record](../../../review-oi-16-story-17-32-recheck.md) and its [delta finding register](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register). All 23 prior patch items and 20 routed items remain open (with upgraded reproduction evidence for F2, F3, F15, F19 and F21), local `check.py` was not re-run on `v6.22.4`, and four newly surfaced follow-ups are added below:

- [ ] [Review][Patch] F44 · Blocked-rejection timing race (medium, Framework and QA 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:994] — Hold rejection until the pre-removal focus check completes, release it, and assert recovery to View active command.
- [ ] [Review][Patch] F45 · Desktop Chromium Metadata focus and popup timeout (medium, Framework and QA 17.31) [tests/e2e/specs/responsive-accessibility.spec.ts:1203,1240] — Verify Metadata cell focus across remount and keyboard activation opening the locally intercepted popup independently of F25.
- [ ] [Review][Patch] F46 · Co-mounted grid scroll-throttle race (medium, Framework and QA 17.31) [tests/e2e/specs/projection-command-announcements.spec.ts:462] — Control time around the 33 ms throttle at `fc-datagrid.js:40` to prove pending-call cancellation on disposal and isolation of the surviving grid.
- [ ] [Review][Patch] F47 · Parallel Release module-run failures (medium, CLI, governance, telemetry and palette owners) [default-final.log] — Retain the `--max-parallel-test-modules 2` failures (CLI abort 134 after 295/393 leaving 98 CLI tests unexecuted, migration/mutation failures, disabled correlation logging 5,024 vs 4,096 B, and F42) for owner triage and confirm concurrent stability.
