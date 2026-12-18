---
title: 'Repeat native accessibility verification on the integrated candidate'
type: chore
ticket: 24
created: '2026-12-18'
status: built
baseline_revision: 'c2f53697c9a9ec338dae821e636509498f92f4e4'
route: full
route_source: pinned
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2, R3, R4, R5

[December 18](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) exposed offscreen activation, lost focus and missing or fragmented speech despite green checks. Independently repeat Stories 17.19–17.23 on the approved isolated commit `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`.

## Boundaries & Constraints

**Always** verify review and focused regressions before native execution. Compare source and Builds across review, CI and native records. Identify missing evidence. Repeat on any reviewed replacement.

**Never** substitute automation, a narrow viewport or earlier exceptions for fresh native evidence. Leave product code unchanged, Story 17.16 pending and OI-16 open for Product in 17.25.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Failure check |
|---|---|---|---|---|
| R1, R2 | Drawer, settings, palette | Both routes, first/repeat entry, counter, reverse arrows, change query, Enter, reopen, Escape twice | Heading or invoker focus, correct tab, visible hint and spoken active option match destination, one AM-28 after 250 ms | Check stale queries, focus detours and extra speech |
| R3 | Metadata | Arrows, Tab, reverse, Enter link | Entire cell, link and rings visible, new tab opens | Check sticky edges and ancestor clips |
| R3, R4 | OI16 after confirmation and OI16X before | Right from Overview, switch back, repeat, expire | One complete AM-21 per eligible identity, Projection retains focus | No replay, late cue or cross-scope leak |
| R3, R4 | Fallback off, two grids | Two epochs, repeated closes, rerender, recovery, fail and Retry | AM-04 per cached grid, AM-32 once per affected surface/epoch, one request and AM-01 after AM-30, heading then Columns | Check Disconnected ring, idle and expiry silence |
| R5 | Batch Increment unresolved | Poll interval/limit (1000,25), (0,25), (1000,0) | AM-17 once at 10 s and AM-24 once at 17 s, Start over to Amount then Note | Check survivor and late move, silent polls and delayed result |
| R5 | Blank key, mapped Amount 3 and Note OI16, zero fields | Repeat attempts, follow links, dismiss | Complete focus-only AM-18/19, retained values, distinct zero-field feedback | No mapped AM-14, idle or render replay |

</frozen-after-approval>

## Code Map

- `samples/Counter/Counter.Web` Release Test host serves `/counter`, `/counter/counter-projection` and `/__frontcomposer/specimens/type?accessibilityScenarios=true`. Add `generatedGrid=true&columnPrioritizer=true` for grid recovery.
- `tests/e2e/specs/projection-command-announcements.spec.ts` defines the deadline hosts. `tests/e2e/helpers/announcement-observers.ts` identifies focus and live owners. Preserve native keyboard scrolling.

## Tasks & Acceptance

- [x] In this plan record integrated review, candidate identity and focused unit and browser results for each correction.
- [x] In `_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md` record Windows NVDA/Firefox observations and compare each original finding.
- [x] In the same receipt reconcile AE-01–09 and AM-01–32 applicability, severity, impact, repro, gaps, exceptions and authority. Review thoroughly.

**Acceptance criteria**

- R1–R5 When starting a run, QA shall record date, operator, device, scaling, OS, NVDA, voice, add-ons, browser, viewport, DPR and zoom method.
- R1–R5 When testing the matrix, QA shall repeat at 1280×900 at 100% and actual Firefox 400% at 320×225, plus 900 px drawer and validation.
- R1–R5 For each transition QA shall compare expected channel, words and counts with timestamped Speaking logs, silence windows, focus, next Tab, geometry and live writes.
- R1–R5 When repeating 17.23 observations and both removal paths, QA shall record at least three trials per relevant size.
- R1–R5 If evidence is incomplete or a check fails, QA shall flag the gap and withhold acceptance.

## Implementation Notes

