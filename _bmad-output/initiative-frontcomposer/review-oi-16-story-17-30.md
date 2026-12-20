# Story 17.30 · Keyboard access and repeated navigation speech

**20 December 2026 · OI-16 stays open.** The baseline lost both header actions on the first pass through the header. It also exposed the returning drawer and menu triggers before the requested destination. The corrected routes pass the focused keyboard checks. Extra context in a screen reader’s queue still needs UX and QA review. This record supplies evidence for the [announcement, focus and accessibility matrices](ux-frontcomposer/ux-frontcomposer.md). It grants no integrated review, independent verification, Product acceptance or release readiness.

## Results on the reviewed code

| Expected | Page focus and live writes | Windows accessibility events | NVDA queue |
| --- | --- | --- | --- |
| Header actions reachable after Configure Counter | At both zooms Tab reached palette then Settings. Reverse, reopen and dismissal worked through to Name. No extra live text. | Both actions received focus on the forward pass. | Both actions were named. |
| Drawer routes reach the heading directly. Escape returns once. | Four activations focused only the heading and selected the right tab. Two Escape controls returned once. No live text. | [Named events](#resolving-the-intermediate-windows-event) showed document then heading on routing and toggle on Escape. | Earlier navigation context could precede the heading. The desktop rail sometimes gave a partial tab label. |
| One named search entry, predictable Settings entry and one invoker return | Six single editor entries, 13 dialog and heading pairs, 19 single returns. No live text. | Matching focus counts. | Requeued palette context, one option. Settings heading once per open. Skip reference on each return. |
| Projection remains selected and announces each eligible row once | Eight single selections and four scoped updates. No replay. Tab reached counters. | One tab focus per activation. | Requeued tab context. Four matching row cues, each once. |

These are agent-operated observations. Independent listening is pending for every row. [Post-review details and replay commands](#thorough-review-and-retest) follow the baseline evidence.

## What changed

On palette disposal the old three-second listener treated the next visit to the trigger as an unwanted return. Its microtask could move focus back to the heading even after a deliberate Tab. The replacement recovers lost focus once on the current destination. It honors deliberate focus changes even if the operator returns to the opener before disposal. If the palette is still modal, it watches its own native dialog’s close or removal even after the palette content disappears. A later interaction, new destination or timeout prevents stale recovery. The standard route owner still handles headings that mount later.

Fluent 5.1.0 calls native popover and dialog close before a destination can render. The earlier guard cleared only the delayed Fluent slot. Firefox stacks in `probe3.log` show the menu button receiving focus inside `closeMenu` and the hamburger inside `hide`. The shell now observes navigation item selection before Fluent closes the popover. On a changed URL only, the opener becomes inert for that close task. Drawer suppression arms only for routing, clears the Fluent slot at actual close and expires on interruption. Holding Shift or repeating the activation key leaves the pending close intact. Accessible names, normal dismissal, authorization, tab selection and row claims are unchanged.

## Findings and ownership

| Medium finding | Source and operator impact | Owner and disposition |
| --- | --- | --- |
| Header actions after Configure Counter | A real second heading focus interrupted Tab and direct focus. Operators could miss both controls. Ctrl+K continued to work separately. | Shell corrected the redirect. QA retains forward, reverse, direct and shortcut cases. |
| Drawer and flyout detours | Native restoration added one or two controls before the heading, obscuring the destination. Persistent navigation also restored the flyout trigger. | Shell corrected both routing paths. Preserve the invoker on dismissal and on reselecting the same URL. |
| Drawer context and return | The named dialog and navigation landmark can both introduce Primary navigation. A single toggle return can produce multiple spoken references. No second application status was found. | UX and QA retain both names. Check listening cost during independent replay. |
| Palette entry and return | Repeated dialog, list and group context can delay the selected option. Search took focus once. Populated selections emitted no count. Skip context in speech alone does not establish a focus move. | UX and QA retain the named dialog, editor, list, groups and option. Compare Browse mode and queued context separately. |
| Settings | The native dialog and Settings heading receive distinct focus. A repeated title can slow discovery of Display density. The earlier repeated heading at 320 did not recur in nine trials. | UX and QA keep the heading and description. Track any recurrence against actual focus and platform events. |
| Projection | Repeated tab context can compete with the row update. Focus, selection and live revisions provide separate counts. No duplicate row delivery was found. | UX and QA retain the selected tab and scoped polite cue. Framework retains the existing ledger. |

The browser and assistive technology contribution to repeated speech remains uncertain where platform events cannot be tied to the exact phrase. Missing actionable instructions are High. No independent listening result is available. The [17.24 record](review-oi-16-story-17-24.md) remains the source for earlier observations outside this navigation work, including recovery and help.

## Agent-operated Windows comparison

Windows 11 26H2 build 26300.10253, Firefox 155.0.1, geckodriver 0.37.1 and NVDA 2026.2 AMD64 with Windows OneCore, English and add-ons disabled. Used a separate Firefox profile, isolated NVDA configuration and the Release Counter.Web Test host at loopback port 4493 with specimens enabled and 6.5 s confirmation delay. Native Ctrl+0 gave 1280×900 or 900×900 at 144 DPI (DPR 1.5). Native Ctrl+Plus reached 320×225 at DPR 6. The Firefox indicator showed 400%. CSS zoom and visual viewport scale stayed at 1.

WebDriver set up routes, initial invokers, form values and menu targets. Windows keys exercised activation, typed search, Tab, Shift+Tab, arrow selection and Escape. The driver guarded the foreground process and document focus. A page listener recorded composed focus, selected tabs and mutations to live text. The Windows event hook recorded Firefox focus (0x8005) and other accessibility notifications. Child IDs and event timing alone cannot identify spoken text. NVDA Speaking records show queued speech. A cancel can intervene before playback finishes. No human listening or independent approval is claimed.

### Before correction

At 1280 and 320 the fifth Tab after Configure Counter focused Open command palette, then the heading 0 and 1 ms later respectively. Only the heading reached Windows focus in each step. An independent direct focus probe at 1280 returned to the heading after 1 ms. The initial desktop script expected Settings one keystroke early because it omitted Skip to navigation. Its captured redirect is valid evidence, and the replacement script follows the actual stops.

Both drawer routes at 900 and 320 went through Toggle navigation. The tile reached the heading 63 and 72 ms after that detour respectively. The flyout also stopped at More Counter pages before Toggle navigation. In contrast, Escape returned once to Toggle with one Windows focus event but two NVDA references at each width. Extra Escape was quiet and Tab reached Change theme.

### First complete comparison before review

The NVDA settings ring reported Microsoft David at 12:23:40 CET. The initial corrected run overlapped a change to the delayed dismissal implementation. The counts below refer to the next fresh-profile run, saved as `final` before the review patches. The served focus module matched the working tree (SHA-256 `65a82e70cd35c3fefde094fb5b19dcee9cb8aafb4039fc02ae79afdeff50ca5c`).

- **Header.** After counter → Down → Enter, Configure Counter → Skip to content → Skip to navigation (1280) or scrollable layout (320) → Toggle navigation → Change theme → Open command palette → Open settings. Shift+Tab reached palette. Enter reopened search, Escape switched to Browse mode, the next Escape returned to the trigger and extra Escape was silent. Tab, Enter, Tab reached Settings then Display density. Escape returned to Settings. Desktop continued through Counter, More Counter pages, Default, Specimens and More Specimens pages. Both widths reached the Counter breadcrumb then Name. Direct focus stayed on the palette trigger at both zooms. In separate Ctrl+K trials, dismissal returned to Configure Counter and Tab reached Skip.
- **Routes.** Both tile and flyout paths at all three widths produced just one DOM heading focus per activation, the correct selected tab and then Skip to content on Tab. At 900 and 320 the Windows hook still registered an intermediate event with a common child ID for both routes at that width, different from the earlier toggle focus. NVDA named Primary navigation before Counter. In the preliminary run it sometimes named Toggle navigation here. There was no matching DOM trigger focus or live text. The exact platform origin remains uncertain. Escape after drawer entry returned to the toggle once in DOM and Windows at both widths. NVDA queued the name twice. Extra Escape was quiet and Tab reached Change theme.
- **Palette.** Six paired-series entries (first and repeat at each width) each had one editor focus, one Windows focus event and no nonempty live write. NVDA queued dialog, list and grouping twice but the option once. At 12:22:49.642 the editor received focus, Windows followed at .653, context started at .969, SpeechManager cancelled at .981, context restarted at .983 and Keyboard Shortcuts followed at .990. This is cancellation and requeue in the reader, with no evidence of duplicate app announcements.
- **Settings and dismissal.** Across 2/2/9 Settings opens at 1280/900/320 each dialog and heading received one DOM and one Windows focus event apiece. At 320 the first dialog took focus at 12:25:14.602 and the heading at .638. The description and heading were queued once each at .816 and .880. The earlier 1/9 duplicate did not recur. Tab reached Display density each time. All 13 Settings and six palette dismissals gave one invoker focus, no nonempty live write and a queued Skip to content reference without a corresponding DOM move. Extra Escape was quiet. On the palette, the first Escape changed reader mode before the second reached the app.
- **Projection.** All eight activations across the two zooms, both reveal orders and re-entry had one selected tab, one focus and one Windows focus event. NVDA queued the tab twice with an intervening cancellation. The four eligible cues each had one write and one queue record. At 1280 after confirmation the tab was queued at 12:23:10.596 and .623, OI16 written at .623 and queued at .646. When revealed before confirmation, the tab pair ended at 12:23:20.427, OI16X was written at 12:23:25.882 and queued at .907. No cue replayed on switching back or during the 3.8 s and 10.45 s expiry observations. Tab then reached counters.

**Medium · Intermittent desktop route speech.** On the persistent rail, the tile activation at 12:22:43.730 focused the full Counter heading after Overview became selected. One Windows focus event followed. At .854 NVDA logged “main landmark clickable Overvie tab selected” without the heading. The fragment recurred once in three fresh-profile repeats (2/4 including the first run). All four flyout routes queued the full heading. Focus, visible heading and the next Tab to Skip were correct throughout. The fragment can obscure orientation. It concerns a destination label, with no lost actionable instruction observed. The exact browser/reader cause is unresolved. UX and QA should isolate the discrepancy during independent verification. Framework should revisit if an extra application transition emerges. Adding a live echo would risk duplicate delivery.

The external log directory below contains the native drivers and a verified `native-sha256.txt` manifest (SHA-256 `ff693c19402d0eb5489e4849dc01b5ff9f852e889fb47af01aaf7c285bae1fd9`). Compare `before`, `before320`, `final` and `railRepeat` using `native.log`, `ax.log` and `queue.log`. These commands ran from the repository root. Supply fresh output names on replay to keep the original logs.

```bash
logs="$HOME/.local/state/frontcomposer-17-30-$(id -u)"
run-with-temp bash "$logs/run-native.sh" final '1280:traverse,1:direct,1:shortcut,1:rail,1:overlays,1:create,1:update,1:ring,1' '900:drawer,1:overlays,1' '320:traverse,1:direct,1:shortcut,1:drawer,1:overlays,1:create,1:update,1'
run-with-temp bash "$logs/run-native.sh" railRepeat '1280:rail,3'
python3 "$logs/verify.py" final
python3 "$logs/timing.py" "$logs/final"
```

## Browser and controlled comparisons

Playwright recorded composed focus before activation and body-wide live writes. A focused heading at the end cannot rule out an earlier detour. The Linux tests use 1280×900, 900×900 and 320×225 CSS viewports. Only the Windows comparison uses real browser zoom.

- **R2.** On the baseline at 1280 and 320, `counter` → Down → Enter reached Configure Counter. Tab and direct focus then hit palette → heading in all three engines. All six shortcut controls reopened. On the correction, Tab reaches Skip to content, Skip to navigation where offered, Toggle navigation, Change theme, palette and Settings. Firefox also exposed the scrollable layout at 320. Shift+Tab returns to palette. Enter focuses the named search once. Escape returns once, extra Escape stays quiet, and Tab resumes at Settings. After using Display density and dismissing Settings, Tab continues through the desktop rail if present, the Counter breadcrumb and the Name field. The separate Ctrl+K case returns to the heading and continues to Skip.
- **R1.** Starting on Projection, Counter selects Overview and More Counter pages → CounterProjection selects Projection. At each width each changed destination yields only Counter heading → Skip to content, with one selected tab and no live write. At 900 and 320 the Escape probe first confirms focus inside the drawer. Escape returns once, extra Escape stays quiet, Tab reaches Change theme. At 1280 the rail persists. A separate 900 px control in all three engines reselected the current URL, interrupted an armed drawer close with Escape and exercised ordinary Escape again. The toggle remained usable in all cases.
- **Overlay controls.** Settings followed dialog → Settings heading → Display density → Open settings, with no live writes across two opens at 1280, two at 900 and nine at 320 per engine. Tab continued to Counter or Overview. On initial and repeated palette entry the combobox exposed its name, list relationship and single active option. Changing populated selections stayed silent. Each eligible zero-result query produced one AM-28 after debounce. Delayed disposal recovered the heading once and respected intervening input. Dirty palette navigation retained Stay and the edited field.
- **R3.** Create Counter OI16 after confirmation and Update Counter OI16X revealed before confirmation each produced one exposed polite “Updated row: {EntityKey}.” Projection → Overview → Projection retained one selected tab at each settled step. Focus followed those tabs until Tab reached the counters region. Neither reactivation nor expiry replayed the cue. Controlled tests cover concurrent generated views, hidden and interrupted reveals, independent entities and messages, tenant/user changes, invalid scope, remounts and 9,999/10,000 ms. The ledger can permit a new claim at the boundary while an expired indicator itself must stay silent. These cases required no new ledger or rendering behavior.
- **Negative controls.** AM-23 uses one failure per attempt even if a missing-heading callback repeats. A new attempt can report again. The .NET tests exercise safe labels and cancellation, and the browser simulates failed confirmation with the palette still open. AM-26 dispatch denial focuses Permission required once with its reason and no live attributes. Initial denied rendering stays silent. In the 900 px client-route probe, `/counter/unknown-tab` resolved to Overview with one “That page is unavailable. Showing Overview.” insertion in each engine and one final polite AM-31 status. Valid tab switches left the fallback empty. These comparisons do not establish native speech for the negative controls.

## Reproduction and evidence before review

[FrontComposer base](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f67255e98fb88becb34b07e503d44ab81d0b59c1) `f67255e98fb88becb34b07e503d44ab81d0b59c1` with local edits. [Builds](https://github.com/Hexalith/Hexalith.Builds/commit/13b0e048675ee8e3aa2a97eaa9e322d87bad680c) `13b0e048675ee8e3aa2a97eaa9e322d87bad680c`. SHA-256 of `git diff --binary -- src tests` at the start of the six-spec run was `d1264ff7f64e19d790a6691dbb0730f344f44bf21e3bd08253ff7eb02238e470`. No CI run or release link exists for these local changes.

.NET SDK 11.0.101, Node 24.22.1, Playwright 1.64.1, Chromium 156.0.8078.4, Firefox 157.0 and WebKit 27.2. Counter.Web Release used the Test environment and simulated command service. The AppHost baseline was blocked. `aspire run --project src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --detach --non-interactive` exited 2 with six Tenants package errors requiring McpCli.Abstractions 6.0.0. `aspire describe --non-interactive` exited 7. No dependency or CI changes were made.

```bash
logs="$HOME/.local/state/frontcomposer-17-30-$(id -u)"
run-with-temp dotnet build samples/Counter/Counter.Web -c Release
run-with-temp env DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory "$logs/TestResults/default" \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
cd tests/e2e
run-with-temp npm run typecheck
run-with-temp npx playwright test specs/{palette-native-accessibility,sidebar-responsive,speech-transitions,epic-9-fresh-row-acceptance,route-contract,policy-gated-command-authorization}.spec.ts --workers=2
run-with-temp npx playwright test specs/{sidebar-responsive,speech-transitions,palette-native-accessibility,epic-9-fresh-row-acceptance}.spec.ts --workers=2 -g 'same URL and interrupted|Settings heading|permits immediate|without a toggle|AM-21 (Update|Create)'
run-with-temp npx playwright test specs/{form-abandonment-guard,sidebar-responsive}.spec.ts --workers=2 -g 'palette navigation from a dirty form|Escape restores focus to the tile'
```

Local logs remain under `~/.local/state/frontcomposer-17-30-1000/`. The initial `-g 'permits immediate|without a toggle'` run had 21 failures and six passes. Four drawer probes initially checked a CSS focus selector that missed real entry. The corrected Chromium rerun had three failures out of three with the expected detours. An early Settings assertion targeted the Fluent host instead of its heading. One overlapping delayed-disposal run lost the test server. After correcting the checks and using a live host, the focused Tab and Settings tests passed 15/15, delayed dismissal and drawer tests 12/12, and cancellation controls 6/6. These totals overlap the six-spec sweep.

Counter.Web Release built with zero warnings and errors. TypeScript passed. After the sweep started, a same-URL and interrupted-close regression was added and the observer refined to distinguish a drawer’s nested flyout trigger from its dialog. All 51 affected browser cases passed on that version of the test harness (17 per engine). The seven source and test files then had diff SHA-256 `adfcb5b56a5672b293bf85561bf4daf130bedf1b1184599e9ee806f204c64f16`.

The Release lane started before the JavaScript corrections. The unchanged .NET tests establish controlled behavior. Playwright and Windows exercise the changed JavaScript. The Shell TRX recorded 5,075 passes including 46 GeneratedFreshRowAnnouncementTests, 37 FcFreshRowIndicatorTests, 16 FreshRowAnnouncementLedgerTests, 25 FcRouteFocusTests and 16 NavigationFailureNotifierTests.

The six-spec sweep passed 260 of 267 cases, with zero failures and seven existing conditional skips. Chromium passed 88 and skipped one. Firefox and WebKit each passed 86 and skipped three. The Aspire-only live grid proof skips in all three engines on the stub host. Two dedicated rejection-host tests run only in Chromium.

The solution Release default lane passed 9,418 tests across eight modules, with no failures or skips. All eight TRX files and eight Cobertura reports were present. The lane took 14 min 1.881 s.

| Local file | SHA-256 |
| --- | --- |
| `red.log` | `d2b0bf57ae8f7623a138336552b00f57218a599746ca1b699493253100a16b4c` |
| `red-drawer.log` | `63c8cc8e0bc309c790c1a3cd892c4115d865e766f5d366c3551ce32cb5cfd86d` |
| `probe3.log` | `f7beb7a30f85e453755a1fe5ad4845c5d0a812c28df65af0bca6f42c4d5d8c6b` |
| `controls.log` | `6240e24e59f385ef10588721a125bb09163d68e26ab3d982b574bd9d81fd2b3b` |
| `build3.log` | `c99b16b8b82f4aa7a7752322f8e24740dadb689f8a760793782575ddc01bbae4` |
| `typecheck4.log` | `f25f1003ff1cfe84552996098a4b5da48fac24aca38a162310dab5aa0f742da2` |
| `green3.log` | `38c360f4583bdba71d8113a6fa1be3d57161f4012be2cf4ce0c9e80087118ab1` |
| `delayed2.log` | `9a959b83c8ecdaa8e8320797b4b370ea2434c79ba0b89d754a3e59cbbff491fe` |
| `cancel.log` | `13e8947c9df5e63dfa810fc924b3e772282c0846bb2c8b755eeb65b6e272eba4` |
| `interruption2.log` | `93d8f306b27b37044d9ba061764296039c89ea88ac07db2fc84a54a29a3543b6` |
| Shell TRX ending `11_16_08.687213.trx` | `282cd36a87155b8850566c837f3ac7ff11c1aeadf1375672fd37f042cf0fd6f9` |
| `sweep.log` | `7f5b214a35f7df2a1b51a13bce6f10e49efcdece98f6ec2a75945df907e3e4e9` |
| `sweep.json` | `e45e79060d39bcfe3b2e112aacaf868623b25ed7deff50246716f3f00f34ec73` |
| `release.log` | `cb1567ce006fa3dadb9797b802c89edb21fcefc008aff230dabd16dec6af3a63` |

## Thorough review and retest

The [review log](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-restore-keyboard-access-and-explain-repeated-navigation-spee-plan.md#review-triage-log) records 21 observations from four reviews. Four of eight new Chromium controls failed before the patch. Removing palette content before closing the native dialog left the heading unfocused. Disposing after Tab and Shift+Tab moved focus off the deliberately revisited opener. Shift and repeated Enter during drawer close each allowed a toggle detour. The other four controls covered normal native close, host removal, Tab during dismissal and a superseding URL.

After the patch, 84 targeted checks passed, 28 per engine. They include the full route to Name, repeated Settings measurements with a single focus listener, selected tab identity and count at each settled step, and all exposed live writes from submission through expiry. The tests use real shell navigation for the operator paths. Isolated tests control the timing of native close, DOM removal, interop and incidental key events. A separate [unverified Medium](deferred-work.md) covers an adopter vetoing a menu route with no replacement focus target. The built-in dirty form guard supplies its own Stay action.

At the start of the post-review sweep, the source and test diff had SHA-256 `d6e39bce0d68328f0500b43a7f69e72a423708197161fa334a9cfa879a3a0dd1`. The rebuilt Counter.Web Release host had zero errors and warnings. TypeScript passed. A first attempt to repeat the six-spec suite reused a server that exited with the targeted run. Connection refusals on port 5070 invalidated that attempt. The replacement run started its own server.

An additional check for reconnects failed on all three engines. The test expected five root listeners, but capturing the menu change requires a sixth. The revised test compares the exact event types and capture modes at every registration. It still requires zero listeners after teardown. Only this extra test changed after the six-spec suite started. The final source and test diff has SHA-256 `50f348f1d6e9cdc6428964c8478001441225dedf2fd8c68a40b8d17983ca56bc`. TypeScript passed again. The extra suite covering reconnects, cancellation, focus, recovery and reflow passed 75/75 on a clean rerun.

The six-spec rerun passed 284 of 291 tests in 8.2 minutes. Chromium passed 96, Firefox 94 and WebKit 94. The same seven conditional skips applied, with zero failures and zero flaky results. The 84 targeted tests overlap this sweep. The extra 75 checks include the existing flyout Escape control, so these counts should not be summed.

### Windows replay after review

The served focus module matched the working tree at SHA-256 `42f2c094d0302d5ff22278e1cb42e2026789c4fdebe42bee0b5d098b686010ec`. The `postreview` run used the same Windows setup and confirmed 400% in Firefox. Microsoft David was selected. Counts below cover this replay alone.

- Both zooms reproduced the complete header sequence through Name, including Shift+Tab and both overlays. Direct focus and Ctrl+K also passed in their separate trials. The four drawer and two rail activations each produced one DOM focus on the heading, correct tab selection and Skip to content next. At both narrower widths, a dismissal returned to the toggle once, extra Escape stayed quiet and Tab reached Change theme.
- Each of six palette opens had one editor focus in both DOM and Windows. Each of eight Projection activations had one selected tab and one tab focus in both layers. NVDA logged a cancellation between two context sequences on all 14 occasions. It queued one active option per open and one row cue per eligible message. Each of the four cues had one matching live write and stayed silent on re-entry and expiry. Tab reached counters.
- All 13 Settings opens, including nine at 400%, exposed one dialog and one heading focus, one description and one heading in the queue, then Display density. Each palette dismissal required Browse mode first. All 19 dismissals returned once in DOM and Windows with no live write. NVDA referenced Skip to content on all 19 returns. No corresponding move to Skip occurred. Extra Escape stayed quiet.
- The desktop tile fragment recurred at 12:39:31.994, 142 ms after the heading took focus. On the drawer tile NVDA queued Toggle navigation at 12:40:35.373 and 12:41:44.622 before announcing the Counter heading at 900 and 320 respectively. Both flyout routes queued Primary navigation before Counter. There was no matching DOM opener focus or live write.

### Resolving the intermediate Windows event

I repeated the six route activations with Firefox’s Windows focus hook querying [AccessibleObjectFromEvent](https://learn.microsoft.com/en-us/windows/win32/api/oleacc/nf-oleacc-accessibleobjectfromevent) for the name and role of each event target. The `named` attempt captured focus and speech but lost its buffered names at shutdown. The `msaa` rerun flushed each name. Both runs passed the six route and two Escape checks. The desktop tile fragment did not recur on either run.

In `msaa`, **all four drawer activations** exposed the Counter sample document and then Counter in Windows. The desktop flyout did likewise. The desktop tile exposed Counter alone. The following trace shows the 900 px tile. Times are local to the same run.

| Time | Observation |
| --- | --- |
| 12:46:03.633 | Before opening the drawer, Windows identified Toggle navigation as child −346, role 43. |
| 12:46:05.588 | After tile activation, Windows identified Counter sample as child −264, role 15, the same document ID seen on load. |
| 12:46:05.614 | NVDA queued a banner and Toggle navigation. |
| 12:46:05.627 | Counter h1 received the only DOM focus. No live text was written. |
| 12:46:05.637 | Windows identified Counter as child −409, role 20. |
| 12:46:05.906 | NVDA queued Counter heading level 1. |

At 320 px the tile similarly exposed the document (−269) and Counter (−408) while NVDA queued Toggle navigation then Counter. Both flyouts queued Primary navigation then Counter. On an actual Escape, Windows identified Toggle navigation once at each width and NVDA queued its name twice. The direct application focus and the Windows targets rule out a second app focus on the opener in these trials. There is still an interval of document focus during dismissal. The exact reason the reader picks the earlier context in that interval remains unresolved. UX and QA should check whether it audibly obscures the destination in 17.33. OI-16 stays open.

### Replay commands after review

Repeat the build, typecheck, six-spec sweep and default Release lane above, using `TestResults/review` for the first post-review run and `TestResults/recheck` for the rerun. Additional commands from the repository root follow. The Windows comparison drivers and raw receipts are local to the external log directory.

```bash
logs="$HOME/.local/state/frontcomposer-17-30-$(id -u)"
run-with-temp bash "$logs/run-native.sh" postreview '1280:traverse,1:direct,1:shortcut,1:rail,1:overlays,1:create,1:update,1:ring,1' '900:drawer,1:overlays,1' '320:traverse,1:direct,1:shortcut,1:drawer,1:overlays,1:create,1:update,1'
run-with-temp bash "$logs/run-msaa.sh" msaa '1280:rail,1' '900:drawer,1' '320:drawer,1'
for replay in postreview msaa
do
  python3 "$logs/verify.py" "$replay"
  python3 "$logs/timing.py" "$logs/$replay"
done
cd tests/e2e
run-with-temp npx playwright test specs/{palette-native-accessibility,sidebar-responsive,speech-transitions,epic-9-fresh-row-acceptance}.spec.ts --workers=4 -g 'AM-21 (Update|Create)|Settings heading|permits immediate|without a toggle|same URL and interrupted|palette enters|delayed palette disposal|drawer ignores incidental'
run-with-temp npx playwright test specs/{form-abandonment-guard,sidebar-responsive,shell-key-filter-reconnect,responsive-accessibility}.spec.ts --workers=2 -g 'palette navigation from a dirty form|Escape restores focus to the tile|shell-key-filter-reconnect|delayed overlay disposal|owned overlay return|owned palette return|O2 .*Escape|O4 the responsive|repeatable palette dismissal|R15 owned Settings|reused owned dialog|palette and settings retain reflow|open navigation at 320|dialog Tab wrapping'
```

### Retest evidence

The first post-review Release attempt stopped progressing in `ReconnectionReconciliationCoordinatorTests.ReleasedLaneRecheckThatIgnoresCancellationCannotClaimRecoveryAfterDeadline`. I interrupted the Shell process after 12 minutes. MTP reported exit 3 with 9,349 successes and an aborted session. The partial TRX shows cancellation at line 57 while awaiting recovery. This test had already passed on the first full run. Its .NET implementation and tests were unchanged. The cause of the stall remains unverified.

The identical Release lane with a fresh results directory passed 9,418/9,418 across eight modules in 10 min 26.468 s. All eight TRX files and eight Cobertura files were present. The previously stalled test passed in 13 ms. Shell passed 5,075 cases with the same five focused class counts recorded above. The external `review-sha256.txt` manifest covers 66 files, including both Windows probes, the browser checks and the complete Release reports. All 66 digests verified.

| Local file | SHA-256 |
| --- | --- |
| `review-sha256.txt` | `c897f37864ef9150b343a74db09e2b2b240fb3c380075ddaca2c25afe8395612` |
| `verifiedsweep.json` | `0c7c4d3eae781b97ff2fcc66d1896d7254cb983d5c6d144cce58898650f11ad6` |
| `reconnect.log` | `78f67a539642f50608f53e7c701fc7e696dc1b966734f8a328c67a2bbb19a5b9` |
| `release-recheck.log` | `6a9edf16d45cd5080793c189c51b3817b2a75de2c024f63db99e76f3c7bb4012` |
