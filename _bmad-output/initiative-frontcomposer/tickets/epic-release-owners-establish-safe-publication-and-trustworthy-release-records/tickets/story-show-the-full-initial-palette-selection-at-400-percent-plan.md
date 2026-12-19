---
title: 'Show the full initial palette selection at 400 percent'
type: bugfix
ticket: 27
created: '2026-12-19'
status: in-review
baseline_revision: '8b637bafe8ecb4e93622d5a80f6d22070fcfd481'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2

**Problem:** At actual 400% zoom the results pane hid about 13 CSS pixels of Keyboard Shortcuts and its lower outline in 12/12 entries. Enter can activate a partly hidden command.

**Approach:** Measure the unfiltered choice before typing. Keep the selection visible through opening and reflow, preserve keyboard intent and verify completed searches.

## Boundaries & Constraints

**Always:** Preserve Fluent v5, authorized results, one named dialog, one polite owner, AE-01/02/05 and existing 17.26 changes. Use real browser zoom and an independent screenshot comparison.

**Never:** Assist measurements with test scrolling, pointer or selection changes. Leave 17.28 filtering, 17.29 commands, 17.30 navigation speech, 17.31 recovery, 17.32 integrated review, 17.33 independent replay and 17.25 acceptance separate.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Failure check |
|---|---|---|---|---|
| R2 | First render, settled and held | Enter, repeat, Ctrl+K after navigation at 1280×900, 900×900, 320×225 | One active descendant matches the visible selection | Check label, outline, hint, search ring, ancestor clips and sticky overlap |
| R1 | Reflow | Resize, wrap hint, replace results, change spacing and forced colors | Only results scroll | Reject page overflow or obscured edges |
| R1 | Delayed opening | Both registration orders, Tab away, replace shadow editor | Respect newer intent within modal rules | Reject body focus, theft or extra stops |
| R2 | Activation | counter, Down, Up, configure, counter, Down, Enter | Configure Counter heading receives focus | Tab reaches Skip to content |
| R1 | Escape | First input focus, dismiss, extra Escape, Tab | One handled return to valid origin | Latch first prevention and distinguish NVDA Browse mode |
| R2 | No results | zzx, trailing space, superseded zzz → counter, reopen | After eligible search completion, silence at 249 ms and one “No commands or pages match.” at 250 ms | No counts, stale writes or equivalent repeats |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` synchronizes shadow ARIA, observes resizing and scrolls the results. Coordinate early entry with `fc-focus.js` modal reservation and containment.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs` owns registration, disposal and trailing publication. Search debounce is a separate 150 ms.

## Tasks & Acceptance