The approved detached candidate is stored at `~/.local/state/frontcomposer-17-24/candidate.bundle` relative to the baseline above. Restore with a disposable local clone and `git fetch /absolute/path/to/candidate.bundle HEAD`, then detach at FETCH_HEAD. The bundle verified and pinned commitlint 21.3.0 reported zero problems and warnings. The original seven Story 17.23 files matched `inputs.sha256` after freezing. See `freeze.log` beside the bundle. This is a local-only candidate with no hosted CI or review link. Preserve the existing working tree and record evidence outside the candidate. The December 18 native receipt is on PR 137, comment 7839095363.

## Plan Change Log

18 December 2026 · The approved scope and candidate remained unchanged. Native follow-up included surviving-focus controls for all six size and poll combinations, late moves and two repeat removals to investigate missing deadline instructions.

## Review Triage Log

18 December 2026 · **Acceptance withheld** on the exact pair above. Two High findings remain in the core journeys, with a third High finding for the supplementary no-match filter. The initial palette selection loses its lower edge at 400%, and the complete AM-24 terminal instruction was queued only twice in 16 native operations despite one polite update per operation. Focus returned correctly on all eight active Start over removals and all six Retry removals. The AM-21 reveal improved to six complete speech records in six trials. The [native receipt](../../../review-oi-16-story-17-24.md) also records repeated context, keyboard detours, missing no-match feedback, terminal-state evidence gaps and the unavailable help destination. No product files were changed. Story 17.16 stays pending and OI-16 stays open for Product in 17.25.

### Thorough review of the record

The comparison with the baseline also includes the seven frozen 17.23 files. They are inputs to verification. Findings about those files go to a future correction, preserving the tested source. B, E, G and I refer to the blind, edge-case, verification-gap and intent reviews respectively. Unverified risks are marked maybe-false.

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| B1 Moved intent at modal entry | maybe-false | defer | preparePaletteEntry temporarily sets inert and skips focus if intent moved. A Tab before showModal is needed to establish an empty focus path. |
| B2 Earlier Blazor registration | maybe-false | defer | focusElement clears the shared intent and tracks movement privately. Hold opening and reverse registration order to check for a later stolen focus. |
| B3 Replaced shadow input | maybe-false | defer | The microtask resolves the editor again. Replace it synchronously before opening and inspect relationships at the first event. |
| B4 Initial bounds | medium | defer | Entry counts selected options before typing. Bounds checks begin after the query changes. The native initial option clips. |
| B5 Frame counter | false | reject | The old test compared earlier focus events to the input frame. It too would accept no earlier event followed by late focus. No lost delay guarantee. |
| B6 Transient live writes | medium | defer | The palette observer reads final text and can miss a write cleared in one batch or a newly mounted live owner. |
| B7 Normalized query | medium | defer | Input value plus 500 ms alone does not prove server completion. Check the completed search identity, without assuming a duplicate must clear its message. |
| B8 In-place changes | medium | defer | observeStatus sees new direct revisions only. Same-node edits are outside that count. |
| B9 Field alerts | medium | defer | The AM-18 test observes one status and the summary. Separate transient field-level alerts escape both. |
| B10 Dismissal | medium | defer | Mapped assertions read both logs before dismissal. The later value and focus checks do not exclude replay. |
| B11 Repeat completion | medium | defer | Unchanged stale text can satisfy the wait before a repeat. Check the actual replay and transition before timing silence. |
| B12 Drawer entry | medium | defer | The return recorder starts on visibility alone. A later entry event can contaminate the dismissal interval. |
| B13 Late Retry | low | patch | The receipt distinguishes the browser click-handler move from native Retry and the native late command move. |
| E1 Initial selection | high | defer | The native option bottom exceeded the results pane in all 12 measured 400% entries. |
| E2 Geometry assertion | medium | defer | No initial option rectangle assertion precedes typing in either entry iteration. |
| E3 First Escape | medium | defer | The listener dispatches on any focused input. A second event can overwrite the first prevention result. |
| E4 Form feedback | medium | defer | The summary snapshot excludes nested live owners only at focus. Earlier feedback elsewhere is unobserved by the test. |
| E5 Voice provenance | low | patch | Earlier launches establish OneCore only. David was identified in the follow-up. |
| G1 Selection coverage | medium | defer | General clipping checks exempt scrollport contents. The initial selected outline needs its own assertion. |
| G2 Pending focus move | medium | defer | The delayed initialization test moves after entry. It cannot catch forced search focus following an earlier operator move. |
| G3 Post-dismissal observation | medium | defer | The mapped test stops reading before the field is restored. Check both logs through settlement. |
| I1 Independent operator | false | reject | A new native run meets the stated evidence method. A human listening verdict is neither required here nor claimed. |
| I2 Source attribution | false | reject | The bundle and frozen input checksums distinguish the existing 17.23 code from these evidence changes. |
| I3 Audit limits | low | patch | The receipt identifies local trace files, adds recovery geometry and scopes controlled tests, missing hosted provenance and voice evidence. |

