---
title: 'Explain and correct repeated or fragmented speech'
type: bugfix
ticket: 23
created: '2026-12-18'
status: built
baseline_revision: 'c2f53697c9a9ec338dae821e636509498f92f4e4'
route: full
route_source: pinned
risk: medium
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces** R1, R2, R3, R5

The [December 18 native run](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) recorded repeated palette and tab speech and a clipped phrase before a complete validation instruction. Correlate native speech with application events on the integrated Stories 17.19–17.22 paths. Correct only reproduced application causes.

## Boundaries & Constraints

**Always** preserve Fluent semantics, visible focus, recovery and fresh-row delivery. Keep traces outside the ticket tree. Escalate a lost actionable instruction to High and block acceptance until correction and rerun.

**Never** suppress legitimate role or mode narration, infer speech from DOM checks, replace independent verification (17.24), or decide OI-16 (17.25). Story 17.16 stays pending.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Error handling |
|---|---|---|---|---|
| R1, R2 | First and repeated palette entry | Open, type counter, arrows, repeat render | One search focus per open, one selected option when populated, named list and groups | No focus detour or live result count |
| R2 | No matches | Changing then repeated normalized query | One polite AM-28 after 250 ms for the eligible query | Drop superseded updates |
| R3 | Projection after confirmation | Right from Overview at both zooms | One selected, focused tab and labelled panel, silent SS-31 | Preserve distinct AM-21 on reveal |
| R5 | Empty Create Counter key | Repeat invalid submission at 900 px and zoomed | One non-live AM-18 focus with complete title, instruction, count and error at that instant | Tab then Enter reaches invalid key |
| R5 | Mapped rejection | Amount 3, Note OI16 | One focused AM-19, values retained | No AM-14, recover to Amount |
| R1 | Drawer, settings and palette | Escape, extra Escape | Return once to invoker when dismissed | Distinguish Browse mode and Skip to content from actual focus |
| R3 | Two cached grids | Stale, repeat render, new epoch | One polite AM-04 per grid per epoch | No repeat within epoch |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor` and code-behind combine autofocus, FocusSearchAsync and ScheduleZeroResultStatus. Check when `wwwroot/js/fc-keyboard.js` installs shadow-input relationships. Preserve replacement and fallback support.
- In the same Shell, `Components/Layout/FcPageTabs.razor.cs` prepares tab navigation. `wwwroot/js/fc-focus.js` manages tab focus, overlay return and focusValidationOutcome. `Components/Forms/FcValidationSummary.razor.cs` schedules focus after render.
- `tests/e2e/specs/epic-9-fresh-row-acceptance.spec.ts` covers reveal ordering. Reuse status observation from `tests/e2e/specs/projection-command-announcements.spec.ts` for both specimen grids.

## Tasks & Acceptance

- [x] Record baseline and corrected AE-09 outcomes in this plan using `samples/Counter/Counter.Web` Test host. Compare with the original receipt.
- [x] In `tests/e2e/specs/palette-native-accessibility.spec.ts` and `tests/e2e/specs/speech-transitions.spec.ts` cover matrix edges with keyboard and event-count assertions. Extend `tests/e2e/specs/policy-gated-command-authorization.spec.ts` for mapped rejection. Establish failing assertions before each correction.
- [x] Correct confirmed causes only in the owning Shell files above. Run affected suites, review thoroughly and repeat after fixes.

**Acceptance criteria**

- R1, R2, R3, R5 — When replaying each observation, QA shall collect at least three native repetitions per observed size, separating first and repeat opens at actual 400% and including 900 px validation.
- R1, R2, R3, R5 — For each case the record shall correlate timestamped NVDA Speaking text and counts with expected channel, focus, DOM, accessible names and live writes.
- R1, R2, R3, R5 — If application behavior duplicates context or delivers partial content, each corrected eligible transition shall deliver one complete application message.
- R1, R2, R3, R5 — Where attribution remains uncertain, the disposition shall preserve reproduction steps, versions, attempts, impact and named UX/QA assessment or clearly record that assessment as outstanding.

## Implementation Notes

### AE-09 replay, 18 December 2026

Compared [the receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) on `850f1419421b5519682ff8b71908c22297c27cf8` (Builds `53b8ac80c4758a8df5f472be36ec87771a4a5cef`) with integrated `c2f53697c9a9ec338dae821e636509498f92f4e4` (Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`) and the same source with the working-tree palette correction. The Test host was `samples/Counter/Counter.Web` in Release. Windows 11 26H2 build 26300.10253, NVDA 2026.2 English OneCore with add-ons disabled, Firefox 155.0.1 and geckodriver 0.37.1. Foreground checks and native Ctrl+Plus took 1280×900 at DPR 1.5 to 320×225 at DPR 6. The intermediate size was 900×900 at DPR 1.5.