- [x] `tests/e2e/specs/palette-native-accessibility.spec.ts` — extend geometry checks before typing. Record failing evidence first. Cover the matrix with keyboard, focus and paint observations.
- [x] `fc-keyboard.js` — correct reveal from measured geometry. Guard opening, retry, editor replacement and cleanup. Adjust `Components/Layout/FcPaletteResultList.razor.css` only if layout prevents visibility.
- [x] `Components/Layout/FcCommandPalette.razor` and code-behind — expose accepted search completion without query text if needed. Replace fixed waits using `tests/e2e/helpers/announcement-observers.ts` through dismissal. Document reuse for 17.28.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs` — extend existing clock and disposal checks.

**Acceptance criteria**

- R2 When the palette opens or reopens, it shall expose the entire selected option and outline before input.
- R1 When layout changes, the palette shall keep the active target within every clip and the viewport.
- R2 When the editor receives first focus, it shall expose a named combobox with valid list and active-option relationships.
- R1 If the operator moves before opening, pending callbacks shall respect the newer intent within the modal.
- R2 When Enter activates a selection, the Shell shall open the visible option’s destination.
- R2 When a normalized zero-result search settles, the palette shall announce AM-28 once after coalescing.
- R1 When Escape dismisses the palette, the Shell shall restore the valid origin once.

## Implementation Notes

The user approved working over 16 modified files on main. Preserve these edits. Use run-with-temp for disposable jobs, with copies and builds beneath $TMPDIR. Keep logs outside it. Native verification precedent is in ~/.local/state/frontcomposer-17-24/verification-205026/native10-driver.py.

## Plan Change Log

## Review Triage Log

### Quick review, 19 December 2026

One high, five medium and one low finding. Five patches, one pre-existing issue deferred and one evidence update.

| Finding | Verdict and route | Evidence |
| --- | --- | --- |
| Q1 Delayed entry after Tab | High, patch | The fallback can focus a selected option. Moving selection then scrolls another row into view while focus remains on the former Enter target. Keep fallback focus stable across arrows. |
| Q2 Replaced focused editor | Medium, patch | The entry flag suppresses recovery when replacing the shadow input after focus. Synchronizing its ARIA attributes alone leaves focus outside the editor. Restore only lost editor focus. |
| Q3 Concurrent focus imports | Medium, defer | Baseline first render and disposal already await separate imports when the focus module has yet to resolve. Late registration by global name can affect another dialog. Record the interleaving for a separate cleanup test. |
| Q4 Superseded empty search | Medium, patch | A batched positive edit may bypass the pending zero-result publication. Exercise a populated result at the old deadline with the fake clock and the dialog open. |
| Q5 First painted frame | Medium, patch | Early samples only check vertical pane bounds. Use the complete geometry check and transformed clip coordinates before any retry. |
| Q6 First Tab from heading | Medium, patch | Ctrl+K and Escape can reset focus before Tab. Verify immediate Tab from the destination independently. |
| Q7 Verification record | Low, evidence update | The first review copy predated the Windows replay and final Release counts. The completed 100% and 400% runs cover the pre-review code. Keep their attribution and record subsequent checks separately. |

## Design Notes

Reuse the existing pane reveal and observer helpers. Keep keyboard focus on the editor during selection. Measure completion independently of input value.

For 17.28, reuse `observeAnnouncements` from before opening through dismissal. Check the stable owner before removal, then flush and inspect revisions after Escape. The palette root exposes only `data-fc-search-completed`, the local edit revision when the store accepts Ready results. Wait for a greater revision and the expected result state before measuring silence. Fluent can batch several keystrokes into one edit. Use the fake clock for exact timer boundaries.

## Verification

- Use `run-with-temp` for disposable jobs. Check Aspire before edits. Run focused Shell palette tests with DiffEngine disabled and the repository Release lane.
- Build Counter.Web. In `tests/e2e` with Node 24 run `npm run typecheck`, `npx playwright test specs/palette-native-accessibility.spec.ts --workers=1` and related route, responsive, observer and reconnect checks.
- Replay on Windows Firefox with NVDA at 100% and actual 400%. Compare screenshots against measured lower edges independently. Record commands, counts, revisions and limitations here. Keep raw evidence outside Git.

### Implementation evidence · 2026-12-19

Base `8b637bafe8ecb4e93622d5a80f6d22070fcfd481` plus the 16 existing edits and this uncommitted change. Commands ran in `run-with-temp` copies with .NET 11.0.100 and Node 24.22.1. Logs, native driver and screenshots are outside Git under `~/.local/state/frontcomposer-17-27/checks-1797666856171/`.

- `aspire start --isolated --non-interactive`, `aspire describe --non-interactive`, `aspire stop --non-interactive` showed a healthy counter-web and stopped the AppHost before edits.
- Before the fix, `npx playwright test specs/palette-native-accessibility.spec.ts -g 'keeps the active' --workers=1` failed 3/3 before typing. Chromium, Firefox and WebKit measured bottom edges of 194, 194.42 and 184 against 181. Fluent animated a 60 CSS px pane at a painted height of 51. The reveal now converts painted distances to scroll units before focus. At 640×480 the sticky title also covered the hint, so the palette reserves space at Fluent's 480 px height breakpoint.
- `dotnet build samples/Counter/Counter.Web -c Release` succeeded with zero warnings and errors. The test host ran on loopback with the Playwright Test settings and `PLAYWRIGHT_SKIP_WEBSERVER=1`. `npm ci` reported one critical audit finding in the existing lockfile. No packages changed. `npm run typecheck` passed.
- `DiffEngine_Disabled=true dotnet test tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --filter-class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcCommandPaletteTests --filter-not-trait Category=GovernanceBuild --filter-not-trait Category=Performance --filter-not-trait Category=e2e-palette --filter-not-trait Category=NightlyProperty --filter-not-trait Category=Quarantined --no-artifact-post-processing` passed 24/24, including 249/250 ms after accepted completion, stale results, normalized repeats and disposal.
- `npx playwright test specs/palette-native-accessibility.spec.ts --workers=1` passed 36/36 across Chromium, Firefox and WebKit. Multi-key supersession under load could exceed the debounce and produce a legitimate second zero. The test now inserts each superseding word in a single keyboard edit and verifies the accepted positive result before dismissal.
- `npx playwright test specs/{route-contract,route-skip-links,responsive-accessibility,overlay-initialization,announcement-observers,shell-key-filter-reconnect}.spec.ts --project=chromium --grep "palette|delayed overlay disposal|owned overlay return|re-registering|reconnect|client navigation announces|announcement-observers" --workers=2` passed 47/47. The independent lower-edge scan of first and repeat screenshots found both outline rows in all six 320×225 samples across the three engines.
- `xvfb-run -a -s '-screen 0 1600x1200x24' node "$logs/zoom.cjs"` used headed Linux Firefox 157 and 16 Ctrl+= presses from 1280×900 to 320×225, DPR 1 to 4, CSS zoom and visual viewport scale 1. `python3 edges.py paint zoom` and an independent review confirmed continuous two-pixel lower outlines. First, held and post-navigation Ctrl+K ended at 179, repeat and ConfigureCounterCommand at 180, within the pane ending at 181. Enter focused Configure Counter. Escape after Ctrl+K restored the heading and Tab reached Skip to content.
- On Windows 11, `python.exe -u native.py <logs> <scratch> 320:native,1 1280:native,1 900:native,1` ran Firefox 155.0.1 with NVDA 2026.2. From 1280×900 at 100%, Ctrl+plus reached 320×225 at 400% with DPR 2.5 → 10 and CSS zoom and visual viewport scale 1. `python3 edges.py nativefinal/native.log` and an independent reviewer confirmed all 18 screenshots. All six 400% samples showed five physical stroke pixels ending at y=180 CSS px inside the pane ending at 181. The first, held, repeated and post-navigation selections were Keyboard Shortcuts, with one search focus on each opening. Enter on ConfigureCounterCommand focused Configure Counter. The superseded search stayed silent. NVDA spoke AM-28 once after zzx, with no repeat on space.
- At both 100% and 400%, first Escape entered NVDA Browse mode without a DOM key event. The next Escape restored the trigger or post-navigation heading once. Extra Escape caused no focus change and Tab from the heading reached Skip to content. NVDA repeated dialog/list/group context and spoke Skip to content on trigger return. Speech follow-up remains separate. The additional 900×900 replay completed all six screenshots, activation and AM-28. The foreground guard interrupted the final dismissal after Browse mode and stopped a retry before any keys. Playwright covered that dismissal in all three engines.

The reviewer also ran the broader palette component and state tests on the pre-review source. All 164 passed. Log at `~/.local/state/frontcomposer-17-27-review-NeuagUDr/focused.log`.

```bash
export DiffEngine_Disabled=true DOTNET_PROCESSOR_COUNT=8
t=tests/Hexalith.FrontComposer.Shell.Tests
dotnet build "$t" -c Release
args=()
for f in "$t"/{Components/Layout/Fc*Palette*Tests,State/CommandPalette/*Tests}.cs; do
    args+=(-class "$(sed -n 's/^namespace \([^;]*\);.*/\1/p' "$f").$(basename "$f" .cs)")
done
dotnet "$t/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll" "${args[@]}"
```

### Release lane before review

`DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing` ran in a disposable copy before the final sticky-title spacing and review changes. Exit 2 after 19m 25s, with 9,381 passed, 3 failed and 0 skipped across 8 modules. See `checks-1797666856171/lane`.

- `CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting` and `CounterStoryVerificationTests.StatusProjectionView_NullAndBooleanValues_RenderSnapshot` received an additional `h2.fc-projection-recovery` from the existing projection emitter. The projection snapshots were left unchanged.
- `ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` expected 7.2.0 and received 7.1.0. No dependency or Builds changes were made.

### Quick review verification · 2026-12-19

- The Windows and headed Firefox measurements above predate the review changes. The review changed delayed entry and editor replacement, plus regression tests. The pane reveal and layout did not change.
- The scoped `FcCommandPaletteTests` command above passed 24/24. At 249 ms after the accepted empty `zzz` result, the clock test supplies a populated `counter` result. At 251 ms the palette remains open with Counter visible and the status empty. Advancing by another 251 ms instead of 2 ms let the real debounce replace the injected result, which the positive label assertion caught.
- `npm run typecheck` passed. `npx playwright test specs/palette-native-accessibility.spec.ts -g 'delayed palette opening|replaced editor|keeps the active' --workers=3` passed 18/18. The same geometry checks run at focus, first frame and after reflow, allowing Fluent’s initial opacity transition. Delayed Tab keeps focus on the palette through ArrowDown. Replacement gets synchronized focus only if the editor lost it. After activation Tab reaches Skip to content directly. The Back and Forward sequence waits for each route heading to receive focus before the next action.

### Post-review verification · 2026-12-19

These checks used uncommitted changes on `8b637bafe8ecb4e93622d5a80f6d22070fcfd481` with Builds `b3f1e2a9c67a0c974a022697707aab8cfb7a3247`. Local evidence is under `~/.local/state/frontcomposer-17-27-review-NeuagUDr/post/`. No hosted CI run. The seven source and test files are listed in `palette.sha256`, whose SHA-256 is `27704398eab20c01a3971d6a176137056665de368deac4e094475ae040f8aa49`. All 16 prior edits were preserved.

- The Counter.Web Release build passed. The first Shell test build exited 1 without a compiler diagnostic. `dotnet build tests/Hexalith.FrontComposer.Shell.Tests -c Release -m:1 -nr:false` passed with zero warnings and errors. The class selection above passed 164/164, including the 24 focused tests.
- `npm ci` still reported one critical advisory. The lockfile is unchanged. TypeScript and the full palette spec above passed, 36/36 across Chromium, Firefox and WebKit. `npx playwright test specs/{announcement-observers,shell-key-filter-reconnect,route-contract,route-skip-links,overlay-initialization,responsive-accessibility}.spec.ts --workers=3 --project=chromium --grep "palette|[Oo]bserver|[Rr]econnect|[Mm]odal|delayed overlay|owned overlay return|re-registering|client navigation announces"` passed 60/60.
- The first Xvfb run found no Firefox window. Repeating the headed zoom command above with `env -u WAYLAND_DISPLAY MOZ_ENABLE_WAYLAND=0 GDK_BACKEND=x11` reached 320×225 at 400% from 1280×900. DPR rose from 1 to 4 with CSS zoom and visual viewport scale at 1. The selected row matched the active descendant throughout. A separate pixel scan and `python3 ~/.local/state/frontcomposer-17-27/checks-1797666856171/edges.py zoom.log` confirmed a continuous two-pixel lower stroke on all five distinct screenshots. It ended at 179 CSS px on first entry and hold, and 180 on repeat, command selection and post-navigation Ctrl+K. The pane ended at 181. Enter focused Configure Counter, Escape returned to the heading and Tab reached Skip to content.
- The Windows Firefox/NVDA command above stopped on `ValueError: ('foreground interrupted', 27388, 95880, 265072)` during zoom setup. The foreground guard prevented further keystrokes. The desktop remained in use. No post-review Windows focus or speech result is claimed. The 100% and 400% Windows observations above apply to the pre-review code.
- The full Release command in [Release lane before review](#release-lane-before-review) exited 2 after 14m 09s across eight modules. Of 9,384 tests, 9,381 passed, three failed and zero skipped. Both snapshot diffs consist solely of the existing recovery headings. The AppHost check still resolves 7.1.0 against 7.2.0. [Story 17.26](story-deliver-the-complete-deadline-instruction-once-plan.md#L177) records these failures on the same baseline. The Release copy matched all changed product and .NET test files. The final Playwright wait for the Counter heading was added after the Release copy and before the browser run.
- BMAD Build remains in review pending resolution of those three Release failures and a final Windows replay. No snapshot or dependency changes. The SHA-256 of the post-review evidence manifest `SHA256SUMS` is `c01e933ffcb382414889de2c5585554a1e7682ead521fd28ca9ea4dd7654f82c`.


## Code Review

### 2026-12-19

**Code review complete.** 1 `decision-needed`, 26 `patch`, 4 `defer`, 6 rejected.

- [x] [Review][Decision] Missing post-review Windows 100%/400% Firefox/NVDA verification and 3 unresolved Release-lane failures — **Resolved (Option 1 selected, 2026-12-19):** Apply Story 17.27 code/test patches now, verify with focused Shell bUnit + Playwright + headed Linux 400% zoom, keep Story 17.27 `in-review` until a clean post-review Windows Firefox/NVDA 100%/400% replay completes, and keep the 3 pre-existing baseline Release-lane failures (`CounterStoryVerificationTests` x2 + `ProductBuildContractTests` x1) tracked outside Story 17.27's scope.
- [ ] [Review][Patch] `focusElement` clears `window.__fcOverlayOpenIntent` before `dialog.open`, breaking pre-`showModal` Tab-away preservation [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:208]
- [ ] [Review][Patch] `focusElement` drops `toggle` fallback and silently skips focus when `__fcPaletteAccessibility` is absent or `beforetoggle` preceded mount [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:207]
- [ ] [Review][Patch] `enterPalette` latches `state.entered` before `<fluent-text-input>` upgrades its shadow `<input>`, stranding focus on `.fc-palette-root` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:108]
- [ ] [Review][Patch] `revealPaletteOption` scrolls a tall active option's top out of view and oscillates when option height + outset exceeds `results.clientHeight` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:607]
- [ ] [Review][Patch] `registerPaletteAccessibility` leaks global `focusin` listener and `document.body` `MutationObserver` on detached elements [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:615]
- [ ] [Review][Patch] `registerPaletteAccessibility` misses focus-loss repair when shadow `<input>` already held focus at registration time [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:622]
- [ ] [Review][Patch] `FcCommandPalette.OnAfterRenderAsync` invokes `containDialogFocus("fc-palette-root")` without a post-await `_disposed` check, and `containDialogFocus` operates on detached dialogs [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:111]
- [ ] [Review][Patch] `FcCommandPalette.FocusSearchAsync` falls through to `element.FocusAsync()` after disposal [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:341]
- [ ] [Review][Patch] `FcCommandPalette.razor.cs` retains `.ConfigureAwait(false)` on Blazor component methods [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:204]
- [ ] [Review][Patch] Dual `CancellationTokenSource` disposal ownership and non-nulled `_zeroStatusDelay` in `FcCommandPalette` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:165]
- [ ] [Review][Patch] Fire-and-forget `AnnounceZeroAfterDelayAsync` does not catch `ObjectDisposedException` on teardown [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:495]
- [ ] [Review][Patch] `data-fc-search-completed` tracks only component-local `_queryRevision` and misses store-dispatched query changes [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor:31]
- [ ] [Review][Patch] Disposal during `fc-keyboard.js` import or `registerPaletteKeyFilter` is untested [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:86]
- [ ] [Review][Patch] Zero-result disposal assertion does not observe whether the pending 250 ms timer was suppressed [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:322]
- [ ] [Review][Patch] Pre-reservation `window.__fcOverlayOpenIntent.moved` path in `enterPalette` is untested [tests/e2e/specs/palette-native-accessibility.spec.ts:181]
- [ ] [Review][Patch] `overlay-initialization.spec.ts` 150 ms palette entry-correction harness is now moot [tests/e2e/specs/overlay-initialization.spec.ts:51]
- [ ] [Review][Patch] `palette-native-accessibility.spec.ts` coerces absent `data-fc-search-completed` (`null`) to `0` [tests/e2e/specs/palette-native-accessibility.spec.ts:397]
- [ ] [Review][Patch] Zero-result supersession open window and populated-selection reset (`zzx → counter → zzx`) are untested [tests/e2e/specs/palette-native-accessibility.spec.ts:413]
- [ ] [Review][Patch] `Escape at first search focus` test omits live-region observation for "No extra return or status" [tests/e2e/specs/palette-native-accessibility.spec.ts:302]
- [ ] [Review][Patch] New `@media (min-height: 480px)` padding and filtered reflow states are untested under text spacing and forced colors [tests/e2e/specs/palette-native-accessibility.spec.ts:590]
- [ ] [Review][Patch] `delayed palette opening` listens for `focusin` on `host` instead of `document` [tests/e2e/specs/palette-native-accessibility.spec.ts:218]
- [ ] [Review][Patch] `.fc-palette-root[tabindex="-1"]` fallback focus target has no authored `:focus` ring [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.css:6]
- [ ] [Review][Patch] `preparePaletteEntry` does not reset `state.entered`/`intent`/`reservation` when a connected palette element reopens [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:90]
- [ ] [Review][Patch] `revealPaletteOption` computes non-zero `outset` for `outlineStyle === 'none'` and omits `Number.isFinite` / `NaN` guards [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:598]
- [ ] [Review][Patch] `state.focusedEditor` stays stale after blurring search `<input>` to `document.body` without `focusin` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:622]
- [ ] [Review][Patch] Story 17.27 plan leaves `## Plan Change Log` empty and still references `FcPaletteResultList.razor.css` [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-show-the-full-initial-palette-selection-at-400-percent-plan.md:55]
- [x] [Review][Defer] `announcement-observers.ts` uses `prior.splice(-1, 0, ...)` when `record.nextSibling` is absent from `prior` [tests/e2e/helpers/announcement-observers.ts:99] — deferred: pre-existing Story 17.26 helper file bundled on `main`; preserve existing 17.26 edits per plan
- [x] [Review][Defer] `announcement-observers.ts` drops an unmuted live descendant inserted inside an `aria-live="off"` wrapper inside a live region [tests/e2e/helpers/announcement-observers.ts:38] — deferred: pre-existing Story 17.26 helper file bundled on `main`; preserve existing 17.26 edits per plan
- [x] [Review][Defer] `projection-command-announcements.spec.ts` does not trim/fallback empty `FC_E2E_BUILD_CONFIGURATION` [tests/e2e/specs/projection-command-announcements.spec.ts:685] — deferred: pre-existing Story 17.26 spec bundled on `main`; preserve existing 17.26 edits per plan
- [x] [Review][Defer] Uncommitted working tree on `main` bundles 14 Story 17.26 files with Story 17.27 [working tree (main)] — deferred: already dispositioned by owner in `deferred-work.md` (F35); branch from `origin/main` and separate stories before committing/pushing

#### Rejected

- **R15 (`low`, `tests/e2e/helpers/announcement-observers.ts:32`)**: `single`-mode `node.matches(selector)` uses final DOM, but all callers pass immutable `[data-testid="..."]` selectors (`aria-live="off"` is already evaluated historically) and implementing arbitrary historical CSS selector matching adds substantial complexity.
- **R17 (`false`, `tests/e2e/helpers/announcement-observers.ts:129-156`)**: `observeStatus().messages()` and `observeLiveWrites()` are intentionally multi-sample readers; Playwright `evaluate()` runs in a new task after `MutationObserver` microtasks drain, and Playwright tears down the page at test end.
- **R20 (`false`, `tests/e2e/specs/palette-native-accessibility.spec.ts:648`)**: `FrontComposerShortcutRegistrar` and `fc-keyboard.js:552` both support `ctrl+k` cross-platform, and Story 17.27's verification table explicitly specifies `Ctrl+K`.
- **R22 (`false`, `tests/e2e/specs/shell-key-filter-reconnect.spec.ts:274-301`)**: All three fallback branches in `fc-focus.js:780-783` are exercised (`nested`/`unfocusable` verify `#current-heading`; `missing`/`hidden` intentionally remove/hide `#current-heading` to verify `#route-heading`).
- **R23 (`low`, `tests/e2e/specs/projection-command-announcements.spec.ts:682-719`)**: Playwright executes `afterAll` even when `beforeAll` throws (cleaning up `host`), so missing `timeoutMs` only matters on a hard `SIGKILL` of the worker, and the file is a preserved Story 17.26 spec.
- **R47 (`false`, `tests/e2e/specs/palette-native-accessibility.spec.ts:559-581`)**: `preparePaletteEntry`/`enterPalette` fire `focusin` in the `showModal()` microtask before the first paint frame and sample `requestAnimationFrame` on the first painted frame; no earlier visible active render exists.
