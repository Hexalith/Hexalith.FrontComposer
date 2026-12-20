# Story 17.32 · Integrated accessibility review after the push

**Hold 17.33.** OpenAI Codex reviewed this candidate on 20 December 2026. Framework and QA need to correct the failing journeys and prove that the regressions detect the original failures. OI-16 stays open. Product owns 17.25 and final readiness remains pending.

## Candidate and scope

| Receipt | FrontComposer | Hexalith.Builds |
|---|---|---|
| [17.24 baseline](review-oi-16-story-17-24.md) | `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` | `3702ce2dfe9a505339def782e7c5871205cea3b4` |
| [Replacement](https://github.com/Hexalith/Hexalith.FrontComposer/commit/355ebc88ee24190901f5caa564d031f258c1abda) | `355ebc88ee24190901f5caa564d031f258c1abda` | [`27a6f6b1123fdc961388b149a0145ffa406a9f97`](https://github.com/Hexalith/Hexalith.Builds/commit/27a6f6b1123fdc961388b149a0145ffa406a9f97) · v6.22.4 |

The seven baseline checksums matched. The comparison spans 123 files (+10,361 / −1,165). The integrated diff has SHA-256 `8bdc36058779cd76a9357c24f736bc61939cd1275a719c375e422c1209f92c88`. Since the [first review](review-oi-16-story-17-32.md#what-was-reviewed), only CI delivery, Builds and review records changed. The previous report in the candidate describes its predecessor. Its verdicts, Windows observations and CI results cannot establish acceptance here.

Use the [finding register](review-oi-16-story-17-32.md#finding-register) together with the [delta finding register](#delta-finding-register) below for the individual impacts, owners and required controls. All 23 prior patch requests remain open, the 20 prior routed items retain their owners, four newly surfaced follow-ups (`F44`–`F47`) are added below, and the new controls below supersede the predecessor evidence status for `F2`, `F3`, `F15`, `F19` and `F21`. The specific rejected palette disposal sequence remains contradicted by the two disposal checks. The [journey map](review-oi-16-story-17-32.md#retained-behavior-and-remaining-verification) still applies to the unchanged 17.19–23 paths and 17.26–31 corrections.

## Release evidence

- **Provenance (F7).** [CI attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/attempts/1) references both replacement revisions. The commit-to-PR and commit comment queries returned empty lists. Release and QA still need an attributable hosted review with resolutions and successful CI on the same pair.
- **Dependencies (F8, F13).** Node 24 installation and typecheck succeeded. In `tests/e2e`, `npm audit --json` exited 1 with one critical package. Its JSON matches the [previous audit](review-oi-16-story-17-32.md#dependency-and-governance-decisions) byte for byte. The E2E dependency owner still needs to disposition the three advisories for `cross-spawn` 7.0.6 before Windows verification. The legacy EndToEnd audit exited 0. With all direct pins present, `python3 eng/dependency_graph.py --root . validate --commit 355ebc88ee24190901f5caa564d031f258c1abda` exited 1 with “consumer projection root source selectors changed”. Dependency governance owns this failure.
- **Builds guard (explicit local omission).** Local `python3 references/Hexalith.Builds/check.py` was not re-run against the updated Builds `v6.22.4` (`27a6f6b1123fdc961388b149a0145ffa406a9f97`) pin during this recheck. Hosted CI #2046 [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156282445394) checked out and passed on `v6.22.4`, while local `check.py` remains an explicit open omission to execute before any QA handoff (preserving the sealed `SHA256SUMS` evidence bundle intact).
- **Hosted checks.** [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156282445394) checked out both revisions and passed. Six Release projects recorded 7,271 passes, zero failures and one skipped live two-tenant test. The hooks recorded 2,155 plus seven performance SourceTools passes, 459 Python passes and two skips, 83 provider passes and 154 overlapping Debug Shell passes. [Source routing](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156290931252) passed. [Live Epic 9](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156290931110) passed 210 Node and 83 Python checks. Its Chromium journey failed to navigate to /counter with ERR_NETWORK_CHANGED, then passed on retry one.

## Hosted browser results

**[CI #2046, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/attempts/1) failed at 17:18:52 UTC.** Three jobs passed, the three browser jobs failed and conditional restoration was skipped. Each Ubuntu job recorded both checkouts. Node 24.10.0, npm 11.6.1 and Playwright 1.64.1 ran the [browser action](../../.github/actions/browser-regressions/action.yml#L28). Each passed typecheck, 55 Node, four FC-NIP and one storage test before `npx playwright test "--project=$ENGINE" --workers 2` with `CI=true`. These counts overlap the local suites.

| Job | Passed | Failed | Skipped | Retries | Why artifact validation failed |
|---|---:|---:|---:|---:|---|
| [Chromium](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156290931193) | 816 | 2 | 4 | 4 | Both reconnect outcomes failed; `test-results/` (56,404,262 B) and `playwright-report/` (52,119,727 B) exceeded 50 MiB. |
| [Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156290931137) | 791 | 2 | 29 | 4 | Both reconnect outcomes failed; `test-results/` (135,521,293 B) and `playwright-report/` (130,319,300 B) exceeded 50 MiB. |
| [WebKit](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/job/156290931084) | 791 | 2 | 29 | 4 | Both reconnect outcomes failed (`test-results/` 43,187,497 B and `playwright-report/` 39,715,284 B stayed under 50 MiB). |

The three ZIPs matched their GitHub SHA-256 digests and run IDs `50647861249-1-linux-$ENGINE`: [Chromium](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/artifacts/17377791161) `4b70550d3dc8264125bc9d0928e48a141237af9b0398a37326feb25660f0f1d1`, [Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/artifacts/17378301606) `26e96f9ee897a0a64cfacee4b3d911e638255e21ba155e01f21d6248bfce2606`, and [WebKit](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/artifacts/17377388174) `c81e184a1a1a11282064fbc6b0ae1d69419b3b74900d03e833aa47f05d4c0cae`. Each contained 36 axe reports with zero blocking, report-only or unknown results. All engines excluded one live and three full-topology cases. Firefox and WebKit each excluded 24 Chromium-only cases and one unsupported paint check. No flaky passes. Browser failure prevented legacy Chromium and evidence unit steps. Artifact failure stopped hosted visual governance.

**Return F43 to Framework and QA in 17.31.** Both polling profiles reached [line 261](../../tests/e2e/specs/speech-transitions.spec.ts#L261) with the notice still visible on all 18 attempts. Traces place the end of the hidden check about 4.33–4.74 seconds after pressing reconnect. [The host](../../tests/e2e/helpers/counter-host.ts#L19) inherits the [30-second action setting](../../.github/actions/browser-regressions/action.yml#L46). Set the tested host’s duration explicitly and cover both durations without relaxing the deadlines. This failure does not establish a product expiry defect.

## Independent challenges

| Journey and return owner | What happened on this pair |
|---|---|
| 17.26 · Framework, UX and QA | In Firefox at 320×225 the 17.24 form exposed a named group around the live message. The replacement removed that group and wrote AM-12, AM-17 and AM-24 once each. The baseline browser closed on the initial attempt and reached the failing assertion on isolated replay. Holding both callbacks until 17 or 120 seconds produced AM-17 immediately before AM-24 in both warning-first cases. Both deadline-first controls passed. Check elapsed time in the dispatched callback (F9). Keep the earlier six cancellation observations open (F10). |
| 17.27 · Framework and QA | At first Ctrl+K before typing, the Firefox option extended 9.22 CSS px below the 181 px pane bottom on 17.24. It cleared that edge by 1.88 px here. The Release suite still caught completion “2” where the third pending query expected no completion (F42). Synchronize with the pending render and retain 249/250 ms assertions. |
| 17.28 · Framework and QA | At 320×225 and 1280×900, resetting after 1.1 and 3.1 seconds changed the AM-27 result from 0/4 to 4/4. The old copy claimed “all 0 counters” and supplied competing Reset text. The new status wrote once. The capped copy still offered “all 10000 counters” despite a 10,001-row source. |
| 17.29 · Framework and QA | Both confirmation types lost focus to BODY when the focused Hide button expired in Chromium and Firefox (4/4). One Firefox crash before input required an isolated replay. All eight submit and deliberate move-away controls retained focus. Follow the button beyond five seconds and check the surviving target, ring and next Tab (F11). |
| 17.30 · Framework, UX and QA | Check drawer readiness, exact tile activation and destination before declaring the incidental key harmless (F40). Separate dismissal, heading and selected tab focus from repeated native context. All 12 AM-21 fresh-row checks passed across three engines. |
| 17.31 · Framework and QA | The dedicated reconnect profiles still inherit the hosted 30 s notice while expecting 3 s. Measure poll, paint and expiry at source (F41, F43). The simulated state transitions cannot prove live transport recovery. |

**Grid controls.** Reset, dispose and remount with a different filter produced one cumulative no-match write instead of two. A subscription captured a no-match write before successful settlement. Returning to A through pending B delivered both notices. For F3 and F15, the restored partial cache held row-2 while the matching expanded row-1 was in the seed. Local and virtualized components both announced exclusion. Both controls with row-1 cached stayed silent. This isolates the decision in the generated view. The experiment did not evict a live provider page.

**Provider and focus.** With a substitute loader behind the generated provider and real Fluxor effects, changing 101 to zero at offset 50 announced AM-27 once but rendered no empty state. A zero at offset 0 and an unchanged 101 at offset 50 both passed. The injected-state counterpart also failed and French copy passed. Framework should derive speech and markup from the same settled result (F2). Firefox selected row A in both the same-key removal and later-focus fixtures (F5, F6). A nested alert under a muted subtree escaped observation (F28). Documentation owns the live HFC1002 failure at both widths (HTTP 404, F25).

**What Reset proves.** At both widths the checked-in specimen returned FC-AE-1 and FC-AE-2. Removing only its reset subscriber in a disposable copy returned the local seed. Neither showed the loader sentinel FC-AE-PAGE. This demonstrates that seeing any row cannot establish a provider reload (F19). It leaves production behavior open. In both copies, real Tab to Clear then Enter restored FC-1000 with visible focus. At 320 px Tab then reached Neutral projection. At 1280 px focus went to Collapse details for FC-1000 and Tab to FC-1001. Require these exact targets in the regression (F21).

## Local verification

Ubuntu 26.04 x64, SDK 11.0.101, runtime 11.0.1, Node 24.22.1, npm 11.19.1, Playwright 1.64.1, Linux Chromium 1248, Firefox 1555 and WebKit 2370. Headless Test Counter.Web with the repository font configuration. Slash notation counts passed/failed/skipped. Runs had zero automatic retries. Replays below overlap the first runs and cannot clear their gates.

| Scope | Results and limits |
|---|---|
| Focused Release | Shell 1,217/0/0 (78 classes) + 308/0/0 (9 classes), SourceTools 254/0/0 (26 classes), Testing 160/0/0 (1 class); 1,939/0/0 total across 114 classes. Lifecycle, polling, status, generated views, navigation, grid, focus, filters and fresh rows overlap the solution. |
| Release solution | Two modules at once gave 9,310/10/0 and exit 1 (9,320 executed vs 9,418 in serial; 98 CLI tests not executed). CLI aborted (134) after 295/393. One migration and seven mutation metadata checks failed amid child startup and CoreCLR errors. Disabled correlation logging allocated 5,024 bytes against 4,096. Palette failed as above (F42). |
| Release replay | One module at a time passed 9,418/0/0 (exit 0) in 37m 10s with eight TRX and eight Cobertura files. The CLI, governance, telemetry and palette owners should retain the parallel failures for follow-up (F47). The replay does not establish their cause. |
| Browser journeys | Chromium 253/10/0, Firefox 240/21/2, WebKit 250/11/2. The two dedicated rejection-host cases run only on Chromium. Separate AM-21 12/0/0, axe helper 9/0/0, evidence validator tests 32/0/0. Visual governance passed. |
| Journey replay | 39/3/0 at two workers. Firefox 19/2/0, WebKit 10/1/0, Chromium 10/0/0. Firefox sampled visibility 3,103 ms after reconnect with polling disabled (F41). This cannot prove early removal. First-run failures also included crashes, intermediate announcements and late focus samples. Keep AM-10/11 writes separate from duplicate speech. |
| Accessibility | Chromium 427/8/0, Firefox 430/3/2, WebKit 433/0/2. Outside Chromium the visual hook is excluded. Firefox also lacks bevel paint and WebKit lacks expanded overflow clip margins. Only WebKit passed artifact validation. Chromium failed outcomes and state coverage. Firefox exceeded the 50 MiB limit. Seven of eight Chromium failures passed separately, including the empty text contrast inventory and the initial `AE-05 focused visual geometry` timeout at `accessibility-state-matrix.spec.ts:671` (`responsive-accessibility.ts:1157`). Desktop Metadata failed twice at different steps (F45). |

**Timing risk for 17.29 (F44).** In both failed [blocked rejection replays](../../tests/e2e/specs/projection-command-announcements.spec.ts#L994) the second Tab started 7,317 ms (Firefox) and 7,104 ms (WebKit) after the submit press, near an 8,000 ms terminal delay. Both tests saw Start over focused and passed paint and geometry checks. The button was gone at the [final focus check](../../tests/e2e/helpers/responsive-accessibility.ts#L1152), before either test checked recovery. Framework and QA should hold rejection until the focus check completes, release it and verify focus on View active command. F11 separately demonstrated focus loss on expiry.

**Two further checks for Framework and QA in 17.31 (F45, F46).** In desktop Chromium, [ArrowRight](../../tests/e2e/specs/responsive-accessibility.spec.ts#L1203) failed to focus FC-V-001’s Metadata cell. Replay reached Enter but timed out waiting for the [locally intercepted popup](../../tests/e2e/specs/responsive-accessibility.spec.ts#L1240). Verify cell focus through remount and keyboard activation through opening the new tab independently of F25 (F45). Firefox logged [11, 12] instead of [11] for the first [co-mounted grid](../../tests/e2e/specs/projection-command-announcements.spec.ts#L462), then passed on replay. The [33 ms throttle](../../src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js#L40) permits an immediate second call before disposal. Control time to prove cancellation of a pending call and isolation of the surviving instance (F46). Neither a post-disposal call nor the root cause of the Metadata failures is established.

## Accessibility evidence

- **AE-01–03.** The suites exercise 320 CSS px reflow and spacing overrides in both themes. Some spacing tests failed on the first run. Actual Firefox 400% remains for 17.33. No viewport, queued speech or fixed mount proves native delivery.
- **AE-04.** The initial inventories covered 9,661 Chromium (111 files, including 10 excluded by the validator), 10,018 Firefox (114 files) and 10,264 WebKit (116 files) targets including repeats; the separate replays added 1,081 Chromium targets (15 states: 114 light, 967 dark) and 248 Firefox targets (2 light states), with zero target failures across initial and replayed states. Both themes reproduced the [four spacing exceptions and keyboard paths](review-oi-16-story-17-32.md#accessibility-matrix) with no new exception on replay (the replayed Chromium light/dark breadcrumb measured 61.578×16 px with 161.0 px clearance). Centered 24 px circles on 16×16 Compact, Comfortable and Roomy radios cleared neighbors by 22.645, 39 and 24.527 px respectively (Roomy 29.761 in WebKit). The Counter breadcrumb measured 61.578×16, 67.717×17 and 67.705×16 px with 161, 161.5 and 161.5 px clearance in engine order.
- **AE-05–08.** Initial state reports numbered 111, 114 and 116 of 116 per engine (plus 15 Chromium and 2 Firefox replayed states). All captured reduced motion. Forced system paint was available in Chromium and Firefox, media rules only in WebKit. Zero recorded `systemFocus` geometry failures appeared inside the captured state JSON files, while the initial Chromium `accessibility-state-matrix.spec.ts:671` run timed out on `AE-05 focused visual geometry` (`responsive-accessibility.ts:1157`) before passing on replay, and focus failed outside the matrix on expiry (F11). Visual checks of the palette, density selection, exhausted instruction, hidden detail, empty filter and disconnection confirmed visible controls and the misleading capped copy. Initial light/dark minima were 5.195/5.204 for normal text and 4.737/4.421 for icons; large text reached at least 8.275; the weakest qualifying paint per owner reached 5.540/3.902 for boundaries and 5.203/4.214 for cues (individual strokes below 3 do not qualify alone). Replayed states did not lower any minimum (Chromium replay minima: 5.493/6.423 normal text, 11.983 large text, 8.209 icon, 6.193/11.76 boundaries, 11.42/4.214 cues; Firefox replay minima: 5.796 normal text, 4.737 icon).
- **AE-09.** The initial 31, 33 and 33 axe reports (plus two overlapping Chromium replay reports) with `wcag22aa` recorded zero blocking, report-only or unknown results. Keyboard, observer and missing-state findings remain independently blocking.

**State coverage.** Of 111 initial Chromium files, [attempt validation](../../tests/e2e/scripts/a11y-state-evidence.mjs#L116) excluded ten from unsuccessful tests. That left 101 eligible states. The separate replay observed all 15 gaps — validation, denial, destructive dialog and abandonment in both themes, plus dark projection two, loading, empty and error, slow query, result limit and empty filter. Five files were new and ten repeated excluded observations. Firefox passed all three replays and added light zero-validation and zero-accepted. Each engine has 116 observed states across attempts. Only WebKit has a passing local artifact set. Two overlapping Chromium axe reports on replay recorded zero findings.

## Delta finding register

This register tracks items added or upgraded by the `355ebc88` recheck while preserving [the predecessor finding register](review-oi-16-story-17-32.md#finding-register) intact.

### Newly surfaced follow-ups

| Finding | Owner | Evidence and impact | Required next step |
|---|---|---|---|
| F44 · Medium · Blocked-rejection timing race | Framework and QA 17.29 | [projection-command-announcements.spec.ts:994](../../tests/e2e/specs/projection-command-announcements.spec.ts#L994), [responsive-accessibility.ts:1152](../../tests/e2e/helpers/responsive-accessibility.ts#L1152) · In both failed blocked-rejection replays, the second Tab started 7,317 ms (Firefox) and 7,104 ms (WebKit) after submit near an 8,000 ms delay; Start over disappeared before the final focus check completed, leaving recovery unverified. | Hold rejection until the pre-removal focus check completes, release it, and assert focus recovery to View active command. |
| F45 · Medium · Desktop Chromium Metadata focus and popup timeout | Framework and QA 17.31 | [responsive-accessibility.spec.ts:1203,1240](../../tests/e2e/specs/responsive-accessibility.spec.ts#L1203) · Initial desktop Chromium `ArrowRight` failed to focus FC-V-001’s Metadata cell; replay reached Enter but timed out waiting for the locally intercepted popup. Root cause is not yet established. | Verify Metadata cell focus across remount and keyboard activation opening the intercepted popup independently of F25. |
| F46 · Medium · Co-mounted grid scroll-throttle race | Framework and QA 17.31 | [projection-command-announcements.spec.ts:462](../../tests/e2e/specs/projection-command-announcements.spec.ts#L462), [fc-datagrid.js:40](../../src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js#L40) · Firefox logged `[11, 12]` instead of `[11]` for the first co-mounted grid before passing on replay; the 33 ms throttle allows an immediate second dispatch prior to disposal. | Control time to prove cancellation of any pending throttled call on disposal and isolation of the surviving grid instance. |
| F47 · Medium · Parallel Release module-run failures | CLI, governance, telemetry and palette owners | `default-final.log` (`--max-parallel-test-modules 2`) · Parallel run exited 1 with 9,310/10/0 (98 CLI tests unexecuted after CLI abort 134 at 295/393), one migration and seven mutation metadata failures, disabled correlation logging allocating 5,024 vs 4,096 bytes, plus F42. Serial replay passed 9,418/0/0 without establishing root cause. | Retain parallel failures for owner triage and confirm stability under concurrent module execution. |

### Evidence upgrades to predecessor register

| Predecessor finding | Upgraded evidence in this recheck |
|---|---|
| F2 · Conflicting offset totals | Supersedes *"Reproduced with injected page state, live paging still needs replay"*: reproduced via a substitute loader behind the generated provider with real Fluxor effects (`offset2.sh`: changing 101 to zero at offset 50 announced AM-27 once with no empty state; zero at offset 0 and unchanged 101 at offset 50 passed). |
| F3 · Filtered exclusion inferred from cache & F15 · Local expansion uses remote cache | Supersedes F3's *"Static source finding, paging replay required"*: reproduced on both local and virtualized generated components with a restored partial cache holding `row-2` while matching expanded `row-1` was in the seed (`provider2.sh`), isolating the decision in the generated view (live provider page eviction still open). |
| F19 · Reset supplied by specimen | Disposable copy removing only the specimen reset subscriber returned the local seed instead of loader sentinel `FC-AE-PAGE`, confirming that seeing rows does not prove a generated provider reload. |
| F21 · Clear target unproven | Real Tab to Clear then Enter restored `FC-1000` with visible focus (`320 px` next Tab → `Neutral projection`; `1280 px` focus → `Collapse details` for `FC-1000`, next Tab → `FC-1001`), establishing exact targets required in the regression. |

## Reproduction

The external evidence directory is `/home/administrator/.local/state/frontcomposer-17-32-review-CH8BmT0g`. To replay without overwriting original sealed records, copy the scripts into a fresh directory and edit the hardcoded `export d=/home/administrator/.local/state/frontcomposer-17-32-review-CH8BmT0g` assignment on lines 1–2 of each copied script to point to the new directory (setting `d` only in the calling shell is overridden by the scripts). Export `DOTNET_PROCESSOR_COUNT=3 MSBUILDDISABLENODEREUSE=1` unless overridden by the script. From the repository root, run each copied script with the host-local `~/.local/bin/run-with-temp` wrapper (or an isolated `TMPDIR`), for example `run-with-temp bash "$new_d/verify.sh"`. Note that `replay2.sh`/`replay3.sh` expect `$d/$lane/.last-run.json` inside `$d`, and `extra.sh` begins with a host-specific `/sys/fs/cgroup/init.scope/pids.current` wait loop. The test workspaces check out the frozen pair. Consult the individual summaries, logs and exit journal. The initial launch helper counted the timestamp command's exit code and its job summary cannot establish success.

Exact core commands executed across the detached checkouts of `355ebc88ee24190901f5caa564d031f258c1abda` + Builds `27a6f6b1123fdc961388b149a0145ffa406a9f97`:

```bash
export DiffEngine_Disabled=true DOTNET_PROCESSOR_COUNT=3 MSBUILDDISABLENODEREUSE=1

# Provenance and dependency graph
git -c core.whitespace=cr-at-eol diff --check 2d2a135cfc749ae7ca920707bdab8073b2c98dcd 355ebc88ee24190901f5caa564d031f258c1abda
python3 eng/dependency_graph.py --root . validate --commit 355ebc88ee24190901f5caa564d031f258c1abda

# Focused Release builds and class suites (78+9 Shell, 26 SourceTools, 1 Testing)
dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release -m:1 -p:EmitCompilerGeneratedFiles=true
for name in Shell SourceTools Testing; do
  dotnet build "tests/Hexalith.FrontComposer.$name.Tests/Hexalith.FrontComposer.$name.Tests.csproj" -c Release -m:1
done
for name in Shell SourceTools; do
  dotnet "tests/Hexalith.FrontComposer.$name.Tests/bin/Release/net11.0/Hexalith.FrontComposer.$name.Tests.dll" $(cat "$d/$name.args")
done
dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll \
  -class Hexalith.FrontComposer.Shell.Tests.Components.DataGrid.FcExpandedRowHiddenBannerTests \
  -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcCommandPaletteTests \
  -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererWrapperIntegrationTests \
  -class Hexalith.FrontComposer.Shell.Tests.Generated.ZeroFieldFailureAccessibilityTests \
  -class Hexalith.FrontComposer.Shell.Tests.Options.FcShellOptionsValidationTests \
  -class Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation.LoadPageEffectIntegrationTests \
  -class Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation.LoadPageNotModifiedReducerTests \
  -class Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation.LoadPageReducerTests \
  -class Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation.LoadedPageStateCacheBoundTests
dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Testing.Tests.dll \
  -class Hexalith.FrontComposer.Testing.Tests.TestingFailureModeTests

# Release solution default lane (parallel --max-parallel-test-modules 2, then serial 1)
DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --max-parallel-test-modules 2 \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --max-parallel-test-modules 1 \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing

# Node 24 E2E audits, typecheck, browser journeys, helper checks, per-engine accessibility and replays (from tests/e2e)
npm ci && npm audit --json && npm run typecheck
(cd ../Hexalith.FrontComposer.Shell.Tests/EndToEnd && npm audit --json)
npx playwright test specs/{announcement-observers,filter-announcements,palette-native-accessibility,route-contract,route-skip-links,sidebar-responsive,speech-transitions,policy-gated-command-authorization,fc-tbl-contract,shell-key-filter-reconnect,projection-command-announcements,one-at-a-time-execution-policy,overlay-initialization}.spec.ts --workers=6
npx playwright test specs/epic-9-fresh-row-acceptance.spec.ts --grep AM-21 --workers=4
npm run validate:visual-governance
PLAYWRIGHT_SKIP_WEBSERVER=1 npx playwright test specs/a11y-helper.spec.ts --workers=1
node --test scripts/a11y-state-evidence.test.mjs
for e in chromium firefox webkit; do
  FC_E2E_OUTPUT_DIR="$d/$e-ae" FC_E2E_HTML_REPORT_DIR="$d/$e-html" \
    FC_A11Y_EVIDENCE_RUN_ID="recheck1732-355ebc88e-$e" FC_A11Y_EVIDENCE_ENGINE="$e" \
    npx playwright test specs/{specimen-accessibility,responsive-accessibility,accessibility-state-matrix}.spec.ts --project="$e" --workers=3
  FC_E2E_OUTPUT_DIR="$d/$e-ae" FC_E2E_HTML_REPORT_DIR="$d/$e-html" \
    FC_A11Y_EVIDENCE_RUN_ID="recheck1732-355ebc88e-$e" FC_A11Y_EVIDENCE_ENGINE="$e" \
    npm run validate:a11y-artifacts
done
# Isolated --last-failed replays (browser, chromium-ae, firefox-ae) at --workers=2
npx playwright test --last-failed specs/{announcement-observers,filter-announcements,palette-native-accessibility,route-contract,route-skip-links,sidebar-responsive,speech-transitions,policy-gated-command-authorization,fc-tbl-contract,shell-key-filter-reconnect,projection-command-announcements,one-at-a-time-execution-policy,overlay-initialization,specimen-accessibility,responsive-accessibility,accessibility-state-matrix}.spec.ts --workers=2
```

- `verify.sh`, `extra.sh` and `recheck.sh` wrap the commands above; `commands`, `exits`, `stats.txt`, `ae-matrix.txt` and `more-states.txt` record results. Use `replay2.sh browser chromium-ae` and `replay3.sh firefox-ae` with two workers and two processors for isolated Playwright `--last-failed` replays. Initial replay discovery failed on missing generated descriptors before running tests.
- `solution-final.sh` and `serial.sh` run the repository Release default `dotnet test Hexalith.FrontComposer.slnx` command with `--max-parallel-test-modules 2` and `1` respectively, keeping every exclusion, TRX and coverage setting. See `default-final.log` and `default-serial.log`.
- `probes.sh` uses identical Firefox assertions and replacement observers on both versions. Baseline 0/6/0, replacement 6/0/0, expiry 8/4/0. `controls.sh` replaced the two browser crashes with two observed failures. `publication2.sh` 0/6/0 and `recovery2.sh` 2/2/0 in each fixture. `q1.sh` 2/2/0 and `grid.sh` 1/2/0. `provider2.sh` 2/5/0 included three setup assertions that counted initial registration. `offset2.sh` 3/2/0 measured the explicit provider requests separately. The first provider build hit CA2007 in the probe. The initial offset and recovery builds hit host resource limits. Only successful builds contributed observations.
- `hosted-end.json`, `hosted-jobs.tsv` and `hosted-stats.txt` record the hosted result. The `hosted-*.sh` and `trace-*.sh` scripts fetch and verify the corresponding archives before extracting counts and timings. Use `remaining.txt` for the local keyboard timeline.

The manifest `SHA256SUMS` verified 2,945 files. Its own SHA-256 is `86b9475dcaae69518d7f745aeea3a6a73cb4cfb38dafdda2a5e5facae0fb15c5`.

## Decision

**No handoff to QA.** Framework and QA should return before-and-after evidence on the corrected journeys. Release needs a hosted review, matching green CI, audit disposition and cleared governance checks. Repeat 17.32 on any replacement. Native Firefox zoom, NVDA speech, focus-ring visibility and keyboard overlap remain unverified on this pair. No Product acceptance follows from this report.