Times below are representative local wall-clock samples. Three trials per size and condition. The timestamped NVDA Speaking records, viewport, focus, selection and live mutations are retained separately in `~/.local/state/frontcomposer-17-23/`. Compare `base-open.log` and `candidate-open.log` for the palette and settings, `base-pal.log` for the initial probe and `base-control.log` against `candidate-control.log` for the integrated controls. These are automated observations. They cannot establish what a listener heard after speech cancellation.

| Path and expected channel | Integrated baseline and disposition |
| --- | --- |
| Palette first and repeat, Enter from Open command palette at 900 and 320 | A named alertdialog took focus before the input. The first 400% probe focused the dialog at 19:49:31.125 and an input missing its role and label at .128. NVDA recorded “Command palette” once at .363, then “Search results”, “COMMANDS” and “Keyboard Shortcuts” twice from .510. The paired replay had two focus stops on 12/12 opens and no combobox role at entry on 4/12. Dialog speech repeated on 11/12, list and group on 12/12, initial option on 1/12. No nonempty status write. The receipt also had repeated context, with variable dialog counts. |
| Right from Overview after confirmed Create Counter OI16, 1280 and 320 | As in the receipt, two “Projection tab selected” records per trial. At 1280 one tab focus at 19:51:02.646 and one selection transition preceded .730 and .830. The selected tab named its panel. SS-31 had no live write. The integrated path now delivers AM-21 once, absent on reveal in the receipt. One polite revision at .940 yielded “Updated row: OI16.” at .973. The span and its text produced two mutation records. At 320 focus at 19:52:07.951 preceded the two tab records at 19:52:08.023 and .103 and the row at .121. Preserve Fluent selection and focus. Repeated tab context remains unattributed. |
| Blank Create Counter, 900 and 320, AM-18 focus only | At 900 one complete non-live group at 19:50:34.251 preceded “Validation failed”, “Correct the errors before submitting. One error.” and “The Counter key field is required.” at .551. The name appeared as group and heading in one record. At 320 focus at 19:51:55.535 preceded the same instruction at .836. No separate clipped “efore submitti” prefix as in the 900 receipt. Tab then Enter reached the invalid key. |
| Batch Increment, Amount 3 and Note OI16, 320, AM-19 focus only | One complete non-live “Command rejected” group each time. In trial two, focus at 19:53:13.535 preceded “apped error bef” at .712 then “The command was rejected. Correct the mapped error before submitting again. One error.” and “Amount conflicts with the specimen limit.” at 19:53:14.073. The receipt had one complete instruction. No incomplete DOM at focus, no AM-14. Tab then Enter reached invalid Amount with 3. Both values were retained in browser tests. |
| Drawer, 900 and 320, Escape then extra Escape | One focus return to Toggle navigation, two name records as in the receipt. At 900 focus at 19:50:32.079 preceded .287 and .300. At 320 focus at 19:51:53.403 preceded .611 and .628. Extra Escape produced neither focus nor speech. |
| Two cached specimen grids, 1280 and 320, AM-04 | Reconnecting produced the separate connection message and one polite “Data may be out of date.” per grid, as expected. At 1280 writes at 19:51:08.095–.096 preceded .133 and .134. At 320 writes at 19:52:12.889–.893 preceded two records at .923. Repeat result was silent. Browser checks also reconnect and exercise a new epoch. |

### Corrected palette and return controls

Playwright caught `DIALOG → INPUT` in Firefox and `DIV → INPUT` in Chromium at 320px. Both inputs lacked a role at focus. In `fc-keyboard.js` (Git blob `d071df36de269b5e6027c12e0de22355fa94cfa5`), Fluent's opening `beforetoggle` now installs the existing shadow-input relationships before focus. The native palette dialog is inert only during synchronous opening. A microtask removes that flag even if opening fails, and focuses the connected input if open. The normal registration handles replacement and delayed inputs. No changes to tab, validation, dismissal or announcement policy.

