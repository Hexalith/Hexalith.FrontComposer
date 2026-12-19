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

- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` synchronizes shadow ARIA, observes resizing and scrolls the results. Coordinate early entry with `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` modal reservation and containment.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor`, `FcCommandPalette.razor.cs`, and `FcCommandPalette.razor.css` own registration, disposal, trailing publication, sticky-header clearance at 480 px height, and fallback root focus ring. Search debounce is a separate 150 ms.
- `src/Hexalith.FrontComposer.Shell/State/CommandPalette/FrontComposerCommandPaletteState.cs` and `CommandPaletteReducers.cs` own the monotonic `QueryRevision` exposed as `data-fc-search-completed` when `LoadState` is `Ready`.

## Tasks & Acceptance

- [x] `tests/e2e/specs/palette-native-accessibility.spec.ts` and `tests/e2e/specs/overlay-initialization.spec.ts` — extend geometry checks before typing. Record failing evidence first. Cover the matrix with keyboard, focus and paint observations.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js`, `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js`, and `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.css` — correct reveal from measured geometry, guard opening, retry, editor replacement, reopen, blur, tall rows, and cleanup, reserve sticky-header clearance at Fluent's 480 px height breakpoint, and author the `.fc-palette-root[tabindex="-1"]:focus` ring.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor`, `FcCommandPalette.razor.cs`, `State/CommandPalette/FrontComposerCommandPaletteState.cs`, and `State/CommandPalette/CommandPaletteReducers.cs` — expose store-owned accepted search completion (`QueryRevision`) without query text, harden disposal/timer ownership, and replace fixed waits using `tests/e2e/helpers/announcement-observers.ts` through dismissal. Document reuse for 17.28.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs` — extend existing clock, store-dispatched completion, and disposal checks.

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

- **2026-12-19 (Implementation):** Kept `FcPaletteResultList.razor.css` unchanged and placed the `@media (min-height: 480px)` sticky-header clearance in `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.css` because Fluent pins the dialog title over `.fc-palette-root` at 480 px height.
- **2026-12-19 (Code Review Patch Pass, Option 1):** Updated `Code Map`, `Tasks & Acceptance`, and `Design Notes` to replace the stale `FcPaletteResultList.razor.css` reference with `FcCommandPalette.razor.css` and move `data-fc-search-completed` from component-local `_queryRevision` to store-owned `FrontComposerCommandPaletteState.QueryRevision` (incremented in `CommandPaletteReducers.ReducePaletteQueryChanged`). Applied all 26 `[Review][Patch]` fixes across `fc-keyboard.js`, `fc-focus.js`, `FcCommandPalette.razor(.cs/.css)`, `FrontComposerCommandPaletteState.cs`, `CommandPaletteReducers.cs`, `FcCommandPaletteTests.cs`, `palette-native-accessibility.spec.ts`, and `overlay-initialization.spec.ts`. Kept `status: in-review` pending a clean post-review Windows Firefox/NVDA 100%/400% replay; the 3 pre-existing baseline Release-lane failures remain tracked outside Story 17.27.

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

For 17.28, reuse `observeAnnouncements` from before opening through dismissal. Check the stable owner before removal, then flush and inspect revisions after Escape. The palette root exposes only `data-fc-search-completed`, the store-owned `QueryRevision` when the store accepts Ready results (covering both typed edits and store-dispatched `PaletteQueryChangedAction`). Wait for a greater revision and the expected result state before measuring silence. Fluent can batch several keystrokes into one edit. Use the fake clock for exact timer boundaries.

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

### Code review patch verification · 2026-12-19

Applied all 26 `[Review][Patch]` items on top of `18235d955ca424564eced6cbf7b0b05f3a73c617` per the resolved Option 1 decision. Local logs and headed zoom screenshots are outside Git under `~/.local/state/frontcomposer-17-27/review-patches-2026-12-19/`. No hosted CI run.

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests -c Release -m:1 -nr:false` succeeded with zero warnings and zero errors (also building `Hexalith.FrontComposer.Shell` and `Counter.Web` Release).
- Focused Shell palette bUnit suite (`Fc*Palette*Tests` + `State/CommandPalette/*Tests`) passed **168/168** (`FcCommandPaletteTests` alone: **28/28**), covering disposal during `fc-keyboard.js` import, `registerPaletteKeyFilter`, `fc-focus.js` import, and `focusElement` failure, active timer cancellation on disposal (`TrackingTimeProvider`), and store-dispatched `QueryRevision` tracking.
- Shell accessibility/string governance checks (`Story13AccessibilityPrimitivesTests` + `Story14ShellStringOwnershipTests`) passed **14/14**. `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` matched the sealed CA1707 inventory (`3836` / `29213a097d7b0d304d39177ff2577b4cb87a7d57ccbcc4141a49c58736f75ea7`, `93` / `d06bdc08475e5475dcf9b5441e2143fdf8fe42f503ec71f937b23335467b8bb4`) with zero drift.
- In `tests/e2e` with Node `24.22.1`, `npm run typecheck` passed with exit 0. Against the Release `Counter.Web` loopback host (`PLAYWRIGHT_SKIP_WEBSERVER=1`):
  - `npx playwright test specs/palette-native-accessibility.spec.ts --workers=1` passed **45/45** across Chromium, Firefox, and WebKit (including pre-reservation & reservation Tab-away with document-level `focusin`, deferred editor upgrade, `toggle` fallback, connected reopen, blur without `focusin`, pre-focused replacement repair, tall option stability with `outline-style: none`, detached-root guard, real Blazor `.fc-palette-root[tabindex="-1"]:focus` ring, Escape live-region silence, non-null `data-fc-search-completed`, open-window supersession silence + `zzx → counter → zzx` reset, and `@media (min-height: 480px)` filtered reflow under text spacing and forced colors).
  - `npx playwright test specs/overlay-initialization.spec.ts --workers=3` passed **6/6** across Chromium, Firefox, and WebKit (exercising real delayed `show()` + late `focusElement` / `toggle` callbacks).
  - `npx playwright test specs/{announcement-observers,shell-key-filter-reconnect,route-contract,route-skip-links,overlay-initialization,responsive-accessibility}.spec.ts --workers=3 --project=chromium --grep "palette|[Oo]bserver|[Rr]econnect|[Mm]odal|delayed overlay|owned overlay return|re-registering|client navigation announces"` passed **60/60**.
