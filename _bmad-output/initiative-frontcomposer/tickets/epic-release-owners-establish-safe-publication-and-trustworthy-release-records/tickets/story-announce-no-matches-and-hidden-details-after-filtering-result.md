---
title: "Empty grid after a local reload"
evidence_for: "17.28"
status: built
interactive: true
review: medium
baseline_revision: "60d6248f3e5e05becc0e279068920b8064d6f70f"
resume_revision: "9f1432abf50292ee2c3e56613ed719cd890d70c2"
builds_revision: "7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73"
---

# Grid correction on 25 December 2026

This local receipt covers [step 1 of the December 24 replan](story-review-the-integrated-accessibility-corrections.md#1-empty-grid-after-reconciliation). The [existing 17.28 plan](story-announce-no-matches-and-hidden-details-after-filtering-plan.md), its status and earlier logs remain intact. The patch is uncommitted. **17.32 remains blocked.** No integrated approval, publication, native replay or acceptance took place.

## Reproduction and correction

I ran the [December 24 recheck](story-review-the-integrated-accessibility-corrections-result.md#24-december-2026-recheck) probe on the resume revision before editing the generator. The provider reported 501 counters. The local reload showed only `single-result`, one count of 1 and zero AM-02 writes. The first reconciliation of the same unfiltered query returned no rows and total 0.

| Probe observation | Before | After |
|---|---|---|
| Shared status | “No counters available.” once | Same, once |
| Local row and count | Row remained, count disappeared | Both gone |
| Authorized placeholder and link | Both absent | One placeholder and Create Counter at `/commands/Counter/CreateCounterCommand` |
| Original probe and empty-to-empty control | 1 failed, 1 passed | 2 passed |

In [RazorEmitter.cs](../../../../../src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs#L1395), a small local reload supersedes the older provider result. The next settled zero reaches the AM-02 branch at line 1441. This returns before the positive-page provider selection at line 1448. The subtitle follows the newer result. The old placeholder check consulted only local rows and provider retention. [ProjectionRoleBodyEmitter.cs](../../../../../src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs#L595) therefore bound the old row to the grid.

The generator now selects the source before [testing for an empty projection](../../../../../src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs#L3309). When the grid would bind local rows, a successful unfiltered zero from `ResolveFilterResult` supersedes them. A provider-bound grid stays mounted for reads and missing-row recovery. The existing placeholder retains its authorization checks. No change to wording, timing, filtering, registration, reducers or browser code.

## Verification & AC Proof

Line numbers below refer to [GeneratedProjectionAnnouncementTests.cs](../../../../../tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedProjectionAnnouncementTests.cs) and [filter-announcements.spec.ts](../../../../../tests/e2e/specs/filter-announcements.spec.ts).

| ID | Implementation | Executed test or command | Observed result |
|---|---|---|---|
| R3 · SS-08 | Shell 2391–2507 | `EmptyFallbackAfterSingleLocalRowShowsCreationLink` | All four combinations of one or two mounts and permitted or denied creation failed on the stale row before correction. All passed afterwards. The first and repeated zero removed every old row and count. Each view displayed one placeholder. Only authorized views offered the creation link. |
| R3 · AM-02 | Shell 2396–2507 | `EmptyFallbackPreservesLocalPlaceholderUntilRowsReturn` and the four variants | The control already had one AM-02 before the scheduler ran. The variants had none. Both paths ended with exactly one AM-02, including the second zero and recovery. The control passed before and after. |
| R3 · AM-03 | Shell 2474–2507 | Both methods with a fake clock | The local operator load with data produced one eligible AM-03 after 250 ms. Subsequent reads produced no extra AM-03 or AM-27. Each view recovered one `remote-recovery` row, a count of 1 and no stale link or placeholder. |
| R3 · Separate surfaces, SS-15 | Shell 2683, 2741, 2824 and browser 14 | Local and paged zero tests and capped specimen | One polite AM-27. Unknown and capped totals omitted unsupported exact counts. Native speech NOT VERIFIED. |
| R3 · Observation window | Browser 14–83 | No-match result at 1280×900 and 320×225 | Held the status for at least 3.1 s before keyboard Reset. No competing live write. Earlier 1.1 s native timing NOT VERIFIED. |
| R3 · Identity | Shell 2824, 2898 | Equivalent whitespace, duplicate and superseded requests | No duplicate AM-27 and no feedback from the late result. |
| R3 · Editing and reset | Shell 2683, 3122 and browser 14 | Keyboard Reset and reapply | Controls remained available and Reset restored data and logical focus. Reapply earned a fresh AM-27. |
| R3 · Cross-grid totals | Shell 2965 | `CrossGridUnfilteredTotalIsolation_KeepsTotalsAndAnnouncementsScopedPerViewKey` | Separated the known total of 42 from the unknown total on a different view. |
| R3 · SS-49, AM-22 | Shell 3305 and browser 84, 143 | First hide, subsequent hides, Clear filter | Checked first and later polite writes separately, recovery and next Tab. Retained the plan’s UX decision and existing copy. |
| R3 · Recovery | Shell 2510, 2541 and browser 178, 228 | Fresh 500-row reload and Clear after deletion | Both generated controls failed on the initial patch. The revision allowed a new provider read and preserved the focusable neutral explanation. Browser deletion uses a synthetic grid. Actual browser focus after deletion on the generated grid remains unverified. |
| F34 | Generated provider | Disposable `ReplanHeldProvider(true)` | A → held B → A produced two AM-27 writes. The late B result did not replace A. |
| F35 | Same request | Disposable `ReplanHeldProvider(false)` | A second grid mounted during the held read without a premature no-match state. Both grids settled with one shared AM-27. |
| F36 | Browser 178 | Same-key Reset and Clear | Delayed replacement and later user focus passed. Longer delays remain unverified. |
| F37 | `LoadedPageReducers.cs:915–920` | Disposable `ReplanStandaloneLength` | Two malformed standalone identities threw exceptions when filter metadata was absent. See below. |
| F39 | Shell 3122 | Restored badge filter | Both matching and nonmatching partial seeds waited for the provider. Other provider combinations remain unverified. |

## Local runs

The selections below overlap. Earlier attempts are marked separately. I used disposable local checkouts with `run-with-temp`, .NET 11.0.101, Node 24.22.1, npm 11.19.1 and Playwright 1.64.1. The log root is `~/.local/state/fc-1728-9f1432abf-XtrHGT0O/`. The `commands` and `exits` files there and in each subdirectory record the expanded commands and exit codes. The patch excludes planning documents.

| Input or evidence | SHA-256 |
|---|---|
| Original `empty.diff` | `f4ee969356b795598ad3711a4f9a6adca5822715472c8ddae1bd421986ce870b` |
| Failing permanent regression `red3.diff` | `d7656044b7cbfd82c1147277f658a1205e2692f25eff93bb3bd8a80d0eeec2a1` |
| Reviewed `patch.diff` for source and tests | `74d24f5a6f4c058b83758349a8125cb04a25e25fa6e10a0d5ae88e26334f5a53` |
| Product diff in both browser and probe runs | `32eca13ca704ee4b03d6fe1adc5b39313bc1fe5056e9c68c8bcd7d73dc7c6fe5` |

- Built the Shell and SourceTools test projects with `dotnet build <project> -c Release -m:1`. Ran the Release DLLs with `DiffEngine_Disabled=true`, xUnit `-method` and `-class` selectors. See `Shell.args`, `SourceTools.args` and `verify2.sh`.
- `probe-state.log` and `side2/after-probe-state.log` record the original probe's before and after states. `red3.log` records 1 pass and 4 failures before the product change. `pair2.log` records 5/5 after it. `confirm.log` includes the two additional review cases, 7/7. The full announcement class passed 106/106.
- Shell passed 1,756/1,756 across the December 24 selection plus `FcProjectionEmptyPlaceholderTests`. SourceTools passed 254/254. I inspected the 12 Verify outputs before updating them. Only the order of source selection, null normalization and the placeholder condition changed. `approved-deltas2.txt` records each difference.
- The initial broad Shell run had four failures. `ValidateStrykerReportsScript_RejectsReintroducedSolutionAndMissingConfiguration` timed out under PowerShell. Three analyzer build tests lacked restored assets (NETSDK1004). I ran `dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release -m:1` and used the December 24 Linux mount namespace for the reruns. The mutation-report check passed in `shell2.log`. All 65 analyzer policy tests passed on rerun, including the three Release build checks. See `policy2.log`.
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` and the comparison with the resume revision reported no additions or removals. The 3,863 test identifiers and 93 contract identifiers matched both prior digests in `id-final/compare.log`. The identifier seal test passed 1/1. No ledger change.
- Built Counter.Web in Release. In `tests/e2e`, `npm ci`, `npm audit --json` and `npm run typecheck` passed. The audit found zero vulnerabilities. Ran `npx playwright test specs/filter-announcements.spec.ts --project=<engine> --workers=1 --retries=0` for each engine. Verified one attempt per case and no skips or flaky results in the final JSON files.

| Engine | Passed | SHA-256 of `v2/<engine>/focused-<engine>/playwright.json` |
|---|---:|---|
| Chromium | 15/15 | `37a13fc9ff20bd64b983a1b0a34930ece0bacb97fc35b0be4dbf9d524ac1c91a` |
| Firefox | 15/15 | `eb0ace5694faddb21b7ad8db95c91e844e7df4fc7974f6edc8113bea6e8e34c4` |
| WebKit | 15/15 | `2535501ff2720f471da2aa195face1ffc2a29235027b9a4aeebfa36d92320cef` |

The separate disposable Chromium check in `smoke/local-grid.spec.ts` passed 1/1 against the running Counter specimen. It displayed one local row, the placeholder on empty and two rows on recovery. It reported no page or console errors. The generated component tests exercise the scheduler.

## Review

Independent medium two-pass review by OpenAI Codex initially requested changes. I reproduced both findings before revising the generator. The first patch could block the next provider-sized reload (High) or remove the focus target after Clear (Medium). Both cases failed in `recovery-red.log`. The final tests exercise the 500-row threshold with a one-row response and check for stale text when Fluent renders an empty-data row. Both passed on the revised source. The reviewer rechecked all 14 files and their callers, confirmed both fixes and passed the replacement patch. No findings rejected.

## Remaining risks and handoff

**F37 · Framework.** A standalone `LoadPageSucceededAction` with no explicit or stored filter metadata can overflow the length check in [LoadedPageReducers.cs](../../../../../src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs#L915). In `side2/lengths.log`, `2147483647:x` raised `IndexOutOfRangeException` and `-1:02147483647:x` raised `ArgumentOutOfRangeException`. The shorter malformed input and explicit-metadata control passed. This separate diagnostic exited 1. The generated page effect supplies filter metadata and did not produce these inputs. The reducer remains unchanged.

For the next owner, use the reviewed patch and the existing Counter specimen. No interface or observer changed. The automated checks cover rendered content, status writes and browser interactions. Accessibility event delivery, NVDA speech, listening, hosted CI and integrated acceptance remain NOT VERIFIED. No later story was resumed.

## 17.28 follow-up on 25 December 2026 · F37

**Fixed locally.** This supersedes the earlier F37 disposition only. The checkout already contained the grid correction at `788a4a3a7d32f985709d9d58e465644589e004e0`. The uncommitted source and test patch has SHA-256 `769eee3253f773bcc1068ba9d0d8624e032f2bd1be39bdd0654f284c1bb910ca`. The Builds revision is unchanged. **17.32 remains blocked.**

Without explicit or stored filter metadata, a successful page or a 304 that restores an evicted page can infer filter status from the request identity. Adding an oversized length to the value start could wrap the cursor negative. [LoadedPageReducers.cs](../../../../../src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs#L905) now checks the length against the characters remaining before advancing. An invalid length uses the existing unfiltered fallback. Explicit filter metadata still takes precedence.

### Verification & AC Proof

| ID | Implementation | Executed test | Before and after |
|---|---|---|---|
| F37 · page success | [LoadPageReducerTests.cs:178](../../../../../tests/Hexalith.FrontComposer.Shell.Tests/State/DataGridNavigation/LoadPageReducerTests.cs#L178) | `StandalonePageInfersFilterOnlyFromCompleteRequestParts` | 6/8 → 8/8. Sort length `2147483647:x` caused `IndexOutOfRangeException`. Search length `-1:02147483647:x` caused `ArgumentOutOfRangeException`. Both now retain the row and publish the same total as a shorter truncated identity. Valid exact-length search and explicit filter flags preserved their expected totals. |
| F37 · missing page on 304 | [LoadPageReducerTests.cs:200](../../../../../tests/Hexalith.FrontComposer.Shell.Tests/State/DataGridNavigation/LoadPageReducerTests.cs#L200) | `UnchangedReadRestoresMissingPageDespiteOversizedIdentityPart` | 0/2 → 2/2. Both lengths previously threw. Both now restore the cached row and total. |
| F37 · original standalone probe | `LoadedPageReducers.cs:312` | `ReplanStandaloneLength` | 2/4 on the earlier grid patch → 4/4 on this patch. |
| R3 · retained coverage | `GeneratedProjectionAnnouncementTests.cs:2391–2507` | Both empty fallback methods and held reads | 5/5 for the grid correction and 2/2 for F34 and F35. |

Release checks used `dotnet build <project> -c Release -m:1` and the test DLLs with `DiffEngine_Disabled=true`, `-method` and `-class`. The page reducers passed 28/28, generated projection announcements 106/106, surrounding Shell 1766/1766 and SourceTools 254/254. These selections overlap. The identifier seal passed 1/1. `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` and its baseline comparison found no changes to 3,863 test and 93 contract identifiers.

In `tests/e2e`, `npm ci`, `npm audit --json` and `npm run typecheck` passed. `npx playwright test specs/filter-announcements.spec.ts --project=<engine> --workers=1 --retries=0` passed 15/15 each in Chromium, Firefox and WebKit. Each case ran once. No native speech, hosted CI or integrated review took place.

### Review and evidence

Independent medium two-pass review by OpenAI Codex passed both reducer paths with no material findings. The wider Shell and browser runs completed after the source review. The raw commands, selectors, exit codes, test reports and browser digests are in `~/.local/state/fc-1728-f37-788a4a3a-tzCebFQJ/`. Compare `red.log` and `green.log` for the same ten cases. The earlier plan and evidence remain intact.