| Channel | Baseline and candidate, 900 and 320 |
| --- | --- |
| First and repeat entry | 12/12 opens had one focus on the named combobox, one initial option spoken and two dialog, list and group records each. At 320 first focus at 19:56:33.715 preceded “Command palette”, “Search results”, “COMMANDS” twice each from 19:56:34.008, one “Keyboard Shortcuts View all keyboard shortcuts” at .027 and “Focus mode” at .028. Repeat focus at 19:56:36.733 preceded the same pattern at 19:56:37.024. At 900 first focus at 19:55:42.182 and repeat at 19:55:45.165 preceded the same counts. No result count or populated live message. The focus detour is fixed. Context repetition persists. |
| Type `counter`, Down, append `zx`, then space | Both builds kept focus in search with one selected option when populated. At 320 the candidate selected CounterProjection at 19:56:38.127 and spoke “PROJECTIONS” and “CounterProjection” once at .217 and .222, then “COMMANDS” and “ConfigureCounterCommand” once at .451 and .457. The collapsed combobox name at 19:56:39.555 was distinct from AM-28. One polite “No commands or pages match.” write at .725 preceded speech at .757. At 900 one write at 19:55:48.215 preceded speech at .235. Space cleared the status silently. |
| Palette and settings Escape | Both builds returned focus once to the relevant button. On the candidate at 320, Escape first spoke “Browse mode” at 19:56:34.730 with the palette still open. Dismissal focused Open command palette at 19:56:35.693, then NVDA spoke “Skip to content” at .859 and the invoker at .871. Settings returned at 19:56:45.527 before the same skip link at .686 and “Open settings” at .699. No skip-link focus or live write. Extra Escape was silent. Mode speech was enabled for the candidate. The paired baseline had the same return pattern with no Speaking record on the first Escape. |

The candidate control replay reproduced each baseline focus and message count in all three trials per size. At 320 the drawer focused its invoker at 20:00:38.876 before two name records at 20:00:39.063 and .074. One Projection focus at 20:00:53.553 preceded two tab records at .620 and .689, one AM-21 revision at .692 and one row record at .719. Two grids produced two AM-04 records at 20:00:58.416 and .417, with no repeat on rerender. AM-18 focus at 19:59:20.107 (900) and 20:00:40.988 (320) preceded complete instructions at 19:59:20.348 and 20:00:41.270. AM-19 focus at 20:01:51.906 preceded the complete mapped instruction at 20:01:52.152. No clipped prefix occurred on this rerun. Neither summary used a live channel. All links recovered focus.

Repeated context can slow orientation and a clipped prefix can obscure a correction. No actionable instruction was missing in the recorded trials. Keep severity Medium pending named UX/QA assessment. If an actionable instruction is lost, escalate to High and block acceptance through correction and rerun. Story 17.24 still owns independent verification. Story 17.16 stays pending and OI-16 stays open for 17.25.

### Isolated controls

A static HTML button opening a named native dialog via `showModal()` reproduced repeated context outside the Shell. Use an autofocus combobox with `aria-expanded`, `aria-controls` and `aria-activedescendant` pointing to the selected option in a named listbox and group, with no live regions. At 900px in `isolated.log`, input focus at 19:57:38.198 preceded two dialog, list and group sequences at .381–.393 and one “Keyboard Shortcuts” at .398. This repeated 3/3 with the input owning the active descendant and 3/3 with the listbox also referencing it. Keep the names and active descendant relationships intact.

Native Right from Overview at 1280×900 reproduced double tab speech in 3/3 runs without a prior command, 3/3 suppressing redundant focus calls on the already-active tab and 3/3 on an isolated copy of the Fluent tabs with empty panels, no Blazor binding and no route change. In `tabs.log` one focus and one selection change at 19:58:56.737 preceded “Projection tab selected 2 of 2” at .793 and .839. A plain two-button tablist gave one record 3/3 with selection before focus and 3/3 after. The issue reproduces with Fluent outside route handling. Leave route focus recovery intact.

### Reviewed correction and native replay

The final `fc-keyboard.js` blob is `40b5d759cea7362179f693b656049485458f33e0`. The first correction exposed the input before Escape handling was ready. Dispatching Escape during its first focus failed the new prevention assertion in both Chromium and Firefox. The reviewed version installs the existing keyboard and containment handlers before entry, checks whether focus intent moved and resolves the current input when focus runs. The immediate Escape case now closes the palette, restores the trigger once and leaves the next Tab undisturbed.