- Headed Linux Firefox `157.0` under `env -u WAYLAND_DISPLAY MOZ_ENABLE_WAYLAND=0 GDK_BACKEND=x11 xvfb-run -a -s '-screen 0 1600x1200x24'` zoomed 16 `Ctrl+=` steps from `1280×900` (DPR `1`) to `320×225` (DPR `4`, visual viewport scale `1`, CSS zoom `1`). `python3 ~/.local/state/frontcomposer-17-27/checks-1797666856171/edges.py "$LOGS/zoom.log"` confirmed continuous 2-pixel lower outlines ending at `180.0` CSS px inside the pane ending at `181` across all five distinct screenshots (`zoom-first.png`, `zoom-held.png`, `zoom-repeat.png`, `zoom-command.png`, `zoom-shortcut.png`), with `active: true` throughout, Enter focusing `Configure Counter`, `Ctrl+K` reopening on `Keyboard Shortcuts`, Escape restoring `Configure Counter`, and Tab reaching `Skip to content`.
- **Remaining gate:** Story 17.27 remains `in-review` pending a clean post-review Windows Firefox/NVDA 100%/400% replay. Per the resolved Option 1 decision, the 3 pre-existing baseline Release-lane failures (`CounterStoryVerificationTests` x2 + `ProductBuildContractTests` x1) remain tracked outside Story 17.27's scope.


## Code Review

### 2026-12-19

**Code review complete.** 1 `decision-needed`, 26 `patch`, 4 `defer`, 6 rejected.

