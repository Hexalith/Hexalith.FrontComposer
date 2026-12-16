---
title: 'Show Terminal Projection Disconnection Truthfully'
type: bugfix
ticket: 18
created: '2026-12-14'
status: done
baseline_revision: 'e4032a45fefe381cd90bd9dc38ac2c5443d1b27a'
route: oneshot
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md
  - _bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Traces:** R4, FR-12, NFR-8, SM-8, SS-50, AM-32, OI-16.

The projection connection banner currently promises polling after terminal SignalR close even when the polling interval is zero. In that state, users should see localized “Live updates are unavailable.” while existing data and supported manual refresh remain usable.

When the terminal state becomes visible, the projection connection surface emits the localized AM-32 message through its polite status channel once per connection epoch. Repeated close notifications and renders produce no additional AM-32 announcement for that epoch. Terminal disconnection with interval zero produces zero background fallback polls and zero automatic hub restarts.

Record focused evidence for UX and QA to verify on the candidate before Story 17.16 evaluates OI-16.

</frozen-after-approval>

## Implementation Notes

The change fits the direct route because the existing component, announcement coordinator, epoch, and transport gates already provide the required seams.

- In `src/Hexalith.FrontComposer.Shell/Components/EventStore/FcProjectionConnectionStatus.razor` and its code-behind, use the existing options monitor to distinguish terminal disconnection from positive-interval fallback. Localize both visible and polite copy through the existing neutral and French `FcShellResources*.resx`.
- Use the existing surface and connection epoch with the announcement coordinator. Prevent the browser-online path and native fallback replay metadata from repeating AM-32. If browser offline takes display precedence, allow the terminal message to speak once when the terminal state can first be presented. Skip browser-online automatic reconciliation during this terminal state because the reconciliation scheduler has its own read path. Keep AM-05/AM-06, offline status, and positive-interval recovery behavior.
- Add a bUnit regression in the existing `FcProjectionConnectionStatusTests.cs` for the real polite channel, changed close notification, rerender, browser return and a new connection epoch. The status banner is mounted beside projection child content in `FrontComposerShell.razor`; keep the generated page, cached results and retry wiring available.
- Strengthen the existing terminal transport test in `ProjectionSubscriptionServiceTests.cs` using the real state publisher and fake time so the same close verifies both zero fallback polls and zero restarts.

- The native connectivity watcher uses the terminal epoch on the mounted banner to deliver AM-32 if browser offline masked the server publication. It remembers the epoch after publishing so later browser-online events leave it silent.

## Plan Change Log

## Review Triage Log

- Medium, patched. Browser-native offline can precede its .NET callback. The terminal epoch and localized copy now let the existing browser watcher deliver the first available presentation, and the Chromium regression drives a masked server update, a repeated browser return and a new connection epoch.
- False for the reported duplicate on rerender. Changing Counter layouts disposes a shell and mounts a separate announcement surface. The same mounted projection surface retains one delivery for the epoch through repeated snapshots and rerenders.
- Medium, deferred. The pre-existing options monitor asymmetry can leave connection copy stale when fallback polling changes after the hub has closed. Added the runtime option-change follow-up to [deferred work](../../../deferred-work.md).
- Low, rejected. Fake time advances the test clock but imposes no scheduler drain. The separate polling-driver test uses a wall-clock observation window to check zero scheduler calls. Hub restart counts are checked after both close callbacks finish.
- Medium, evidence clarified. The generated-view test checks the actual Retry control and operator-initiated action, then applies a simulated successful result through the real reducers. Candidate CI and named UX/QA verification remain pending for OI-16.

- Medium, patched. After the server handled a browser-offline event, the terminal banner was removed from the DOM. Native online could publish AM-32 while the .NET callback was still pending and leave sighted readers without the SS-50 banner. The browser now restores the mounted terminal banner and announces through the existing polite node. The bUnit and browser regressions cover the server markup and native presentation, respectively.
- Candidate evidence, open. Named UX and QA verification remains pending for the OI-16 projection checks. Local results and hosted run links are recorded below with their source identities.
- Medium, deferred to Hexalith.CiCd. The nightly qualification caller supplies empty parameter objects and no control-pointer environment mapping. Once segment workers succeed, the aggregate pointer validation would reject the empty run ID. The [last scheduled aggregate job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49354059586/job/152050936241) failed earlier because the mutation segment workers failed.

