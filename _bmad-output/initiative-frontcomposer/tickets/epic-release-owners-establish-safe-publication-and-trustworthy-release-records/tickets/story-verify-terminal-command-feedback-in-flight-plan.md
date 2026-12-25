---
title: 'Verify terminal command feedback in flight'
type: bugfix
ticket: 29
created: '2026-12-20'
status: built
baseline_revision: 'a363584de2dbb2e960baa41cdd648757c06eca47'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R5

[17.24](../../../review-oi-16-story-17-24.md) found five silent terminal mounts. Trace submitted commands through rerenders and correct reproduced losses.

## Boundaries & Constraints

**Always** reproduce application defects with a failing regression before correction. Preserve keyed comparisons, localized copy, immediate publication, deadline behavior and prior evidence. Keep uninduced outcomes and native delivery without a replacement run unverified.

**Never** infer cause from initial mounts, replay speech, move focus for speech or implement 17.30–33. Keep OI-16 open and 17.25 and 17.16 pending.

## I/O & Edge-Case Matrix

| ID | Input | Expected | Failure check |
|---|---|---|---|
| R5 | Confirmed, unmapped Rejected, IdempotentConfirmed, NeedsReview, Warning | AM-13, 14, 13, 15, 16 respectively | Compare fixed mounts separately |
| R5 | Start over removed before deadline, then repeat with late Shift+Tab | Surviving command target and visible ring, preserve values | No body landing or stolen focus |
| R5 | Blank Create Counter twice at 1280, 900 and 320 px | Count and required field before Tab, link → Counter key → Tab → Initial Value | No transient alert, fragment or duplicate |
| R5 | Batch Increment, Amount 3, Note OI16 | Keyboard link → Amount → keyboard Dismiss → Amount with 3 and error → Tab to Note with OI16 | No second rejection through ≥3 s settled idle |

</frozen-after-approval>

## Code Map

