---
title: Verify projection recovery and diagnostic help
type: bugfix
ticket: 31
created: '2026-12-20'
status: built
baseline_revision: 'd875d971a2b9b67037b725f4a5e8e21f30a45d0e'
route: full
route_source: auto
risk: medium
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R3, R4

**Problem** Seeded results, scripted focus and unchanged text can mask lost feedback. The previous help tab reached a GitHub Pages error.

**Approach** Exercise real transitions on the updated Counter specimen. Correlate requests, completed renders and whole live logs with controlled time and Windows keyboard traces.

## Boundaries & Constraints

**Always** Reproduce each defect with a failing regression before correction. Preserve previous accessibility paths, both prerequisite changes, the existing Builds checkout and historical receipts. Report blocked checks separately.

**Never** Treat a mocked destination or seeded result as live evidence. Leave integrated review to 17.32, independent replay to 17.33, OI-16 open for 17.25 and readiness pending for 17.16. No publication or CI changes.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Error handling |
|---|---|---|---|---|
| R3 | Retry | Empty, failed, Tab, Enter at 100% and 400% | One request and AM-01 after AM-30, heading then Tab to Columns | Genuine Tab before removal retains Columns. Record onward Tab and reject replay |
| R3 | Settle | Distinct results in one operator request | Last eligible AM-03 once at 250 ms, silent at 249 ms | Exclude seeds and unchanged background reads. Count empty, offline, slow and capped separately |
| R4 | Two cached grids | Two interval-zero epochs with repeated close, state, query and render | Two AM-04, one shared AM-05, AM-32 and AM-07 per epoch | No automatic polls, restarts, backoff chatter or expiry replay after 3 s |
| R4 | Default fallback | Close, immediate refresh, 15 s tick, repeated close, recover | One AM-06 then one AM-07 | Confirm completed tick and silent expiry |
| R3 | Metadata | Desktop virtual pages with varying neighbors, compact 400%, Right, Down, Up, Tab, Shift+Tab, Tab, Enter | Whole cell, link and ring clear sticky clips, new tab | Compare widths, heights, remounts and focus across windows |

</frozen-after-approval>

## Code Map

