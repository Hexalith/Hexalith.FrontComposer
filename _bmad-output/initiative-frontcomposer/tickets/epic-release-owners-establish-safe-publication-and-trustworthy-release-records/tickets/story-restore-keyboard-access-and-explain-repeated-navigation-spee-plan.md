---
title: 'Restore keyboard access and explain repeated navigation speech'
type: bugfix
ticket: 30
created: '2026-12-20'
status: built
baseline_revision: 'f67255e98fb88becb34b07e503d44ab81d0b59c1'
route: full
route_source: auto
risk: medium
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2, R3

**Problem:** Operators can miss both header actions after Configure Counter and hear the drawer trigger before their destination. Repeated overlay and tab context can obscure the selected item or outcome.

**Approach:** Trace keyboard stops, selection and live writes before fixing reproduced application defects. Compare native speech and accessibility events against the corrected palette and grid paths.

## Boundaries & Constraints

**Always:** Preserve R1 shell focus, R2 authorized navigation, R3 scoped announcements, Fluent v5, UX-AM-1 and UX-AE-1. Retain prior geometry, recovery, cancellation, filter and lifecycle fixes. Escalate missing actionable instructions to High.

**Never:** Substitute direct focus or Ctrl+K for Tab, remove accessible names to silence context, change dependencies or CI, expand into 17.31 recovery/help or 17.32 integrated review, or claim 17.33 independent verification, 17.25 acceptance or 17.16 readiness. Keep OI-16 open.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R1, R2 | Post-route | counter → Down → Enter at 100% and 400% | Configure Counter → Skip to content → navigation toggle → theme → palette → Settings → content/form. Reverse, reopen, dismiss, continue | Log every stop and run separate direct and shortcut trials |
| R1 | Drawer at 900/320 vs persistent 1280 | From Projection choose Counter, then More Counter pages → CounterProjection | Overview then Projection, direct heading, Tab to Skip | Escape after entry returns once to toggle, extra Escape quiet, Tab to Change theme |
| R1, R2 | Palette and Settings | First/repeat at all widths, nine Settings opens at 320 | Compare dialog/list/group/option, heading and Display density, return, Skip and Browse mode | No duplicate app speech. Compare failed route AM-23, denial AM-26 and invalid tab AM-31 |
| R3 | Projection before/after confirmation | Switch away/back, duplicate views, scope changes, expiry boundary | Tab retains focus until Tab reaches counters. One “Updated row: {EntityKey}.” per eligible scoped message | No cue replay or expiry speech |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` — `preserveRouteFocusAfterOverlay` redirects trigger focus for three seconds. Check delayed work against `focusRouteHeading` and deliberate moves. Preserve `restoreOverlayOrigin` and containment.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerNavigation.razor.cs` — `NavigateSafelyAsync` suppresses Fluent opener return before HideAsync via `fc-menu.js`. Check native dialog restoration separately. Preserve same-route, cancellation, failure and Escape.
- `tests/e2e/helpers/announcement-observers.ts` — reuse body live-write tracking. Keep `FcPageTabs` selection and `FreshRowAnnouncementLedger` claims unless failing evidence implicates them.

## Tasks & Acceptance

**Execution**
- [x] `tests/e2e/specs/{palette-native-accessibility,sidebar-responsive,speech-transitions,epic-9-fresh-row-acceptance}.spec.ts` — record composed focus order, selected tabs and live writes through every matrix case. Establish drawer focus before measuring return. Demonstrate red regressions before each correction.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` — bound palette recovery to the active transition and prevent native and delayed drawer detours only on routing. Release temporary state even on interruption.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/` — verify controlled-time ledger, generated and indicator coverage and route controls. Extend uncovered cases.
- [x] `_bmad-output/initiative-frontcomposer/review-oi-16-story-17-30.md` — record expected/actual traces, failed reproductions, versions, commands, counts, full revisions, available links and digests. Separate focus/live writes, platform events, queued speech and listening. Document each Medium finding, source or uncertainty, impact, owner and disposition.

**Acceptance Criteria**
- R1 When routing succeeds, focus shall reach the destination heading without a drawer-trigger detour.
- R1 When an overlay dismisses without routing, focus shall return once to its valid invoker.
- R2 When tabbing after Configure Counter, both available header triggers shall be reachable in logical order before leaving the document.
- R2 When the palette opens, its named search editor shall receive focus once.
- R3 When Projection activates, the strip shall expose exactly one selected tab.
- R3 When an eligible row appears, AM-21 shall publish once per tenant/user/entity/message within the active window.
- R1 If context repeats, the UX/QA record shall distinguish its source and operator impact from duplicate application writes.

## Implementation Notes

20 December 2026. Recorded the [native and browser comparison](../../../review-oi-16-story-17-30.md) with full revisions and digests. The baseline failed header traversal and drawer/flyout event order before the Shell changes. Before review, the focused harness passed 51/51 and the six-spec sweep passed 260 with seven existing conditional skips. The first Release default lane passed 9,418/9,418. Checked all four matrix rows against the actual Windows, Playwright and controlled-time results. No public API or ledger changes. The standalone host worked despite the documented AppHost Tenants version blocker. A 17.33 note requests independent replay of truncated desktop route speech. OI-16 stays open.

