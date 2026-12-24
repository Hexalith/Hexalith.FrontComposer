---
title: "Local corrections from the integrated accessibility review"
ticket: "17.32"
status: in-progress
interactive: true
review: medium
baseline_revision: "8d465f30b33fe77e21a8948b430c13735efa2045"
---

## 24 December 2026 verification in progress

The current review covers `e7d4a571d12a365a9958be99a9ce54ae97ee7386` and Builds `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. Hold 17.33. Dependency checks and independent probes led to another correction pass for 17.26, 17.28 and 17.29. The earlier observations below retain their original scope.

## Previous patch pass

The patch pass starts from main at the revision above. Validation uses the pinned Builds revision `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. The earlier review and plan identify a separate frozen pair. The hold on 17.33 remains in effect.
This record covers the 27 requested patch items only. An external sync created `e25ffe0941f9ae0f61b26af888024f6e58dbeca6` during verification. The local review fixes follow that commit. No staging, commits, pushes or submodule changes were performed in the shared repository by this patch pass. The original review remains a record of its own candidate.

## Verification & AC Proof

These are local results. Each row points to the implementation or test and the discriminating observation. The focused runs overlap each other and the wider suites.

| ID | Implementation | Executed test | Observed result |
|---|---|---|---|
| F43 | speech-transitions.spec.ts:286 | AM-04, both polling profiles | Both failed Chromium expiry under the inherited 30 s setting. All engines passed with the dedicated 3 s host and separate 30 s visual host. |
| F1 | RazorEmitter.cs:1406 | PagedFilteredZero, remount theory | The second filter now writes a second message after reset and remount. Equivalent inputs stay silent. |
| F2 | RazorEmitter.cs:2340 | GeneratedProvider_ChangingOffsetTotal | Offset 50 changing 101 to 0 previously spoke without Reset. Both now agree. Primary zero and unchanged 101 passed. |
| F3 | ProjectionRoleBodyEmitter.cs:537 | ExpandedRow_MatchingPageEvicted and ExpandedRow_OtherOffsetUnsettled | Eleven real provider reads evicted a matching row. No exclusion claim follows. A known row keeps detail while the next offset waits or fails. |
| F4 | LoadedPageReducers.cs:315 | UnfilteredRequest_ClampsTakeAndReportedTotalToMaxUnfilteredItems and filter-announcements | A 10,001 source no longer offers “all 10000”. Exact 10,000 and capped 10,001 take different paths. |
| F5 | fc-focus.js:765 | Same-key Reset and Clear with remount | Both initially focused row A. Both recover in initiating grid B. |
| F6 | FcFilterResetButton.razor.cs:57 | Later-focus and disposal controls | Neither action steals later focus. Delayed Reset used to dispatch after disposal even on JS failure. Both disposal regressions now pass. |
| F12 | RazorEmitter.cs:2345 | PendingAndFailedPagedFilterRequests | Registration, pending read and failure stay silent for no-match. Successful retry writes once. |
| F14 | RazorEmitter.cs:2366 | RestoredSearch_BeforeFirstResult | Null data no longer offers Reset. |
| F15 | ProjectionRoleBodyEmitter.cs:537 | LocalBadgeGrid_ZeroMatches and local eviction | The local detail survives cache eviction. A real background read with no previous request no longer suppresses local empty feedback or substitutes its count. |
| F16 | RazorEmitter.cs:2848 | CounterProjectionView_Level4Replacement | Cards, detail and lifecycle use the same supplied rows, including empty and reset. |
| F17 | RazorEmitter.cs:2945 | SearchAndStatusZeroResults and OffsetRead_CapCrossing | Removed competing seed labels. Crossing 10,001 and 9,999 at another offset in either direction now leaves one count source and no repeated cap speech. |
| F18 | ProjectionFallbackRefreshScheduler.cs:925 | FluxorComparisonReports304Restoration | The scheduler now preserves actual search classification. Restored search, whitespace and absent search passed. |
| F19 | RazorEmitter.cs:2803 | Keyboard Reset on the specimen | Previously showed the seed when the subscriber was removed. Now returns FC-AE-PAGE from the loader without that subscriber. |
| F20 | fc-focus.js and filter-announcements.spec.ts | Clear after deletion | Missing-row heading receives visible focus and Tab reaches the expected control in a browser DOM fixture. |
| F21 | filter-announcements.spec.ts:94 | Keyboard Clear at 320 and 1280 px | FC-1000 then Neutral projection at 320. Collapse details for FC-1000 then FC-1001 at 1280. Six extra Firefox 320 px repeats passed. |
| F22 | GeneratedProjectionAnnouncementTests.cs:2616 | PendingAndFailedPagedFilterRequests | A subscription before filtering caught the early write. Retry now produces the sole eligible no-match write. |
| F23 | CounterStoryVerificationTests.cs | Level4Replacement with retained seed | Exposed stale Detail at zero. Verified empty cards and detail plus restored contents and lifecycle. |
| F24 | StatusOverviewAnnouncementTests.cs:166 | PersistedExpansionMounted | Positive behavior already held. Removing trim in a disposable emitter lost the group. Padded and normalized replays now check group and message history. |
| F28 | announcement-observers.ts | Inserted nested alert under a muted branch | All engines initially missed the alert. All 63 observer cases passed after the change. |
| F40 | sidebar-responsive.spec.ts:424 | Incidental Shift and repeated Enter | WebKit reproduced premature activation. All six cases verified readiness, exact key target, destination, heading and Tab. |
| F41 | speech-transitions.spec.ts:185 | Delayed poll, recovery and 1 s controls | Delays of 15,400 and 3,100 ms exposed transient sampling. All nine timing cases passed by recording reads, paint and removal at source. Kept the real 15 s fallback tick. |
| F42 | FcCommandPaletteTests.cs:484 | ZeroResults_NewQuerySupersedesPendingStatusAndGetsItsOwnTrailingWindow | A 100 ms renderer hold reproduced completion 2 in the third pending query. Same control passed after the change, with ordered writes and both 249/250 ms checks. |
| F44 | projection-command-announcements.spec.ts:973 | Held rejection in both media modes | Eight seconds of added delay reproduced lost Start over and then exposed AM-17. All six cases now check AM-17, release after focus checks and recover to View active command. Only the held stub uses the product pending deadline. Separate 17 s expiry proofs remain. |
| F45 | responsive-accessibility.spec.ts:1205 | Metadata traversal and forced remount | Firefox reproduced the ArrowRight miss. Chromium's historical popup timeout did not recur. Three forced remounts passed with keyboard activation and locally intercepted help. Three desktop screenshot/evaluation timeouts passed on isolated replay. Published help remains separate. |
| F46 | projection-command-announcements.spec.ts:413 | Co-mounted scroll dispatch | A 40 ms delay reproduced a second pre-disposal call. Controlling the 33 ms window verifies cancellation and isolation in all engines. |
| F47 | Release solution | Two parallel modules with coverage | See concurrent results below. Keep the original CLI abort, migration, mutation, logging and palette failures with their owners. |