- [x] [Review][Decision] Missing post-review Windows 100%/400% Firefox/NVDA verification and 3 unresolved Release-lane failures — **Resolved (Option 1 selected, 2026-12-19):** Apply Story 17.27 code/test patches now, verify with focused Shell bUnit + Playwright + headed Linux 400% zoom, keep Story 17.27 `in-review` until a clean post-review Windows Firefox/NVDA 100%/400% replay completes, and keep the 3 pre-existing baseline Release-lane failures (`CounterStoryVerificationTests` x2 + `ProductBuildContractTests` x1) tracked outside Story 17.27's scope.
- [x] [Review][Patch] `focusElement` clears `window.__fcOverlayOpenIntent` before `dialog.open`, breaking pre-`showModal` Tab-away preservation [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:208]
- [x] [Review][Patch] `focusElement` drops `toggle` fallback and silently skips focus when `__fcPaletteAccessibility` is absent or `beforetoggle` preceded mount [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:207]
- [x] [Review][Patch] `enterPalette` latches `state.entered` before `<fluent-text-input>` upgrades its shadow `<input>`, stranding focus on `.fc-palette-root` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:108]
- [x] [Review][Patch] `revealPaletteOption` scrolls a tall active option's top out of view and oscillates when option height + outset exceeds `results.clientHeight` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:607]
- [x] [Review][Patch] `registerPaletteAccessibility` leaks global `focusin` listener and `document.body` `MutationObserver` on detached elements [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:615]
- [x] [Review][Patch] `registerPaletteAccessibility` misses focus-loss repair when shadow `<input>` already held focus at registration time [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:622]
- [x] [Review][Patch] `FcCommandPalette.OnAfterRenderAsync` invokes `containDialogFocus("fc-palette-root")` without a post-await `_disposed` check, and `containDialogFocus` operates on detached dialogs [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:111]
- [x] [Review][Patch] `FcCommandPalette.FocusSearchAsync` falls through to `element.FocusAsync()` after disposal [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:341]
- [x] [Review][Patch] `FcCommandPalette.razor.cs` retains `.ConfigureAwait(false)` on Blazor component methods [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:204]
- [x] [Review][Patch] Dual `CancellationTokenSource` disposal ownership and non-nulled `_zeroStatusDelay` in `FcCommandPalette` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:165]
- [x] [Review][Patch] Fire-and-forget `AnnounceZeroAfterDelayAsync` does not catch `ObjectDisposedException` on teardown [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:495]
- [x] [Review][Patch] `data-fc-search-completed` tracks only component-local `_queryRevision` and misses store-dispatched query changes [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor:31]
- [x] [Review][Patch] Disposal during `fc-keyboard.js` import or `registerPaletteKeyFilter` is untested [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:86]
- [x] [Review][Patch] Zero-result disposal assertion does not observe whether the pending 250 ms timer was suppressed [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:322]
- [x] [Review][Patch] Pre-reservation `window.__fcOverlayOpenIntent.moved` path in `enterPalette` is untested [tests/e2e/specs/palette-native-accessibility.spec.ts:181]
- [x] [Review][Patch] `overlay-initialization.spec.ts` 150 ms palette entry-correction harness is now moot [tests/e2e/specs/overlay-initialization.spec.ts:51]
- [x] [Review][Patch] `palette-native-accessibility.spec.ts` coerces absent `data-fc-search-completed` (`null`) to `0` [tests/e2e/specs/palette-native-accessibility.spec.ts:397]
- [x] [Review][Patch] Zero-result supersession open window and populated-selection reset (`zzx → counter → zzx`) are untested [tests/e2e/specs/palette-native-accessibility.spec.ts:413]
- [x] [Review][Patch] `Escape at first search focus` test omits live-region observation for "No extra return or status" [tests/e2e/specs/palette-native-accessibility.spec.ts:302]
- [x] [Review][Patch] New `@media (min-height: 480px)` padding and filtered reflow states are untested under text spacing and forced colors [tests/e2e/specs/palette-native-accessibility.spec.ts:590]
- [x] [Review][Patch] `delayed palette opening` listens for `focusin` on `host` instead of `document` [tests/e2e/specs/palette-native-accessibility.spec.ts:218]
- [x] [Review][Patch] `.fc-palette-root[tabindex="-1"]` fallback focus target has no authored `:focus` ring [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.css:6]
- [x] [Review][Patch] `preparePaletteEntry` does not reset `state.entered`/`intent`/`reservation` when a connected palette element reopens [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:90]
- [x] [Review][Patch] `revealPaletteOption` computes non-zero `outset` for `outlineStyle === 'none'` and omits `Number.isFinite` / `NaN` guards [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:598]
- [x] [Review][Patch] `state.focusedEditor` stays stale after blurring search `<input>` to `document.body` without `focusin` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:622]
- [x] [Review][Patch] Story 17.27 plan leaves `## Plan Change Log` empty and still references `FcPaletteResultList.razor.css` [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-show-the-full-initial-palette-selection-at-400-percent-plan.md:55]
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

### 2026-12-19 (Pass 2 — Group A)

**Code review complete.** 1 `decision-needed`, 19 `patch`, 0 `defer`, 5 rejected.