## Verification

Focused Release and Chromium verification passed on implementation commit `1c637e4a957ed7f6605682a19b432e79d33363b6` in a disposable checkout. The build used .NET SDK 11.0.100 and completed with zero warnings and errors.

```bash
run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --disable-build-servers -m:1
assembly=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
run-with-temp env DiffEngine_Disabled=true dotnet "$assembly" -class Hexalith.FrontComposer.Shell.Tests.Components.EventStore.FcProjectionConnectionStatusTests -noColor
run-with-temp env DiffEngine_Disabled=true dotnet "$assembly" -method '*Closed_WithFallbackDisabled_DoesNotRestart' -method '*Driver_DoesNotRun_WhenIntervalIsZero' -method '*PrimaryRetrySuccessThroughGeneratedReducersClearsFailureAndSpeaksLoadedOnce' -noColor
```

With the same revision of Counter.Web running in the Test environment at `BASE_URL`, the browser command ran from `tests/e2e` with Node 24.22.1 and the locked Playwright 1.64.1 installation.

```bash
run-with-temp env PLAYWRIGHT_SKIP_WEBSERVER=1 npx playwright test specs/projection-command-announcements.spec.ts --project=chromium --grep 'browser status restores unchanged|server revision adopts|initial offline watcher' --reporter=list --workers=1
```

- Connection status suite, 32 passed and 0 failed. Both English and French use the same visible and polite terminal copy. Repeated close, rerender and browser return preserve the one-announcement count, and a new connection epoch can announce again.
- Transport, polling and generated-view retry filters, 4 passed and 0 failed. Terminal close with fallback disabled leaves the hub at its original start count and produces zero fallback scheduler calls. The generated view keeps the grid available, dispatches an operator retry, and displays the successful result supplied to its reducers.
- Chromium, 3 passed and 0 failed. Coverage includes native offline masking before the first terminal presentation, silence on a later return within that epoch, and delivery in a new epoch.
- Builds v6.17.5 commitlint CLI 21.3.0 accepted the implementation message with zero problems and warnings. The e2e setup reported one critical audit finding in its existing npm lockfile.
- Hosted candidate CI and named UX/QA verification are pending for the OI-16 UX evidence review under PRD §7.

### December 15 review verification

A disposable checkout of `a0b21bc91b7b6192b875c2fc9675976b3388a276` used its tracked Builds revision `acefd8f54695ad722e0a339881a90906c9dc173d`. The unmodified checkout passed 36 .NET tests and 3 Chromium tests using the commands above. The review patch was then copied into a fresh checkout of the same revision. The four-file product and test diff had SHA-256 `1b8d44ceb39fe97d515e1b6e78f8cf562bdfbaae541e72d824126ab9716e1f3f`.

- The Release build and both .NET commands above passed with zero warnings and errors, 32 connection-status tests and 4 transport, polling and generated-view retry tests. The status tests verify the localized terminal banner is mounted and hidden during native offline precedence, and that a new connection epoch can announce once on browser return.
- Chromium passed 4 tests with 0 failures against Counter.Web in the Test environment. The browser test verifies the terminal banner and polite announcement return even while the server callback has yet to complete. The cached-row test also verifies that the operator can refresh manually after a browser outage.
- `npm ci` completed and reported one existing critical audit finding in the e2e dependencies.
- The [hosted CI run for the base revision](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49472880994) covers the committed base. Hosted CI for the review patch and named UX/QA verification remain pending for OI-16.

```bash
run-with-temp env PLAYWRIGHT_SKIP_WEBSERVER=1 npx playwright test specs/projection-command-announcements.spec.ts --project=chromium --grep 'browser status restores unchanged|server revision adopts|initial offline watcher|browser offline preserves cached rows' --reporter=list --workers=1
```

