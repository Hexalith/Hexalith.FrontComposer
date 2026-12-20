# Story 17.31 · Projection recovery and diagnostic help

**20 December 2026 · HFC1002 publication remains blocked.** Retry respected both keyboard choices. The two grids and shared connection notice produced the expected updates. Virtualization lost the operator's position in WebKit. Shell now keeps the measured row height while Fluent displays only placeholders. A connection notice could also push Disconnected behind the footer. Shell now keeps the focused action visible. Both Windows zooms reached the intended help tab and got a GitHub Pages error.

This [R3 and R4 review](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-verify-projection-recovery-and-diagnostic-help.md) follows the [announcement](ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix) and [accessibility](ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix) matrices. Preserve [17.24](review-oi-16-story-17-24.md) and [17.30](review-oi-16-story-17-30.md) as earlier observations. Integrated review belongs to 17.32 and independent replay to 17.33. OI-16 stays open for Product in 17.25. Release readiness remains pending in 17.16.

See [verification after thorough review](#verification-after-thorough-review) for the final Windows replay and automated checks. The first set of observations and digests describes the **pre-review implementation**. The counters then showed that the controls had run. They could not independently prove a fresh result dispatch or an after-render callback from each grid. The [review follow-up](#review-follow-up) records the stronger checks separately.

## Operator outcomes on Windows

Counts below are **per zoom**. Seven retained trials at each zoom produced 27 changed live-owner texts and 27 matching NVDA status phrases, 54 of each in total. The platform column counts Windows focus events (0x8005) during each trial, including setup and browser chrome. Names came from MSAA. The queue includes other context such as focused control names. NVDA can cancel speech before playback completes. No human listening or independent sign-off is claimed.

| Scenario | Page and live owners | Platform focus events at 100% / 400% | NVDA Speaking records for the matrix phrases |
| --- | --- | --- | --- |
| Retry stayed focused | One request. Counters heading at removal, Tab to Columns, Tab to Counter name. Four grid writes. | 6 / 6, including heading then Columns | AM-02, AM-30 failure, AM-01, AM-03 once each |
| Tab before removal | One request. Columns at removal, Tab to Counter name. Four grid writes. | 5 / 5, Columns without heading | Same four, once each |
| Held page then capped result | Two grid writes. Slow query followed by the 10,000-item limit. | 0 / 0 | AM-08 and AM-09 once each |
| Interval zero, two epochs | Ten writes. Each cached grid went stale once per epoch. Three shared updates per epoch. | 8 / 8 | Four AM-04, two each AM-05, AM-32 and AM-07 |
| Default fallback | Four writes. Two stale grids and one shared fallback and recovery. | 1 / 1 | Two AM-04, one AM-06, one AM-07 |
| Metadata | Zero live writes. Each navigation reached the intended target. | 28 / 12, three desktop windows and one compact window | Zero status phrases. The new tab reported Site not found. |
| Firefox Work Offline then online | Three writes. One shared offline message. Cached data was stale offline and again on return before a fresh read. | 10 / 11, including the File menu | One AM-30 offline and two AM-04 across distinct states |

### Retry and result identity

WebDriver selected the specimen and starting control. Real Windows Tab moved from Change fixed user to Repeat result to Retry. Enter activated Retry. For the late move only, the driver held outgoing WebSocket sends until native Tab placed focus on Columns with Retry still present. Both drivers used Tab to reach Columns. A removal observer sampled the active element before another frame.

- Windows issued the first pending repeat on Columns in both branches, then pressed Tab and issued the second on Counter name.
- Playwright issued the first pending repeat at the removal destination, either the heading or Columns. It issued the second on Columns, then pressed Tab to Counter name.

Both kept Counter name focused through operator completion, a result replay and an unchanged background read.

Desktop removal at 13:30:36.782 CET targeted the heading, named by Windows at 13:30:36.794. Loading changed at 13:30:37.024 and NVDA queued it at 13:30:37.046. In the late branch Windows named Columns at 13:30:46.638 before removal at 13:30:46.965. At 400% the heading sample and named event were at 13:33:21.272 and 13:33:21.279. The late Columns event at 13:33:31.891 preceded removal at 13:33:32.192.

Before adding the controls, five of six initial Chromium probes failed waiting for Retry completion, an explicit render or a fresh transition count. The starting empty result and failure used separate background operations. Complete Retry dispatched one row then two with the operator's original correlation, tenant, user and generation. Only that request earned AM-03. In the generated reducer test with retained rows, clearing the failure also exposed the stale candidate. The second result arrived 120 ms after the first. Repeating it 100 ms later and rendering left AM-03 silent at 249 ms from the second result. At 250 ms the coordinator owned the two-row identity and emitted “counters loaded.” once. A replay and a separate background request added no loaded message in 500 ms. Seeded rows supply cached data only.

### Connection ownership

The Test specimen applied connection transitions and controlled page responses. The scoped fallback driver ran the actual scheduler and page loader on separate hosts. The badge grid received its own valid page. An earlier null response left it stale on recovery. Playwright checked the complete live log and each grid's status history. Transition, repeat, render and refresh counters advanced before checking silence. A test initially sampled the controls before the page painted. It now waits for the generated grid's rendered page-zero read sequence to advance, including on an unchanged result.

- At interval zero, each zoom recorded ten transitions over two epochs, two completed manual refreshes, two result replay requests, two grid render requests and zero polls. Repeating reconnect and close added no message. The restored notice disappeared after three seconds without replay. The Disconnected button and its 2 px outer ring cleared the viewport and neighbors. The button spanned x 299.73–410.95, y 440.20–472.20 at desktop and x 28–139.88, y 136.53–168.53 at 400%. Tab reached Start held page. Enter on Refresh counters completed a read in each epoch.
- On the default host the successful poll count and read sequence both advanced from one to two. Desktop snapshots were at 13:31:25.787 and 13:31:41.075, compact at 13:34:13.323 and 13:34:28.580. Tick, repeated close and notice expiry added no status. The fake clock kept the immediate trigger alone through 14,999 ms, recorded the second at 15,000 ms and no more through a minute after recovery.
- The disabled fake-clock test covered two epochs, three reconnect attempts each, repeated close and a further minute without a trigger. The subscription service tests used a fake hub. With interval zero the initial start count stayed at one and there was no rejoin after repeated close. The enabled control restarted and rejoined. The browser specimen does not establish real hub connectivity.

### Metadata and focus geometry

With 300 desktop rows, scrolling from row 1 to 150 and back changed the neighboring column width from 107.02 to 202.58 to 107.02 CSS px. Metadata measured 753.95, 681.40 and 753.95 px. The same Firefox table survived all windows with measured row height and ItemSize both 32 px. Each window and the compact two-row view exercised Right, Down, Up, Tab, Shift+Tab and Tab. Enter opened a second tab.

At 400% the sticky edge was y 63 and the visible clip x 28–292, y 63–209. The cell occupied x 44–284, y 63–141, then y 115–193 on Down and the original bounds on Up. The link occupied x 52–234.22, y 114–138. The 2 px inset rings stayed visible with no competing button overlap. In Playwright, ordinary and forced colors gave the same measurements. No sampled table remounted. Each materialized row height matched ItemSize. Desktop widths returned to the starting values on the last window. The compact browser viewports are separate from the Windows zoom check.

| Linux engine | Desktop neighbor width at 1 → 150 | Desktop Metadata width at 1 → 150 | Desktop / compact height in CSS px |
| --- | --- | --- | --- |
| Chromium | 107.14 → 197.06 | 748.58 → 680.78 | 32 / 78 |
| Firefox | 98.57 → 210.05 | 761.43 → 649.95 | 46 / 94 |
| WebKit | 99.42 → 210.95 | 760.55 → 649.02 | 46 / 94 |

## Findings and ownership

| Impact | Attribution | Owner and disposition |
| --- | --- | --- |
| Medium · desktop users could lose the target row when paging | Both WebKit desktop color modes returned to the first row. Empty Fluent placeholder cells reset ItemSize from 46 to 32 and remounted the grid. A controlled placeholder-only regression failed on all three engines. | Shell now waits for materialized cells and observes placeholder changes. All three metric checks and all 24 focused geometry cases passed after correction. Keep keyboard coverage. |
| Medium · repeated stale context could obscure the next action | Two grids own separate AM-04 messages. The Work Offline trial also crossed two stale states. The logs show no extra same-state delivery in the exercised epochs. | UX and QA retain both owners and assess listening cost independently. Existing focus guards and generated announcements remain unchanged. |
| Medium · no published remediation for an unsupported field | The correct keyboard target served a 404 at both zooms. The local article exists. The deployment cause is unknown. | FrontComposer documentation owner for DocFX and GitHub Pages retains the [open publication dependency](deferred-work.md#L9715). SourceTools owns the [diagnostic article](../../docs/diagnostics/HFC1002.md). Recheck after publication. |

## Blocked live help check

On 20 December 2026 the native Firefox tabs and both Playwright Firefox checks reached [HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002). GET followed zero redirects and ended at that exact URL with HTTP 404. The title was “Site not found · GitHub Pages”. The diagnostic ID and remediation were absent. Both live Playwright cases failed. The deterministic intercepted popup tests prove keyboard opening and routing only.

After publication, choose a fresh external output folder to preserve the original evidence and run these checks from `tests/e2e`. Require the exact final URL, HTTP 200, the article title “Unsupported field type”, HFC1002 in the body and How To Fix guidance covering both a supported projection property type and a custom renderer. Repeat the native keyboard check at both zooms.

```bash
E="$HOME/.local/state/frontcomposer-17-31/recheck-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$E"
url=https://hexalith.github.io/FrontComposer/diagnostics/HFC1002
curl --silent --show-error --location --dump-header "$E/recheck.headers" --output "$E/recheck.html" --write-out 'status=%{http_code} redirects=%{num_redirects} final=%{url_effective}\n' "$url"
FC_VERIFY_PUBLISHED_HELP=1 run-with-temp npx playwright test specs/responsive-accessibility.spec.ts --project firefox --grep 'published HFC1002' --workers=2
```

## Automation and replay

.NET SDK 11.0.101, Node 24.22.1, npm 11.19.1, Playwright 1.64.1. The preflight Aspire run and describe reported Counter.Web healthy. The AppHost stopped before implementation. Checks ran in disposable working copies. No publication or CI run was attempted and there is no CI run link.

```bash
E="$HOME/.local/state/frontcomposer-17-31"
run-with-temp bash -c '
  aspire run --project src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --detach --non-interactive
  aspire describe --non-interactive
  aspire stop --non-interactive'
S=tests/Hexalith.FrontComposer.Shell.Tests
run-with-temp dotnet build samples/Counter/Counter.Web -c Release
run-with-temp dotnet build "$S" -c Release
DiffEngine_Disabled=true run-with-temp dotnet "$S/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll" \
  -class '*GeneratedProjectionAnnouncementTests' -class '*ProjectionFallbackPollingDriverTests' -class '*ProjectionSubscriptionServiceTests'
DiffEngine_Disabled=true run-with-temp dotnet test Hexalith.FrontComposer.slnx --configuration Release \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory "$E/TestResults/review" \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
cd tests/e2e
run-with-temp npm run typecheck
specs=(specs/{projection-command-announcements,speech-transitions,responsive-accessibility}.spec.ts)
run-with-temp npx playwright test "${specs[@]}" --workers=8
DOTNET_PROCESSOR_COUNT=4 run-with-temp npx playwright test "${specs[@]}" --workers=2 --grep 'browser offline preserves|projection recovery at|D2 Metadata and its diagnostic|Tab from Reconnecting|row metrics preserve|AM-08 and AM-09|AM-04 publishes'
```

Counter.Web built with zero warnings and errors. The three Shell classes passed 131/131 and TypeScript passed. The first default Release run passed 9,417/9,418 with no skips. `RendererDiscardsNavigationSupersededDuringHandoff` timed out awaiting the orders list. The full confirmation used the same eight modules and flags in a fresh copy with `DOTNET_PROCESSOR_COUNT=6` and output folder `$E/TestResults/recheck`. All 9,418 passed with zero skips, including Shell 5,075/5,075. Eight TRX and eight Cobertura files were retained per run. The earlier navigation timeout did not recur.

The focused browser run with two workers and `DOTNET_PROCESSOR_COUNT=4` passed 51/51, 17 per engine. It covered both Retry branches at two widths, browser offline, the held and capped page, both connection profiles, virtual Metadata, Disconnected and placeholder measurements. The wider run used eight workers instead of the planned two. It started before the assertion changed to check the rendered page marker. All six affected connection cases passed on the final source with two workers.

**Combined browser result across the sweep and replays** — 1,223 passed and one existing capability skip. Matching project, file, suite and title against the 1,224-case list gave Chromium 408/408, WebKit 408/408 and Firefox 407/408. Firefox cannot paint `corner-shape: bevel` for one unrelated negative fixture. No case was missing and no unexpected failure remained after replay.

The sweep recorded 1,123 passes, 41 failures and 42 cases skipped before execution. Three failures used the earlier page assertion. The rest were in Firefox. Logs include failed browser launches, a 90-second timeout and thread creation errors under the 4,915-task limit. Two workers remained idle without browser processes for over 15 minutes. I stopped the stuck sweep and kept the per-case log and raw failure traces. It did not issue a final JSON report.

Replays used a two-worker limit. The first three lists covered all 83 failed or skipped cases in batches of 39, 43 and one. They reused the sweep host and the connection profiles launched dedicated hosts. The fourth list covered all 18 unreported Firefox cases. An attempted alternate base URL still tried to bind the busy port 5070 and exited before running any cases. The final replay started a fresh host on 5070 after the stalled run stopped. The following commands show the equivalent test selection from `tests/e2e`.

```bash
for run in replay1 replay2 replay3 replay4
do
  processors=4
  if [ "$run" = replay2 ]; then processors=3; fi
  DOTNET_PROCESSOR_COUNT=$processors run-with-temp npx playwright test "${specs[@]}" --workers=2 --test-list "$E/$run.txt"
done
python3 "$E/tally.py" sweep replay1 replay2 replay3 replay4
```

### Native method and retained evidence

Windows 11 26H2 build 26300.10253, 144 DPI, Firefox 155.0.1 in a fresh profile, geckodriver 0.37.1, Python 3.14.2 and NVDA 2026.2 AMD64 with Windows OneCore English and add-ons disabled. Ctrl+0 yielded 1280×900 at DPR 1.5. Ctrl+Plus reached 320×225 at DPR 6 and the browser indicator showed 400%. CSS zoom and visual viewport scale stayed at one. Foreground and document focus were guarded. The desktop and compact traces used Release Test hosts on ports 4493 (zero) and 4494 (default).

The native observer recorded final text per changed live owner in a mutation batch. Playwright's live observer separately captured transient writes over the monitored region. Windows events and NVDA queue lines were checked separately against the focus path and expected messages. Repeated reads and renders had fresh counters before silence checks. The first run's English offline shortcut and invalid compact viewport were excluded. The replay selected the French offline menu by its accessible name. The retained desktop traces through Metadata came from `native-desktop.py`. The two corrected runs used `native.py`. Use fresh output folder names for a replay and preserve the original logs.

```bash
E="$HOME/.local/state/frontcomposer-17-31"
cases='retry,1:late,1:held,1:epochs,1:default,1:metadata,1:offline,1'
run-with-temp bash "$E/native.sh" final "1280:$cases" "320:$cases"
run-with-temp bash "$E/native.sh" compact "320:$cases"
DOTNET_PROCESSOR_COUNT=4 run-with-temp bash "$E/native.sh" desktop-offline 1280:offline,1
python3 "$E/native-check.py"
```

### Pre-review inputs and SHA-256

The [17.30 baseline](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d875d971a2b9b67037b725f4a5e8e21f30a45d0e) was `d875d971a2b9b67037b725f4a5e8e21f30a45d0e`. It includes [17.29](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d281a82a761d861f1cb56dce360bb5e8d1374e14) at `d281a82a761d861f1cb56dce360bb5e8d1374e14` through [merge 139](https://github.com/Hexalith/Hexalith.FrontComposer/pull/139) at `2c69489a4e37cede15352969226e1985ac2366e4`. The approved Builds mismatch is unchanged. The gitlink is `651ce6b45ea853d3d03bb09c785396b861e60b2d` and the checkout is `13b0e048675ee8e3aa2a97eaa9e322d87bad680c`.

Raw logs, Windows traces, reports, replay lists and manifests stay outside the repository at `$HOME/.local/state/frontcomposer-17-31`. The implementation patch covers the pre-review working changes under src, samples and tests including the new host helper. The review record and existing submodule mismatch are excluded.

| External artifact | SHA-256 |
| --- | --- |
| `implementation.patch` | `0a5e3795743a48914c35477a44ef4cbff12f621e8408900ad885a2c629f3590f` |
| `sources.sha256` for eleven implementation files | `c3640d68693bd2c3dd9ea2e2082f7f074b5c9defd0a808858a99d2eb3b9fe8d3` |
| Served fc-datagrid.js | `7b1f1d2bd4683e953a88ae2e36a3220eb5c7f47412afc0a4f08dd23dd5e2d3f7` |
| Native Counter.Web.dll | `7b79e31d2b375239942dccf94c5fd1194b8cf277e0235ea0510defd9cd0b649c` |
| `native.sha256` for drivers, native, platform, name and speech traces, zoom image and checks | `2c9f19cb033f7cd62e2a51693db94f28186456aa5a3876d3740a34a1ca35638b` |
| `recheck.html` for the HTTP 404 | `70d613e3acfba24fd2876fcbacaf639e1e111ef4d54baf70761c47673f37d6a3` |
| `automated.sha256` | `98ac2d30a18f9d889f7bf949fb6fc70f012c1c26b1d3abd76af60974b5705866` |

## Review follow-up

In a disposable copy, suppressing the replay dispatch still advanced the old counter to one. Simulating missing scope after a successful refresh raised the old count to two. The same probe passed after the specimen required Fluxor to process the matching action and install its fresh row array, and cleared the previous completion before resolving scope. The native control IDs and counter names are unchanged.

The browser probe counted the generated views' calls to `observeRowMetrics` from `OnAfterRenderAsync`. The badge count stayed unchanged in all three Chromium scenarios even though the controls reported a render. The Test specimen now supplies the badge with an equivalent fresh render context. The checks require both grids to advance and give the query replay and explicit render separate silence windows. They also check the minimum polling and recovery intervals.

The offline check follows all live owners through the completed read and 500 ms of silence. Playwright Chromium initially showed the local stale label while the circuit was paused and delivered one stale update on return. Firefox and WebKit delivered one while offline and another on return. The test verifies the server stale marker as well as each complete log.

Counter.Web built cleanly and `run-with-temp npm run typecheck` passed. The focused Playwright command above passed 51/51 with two workers and `DOTNET_PROCESSOR_COUNT=6`, 17 per engine. Coverage includes both virtual scroll directions, attribute-only materialization and onward Tab after activating Disconnected. The external `review-fixes/followup.sha256` manifest under the same evidence folder has SHA-256 `0d400ae7f4ca38a6515f0eced0829f53a0b5696bd18ab10557231a1fd6e4f804`. The earlier receipts above remain unchanged.

### Disconnected focus after Enter

The first full run after review passed 9,418/9,418 Release tests. The browser check produced 1,222 passes, one Firefox capability skip and one failure in WebKit at 1280×900 with the forced-colors media query active. WebKit emulated the query only. The Windows replay before this correction recorded 54 matching live texts and queue entries. Investigation changed the temporary host script during the browser run, so final verification used a fresh copy.

**Medium impact · Shell owner.** The WebKit trace showed Disconnected still focused after Enter at y 792.08–828.08 with a 2 px ring. Its scrollport ended at 808. The connection notice had shifted the action below the visible area. A controlled 48 px notice reproduced the problem in all three engines with −32 px clearance. Shell now observes the connection host for a focused button in the main content outside dialogs. It uses the preceding visibility and scroll offsets to reveal the action without moving focus.

The controlled check and the original traversal at two widths and two color settings then passed 15/15. Re-registering the filter with focus retained and resizing while showing the notice still failed in all engines (six failures in nine checks). Shell now watches retained focus on registration and recovers visible actions on resize. All nine cases then passed, including notice removal, upper and lower ring clearance and leaving a deliberate scroll away undisturbed.

## Verification after thorough review

**20 December 2026 · OI-16 open.** All 13 implementation files matched the final source manifest in the disposable browser workspace and the original checkout. Windows used that same Release build. The approved Builds mismatch is unchanged. These are Codex-operated measurements. The independent UX/QA run, listening assessment and Product decision remain pending.

### Native replay

Windows Firefox 155.0.1 and NVDA 2026.2 ran seven cases per zoom using the method above. I confirmed the Firefox 400% indicator in the retained browser image. Both profiles stayed in the foreground with CSS zoom and visual viewport scale at one. With distinct quiet windows for the result repeat and explicit render, both produced the original live and queue counts. The 54 changed live texts matched 54 NVDA queue entries across the two profiles. This comparison excludes focused control names and does not establish audible completion.

| Observation | 100% at 1280×900, DPR 1.5 | 400% at 320×225, DPR 6 |
| --- | --- | --- |
| Heading at Retry removal → MSAA heading, CET | 14:30:26.847 → 14:30:26.861 | 14:32:45.962 → 14:32:45.969 |
| MSAA Columns on late Tab → Retry removal, CET | 14:30:36.982 → 14:30:37.307 | 14:32:55.864 → 14:32:56.217 |
| NVDA queue for each branch | Empty, failure, loading, loaded once each | Same four, once each |
| Two interval-zero epochs | Two manual reads, no polls, ten expected messages | Same counts, no extra writes through expiry |
| Default immediate read → second completed read, CET | 14:31:18.725 → 14:31:33.974 | 14:33:36.537 → 14:33:51.791 |
| Windows focus events in matrix order | 6, 5, 0, 8, 1, 28, 11 | 6, 5, 0, 8, 1, 11, 10 |
| Metadata | Same table at 1 → 150 → 1, 32 px rows | 78 px rows, 240 px cell and full ring |
| HFC1002 after Enter | New tab, 404 | New tab, 404 |

The focus checks again reached Counter name after Columns and Start held page after Disconnected. The 15 s tick, repeated close, repeats, rerenders and recovery expiry were quiet. The post-review Firefox publication probe failed both cases with exit 1. The exact URL, no redirects, 404 title and missing guidance matched the earlier GET. The [17.33 replay note](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md#notes) retains the documentation dependency.

### Final automated checks

Counter.Web built in Release with zero warnings and errors. TypeScript passed. The Release default lane passed 9,418/9,418 across eight modules in 13m 47s with zero skips, including Shell 5,075/5,075. Eight TRX reports and eight Cobertura files were retained.

All 1,233 listed cases in the three story suites were accounted for on the same source. Chromium and WebKit each passed 411/411. Firefox passed 410 with the single unrelated bevel capability skip described above. The additional palette and sidebar checks passed 159/159. No case was flaky. The two failed public help checks ran separately with the live destination enabled.

The following commands describe the final run. The scripts and raw results live under `$HOME/.local/state/frontcomposer-17-31/confirmation`. Preserve them by using a fresh folder for future runs. The solution script used the Release flags above. The browser script built Counter.Web, type-checked and ran each engine with two workers against one Test host. The last three commands ran from the disposable browser workspace while that host was available. The publication command exited 1.

```bash
F="$HOME/.local/state/frontcomposer-17-31/confirmation"
DOTNET_PROCESSOR_COUNT=6 run-with-temp bash "$F/solution.sh"
DOTNET_PROCESSOR_COUNT=3 run-with-temp bash "$F/verify.sh"
PLAYWRIGHT_SKIP_WEBSERVER=1 run-with-temp bash "$F/previous.sh" previous
DOTNET_PROCESSOR_COUNT=4 run-with-temp bash "$F/replay-native.sh"
FC_VERIFY_PUBLISHED_HELP=1 DOTNET_PROCESSOR_COUNT=3 PLAYWRIGHT_SKIP_WEBSERVER=1 run-with-temp bash "$F/two.sh" publication --project firefox --grep 'published HFC1002'
```

### Final artifacts

The final implementation diff covers the 13 changed files in samples, src and tests, including the new host helper. The review documents and the pre-existing submodule difference are excluded. Both served scripts matched the local files. The grid script retained the earlier digest.

| External artifact in confirmation | SHA-256 |
| --- | --- |
| `implementation.patch` | `be2eecf0d24cfe7f866703c4eee7dee8cd3e0f16faceda12ec52e32a3c92d60e` |
| `sources.sha256` | `3dccf83c9232de83d3d82762f8cc6e47c3413b8e7303ee4d79598d0ddada8a0f` |
| Served fc-keyboard.js | `0dad3014e53d8c56fa0018f27c64f3ff6a9cd8b30662183817fff3718e615712` |
| Native Counter.Web.dll | `5814a5cb53439d0181a858252b6e0d5bc3917c379879f7aaaa22d00b7163f858` |
| `native.sha256` | `836ba81b6865fd893922f5fea65d07f760fa59ba54d70efbd867adcc1ce92c5a` |
| `automated.sha256` | `d68ef80ef7280e88f684118c0b59e91e8950c691a1e8a8a4073097e48eb09cb0` |