## Local runs

Ubuntu 26.04 WSL2 x64, SDK 11.0.101, Node 24.22.1, Playwright 1.64.1. Disposable copies under `run-with-temp` use the repository's pinned Builds revision unless identified as comparison only. Logs and helper commands are in the local directory `~/.local/state/fc-patches-1732-8d465f30b`. Earlier sealed records were read only.

- The focused Release runs used `DiffEngine_Disabled=true`, `dotnet build <project> -c Release -m:1` and direct invocation of the built test DLL with xUnit selectors. After the final count fixes, 150/150 Shell generated-view tests, 126/126 SourceTools tests and 14/14 Reset and API tests passed. Earlier five-class Shell coverage passed 250/250 with 12 overlapping method cases. The new cases brought the test identifier count from 3,854 to 3,860. The Contracts seal did not change.
- With `classname=Hexalith.FrontComposer.Shell.Tests.Generated`, the generated-view selectors were `-class "$classname.GeneratedProjectionAnnouncementTests" -class "$classname.CounterStoryVerificationTests" -class "$classname.StatusOverviewAnnouncementTests"`. The generator selectors used `classname=Hexalith.FrontComposer.SourceTools.Tests.Emitters` and `-class "$classname.RazorEmitter*" -class "$classname.RoleSpecificProjections.RoleSpecificProjectionApprovalTests"`.
- In `tests/e2e`, `npm ci`, `npm run typecheck` and `npx playwright test specs/filter-announcements.spec.ts --workers=2 --retries=0` passed. A disposable delayed-worker replay added 15,400 ms after disconnect, 3,100 ms after recovery and 8,000 ms after View active command. Chromium initially failed 4/4. The revised checks passed 23/24 across engines, including nine timing and nine visual cases. WebKit reached terminal expiry while holding rejection. Isolating that case on the normal product deadline gave 6/6 in a repeat with the same delay. These passes overlap. No timeout or artifact budget was increased.
- `npm audit --json` reported one critical E2E development dependency, cross-spawn. The legacy audit passed. `python3 eng/dependency_graph.py --root . validate --commit 8d465f30b33fe77e21a8948b430c13735efa2045` returned 1 with “consumer projection root source selectors changed”. In an uncommitted copy `python3 references/Hexalith.Builds/check.py` required committed inputs. On clean 8d465f30b the same command exited 2 with 392/393 CLI tests passing. PowerShell timed out at 30 seconds in the unknown-guide-mode migration case.

