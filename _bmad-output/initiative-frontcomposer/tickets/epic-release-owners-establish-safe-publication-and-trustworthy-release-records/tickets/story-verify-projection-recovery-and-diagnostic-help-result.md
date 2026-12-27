---
title: "Metadata keyboard navigation timeouts, recovery and polling"
evidence_for: "17.31"
status: built
interactive: true
review: medium
baseline_revision: "d875d971a2b9b67037b725f4a5e8e21f30a45d0e"
resume_revision: "45e8e6a676494349ec7d8ff816428786074c6e9e"
builds_revision: "6c46e86d4660713d3091757a8eeaebfdf6d234c4"
---

## 27 December 2026 published help

**R3 · F25 resolved.** FrontComposer Documentation supplied the [DocFX source](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4486ef32b385927f674c2fc0e76ed4459dd3ec5a). The Hexalith Pages administrator controls the destination. Hexalith.CiCd owns the [publication procedure and receipt](../../../cicd-46-result.md). The dedicated site serves the root of `main` over HTTPS. Its environment requires owner review, permits only main and disables administrator bypass. The [Pages run](https://github.com/Hexalith/FrontComposer/actions/runs/52083404717) records approval by `jpiquot`. [Deployment 8877928081](https://github.com/Hexalith/FrontComposer/actions/runs/52083404717/job/161045292222) succeeded at 08:47:22 UTC. The procedure changes remain local in CiCd.

| Evidence | Verified result |
| --- | --- |
| Source and publication | DocFX input `4486ef32b385927f674c2fc0e76ed4459dd3ec5a`, [static site](https://github.com/Hexalith/FrontComposer/commit/fd2ebb36e87c59688890e03e12ae2cf8108475d4) `fd2ebb36e87c59688890e03e12ae2cf8108475d4`. Both Firefox sizes passed after deployment at 08:47 UTC. |
| Direct GET at 09:14:47 UTC | [Canonical HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) returned HTTP 200 HTML with zero redirects. The response and deployed HTML both hash to SHA-256 `c0f272e1f8f76568a942959747825c9dcf2528bad17d417f3be144ae4c65f6ff`. |
| Replacement QA | Release Counter.Web from `2f3e33125ac13f794d391e5eaf3915aef389294e`, same Builds v6.24.3 `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`. No changes under `docs` or `tests/e2e` between sources. Node 24.22.1 and Playwright 1.64.1. |
| [Live Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/blob/2f3e33125ac13f794d391e5eaf3915aef389294e/tests/e2e/specs/responsive-accessibility.spec.ts#L1317-L1336) at 09:15 UTC | 320×225 and 1280×900 passed 2/2 without interception, skips or retries. ArrowRight, Tab and Enter opened `https://hexalith.github.io/FrontComposer/diagnostics/HFC1002` unchanged, HTTP 200 at each size. Both titles contained “Unsupported field type”. Both bodies showed HFC1002 and “How To Fix” with a supported projection property type and a custom renderer. |

Run from `tests/e2e` after building the Release host and installing locked dependencies.

```bash
curl -fsSL --max-redirs 0 https://hexalith.github.io/FrontComposer/diagnostics/HFC1002
FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0
```

Posted the proof to [CiCd #46](https://github.com/Hexalith/Hexalith.CiCd/issues/46#issuecomment-8116722411) and [FrontComposer #141](https://github.com/Hexalith/Hexalith.FrontComposer/issues/141#issuecomment-8116722846). Both closed as completed at 09:16 UTC. This supersedes the December 25–26 publication failures. Keep 17.31 in review. F27 remains open for QA to verify real SignalR loss and recovery. Windows, actual zoom and NVDA remain reserved for separately authorized 17.33.

# Story 17.31 · 25 December 2026 (F45 follow-up)

[December 24 replan, step 3](story-review-the-integrated-accessibility-corrections.md#3-metadata-navigation-and-live-help) · [Plan and earlier evidence](story-verify-projection-recovery-and-diagnostic-help-plan.md) · [Prior QA record](../../../review-oi-16-story-17-31.md)

**Built for development review; keep Story 17.32 blocked.** Desktop Metadata keyboard traversal no longer approaches the 60-second test budget across Chromium, Firefox, or WebKit. Recovery, polling, and forced-remount checks pass on all three engines with zero retries against the pinned Builds commit (`6c46e86d4660713d3091757a8eeaebfdf6d234c4`) in isolated workspaces while preserving the local working `references/Hexalith.Builds` checkout (`82ffd849`). Published `HFC1002` help remains HTTP 404 and stays tracked separately under F25 for Documentation.

## Reproduction and root cause (F45)

On unmodified `45e8e6a67` with pinned Builds `6c46e86d4` (`--workers=1 --retries=0`), desktop `1280x900` `D2 Metadata and its diagnostic link stay fully visible in both directions` already spent `23.6s / 29.2s` (Chromium none/active), `41.7s / 33.4s` (Firefox), and `29.9s / 33.7s` (WebKit), and `39.6s / 39.9s` on WebKit at `--workers=2`. Under 4× CDP CPU throttling on desktop Chromium (`red-throttle4-chromium.log`), `forced colors none` reached `56.9s` and `forced colors active` failed with `Test timeout of 60000ms exceeded.`, matching the December 20 and December 24 timeout seam.

Trace and runtime profiling isolated three compounding causes:

1. **Uncached paint audit and O(N²) focus-geometry checks (`tests/e2e/helpers/responsive-accessibility.ts`):** Across 18 `expectKeyboardFocus` calls (3 virtual windows × 6 keys), `readFocusGeometry` spent `5,762.9 ms` (Chromium), `7,999 ms` (Firefox), and `4,553 ms` (WebKit) in JS alone, allocating `13,905` (Chromium) and `12,321` (Firefox/WebKit) `<canvas>`/`getImageData` color parses, walking ancestor `getComputedStyle` chains for all `1,610–1,772` DOM/shadow elements, and running `paintsAbove`/`extraPaint` on border-only elements disjoint from the focused target. `preparePaintAudit` also re-resolved `target` and re-installed `window.__aePaintAudit` 18 times, `expectNoPageOverflow` called `getComputedStyle`/`getBoundingClientRect` before checking `scrollWidth <= clientWidth + 1`, and `captureKeyboardFocus` captured and decoded 18 full-viewport `1280x900` PNGs instead of clipping to `observed.ring ± 4px`.
2. **Repeated table-wide ARIA-name locator scans (`tests/e2e/specs/responsive-accessibility.spec.ts`):** `table.getByRole('row').filter({ has: page.getByRole('gridcell', { name: id, exact: true }) })` recomputed WAI-ARIA accessible names across all visible virtual rows (`28–37` rows × 5 columns) over 100 times per test (`11–17s`).
3. **Redundant row-metric DOM reflow probes (`src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js`):** Focusing body cells and alternating `scroll-margin-block-start` (`FluentDataGrid.razor.js` vs `fc-datagrid.js` `focusin`), plus synchronous add/remove `<style>` probes in `document.head`, triggered `86–118` `measure()` reflow probes per test (only `2` `HandleRowMetricsAsync` deliveries were needed), and every `measure()` scanned all elements in `document.documentElement`.

## Corrections and discriminating controls

- **`src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js:268-323`:** Normalized `style` mutation old/new values to ignore `scroll-margin-block-start`-only writes (failing closed when quotes appear), ignored transient same-batch `<style>` add+remove nodes (`!isConnected`), and replaced full-document `document.documentElement.querySelectorAll('*')` scans in `observeContent()` with one-time document mutation registration plus ancestor shadow-root and container walks.
- **`tests/e2e/helpers/responsive-accessibility.ts:54-57,331-356,433-434,600-613,805-1025,1175-1255,1415`:** Checked `scrollWidth <= clientWidth + 1` first in `expectNoPageOverflow`; installed `window.__aePaintAudit` once per document via `page.evaluate`, added `resetBounds()` and a single `{ willReadFrequently: true }` 1×1 canvas with literal sRGB `parseCache`; memoized per-call styles/rects/related/hidden/focus-chain lookups in `readFocusGeometry` and skipped border-only candidates disjoint from `box`; clipped `captureKeyboardFocus` device screenshots to `observed.ring ± 4px` while checking the exact same 2 px stroke contrast pixels.
- **`tests/e2e/specs/responsive-accessibility.spec.ts:1195-1313,3436-3486`:** Scoped `rowById` to `tbody tr[role="row"]` filtered by `td[role="gridcell"][col-index="1"]` exact ID text and asserted explicit `toHaveRole('link')` and `toHaveAccessibleName('Learn how to customize this field')` checks; added `C2 row metrics ignore scroll-margin-only focus writes and transient style probes while tracking layout changes`.

| Discriminating control | Before fix | After fix |
| --- | --- | --- |
| 4× CPU-throttled desktop Chromium D2 Metadata (`none` / `active`, 60s timeout) | `56.9s` pass / **TIMEOUT >60s fail** (`red-throttle4-chromium.log`) | **24.9s / 23.5s, 2/2 passed** (`closing-throttle4-chromium.log`) |
| `C2 row metrics ignore scroll-margin-only focus writes...` on unmodified vs fixed `fc-datagrid.js` | **Failed** (`Expected: 2, Received: 3`, `ctrl-c2-red.log`) | **Passed 3/3 engines** (`final-c2-{chromium,firefox,webkit}.log`) |
| Low-contrast `#e6e6e6` focus outline injected on `td.fc-col-unsupported` (clipped screenshot) | — | **Rejected (exit 1)** in `checkKeyboardContrast` (`closing-low-contrast.log`) |
| Desktop Chromium `1280x900` none profile (`dg.measures` / `rfgTotalMs` / canvas misses) | `86` / `5,762.9 ms` / `13,905` (`probe-chromium.log`) | `38` / `711.5 ms` / `7` (`after-profile-chromium.log`) |

## Three-engine verification results

All runs executed against `45e8e6a67` + final 3-file overlay and pinned Builds `6c46e86d4` with `.NET SDK 11.0.101`, `Node 24.22.1`, `npm 11.19.1`, `Playwright 1.64.1`, `CI=true`, `Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000`, and `--retries=0`.

| Suite | Chromium | Firefox | WebKit |
| --- | --- | --- | --- |
| `D2 Metadata` (`--workers=1`, 9 cases/engine) | 9/9 passed (`34.6s`; desktop `7.5s` / `9.0s`, was `23.6s` / `29.2s`) | 9/9 passed (`50.3s`; desktop `10.7s` / `11.4s`, was `41.7s` / `33.4s`) | 9/9 passed (`45.5s`; desktop `10.5s` / `10.2s`, was `29.9s` / `33.7s`) |
| Desktop `D2 Metadata` concurrent (`--workers=2`, 2 cases/engine) | 2/2 passed (`10.7s` / `10.7s`, was `23.1s` / `23.2s`) | 2/2 passed (`12.3s` / `12.5s`, was `22.9s` / `23.1s`) | 2/2 passed (`13.2s` / `13.4s`, was `39.6s` / `39.9s`) |
| `C2` row metrics, `D1`/`D2` layout & focus-geometry controls (`--workers=1`, 14 cases/engine) | 14/14 passed (`17.8s`) | 14/14 passed (`28.3s`) | 14/14 passed (`22.4s`) |
| Recovery, polling, offline, co-mounted scroll & Disconnected (`--workers=1`, 19 cases/engine) | 19/19 passed (`1.4m`) | 19/19 passed (`1.7m`) | 19/19 passed (`1.6m`) |
| Sibling `responsive-accessibility.ts` callers (`destructive`, `in-flight`, `deadline`, `C2`/`C3`/`B1`/`B2`/`G01-04`, `accessibility-state-matrix`) | 54/54 passed (`2.7m`, `closing-siblings-chromium.log`) | Deferred to 17.32 step 4 matrix | Deferred to 17.32 step 4 matrix |

Release builds of `samples/Counter/Counter.Web/Counter.Web.csproj` and `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` succeeded with 0 warnings and 0 errors. `Hexalith.FrontComposer.Shell.Tests` (`*GeneratedProjectionAnnouncementTests`, `*ProjectionFallbackPollingDriverTests`, `*ProjectionSubscriptionServiceTests`) passed `166/166` (0 errors, 0 failed, 0 skipped). In `tests/e2e`, `npm ci`, `npm audit --json` (0 vulnerabilities), and `npm run typecheck` exited 0.

## F25 · Published HFC1002 help (tracked separately)

- **Date checked:** `2026-12-25`
- **Failing URL:** `https://hexalith.github.io/FrontComposer/diagnostics/HFC1002`
- **Direct HTTP probe (`curl --location`):** HTTP `404`, `0` redirects, final URL `https://hexalith.github.io/FrontComposer/diagnostics/HFC1002`, title `Site not found · GitHub Pages`, response SHA-256 `70d613e3acfba24fd2876fcbacaf639e1e111ef4d54baf70761c47673f37d6a3`.
- **Unintercepted Playwright Firefox check (`FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0`):** Failed `2/2` (`320x225` and `1280x900`), receiving HTTP 404 and body `"404 · There isn't a GitHub Pages site here."` without `HFC1002` or `"How To Fix"` guidance (`f25-published-firefox.log`).
- **Owner and tracked dependency:** FrontComposer documentation owner for DocFX / GitHub Pages retains the open dependency already tracked at [deferred-work.md](../../../deferred-work.md#L9715) and [deferred-work.md](../../../deferred-work.md#L9790) (local article exists at [docs/diagnostics/HFC1002.md](../../../../../docs/diagnostics/HFC1002.md)).
- **Post-publication recheck:** After Documentation confirms deployment, re-run `FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0` and verify HTTP 200, canonical URL, title `"Unsupported field type"`, `HFC1002`, and `"How To Fix"` guidance covering a supported projection property type and a custom renderer, plus native keyboard checks at both zooms.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| R3 · Retry removes itself while focused | `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor:354`, `tests/e2e/specs/projection-command-announcements.spec.ts:847` | `final-recovery-{chromium,firefox,webkit}` (`projection recovery at 1280x900/320x225 keeps focus`) | Passed 6/6 across all 3 engines (heading focus, Tab → Columns → Counter name, AM-01/30/03 once). |
| R3 · Late keyboard move before Retry removal | `tests/e2e/specs/projection-command-announcements.spec.ts:847` | `final-recovery-{chromium,firefox,webkit}` (`preserves a late move`) | Passed 6/6 across all 3 engines (Columns retained, Tab → Counter name, no replay). |
| R3 · Eligible AM-03 settled once | `tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedProjectionAnnouncementTests.cs`, `tests/e2e/specs/speech-transitions.spec.ts:166` | `full-shell-tests` (`*GeneratedProjectionAnnouncementTests`), `final-recovery-*` (`AM-08 and AM-09`, `browser offline preserves`) | Shell tests passed 166/166 (includes 249/250 ms boundaries); browser AM-08/09 and offline passed 6/6 across all 3 engines. |
| R4 · Per-epoch status ownership & Disconnected focus | `tests/e2e/specs/speech-transitions.spec.ts:289`, `tests/e2e/specs/responsive-accessibility.spec.ts:1361` | `final-recovery-{chromium,firefox,webkit}` (`AM-04 publishes`, `Tab from Reconnecting`) | Passed 18/18 across all 3 engines (2 AM-04, 1 shared AM-05/AM-32/AM-07 per epoch; Disconnected ring + onward Tab at 320 & 1280 in both color modes). |
| R4 · Fallback disabled vs default 15 s tick | `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/ProjectionConnection/ProjectionFallbackPollingDriverTests.cs`, `tests/e2e/specs/speech-transitions.spec.ts:263,289` | `full-shell-tests` (`*ProjectionFallbackPollingDriverTests`, `*ProjectionSubscriptionServiceTests`), `final-recovery-*` (`the default timing checks reject`, `projection fallback disabled/default`) | Shell tests passed 166/166; negative early-tick/early-expiry controls and both polling profiles (zero and 15 s tick + 3 s recovery) passed 9/9 across all 3 engines. |
| R3 · Metadata target, ring, virtual windows, remount & popup (F45) | `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js:268-323`, `tests/e2e/helpers/responsive-accessibility.ts:54-57,331-356,600-613,805-1025,1175-1255`, `tests/e2e/specs/responsive-accessibility.spec.ts:1195-1313,3436-3486` | `final-metadata-{chromium,firefox,webkit}` (`--workers=1`), `final-w2-metadata-*` (`--workers=2`), `final-c2-*`, `closing-throttle4-chromium`, `closing-low-contrast`, `closing-siblings-chromium` | Passed 27/27 (`1w`), 6/6 (`2w`), 42/42 (`C2`), 2/2 (`4x` throttled Chromium), 54/54 sibling callers; low-contrast control rejected as expected; intercepted HFC1002 popup opened by keyboard in all windows and after forced remount. |
| R3 · Published HFC1002 content (F25) | `docs/diagnostics/HFC1002.md` (local source only; live GitHub Pages owned by Documentation) | `curl --location https://hexalith.github.io/FrontComposer/diagnostics/HFC1002`, `f25-published-firefox` | [Resolved December 27](#27-december-2026-published-help) after the December 25 HTTP 404 at both `320x225` and `1280x900`; tracked at `deferred-work.md#L9715` and `#L9790`. |
| R4 · Live non-simulated transport loss & recovery (F27) | Controlled specimen transitions only | Not executed here | **NOT VERIFIED** (QA scope limit retained under F27; simulated transitions labeled separately). |
| Native Windows Firefox/NVDA 100%/400%, full 8-module .NET Release lane & full 17.32 matrix | Downstream Story 17.32 step 4 and Story 17.33 | Not executed here | **NOT VERIFIED** (reserved for 17.32 integrated verification and separately authorized 17.33 native replay). |

## Reproduction commands and evidence

External evidence root (outside Git): `/home/administrator/.local/state/fc-1731-f45-45e8e6a67-20261225-210330/` (`revisions.txt`, `commands`, `exits`, `hfc1002/curl.html`, `f25-published-firefox.log`, `red-throttle4-chromium.log`, `ctrl-c2-red.log`, `final-metadata-*.log`, `final-c2-*.log`, `final-recovery-*.log`, `final-w2-metadata-*.log`, `closing-*.log`, `full-shell-tests.log`). Every build and browser run executed inside a `run-with-temp` isolated checkout of `45e8e6a676494349ec7d8ff816428786074c6e9e` with `references/Hexalith.Builds` detached at its committed gitlink `6c46e86d4660713d3091757a8eeaebfdf6d234c4`. The local working checkout `references/Hexalith.Builds` (`82ffd849`) remained untouched.

```bash
export DiffEngine_Disabled=true MSBUILDDISABLENODEREUSE=1 DOTNET_PROCESSOR_COUNT=4
dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release -m:1
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1
dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll \
  -class '*GeneratedProjectionAnnouncementTests' -class '*ProjectionFallbackPollingDriverTests' -class '*ProjectionSubscriptionServiceTests'
# From tests/e2e under Node 24.22.1 with CI=true ASPNETCORE_ENVIRONMENT=Test Hexalith__FrontComposer__Specimens__Enabled=true Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000:
npm ci && npm audit --json && npm run typecheck
for eng in chromium firefox webkit; do
  npx playwright test specs/responsive-accessibility.spec.ts --grep 'D2 Metadata' "--project=$eng" --workers=1 --retries=0
  npx playwright test specs/responsive-accessibility.spec.ts --grep 'C2 row metrics|stale grid disposal|row metrics preserve|real generated compact rows|D1 desktop|D2 phone|keyboard scroll guard|C2 (pseudo|border|shadow)-only|C2 native popover|shadow-root scroll labels' "--project=$eng" --workers=1 --retries=0
  npx playwright test specs/projection-command-announcements.spec.ts specs/speech-transitions.spec.ts specs/responsive-accessibility.spec.ts \
    --grep 'browser offline preserves|projection recovery at|co-mounted same-key grids|rendered second grid|old scroll cleanup|browser stale|AM-08 and AM-09|the default timing checks reject|AM-04 publishes|Tab from Reconnecting' \
    "--project=$eng" --workers=1 --retries=0
  npx playwright test specs/responsive-accessibility.spec.ts --grep '1280x900.*D2 Metadata and its diagnostic link' "--project=$eng" --workers=2 --retries=0
done
```

| Final artifact | SHA-256 |
| --- | --- |
| `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js` | `c8a3bb02de820b1b2ce97e6daa0bca0b4fdd7ab6015a0792fd823b02910ac0e5` |
| `tests/e2e/helpers/responsive-accessibility.ts` | `18a32d4aa41452e8e772bd5eebeea8b037fd42c75e2794726c9de34b5098073f` |
| `tests/e2e/specs/responsive-accessibility.spec.ts` | `7dba941d56fff323220ce7f66ceb99694f933c09ef8720533e268b0ab93d7a8d` |
| `final-sources.sha256` | `36323ff4b44e38b15f9aacc928b65d3ca5f4fabd2d25b08a6cdbd0140acdc537` |
| `final-implementation.patch` | `2170e55b8be4e47d4ffa86d233dc1e9d30ee3048627fabfc1bc43e0566b46832` |

## Review

Independent medium two-pass review (fresh read-only subagent on the session model, default fallback — no external review target specified) inspected all three changed files, six affected callers, repo rules, and external verification logs. Verdict: **PASS** (0 code or contract defects, 0 rejected findings). Two `Cannot verify from diff` coverage items (sibling `responsive-accessibility.ts` callers and post-final-edit 4× throttled Chromium check) were closed immediately afterward (`closing-siblings-chromium` 54/54, `closing-throttle4-chromium` 2/2 in `24.9s`/`23.5s`, `closing-low-contrast` exit 1).

## Handoff on 25 December 2026

Keep **Story 17.32 blocked** and hold Story 17.33. Next step is Story 17.32 integrated verification (December 24 replan step 4) and owner evidence collection (step 5), including Documentation publication and unintercepted recheck of F25 (`HFC1002`) and QA live transport verification (F27). OI-16 stays open for Story 17.25; Story 17.16 readiness remains pending.