- [x] [Review][Decision] Post-review Windows Firefox/NVDA 100%/400% replay has not completed on the final patched candidate — **Resolved (Option 1 selected, 2026-12-19):** Handle the 19 `patch` fixes now, verify with focused Shell bUnit + Playwright + headed Linux 400% zoom, and keep Story 17.27 `in-review` until a clean post-patch Windows Firefox/NVDA 100%/400% replay completes.
- [ ] [Review][Patch] `FcCommandPalette.OnAfterRenderAsync` passes global `"fc-palette-root"` selector to `containDialogFocus`, bypassing connected-element isolation and clobbering `dialogReturns` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:118]
- [ ] [Review][Patch] `containDialogFocus` passes `null`/non-string targets to `cssEscape` without a target type guard [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:265]
- [ ] [Review][Patch] `preparePaletteEntry` does not reset `state.focusedEditor` on connected reopen [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:98]
- [ ] [Review][Patch] Deferred `<fluent-text-input>` upgrade with initial `shadowRoot === null` can permanently strand focus on `.fc-palette-root` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:714]
- [ ] [Review][Patch] `focusElement` and `toggleFallback` reuse stale `state.intent`/`state.reservation`/`state.entered` and leak `state.toggleFallback` across entry paths [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:232]
- [ ] [Review][Patch] Detached-editor repair misses `null`/`documentElement`/disabled replacement, `trackFocus` checks stale `state.shadowRoot`, and fallback `palette.tabIndex = -1` persists [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:781]
- [ ] [Review][Patch] Detached `fc-palette-search` falls through `focusElement` fallback path, clearing a newer overlay's `__fcOverlayOpenIntent` [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:231]
- [ ] [Review][Patch] Fractional `margin` in `revealPaletteOption` scrolls `-1px` when pane slack is under 2 px, clipping option bottom [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:658]
- [ ] [Review][Patch] `FcCommandPalette.OnAfterRenderAsync` and `ScheduleZeroResultStatus` lack `_disposed` guards after `focusOverlayEntry`/`Dialog.CloseAsync` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:140]
- [ ] [Review][Patch] Concurrent JS module imports in `FcCommandPalette` overwrite and leak `IJSObjectReference`s and `DisposeAsync` is non-idempotent [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:408]
- [ ] [Review][Patch] Store-dispatched `PaletteQueryChangedAction` leaves `_liveRegionHoldsActivationStatus` true (suppressing AM-28) and `AnnounceZeroAfterDelayAsync` does not catch `InvalidOperationException` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:233]
- [ ] [Review][Patch] `@media (min-height: 480px)` vertical padding on `.fc-palette-root` is not subtracted from `.fc-palette-stack` `max-block-size`, and 480 px E2E coverage omits full lists and `320×480` [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.css:28]
- [ ] [Review][Patch] Playwright AM-28 test does not await `toHaveValue('zzx')` before sampling `previous` or confirm `'zzz'` entered `Searching` before `'counter'` supersedes it [tests/e2e/specs/palette-native-accessibility.spec.ts:587]
- [ ] [Review][Patch] `tallStable` assertion cannot detect `outline-style: none` outset regression or missing tall-row down-scroll [tests/e2e/specs/palette-native-accessibility.spec.ts:321]
- [ ] [Review][Patch] Early-disposal `EnsureFocusModuleAsync(allowWhenDisposed: true)` origin restoration and route-focus preservation are untested [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:116]
- [ ] [Review][Patch] Operator focus move while `state.awaitingEditor` is true is not tested against late shadow-input upgrade [tests/e2e/specs/palette-native-accessibility.spec.ts:293]
- [ ] [Review][Patch] Missing `QueryRevision` reducer unit tests, `ActiveTimers == 0` teardown check, and early-disposal module cleanup assertions [tests/Hexalith.FrontComposer.Shell.Tests/State/CommandPalette/CommandPaletteReducerTests.cs:1]
- [ ] [Review][Patch] `TrackingTimeProvider.CreateTimer` leaves `_activeTimers` inflated if `inner.CreateTimer` throws [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/TrackingTimeProvider.cs:33]
- [ ] [Review][Patch] bUnit fake-clock zero-result tests omit populated-selection reset (`zzx → counter → zzx`) and reopen cycles [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:422]

#### Rejected

- **R12 (`false`, `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:782-789`)**: Preserved Story 17.26 `watchRecoveryFocus` fix bundled in `18235d955` and exercised by Group B's `tests/e2e/specs/shell-key-filter-reconnect.spec.ts:274-301`.
- **R13 (`low`, `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:645-652`)**: `outline-style: hidden` is invalid CSS, preserving outset for transparent `outlineColor` protects forced-colors mode, and `scale <= 0` does not occur in Fluent Dialog's `scale(0.85)` transition so adding a stateful retry loop adds unnecessary complexity.
- **R25 (`low`, `tests/e2e/specs/palette-native-accessibility.spec.ts:181-481`)**: Real Blazor delayed `show()` is already covered in `overlay-initialization.spec.ts:52-66` and `palette-native-accessibility.spec.ts:398-420`; forcing deterministic `beforetoggle`/Blazor registration-order interleavings over SignalR adds complexity and flakiness (the specific `shadowRoot === null` gap is tracked as a patch).
- **R27 (`false`, `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:782-789`)**: Same preserved Story 17.26 hunk tested by Group B's `shell-key-filter-reconnect.spec.ts:274-301`.
- **R28 (`false`, `tests/e2e/specs/palette-native-accessibility.spec.ts:664-668`)**: Disabling `checkOpacity` solely while Fluent's entrance animation is at `opacity: 0` is necessary to probe frame-0 geometry (full opacity is enforced on settled checks), multi-line hint bounds are verified via `Range.getBoundingClientRect()`, and held-open stability is sampled after a second paint settle.