Three trials per condition in `final-open.log` and `final-control.log` used the same Windows pair, source and Test host setup. The timestamped `speech-timeline.csv` in the same local directory as the logs includes the baseline, intermediate change, isolation controls and final runs. Each record covers one key or text entry interval. The NVDA queue can cross an interval boundary.

- At 900 and 320 px, all 12 first and repeat opens focused only the named combobox. At 320, focus at 20:09:15.956 preceded two sets of dialog, list and group names at 20:09:16.297–.310 and one initial option at .314. These counts held on all 12 opens. Each search and Down pair produced one record per selected option. Once at 900, CounterProjection was recorded during the Down interval. Six zero-result messages followed six eligible searches. The trailing spaces produced none.
- Palette dismissal followed Browse mode. Each palette or settings dismissal focused the invoker once, with Skip to content also named. Settings entry retained its dialog then heading sequence. The drawer returned once per dismissal, with two invoker records. Extra Escapes stayed silent.
- AM-18 focused a complete non-live summary 6/6 times. At 900, focus at 20:10:21.529 preceded the complete instruction at .828. At 320 the same sequence ran from 20:11:41.993 to 20:11:42.284. AM-19 at 320 was complete 3/3, including focus at 20:12:52.393 and speech at .924. No clipped prefix, competing error announcement or lost instruction. All nine links reached the invalid field.
- At 1280 and 320, each of six Right presses focused and selected Projection once, with two tab records and one AM-21. At 1280, focus at 20:10:50.006 preceded tab speech at .085 and .169 and the row at .173. AM-04 remained one per grid in all six trials. Repeat result was silent.
- The additional 1280×900 run in `final-desktop.log` reproduced the same palette and settings counts. All six opens had one combobox focus and one initial option, for 18/18 across final sizes. AM-19 again had one complete focus-only delivery 3/3, including focus at 20:13:43.194 and the full mapped instruction at .629. All links returned to Amount with 3.

No independent listener verdict or named UX/QA assessment was collected. The residual context repetition and intermittent clipped prefix remain open for assessment. OI-16 stays open.

## Plan Change Log

## Review Triage Log

Four reviews covered scope, defects, edge cases and verification. Verdict counts were 0 high, 13 medium, 6 low, 2 false and 1 maybe-false.

| Finding | Verdict | Route | Evidence and action |
| --- | --- | --- | --- |
| B1 Immediate Escape | medium | patch | Blazor installs the keyboard and containment guards after a round trip. Register them before exposing early focus and check immediate dismissal. |
| B2 Moved intent | medium | patch | The new microtask bypassed the check in focusElement. Respect an intervening move. |
| B3 Supersession | low | patch | The two keystrokes may be debounced as one. Clarify the browser observation and verify the existing controlled-clock supersession test. |
| B4 Timing | low | patch | The browser interval includes the search itself. Use the existing 249 and 250 ms boundary test for precision. |
| B5 Summary descendants | medium | patch | closest misses live errors below the summary. Include the subtree in the focus snapshot. |
| B6 Tab reversal | medium | patch | A final state could hide intervening reversals. Assert selection changes during Right. |
| B7 Nested edits | medium | patch | Ignoring all span edits hides later revisions. Exclude only the initial nested insertion. |
| B8 Stale rerender | medium | patch | Reconnecting twice misses the separate Repeat result path. Exercise it with cached rows. |
| B9 Narrow rejection | medium | patch | Include the measured 320×225 case alongside desktop AM-19. |
| B10 Local logs | false | reject | The plan requires traces outside the ticket tree. The paired logs are retained with timestamps per trial. No external publication was requested. |
| E1 Input absent at open | maybe-false | reject | No measured opening lacked the Fluent input. A native trace with the element definition delayed through showModal would establish a transient stop. Existing registration covers delayed controls. Delaying the entire modal for that unobserved short interval would add a second opening path. |
| E2 Input replacement | low | patch | Resolve the current shadow input in the microtask to avoid a stale reference. |
| E3 Moved intent | medium | patch | As in B2, a later focus move is tracked before the callback. Apply that check at entry. |
| E4 Pending query | low | patch | The first query may never finish. Identify the controlled-clock test that supersedes a pending publication. |
| E5 Publication timer | low | patch | Distinguish the browser lower bound from the timer after results arrive. |
| E6 Nested live role | medium | patch | Extend the snapshot to include implicit live roles in the summary subtree. |
| E7 Mapped error text | medium | patch | Reject transient mapped error and rejection copy in addition to generic AM-14. |
| E8 New live owner | low | patch | A populated live subtree inserted into a silent parent escaped observation. Inspect added owners. |
| E9 Delayed replay | medium | patch | Observe the tab through the coalescing interval after the row arrives. |
| G1 Entry relations | medium | patch | Check the actual controlled list and selected active descendant at the focus event. |
| G2 Live descendant | medium | patch | A nested polite error list escaped both summary and status checks. Extend the shared snapshot. |
| I1 Scope | false | reject | The change claims only application behavior. Agent-operated Speaking logs are distinct from listener experience and independent acceptance. |