- `samples/Counter/Counter.Web/CounterSampleCommandService.cs` forwards delayed observations. Mapped rejection is synchronous.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs` binds a stable surface and field mapping. Only `src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs` takes IdempotentInfoMessage.
- `tests/e2e/helpers/announcement-observers.ts` captures transient writes, owner changes and summary content at focus.

## Tasks & Acceptance

- [x] Extend existing theories in `tests/Hexalith.FrontComposer.Shell.Tests/Components/Lifecycle/FcLifecycleWrapper{Threshold,Idempotent,Rejection}Tests.cs` and `Generated/{CommandRendererWrapperIntegration,ZeroFieldFailureAccessibility}Tests.cs` for fake time, locale, replay and distinct operation identities.
- [x] In `CounterSampleCommandService.cs` add opt-in Test specimen Batch outcomes preserving authorization, identity, timing and correct catch-up. In `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor` exercise overrides on a separately submitted persistent wrapper. Preserve ShowLifecycle and filter controls.
- [x] Extend `tests/e2e/specs/projection-command-announcements.spec.ts` using useDeadlineHost and focusAtRemoval. Compare full form writes with the original owner. Test removal, untouched submit and late moves per outcome in normal and forced colors.
- [x] In `speech-transitions.spec.ts`, `policy-gated-command-authorization.spec.ts`, `one-at-a-time-execution-policy.spec.ts` and `accessibility-state-matrix.spec.ts` observe whole forms before Enter through idle, including both summary and live logs after keyboard dismissal.
- [x] Check Shell `wwwroot/js/fc-focus.js` watchRecoveryFocus (currently deadline only), wrapper publication and generated summary timing. Retain scope and late-move guards.
- [x] Adapt the external 17.26 driver. Record commands, counts, full revisions, digests and available links here. Separate writes, accessibility events, NVDA queue, cancellations, Tab overlap and human listening. Escalate lost instructions and record impact, attribution, owner and disposition.

**Acceptance criteria**

- R5 When the first eligible terminal arrives, the original owner shall write its complete localized instruction immediately once.
- R5 When idempotent text is nonblank, it shall replace default AM-13 once. Otherwise AM-13 shall use the default.
- R5 If duplicate or conflicting observations arrive, the first terminal shall stand silently.
- R5 When AM-10/11/12 change, only the last eligible progress shall publish at 250 ms, silent at 249 ms and cancelled on terminal arrival.
- R5 When Update is blocked twice during Create, each attempt shall deliver AM-20 once with focus retained and only Create completing.
- R5 When Start over disappears, recovery shall follow the matrix. For unmapped rejection Tab shall reach Edit and retry from lifecycle context.
- R5 When client validation fails, one complete non-live AM-18 summary shall receive focus per attempt.
- R5 When rejection maps to fields, one complete non-live AM-19 summary shall take priority per operation and suppress AM-14 through dismissal.
- R5 When zero-field validation or returned rejection occurs, one polite instruction shall leave Run focused with Idle next. Replaying each result shall stay silent beyond three seconds.
- R5 When exercised at actual 100% and 400% Firefox zoom, each eligible instruction shall have one complete matching NVDA Speaking record.

## Implementation Notes

### Findings and disposition

- All ten Start over removals failed the first keyboard check across the five outcomes and both engines. The original owner had already published. A focused prompt could disappear with focus on the document body. The Shell now restores the preceding Batch Increment submit only when the prompt held focus until removal, its original wrapper is still in scope, no new control owns focus, and the terminal is eligible. The existing editor/heading fallback, deadline path and mapped-summary priority remain in place.
- Narrow rejection actions overflowed and forced-color rings touched adjacent borders. The focused geometry checks failed first. The wrapper now wraps actions and reserves space for the ring. The final destination check also failed against an intermediate version that opened Amount without an edit request. Returning to submit preserves the operator’s position and lets Tab reach Edit and retry on unmapped rejection.
- No immediate-publication or generated-summary timing failure reproduced on these submissions. No publication delay, replay, focus movement for speech, copy or emitter change. The Test-only Batch option substitutes the authorized delayed confirmation, retaining message identity and observation time. Only actual confirmation publishes catch-up. Separate specimen controls submit fresh operation IDs to a persistent status surface and replay captured zero-field results.
- OI-16 stays open. 17.25 and 17.16 remain pending. The 17.24 initial-mount evidence stands independently. Uninduced outcomes and untested assistive-technology combinations remain unverified.

### Local verification on 2026-12-20

Ran in `run-with-temp` copies from `a363584de2dbb2e960baa41cdd648757c06eca47` with Builds `13b0e048675ee8e3aa2a97eaa9e322d87bad680c`. SHA-256 of `git diff --binary --ignore-submodules` was `23261ba604c2a53ac7cc3fdaeaf6a807ea4453ee98ce6fff86e8e1586dbde597`. The 14-file `submit.sha256` manifest digest was `88459f888e2e8531f50bfcfe78d0dcf138f3cb583345cc363db1d49f141e4eef`. Local logs and scripts are in `~/.local/state/frontcomposer-17-29-gDPWqQT3/`. No CI run link was available.

- Before source edits, Debug `aspire run --detach` failed with six Tenants `Directory.Build.targets(55,5)` errors requiring McpCli.Abstractions 6.0.0. `aspire describe` and `aspire stop` found no running AppHost. No dependency change.
- SDK 11.0.101, `dotnet build samples/Counter/Counter.Web -c Release` succeeded with zero warnings and errors. The Release Shell test DLL ran with `DiffEngine_Disabled=true dotnet` and `-class` for each of the five classes above. All 185 passed. `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` matched both existing seals (3,854 test and 93 contracts identifiers).
- The AGENTS.md solution command in Verification first returned 9,374 passed and 44 failed. The disposable copy lacked Builds history and some subprocesses hit resource and signal failures. With the Builds history restored, a concurrent run aborted with exit 134 during process exhaustion (`Failed to create CoreCLR, HRESULT 0x8007000E`). These attempts do not establish a passing default lane.
- Node 24.22.1, `npm ci` and `npm run typecheck` passed. npm reported one critical audit finding in the existing dependency tree. No packages were upgraded. The six-spec command in Verification with `--workers=5` on intermediate code returned 434 passed, 24 geometry failures, six deadline setup/timeouts and two skips. The six deadline failures included Firefox process crashes under load.
- The initial `-g 'fixed terminal|in-flight .*Start over, forced colors none'` comparison returned ten failures and two passing keyed controls. An intermediate 72-case run returned 64 passes and eight Firefox failures when the stricter submit expectation met the prior editor recovery. Final `npx playwright test specs/{projection-command-announcements,accessibility-state-matrix}.spec.ts --project=chromium --project=firefox -g 'in-flight ' --workers=4` passed 60/60 with the isolated 5 s prompt and 8 s confirmation hosts.

### Windows keyboard and NVDA

Adapted the external 17.26 driver. Used Windows 11 26H2 build 26300.10253, Firefox 155.0.1, geckodriver 0.37.1 and NVDA 2026.2 AMD64 with OneCore English and add-ons disabled. A foreground guard checked Firefox and document focus. A 144 DPI window measured 1280×900 at 100% (DPR 1.5) and 320×225 at actual Firefox 400% (DPR 6, viewport scale 1). The third width was 900×900 at 100%. The driver prepared fields and entry focus, then sent Windows keyboard input. It used fixture actions to mount fixed states and replay existing results. No human listening or audio capture. A complete `Speaking` line and nearby queue activity establish NVDA processing only. A synth-done event can follow cancellation.

- In the external log directory, `hosts-final.sh` and `hosts-submit.sh` launched isolated Test hosts on ports 4474–4479 for Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning and mapped rejection in order. With `d` set to that directory, the driver invocation was `/mnt/c/Python314/python.exe -u "$(wslpath -w "$d/replacement.py")" "$(wslpath -w "$d/replacement")" "1280$cases" "320$cases" "900:blank,1"`. The argument listed each port 4474–4478 once per path (remove, late, survive), then mounts, blank, mapped, zero and blocked. Each trial used `:d4474remove,1` or `:blank,1` syntax. The final `keyboard.py` run used `submit` for output and only the five terminal ports in remove, survive, late order at 1280 and 320. Scripts `verify-native.py`, `analyze.py` and `trials.py` read the named output directories. Local times are CET.
- The first exploratory run lost one setup to outside speech. A complete intermediate replacement captured 41 trials on manifest SHA-256 `dec6ef1e6368e9ab567d7abb9b7e6e18e0cded383a92f9e24b7c4c0306edad29`. The external launcher reported a trailing parse error after the driver had closed because it was edited during execution. The driver logs include all 41 trials through the last 900 px Tab and the NVDA queue. The final launcher passed `bash -n`.
- Keyed controls wrote ten strings on ten replacement nodes. Each had a nearby Windows 0x11e event. None had a matching NVDA `Speaking` record. Attribution remains open with accessibility review under OI-16. The separately submitted wrapper delivered both override and default on both zooms (four terminal writes and four matches). No replay was added to the product.
- In the intermediate run, all 30 Batch terminals had complete records. Eight removals returned to Amount, each followed by SpeechManager.cancel within 122–175 ms of `Speaking`, well before Tab. These could truncate the instruction. The two rejection removals returned to submit without that early cancellation. Shell focus recovery owns the fix above. This observation does not establish a speech-engine cause.
- For the unchanged paths, six blank Create attempts focused the complete non-live AM-18 group once each, then link → Counter key → Initial Value. Both mapped AM-19 operations used link → Amount → five Tabs → Dismiss → Amount 3 with error → Note OI16. All eight groups had a 4 px outline extent and a complete matching record before Tab. The link Tab followed 1,689–2,061 ms after `Speaking`, overlapping cancellation in all eight. No second summary, AM-14 or nonempty live instruction followed mapped dismissal during 3.7 s at Note. Four zero-field attempts each wrote and queued once with Run retained and Idle next, then stayed silent across action replay and 3.3 s idle. Four blocked Update attempts each wrote and queued AM-20 with Update retained. Only the two Creates completed. The four zero-field Tabs and two second Update keypresses also overlapped speech. The residual risk is interruption by navigation. No evidence of a lost write on these paths.
- In default NVDA browse mode, Enter activated submit without a DOM Enter and Firefox dropped the untouched submit’s keyboard ring in 10/10 intermediate trials. The final untouched trials used NVDA+F2 to pass the next key through. The default-mode ring behavior remains an accessibility review risk. Also, in six intermediate trials a Tab about 4.9 seconds after confirmation reached Hide this message immediately before its timer expired, then focus fell to the body. The Shell owner should triage that separate auto-dismiss path under OI-16. The Start over fix does not alter timers or capture other dismiss controls.

### Final Windows terminal matrix

All 30 submissions retained Amount 2 and Note OI16. At prompt removal Batch Increment held focus with an unobscured 2 px ring. Subsequent Tab reached Hide this message for Confirmed and IdempotentConfirmed, Edit and retry for Rejected, and Inline + popover for NeedsReview and Warning. Untouched trials recorded ten DOM Enter events. Every late move preceded removal and retained the chosen target.

Timings are milliseconds from the Windows Enter action. Cells list Tab to Start over if used, Shift+Tab if used, prompt removal, then next Tab.

| Outcome | Zoom | Removal | Untouched | Late Shift+Tab |
|---|---|---|---|---|
| Confirmed | 100% | 5536/8188/10633 | 8073/10465 | 5572/7122/8133/10706 |
| Confirmed | 400% | 5544/8129/10590 | 8068/10462 | 5586/7149/8144/10634 |
| Rejected | 100% | 5570/8182/10571 | 8073/10453 | 5556/7133/8127/10614 |
| Rejected | 400% | 5538/8128/10597 | 8070/10462 | 5561/7080/8120/10603 |
| IdempotentConfirmed | 100% | 5574/8197/10635 | 8074/10467 | 5577/7138/8130/10631 |
| IdempotentConfirmed | 400% | 5565/8120/10616 | 8070/10455 | 5535/7057/8118/10574 |
| NeedsReview | 100% | 5559/8180/10600 | 8072/10468 | 5556/7119/8127/10674 |
| NeedsReview | 400% | 5540/8127/10524 | 8067/10408 | 5563/7086/8117/10594 |
| Warning | 100% | 5544/8186/10503 | 8067/10522 | 5528/7105/8124/10574 |
| Warning | 400% | 5565/8116/10617 | 8072/10404 | 5552/7111/8116/10597 |

- `ids.py` matched each port’s ordered host records independently of the DOM node. All 30 correlation and 30 message identifiers were distinct across operations. Each operation retained its message through acknowledgment, syncing and terminal state. Six actual confirmations produced six confirmation callbacks. No substituted outcome produced one.
- The original polite owner wrote one AM-12 and one complete terminal on each form. Windows 0x11e events for each pair shared an accessible child ID within the event window (−15 to +320 ms). No 0x8003 hide of that child accompanied the terminal. NVDA recorded 30/30 complete matching progress and 30/30 complete matching terminal `Speaking` entries with queue activity within 20 ms. No early manager cancellation before the next key occurred. The first synth-done event preceded the next key in 27 progress and eight terminal cases. Keypress and cancellation overlapped for three progress and 22 terminal cases, including all ten removals. For those removals, Tab was 2,289–2,472 ms after `Speaking`. Audible completion is unverified.
- External `evidence.sha256` covers the source and adapted drivers, host records, summaries, screenshots, queue and test logs. `sha256sum -c evidence.sha256` verified 47 entries. Manifest SHA-256 `adbdd2b514982eee96d74fad151e4965418605b4f667bf1500542f6a68c1cae0`. All owned hosts and drivers were closed.

### Sequential verification and matrix audit

Verified all 14 inputs against `submit.sha256`. The sequential run used `run-with-temp bash "$v/verify.sh"` with `v=~/.local/state/frontcomposer-17-29-verify-OWgeiN7T` exported. The log manifest SHA-256 is `4c0aea2e990e5da839d7cb5fbc2711593833e9877b83c33a57b0eb224ba0c164`. This replaces the resource-limited test attempts above for the changed files.

- Counter.Web Release built with zero warnings and errors. The full default Release command in AGENTS.md passed **9,418/9,418** with zero skips, eight TRX and eight coverage reports. It includes all 185 focused cases. The run used four logical processors, default INT and TERM signals and the pinned Builds history.
- Node 24.22.1 install and typecheck passed with the already recorded npm advisory. The six Playwright specs in Verification ran with five workers, **464 passed, two existing Firefox skips, zero failures**. The skips cover Chromium-only unmapped recovery actions. Both engines ran the new unmapped Tab check.
- All matrix rows passed. The browser results include two fixed versus persistent owner comparisons, 60 in-flight cases covering all five outcomes, three keyboard paths and both color modes, six two-attempt validation cases and four keyboard mapped dismissals. Eight zero-field replay cases, two concurrent-submit cases and 72 deadline recovery cases also passed. Counts overlap the totals above.
- Debug `aspire run --project src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --detach --non-interactive` again exited 2 with the same six Tenants version checks. `aspire describe` found no running AppHost. No dependency pins changed. The browser and native tests ran on isolated Counter.Web hosts.

### Verification after review patches

The 14 implementation and test files matched `inputs.sha256` (SHA-256 `c007d1db55c21af58b0f596494dbd66f43aeb70903d991aa9256a3bca09bbd46`). Same checkout and Builds revisions as above. With `v=~/.local/state/frontcomposer-17-29-review-E6tQbnsO` exported, ran `run-with-temp bash "$v/verify.sh"` and `bash "$v/additional/command.sh"` against the same disposable build. All 60 entries in the external `SHA256SUMS` verified. Manifest SHA-256 `db1b63a472f002a22b1a7e54d1149ac22cf91a38312cf3d81754df37c6d07461`. No CI run.

- Counter.Web Release built with no warnings or errors. The full default Release lane passed **9,418/9,418** with zero skips. All 16 TRX and coverage report hashes matched. Node 24.22.1 install and typecheck passed with the existing critical npm advisory. Six specs with five workers passed **488/490** with two existing Firefox skips and no failures. All **84** in-flight cases passed, including 20 late moves to Note and four blocked same-form attempts.
- The Windows run used the same Firefox zooms and longer waits before Tab. Kept 22 complete trials from `submit` and 21 from `additional/redo`. Repeated cases affected by unrelated speech, timeouts, DPI change, incomplete next-key evidence or browse-mode activation of a different command. With CET timestamps, ran `python3 verify-steps.py additional/redo` and `python3 check-final.py submit additional/redo` from the external directory. The original snapshots and exclusions remain available alongside `verified.json`.
- Both repeated Batch trials passed two Enter keys through with NVDA+F2. At both zooms the delayed snapshot flagged “wrong start” after the prompt had already disappeared. The raw focus events establish View active command → Start over → View active command on rejection and removal → Edit and retry on Tab. Start over held focus for 1,495 ms and 1,436 ms respectively. Each host operation reached one rejection. AM-12, AM-20 and rejection each had one matching queue record. Both progress records had early cancellation, and both blocked and rejection records overlapped navigation.
- For the 30 single submissions, host logs confirmed 30 distinct correlation IDs and 30 distinct message IDs. Values, focus, ring and next Tab matched the earlier matrix. All 30 progress and 30 terminal instructions had a single matching NVDA record and queue activity within 20 ms, with no early cancellation. Seven progress and three terminal records overlapped a key. The three terminal overlaps were prompt removals. The other 27 terminal records had a synth-done event before Tab. The changed waits affect overlap counts. Audible completion remains unverified.
- The ten fixed mounts again had zero matching speech records. The submitted override and default each matched at both zooms. All six blank summaries, two mapped summaries, four zero-field outcomes and four blocked Update instructions matched once each. Navigation overlapped all eight summaries and all four zero-field instructions. Mapped dismissal and zero-field replay remained silent through settled idle.

Post-review keyboard times use the same event order and units as the earlier matrix.

| Outcome | Zoom | Removal | Untouched | Late Shift+Tab |
|---|---|---|---|---|
| Confirmed | 100% | 5567/8217/11863 | 8073/11729 | 5546/7122/8150/11924 |
| Confirmed | 400% | 5558/8141/11885 | 8072/11773 | 5514/7077/8178/11935 |
| Rejected | 100% | 5563/8207/15091 | 8075/14862 | 5555/7144/8171/15103 |
| Rejected | 400% | 5519/8132/14971 | 8079/14888 | 5540/7073/8115/14962 |
| IdempotentConfirmed | 100% | 5532/8199/11881 | 8078/11749 | 5579/7159/8150/11984 |
| IdempotentConfirmed | 400% | 5516/8127/11832 | 8073/11751 | 5580/7120/8110/11968 |
| NeedsReview | 100% | 5550/8192/14955 | 8068/14834 | 5530/7051/8117/14952 |
| NeedsReview | 400% | 5585/8117/15058 | 8109/14871 | 5561/7141/8116/15078 |
| Warning | 100% | 5570/8169/15002 | 8070/14849 | 5559/7111/8144/15058 |
| Warning | 400% | 5563/8110/14956 | 8070/14842 | 5513/7088/8120/15056 |

## Plan Change Log

## Review Triage Log

### Quick review · 20 December 2026

One High and three Medium findings. Three patches and one deferral. No Low, false or uncertain findings.

| Finding | Verdict and route | Evidence and disposition |
|---|---|---|
| Q1 · Zero-field validation replay | Medium · patch | The reset reducer clears the correlation and carries no message. The eight browser checks and the Windows trials replay state actions only. The bUnit test now invokes the generated hidden outcome callback with the actual message and replays its captured announcement on the original surface, group and identity through the real coordinator. Two attempts prove fresh group allocation. The validation exception itself completes the dispatch task once. |
| Q2 · Repeated Batch submission | Medium · patch | Both engines failed to reach Edit and retry on the next Tab because the blocked attempt retained View active command after submit. On unmapped rejection removing focused Start over, recovery now selects this preceding stop when present. Its existing activation removes it when expired and restores submit. Both forced-color checks first failed at the left edge, then passed with the same inset as submit. |
| Q3 · Focused Hide this message expires | High · defer | Six native body landings demonstrate a separate pre-existing timer defect. ScheduleDismiss removes the bar even for an untouched submit that never focused Start over. Framework owns the [follow-up](../../../deferred-work.md#story-1729--focus-after-confirmation-expires). The [integrated review](story-review-the-integrated-accessibility-corrections.md#notes) must address that risk, default browse-mode ring loss and overlap before QA handoff. |
| Q4 · Late move to the recovery target | Medium · patch | A return to submit alone would also pass if removal always refocused submit. Retained that path and added a distinct late move to Note, checking the focus target at removal, ring, value and next Tab to Effective Date across all five outcomes. |

The focused review logs are in `~/.local/state/frontcomposer-17-29-gDPWqQT3/review/`. The red keyboard observations are in `tab-red.log` and the ring failures in `green.log`. The latter passed 10 of 12. The two failed cases and their normal-color controls passed 4/4 after spacing correction in `ring.log`. Zero-field tests passed 24/24.

## Design Notes

Use the stub with a 5 s prompt and 8 s confirmation. Match operation IDs independently of DOM owner identity. Replaying a grid result alone cannot prove command deduplication.

## Verification

Use `run-with-temp` copies. Check Debug `aspire run` and `aspire describe` before code edits.

- `dotnet build samples/Counter/Counter.Web -c Release` and the repository Release default test lane in `AGENTS.md` must pass.
- In `tests/e2e` with Node 24 run `npm ci`, `npm run typecheck` and `npx playwright test specs/{announcement-observers,projection-command-announcements,speech-transitions,policy-gated-command-authorization,one-at-a-time-execution-policy,accessibility-state-matrix}.spec.ts --project=chromium --project=firefox`.
- Record Windows keyboard timing, ring, target, values and next Tab per operation.

## 24 December 2026 follow-up from 17.32

**F11.** Both confirmation variants lost focus to BODY when focused Hide expired in Chromium and Firefox. The lifecycle watcher now recovers submit only when that confirmation disappears at idle. Tests check the actual removal, focus paint, next Tab, untouched submit and intentional moves. The first Chromium and Firefox run passed 47/48. A legitimate early Submitting message preceded the required sync and confirmation pair in one run. The regression now permits only the four ordered progress histories and rejects any extra owner or form write after expiry. Nine targeted cases passed across Chromium, Firefox and WebKit. Default NVDA browse mode, keyboard overlap and audible delivery remain open for UX and QA.

See the [integrated verification record](story-review-the-integrated-accessibility-corrections-result.md) for revisions, commands, independent review and outstanding gates. This follow-up grants no acceptance.

### In-flight recheck on 8d1a488f8

The focused Hide runs passed on Chromium, Firefox and WebKit. The full runs exposed unresolved focus failures during in-flight terminal commands, including cases that exhausted both retries. Do not treat the focused passes as coverage of those transitions.

At `projection-command-announcements.spec.ts:1049` the unheld Start over path starts around 5 seconds and the terminal can remove the control around 8 seconds. Some focus checks observed a disappearing control or changed geometry during measurement. A WebKit late-field case missed the expected focus at removal. The observer did not establish whether the four reverse Tabs had completed. The separate held rejection check does not resolve that uncertainty.

Framework and QA need a same-source replay with milestones for control insertion, input, removal, active element, focus paint and next Tab. Preserve the immediate keyboard paths and all existing checks. Audible delivery, default browse mode and real keyboard overlap remain unknown. See the [17.32 evidence](story-review-the-integrated-accessibility-corrections-result.md#24-december-2026-recheck).

## 25 December 2026 development handoff

The [step 2 evidence](story-verify-terminal-command-feedback-in-flight-result.md) records the verified 17.26 and 17.28 prerequisites, failing controls and the instrumented run. Chromium, Firefox and WebKit each passed 67/67 with zero retries. All five unheld outcomes preserved or recovered the intended focus and retained values. The test now distinguishes a completed Tab from a focus event before key release. No product change. Keep 17.32 blocked and native delivery unverified.