Review comments, counted separately from native defect severity, include 1 high, 14 medium, 3 low, 3 false, 3 maybe-false. See [follow-up work](../../../deferred-work.md) and the [17.25 note](story-decide-oi-16-accessibility-acceptance.md#notes).

## Design Notes

Separate agent-operated NVDA logs from human listening and owner approval. Keep raw records outside the tree. Reject foreground interruptions and recheck zoom after each reset.

## Verification

- Restore the verified local bundle under `run-with-temp`. Build Counter.Web and Shell/SourceTools tests in Release. Run focused classes from 17.19–23 with `DiffEngine_Disabled=true`, including controlled-time identity and timing edges.
- In `tests/e2e` with Node 24 run `npm ci`, `npm run typecheck`, the five predecessor plans’ focused Playwright commands and `npm run test:a11y`. Require passing affected tests, explain skips and record retries.
- Check 320 px reflow, spacing, 24 px targets and exceptions, full rings, light/dark contrast, forced colors, reduced motion, names, roles, keyboard and axe including wcag22aa with zero serious or critical findings. Inspect actual native runs separately.

### Integrated review · 18 December 2026

Codex reviewed the integrated change locally for QA. The [December 18 receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) and [hosted run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50125851840) concern `850f1419421b5519682ff8b71908c22297c27cf8` with Builds `53b8ac80c4758a8df5f472be36ec87771a4a5cef`. Neither establishes review or CI for this candidate.

In a `run-with-temp` local clone, `git bundle verify`, `git fetch "$HOME/.local/state/frontcomposer-17-24/candidate.bundle" HEAD` and `git checkout --detach FETCH_HEAD` recovered **`2d2a135cfc749ae7ca920707bdab8073b2c98dcd`** with parent `c2f53697c9a9ec338dae821e636509498f92f4e4`. Both the gitlink and the detached local Builds checkout resolve to **`3702ce2dfe9a505339def782e7c5871205cea3b4`**. All seven entries passed `sha256sum -c` against the freeze manifest. The keyboard module blob is `40b5d759cea7362179f693b656049485458f33e0`. The freeze log records pinned commitlint 21.3.0 with zero problems and warnings. There is no hosted review or CI for this pair.

I checked the 18 changed product and specimen files since the original receipt, the predecessor review dispositions and their focused regression assertions. No source blocker found for **native testing**. The following limits remain relevant to acceptance.

| Story | Integrated review | Local regression evidence |
|---|---|---|
| 17.19 | Resize and mutation observation follows a replaced option. Only the result pane scrolls. The wrapping hint does not add a second search name. | 40 palette, result-list and trigger tests. Palette 21/21 across Chromium, Firefox and WebKit. Chromium palette routes 4/4. |
| 17.20 | Recovery follows the mounted command or keyed projection heading. Removal checks the surviving owner and active element. A later focus move cancels restoration. Pending rerenders do not issue another request. | 158 lifecycle wrapper and generated projection tests, 34 SourceTools Razor emitter and role-specific approval tests. 140 polling coordinator, outcome resolver and command and fallback driver tests cover timing and disabled polling. |
| 17.21 | Diagnostic wrapping and inset outlines are scoped to unsupported cells. The sticky header retains natural height. Action and connection controls reserve ring space. Long variable content on other virtual pages remains outside the proof. | Chromium table contract 4/4. Recovery and generated rendering tests above cover the shared markup. Browser geometry is decisive for clipping. |
| 17.22 | The exposed polite owner is prepared before the two-frame wait. Delivery rechecks eligibility and owner before claiming. Hidden, replaced and expired work cannot spend a later claim. Persistent interop failure can defer delivery until a later render. | 46 generated fresh-row tests plus 111 surface status, indicator, ledger, connection status and overview tests. AM-21 8/8 in Chromium and Firefox, both orders and sizes. |
| 17.23 | The open hook installs Escape and containment handlers before entry, restores inert state in the same turn and respects moved intent. One focus stop does not establish one audible utterance. | Palette cases above include AM-28 at 249/250 ms, supersession, delayed input replacement and immediate Escape. |

Release builds via `dotnet build <project> -c Release` for Counter.Web, Shell.Tests and SourceTools.Tests passed with zero warnings or errors on SDK 11.0.100. Direct xUnit v3 runs via `DiffEngine_Disabled=true dotnet <Release net11.0 test assembly> -class <fully qualified class> …` passed **529/529** with zero skips. Exact class arguments and results are in `punit`, `recovery`, `emit`, `timing`, `fresh` and `adjacent` logs under `~/.local/state/frontcomposer-17-24/verification-205026/`. From `tests/e2e`, Node 24.22.1 and Playwright 1.64.1, `npm ci` and `npm run typecheck` passed. npm reported one critical dependency audit finding. Dependencies were unchanged.

**Native entry check, 21:00 CET.** The focused Chromium and Firefox selection in `entry.log` passed 74/74, zero skips or retries, before opening NVDA. Per browser, 12 deadline cases covered Start over, survivor and late move in both color modes and sizes, four covered Retry and late move, 12 covered Metadata, its link and Disconnected, two covered mapped dismissal, and seven covered the speech transitions including drawer, settings, validation, AM-21 and AM-04. This selection overlaps the broader predecessor lanes. Together with the review and earlier passes, this clears the focused prerequisite for native execution. The broader sweeps are recorded separately.

The broader Playwright run combined the overlapping 17.20, 17.21 and 17.23 selections on one Release Test host. `npx playwright test specs/{palette-native-accessibility,speech-transitions,policy-gated-command-authorization,sidebar-responsive,projection-command-announcements,responsive-accessibility,shell-key-filter-reconnect}.spec.ts --project=firefox --project=chromium --workers=5` passed **739** with **three built-in Firefox skips**, no failures or retries. Two unmapped rejection cases are Chromium-only. Firefox lacks the bevel paint required by one geometry helper test. All three passed on Chromium. No exception was applied to the changed behavior.

| Case set | Chromium | Firefox |
|---|---:|---:|
| Palette | 7 | 7 |
| Speech transitions | 7 | 7 |
| Authorization | 8 | 6 |
| Sidebar | 19 | 19 |
| Projection and command announcements | 31 | 31 |
| Responsive accessibility | 295 | 294 |
| Keyboard reconnect | 4 | 4 |

The independent commands were `npx playwright test specs/palette-native-accessibility.spec.ts --workers=1`, `npx playwright test specs/route-contract.spec.ts --project=chromium --grep palette --workers=1`, `npx playwright test specs/fc-tbl-contract.spec.ts --project=chromium --workers=3` and `npx playwright test specs/epic-9-fresh-row-acceptance.spec.ts --grep AM-21 --project=firefox --project=chromium --workers=3`. Counts overlap. See the [native comparison and evidence gaps](../../../review-oi-16-story-17-24.md).

`npm run test:a11y -- --workers=5` passed **432/432** with zero skips or retries, including six unchanged visual baselines. The browser reports show 40 WCAG 2.2 axe files in the combined run and 20 in this overlapping lane. Each recorded zero blocking, report-only and unknown violations. The detached candidate remained clean, `git diff --check` passed and all seven frozen checksums still matched after the browser runs.

### Post-review audit

The review changed the evidence only. Replayed `python3 counts.py` and `L="$PWD" TZ=Europe/Paris python3 dates.py native7 native8 native9` from the saved log directory. Both matched the recorded summaries. Independent per-trial checks confirmed 0/8 and 2/8 complete AM-24 records and 0/12 and 12/12 clipped initial choices at 100% and 400% respectively. Checked all six matrix rows against the passing focused tests and separately recorded native failures. No application, test or host inputs changed during review. All AE and AM IDs have dispositions. The verification report is built. The candidate has failed native checks and is ineligible for acceptance.