The Builds v6.18.1 commitlint configuration and pinned CLI 21.3.0 accepted the review commit message with zero problems and warnings.

## OI-16 Acceptance Review (2026-12-16)

Candidate `7dab8a2c175146c842087cbbae22cdb91eda4639` was tested in a clean detached checkout under `run-with-temp`, with root submodules at their recorded revisions. The Release Shell and Counter.Web builds completed with zero warnings and errors using .NET SDK 11.0.100. Local Chromium used the Counter.Web Test host, Node 24.22.1 and Playwright 1.64.1. [Hosted CI run 49529253197](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49529253197) succeeded on the same SHA. Each hosted browser report (Chromium, Firefox and WebKit) recorded all four matching cases passing on the first attempt.

| Contract | Focused result |
| --- | --- |
| SS-50 | Passed. Terminal disconnection with fallback off shows the localized “Live updates are unavailable.” banner in English and French. The cached Counter rows stay readable during browser offline and return. The browser fixture records one operator-initiated read and clears the stale notice after its result arrives. The generated view also exposes Retry under terminal disconnection, dispatches an operator-initiated request and displays a simulated successful result through the real reducers. |
| FR-12 / SM-8 | Passed. With `ProjectionFallbackPollingIntervalSeconds=0`, two terminal-close callbacks leave the fake hub at its single initial start with zero restarts or rejoins. The driver and scheduler checks observe zero fallback polls. |
| AM-32 | Passed. The polite status channel publishes the terminal copy once per connection epoch. Repeated close, re-render, browser return and fallback off/on/off within the same epoch produce zero extra terminal announcements. Browser offline takes precedence, browser return presents the latest polling mode, and a new connection epoch can announce once again. The browser replay drives the real connectivity module with controlled server markup. |

**UX decision (Codex, UX reviewer) — Accept** SS-50 and AM-32 for this candidate based on the banner, cached reading, manual refresh and polite status channel behavior. The announcement evidence is from the live region and coordinator.

**QA decision (Codex, QA reviewer) — Pass.** Local Shell checks passed 99/99 (94 status and announcement coordinator, 5 transport, polling and generated-view Retry). Chromium passed 4/4. Both lanes had zero failures or skips. The transport counters use a fake hub and controlled time.

The UX and QA decisions above supply evidence for Story 17.16 (Final Product Readiness). The Product Owner decision is recorded below.

```bash
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --disable-build-servers -m:1
assembly=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
DiffEngine_Disabled=true dotnet "$assembly" -class '*FcProjectionConnectionStatusTests' -class '*SurfaceAnnouncementCoordinatorTests' -noColor
DiffEngine_Disabled=true dotnet "$assembly" \
  -method '*Closed_WithFallbackDisabled_DoesNotRestart' -method '*Driver_DoesNotRun_WhenIntervalIsZero' \
  -method '*PrimaryRetrySuccessThroughGeneratedReducersClearsFailureAndSpeaksLoadedOnce' \
  -method '*TriggerFallbackOnce_DoesNotPoll_WhenConnectedOrDisabled' -noColor

dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release --disable-build-servers -m:1
cd tests/e2e
PLAYWRIGHT_SKIP_WEBSERVER=1 BASE_URL=http://127.0.0.1:5187 npx --no-install playwright test \
  specs/projection-command-announcements.spec.ts --project=chromium \
  --grep 'browser status restores unchanged|server revision adopts|initial offline watcher|browser offline preserves cached rows' \
  --reporter=list --workers=1
```

## Product Owner Decision (2026-12-16)

- Decision: The requesting Product Owner accepted Story 17.18 for SS-50 (terminal disconnection with fallback polling disabled) and AM-32 (one polite announcement per connection epoch) on candidate `7dab8a2c175146c842087cbbae22cdb91eda4639` based on the December 16 UX and QA evidence and [hosted CI run 49529253197](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49529253197).
- Story 17.16 (Final Product Readiness) stays open pending its remaining readiness gates.