## Design Notes

Use passive composed focus and mutation observations starting before the keystroke. Repeated focus calls alone do not prove duplicate delivery. Keep browser coverage distinct from native evidence.

## Verification

### Local results

- The project-local Aspire workflow used `aspire start --non-interactive --apphost src/Hexalith.FrontComposer.AppHost`, `aspire describe --non-interactive` and `aspire stop --non-interactive`. Resources were still starting or waiting at inspection. All browser checks used the separate Test host.
- `run-with-temp` isolated the disposable source and outputs. `dotnet build samples/Counter/Counter.Web -c Release` succeeded with zero warnings and errors. Node 24.22.1 `npm ci` reported one critical audit finding. No dependency changes. `npm run typecheck` passed.
- The five-spec command below with `--workers=3` passed 132, with two built-in Firefox skips for Chromium-only unmapped rejection and six Firefox sidebar navigation failures (`NS_ERROR_CONNECTION_REFUSED` after the shared server stopped). Restoring the same Test host and adding `--last-failed` passed all six. `npx playwright test specs/palette-native-accessibility.spec.ts --project=webkit --workers=1` passed 6/6.
- The AM-21 command below with `--workers=2` passed 8/8.
- `npm run test:a11y -- --workers=6` passed 431/432. The light idempotent-confirmed specimen returned to idle before the transient-state check. `npm run test:a11y -- --workers=1 --last-failed` passed 1/1. This remains a timing-sensitive test under load. Logs are outside the ticket tree at `~/verification/fc-1723/`.

### Post-review verification

The six files under `src/` and `tests/` matched the copies in the disposable workspace. The following local results and the native logs are in `~/.local/state/frontcomposer-17-23/`. No CI run was requested.

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests -c Release -m:4 -p:UseSharedCompilation=false` succeeded. `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcCommandPaletteTests` passed 24/24. This covers AM-28 at 249 and 250 ms and superseding an already pending publication. Browser timing starts at input and includes search.
- The Counter.Web Release build had zero warnings or errors. `npm run typecheck` passed. `npm run test:a11y -- --workers=7` passed 432/432.
- The five-spec command below with `--workers=4` passed 142 with two existing Firefox skips for Chromium-only unmapped rejection. AM-21 with `--workers=3` passed 8/8. `npx playwright test specs/palette-native-accessibility.spec.ts --project=webkit --workers=2` passed 7/7.
- After strengthening tab deselection and seeding the repeated query in the final test file, reran `npm run typecheck` successfully and `npx playwright test specs/speech-transitions.spec.ts --project=firefox --project=chromium --workers=3` passed 14/14. These 14 are included in the five-spec count.

### Reproduction commands

- Use `run-with-temp` for disposable jobs. Check Aspire resource state before changes. Build with `dotnet build samples/Counter/Counter.Web -c Release`.
- In `tests/e2e` with Node 24 run `npm run typecheck`, `npx playwright test specs/{palette-native-accessibility,speech-transitions,policy-gated-command-authorization,sidebar-responsive,projection-command-announcements}.spec.ts --project=firefox --project=chromium`, `npx playwright test specs/epic-9-fresh-row-acceptance.spec.ts --grep AM-21 --project=firefox --project=chromium` and `npm run test:a11y`. Require passing affected checks.
- With Windows NVDA and Firefox, verify foreground, zoom from 1280×900 to 320×225 with native keys and log versions and source/Builds identities. Compare before and after without claiming independent acceptance.