## Concurrent Release results

The [earlier parallel failures](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) remain with the CLI, governance, telemetry and palette owners. That run reported 9,310 passes and ten failures. CLI aborted with exit 134 after 295/393, leaving 98 unexecuted. Migration and seven mutation metadata checks encountered child process and runtime startup problems. Correlation logging measured 5,024 B against 4,096 B. The palette saw completion 2 during the third query. The earlier serial replay cannot establish the concurrent cause.

```bash
export DiffEngine_Disabled=true DOTNET_PROCESSOR_COUNT=3 MSBUILDDISABLENODEREUSE=1
dotnet test Hexalith.FrontComposer.slnx --configuration Release --max-parallel-test-modules 2 \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
```

All three runs completed all eight modules with eight TRX files and eight Cobertura files each. All exited 2. None reproduced the historical CLI abort, migration, mutation, logging or palette failures. All 393 CLI cases ran in each. Three runs do not establish the cause of the earlier failures or guarantee stability.

- Before the follow-up fixes, 9,426 passed, two failed and zero skipped. In the package boundary check, the temporary source path ending in `/fc` also matched the sibling directory prefix `/fc-testing-consumer-`. The second run used `/FrontComposerSource` with the original assertions. All 208 Testing cases then passed.
- After the fixes, 9,434 passed, one failed and zero skipped. All 2,155 SourceTools cases passed. The sole failure in Shell (5,091 of 5,092 passed) also occurred in the first run. `ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` expected EventStore Aspire 7.5.1 from the pinned Builds catalog and found 7.4.0. The dependency owner needs to reconcile the pair. A comparison using the earlier local Builds checkout `27a6f6b1123fdc961388b149a0145ffa406a9f97` in a disposable copy passed that method and `AnalyzerPolicy_IdentifierInventory_MatchesSeal` (2/2). No dependency or gate changed.
- The final rerun included the two additional live-cap cases. It recorded 9,436 passed, one failed and zero skipped in 40 min 6 s. The same catalog mismatch was the only failure. All 393 CLI, 208 Testing and 2,155 SourceTools tests passed. Shell passed 5,093 of 5,094. F47 has three concurrent observations without recurrence of the earlier failures. The solution remains red.

## Browser runs

Run each engine from `tests/e2e` with the browser action's Test environment. Each disposable copy has its own server. The copies use port-only changes to the host command and `BASE_URL` to avoid collisions. The final Chromium, Firefox and WebKit ports are 5376, 5374 and 5375. No shared configuration changed.

```bash
export CI=true ASPNETCORE_ENVIRONMENT=Test Hexalith__FrontComposer__Specimens__Enabled=true
export Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000
export FC_A11Y_EVIDENCE_RUN_ID="local-1732-${stamp}-linux-$ENGINE" FC_A11Y_EVIDENCE_ENGINE="$ENGINE"
npm ci
npm run typecheck
node --test scripts/owned-process.test.mjs scripts/expand-in-row.test.mjs scripts/run-epic9-live-proof.test.mjs
npm run test:fc-nip
npm run test:settings-persistence-storage-key
npx playwright test "--project=$ENGINE" --workers 2
node --test scripts/a11y-state-evidence.test.mjs
npm run validate:a11y-artifacts
npm run validate:visual-governance
```

The Chromium legacy checks in `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd` used `npm ci`, `npm run test:runner` and `npm run story2.2:e2e`.

Each initial engine passed typecheck, 55 Node helper checks, four FC-NIP checks, one settings storage check, 32 evidence checks and visual governance. The six legacy runner checks and live contract passed. Each Playwright run selected 830 tests with the original platform and live-environment skips. The table separates first-attempt passes and cases recovered on retry. Retry counts include failed retries. The runs overlap.

| Run | Engine | First pass | Recovered | Failed | Skipped | Retries | Artifact validation |
|---|---|---:|---:|---:|---:|---:|---|
| Initial | Chromium | 819 | 1 | 6 | 4 | 13 | Over 50 MiB |
| Initial | Firefox | 790 | 3 | 8 | 29 | 19 | Over 50 MiB |
| Initial | WebKit | 795 | 0 | 6 | 29 | 12 | Over 50 MiB |
| After F17 | Chromium | 826 | 0 | 0 | 4 | 0 | Passed |
| After F17 | Firefox | 801 | 0 | 0 | 29 | 0 | Passed |
| After F17 | WebKit | 800 | 1 | 0 | 29 | 2 | Passed |
| Final | Chromium | 826 | 0 | 0 | 4 | 0 | Passed |
| Final | Firefox | 801 | 0 | 0 | 29 | 0 | Passed |
| Final | WebKit | 801 | 0 | 0 | 29 | 0 | Passed |