Review patches honored deliberate moves before palette disposal, followed the original host through content removal and retained drawer protection through Shift and repeated Enter. The four new failing regressions passed after correction. Retested the whole route through Name, single tab selection and all live writes through expiry. A further reconnect check exposed an outdated listener count. It now verifies all six event types and capture modes per registration and no listeners after teardown.

Counter.Web Release and TypeScript passed. The post-review browser run passed 284 with seven conditional skips, no failures or flaky results. All 84 targeted checks and 75 additional checks passed. These sets overlap. Repeated the Windows matrix on the patched code. A second probe identified the intermediate Windows focus target on all four drawer routes as the document. NVDA could still queue earlier navigation context before the heading. The report separates these levels from listening. One unverified adopter veto case is in deferred work.

After an interrupted Release attempt stalled in an unchanged reconnection test, the full post-review rerun passed 9,418/9,418. Checked all eight TRX and coverage pairs and verified the 66-file evidence manifest. The local report includes both the interrupted attempt and the successful rerun. Independent listening and acceptance remain pending.

## Plan Change Log

## Review Triage Log

### Thorough review, 20 December 2026

Four reviews produced 21 observations. Verdicts were 0 high, 15 medium, 1 low, 3 false and 2 maybe-false. The shared findings below use the same correction. The approved intent remains unchanged.

| Review | Verdict | Route and evidence |
| --- | --- | --- |
| Blind 1 · delayed disposal | Medium | Patch. Disposal awaits module acquisition. Capture the existing move flag before clearing the slot so Tab back to the opener wins. |
| Blind 2 · detached palette root | Medium | Patch. The root lookup cannot find an open native host after content removal. Retain the associated dialog on its existing session. |
| Blind 3 · modifier during drawer transition | Medium | Patch. The capture handler aborted on Shift and repeated Enter even though HideAsync could still run. |
| Blind 4 · veto without a focus target | Maybe-false | Defer as unverified medium. The shipped guard focuses Stay and unmatched routes have a recovery path. A separate adopter veto that supplies no focus target needs a fixture. |
| Blind 5 · Escape race | False | Reject the interpretation that the test proves navigation was cancelled. It explicitly models only the JS boundary. The assertion verifies ordinary Escape on the existing route. NavigateSafelyAsync never promises that Escape cancels an already committed activation. |
| Blind 6 · synthetic dismissal | Medium | Patch. Eventual focus cannot count recoveries. Trace close, interruption and removal. Real repeated entry already has separate coverage without reload. |
| Blind 7 · form continuation | Medium | Patch. Native steps reached Name but the automated test ended at the rail or breadcrumb. Exercise Settings and continue to the field. |
| Blind 8 · selection race | Medium | Patch. An early count can read the prior selection. Check identity and uniqueness after each transition. |
| Blind 9 · body writes | Medium | Patch. Observation after submission and filtering by message prefix can omit early or unexpected writes. Check the full stream. |
| Blind 10 · repeated listeners | Low | Patch. Repeated Settings opens retained old focus histories until page teardown. Bound the measurements within each test. |
| Edge 1 · origin revisited | Medium | Patch with Blind 1. The invocation read active focus after awaiting disposal and did not honor the existing movement tracker. |
| Edge 2 · host outlives content | Medium | Patch with Blind 2. A modal blocked immediate recovery while the missing root prevented delayed recovery. |
| Edge 3 · incidental key | Medium | Patch with Blind 3. Suppression and navigation were cancelled by different conditions. |
| Edge 4 · stale selection count | Medium | Patch with Blind 8. The previous tab could still satisfy the count. |
| Verification 1 · host removed open | Medium | Patch. Test removing the host without an open-attribute change so losing the document observer fails. |
| Verification 2 · superseding navigation | Medium | Patch. Change history while dismissal waits and check that stale work cannot focus the newer route. |
| Verification 3 · tab identity | Medium | Patch with Blind 8. Check the sole selected tab’s accessible name at each settled step. |
| Alignment 1 · post-close veto | Maybe-false | Defer with Blind 4. A changed target does not by itself prove a navigation will complete. |
| Alignment 2 · traversal surface | Medium | Patch with Blind 7. Extend browser traversal. Native zoom and setup focus for drawer targets are separately identified in the report. |
| Alignment 3 · speech versus listening | False | Reject a claim of equivalent evidence. The report separates app, platform and queue observations, explicitly withholds listening and flags the desktop fragment to 17.33. |
| Alignment 4 · controlled identity cases | False | Reject a requirement for native expiry-boundary proofs. The story explicitly calls for controlled time and native reveal. Both were exercised separately. |

## Design Notes

Reuse existing observers and isolate route handling from dismissal. A final focused heading alone can conceal intermediate stops.

## Verification

- `dotnet build samples/Counter/Counter.Web -c Release`, then in `tests/e2e` with Node 24 run `npm run typecheck` and `npx playwright test specs/{palette-native-accessibility,sidebar-responsive,speech-transitions,epic-9-fresh-row-acceptance,route-contract,policy-gated-command-authorization}.spec.ts --workers=2` for the matrix and controls.
- Run the AGENTS.md Release default lane including GeneratedFreshRowAnnouncementTests, FcFreshRowIndicatorTests, FreshRowAnnouncementLedgerTests, FcRouteFocusTests and NavigationFailureNotifierTests. Record blockers separately.
- Replay matrix with Windows Firefox/NVDA at actual zoom and compare native ordering with browser observations. Keep logs external. Run thorough review.