- `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor` counts operator actions. Complete("two") creates a background operation. RepeatAsync only counts pending repeats. SetConnection simulates transitions.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` keys load feedback by correlation and count. Preserve recovery guards in Shell `wwwroot/js/fc-focus.js` and metric handling in `fc-datagrid.js` unless red.
- `tests/e2e/helpers/announcement-observers.ts` tracks transient writes. Reuse scoped host setup from projection-command-announcements. Default stub lacks an active EventStore driver.

## Tasks & Acceptance

- [x] Extend existing tests under `tests/Hexalith.FrontComposer.Shell.Tests/` in Generated/GeneratedProjectionAnnouncementTests.cs and Infrastructure/ProjectionConnection/ProjectionFallbackPollingDriverTests.cs. Check subscription restart controls and matrix edge cases with fake time.
- [x] Extend `tests/e2e/specs/{projection-command-announcements,speech-transitions,responsive-accessibility}.spec.ts` for the matrix. Prove completion before silence and compare unfiltered writes.
- [x] Add scoped controls in `AccessibilityScenarioControls.razor` for original request completion, repeat counters, manual refresh, actual polling and virtual rows. Limit host wiring in `samples/Counter/Counter.Web/Program.cs` to Test where needed. Correct reproduced defects at source.
- [x] Record native and automated results in `_bmad-output/initiative-frontcomposer/review-oi-16-story-17-31.md` with commands, counts, full revisions, links and digests. Retain raw evidence externally.

**Acceptance criteria**

- R3 When Retry disappears, the grid shall respect the most recent keyboard focus in both branches.
- R3 When a result settles, independent AM-01/02/03/08/09/30 counts shall match the announcement matrix.
- R4 When a repeat is requested, a fresh event or counter shall precede the silence window.
- R4 When disconnected, manual refresh shall remain available and the Disconnected ring and onward Tab shall be observable.
- R3 When Enter opens https://hexalith.github.io/FrontComposer/diagnostics/HFC1002, verification shall check final URL, success status, diagnostic title and remediation content.
- R3 If unavailable, the record shall identify date, URL, documentation owner, tracked dependency and post-publication recheck.
- R3, R4 When reporting findings, QA shall distinguish writes, platform events, queued speech and human listening and document impact, attribution, owner and disposition.

## Implementation Notes

The operator approved preserving the pre-existing Builds mismatch. Aspire run and describe succeeded before implementation and the AppHost was stopped. Logs and live GET (404) in `$HOME/.local/state/frontcomposer-17-31`. Reuse external Windows drivers from `$HOME/.local/state/frontcomposer-17-30-1000` including msaa.py and run-native.sh. Use run-with-temp per workspace instructions.

The [QA record](../../../review-oi-16-story-17-31.md) distinguishes pre-review and post-review checks. Controlled time covers the winning operator result and the 15 s fallback interval. The full browser history covers the two cached grids, offline, ordinary and late Retry, and the Metadata windows. A live GET and keyboard activation reached the requested URL with HTTP 404. The documentation owner retains the publication dependency. OI-16 stays open.

Changed Counter.Specimens and Counter.Web Test controls, the Shell row metric observer, two existing Shell test classes, three Playwright specs and their host helper. The placeholder-only regression failed on all three engines before the measure guard. Follow-up controls failed on a dropped dispatch, missing scope and a skipped badge render before the specimen corrections. The 51-case follow-up passed across all three engines.

After review the WebKit check caught a newly clipped Disconnected control. A controlled case failed in three engines before the Shell keyboard filter began watching the connection host for focused actions. Six re-registration and simultaneous-resize cases then failed before extending that watch. The nine controlled cases passed with the final correction.

Final checks on 20 December 2026 passed 9,418 Release tests and 1,391 browser tests. One Firefox bevel fixture skipped. The native replay at 100% and 400% matched 54 live changes with 54 queued NVDA phrases. Both live Firefox help checks failed with HTTP 404. The [QA record](../../../review-oi-16-story-17-31.md#verification-after-thorough-review) retains the commands, digests and documentation dependency. Story 17.33 has the recheck note. Human listening and independent approval remain pending.

## Plan Change Log

## Review Triage Log

20 December 2026. 35 observations across four reviews and focused follow-up. No high findings. 24 medium, nine low and two false. The patches address 31 observations. Two low risks and two refuted claims were rejected.

Four reviews examined the working diff. B is blind review, E covers edge cases, V checks verification gaps and A compares implementation with intent.

| Finding | Verdict | Route and evidence |
|---|---|---|
| B1 · result replay | medium | Patch. The current rows could satisfy ReferenceEquals before dispatch. Require a matching delivered action and fresh accepted rows. |
| B2 · render callback | medium | Patch. A parent callback can finish with neither grid updated. Check both grid post-render calls. |
| B3 · scope of the polling count | false | RecordPoll counts successful Counter completions. Zero automatic attempts is independently checked at the scheduler boundary in Driver_DoesNotRun_WhenIntervalIsZero and Closed_WithFallbackDisabled_DoesNotRestart, before any badge or Counter read could fail. |
| B4 · missing scope | low | Patch. StartPage could leave the previous task available on early return. Clear the completion before scope resolution. |
| B5 · consecutive repeats | medium | Patch. A render could cancel queued result feedback. Separate the silence windows. |
| B6 · early tick | low | Patch. The fake clock pins 15 seconds but the host check only bounded late arrival. Check elapsed time in the host trace. |
| B7 · early expiry | low | Patch. Hiding within four seconds alone admits a brief flash. Check elapsed time as well. |
| B8 · offline history | medium | Patch. The connection history excluded transient grid writes and ended before fresh data. Observe the body through settlement. |
| B9 · table identity | medium | Patch. A pre-load handle can change before scrolling. Check each consecutive settled window, including return. |
| B10 · lost scroll focus | medium | Patch. Explicit cell setup can hide a lost scrollport focus. Assert focus before setup. |
| B11 · placeholder attribute | low | Patch. Content mutations also wake the observer. Remove flags after content settles. |
| B12 · queued disabled loop | low | Reject. Fake time cannot drain a hypothetical queued continuation, but OnConnectionChanged rejects zero synchronously and RunAsync checks again before triggering. Private loop inspection would couple the test to scheduling internals. The independent browser, scheduler and fake-hub checks remain. |
| B13 · order of pending renders | low | Patch. The native and Playwright runs reach the command input on different sides of the second repeat. Label both sequences. |
| E1 · first table handle | medium | Patch. Capture the initial handle after settling row one. |
| E2 · final remount | medium | Patch. The final restored width alone could hide a replacement table. Compare to the middle window. |
| E3 · zero interval scheduling | low | Reject. Same asynchronous test limitation as B12. No queued task exists at zero in either startup or transition paths. A private task probe adds complexity for an unobserved state. |
| E4 · old page completion | low | Patch. Invalidate the completed task before the early scope return. |
| E5 · offline history | medium | Patch. Include every live owner and the completed read. |
| E6 · grid acknowledgments | medium | Patch. Verify fresh grid activity after the render control fires. |
| V1 · no dispatch | medium | Patch. A repeated action needs a new delivery and accepted result before testing silence. |
| V2 · unbound callback | medium | Patch. Instrument both generated post-render hooks so an empty callback cannot satisfy the wait. |
| V3 · attribute-only materialization | medium | Patch. Test the attribute filter independently of child-list changes. |
| V4 · return window | medium | Patch. Check the return table against its direct predecessor. |
| V5 · disconnected traversal | medium | Patch. Exercise the focused button after activation, the visible status and the next Tab. |
| V6 · transient offline duplication | medium | Patch. Compare complete page history including any stale update. |
| A1 · replay and render | medium | Patch. Both earlier waits could pass on controls alone. Verify the grid observations. |
| A2 · window transition | medium | Patch. Check scroll focus and successive table identities before refocusing. |
| A3 · disconnected state | medium | Patch. Check traversal after the state change in addition to the pre-transition focus path. |
| A4 · offline writes | medium | Patch. Observe through refreshed page settlement. |
| A5 · Builds difference | false | The initial status and gitlink inspection predate the work. The user authorized preserving this checkout, and neither revision changed. |
| E7 · retained focus after re-registration | medium | Patch. Re-registering the shell filter disconnected the notice watch while focus remained unchanged. Arm it for an already focused action. |
| E8 · simultaneous resize | medium | Patch. A resize could replace the prior notice measurement. Schedule the reveal for an eligible visible action as well as a heading. |
| E9 · upper clipping | low | Patch. A positive bottom margin admits an offscreen action above the scrollport. Assert both edges. |
| V7 · reconnect coverage | medium | Patch. Re-registration with retained focus failed in all engines before arming the initial watch. |
| V8 · notice expiry | medium | Patch. Add a visible upper-edge case for notice removal, separate from the deliberate scroll-away check. |

## Design Notes

Use separate zero and default hosts. A first poll alone cannot establish the periodic tick. Keep network-dependent publication checks separate from deterministic popup tests.

## Verification

- Run repository Release default lane via `run-with-temp` with all eight modules and standard exclusions. Build Counter.Web Release.
- In `tests/e2e` with Node 24 run `run-with-temp npm run typecheck` and `run-with-temp npx playwright test specs/{projection-command-announcements,speech-transitions,responsive-accessibility}.spec.ts --workers=2` across engines.
- Replay Windows Firefox/NVDA at real zoom, compare with HTTP GET and review all changes thoroughly.

## 25 December 2026 development handoff (F45)

The [step 3 evidence](story-verify-projection-recovery-and-diagnostic-help-result.md) records the isolated verification against `45e8e6a67` and pinned Builds `6c46e86d4` while preserving the local `references/Hexalith.Builds` checkout (`82ffd849`). Eliminating redundant `fc-datagrid.js` scroll-margin/transient-style reflow probes and document-wide scans, caching `preparePaintAudit` color parses and `readFocusGeometry` lookups, clipping keyboard contrast screenshots to the focus ring, and avoiding table-wide ARIA-name locator scans cut desktop `D2 Metadata` times by 2.6–4.0× across all three engines (`7.5–9.0s` Chromium, `10.7–11.4s` Firefox, `10.2–10.5s` WebKit at `--workers=1`; `10.7–13.4s` at `--workers=2`) and turned the 4× CPU-throttled Chromium timeout (`>60s`) into `24.9s / 23.5s` passes. Chromium, Firefox, and WebKit passed `D2 Metadata` (`27/27`), `C2` row-metric/geometry controls (`42/42`), and recovery/polling (`57/57`) with zero retries; Shell unit tests passed `166/166`; sibling Chromium callers passed `54/54`. Published `HFC1002` returned HTTP 404 in `curl` and live Firefox (`2/2` failed) on December 25. [F25 publication and live QA](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) passed on December 27. Keep Story 17.32 blocked and native delivery unverified.