All six initial AM-04 runs passed the first time. The 18 old specimen images failed after F17 removed duplicate counts. Chromium's light submitting state, Firefox's two late-field checks and Firefox's logo check passed on retry. The other two failures were desktop Firefox Metadata tests in both media modes. All six attempts reached the popup step 63.9–73.3 s into a 60 s test. The browser traces ended during keyboard traversal. Six standalone two-worker runs passed in 37–43 s without retries. The forced remount and popup passed on each engine. This evidence does not establish a cause for the historical Chromium timeout.

`npx playwright test specs/specimen-accessibility.spec.ts -g 'visual baseline' --workers=2 --retries=0` passed 18/18 at the starting revision. Reinstating only the duplicate count spans in a disposable DOM passed 18/18 against those old images. Two removed 22 px lines explain the full height change. The new [Linux captures](../../../../../docs/accessibility-verification/baseline-change-rationale.md) came from the actual patched UI. Fresh comparisons passed 18/18 and `pwsh ./eng/validate-docs.ps1` passed. Windows is NOT VERIFIED. An intermediate browser rerun stopped during startup of the state matrix when review identified two more F17 cases. No pass credit comes from that run.

The second complete run passed Playwright, artifact and visual checks. Its local orchestration script exited 1 after a port edit during execution caused a partial command (`_check: command not found`). The per-command logs and JSON reports above are separate from that exit. WebKit needed two retries for the forced Metadata remount. A detached cell had no table during measurement. Controlled detachment for one microtask reproduced the same error in all three desktop cases. The measurement now checks containment before and after paint and polls the current locator. WebKit passed 3/3 with detachment and 3/3 without it, both without retries.

The final three runs exited 0 on the same product and browser test changes. All 2,428 executed tests passed on their first attempt. The 62 configured skips include three full-topology cases and one live fresh-row case per engine. The remaining skips are browser-specific. All six AM-04 cases, 39 filter cases and all three forced remounts passed. Every auxiliary command above exited 0. The largest results directory was 16,841,874 bytes. The largest HTML report was 9,931,195 bytes. Both were below the unchanged 50 MiB limit per directory.

An early palette probe ran briefly in the shared checkout after a setup error. The intended test edits were restored from a disposable copy. The repeated probe used a working-directory guard. No user edits were lost.

## Handoff decision

| ID | Evidence | Disposition |
|---|---|---|
| R1 | The initial pair and the external sync are identified above. The working tree includes unstaged patches. | No immutable replacement candidate yet. Repeat integrated review when the candidate changes. |
| R2 | The table and local runs cover the requested changes. | The original register retains deferred items and verification gaps. |
| R3 | The focused controls exercise transitions including remount, earlier and later provider offsets, controlled time and failure. | Historical non-reproductions and negative controls are identified separately. |
| R4 | No hosted review and green CI attempt exist for this working tree. | Hold 17.33. |
| R5 | The dependency mismatch, graph drift and audit remain open for the dependency and release owners. | Keep these blockers separate from the corrected behavior. |

## Review

Three initial independent medium two-pass reviews covered the generator and state, focus controls and browser fixtures, including shared callers. Follow-up fixes address background counts, pending and failed page expansion, count and cap changes, delayed Reset after disposal, delayed observation of reads and recovery, the exact visual state and held rejection history. The claim that the conditional row count changed the grid host's sequence did not hold. The emitted host has a fixed sequence of 116. Three uncapped browser probes retained the same host and focus through Reset.

A fourth independent medium two-pass review checked all 18 Linux images, visual governance and shared callers. Two further F17 regressions reproduced in four cases. A failed third offset reinstated a stale primary count after the second offset crossed the cap. Reloading the cap at 5,000 produced two labels for 6,000 items. Reloading at 20,000 produced none for 15,000. The generator now reads the retained total for the matching request and the same live cap as the loader and notice. All four failed before and passed after. Five extra runs passed 20/20. The subscription replays the mounted status synchronously. Each new read now checks the count and announcement history, including silent restoration after retry.

The review does not authorize 17.33. Matching hosted CI and attributed review, dependency disposition, native Firefox zoom, audible speech and live transport recovery remain outside these local results.
