---
title: "Terminal command focus and announcement histories"
evidence_for: "17.29"
status: built
interactive: true
review: medium
baseline_revision: "a363584de2dbb2e960baa41cdd648757c06eca47"
resume_revision: "173ed885a67e07fd918c4f79c5e1a50c5c4112ae"
builds_revision: "7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73"
---

# Story 17.29 · 25 December 2026

[December 24 replan, step 2](story-review-the-integrated-accessibility-corrections.md#2-in-flight-command-focus) · [Plan and earlier evidence](story-verify-terminal-command-feedback-in-flight-plan.md)

**Built for development review.** The observer could mistake a missed input window or an expired control for lost focus. I changed the tests and evidence collection only. I left Shell behavior, product timers, generated code, specimen controls and localized copy unchanged. Browser evidence does not establish native delivery.

## Development handoffs

Before changing 17.29, I built the Release Shell tests on the resume revision and verified both prerequisites.

- **17.26, F9.** `FcLifecycleWrapperThresholdTests.cs:739` passed 4/4. The warning-first and deadline-first callbacks at both 17 and 120 seconds published only AM-24 immediately. The later callback stayed silent. A disposable expansion crossed those four cases with expiry and expiry +1 ms, and polling interval/budget pairs 1000/25, 0/25 and 1000/0. All 24 passed. The wider lifecycle, polling and surface selection passed 356/356 including the original four. F10 remains open.
- **17.28.** The stale-row blocker predates the [two December 25 corrections](story-announce-no-matches-and-hidden-details-after-filtering-result.md). The SHA-256 values of `git diff --binary <revision>^ <revision> -- src tests` for `788a4a3a7` and `173ed885a` match both recorded patches. I checked all six saved JSON reports, each 15/15 with one attempt per case. These are two overlapping prior runs. Fresh Shell checks passed 5/5 empty-fallback and 10/10 oversized request cases. They include AM-02 before the scheduler runs in the empty-to-empty control, one and two views, creation permission, repeat silence and positive recovery.
- Both plans now record the development handoff as built. Neither grants acceptance.

## Reproduction and diagnosis

The [December 24 reports](story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-evidence) on `8d1a488f873cd0eb2268380bca89a83b20c66afb` had 8 Chromium, 11 Firefox and 20 WebKit in-flight failures. Those full runs used two workers per engine, reached load above 160 on 28 CPUs and ended at the hour limit. The earlier complete run on `47cacfda0` remains separate.

On the unmodified resume revision I selected `in-flight Confirmed (late field|Start over|late move),` in both color modes. Chromium passed 6/6, Firefox 3/6 and WebKit 2/6. The Firefox contrast trace shows Batch Increment focused with confirmation already present, after the prompt disappeared. Another Firefox case checked the expired prompt. Its late-field trace lacked a reliable key-release order. WebKit lost the prompt during measurement, missed Hide, missed a reverse target and reported a Note box above the viewport (top −40.20 px). No unmodified Chromium failure reproduced in that sample.

| Control | Before | After |
| --- | --- | --- |
| Delay only pixel analysis by 3300 ms in a disposable Chromium test | 2/2 late-field runs failed re-querying the removed prompt. One recorded Tab release at 6098 ms and recovery at 8694 ms before any reverse input. | 2/2 passed with the same analysis cost after input. |
| Set the Test host acknowledgement delay to 400 ms in a disposable Chromium run | Exact two-message assumption rejected eligible AM-10. | 1/1 passed with AM-10, AM-12 and AM-13 in both logs. |
| Remove the prompt after the fourth reverse Tab lands but before keyup | A focused Note alone cannot prove completion. | The permanent negative records only three completed reverses. |
| Inject a focus-only 1.026:1 submit ring after removal | Geometry alone passed. | The revised terminal contrast assertion failed as required. |
| Force a failure before the onward Tab | Both histories and prompt paint were empty. | The original error remained visible alongside both histories and both paint measurements. |

The browser recorder starts before Enter. It logs the original nodes, keydown and keyup, focus, animation frames, status changes, insertion and removal. At removal it freezes the completed Tab sequence and last node, then checks the active node in the same mutation checkpoint after Shell recovery. A transient BODY during DOM replacement is distinguishable from a BODY landing. The check rejects an incomplete move even if a subsequent lookup finds Note focused.

The tests capture device pixels while the control exists and decode them after the time-sensitive keys. They check geometry and contrast again on the terminal destination without another key. The geometry scan skips empty layers before walking stacking contexts. The 6000/6500 ms offsets from AM-12, original prompt and terminal timers, 3:1 floor, keyboard checks and 3100 ms settled observation remain in place. Held rejection, immediate outcomes and keyed mounts remain independent.

The first optimization still lost an intermediate Firefox Start over assertion after the terminal had restored submit. I retained that trace and removed redundant checks for empty paint layers. The intermediate Firefox trace (`fourth.json`) recorded insertion at 5167 ms after Enter, focus on Note before confirmation, removal with Note active at 8303 ms and the fourth reverse Tab release at 8304 ms. The new assertion failed. I moved audit setup alongside keyboard navigation and independent overflow reads alongside measurement. The test now holds Shift across the four presses. It still requires all four releases before removal.

Two intermediate commands ended with signal 15 (exit 143) before their reports completed. The retained lines show 48 Chromium passes and 39 Firefox passes plus the timing failure above. Intermediate WebKit finished 67/67. None of those runs fills a gap in the final totals. A separate disposable WebKit probe delayed the fourth keypress until 7280 or 7460 ms after AM-12. All six Confirmed, IdempotentConfirmed and Warning runs kept Note, with the last release 143–739 ms before removal. The original offscreen WebKit observation remains unexplained. No matching settled clipping failure occurred in the instrumented runs. No timing inference extends to all 39 earlier failures.

### Final browser evidence

The 320×225 submissions used normal and forced-colors modes. WebKit exercised the media query only, without system palette replacement. Times are milliseconds after Enter for insertion, terminal text and removal. The two margins measure time **from the final Tab release to removal**, for a return to submit and a move to Note. The timing ranges exclude held rejection. Contrast minima include the held paths. The pixel column uses captured button pixels. The terminal column uses the focused control’s paint and adjacent colors.

| Engine | Passed | Insert | Terminal | Removal | Submit margin | Note margin | Pixel ratio | Terminal ratio |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Chromium | 67/67 | 5035–5410 | 8068–8453 | 8074–8496 | 1136–1218 | 1556–1672 | 11.31 | 5.54 |
| Firefox | 67/67 | 5038–5346 | 8066–8359 | 8071–8376 | 619–1200 | 1012–1670 | 5.56 | 5.54 |
| WebKit | 67/67 | 5037–5224 | 8068–8283 | 8074–8328 | 1096–1218 | 1507–1681 | 17.15 | 5.54 |

Each run comprised one fixed-mount comparison, 24 confirmation-expiry checks at 1280 and 320 px, 40 unheld submissions and two held rejections. All 42 submitted commands per engine kept identical histories for the persistent polite owner and the entire form through at least 3.1 seconds of idle. Per engine, Tab went from submit to Hide 12 times, to Edit and retry 6 times and to Inline + popover 12 times. It went from Note to Effective Date 10 times and from View active command to Edit and retry twice.

**Timing limit.** In one forced-colors Firefox Confirmed case, the late return reached submit before removal. The key released 619 ms before removal. The frame and removal boxes matched, but the pixel check sampled the surviving submit 231 ms after removal. It establishes terminal contrast only. I ran a separate lower-contention comparison one engine at a time with the same settings and `--grep 'in-flight Confirmed (late move|late field), forced colors active'`. The initial one-minute load ranged from 23 to 31. All six cases passed. The Firefox return released 1197 ms before removal and the ring sample started 959 ms before removal with 21:1 contrast. See `quiet-report.log` for all three engines. No extra attempt counts toward the matrix.

Separate controls ran sequentially by engine. Each passed 60/60 (`checks`) and 8/8 (`guards`), including both 17-second Start over deadline modes, observer and paint negatives, AM-18/19/20, zero-field replay and six 17.30 navigation checks. One observer case overlaps. All selected cases ran once per command with zero skips, retries or flaky results. The first control launch failed at discovery because the disposable workspace lacked the Builds helper. I linked the pinned checkout into the workspace before running those tests.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| R5 · first terminal | `FcLifecycleWrapperThresholdTests.cs:80`, `projection-command-announcements.spec.ts:1049` | `FirstTerminalCancelsPendingProgressAcrossOperations`, unheld submissions | English and French fake-clock cases passed. Confirmed and IdempotentConfirmed each wrote AM-13 once. Rejected wrote AM-14, NeedsReview AM-15 and Warning AM-16, each once. |
| R5 · idempotent override | `FcLifecycleWrapperIdempotentTests.cs:76`, `projection-command-announcements.spec.ts:943` | Fixed mounts and persistent submissions | Five separate owners compared with override → blank → override on one owner. Default AM-13 for blank, custom text once for nonblank. |
| R5 · repeated and conflicting observations | `FcLifecycleWrapperThresholdTests.cs:80` | Repeat, conflict, rerender, advance 4 s | First result retained without replay. |
| R5 · AM-10/11/12 | `FcLifecycleWrapperThresholdTests.cs:80,338`, `projection-command-announcements.spec.ts:976` | Clock boundary, 400 ms control, complete histories | Silent at 249 ms, latest eligible progress at 250 ms, cancelled at terminal. Only ordered optional AM-10/11 may precede required AM-12 in these delayed submissions. |
| R5 · AM-20 | `one-at-a-time-execution-policy.spec.ts:36`, `projection-command-announcements.spec.ts:1080` | Two blocked Updates during Create and separate held rejection | AM-20 once per blocked attempt. Update retained focus. Only Create completed. Held Batch returned to View active command after AM-17 and AM-14. |
| R5 · Start over, late move and untouched submit | `command-focus.ts:5`, `announcement-observers.spec.ts:5`, `projection-command-announcements.spec.ts:1105` | Four paths × five real outcomes × two color modes per engine | All 120 unheld paths retained the intended control in the removal turn. All 30 Note paths completed four reverse Tabs before removal. All 30 late returns completed one. No BODY landing or stolen focus. |
| R5 · unmapped rejection and next Tab | `projection-command-announcements.spec.ts:1143` | Onward Tab and both retained fields | From submit, both confirmations → Hide, rejection → Edit and retry, NeedsReview and Warning → Inline + popover. From Note → Effective Date. Amount 2 and Note OI16 retained. |
| R5 · AM-18 | `speech-transitions.spec.ts:16` | Two blank Create attempts at 1280, 900 and 320 px | One complete non-live summary per attempt, no transient live instruction. Link reached Counter key, Tab reached Initial Value. |
| R5 · AM-19 and AM-14 suppression | `policy-gated-command-authorization.spec.ts:193` | Keyboard dismissal at full and narrow widths | One mapped summary, link and Dismiss returned to Amount 3 with error. Tab reached Note OI16. No AM-14 or duplicate through idle. |
| R5 · zero fields | `accessibility-state-matrix.spec.ts:175` | Validation and returned rejection in both themes, replay and idle | One polite instruction per attempt. Run kept focus, Tab reached Idle. Replays stayed silent. |
| R5 · actual 100% and 400% | [Native baseline](story-verify-terminal-command-feedback-in-flight-plan.md#final-windows-terminal-matrix) | No replacement Windows/NVDA run | **NOT VERIFIED**. Viewport size, DOM writes and browser keyboard input do not establish zoom, speech, cancellation timing or audible completion. |

## Reproduction commands and evidence

I used `run-with-temp` workspaces with SDK 11.0.101, Node 24.22.1 and Playwright 1.64.1. The source copy stayed on the resume revision with the recorded Builds gitlink. The shared branch advanced independently during testing. The application, samples and browser sources were unchanged across revisions. With the new Builds pin `d9c91e14376677edf7483a9b085b383963930d4f` on `925572f2ea1a66e88867d3286a67ca35c322b6c6`, a second disposable build passed with zero warnings and errors. The same 4, 15, 356 and 321 Shell selections, clean npm install and typecheck passed again. Playwright listed all 201 cases there. The executed matrix belongs to the original resume revision.

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` built Counter.Web and the test assembly with zero errors and warnings. I ran `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll` with the recorded `-class` and `-method` selections. The 321/321 command selection overlaps the 356-case selection.
- In `tests/e2e`, `npm ci`, `npm audit --json` (zero vulnerabilities) and `npm run typecheck` passed. For each engine I ran `npx playwright test specs/projection-command-announcements.spec.ts --grep 'in-flight |confirmation expiry |fixed terminal mounts' --project=<engine> --workers=1 --retries=0`. Separate Test hosts used isolated ports, output directories and run IDs. The individual engine processes overlapped on a shared host. The final runs started at one-minute load averages of 88–91 on 28 CPUs. They used one worker each. These were focused runs under lower contention than the earlier full run. Load alone cannot assign cause.
- `timeout 300s aspire run --detach --isolated --non-interactive` exited 124 before edits. `timeout 35s aspire describe --non-interactive` exited 7 with no running AppHost. `timeout 60s aspire stop --non-interactive` exited 7 with multiple candidates. I left unrelated hosts alone. AppHost topology, the full Release lane and the integrated browser suites are **NOT VERIFIED** here. No hosted CI run or publication.
- Local logs are in `~/.local/state/fc-1729-173ed885a-Z7cJkoRp/`. See `commands`, `exits`, `probe.diff`, `reconcile.log`, `traces.log`, `final-<engine>/results/playwright.json` and the inline `command-focus` JSON attachments. SHA-256 of `source.sha256` for the four test files is `f72bdcc8db33166c4f82842cf5d526e5a0571bbd17b663784b5974ea2a8585d4`. The test patch including the new helper hashes to `2942cc23460419f990076ba3d069acd8a45b4f1bd40d194c465edb10691205a5`. The nine-report manifest `reports.sha256` hashes to `f4845f945f07ad96cc9d9065845f32dbdf070a25e897c32366e8b03fb1ed2045`.

## Review

Independent medium two-pass review by Codex covered the ticket, handoffs, Shell and generated command paths, browser observers, paint helpers, controls and saved evidence. I addressed both findings, missing terminal contrast and lost failure diagnostics. The reviewer confirmed both changes against the negative controls and 12/12 focused paint runs. The last code review covered the held Shift and concurrent read-only checks. No outstanding code finding. The browser runs finished after source review.

## Handoff

Keep 17.32 blocked and native delivery unverified. Next is 17.31 Metadata, then 17.32 integrated review on one candidate, then 17.33 native accessibility verification. OI-16 stays open. 17.25 and 17.16 remain pending. The earlier fixed-mount silences, default browse-mode ring loss, cancellation and speech overlap with navigation still require native evidence.
