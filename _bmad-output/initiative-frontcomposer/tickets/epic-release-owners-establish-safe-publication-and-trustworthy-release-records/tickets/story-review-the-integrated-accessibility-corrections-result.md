---
title: "Local corrections from the integrated accessibility review"
evidence_for: "17.32"
status: blocked
blocked_reason: "0d8a7a6fd with Builds v6.28.0 passed F13 activation replay and push CI 53299252235 attempt 1 (Firefox and WebKit each had 1 retry). Await fresh integrated verification, fresh written F8 coverage for both lockfiles (EndToEnd changed in beaa21079), exact-head hosted PR, and independent hosted F7 review covering R3, visual/helper changes, and F34/F35/F39/17.27. Hold 17.33 for separate authorization."
interactive: true
review: medium
baseline_revision: "8d465f30b33fe77e21a8948b430c13735efa2045"
---

## 2 January 2027 EventStore 8.2.2 activation and Builds v6.28.0 replan

**17.32 remains blocked. Hold 17.33.** [Fresh integrated verification](story-review-the-integrated-accessibility-corrections.md#verification-prompt) on `0d8a7a6fd` + Builds `v6.28.0` can proceed now. This PO replan check supersedes the Dec 27–28 pickup order on `97f09a0f2` (which received a Dec 31 independent F7 HOLD for an R3 test-overlap gap subsequently fixed in `31feb1270`). All historical receipts, prior owner decisions, and the `97f09a0f2` F7/F8 records retain their original scope below. Standalone [`backlog/1`](../../../../backlog/bug-shell-guard-fails-lifecycle-allocation-under-parallel-listeners.md) (`6ce7c6bc6`, merged in `2f3e33125`, intact at `0d8a7a6fd`) is marked `done`.

| Frozen input | Verified provenance |
| --- | --- |
| FrontComposer | [`0d8a7a6fd2240fbd8be8944a993156a15d1ec95a`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0d8a7a6fd2240fbd8be8944a993156a15d1ec95a) on `main`. [Push `58088227371`](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) at `2027-01-02T12:45:27Z` changed only [`eng/dependency-governance.md`](../../../../../eng/dependency-governance.md#2027-01-02-builds-v6280-eventstore-822-cohort-and-docfx-output-seal) (`+9/−0`). |
| Actual push base = parent = policy seal | [`0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca) ([seal push `58086716269`](https://github.com/Hexalith/Hexalith.FrontComposer/compare/ea8e6f2fb0d6e332640c03f709d1b791f7b205a0...0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca) at `2027-01-02T12:33:05Z`). Activation leaves `eng/dependency-graph-policy.json` (SHA-256 `8e515a32ade9dc15d531baf192b0ea721428d91f77dd6f1202d31f954b22e457`), root selectors (`0283c84e98d8dfc2a86ca85248c98b7ea04df4e75775279572af9a106cdb984d`), 46-file consumer configuration (`8a51fd02b67f817d72486c49fe30988dcde458a779209442db7f96cfb91152e7`) and all ten root gitlinks unchanged. |
| Hexalith.Builds `v6.28.0` | [`50bc1e26ce3771775bb7be1ad49bb38692de382a`](https://github.com/Hexalith/Hexalith.Builds/commit/50bc1e26ce3771775bb7be1ad49bb38692de382a) matches the GitHub `v6.28.0` tag, gitlink, detached checkout and hosted reusable workflow `Hexalith/Hexalith.Builds/.github/workflows/ci.yml@v6.28.0` (delivered by CiCd in `ea8e6f2fb`). Selects EventStore `8.2.2`; standalone `Directory.Packages.props` keeps Memories `4.6.0` and McpCli `6.0.6`. |
| [17.24 baseline](../../../review-oi-16-story-17-24.md) | `~/.local/state/frontcomposer-17-24/candidate.bundle` (`2d2a135cfc749ae7ca920707bdab8073b2c98dcd` + Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`) passed `sha256sum -c inputs.sha256` (`7/7 OK`). Across `src samples tests`: `175` files (`+13,515 / −2,271`; `37` files `+1,536 / −358` from `97f09a0f2`), `git -c core.whitespace=cr-at-eol diff --check` = `0` lines. Standard 6-path binary diff SHA-256 (`src samples tests Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json`): `6831ab12a6dd5d0feeeabf439ed01621ca8463c3a8e099609224e09b37bdd853`. Extended 14-path binary diff SHA-256 (also adding `Directory.Solution.targets`, `eng/FrontComposer.SourceReferences.targets`, `eng/docfx/FrontComposer.Docfx.csproj`, `eng/validate-docs.ps1`, `eng/check_dotnet_tools_security.py`, `eng/verify-isolated-readiness.py`, `.github/actions/browser-regressions/action.yml`, `scripts/ci-product-checks.py`): `eaf46057f4078de8c6d7dfd43f2cbe2b2728b96ec5a061e3e9fbb2be129c688c`. |

### F13 dependency comparison passed on 0d8a7a6fd

Replaying seal push `58086716269` (`ea8e6f2fb0d6e332640c03f709d1b791f7b205a0` → `0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca`) exited `1` with `consumer projection root source selectors changed`; the seal could not authorize itself.

The documentation-only activation child `0d8a7a6fd` passed the [activation replay](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal) in a clean detached `run-with-temp` copy with a fresh nonexistent `$TMPDIR/objects` destination. All five commands (`acquire-catalogs`, `validate --commit`, `--root . diff --event push`, `acquire --destination "$TMPDIR/objects"`, `--root "$TMPDIR/objects" diff --event push`) exited `0` with `ok: true`. Validation checked `76` edges and `9` selectors. Both push diffs were byte-identical (`cmp` exit `0`, JSON SHA-256 `470a7be1324d2297cd12a4ea73ff165c3c7481853db6dfc1c1e4f074c084ade4`) with `76` edges per side, `changes: []`, `affected_modules: []` and evidence digest `b510a0969f0166af785ac405e15d6d5eaa7f64ebf640871ec183184e87428881`.

`python3 -B tests/eng/test_apphost_dependency_modes.py AppHostDependencyModeTests.test_eventstore_guard_checks_the_catalog_independently_of_forwarded_versions` passed `1/1` (`123.411s`) on `.NET SDK 11.0.101`, confirming matching `8.0.0`, `8.1.0`, `8.2.0` and `8.2.2` catalogs pass while mismatches and unqualified versions fail. Builds `v6.28.0` selects EventStore **`8.2.2`**. `16.3`/G-3 runtime approval, live dispatch and publication authorization remain separate.

### CI 53299252235 and outstanding decisions

[Push CI #2103, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/attempts/1) **passed** (`2027-01-02T12:45:29Z`–`13:31:27Z`) on `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` with `Hexalith/Hexalith.Builds/.github/workflows/ci.yml@v6.28.0` (`50bc1e26ce3771775bb7be1ad49bb38692de382a`). Six jobs passed and conditional [`ci / Restore owned CI/CD content` (`165066661566`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066661566) skipped:
- [`ci / Build and tests` (`165061111112`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165061111112): Stage 3 `7,337` passed (`CLI 393`, `Contracts 308`, `Contracts.UI 13`, `Mcp 1,265`, `Shell 5,150` + `1` provisioned two-tenant skip, `Testing 208`), SourceTools `2,155` + `7` perf, Docs validation passed, adopter proof passed (`candidate_sha: 0d8a7a6fd...`, `6.4.0-ci`), ProviderVerification `83/83` (`19/19` live interactions) and Debug Shell `154/154`.
- [`custom-test-source-router` (`165066660426`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066660426): passed.
- [`custom-epic9-live-acceptance` (`165066660610`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066660610): passed first try (`1` expected, `0` flaky, `0` skipped, `27.70s`, `candidateCommit: 0d8a7a6fd...`).

| Hosted engine (`--workers 4`) | Selected | First pass | Recovered | Skipped | Failures / retries | Held (`6`) / Visual (`7`) | States / Axe (`0` blocking) | `test-results` / `playwright-report` bytes |
| --- | ---: | ---: | ---: | ---: | --- | --- | --- | --- |
| [Chromium (`165066660436`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066660436) | 862 | 858 | 0 | 4 | 0 / 0 | 6/6 · 7/7 first pass | 116 / 36 | `15,844,811` / `11,023,340` (`<= 50 MiB`) |
| [Firefox (`165066660497`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066660497) | 862 | 813 | 1 | 48 | 0 / 1 | 6/6 · 7/7 first pass | 116 / 36 | `19,942,021` / `15,649,026` (`<= 50 MiB`) |
| [WebKit (`165066660429`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/job/165066660429) | 862 | 813 | 1 | 48 | 0 / 1 | 6/6 · 7/7 first pass | 116 / 36 | `17,472,418` / `14,548,337` (`<= 50 MiB`) |

- **Hosted retries, skips and seal-CI comparison:** All three engines agree between Playwright JSON and JUnit and keep both output roots within `50 MiB`. Firefox and WebKit skips increased from `29` to `48` because `beaa21079` gated `19` browser-independent MCP cases (`8` `mcp-fail-closed-security`, `4` `mcp-resources`, `7` `mcp-schema-fingerprint-negotiation`) to Chromium. Hosted Firefox retried once on `palette-native-accessibility.spec.ts:877` (`Configure Counter permits immediate Tab reopen at 320px`, `#fc-settings-heading` not found/focused within `10s`, passed on retry 1); hosted WebKit retried once on `accessibility-state-matrix.spec.ts:350` (`actual lifecycle wrapper needs-review retains immediate text and system-color cues`, `Nonempty text contrast inventory` received `0`, passed on retry 1). Separately, on identical code at seal commit `0cdbfcc27`, [Push CI #2102 (`53297932384`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53297932384/job/165066203845) failed WebKit under `--workers 4` (`one-at-a-time-execution-policy.spec.ts:68` failed 3/3 + `accessibility-state-matrix.spec.ts:350` `warning` flaked on the same contrast-inventory check). Verification and F7 review must examine `--workers 4` contention and `beaa21079`'s helper changes.
- **All six artifact ZIP SHA-256 digests verified against GitHub API (`match=True` `6/6`):**
  - [`frontcomposer-offline` (`18466183096`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18466183096): `343,686` B, `62a9f32bf550d9c3700ab697af3759ec06d89713e10b9d7dfd47d22d4a25915f`
  - [`epic-9-live-acceptance-artifacts` (`18466174688`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18466174688): `10,363,120` B, `03c9c6d7e5c2586e74436d8daf7dae3f17329b01748710fe6359eb089e70de57`
  - [`frontcomposer-integration` (`18466711982`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18466711982): `28,869` B, `6add78a31bc28123b12a4b6df99387128e4af6a37780b304d53fbac4867cf09d`
  - [`browser-regressions-linux-results-webkit-1` (`18466829686`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18466829686): `12,894,005` B, `f566edcf9ed83eded25ff0993d9e1c7c2a151eb32cdc2eefa241d7200b6ee098`
  - [`browser-regressions-linux-results-chromium-1` (`18468416994`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18468416994): `8,660,622` B, `c8ac93d1425c04c73e48f256facc4660ed1b4f53b82252d6940d27c7fddb6cbf`
  - [`browser-regressions-linux-results-firefox-1` (`18468471974`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/artifacts/18468471974): `12,226,437` B, `34dc19b5565869faae275a3c852a86ae6091950dbdc08940f57ddacf0083505c`
- **Separate / unrun workflows:** `Product qualification` (`qualification.yml`) has not run on `0d8a7a6fd`. [`Release` #755 (`53311642959`, `workflow_dispatch`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53311642959) was `in_progress` at inspection (`2027-01-02T14:50Z`) and remains separate from Story 17.32 push CI (no release authorization).
- **F8 audits passed under Node `v24.22.1` / `npm 11.19.1`; fresh written owner coverage REQUIRED (OPEN / BLOCKING).** Clean `npm ci`, `npm audit --json` and `npm ls playwright playwright-core cross-spawn --all` exited `0` with `0` vulnerabilities in both workspaces, and `beaa21079` changed the legacy `EndToEnd` lockfile from Playwright `1.65.1` to pinned `1.64.1`:
  - `tests/e2e/package-lock.json` — SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e` (`@playwright/test@1.64.1`, `playwright-core@1.64.1`, `cross-spawn@7.1.2`, `0` vulnerabilities; unchanged).
  - `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` — SHA-256 `04f07a4c0b083795121b913cc7e88274bd0a05226cd0eba527472f5f90ea5ce3` (`playwright@1.64.1`, `playwright-core@1.64.1` overridden, no `cross-spawn`, `0` vulnerabilities; **changed** from `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe`).
  - Prior owner confirmations covered only `4486ef32b`/`2f3e33125` + Builds `v6.24.3` and `97f09a0f2` + Builds `v6.25.0`. Fresh dated written confirmation from the FrontComposer E2E dependency owner (`@jpiquot`) is required for both lockfiles on `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` + Builds `v6.28.0` (`50bc1e26ce3771775bb7be1ad49bb38692de382a`).
- **F7 hosted independent PR review missing (OPEN / BLOCKING).** `commits/0d8a7a6fd2240fbd8be8944a993156a15d1ec95a/pulls` and `/comments` returned `[]`. The Dec 31 local AI-reviewer exception applied only to `97f09a0f2` + Builds `v6.25.0`. Release Owner and QA must supply an exact-head hosted PR, the fresh verification receipt, fresh F8 confirmation and green Push CI `53299252235` attempt 1 to the [independent reviewer](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt). Keep `F27`, `F36`, `F38` and `F47` open as individually non-blocking follow-ups under the Dec 27 owner decisions. Keep `17.33` held pending favorable review and separate authorization, `OI-16` open, `17.25` awaiting a fresh passing native receipt and `17.16` pending Product readiness.

**Scope and evidence.** No full local Release or browser matrix, native run or independent review ran in this PO replan. External evidence under `~/.local/state/fc-1732-replan-0d8a7a6fd-20270102T1450Z/` passed `sha256sum -c --quiet SHA256SUMS` for `29` files; manifest SHA-256 `ca556bb63b4e72b2e991356a255ce2e165664f936b03942ca914365f38b3fde1`.

## 28 December 2026 integrated verification on 97f09a0f2

**17.32 remains blocked. Hold 17.33 pending explicit F8 owner confirmation, an exact-head hosted PR, a favorable independent F7 review and separate authorization.** Full integrated verification ran `2026-12-27T21:13:28Z`–`2026-12-28T00:36:19Z` in clean detached `run-with-temp` copies under `$TMPDIR/FrontComposer` with only root-declared pins on Ubuntu 26.04 WSL2 x64, `.NET SDK 11.0.101`, `Node v24.22.1`, `npm 11.19.1`, `Playwright 1.64.1` (`1.65.1` legacy), `Python 3.14.4` and `PowerShell 7.6.2`. No self-review, commit, push, workflow dispatch/rerun, `17.33` start, Product acceptance or release occurred. All prior evidence and owner decisions remain preserved below.

### Frozen inputs, provenance and F13 replay

| Frozen input | Verified evidence |
| --- | --- |
| FrontComposer | [`97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243) (exact revision; never substituted `HEAD`). GitHub API authenticated as `jpiquot` via `GH_CONFIG_DIR="$HOME/.config/gh"` (with `GH_TOKEN`/`GITHUB_TOKEN` unset) and `gh auth git-credential`. |
| Actual push base = parent = policy seal | [`f060cf08786854c23704608cbde5b8cf9cdf60de`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f060cf08786854c23704608cbde5b8cf9cdf60de). [Push `56985490827`](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) at `2026-12-27T17:09:07Z` (`refs/heads/main`) changed only [`eng/dependency-governance.md`](../../../../../eng/dependency-governance.md#2026-12-27-eventstore-810-compatibility) (`+14/−0`). `eng/dependency-graph-policy.json`, selectors, consumer configuration and all ten root gitlinks are unchanged. |
| Hexalith.Builds `v6.25.0` | [`4abb324547789db4f304f0a56fda67b3f90f1866`](https://github.com/Hexalith/Hexalith.Builds/commit/4abb324547789db4f304f0a56fda67b3f90f1866) matches the GitHub `v6.25.0` tag object, committed gitlink, detached checkout and Actions reusable workflow `Hexalith/Hexalith.Builds/.github/workflows/ci.yml@v6.25.0`. |
| [17.24 baseline](../../../review-oi-16-story-17-24.md) | `~/.local/state/frontcomposer-17-24/candidate.bundle` (`2d2a135cfc749ae7ca920707bdab8073b2c98dcd` + Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`) passed `sha256sum -c inputs.sha256` (`7/7 OK`). Across `src samples tests`, `git diff --shortstat` covers `147` files (`+11,984 / −1,918`) and `git -c core.whitespace=cr-at-eol diff --check` returned `0` lines. Binary diff across `src samples tests Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json` has SHA-256 `9ebc6e17443040f9db699aa1a9ed69f47b95fcd7e51ff29ba4aa1b4874278965` (matches activation receipt). |
| F13 activation replay | Executed `acquire-catalogs`, `validate --commit`, `--root . diff --event push`, `acquire --destination "$TMPDIR/objects"` (fresh nonexistent path) and `--root "$TMPDIR/objects" diff --event push` with `base=f060cf08786854c23704608cbde5b8cf9cdf60de` and `c=97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`. All five exited `0` with `ok: true`; `validate` checked `76` edges and `9` selectors; both push diffs were byte-identical (`cmp` exit `0`) with `76` edges on each side, `changes: []`, `affected_modules: []` and evidence digest `341d6a89cf2546eee5e5a8a361ed57a76301923b810b275bd450aff0c444b59a` (matches activation receipt). |
| AppHost EventStore guard matrix | `python3 -B tests/eng/test_apphost_dependency_modes.py AppHostDependencyModeTests.test_eventstore_guard_checks_the_catalog_independently_of_forwarded_versions` passed `1/1` (`77.062s`): matching `8.0.0` and `8.1.0` catalogs pass, mismatches in both directions (`8.0.0` vs `8.1.0`) and unqualified versions (`8.1.0-preview.1`, `8.1.0.0`, `8.1.1`, `8.2.0`, `8.0.1`, etc.) fail. Pinned Builds `v6.25.0` still selects `8.0.0`. Isolated route-catalog gap, live dispatch and `16.3` runtime approval stay separate. |
| External evidence root (outside Git) | `~/.local/state/fc-1732-97f09a0f2-20261227T211328Z/` (`2,025` files verified by `sha256sum -c --quiet SHA256SUMS`; manifest SHA-256 `bb19445b282137b0876794959cc602403d1d0e3ca77ee1eea9ff184fce6c0091`). |

### Local `.NET`, guard, seal, Python and npm checks

Counts across focused DLL runs, `check.py` and the Release default lane overlap; do not sum them. All runs preserved original limits and the five default trait exclusions (`GovernanceBuild`, `Performance`, `e2e-palette`, `NightlyProperty`, `Quarantined`).

| Check | Command / scope | Result |
| --- | --- | --- |
| `.NET` tool security audit | `python3 -B eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit` | `exit 0` (`3` tools: `dotnet-serve@1.10.194`, `docfx@2.82.0`, `dotnet-stryker@5.1.0`; `139` bundled deps, `677` advisory packages, `min-severity=low`). |
| Stryker compatibility | `python3 -B -m unittest -v tests.eng.test_stryker_compat` | `exit 0`, `28` passed, `0` failed, `0` skipped (`4.978s`). |
| DocFX validation | `pwsh -NoProfile ./eng/validate-docs.ps1` | `exit 0` (`Docs validation passed`). |
| Analyzer identifier seal | `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` + direct `-method ...AnalyzerPolicy_IdentifierInventory_MatchesSeal` | `exit 0`; `3,863` test (`992ce6894c4dffbe2a4412f88c6507b9c123fca9b55da0aba453e9320c8a8fcf`) / `93` contract (`d06bdc08475e5475dcf9b5441e2143fdf8fe42f503ec71f937b23335467b8bb4`); seal method `1/1` passed (`15.118s`). |
| Focused Release DLLs (prior selectors) | Direct Release DLLs with `Shell.args` (`93` classes, incl. `ProductBuildContractTests`), `SourceTools.args` (`26`), `Testing.args` (`1`) from `~/.local/state/fc-1732-2f3e33125-20261227-091403/` | `Shell` `1,766/0/0` (`56.774s`), `SourceTools` `254/0/0` (`30.502s`), `Testing` `160/0/0` (`1.929s`); `0` errors/skips/unrun. |
| Focused Release DLLs (Step 2 Shell timeout/timer classes) | Direct Release DLL with `GovernanceProcessRunnerTests` (`5`), `AppHostNuGetAuditPolicyTests` (`4`), `MutationReportValidationTests` (`45`), `CommandTargetGeneratedFormTests` (`78`), `EventStoreClientTests` (`79`), `ReconnectionReconciliationCoordinatorTests` (`24`) | `235/0/0` (`788.108s`, `0` errors/skips/unrun). Confirmed `GovernanceProcessRunner` bounded subprocess/pipe waits (`10 s` / `120 s`), MSBuild node-reuse disable, `TimerTrackingFakeTimeProvider` deterministic timer registration, `249/250 ms` (`EventStoreClientTests`) and `29,999/30,000 ms` (`ReconnectionReconciliationCoordinatorTests`) boundaries. |
| Clean Builds guard | `python3 references/Hexalith.Builds/check.py` (clean detached copy, `DOTNET_PROCESSOR_COUNT=3`, `MSBUILDDISABLENODEREUSE=1`) | `exit 0`; `7,333` passed, `0` failed, `1` expected live skip (`LiveTwoTenantProductionAdapterTests`): CLI `393`, Contracts `308`, Contracts.UI `13`, Mcp `1,265`, Shell `5,146` (`1` skip, `18m45s`), Testing `208` (`21s`). |
| Serial Release default lane | `DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --max-parallel-test-modules 1` with 5 trait exclusions, `--report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing` | `exit 0`; `9,480` passed, `0` failed, `0` skipped (`40m43s`); `8` TRX + `8` valid Cobertura files (CLI `393`, Contracts `308`, Contracts.UI `13`, Mcp `1,265`, Shell.Bench `1`, Shell `5,137`, SourceTools `2,155`, Testing `208`). Targeted checks in TRX: `CleanTemporaryConsumer_` `1`, `InformationDisabledOversizedIdentifiers` `2`, `AnalyzerPolicy_IdentifierInventory_MatchesSeal` `1`, `EmptyFallbackAfterSingleLocalRow` `4`, `EmptyFallbackPreserves` `1`, `StandalonePageInfersFilterOnly` `8`, `UnchangedReadRestoresMissingPage` `2`, `FcLifecycleWrapperThresholdTests` `52`, `RestoredBadgeFilter_PartialSeed` `2`, `ProductBuildContractTests` `10`. F47 (`--max-parallel-test-modules 2`) remains unrun/open. |
| Python graph & AppHost suites | `DOTNET_PROCESSOR_COUNT=8 python3 -B -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph` | `exit 0`; `240` passed, `0` failed, `2` expected SDK 11 catalog skips (`Timesheets net10`, `Platform SDK4.2`) in `402.176s` (unchanged `300 s` Debug AppHost limit passed). |
| Browser workspace audits (Node `v24.22.1`, npm `11.19.1`) | `npm ci`, `npm audit --json`, `npm ls playwright playwright-core cross-spawn --all` in `tests/e2e` and `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd` | Both exited `0` with `0` vulnerabilities (`info/low/moderate/high/critical = 0`). `tests/e2e`: lock SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e`, `@playwright/test@1.64.1`, `playwright-core@1.64.1`, `cross-spawn@7.1.2` (under `cross-env@10.1.0`). `EndToEnd`: lock SHA-256 `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe`, `@playwright/test@1.65.1`, no `cross-spawn`. |

**F8 · Missing written owner confirmation (OPEN).** Technical audits are clean and both lockfile SHA-256 digests are unchanged, but Jérôme Piquot's [December 27 acknowledgement](#f8--written-dependency-acknowledgement) named only `4486ef32b` and `2f3e33125` with Builds `v6.24.3`. No external message was posted and consent is not inferred. **Exact owner request for FrontComposer E2E dependency owner (`@jpiquot`):** confirm in writing that both lockfiles — `tests/e2e/package-lock.json` (`a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e`, Playwright `1.64.1`, `cross-spawn@7.1.2`, `0` vulnerabilities) and `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` (`99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe`, Playwright `1.65.1`, no `cross-spawn`, `0` vulnerabilities) — are acknowledged for `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` with `Hexalith.Builds` `v6.25.0` (`4abb324547789db4f304f0a56fda67b3f90f1866`).

### Local and hosted browser matrices, standalone probes and AE/AM reconciliation

Each local engine ran sequentially (one engine at a time) inside its own detached `run-with-temp` checkout within a 60-minute budget including setup (`Counter.Web` Release with `-p:EmitCompilerGeneratedFiles=true`, `Cli` Release, `Counter.Web` Debug `--disable-build-servers`, `CI=true`, `ASPNETCORE_ENVIRONMENT=Test`, `Hexalith__FrontComposer__Specimens__Enabled=true`, `Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000`, `--workers 2`, fresh IDs `local-1732-97f09a0f2-20261227T211328Z-linux-$ENGINE`). Discovery via `npx playwright test --list --project=$ENGINE --reporter=list` confirmed `862` tests in `47` files per engine. JSON, JUnit, HTML reports and attachments were preserved before running any separate probes.

| Run & engine | Discovered | First pass | Recovered | Final failures | Skipped | Retries | Interrupted / Unrun | `test-results` / `playwright-report` bytes | Validators & helpers |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| Local Chromium (`27m0s`) | `862` | `857` | `1` | `0` | `4` | `1` | `0` / `0` | `16,163,634` / `12,683,504` (`<= 50 MiB`) | `typecheck`, `55` Node, `4` FC-NIP, `1` settings, legacy `6/6` + `story2.2:e2e`, `32` evidence, `a11y-artifacts`, `visual-governance` all `exit 0` |
| Local Firefox (`29m7s`) | `862` | `833` | `0` | `0` | `29` | `0` | `0` / `0` | `17,077,744` / `11,402,527` (`<= 50 MiB`) | `typecheck`, `55` Node, `4` FC-NIP, `1` settings, `32` evidence, `a11y-artifacts`, `visual-governance` all `exit 0` |
| Local WebKit (`28m29s`) | `862` | `833` | `0` | `0` | `29` | `0` | `0` / `0` | `14,302,826` / `9,978,816` (`<= 50 MiB`) | `typecheck`, `55` Node, `4` FC-NIP, `1` settings, `32` evidence, `a11y-artifacts`, `visual-governance` all `exit 0` |
| Hosted [Chromium `161245981067`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981067) | `862` | `858` | `0` | `0` | `4` | `0` | `0` / `0` | `15,844,031` / `11,018,399` (`<= 50 MiB`) | `success`; JUnit `862/0/4` agrees; `6/6` held included |
| Hosted [Firefox `161245981019`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981019) | `862` | `833` | `0` | `0` | `29` | `0` | `0` / `0` | `17,091,119` / `11,459,837` (`<= 50 MiB`) | `success`; JUnit `862/0/29` agrees; `6/6` held included |
| Hosted [WebKit `161245981122`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981122) | `862` | `833` | `0` | `0` | `29` | `0` | `0` / `0` | `14,285,196` / `10,004,792` (`<= 50 MiB`) | `success`; JUnit `862/0/29` agrees; `6/6` held included |

- **Retry & skip reconciliation.** Local Chromium had `1` recovered retry on `specs/shell-chrome.spec.ts:123` (`default logo opt-in renders a decorative logo between hamburger and title`): attempt 0 failed at line `136` (`expect(order.logoBeforeTitle).toBe(true)` received `false`, `320 ms`), retry 1 passed in `351 ms`; hosted Chromium passed first try (`0` retries). Local Firefox, local WebKit and all three hosted engines had `0` retries. All six runs skipped the exact same `4` opt-in/live cases (`1` `epic-9-fresh-row-acceptance.spec.ts` + `3` `full-topology-readiness.spec.ts`); Firefox and WebKit each skipped `24` Chromium-only cases plus `1` capability skip (`corner-shape:bevel` on Firefox, expanded overflow clip margins on WebKit). All six matrices passed `6/6` held rejection cases first try.
- **Separate standalone probes (zero retries, overlapping full matrices, run in a separate disposable checkout):**
  - **WebKit 6 held rejection cases (`--workers=1 --retries=0`):** `npx playwright test specs/projection-command-announcements.spec.ts --project=webkit --grep 'in-flight Rejected blocked (same form|lower edge|move away)' --workers=1 --retries=0` passed `6/6` (`0` failed/skipped/retries, `95.2s`). All `6` `command-focus` attachments recorded matching `ownerHistory == formHistory` (`4` entries each), `unavailable: []` (`0` missing observations) and conservative terminal focus contrast bound `11.42:1` (`11.4199`, min `3:1`), verifying same form, `14 px` lower-edge clearance, move-away preservation, `View active command` recovery, Tab to `Edit and retry`, Amount `2` and Note `OI16`. WebKit covers media rules only; scripted alignment and held rejection remain distinct from unheld outcomes, expiry, grid, navigation, Metadata, recovery and native delivery.
  - **F25 published `HFC1002` regression (`--workers=1 --retries=0`):** direct `curl` returned HTTP `200` at canonical `https://hexalith.github.io/FrontComposer/diagnostics/HFC1002` (body SHA-256 `c0f272e1f8f76568a942959747825c9dcf2528bad17d417f3be144ae4c65f6ff`, containing `HFC1002`, `Unsupported field type` and `How To Fix`). `FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0` passed `2/2` (`320×225` and `1280×900`, `0` skipped/retries, `8.6s`).
  - **Focused zero-retry (`18/18` per engine) & disposable `independent.spec.ts` (`12/12` per engine):** passed `0` failed/skipped/retries on Chromium, Firefox and WebKit. Initial palette cleared the lower edge by `1.000` / `1.883` / `1.000` CSS px (`overflow = -1` / `-1.883` / `-1`); all `4` Reset probes per engine wrote `No counters match these filters.` once; deadline wrapper remained neutral (`role: null`, `label: null`); all `6` confirmation expiry paths per engine ended on `Batch Increment`.
- **AE-01–09 & AM-01–32 reconciliation:** Local and hosted matrices each produced `116` authoritative states (`58` Light, `58` Dark) and `36` `wcag22aa` axe reports per engine (`108` local + `108` hosted reports total) with `0` blocking (serious/critical), `0` reportOnly and `0` unknown axe results. Local targets: `10,266` Chromium, `10,266` Firefox, `10,264` WebKit (`0` target failures); only the `4` measured `24 px` `Spacing` exceptions matched across both themes — Compact radio `16×16` (`22.645` px), Comfortable radio `16×16` (`39.0` px), Roomy radio `16×16` (`24.527` Chromium/Firefox, `29.761` WebKit) and Counter breadcrumb (`61.578×16`, `161.0` Chromium; `67.717×17`, `161.5` Firefox; `67.705×16`, `161.5` WebKit). Contrast minima (Light/Dark, `0` failures): normal text `5.195 / 5.204`, large text `11.983` (`8.275` WebKit), icons `4.737 / 4.421`, owner boundaries `5.540 / 3.902`, owner cues `5.203 / 4.214`, `systemBoundaries` `21`, `systemCues` `11.32` (Chromium) / `21` (Firefox). `reducedMotion` `116/116` and `systemFocus` `measured` `116/116` (`0` failures) on all three engines; `forcedColors` `116/116` `painted system palette` on Chromium/Firefox vs `116/116` `unsupported authored-color replacement; media rules only` on WebKit.
- **Explicit unknowns, platform limits and gaps:** `3` full-topology readiness specs remain skipped/unverified in standard local and push-CI browser lanes; live non-simulated SignalR loss/recovery (`F27`) remains unverified; WebKit forced-colors authored replacement is unsupported; Linux CSS viewports (`320×225`) do not prove actual Windows Firefox `400%` zoom (`AE-02`/`F26`), Windows high-contrast paint, `900 px` native cases, NVDA browse-mode focus paint (`F29`), keyboard/speech overlap (`F30`), repeated native context (`F31`/`F32`), live vs mounted terminal speech (`F33`) or deadline speech cancellation/human listening (`F10`).

### Four independent decisions prepared for F7 review

| Pending decision | Disposable probe & observed result on `97f09a0f2` + Builds `4abb32454` | Question for independent reviewer |
| --- | --- | --- |
| **F39** · Framework 17.28 | Ran unmodified `RestoredBadgeFilter_PartialSeed_WaitsForProvider` first in a clean detached copy (`providers.sh` / `providers.log`): passed `2/2` (`0.919s`, `0` errors/skips). Matching and nonmatching partial seeds waited for the provider before claiming zero. | Can any other supported restored partial seed dismount the provider and report a false zero? |
| **F34** · Framework 17.28 | Added `held.cs` (`held.diff` SHA-256 `9eb4ea2a00de54826417c45d9a3448214d7470437bcd7645a62b679f27f769d9`, `0` changes under `src samples`) and ran `ReplanHeldProvider(true)`: passed (`1/1`), A → held B → A advanced generation and emitted exactly two AM-27 notices; late B did not replace A. | Can late B still replace A or suppress the second AM-27 after A → held B → A? |
| **F35** · Framework 17.28 | In the same `ReplanHeldProvider(false)` run: passed (`1/1`, total `2/2` in `0.677s`). A second grid mounted during the same pending refresh stayed silent until both settled with one shared AM-27. | Can a second mount during same-request refresh announce early, twice or never? |
| **17.27** · Framework & QA | Copied `owner-timing.spec.ts` and `owner.config.ts` from `~/.local/state/fc-1732-owners-2f3e33125-pEcquKF7/` into a separate detached copy and ran `npx playwright test -c owner.config.ts specs/owner-timing.spec.ts --project=webkit --workers=1 --retries=0 --repeat-each=6`: passed `12/12` (`0` failed/skipped/retries, `56.9s`). In all `12` trials `focusin` preceded `input`: `immediate` delta `5–12 ms` (`[5, 9, 12, 11, 5, 11]`), `focus-ready` delta `28–42 ms` (`[28, 38, 39, 38, 42, 36]`). Every trial read `Keyboard Shortcuts` at `input` on revision `3` and settled at completed search revision `4` with `CounterProjection` selected and valid `controlsActualListbox` / `ownsSelectedOption` relationships. Across all three sources (`4486ef32b`, `2f3e33125`, `97f09a0f2`), all `36/36` comparison trials entered text after focus; no trial tested pre-focus input. | Compare immediate vs focus-ready input at completed search revision and decide whether a pre-focus control is needed (earlier retry remains unexplained). |

### Hosted push CI `52142735365` attempt 1 reconciliation

[Push CI run `52142735365`, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) concluded `success` (`2026-12-27T17:09:09Z`–`18:26:13Z`) on exact `head_sha=97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` with `Hexalith/Hexalith.Builds/.github/workflows/ci.yml@v6.25.0` (`4abb324547789db4f304f0a56fda67b3f90f1866`):

- **Jobs (`6` passed, `1` conditional skip):** [`ci / Build and tests` (`161235238789`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161235238789) `success`; [`custom-browser-regressions (chromium)` (`161245981067`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981067) `success`; [`custom-browser-regressions (firefox)` (`161245981019`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981019) `success`; [`custom-browser-regressions (webkit)` (`161245981122`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981122) `success`; [`custom-test-source-router` (`161245981181`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981181) `success`; [`custom-epic9-live-acceptance` (`161245981035`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981035) `success` (`1/1` live Chromium fresh-row passed first try in `25.55s`, `0` retries — kept strictly separate from prior `c5452b1d3` `ERR_NETWORK_CHANGED` navigation retries and the matrix skips); [`ci / Restore owned CI/CD content` (`161245981989`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981989) `skipped` (conditional; no owned CI/CD drift).
- **All six artifact ZIP digests verified against GitHub API (`match=True` `6/6`):**
  - [`frontcomposer-offline` (`17990591591`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17990591591): `343,782` B, SHA-256 `8f3aedabdcd55512a612ccd02421190fd2995b71d23add15c23ddc6c75e12add` (`status: passed`, `7` offline steps).
  - [`epic-9-live-acceptance-artifacts` (`17990904449`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17990904449): `10,636,691` B, SHA-256 `19e6efabb886cffd42a02c79ae3b4893211bcbf5bcf29117fa71aa5a68e194fe` (`candidateCommit: 97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`, `1` expected / `0` flaky).
  - [`frontcomposer-integration` (`17991001246`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17991001246): `28,934` B, SHA-256 `c6a94f3c3580431e55c69eafea34955b8624f3ec3d8d7471322887cd9d056694` (`status: passed`, `2` integration steps).
  - [`browser-regressions-linux-results-webkit-1` (`17991918806`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17991918806): `6,259,682` B, SHA-256 `5aa5e42d914bdfd857eccaf18dcdbcbbd1b22ff0eaca3d087febdc0c851a134e`.
  - [`browser-regressions-linux-results-chromium-1` (`17992891075`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17992891075): `8,661,048` B, SHA-256 `8ffc6d11aade9086e9a3c83ccfb1b6f1a0082c3cf5818a4c06d7e43d10ab6592`.
  - [`browser-regressions-linux-results-firefox-1` (`17993346440`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17993346440): `8,996,105` B, SHA-256 `dd9e2096ebfeafadacf4a7b7aaaf877fafb0543d49fc9f20461f63ec325303b0`.
- **Unrun / separate workflows:** These six artifacts contain no dedicated dependency release handoff. `Product qualification` (`qualification.yml`) and `Release` (`release.yml`) remain unrun on `97f09a0f2`. No workflow dispatch or rerun was triggered here.

### Independent F7 handoff readiness and remaining blockers

- **F7 · Hosted PR and independent review (OPEN / BLOCKING):** `commits/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243/pulls` and `/comments` both returned `[]`. Release Owner and QA must supply an exact-head hosted PR for `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` (or, if a replacement commit is required, return its actual history for replan and repeat verification, CI and review) alongside this receipt and green [push CI `52142735365`, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) to the independent reviewer using the [independent F7 review prompt](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt).
- **F8 · Dependency owner written confirmation (OPEN / BLOCKING):** Clean audits and lock hashes verified above; await written owner confirmation naming `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` + Builds `v6.25.0` (`4abb324547789db4f304f0a56fda67b3f90f1866`).
- **Four non-blocking open follow-ups (retained under [December 27 owner decisions](#open-follow-ups)):** `F27` (QA 17.31 real SignalR loss/recovery), `F36` (Framework 17.28 delayed focus beyond `750 ms`), `F38` (Framework 17.30 adopter veto without focus handling), and `F47` (CLI, governance, telemetry and palette owners concurrent `--max-parallel-test-modules 2` stability).
- **Native hold:** Keep Story `17.32` **blocked** and Story `17.33` **held** pending explicit F8 owner coverage, an exact-head hosted PR, a favorable independent F7 review (including reasoned dispositions of `F34`, `F35`, `F39` and `17.27` timing) and separate authorization. Reserve `F10`, `F26` actual zoom and `F29`–`F33` for Windows NVDA with Firefox at `100%`, actual `400%` and `900 px`. Keep `OI-16` open, `17.25` pending a fresh passing native receipt and `17.16` pending Product readiness.

## 27 December 2026 EventStore 8.1.0 activation

**17.32 remains blocked.** [Fresh integrated verification](story-review-the-integrated-accessibility-corrections.md#verification-prompt) can proceed. This PO check supersedes the activation request for `c5452b1d3`. All previous results and [owner decisions](#27-december-2026-owner-decisions) retain their original scope.

| Frozen input | Verified provenance |
| --- | --- |
| FrontComposer | [`97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243) on main. [Push 56985490827](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) at 17:09:07 UTC changed only [dependency governance](../../../../../eng/dependency-governance.md#2026-12-27-eventstore-810-compatibility). |
| Actual push base | [`f060cf08786854c23704608cbde5b8cf9cdf60de`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f060cf08786854c23704608cbde5b8cf9cdf60de) is both immediate parent and latest first-parent policy change. The activation leaves selectors, consumer configuration, policy and all ten gitlinks unchanged. |
| Hexalith.Builds v6.25.0 | [`4abb324547789db4f304f0a56fda67b3f90f1866`](https://github.com/Hexalith/Hexalith.Builds/commit/4abb324547789db4f304f0a56fda67b3f90f1866) matches the GitHub tag, gitlink, detached checkout and Actions reusable workflow. Use the committed pins. All ten shared checkouts differed. |
| 17.24 baseline | All seven bundle inputs passed `sha256sum -c`. From `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`, `git diff --check` passed across `src samples tests`, 147 files (+11,984 / −1,918). With the [same build and policy paths](#27-december-2026-replacement-verification), binary diff SHA-256 `9ebc6e17443040f9db699aa1a9ed69f47b95fcd7e51ff29ba4aa1b4874278965`. |

### F13 dependency comparison passed

[Seal push 56983895915](https://github.com/Hexalith/Hexalith.FrontComposer/compare/c5452b1d325d2df32677649a430eb75595533c2b...f060cf08786854c23704608cbde5b8cf9cdf60de) at 16:57:18 UTC started at `c5452b1d325d2df32677649a430eb75595533c2b`, before the intervening story record `625ea8ed1`. Replaying that push exited 1 with `consumer Compile/ProjectReference configuration changed from its sealed source projection`. The seal could not authorize itself. Preserve the [earlier selector failure](#dependency-policy-and-provenance) separately.

The documentation-only child passed the [activation replay](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal) in a detached `run-with-temp` copy. With a previously nonexistent object destination, all five graph commands returned exit 0 and `ok: true`. Validation covered 76 edges and nine selectors. Both push comparisons were byte-identical with 76 edges on each side, zero changes and zero affected modules. Evidence digest `341d6a89cf2546eee5e5a8a361ed57a76301923b810b275bd450aff0c444b59a`.

```bash
base=f060cf08786854c23704608cbde5b8cf9cdf60de
c=97f09a0f2969d4a59719fcf261ea8ee3bf4c1243
python3 -B eng/dependency_graph.py acquire-catalogs --event-base "$base" --candidate "$c"
python3 -B eng/dependency_graph.py validate --commit "$c"
python3 -B eng/dependency_graph.py --root . diff --event push --event-base "$base" --candidate "$c"
python3 -B eng/dependency_graph.py acquire --event-base "$base" --candidate "$c" --destination "$TMPDIR/objects"
python3 -B eng/dependency_graph.py --root "$TMPDIR/objects" diff --event push --event-base "$base" --candidate "$c"
python3 -B tests/eng/test_apphost_dependency_modes.py AppHostDependencyModeTests.test_eventstore_guard_checks_the_catalog_independently_of_forwarded_versions
```

The guard test passed 1/1 on SDK 11.0.101. Matching 8.1.0 catalogs are supported. Builds still selects 8.0.0 and rejects forwarding 8.1.0 alone. The [isolated route-catalog failure](../../../eventstore-8-1-compatibility-result.md#isolated-runtime), live dispatch and 16.3 runtime approval remain separate. The six CI artifacts contain no dedicated dependency release handoff. No Quality, Product qualification, release or publication approval follows from this comparison.

### CI 52142735365 and outstanding decisions

[Push CI #2088, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) **passed** 17:09:09–18:26:13 UTC. Six jobs passed and conditional owned-content restore skipped. [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161235238789) recorded 7,333 Stage 3 passes and one provisioned two-tenant skip. Shell passed 5,146 in 4m16.907s and Testing passed 208. The prior timeout did not recur. [Source router](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981181) passed. [Epic 9 live fresh-row](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981035) passed first try, separately from the prior navigation retries and matrix skips.

| Hosted engine | Selected | Passed first try | Skipped | Failures / retries | Held rejection included |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Chromium](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981067) | 862 | 858 | 4 | 0 / 0 | 6/6 |
| [Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981019) | 862 | 833 | 29 | 0 / 0 | 6/6 |
| [WebKit](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981122) | 862 | 833 | 29 | 0 / 0 | 6/6 |

All six archive digests matched GitHub. Each browser JSON matched the candidate and attempt, agreed with JUnit and accounted for every case. Both output roots per engine stayed under 50 MiB. All engines skipped the separate live case and three full-topology cases. Firefox and WebKit each skipped 24 Chromium-specific cases and one unsupported capability, bevel corners and expanded overflow clip margins respectively.

- **F8 audits passed, owner coverage pending.** In both browser workspaces, `npm ci`, `npm audit --json` and `npm ls playwright cross-spawn --all` passed on Node 24.22.1 and npm 11.19.1 with zero vulnerabilities. The [lock hashes and trees](#f8--written-dependency-acknowledgement) match, including E2E Playwright 1.64.1 with cross-spawn 7.1.2 and Shell EndToEnd 1.65.1 without cross-spawn. Jérôme Piquot acknowledged only `4486ef32b` and `2f3e33125` with Builds v6.24.3. Require explicit written coverage of both locks on the pair above.
- **F7 independent hosted review missing.** The run and commit queries returned no associated PR and the commit had no comments. Release Owner and QA must supply an exact-head PR and fresh verification receipt for the [independent reviewer](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt). Require reasoned dispositions of [F34, F35, F39 and 17.27 timing](#independent-hosted-review-handoff-f7). Keep [F27, F36, F38 and F47](#open-follow-ups) open and individually non-blocking. [F25 remains resolved](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help). Hold 17.33 until the review is favorable, all blockers clear and separate authorization is given.

**Scope and evidence.** No full local Release or browser matrix, native run or independent review in this replan. The prior 30-file manifest reverified. New evidence under `~/.local/state/fc-1732-replan-97f09a0f2-h0zR5yF7/` passed `sha256sum -c --quiet SHA256SUMS` for 28 files. Manifest SHA-256 `b9aaa680053e1bf071ebb6bead97f226ddf6721924b3a5940b5bdcae2deed8ec`.

## 27 December 2026 main and Builds v6.25.0

**17.32 blocked.** [Verification and independent review prompts](story-review-the-integrated-accessibility-corrections.md#27-december-2026-replan-for-builds-v6250) govern the next pickup. This is a PO reconciliation with targeted checks. The earlier failed [52080233100](#hosted-ci-on-the-replacement), successful [51967603068](#26-december-2026-verification) and native [17.24 baseline](../../../review-oi-16-story-17-24.md) retain their original scope.

### Dependency policy and provenance

| Input | Observation |
| --- | --- |
| [Main push 56964628009](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) at 14:31:24 UTC | [Three commits](https://github.com/Hexalith/Hexalith.FrontComposer/compare/8f890d2531b7ec65e228459d8c0277b71fc9d8c9...c5452b1d325d2df32677649a430eb75595533c2b) from `8f890d2531b7ec65e228459d8c0277b71fc9d8c9` to `c5452b1d325d2df32677649a430eb75595533c2b`. Immediate parent `8253fe2a4` is inside the push. |
| [Builds v6.25.0](https://github.com/Hexalith/Hexalith.Builds/commit/4abb324547789db4f304f0a56fda67b3f90f1866) | Tag, checkout, gitlink and Actions reusable workflow match `4abb324547789db4f304f0a56fda67b3f90f1866`. CiCd delivered this pin in `8f890d253`. The [new seal](../../../../../eng/dependency-governance.md#2026-12-27-builds-v6250-eventstore-800-cohort) qualifies EventStore 8.0.0 after the v6.24.5 cohort and source refresh. Runtime approval stays with 16.3. |
| Local 17.24 bundle | All seven inputs matched. `git diff --check` passed across `src samples tests`, 147 files (+11,971 / −1,918). With the [same additional build and policy paths](#27-december-2026-replacement-verification), binary diff SHA-256 `93ebac3894d5215ca6a1347db081cf822ed07e594a4db73747d39a1515059530`. Rechecked the previous 2,047-file manifest successfully. |

**F13 remains blocking.** The committed graph validates under its own policy. The actual push comparison fails under the previous policy. These checks are independent of the hosted product jobs.

```bash
c=c5452b1d325d2df32677649a430eb75595533c2b
base=8f890d2531b7ec65e228459d8c0277b71fc9d8c9
run-with-temp python3 eng/dependency_graph.py --root . validate --commit "$c"
# Exit 0, 76 edges
run-with-temp python3 eng/dependency_graph.py --root . diff --event push --event-base "$base" --candidate "$c"
# Exit 1, consumer projection root source selectors changed
```

Dependency governance and Release own [activation and replay](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal). Keep the seal as both immediate parent and actual push base of a separate documentation-only child. Preserve policy, selectors, configuration and pins. If main advances first, return the actual history to those owners. Qualification, review and CI must converge on one successor. No activation or workflow dispatch occurred here.

### CI and focused checks on c5452b1d3

[CI 52123212819, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/attempts/1) **succeeded** on main, 14:31:26–15:38:48 UTC. Six jobs passed, conditional owned-content restore skipped. [Test source router](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161182024533) passed. [Epic 9 live fresh-row acceptance](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161182024557) passed on retry 2 after two `net::ERR_NETWORK_CHANGED` errors at `page.goto('/counter')`. QA should retain this flake separately from F27 and the matrix.

| Hosted engine | Selected | First pass | Skipped | Failed / retries | Held rejection |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Chromium](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161182024543) | 862 | 858 | 4 | 0 / 0 | 6/6 |
| [Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161182024654) | 862 | 833 | 29 | 0 / 0 | 6/6 |
| [WebKit](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161182024544) | 862 | 833 | 29 | 0 / 0 | 6/6 |

All three archive digests matched GitHub. Playwright JSON matched the SHA and attempt, JUnit counts agreed and both output roots per engine stayed under 50 MiB. All engines skipped the separately run live case and three full-topology cases. Firefox and WebKit each skipped 24 Chromium-specific cases and one unsupported capability (bevel corners and expanded overflow clip margins respectively). The 18 held cases are included in these counts.

- **Shell and QA.** [605d9af0b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/605d9af0b4d76f3a0c32b62a4ad8f5fbc0747009) bounds process, pipe and acknowledgement waits, uses GovernanceProcessRunner, disables MSBuild reuse for affected subprocesses and waits for timer registration before advancing fake time. [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/job/161172651301) passed. Stage 3 ran 14:35:17–14:40:38 UTC, 7,333 passed, zero failed. Shell took 3m32.699s with 5,146 passes and one provisioned two-tenant skip. Testing then passed 208/208. The prior 6,797.71 s timeout did not recur. Its cause remains unproven. Preserve the seed replay and original limits.
- **Framework and QA, 17.29.** [8253fe2a4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8253fe2a42c807182cf159e5d021c43c4a628e93) observes the focused refresh action’s prompt alongside its connection host when AM-17 wraps. The [earlier WebKit retry](#browser-and-accessibility-results-on-the-replacement) showed a 16 px shift before rejection. The [focused WebKit command](story-review-the-integrated-accessibility-corrections.md#verification-prompt) passed 6/6 locally with no skips or retries. All six `command-focus` attachments had matching histories, no missing observations and a terminal contrast bound of 11.42:1. WebKit exercised media rules only. At 320×225 with forced colors off and on, check same form, 14 px lower-edge clearance and Shift+Tab away. Require the whole Start over ring or preserved View active command through the warning, View at removal, focus contrast ≥3:1, Tab to Edit and retry, Amount 2, Note OI16 and matching owner/form histories. Scripted alignment and held rejection cannot prove unheld or native behavior.
- **F8, dependency owner.** Both lockfile hashes match the [written acknowledgement](#f8--written-dependency-acknowledgement). Fresh `npm ci`, `npm audit --json` and dependency listings on Node 24.22.1 / npm 11.19.1 gave zero vulnerabilities in both workspaces. E2E retains Playwright 1.64.1 and cross-spawn 7.1.2. Shell EndToEnd retains Playwright 1.65.1 without cross-spawn. Jérôme Piquot named `4486ef32b` and `2f3e33125` with Builds v6.24.3 only. Confirm coverage on the final pair.
- **F25 resolved.** [Deployment, HTTP 200 and both live Firefox sizes](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) closed CiCd #46 and FrontComposer #141. Recheck the public article as a regression. The earlier [Product qualification](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52087520195) finished with failed happy-1, happy-2 and aggregate mutation jobs on `2f3e33125`. Keep that and the [Release failure](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52084039913) separate.

**F7 missing.** At 15:40 UTC the run and commit lookup returned no associated PR and the commit had no comments. Require a hosted independent verdict on [F34, F35, F39 and the 17.27 timing comparison](#evidence-awaiting-independent-disposition). [F27, F36, F38 and F47](#open-follow-ups) remain open and individually non-blocking under the owner decision. Neither the Shell run nor the focus change closes them. Maintain the native hold pending all gates and separate authorization.

**Evidence outside Git.** `~/.local/state/fc-1732-replan-c5452b1d3-3HBt8wH0/` holds 30 files verified against `SHA256SUMS`, manifest SHA-256 `f15df8ef903862588bbec9b0092f2e56e42c10795dc5f53e9b662f2a9a961e20`. Initial `npx playwright test --list --reporter=list` exited 1 in an incomplete copy missing Builds and the generated descriptor. After restoring the pinned root checkouts and building Counter.Web Release with `-p:EmitCompilerGeneratedFiles=true`, discovery returned 862 per engine. No full local matrix or serial Release rerun in this replan. Concurrent uncommitted EventStore 8.1 work is outside this candidate.

## 27 December 2026 replacement verification

**Blocked. [Matching CI failed](#hosted-ci-on-the-replacement) and F7 has no independent hosted review. Hold 17.33.** [F25 passed at both sizes](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help). The deployment resolved the December 26 HTTP 404. [CiCd #46](https://github.com/Hexalith/Hexalith.CiCd/issues/46#issuecomment-8116722411) and [FrontComposer #141](https://github.com/Hexalith/Hexalith.FrontComposer/issues/141#issuecomment-8116722846) closed as completed. The [December 27 owner decisions](#27-december-2026-owner-decisions) apply to this pair. Pages approval covers the site only.

| Frozen input | Evidence |
| --- | --- |
| FrontComposer | [`2f3e33125ac13f794d391e5eaf3915aef389294e`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2f3e33125ac13f794d391e5eaf3915aef389294e) |
| Hexalith.Builds v6.24.3 | [`f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`](https://github.com/Hexalith/Hexalith.Builds/commit/f2b7186a7c9e95a74236320d12aa7ef2db4b38e5) matches tag, gitlink, detached checkout and hosted reusable workflow. |
| Push | [Main activity](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) 56919457418 at 08:16:57 UTC, from first parent `4486ef32b385927f674c2fc0e76ed4459dd3ec5a`. The [six-file delta](https://github.com/Hexalith/Hexalith.FrontComposer/compare/4486ef32b385927f674c2fc0e76ed4459dd3ec5a...2f3e33125ac13f794d391e5eaf3915aef389294e) covers two lifecycle and telemetry sources, two tests and two backlog records. |
| [17.24 baseline](../../../review-oi-16-story-17-24.md) | Local `~/.local/state/frontcomposer-17-24/candidate.bundle` at `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. All seven `inputs.sha256` checks passed. The integrated diff under `src samples tests` covers 140 files (+11,773 / −1,851). `git diff --check` passed. |
| Evidence outside Git | `~/.local/state/fc-1732-2f3e33125-20261227-091403/` contains the commands, selectors, reports and `integrated.diff`. SHA-256 of `git diff --binary <17.24> <replacement> -- src samples tests Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json` is `06fcf39275bd18f86f93fbf75bff2bf91d0a68ff8e1bab8620ef1cf06ebff50e`. |

### Verification & AC Proof

Used detached `run-with-temp` checkouts without overlays on Ubuntu 26.04 WSL2 x64, SDK 11.0.101, Node 24.22.1, npm 11.19.1, Playwright 1.64.1, Python 3.14.4 and PowerShell 7.6.2. Separate disposable probes ran outside the acceptance suites. Counts overlap. See [Release commands](#reproduction) with the selectors in this run's `Shell.args`, `SourceTools.args` and `Testing.args`. The external scripts record the expanded flags.

| ID | Implementation and executed check | Observed result |
| --- | --- | --- |
| R1 · replacement and F13 | `qualify.sh` ran `python3 eng/dependency_graph.py --root . validate --commit "$c"`, `acquire-catalogs`, `acquire` and `diff --event push --event-base "$base" --candidate "$c"` on the checkout and acquired objects. | All exited 0. Both comparisons returned identical evidence, 76 edges, no changes or affected modules. Policy unchanged since seal `884e24f06`. The [earlier activation and historical failures](#step-5-qualification-vs-separate-historical-graph-replays) stay separate. |
| R2 · regression | `release-clean.sh` ran the full solution Release default lane with `DiffEngine_Disabled=true`, five standard trait exclusions, `--max-parallel-test-modules 1` and `--no-artifact-post-processing`. | 9,480 passed, 0 failed, 0 skipped in 20m10s. Eight TRX and eight Cobertura files parsed. CLI 393, Contracts 308, Contracts.UI 13, Mcp 1,265, Shell.Bench 1, Shell 5,137, SourceTools 2,155, Testing 208. |
| R2 · focused | Direct Release DLLs with `-class` for Shell (93 classes including telemetry), SourceTools (26) and Testing (1). `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` | 1,766 / 254 / 160 passed with no errors, failures, skips or unrun cases. Inventory 3,863 test and 93 contract identifiers. Seal test passed. |
| R3 · discrimination | `verify-trx.py` checked individual Release outcomes. See the [provider probes and controls](#independent-hosted-review-handoff-f7). | Both allocation cases, 52 lifecycle thresholds, five empty fallback cases, ten request length cases and both restored badge cases passed. Review of negative controls remains with F7. |
| R4 · dependencies | `live.sh` ran `npm ci`, `npm audit --json` and dependency listings in both workspaces plus E2E `npm run typecheck`. `python3 -B eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit`, `python3 -B -m unittest -v tests.eng.test_stryker_compat` and `pwsh -NoProfile ./eng/validate-docs.ps1`. | Both audits returned zero vulnerabilities. The two lock digests and versions match [F8](#f8--written-dependency-acknowledgement). Typecheck, tool audit (3 tools, 139 dependencies), Stryker 28/28 and DocFX passed. |
| R4 · local guard | `python3 references/Hexalith.Builds/check.py` on clean committed inputs. `DOTNET_PROCESSOR_COUNT=8 python3 -B -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph`. | Guard exit 0, 7,333 passed, one provisioned two-tenant live skip. Python 240 passed, two SDK 11 catalog skips (Timesheets net10 and Platform SDK4.2). Debug AppHost passed with its original 300 s timeout. |
| R5 · outstanding decisions | [Owner record](#27-december-2026-owner-decisions) and [F7 handoff](#independent-hosted-review-handoff-f7). | Keep 17.32 blocked. Return any blocking finding to the responsible story. No native handoff or release acceptance. |

**First Release attempt.** `release.sh` exited 2 with 9,479 passes and one failure, no skips. `PackageBoundaryTests.CleanTemporaryConsumer_RestoresFromPackedNupkgs_WithoutRepoRelativeProjectReferences` rejected the checkout path at line 224. The checkout name `$TMPDIR/fc` was a literal prefix of sibling `$TMPDIR/fc-testing-*` paths in the consumer assets. The complete rerun used `$TMPDIR/FrontComposer`, `DOTNET_PROCESSOR_COUNT=3` and `MSBUILDDISABLENODEREUSE=1` with unchanged assertions. The clean guard independently passed all 208 Testing cases. Both solution attempts and their reports remain in `default` and `default-clean`. Neither exercises F47's two-module concurrency.

### Browser and accessibility results on the replacement

`engines.sh` ran `browser.sh` in a fresh checkout per engine, sequentially with 60 minutes each including setup. Under `CI=true`, Test, specimens enabled and a 30,000 ms visual reconnect notice, `npx playwright test "--project=$ENGINE" --workers 2` used the checked-in retries. JSON and embedded HTML counts match. JUnit reports zero final failures. The WebKit HTML summary flags one flaky case (`ok: false`) despite CLI exit 0. Final-attempt validators passed. Each output root stayed below 50 MiB. No interrupted or unrun cases within the selection.

| Engine | Selected | First pass | Recovered | Final failures | Skips | Retries | Results / report bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Chromium | 858 | 854 | 0 | 0 | 4 | 0 | 15,789,754 / 9,722,678 |
| Firefox | 858 | 829 | 0 | 0 | 29 | 0 | 17,055,146 / 10,202,651 |
| WebKit | 858 | 828 | 1 | 0 | 29 | 1 | 18,491,001 / 14,415,615 |

Each engine skipped the Aspire fresh-row case and three full-topology checks. Firefox and WebKit each skipped 24 Chromium-only cases and one unsupported capability (Firefox bevel corners, WebKit expanded overflow clip margins). The hosted Epic 9 job skipped too. Keep live topology unverified.

- **R2 and R3.** Each engine passed 55 helper tests, 4 FC-NIP checks, 1 settings key check, 32 evidence tests and both accessibility and visual validators. Chromium also passed six legacy runner tests and `story2.2:e2e`. Separate zero-retry selections passed 18/18 per engine (filter, AM-22, Reset/Clear, expiry, overlapping the full matrix) and 12/12 disposable controls. The initial palette cleared the lower edge by 1.000 / 1.883 / 1.000 CSS px respectively. All four Reset probes per engine wrote AM-27 once. The deadline ancestor had no role or label. All six expiry paths per engine ended on Batch Increment. WebKit palette reopen and Chromium forced-remount Metadata passed first try.
- **AE-01, AE-03, AE-05 and AE-09.** Reflow, text spacing, keyboard, semantics, announcement and focus checks ran in the full matrix. Per engine 58 light and 58 dark states had measured system focus without failures. All 108 axe reports across engines included in the WCAG 2.2 checks returned zero blocking, report-only or unknown results. The separate WebKit AE-05 retry below remains material. A 320 CSS px viewport leaves AE-02 actual zoom unverified.
- **AE-04.** 10,266 / 10,266 / 10,264 targets, zero failures. Minimum clearances beyond the 24 px spacing circles matched in both themes. The 16×16 Compact, Comfortable and Roomy radios cleared by 22.645, 39 and 24.527 px (Roomy 29.761 on WebKit). Counter breadcrumb sizes and clearances were 61.578×16 and 161 px, 67.717×17 and 161.5 px, 67.705×16 and 161.5 px respectively.
- **AE-06–08.** Light/dark minima were 5.195/5.204 for normal text, 11.983 for large text (8.275 WebKit), 4.737/4.421 for icons, 5.540/3.902 for owner boundaries and 5.203/4.214 for owner cues. All 116 states per engine recorded reduced motion. Chromium and Firefox painted the system palette, with boundary minimum 21 and cue minima 11.32 and 21. WebKit exercised media rules only.

**Return to Framework and QA · 17.29, AE-05.** [Blocked rejection at 320×225 with forced colors active](https://github.com/Hexalith/Hexalith.FrontComposer/blob/2f3e33125ac13f794d391e5eaf3915aef389294e/tests/e2e/specs/projection-command-announcements.spec.ts#L1088-L1103) failed in WebKit at line 1101 (28,953 ms). Both Tabs and the initial Start over geometry passed at y=174.797–202.797. After the delay warning, the focused button measured y=190.797–218.797 with a 2 px ring. The 10 s check reported vertical scrollport clipping twice in its final sample. Rejection had not been released. Attempt 1 passed in 22,443 ms. Review the 16 px shift and potential obscured focus before handoff. The cause remains open. See `webkit/attempts/*/trace.zip` and the failure screenshot. Preserve this separately from the owner’s four follow-ups.

**Evidence integrity.** `sha256sum -c --quiet SHA256SUMS` passed on 2,047 files in the external evidence directory. Manifest SHA-256 `c0499ed08909d0dd687a971a5a1ccf966b7f1c03356ad0ec45962f06fd67406b`.

### Hosted CI on the replacement

[Push 52080233100, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/attempts/1) **failed** (08:17:00–10:15:12 UTC). The Actions API matches both frozen revisions on main. [Build and tests 161034986592](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/job/161034986592) passed the owned-content guard and Release build with SDK 11.0.101. Stage 3 passed CLI 393, Contracts 308, Contracts.UI 13 and Mcp 1,265. Shell started at 08:21:50 UTC. The final named replay at 08:22:31 **passed**. At 10:15:09 the runner reported `Unit tests timed out after 6797.71s: tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` and exited 1. No Shell summary or artifact identifies the stalled test or cause. See `ci-stage3.log` lines 1243–1244.

Stage 3 stopped before the `Hexalith.FrontComposer.Testing.Tests` project. The downstream hooks, integration tests, browser matrix, Epic 9 live acceptance and test source router were skipped. The conditional restore job also skipped. There are zero run artifacts and no hosted browser counts to compare. [Release identity](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52084039913/job/161047248022) separately failed because this CI run did not succeed (`release-identity-cause.log`). [Product qualification](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52087520195) was still running at 11:23 UTC. Neither supplies the missing push gates.

**Local comparison.** `FC_PROPERTY_REPLAY=12601789253578305716,12289520505090396859,0 python3 references/Hexalith.Builds/check.py` repeated the hosted lifecycle seed on a fresh checkout. The seed passed. Shell completed in 7m12s (5,146 passes, one provisioned-tenant skip) and the guard exited 0 with 7,333 passes. This did not reproduce or explain the hosted timeout. The owner directed QA to preserve attempt 1 and leave CI unchanged. No rerun or workflow dispatch.

**Next action for Shell and QA.** Investigate the Stage 3 timeout on the frozen pair. Preserve the logs, unchanged budgets and whole project. Obtain runner evidence identifying the blocked operation before assigning a product or pipeline cause. Route confirmed infrastructure defects to Hexalith.CiCd. Do not infer the cause from the last successful test, the earlier telemetry change or F47. A separate process advanced the shared checkout to `7452f7e9b` during verification, including planning records and changed dependency pointers. No verdict transfers to that head.

**Local receipt check.** A separate BMAD medium two-pass documentation check covered the changed records, linked tests, commands, results and closures. The release identity log now supports the causal claim. No findings remain on the receipt. F7 remains open.

### Independent hosted review handoff (F7)

**Release Owner and QA** must identify a hosted PR review surface for the exact pair and make the local baseline, diff and receipts available to the reviewer. At 11:23 UTC the commit lookup returned no associated PR or commit comments. No hosted review has been requested or granted here. Preserve the [failed attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/attempts/1). Require separate successful matching CI evidence and resolve any blocking failures before recommending handoff. A different head requires fresh verification, CI and review.

**Independent reviewer** — compare the full baseline delta, including generated paths, localization, specimens, focus and speech observers. Trace 17.19–23 regressions and 17.26–31 corrections through [F1–F43](../../../review-oi-16-story-17-32.md#finding-register), [F44–F47](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) and [earlier negative controls](#returned-findings-and-negative-controls-r2-r3-r5). Challenge each High with a failing control and require passing evidence after correction. Include the three native failures from 17.24, fixed mounts versus real terminal transitions and the [listener isolation change](https://github.com/Hexalith/Hexalith.FrontComposer/blob/2f3e33125ac13f794d391e5eaf3915aef389294e/_bmad-output/backlog/bug-shell-guard-fails-lifecycle-allocation-under-parallel-listeners-result.md). Check that production telemetry still emits spans and the disabled-logging test detects eager digest work at the unchanged 768 bytes per transition.

| Pending independent decision | Evidence and challenge |
| --- | --- |
| F34 · Framework 17.28 | In a disposable checkout, replayed `ReplanHeldProvider(true)` from the [17.28 probe](story-announce-no-matches-and-hidden-details-after-filtering-result.md#verification--ac-proof). A → held B → A advanced the generation and emitted exactly two AM-27 notices. Late B could not replace A. Determine whether stale or missing notices remain possible. |
| F35 · Framework 17.28 | `ReplanHeldProvider(false)` retained the same identity and generation during refresh. The second grid showed no premature empty state, then both grids settled with one shared AM-27. Decide whether this excludes suppression or duplication. Both probe cases passed (2/2). See `providers.sh`, `held.diff` and `providers.log`. Only the disposable test file changed. |
| F39 · Framework 17.28 | Before adding those probes, the unmodified [restored badge test](https://github.com/Hexalith/Hexalith.FrontComposer/blob/2f3e33125ac13f794d391e5eaf3915aef389294e/tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedProjectionAnnouncementTests.cs#L3122) passed 2/2. Matching and nonmatching partial seeds waited for the remote match. Decide whether any other supported restored state can dismount the provider and report a false zero. |
| 17.27 · Framework and QA | Rechecked the [timing traces](#evidence-awaiting-independent-disposition). For the replacement, immediate fill followed focus by 7–23 ms and focus-ready fill by 35–71 ms (6/6 each). All 24 trials across both sources still selected Keyboard Shortcuts at input at revision 3 and selected CounterProjection with valid listbox and active option relationships at revision 4. No trial entered text before focus. Decide whether a pre-focus control is needed. The earlier retry remains unexplained. |

Return the hosted URL, reviewer identity, UTC date, both full SHAs, successful CI attempt, findings, controls, resolutions and owner and impact for each residual. Explicitly disposition all four rows. Carry the [local F8 acknowledgement](#f8--written-dependency-acknowledgement) and the [open follow-ups](#open-follow-ups) for real SignalR loss (F27), delayed focus (F36), adopter veto (F38) and concurrent modules (F47). None individually blocks 17.33 under the owner decision. No waiver or pass is implied.

Only a favorable independent review and separate authorization can start 17.33. Reserve F10, actual AE-02 zoom under F26 and F29–F33 for native Windows NVDA with Firefox at 100%, actual 400% and the 900 px cases. Keep DOM writes, queued speech and audible delivery distinct. OI-16 stays open, 17.25 Product acceptance and 17.16 final readiness remain pending.

## 27 December 2026 owner decisions

**Jérôme Piquot (`@jpiquot`), FrontComposer Owner**, provided the following written decisions in the local BMAD session for **both** source revisions below. This updates the [December 26 open items](#open-owner-returns-unrun-jobs-and-handoff-hold). No request or approval was posted externally.

| FrontComposer | Hexalith.Builds v6.24.3 | Scope |
| --- | --- | --- |
| `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` | [December 26 verification](#26-december-2026-verification) and [push CI 51967603068, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) |
| `2f3e33125ac13f794d391e5eaf3915aef389294e` | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` | Replacement after the [lifecycle telemetry change](https://github.com/Hexalith/Hexalith.FrontComposer/compare/4486ef32b385927f674c2fc0e76ed4459dd3ec5a...2f3e33125ac13f794d391e5eaf3915aef389294e). Match [push CI 52080233100, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/attempts/1) to fresh integrated verification under R1. |

### F8 · Written dependency acknowledgement

> I acknowledge F8 for both pairs as dependency owner

Both lockfiles match across the two revisions. The [December 26 audits](#step-5-qualification-vs-separate-historical-graph-replays) and fresh December 27 replacement runs of `npm ci` and `npm audit --json` succeeded in both workspaces. Each audit reported zero vulnerabilities. The saved dependency trees distinguish the two workspaces.

| Workspace | Installed versions | Lockfile SHA-256 |
| --- | --- | --- |
| `tests/e2e` | Playwright 1.64.1 and cross-spawn 7.1.2 | `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e` |
| `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd` | Playwright 1.65.1, no cross-spawn | `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe` |

### Evidence awaiting independent disposition

> Yes, submit the scoped evidence for independent disposition

Framework and QA retain the evidence below for the independent reviewer. The reviewer must decide whether the [17.28 controls](story-announce-no-matches-and-hidden-details-after-filtering-result.md#verification--ac-proof) and timing comparison suffice on the replacement. The grid results come from earlier checks.

| Item | Observed behavior | Decision for the reviewer |
| --- | --- | --- |
| F34 · Framework 17.28 | A → held B → A produced two AM-27 notices. Late B did not overwrite A. | Does the disposable provider probe exclude a missing or stale no-match announcement on return to A? |
| F35 · Framework 17.28 | A second grid mounted during the same pending read stayed silent until both grids settled with one shared AM-27. | Does this cover premature or duplicate notices during a same-request refresh? |
| F39 · Framework 17.28 | Restored badge filters waited for the provider with matching and nonmatching partial seeds. | Can another supported provider combination suppress remote matches and report a false zero? |
| 17.27 · Framework and QA | Both WebKit reopen paths selected CounterProjection on completion. All input events followed focus. | Does this address the [earlier retry](#browser-and-accessibility-evidence), or is a pre-focus control needed? |

**17.27 timing comparison.** A disposable variant of the [reopen test](../../../../../tests/e2e/specs/palette-native-accessibility.spec.ts#L7) filled `counter` immediately after the trigger click or waited for combobox role, accessible name and focus first. At input, all 24 trials still showed Keyboard Shortcuts at revision 3. Once `data-fc-search-completed` advanced to 4, every trial showed both expected options, selected CounterProjection and linked the focused input to the listbox and active option. The earlier stale selection did not persist in these trials. The cause of the earlier retry remains unknown.

| Source | Immediate fill, time after focus | Focus-ready fill, time after focus | Failures / skips / retries |
| --- | --- | --- | --- |
| `4486ef32b` | 6/6, 7–39 ms | 6/6, 61–123 ms | 0 / 0 / 0 |
| `2f3e33125` | 6/6, 7–23 ms | 6/6, 35–71 ms | 0 / 0 / 0 |

Both isolated Release Counter.Web runs used Node 24.22.1 and Playwright 1.64.1. Command from `tests/e2e` in each disposable copy was `npx playwright test -c owner.config.ts specs/owner-timing.spec.ts --project=webkit --workers=1 --retries=0 --repeat-each=6`. Local replay scripts, traces of input and focus, and JSON results are under `~/.local/state/fc-1732-owners-4486ef32b-qMxLlQOX/` and `~/.local/state/fc-1732-owners-2f3e33125-pEcquKF7/`.

### Open follow-ups

> Yes, carry all four as open follow-ups

Jérôme confirmed that these four items do not individually block 17.33. Each remains unverified within the limits below. The decision grants no waiver or test pass.

| Item and owner | Impact and next evidence |
| --- | --- |
| F27 · QA 17.31 | [Controlled events](story-verify-projection-recovery-and-diagnostic-help-result.md#verification--ac-proof) exercise handlers only. Capture real SignalR loss and recovery to check that operators receive disconnect and recovery notices. |
| F36 · Framework 17.28 | [Reset and Clear](#returned-findings-and-negative-controls-r2-r3-r5) recovered through 750 ms. Delay replacement longer and remove the early target to check for lost focus without overriding a later user move. |
| F38 · Framework 17.30 | The built-in guard focuses Stay. [Veto navigation without supplying focus](../../../review-oi-16-story-17-32.md#unverified-risks) and check focus and the next Tab for a stranded keyboard user. |
| F47 · CLI, governance, telemetry and palette owners | [Concurrent Release failures](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) left 98 CLI cases unexecuted and affected migration, mutation metadata, disabled correlation logging and palette completion. Return comparable `--max-parallel-test-modules 2` evidence or explain each failure. The serial pass and separate lifecycle listener fix leave concurrent stability unverified. |

**17.32 remains blocked. Hold 17.33.** [F25 publication and live QA](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) subsequently passed. F7 still requires independent hosted review. Carry the local F8 acknowledgement into the review record when authorized. No native handoff, OI-16 closure or Product acceptance follows from these decisions.

## 26 December 2026 verification

**Blocked. Hold 17.33.** All automated local and hosted CI gates passed on the immutable pair below, including full 8-module Release `.NET` tests, clean committed-input Builds guard, unmodified `.NET` tool security audit, Stryker compatibility, dependency-graph push qualification on the actual push base, clean E2E npm audits, and solo three-engine browser and accessibility matrices matching green hosted push CI attempt 1. **Published `HFC1002` help still fails with HTTP 404 (F25), and no hosted independent PR code review exists (F7).** No dependencies were repaired, no reseal or CI edit occurred, no self-approval or Product acceptance was granted, and Story 17.33 remains held.

### Candidate and scope

| Identity | Verified value |
| --- | --- |
| FrontComposer source (`HEAD` = `origin/main` at verification) | `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` |
| `Hexalith.Builds` (`v6.24.3`, gitlink = checkout = hosted `referenced_workflows`) | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` |
| Actual push base = immediate parent = policy seal | `884e24f06300f8c71ffe807345c97d3636196179` ([GitHub main activity](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) push `56799386604`, `2026-12-26T15:22:57Z`, `884e24f06..4486ef32b`, doc-only delta `eng/dependency-governance.md` +22/−0) |
| 17.24 baseline (`candidate.bundle`) | `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` + Builds `3702ce2dfe9a505339def782e7c5871205cea3b4` (all 7 `inputs.sha256` checksums OK) |
| Integrated diff (`17.24 → 4486ef32b`) | `136` files under `src`, `samples`, `tests` (`+11,691 / −1,842`), `git diff --check` = `0` lines, `integrated.diff` SHA-256 `e56e12b7c66c931fe4482f1c2c0a92e0e8783e80101a27864157bb9498b66e4b` |
| External evidence root (outside Git) | `~/.local/state/fc-1732-4486ef32b-20261226T152549Z/` (`2,435` files sealed in `SHA256SUMS`, manifest SHA-256 `84d9242aec15116374f7802a18e712c928afa59a3cb19d0d745eeeb1ad22c2a9`) |

Convergence verified via `git merge-base --is-ancestor` against `4486ef32b`: `1448d9987` (F8 `cross-spawn` 7.1.2), `788a4a3a7` (17.28 stale local row), `173ed885a` (17.28 F37 overflow), `925572f2e` (DocFX/Stryker patched YamlDotNet 18.1.2 + runtime audits), `707bf8350` (17.29 terminal command focus), and `c45e717a9` (17.31 F45 grid metric probes and Metadata navigation timeouts). All earlier records and external logs under `~/.local/state/fc-1732-7484b0f7c-R3aEjQ1B/`, `~/.local/state/frontcomposer-17-32-review-CH8BmT0g/`, and `~/.local/state/frontcomposer-17-24/` remain preserved untouched. Committing this receipt locally on `main` advances `main` ahead of tested `4486ef32b` without changing any product, sample, test, dependency, or CI inputs; the verified immutable candidate pair remains `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` + `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`.

### Step 5 qualification vs. separate historical graph replays

All local commands ran in isolated `run-with-temp` checkouts on Ubuntu 26.04 WSL2 x64 with `.NET SDK 11.0.101`, `Node v24.22.1`, `npm 11.19.1`, `Playwright 1.64.1`, `PowerShell 7.6.2`, and `Python 3.14.4`.

- **Actual push qualification (`884e24f06 → 4486ef32b`):** `python3 eng/dependency_graph.py --root . validate --commit 4486ef32b385927f674c2fc0e76ed4459dd3ec5a` exited `0` (`ok: true`, `76` edges); `acquire-catalogs` exited `0` (`ok: true`); `acquire` exited `0` (`ok: true`) on a fresh nonexistent destination path after attempt 1 exited `1` because the harness pre-created an empty destination directory (preserved separately in `qualification-graph/acquire.json` and `diff-objects.json`); `diff --event push --event-base 884e24f06300f8c71ffe807345c97d3636196179 --candidate 4486ef32b385927f674c2fc0e76ed4459dd3ec5a` exited `0` (`ok: true`, `changes: []`, `affected_modules: []`) against both `--root .` and `--root "$objects"`.
- **Historical graph replays (kept strictly separate in `historical-graph/`):** `validate` exited `0` (`76` edges) on both `8d1a488f8` and `9f1432abf`; `diff --event push` exited `1` on both `29480593e → 8d1a488f8` (`github.com/hexalith/hexalith.platform@2e8a69271a1190081e199b29f4e524e7ba1e68be: consumer source projection owner pin changed`) and `8d1a488f8 → 9f1432abf` (`github.com/hexalith/hexalith.platform@97d8f6adec6d789b3dc56a8bdc3404d0854538fa: consumer source projection owner pin changed`).
- **`.NET` tool security audit & Stryker compatibility:** unmodified `python3 -B eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit` **PASSED** (`exit 0`, `3` tools: `dotnet-serve@1.10.194`, `docfx@2.82.0`, `dotnet-stryker@5.1.0`; `139` bundled dependencies, `677` advisory packages, `min-severity=low`, YamlDotNet 18.1.2). `python3 -m unittest -v tests.eng.test_stryker_compat` **PASSED** `28/28` (`5.093s`). `pwsh -NoProfile ./eng/validate-docs.ps1` **PASSED** (`exit 0`).
- **F8 (`tests/e2e` and `Shell.Tests/EndToEnd`):** clean `npm ci` and `npm audit --json` exited `0` with `0` vulnerabilities in both workspaces under Node `v24.22.1` (`npm 11.19.1`), preserving `cross-spawn@7.1.2` (under `cross-env@10.1.0`), `@playwright/test@1.64.1`, and `playwright-core@1.64.1` (`tests/e2e/package-lock.json` SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e`; legacy `EndToEnd/package-lock.json` SHA-256 `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe`); `npm run typecheck` exited `0`. Formal written E2E dependency owner acknowledgement on `4486ef32b` remains open.
- **F25 (Published `HFC1002` help):** **FAILED.** Direct `curl --location` to [https://hexalith.github.io/FrontComposer/diagnostics/HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) returned HTTP `404` (`0` redirects, `Site not found · GitHub Pages`, body SHA-256 `70d613e3acfba24fd2876fcbacaf639e1e111ef4d54baf70761c47673f37d6a3`; GitHub Pages API returns HTTP `404`). Unintercepted Firefox `FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0` failed `2/2` (`0` passed, `0` skipped, `0` retries; `Expected: 200, Received: 404` at both `320×225` and `1280×900`).

### Step 4 local `.NET`, Python, and Builds guard results

| Suite | Passed | Failed | Skipped | Unrun / Notes |
| --- | ---: | ---: | ---: | --- |
| Analyzer identifier inventory (`eng/analyzer-identifier-inventory`) | `3,863` test / `93` contract | `0` | `0` | Test SHA-256 `992ce6894c4dffbe2a4412f88c6507b9c123fca9b55da0aba453e9320c8a8fcf`, Contracts SHA-256 `d06bdc08475e5475dcf9b5441e2143fdf8fe42f503ec71f937b23335467b8bb4`; `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed `1/1` in TRX. |
| Focused Release (`Shell` 92 classes, `SourceTools` 26, `Testing` 1) | `1,752` / `254` / `160` | `0` | `0` | `0` errors/not run. A separate combined `-method` + `-class` invocation returned `Total: 0` due to xUnit v3 filter intersection; all targeted methods verified passed in Release TRX (`EmptyFallbackPreservesLocalPlaceholderUntilRowsReturn` 1/1, `EmptyFallbackAfterSingleLocalRowShowsCreationLink` 4/4, `StandalonePageInfersFilterOnlyFromCompleteRequestParts` 8/8, `UnchangedReadRestoresMissingPageDespiteOversizedIdentityPart` 2/2, `FcLifecycleWrapperThresholdTests` 52/52, `AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` 1/1, `QueuedLocationChangedDiscardedWhenDisposeAsyncDetachesBeforeRendererRuns` 1/1, `ZeroResults_NewQuerySupersedesPendingStatusAndGetsItsOwnTrailingWindow` 1/1). |
| Full Release default lane (`--max-parallel-test-modules 1`, 8 TRX + 8 Cobertura) | `9,479` | `0` | `0` | `0` not executed (`13m56s`): CLI `393`, Contracts `308`, Contracts.UI `13`, Mcp `1,265`, Schema `1`, Shell `5,136`, SourceTools `2,155`, Testing `208`. Concurrent `--max-parallel-test-modules 2` was unrun here (F47 retained open). |
| Clean committed-input `python3 references/Hexalith.Builds/check.py` | `7,332` | `0` | `1` | `exit 0` (`6m21s`): CLI `393`, Contracts `308`, Contracts.UI `13`, Mcp `1,265`, Shell `5,145` (`1` skip: `LiveTwoTenantProductionAdapterTests.ProvisionedTenants_QueryCountAndSubscribe_StayIsolated`), Testing `208`. |
| Python AppHost & graph tests (`test_apphost_dependency_modes` + `test_dependency_graph`, unchanged 300 s limit) | `240` | `0` | `2` | `exit 0` (`281.218s`): `test_debug_apphost_restore_uses_source_recovery_and_unique_ids` passed within the unchanged 300 s limit; `2` expected SDK 11 unified catalog view skips (`Timesheets net10`, `Platform SDK4.2`). |

### Step 4 local solo and hosted browser & accessibility matrices

Each full matrix selected `858` cases (`2` more than `8d1a488f8`'s `856` after `c45e717a9`) under `CI=true`, `ASPNETCORE_ENVIRONMENT=Test`, `Hexalith__FrontComposer__Specimens__Enabled=true`, `Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000`, `--workers 2`, and the 60-minute budget. Local runs executed one engine at a time.

| Source | Engine | First pass | Recovered | Failed | Skipped | Interrupted / Unrun | Retries | `test-results` / `playwright-report` bytes | Validators (`evidence`, `a11y`, `visual`, `legacy`) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| Local (`local-1732-4486ef32b-linux-*`) | Chromium | `853` | `1` | `0` | `4` | `0` / `0` | `1` | `21,125,790` / `17,645,329` (<= 50 MiB) | All `exit 0` (incl. legacy `6/6` + `story2.2:e2e`) |
| Local (`local-1732-4486ef32b-linux-*`) | Firefox | `829` | `0` | `0` | `29` | `0` / `0` | `0` | `17,050,137` / `11,346,033` (<= 50 MiB) | All `exit 0` |
| Local (`local-1732-4486ef32b-linux-*`) | WebKit | `829` | `0` | `0` | `29` | `0` / `0` | `0` | `14,250,408` / `9,904,503` (<= 50 MiB) | All `exit 0` |
| Hosted [CI `51967603068` #1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) | Chromium | `854` | `0` | `0` | `4` | `0` / `0` | `0` | `15,808,961` / `10,945,759` (<= 50 MiB) | All `exit 0` (incl. `55` Node, `4` FC-NIP, `1` settings, `6` legacy + `story2.2:e2e`, `32` evidence) |
| Hosted [CI `51967603068` #1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) | Firefox | `829` | `0` | `0` | `29` | `0` / `0` | `0` | `17,049,499` / `11,335,836` (<= 50 MiB) | All `exit 0` |
| Hosted [CI `51967603068` #1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) | WebKit | `829` | `0` | `0` | `29` | `0` / `0` | `0` | `14,269,258` / `9,939,444` (<= 50 MiB) | All `exit 0` |

- **Separate local focused (`--workers 2 --retries=0`) and independent controls (`independent.spec.ts`, `--workers 2 --retries=0`):** `14/14` focused and `12/12` independent controls passed first-attempt on Chromium, Firefox, and WebKit (`0` failed/skipped/retries; palette clearance `-1.0` / `-1.883` / `-2.0` CSS px; all `4` Reset timings wrote `1` AM-27; deadline neutral ancestor `role: null`, `label: null`; all `6` Confirmed/IdempotentConfirmed Hide/Submit/Away expiry paths retained/restored `Batch Increment` with `0` `BODY` landings).
- **Retry diagnosis:** Local Chromium had `1` recovered retry on `responsive-accessibility.spec.ts:1288` (`D2 Metadata keyboard activation after a forced virtual table remount`): attempt 0 failed (`11,519 ms`) at line `1303` (initial `enterMetadata()` before forced remount) where `ArrowRight` left `td[role="gridcell"].fc-col-unsupported` `inactive` for `10,000 ms`; attempt 1 passed in `2,803 ms`. Hosted Chromium passed on first attempt (`0` retries). Local and hosted WebKit passed `palette-native-accessibility.spec.ts:7` on first attempt (`0` retries).
- **Explained skips (identical locally and hosted):** `4` opt-in/live skips per engine (`1` `epic-9-fresh-row-acceptance.spec.ts` Aspire timing + `3` `full-topology-readiness.spec.ts` disposable runner), plus `25` non-Chromium skips (`24` Chromium-only suites + `1` capability skip per engine: `corner-shape:bevel` on Firefox, expanded overflow clip margins on WebKit).
- **AE-01–09 reconciliation (`116` authoritative states [`58` Light, `58` Dark] and `36` authoritative `wcag22aa` axe reports per engine locally and hosted):** `0` blocking (serious/critical), `0` reportOnly, and `0` unknown axe results across all `108` local and `108` hosted reports; `systemFocus` `58/58` measured Light and `58/58` Dark per engine with `0` failures; `reducedMotion` `116/116`; `forcedColors` `116/116` `painted system palette` on Chromium and Firefox vs. `116/116` `unsupported authored-color replacement; media rules only` on WebKit; Light/Dark contrast minima (`0` below threshold): normal text `5.195 / 5.204`, large text `11.983` (Chromium/Firefox) & `8.275` (WebKit), icons `4.737 / 4.421`, owner boundaries `5.540 / 3.902`, owner cues `5.203 / 4.214`, `systemBoundaries` `21`, `systemCues` `11.32` (Chromium) / `21` (Firefox).
- **AE-04 spacing exceptions (24 px circle rule across `10,266` Chromium, `10,266` Firefox, `10,264` WebKit targets; `0` target failures; Light = Dark):** Compact radio `16×16` (`22.645` px all engines), Comfortable radio `16×16` (`39.0` px all engines), Roomy radio `16×16` (`24.527` Chromium/Firefox, `29.761` WebKit), Counter breadcrumb (`61.578×16`, `161.0` Chromium; `67.717×17`, `161.5` Firefox; `67.705×16`, `161.5` WebKit).

### Hosted CI (`51967603068`, attempt 1)

[Push CI run 51967603068, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) concluded **`success`** (`2026-12-26T15:22:59Z → 16:40:11Z`) on `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` with `Hexalith/Hexalith.Builds/.github/workflows/ci.yml@v6.24.3` (`f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`):

- [Build and tests (`160674883566`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160674883566): **success** (`6` unit projects `7,332` passed / `1` expected live skip; after-unit-tests: SourceTools `2,155` + `7` perf passed, Python `464` [`462` passed, `2` skipped], adopter proof passed, unmodified `.NET` tool security audit PASSED [`3` tools / `139` deps], `Docs validation passed`; after-integration-tests: `Hexalith.EventStore.ProviderVerification.Tests` `83/83` + Debug `Shell.Tests` `154/154` passed).
- Browser regressions ([Chromium `160687656437`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687656437), [Firefox `160687656471`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687656471), [WebKit `160687656453`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687656453)): **all 3 success**, `0` retries. Verified artifact ZIP SHA-256 digests against GitHub API (`match=YES`): Chromium [`17923385520`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/artifacts/17923385520) `a368e5ac35a0266fdd90f1ec60c042444992153ab9969f8ee0b43709c6e5b566`, Firefox [`17922977083`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/artifacts/17922977083) `539e42ac641d506934d2bda10c279c23a4e21a126335d072f28cb36df41863a0`, WebKit [`17922892318`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/artifacts/17922892318) `0c52a96988f67129c1ba70ffb6467225241437282872a609d3d500f21ea4802c`.
- [Epic 9 live acceptance (`160687656458`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687656458): **success** (`210/210` Node, `83/83` Python, `1/1` live Chromium fresh-row passed without retry, invalid-bearer check passed, `0` npm vulnerabilities; artifact [`17922121902`](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/artifacts/17922121902)).
- [Test source router (`160687656360`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687656360): **success**.
- [Restore owned CI/CD content (`160687659152`)](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/job/160687659152): **skipped** (conditional; no owned CI/CD drift).

### Open owner returns, unrun jobs, and handoff hold

- **F25 (Documentation · 17.31):** **OPEN / FAILED.** Live `HFC1002` returns HTTP `404` (`2/2` failed in unintercepted Firefox).
- **F7 (Release owner & QA · 17.32):** **OPEN.** `commits/4486ef32b.../pulls` and `/comments` returned `[]`. Hand exact immutable pair `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` + `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` to independent hosted PR Code Review (subject to F25 resolution/disposition) before authorizing 17.33.
- **F8 (FrontComposer E2E dependency owner):** technical audits green (`0` vulnerabilities, `cross-spawn@7.1.2`, Playwright `1.64.1`); formal written owner acknowledgement on `4486ef32b` remains **OPEN**.
- **F13 (Dependency governance & unrun workflows):** local qualification and push CI `51967603068` green on `884e24f06 → 4486ef32b`; `Product qualification` (`qualification.yml`) and `Release` (`release.yml`) have not run on `4486ef32b` (**UNRUN**).
- **17.27 (Framework & QA):** WebKit reopen passed `0` retries, but no separate diagnostic test comparing immediate vs. focus-ready input against completed search revision exists (**OPEN**; ticket 17.27 remains `in-review`).
- **17.31 local Chromium retry:** recorded above (`responsive-accessibility.spec.ts:1303`) for reviewer awareness; hosted Chromium passed `0` retries.
- **F27 (QA · 17.31):** live non-simulated SignalR transport loss and recovery remains **NOT VERIFIED / OPEN**.
- **F34, F35, F36, F38, F39 (Framework 17.28 / 17.30):** F37 fixed and verified (`10/10`); F34/F35 disposable probes, F36/F39 targeted proofs, and **F38** (adopter veto without focus handling) await independent disposition (**OPEN**).
- **F47 (CLI, governance, telemetry & palette owners):** concurrent `--max-parallel-test-modules 2` was **UNRUN** in this pass and remains **OPEN**.
- **Full-topology readiness (`3` specs):** **SKIPPED / UNRUN** in standard local and push-CI browser lanes.
- **Native Windows / NVDA / Firefox 400% & 900 px (F10, F26 zoom, F29–F33 · Story 17.33):** **NOT VERIFIED.** OI-16 stays open; Story 17.25 Product acceptance and Story 17.16 final readiness remain pending.

## 24 December 2026 recheck

**Blocked. Hold 17.33.** The grid can announce an empty result while rendering a stale row. Browser focus checks and the hosted tool audit failed. Publication, dependency governance and attributed approval remain open. No native Windows test or acceptance took place.

### Candidate and scope

The input on `main` is source `8d1a488f873cd0eb2268380bca89a83b20c66afb` with Builds `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. The branch moved during verification, starting at `7484b0f7c183841a064a98935f7dc2ed2bfe64b2`. A separate process made the commits and merged upstream dependency changes. This review did not stage, commit, push, edit a reference checkout or change a gitlink, workflow or execution pin. A changed source needs its own review and hosted evidence.

All seven recorded checksums matched the 17.24 bundle at `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. The comparison covers 122 files under src, samples and tests (+10,832 / −1,714), including prior behaviors, specimens, generated paths, localization, focus and observers. SHA-256 of `git diff --binary <17.24> -- src samples tests Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json` is `12300d915c3e35d0bbf53ee213773be9ed6f1793aa4f6c03330aaf48b733d3b6`.

The isolated verification copies started at `8e9d57b5dc7d7b8d59526f2c30625f3502240838`. Their navigation-test patch SHA-256 is `593982b44b508db218b4a9c881ea0e4615ab77335acb38c813d405cd6a593544`. Compared `git diff --binary <parent> <source> -- src tests samples _bmad-output/contracts` to the patch with `cmp`. There were no other changed paths. The clean source also reproduced the 17.24 comparison byte for byte.

The preceding integrated product source `47cacfda04b5e8e282d5af86e62da951aac5849e` matched the executed 15-file patch on `4e8179460d76fc9ca9a33ca6ea1dd561a77cbf4e` (SHA-256 `5c83357c58bb1d45dcb06c00e59783cceb3438688541f9fc10ec7b8dd7393977`). Only the graph policy, CiCd, EventStore, Parties and Tenants gitlinks and one navigation test changed between that source and 8d1a488f8. The generator and grid were unchanged.

### Dependency decisions

- **EventStore Aspire.** The original [Stage 3 failure](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51622460118/job/159561424511) and a direct run of `ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` exposed 7.4.0 against Builds 7.5.1. The early cohort alignment made the contract green. The owner correction from `29480593ebb588f8df05c3a3b82dcf7bb99d8688` supersedes those interim overrides. Standalone now inherits 7.5.1. `Directory.Build.targets:75–95` independently reads the checkout catalog and checks forwarded versions. A new probe at `tests/eng/test_apphost_dependency_modes.py:296` distinguishes evaluation from actual enforcement. A qualified 7.4.0 sibling alone passed. Forwarding it with the standalone catalog present failed with the expected 7.5.1 mismatch. Matching standalone passed. The focused guard test passed 1/1 in 43.419 s. AppHost builds used Debug only.
- **F8.** The initial `npm audit --json` exited 1 on one critical development package. `cross-env@10.1.0` allows `cross-spawn@^7.0.6`. The E2E lock had 7.0.6 (GHSA-ghv9-86vm-4v8m, GHSA-m6qr-m48x-3xhh and GHSA-w3gc-668g-rf8f). `npm update cross-spawn --package-lock-only` updated that entry to 7.1.2 in `1448d998732f265bd1e418361244e465bb1a6f0e`. Lock SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e`. Both `tests/e2e` and `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd` passed `npm ci` and `npm audit --json` with zero vulnerabilities on 8d1a488f8. Main E2E passed `npm explain cross-spawn`, `npm ls @playwright/test playwright-core cross-spawn` and `npm run typecheck`. Playwright remains 1.64.1.
- **F13.** Graph validation on 7484b0f7c exited 1 because Platform was at 37be3517 while the policy projected e2985c46. The separate cohort change `5fec743c201983b2f19011ff47bba3697e150531` included new Platform, Tenants and CiCd pointers. The catalog merge and the later synchronization each changed the seal. On 8d1a488f8, `python3 eng/dependency_graph.py --root . validate --commit <source>` succeeded with 76 edges. The following table records the individual exit codes from `python3 eng/dependency_graph.py --root . diff --event push --event-base <base> --candidate <source>`. The recording script continues after each failure.

| Event base | Exit | Interpretation |
|---|---:|---|
| 7484b0f7c | 1 | Platform owner pin changed from 37be3517. |
| 29480593e | 1 | Platform owner pin changed from 2e8a69271. |
| 4e8179460 and 47cacfda0 | 1 each | Root source selectors changed. |
| 8e9d57b5d | 0 | No changes or affected modules under the replacement policy. |

The 8e9d57b5d seal cannot authorize itself. Its immediate child changed a navigation test. This history lacks the separate documentation-only activation required by [dependency governance](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal). The owner must resolve the sequence using actual remote push bases. Do not synthesize a qualifying base from a passing local replay.

### Hosted CI on the integrated commit

[Push run 51648885336, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51648885336/attempts/1) **failed**. [Build and tests job 159649595095](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51648885336/job/159649595095) checked out 8d1a488f8 and Builds 7077a301e. Stage 3 passed. The hook ran 461 Python tests (459 passed, two skipped) and passed the adopter proof. Its .NET tool audit then failed. The browser, test-source router and Epic 9 live jobs were skipped. The remote-tracking ref moved from 29480593e to 8d1a488f8. No matching independent hosted PR review was found.

**Tool dependency owners.** `python3 eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit` reproduced exit 1 on a clean copy. The audit covered two tools and 117 bundled dependencies. [GHSA-r5w3-c3gf-w53h](https://github.com/advisories/GHSA-r5w3-c3gf-w53h) applies to YamlDotNet 18.1.0 in both DocFX 2.82.0 and dotnet-stryker 5.1.0. The fixed version starts at 18.1.2. The NuGet indexes listed [DocFX 2.82.0](https://api.nuget.org/v3-flatcontainer/docfx/index.json) and [Stryker 5.2.0](https://api.nuget.org/v3-flatcontainer/dotnet-stryker/index.json) as the latest published versions checked. Stryker 5.2.0 also bundles 18.1.0 and fails the current [compatibility contract](../../../../../eng/stryker-compat/README.md). A project package override cannot change these tool payloads. Obtain fixed tool releases and qualify the Stryker base with its compatibility owner. Rerun the unmodified audit and hosted gates. No exception, suppression or pipeline edit was applied.

### Review

Independent medium two-pass reviews by OpenAI Codex covered the integrated dependency, lifecycle, grid, generated rendering and browser changes and their direct callers. Follow-up reviewers checked replacement diffs including the merged catalog. The [17.28 plan](story-announce-no-matches-and-hidden-details-after-filtering-plan.md) carries the remaining product issue. These local reviews do not establish hosted approval.

**High · 17.28 Framework.** Start with 501 paged counters. Reload to the one local row `single-result`. Trigger one same-query reconciliation returning no rows and total 0. On both 47cacfda0 and 8d1a488f8 the isolated Release control passed and the added variant failed (1 pass, 1 failure, 0 skips). AM-02 was written exactly once. The count disappeared but the row remained. No empty placeholder or authorized creation link appeared. `RazorEmitter.cs:1441–1448,3306` returns on the zero total before retaining the provider and tests the stale local collection for emptiness. `ProjectionRoleBodyEmitter.cs:595–607` then binds that collection. Restore an authoritative unfiltered empty presentation and test later recovery, including both mounted views. Two fallback fix attempts reached the BMAD dev retry limit. Return this finding to 17.28.

Reproduction in the disposable copy used `residual.diff`, `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` and direct execution of the Release DLL with `-method` for `EmptyFallbackPreservesLocalPlaceholderUntilRowsReturn` and `EmptyFallbackAfterSingleLocalRowShowsCreationLink`. See `integrated-merge` for `residual.log`, `residual-state.log` and `residual-test.log`. This extra failing probe sits outside the repository suite.

On `f8261b86e76f98b979c62907d3e0917bd4b8bef5` the 304 and filter identity checks failed 3/99 before the first fallback change. Matching successful refreshes now replace a local row source on both mounts. The generator pauses registration while the provider identity conflicts with the visible query. A matching registration can resume. Shell passed 99/99 and generator tests passed 35/35. On `0d7c9620c3f4e135302b0daad82b3e944cee1061` review identified two side effects. An indicator created during the pause could survive reapplying a filter. An unfiltered empty fallback over an empty local source hid the creation prompt. Both badge variants and the empty control failed before the second change. The visible query key now survives the pause and positive pages restore provider ownership. The second pass returned 100/100 Shell and 35/35 generator cases. Each snapshot pass reviewed all 12 changed outputs. The independent recheck still found the High issue above.

**Medium · R3, QA.** The committed empty-to-empty regression first counts AM-02 after reconciliation. A late write could satisfy it. In a disposable copy, inserted `writes.Count(message => message == "No counters available.").ShouldBe(1)` immediately before obtaining the scheduler, keeping both later counts. The single-method replay passed 1/1 (`timing.sh`, `timing.log`). Carry this stronger timing assertion into the permanent test with the High fix.

### Returned findings and negative controls (R2, R3, R5)

These focused runs overlap each other and the wider suites. The initial independent checks used `e7d4a571d12a365a9958be99a9ce54ae97ee7386`. Disposable controls were confined to isolated copies.

| Owner | Failure before correction | Discriminating check |
|---|---|---|
| 17.26 Framework, F9 | With both timers queued until 17 s or 120 s, warning-first produced AM-17 immediately before AM-24. The opposite order passed. | One acceptance deadline governs both callbacks. The held clock and both orders now require AM-24 alone. Lifecycle went from 201/203 to 203/203. |
| 17.28 Framework, F4 and F18 | Evicted 304 pages could claim an exact unfiltered total for 10,001 rows. Five effect and scheduler cases failed including eviction between classification and reduction. | Preserve the raw count for comparison and pass the capped display count and its provenance through fallback and restoration. The 10,000 control stays exact. Effects, reducers and scheduler passed 144/144. |
| 17.28 Framework, F12 and F39 | A restored badge filter on 500 pending seed items could dismount the provider and announce a false zero. A stale page lost retained detail. | Hold the response through first render with both matching and nonmatching seeds. Require a remote row after release. Preserve retained detail without inferring exclusion from an absent row on a stale page. |
| 17.28 Framework and QA, F17 and F19 | Fresh keyboard Reset yielded a load error at both widths. Repeated primary reads on a capped Reset could repeat AM-09. | Load FC-AE-PAGE from the fresh specimen. Retain one cap notice per request generation. Assert exact status and live histories through hold, Reset and reapply, cell focus and the exact uncapped total only after a real read. |
| 17.28 Framework and QA, F5, F6 and F36 | A 750 ms table replacement lost focus in both Chromium Reset and Clear controls. | Separate the 500 ms fallback from bounded cleanup. Both same-key remount and later-user-focus controls passed 12/12 across Chromium, Firefox and WebKit. Longer delayed reads remain outside that proof. |
| 17.29 Framework and QA, F11 | Focused Hide expired to BODY in both confirmation variants on Chromium and Firefox, 4/4. Submit and move-away controls kept focus. | Watch the expiring confirmation owner through idle. Test the actual removal, visible focus, next Tab and history of both the owner and the form. Earlier legitimate progress may precede the required sync and confirmation pair. No extra write is allowed after expiry. |

### Review iterations

The first integrated controls on `470e5f97480b36b69c1e8d8edaf0afb0bcae20f2` exposed loss of cell focus after a delayed initial load in Firefox and WebKit. A held row reproduced it. The temporary grid stop now yields to that row only while it owns focus. Seven focused cases then passed. Review also exposed stale detail winning over a newer overlapping page, a replacement waiting indefinitely without a default body and premature cap speech.

Source `dc3fbfcec32f9858b7dd2e11b6911e7d86394c8f` addressed the first three generator findings. With a held provider, the new tests first failed 3/6. A replacement stayed on Loading, the older overlapping row supplied 111 instead of 222, and a 500-row seed followed by a 501-row total announced the cap twice. The generator observes whether the custom body invokes the default grid and withholds the paged count until settlement. The first corrected run passed 198 Shell and 254 SourceTools checks.

A fresh independent review of that revision found two gaps and a related case in the existing overlap path. The earlier test had cleared page state during Reset. The real action clears navigation and retains the old identity. Local replacement counts could compete at the cap. Two fresh overlapping rows could disagree even without a stale mark. The revised tests failed 3/8 before the second change. The correction distinguishes an obsolete request from a pending or matching one, caps the replacement rows and detail together, and uses successful read sequence to choose between equally fresh matches. Only fresh pages contribute to exclusion coverage.

The second correction passed 199/199 Shell and 254/254 SourceTools checks. The expanded Shell selection passed 1,724/1,724 including the Aspire contract and both previously timed out mutation-report checks. The earlier Firefox attempt encountered a busy port left by a superseded run. All three of those scratch hosts were identified by their output paths and stopped. The Chromium and WebKit focused runs each passed 14/14 before the next change.

Review of `0a53071c979244279863b1ba361fd0de0207aa9a` identified a paged grid changing to local results and a grouped StatusOverview at the limit. Three controls reproduced the problems. A new filtered zero lost AM-27, a single local row retained the prior 501-row total, and a status found only in the 501st row appeared beyond a cap of 500. The first correction limited the local source after selecting the provider and allowed filtering against the full source. SourceTools passed 254/254 and Shell passed 217/218. Reset remained red. The browser build patch `454b3791134c11de59e3aafcd77497291f23986b86021a862aad56698cfe0038` differed from `45806c2a62e21379fd8bf59b7066eaf7ac282b3d` only in the Shell regression test. Review challenged return of the actual provider row, a second same-key mount, and a failed offset predating local success.

On 45806c2a6, three of four narrow cases failed. Reset never read again, the second grid announced 501 and an old offset failure survived a successful reload. The fix shares the superseded read and result numbers by dispatcher, view, scope generation and correlation. It preserves Reset and honors a newer failure or 304. With patch SHA-256 `38cb412481e78913b2297f8841a498cdde2daf3ded3a13bbae85111f02de3673` applied, Shell passed 222/222 and SourceTools passed 254/254. A further two-pass review identified gaps in local badge filtering, failure before any successful page and mounting a peer after Reset. Those findings belong to 17.28.

For the next change, the four failures in `badge/red-before-fix.log` were the two badge cases, a stale failure and a missing provider row on the peer. The locally filtered nonempty source stays local through Reset. A first failure has a result number even before the first successful read. A new mount can restore the positive page over an empty seed. The projection suite then passed 99/99 and generator snapshots passed 35/35. The wider Shell run passed 1,730/1,730.

**Navigation and test scheduling.** On 47cacfda0 the Release solution passed 9,463/9,463 in 16m34s. The separate `python3 references/Hexalith.Builds/check.py` run exited 2. Shell passed 5,128, failed one and skipped one. `QueuedLocationChangedDiscardedWhenDisposeAsyncDetachesBeforeRendererRuns` recorded `commerce` before disposal. The navigation signal could precede worker completion. A disposable renderer no-op holding the worker after the signal reproduced that exact failure (0/1). At `FrontComposerShellLocationTrackingTests.cs:86` the test now starts disposal on the renderer turn before awaiting the worker. All original assertions, the 5 s bound and real background navigation remain. A fresh reviewer checked synchronous detachment in the shell. The held control passed 1/1 and direct DLL selector `-class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellLocationTrackingTests` passed 5/5. See `reseal/navigation-*.log`.

**Hosted failure on the upstream parent.** [CI build and tests on 29480593e](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51639637221/job/159618841364) failed after unit tests with Stryker official base pin drift. Reproduced on that ref with `python3 -m unittest -v tests.eng.test_stryker_compat.ContractTests.testDefinitionAndLicenseDriftRefuseBeforeBuild` (1 error). The independent change `e34a06f3563843ace5b8d7638c7e20e15ba0e438` restored 5.1.0 from 5.2.0. The same test passed on 8d1a488f8 and `python3 -m unittest -v tests.eng.test_stryker_compat` passed 28/28.

### Verification & AC Proof

| ID | Implementation | Check | Result on 8d1a488f8 |
|---|---|---|---|
| R1 | Integrated source and Builds above | Detached 17.24 comparison and clean-input replay | Source, Builds, selector and patch identities verified locally. |
| R2 | `FcLifecycleWrapper.razor.cs:577`, `RazorEmitter.cs:1419`, `fc-focus.js:900`, announcement and responsive specs | Focused Release and three-engine runs below | Scoped passes. Unfiltered zero, in-flight focus and published help failed. |
| R3 | `GeneratedProjectionAnnouncementTests.cs:2383` and the independent controls | Negative controls, pre-refresh timing assertion and rendered-row check | The isolated timing check passed. The one-row variant failed. Permanent regression gap remains. |
| R4 | `Directory.Build.targets:75–95`, `tests/e2e/package-lock.json:456`, release evidence | Version guard, graph replay, audit, hosted SHA and PR lookups | Hold. Missing approval and matching green CI. |
| R5 | [17.26](story-deliver-the-complete-deadline-instruction-once-plan.md), [17.28](story-announce-no-matches-and-hidden-details-after-filtering-plan.md), [17.29](story-verify-terminal-command-feedback-in-flight-plan.md) | Follow-up regressions and two-pass reviews | Returned the High to 17.28, terminal focus to 17.29 and live documentation and Metadata failures to 17.31. |
| R1 · replacement | `4e8179460..8d1a488f8` | Reran the generator, Shell, dependency and browser checks after the catalog merge. Independently reviewed the 15-file change and six-file successor. | Local evidence is specific to the source above. No inherited approval. |
| Invariants and boundaries | Six owning stories and the 17.24 baseline | Reviewed integration and kept native questions separate | NOT VERIFIED on native Windows. No 17.33 execution. |

Ubuntu WSL2 x64, SDK 11.0.101, Node 24.22.1, npm 11.19.1, Playwright 1.64.1 and PowerShell 7.6.2. Log root `~/.local/state/fc-1732-7484b0f7c-R3aEjQ1B/`. Set `d` to its `integration-release` directory for the command files and full class lists. `integration-commit` contains the exact-commit comparison, npm, graph and guard receipts. `frozen`, `badge` and `fallback` contain the earlier focused failures and controls. Incomplete runs on superseded inputs, including exits 137 and 143, receive no pass credit.

- The Release selectors passed 1,731 Shell, 254 SourceTools and 160 Testing tests with zero failures, errors or skips. This includes the Aspire catalog contract, lifecycle and polling, surface status, fresh rows, filters, focus, grid and generator checks. The identifier tool returned 3,863 test identifiers and 93 contract identifiers. The test digest `992ce6894c4dffbe2a4412f88c6507b9c123fca9b55da0aba453e9320c8a8fcf` matches the ledger.
- Earlier e7d4a571d CLI checks hit 34 PowerShell migration timeouts. Two mutation-report tests also timed out in an earlier Shell run. A single PowerShell version query took 37 s on the WSL mount table. The `linux-env.sh` runner uses the same UID and tools in a Linux mount namespace with the original resolver read-only. The first namespace lacked that resolver and failed to reach the anonymous source. No audit, timeout, test filter, credential or guard policy changed. The 0a53071c9 clean guard subsequently passed, including all 393 CLI tests.
- The Release solution passed 9,463/9,463 in 20m07s with no skips. All eight test modules produced separate TRX and Cobertura XML files. The clean `python3 references/Hexalith.Builds/check.py` run on 8d1a488f8 exited 0. Across its six unit projects, 7,316 passed and one live two-tenant production adapter check skipped because the endpoint, identities and tokens were absent. This includes 5,129 Shell passes with no failures. These runs overlap. No hosted result follows from a local guard pass.
- On both 47cacfda0 and 8d1a488f8 the focused browser selection passed 14/14 per engine. Separate disposable controls passed 12/12 each on Chromium and Firefox. All used zero retries. The first palette selection cleared the lower edge by 1.0 and 1.88 CSS pixels respectively. All four Reset combinations per engine recorded one AM-27 before activation. At expiry the live text included the complete AM-24 instruction. On both confirmation variants the formerly focused Hide control returned focus to submit. Intentional moves retained focus.
- With published help enabled, Firefox failed 2/2 on each revision (no skips or retries). Both 320×225 and 1280×900 received HTTP 404. The ordinary suite cannot establish publication.
- Repeated the 17.28 control and negative probe on clean 8d1a488f8 using `integration-commit/empty.sh` and `empty.diff`. The control with the earlier timing assertion passed. The one-row variant failed with the same stale row, one AM-02 write, no empty state and no CTA. See `empty-state.log` and `empty.log`. No failing case received credit from the ordinary suite.

- The unchanged AppHost and dependency-graph suites passed 240, skipped two nonapplicable SDK views and had zero errors on 8e9d57b5d. On 8d1a488f8 the same local command passed 239, skipped two and errored once. `test_debug_apphost_restore_uses_source_recovery_and_unique_ids` hit its 300 s Debug build limit. The direct restore and build succeeded with no warnings or errors in 18m58s of build time. The hosted Python suite passed. Keep the local timeout visible.

### Browser and accessibility evidence

Each engine ran 856 cases on 47cacfda0. Node helper, FC-NIP, settings storage, attempt validation, accessibility artifact validation and visual governance checks passed on that source. The Chromium legacy runner and live contract passed. Keep the earlier complete matrix separate from the interrupted runs on 8d1a488f8. Recovered cases count once, outside first passes.

| Source | Engine | First pass | Recovered | Failed | Skipped | Retries | Evidence |
|---|---|---:|---:|---:|---:|---:|---|
| 47cacfda0 | Chromium | 852 | 0 | 0 | 4 | 0 | Passed |
| 47cacfda0 | Firefox | 827 | 0 | 0 | 29 | 0 | Passed |
| 47cacfda0 | WebKit | 826 | 1 | 0 | 29 | 1 | Passed after Metadata retry |
| 8d1a488f8 | Chromium | 486 | 12 | 10 | 1 | 37 | 2 interrupted, 345 unrun |
| 8d1a488f8 | Firefox | 351 | 4 | 11 | 24 | 28 | 2 interrupted, 464 unrun |
| 8d1a488f8 | WebKit | 354 | 6 | 20 | 25 | 47 | 1 interrupted, 450 unrun |

For 8d1a488f8 the 60-minute local limit interrupted the full Playwright commands. The table uses the line reporter totals and completed retry lines. Interrupted and unrun cases are separate from explicit skips and do not count as passes. On 47cacfda0 the skips comprised four opt-in live/topology checks and, outside Chromium, 25 additional project-specific skips. On 8d1a488f8 only explicit skips observed before interruption are listed.

All three latest lanes built Counter.Web in Release and Debug, built the CLI and passed clean install, npm audit, typecheck, 55 Node helper checks, four FC-NIP checks and one storage-key check. Each full command used `timeout -s INT -k 90s 60m npx playwright test "--project=$ENGINE" --workers 2` after the focused run. The matching job budget is 60 minutes including setup. Local timing is diagnostic. The timed commands exited 137 and did not deliver an authoritative JSON report. Chromium passed 32 attempt-validator tests, visual governance, six legacy runner tests and the legacy live contract. Its artifact validator exited 1 with missing type, command focus, data formatting and toolbar evidence. The test-results tree also reached 287,640,871 bytes, above 50 MiB. Firefox and WebKit lost transient Playwright paths during collection. Their subsequent validators are NOT VERIFIED. No incomplete report qualifies the matrix. See `integration-release/resume-<engine>/playwright.log` and `errors/` for the retained records.

**Failure triage.** Independent review compared 67 cases per engine across the palette and announcement specs. All 201 passed on their first attempt at 47cacfda0. On 8d1a488f8 the local host reached a one-minute load average above 160 on 28 CPUs. This coincided with repeated failures. It does not establish their cause.

- **17.29, Framework and QA.** In `projection-command-announcements.spec.ts:1049` Start over appears around 5 seconds and the unheld terminal can remove it around 8 seconds. Several measurements caught the control disappearing or shifting. Some runs saw focus-ring pixels below 3:1. One WebKit late-field sample missed expected focus at removal without proving whether the four reverse Tabs had finished. At line 986 a Firefox move-away case recovered on retry. The held rejection case has different timing. Record insertion, input, active element at removal, ring paint and next Tab under lower contention with the existing checks. Do not infer native focus behavior.
- **17.27, Framework and QA.** `palette-native-accessibility.spec.ts:7` recovered on the first WebKit retry. On reopening, the input contained `counter` but the unfiltered options still selected Keyboard Shortcuts. Compare immediate input to the initial-focus-ready path and capture the search completion revision. This is separate from the F42 unit control.
- **F45, 17.31, Framework and QA.** Desktop Chromium again failed D2 Metadata at `responsive-accessibility.spec.ts:1205`. Both forced-colors modes exhausted their retries. Captured contexts show a 60 s timeout during focus or locator measurement. Recheck both directions and media modes together with the diagnostic link. Keep this separate from the public URL check.

For 47cacfda0 the authoritative successful attempts covered 116 distinct states per engine, 58 per theme, and 36 axe reports per engine with `wcag22aa`. There were no blocking, report-only or unknown results in those reports. The WebKit retry was the D2 Metadata traversal in forced colors. These figures do not qualify a replacement.

**AE-01–03 and AE-05–09.** The current raw state files include 116 distinct states per engine in light and dark themes. All recorded reduced motion and focus geometry. None reported focus geometry failure. Chromium and Firefox painted the system palette. WebKit exercised media rules only. The lowest measured normal and large text ratios were 5.195 and 8.275. The lowest icon ratio was 4.421. The weakest qualifying edge per control measured 3.902, with cues at 4.214. These grouped measurements use the best qualifying edge per control. Individual decorative edges can measure lower. The checks include reflow, spacing overrides, focus and semantic keyboard paths. Real zoom and speech remain unknown. The final attempt validator controls eligibility.

**AE-04.** Recomputed the spacing exceptions from all 116 raw inventories per engine, including repetitions, in both themes. Chromium and Firefox had 10,266 targets each and WebKit had 10,264. No inventory target reported failure. The table gives width × height in CSS pixels and minimum spare spacing after applying the 24 px circle test. Each theme gave the same values. Values are rounded to three decimals.

| Exception | Chromium | Firefox | WebKit |
|---|---|---|---|
| Compact radio | 16×16, 22.645 | 16×16, 22.645 | 16×16, 22.645 |
| Comfortable radio | 16×16, 39 | 16×16, 39 | 16×16, 39 |
| Roomy radio | 16×16, 24.527 | 16×16, 24.527 | 16×16, 29.761 |
| Counter breadcrumb | 61.578×16, 161 | 67.717×17, 161.5 | 67.705×16, 161.5 |

### Reproduction

The command files and full selectors are in the log directory above. Run inside a fresh checkout with the recorded root pins. The focused checks use 90 Shell, 25 SourceTools and one Testing class selector. These selections overlap the default lane. The solution uses one concurrent module to isolate timing failures. The shared guard runs separately at its own settings.

```bash
export DiffEngine_Disabled=true DOTNET_PROCESSOR_COUNT=3 MSBUILDDISABLENODEREUSE=1
dotnet run --project eng/analyzer-identifier-inventory -c Release -- .
for name in Shell SourceTools Testing; do
  proj=Hexalith.FrontComposer.$name.Tests
  dotnet build tests/$proj/$proj.csproj -c Release -m:1
  dotnet tests/$proj/bin/Release/net11.0/$proj.dll $(cat "$d/$name.args")
done
dotnet test Hexalith.FrontComposer.slnx --configuration Release --max-parallel-test-modules 1 \
  --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" \
  --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" \
  --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default \
  --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
python3 references/Hexalith.Builds/check.py
DOTNET_PROCESSOR_COUNT=8 python3 -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph
```

For the direct AppHost check, set `p=src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj` and `artifacts="$TMPDIR/artifacts"` inside the wrapper. Run `dotnet restore "$p" --artifacts-path "$artifacts" -p:Configuration=Debug -m:1 --nologo` then `dotnet build "$p" -c Debug -m:1 --no-restore --artifacts-path "$artifacts" --nologo`.

For each engine use the commands in [Browser runs](#browser-runs) below. Build Counter.Web Release with `-m:1 -p:EmitCompilerGeneratedFiles=true`, CLI Release with `-m:1` and Counter.Web Debug with `--disable-build-servers -m:1`. Run `npm audit --json` after each clean install. Before the full run, execute the following from `tests/e2e` with the same environment. These cases overlap the full matrix.

```bash
npx playwright test specs/filter-announcements.spec.ts specs/projection-command-announcements.spec.ts \
  --grep 'no-match filter|recovery (preserves|stays)|confirmation expiry .*focused Hide, forced colors none' \
  "--project=$ENGINE" --workers 2 --retries=0
```

Separate controls use a disposable copy of `independent.spec.ts` from the logs. They measure palette clipping, 1.1 and 3.1 second Reset at each width, deadline semantics and the focus destinations for both confirmations. Run `PLAYWRIGHT_SKIP_WEBSERVER=1 npx playwright test specs/independent.spec.ts --project="$ENGINE" --workers=2 --retries=0` with the spec's own host, then remove the probe. Check the actual published site with `FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0`.

### Open owners and handoff decision

Use the [original finding register](../../../review-oi-16-story-17-32.md#finding-register) and [delta register](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) for individual impact and ownership. The dated results here supersede older dispositions only for the exact scenarios rerun. The earlier patch table maps F1–6, F12, F14–24, F28 and F40–47 to their controls. Keep the following decisions explicit.

- **F7, Release and QA.** Identify the final source and Builds SHAs in one hosted, independent review with a URL, reviewer, date, findings and resolutions. Match both SHAs to a successful hosted CI run and attempt, including the applicable governed jobs. A patch digest or local agent review cannot release the candidate. Repeat review on changed inputs. [The known hosted failure](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51622460118) predates the corrections. Its browser jobs were skipped.
- **F8 and F13.** The FrontComposer E2E dependency owner must acknowledge the resolved lock and clean audit against the candidate. Dependency governance must establish the actual seal and activation history with Hexalith.CiCd. Do not waive the original push-base failure, reseal from this review or move the Builds pin. The guard only qualifies its own committed inputs.
- **F9, F10, F11, F28–33.** Framework should review the queued expiry proof with QA. Keep full audible delivery, repeated native context, browse-mode focus paint, keyboard overlap and operation attribution with UX and QA. Automation records DOM changes and focus. Hearing the final word, speech cancellation and actual Firefox 400% on native Windows remain NOT VERIFIED. These are carried checks for the later authorized run.
- **F25, Documentation 17.31.** `docs/diagnostics/HFC1002.md` exists. Publish or repair [the public diagnostic page](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) through the owning process. Verify HTTP 200 and the expected article at both widths. The published target returned 404 during this review.
- **F26 and F27.** QA must review the state matrix and visual exceptions on the same pair. Confirm live transport loss and recovery for 17.31. A simulated transition and a Counter.Web startup do not establish that result.
- **F34, F35, F37 and F38.** Keep the pending A–B–A transition, same-request refresh, malformed length and vetoed navigation with the respective Framework owners in 17.28 and 17.30 until independently dispositioned. **F36 and F39** have targeted delayed-focus and provider proofs. Longer delays and other provider combinations remain risks. **F47** stays with the CLI, governance, telemetry and palette owners pending comparable CI timing evidence.
- OI-16 stays open. Do not start 17.33, grant 17.25 product acceptance or declare 17.16 release readiness from this result.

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

## 28 December 2026 · Verification receipt for 97f09a0f2

**HOLD 17.32 and 17.33.** The automated checks passed on the frozen pair. F8 lacks written owner coverage for this pair. F7 lacks a hosted PR and an independent verdict. Verification ran on 27 December 20:25–23:02 UTC and finished on 28 December in Paris.

### R1 · Candidate and F13 replay

- [Main push 56985490827](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) at 17:09:07 UTC took [FrontComposer from `f060cf08786854c23704608cbde5b8cf9cdf60de` to `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`](https://github.com/Hexalith/Hexalith.FrontComposer/compare/f060cf08786854c23704608cbde5b8cf9cdf60de...97f09a0f2969d4a59719fcf261ea8ee3bf4c1243). The actual base equals the immediate parent and latest first-parent policy change. Only `eng/dependency-governance.md` changed (+14). [Builds v6.25.0](https://github.com/Hexalith/Hexalith.Builds/commit/4abb324547789db4f304f0a56fda67b3f90f1866) matched `4abb324547789db4f304f0a56fda67b3f90f1866` at the tag, gitlink, detached checkout and reusable workflow. Later shared changes, including `a18fa55ff`, are outside this receipt.
- [17.24](../../../review-oi-16-story-17-24.md) used `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. A standalone clone of the incremental bundle lacked prerequisite `c2f53697c9a9ec338dae821e636509498f92f4e4`. Verified and fetched the bundle into a disposable clone with that history. Detached `sha256sum -c` passed 7/7. `git diff --check` passed across `src samples tests`, 147 files (+11,984 / −1,918). Adding `Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json` to `git diff --binary` gave SHA-256 `9ebc6e17443040f9db699aa1a9ed69f47b95fcd7e51ff29ba4aa1b4874278965`.
- Repeated all five [activation commands](#f13-dependency-comparison-passed) with the actual base and a nonexistent `$TMPDIR/objects`. Catalog acquisition, validation (76 edges, nine selectors), object acquisition and both push comparisons exited 0 with `ok: true`. The two JSON comparisons matched byte for byte, 76 edges each side, zero changes or affected modules. Evidence digest `341d6a89cf2546eee5e5a8a361ed57a76301923b810b275bd450aff0c444b59a` matches activation. The focused AppHost guard passed 1/1. Matching 8.0.0 and 8.1.0 catalogs passed, both mismatches and unqualified versions failed as expected. Builds selects **8.0.0**. The isolated route-catalog gap on this pair, live dispatch, runtime approval and dependency release handoff remain outside this proof.

### R2 and R3 · Local checks and controls

Clean detached `run-with-temp` copies used the specified commits and root pins on Ubuntu 26.04 WSL2 x64, SDK 11.0.101, Node 24.22.1, npm 11.19.1, Playwright 1.64.1, Python 3.14.4 and PowerShell 7.6.2. Counts overlap. Unless listed, failures, skips, retries, interruptions and unrun cases were zero.

| Check | Fresh result |
| --- | --- |
| [Release reproduction](#reproduction), `DiffEngine_Disabled=true`, three processors, MSBuild node reuse off, one test module, five unchanged trait exclusions and `--no-artifact-post-processing` | 9,480 passed in 1h01m12.699s. Parsed eight TRX and eight Cobertura files. CLI 393, Contracts 308, Contracts.UI 13, Mcp 1,265, Shell.Bench 1, Shell 5,137, SourceTools 2,155, Testing 208. |
| Direct DLL `-class` selectors from the [replacement receipt](#27-december-2026-replacement-verification) and separate `-method` seal check | Shell 1,766, SourceTools 254, Testing 160. Inventory 3,863 test and 93 contract identifiers. `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed 1/1. |
| Additional Shell `-class` run, 245/245 including ProductBuildContractTests from the first selection | GovernanceProcessRunnerTests 5, AppHostNuGetAuditPolicyTests 4, ProductBuildContractTests 10, MutationReportValidationTests 45, CommandTargetGeneratedFormTests 78, EventStoreClientTests 79, ReconnectionReconciliationCoordinatorTests 24. |
| `python3 references/Hexalith.Builds/check.py` clean and again with `FC_PROPERTY_REPLAY=12601789253578305716,12289520505090396859,0` | Each passed 7,333 with one provisioned two-tenant skip and 239 report-only README findings. Shell 5,146 passes in 11m05s and 17m12s. Seed passed. Earlier timeout cause remains unknown. |
| `DOTNET_PROCESSOR_COUNT=8 python3 -B -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph` and direct Debug AppHost restore/build | 240 passed, two absent SDK 11 catalog views skipped (Timesheets net10, Platform SDK4.2). Debug passed within 300 s. Separate build had zero warnings or errors. |
| `python3 -B eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit`, `python3 -B -m unittest -v tests.eng.test_stryker_compat`, `pwsh -NoProfile ./eng/validate-docs.ps1` | Passed 3 tools / 139 bundled dependencies, 28/28 and DocFX. |

Checked bounded process and pipe waits, tree cleanup, 60 s Git wait plus 5 s drain, 120 s governance bounds and 10 s forwarded acknowledgement. Timer registration preceded fake-time advancement. The 249/250 ms and 29,999/30,000 ms checks passed. TRX confirmed both allocation cases, 52 lifecycle thresholds including both callback orders at 17 and 120 s, five empty fallback cases, ten F37 length cases and navigation disposal.

### R4 · Matching hosted CI and browser evidence

[Push CI 52142735365 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) succeeded 17:09:09–18:26:13 UTC. All seven jobs matched. [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161235238789) passed Stage 3 with 7,333 and one provisioned skip, SourceTools 2,155 plus 7 performance, Python 462 plus two skips, tool audit, docs, provider 83 and Debug Shell 154. [Router](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981181) passed. [Epic 9 live](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981035) passed first try, independent of the matrix skips and two earlier navigation retries on `c5452b1d3`. [Conditional restore](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981989) skipped.

Ran the [browser action](https://github.com/Hexalith/Hexalith.FrontComposer/blob/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243/.github/actions/browser-regressions/action.yml) commands locally, sequentially, with [Test settings](#browser-runs), fresh IDs and 60 min per engine including setup. After Counter.Web Release with `-p:EmitCompilerGeneratedFiles=true`, CLI Release and Counter.Web Debug, `npx playwright test "--project=$ENGINE" --list --reporter=list` found 862 in 47 files each. Full runs used `npx playwright test "--project=$ENGINE" --workers 2` and two configured CI retries. Local and hosted test IDs and final outcomes matched case by case. JSON, JUnit and embedded HTML counts agreed.

| Engine and hosted job | First pass each | Skipped each | Fail / retry / interrupted / unrun each | Local elapsed | Local results / report bytes | Hosted results / report bytes |
| --- | ---: | ---: | --- | --- | --- | --- |
| [Chromium](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981067) | 858 | 4 | 0 / 0 / 0 / 0 | 36m47s | 15,835,076 / 9,847,185 | 15,844,031 / 11,018,399 |
| [Firefox](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981019) | 833 | 29 | 0 / 0 / 0 / 0 | 41m58s | 17,101,713 / 10,266,578 | 17,091,119 / 11,459,837 |
| [WebKit](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/job/161245981122) | 833 | 29 | 0 / 0 / 0 / 0 | 41m56s | 14,303,839 / 8,823,961 | 14,285,196 / 10,004,792 |

The outer scheduler exited 143 during WebKit. Its original timed child continued. Observed completion and scratch cleanup separately. The aggregate WebKit wrapper exit is unavailable. Every individual command including Playwright and both validators recorded exit 0. No second matrix run. All browser output roots stayed below 50 MiB. Preserved reports and attachments before probes. Typecheck, 55 helpers, 4 FC-NIP, 1 settings, 32 evidence checks and both validators passed per engine. Legacy Chromium passed six runner tests and `story2.2:e2e`.

Each engine skipped the separately hosted live case and three disposable full-topology cases. Firefox and WebKit also skipped 24 Chromium-specific cases (10 dedicated host cases, 12 governance, documentation and CLI checks, one accessibility tree check and one style/motion check) and one capability each (Firefox bevel corners, WebKit expanded overflow clip margins).

All six archive SHA-256 values matched GitHub. All six ZIP integrity checks passed.

| Archive | SHA-256 |
| --- | --- |
| [browser-regressions-linux-results-firefox-1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17993346440) | `dd9e2096ebfeafadacf4a7b7aaaf877fafb0543d49fc9f20461f63ec325303b0` |
| [browser-regressions-linux-results-chromium-1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17992891075) | `8ffc6d11aade9086e9a3c83ccfb1b6f1a0082c3cf5818a4c06d7e43d10ab6592` |
| [browser-regressions-linux-results-webkit-1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17991918806) | `5aa5e42d914bdfd857eccaf18dcdbcbbd1b22ff0eaca3d087febdc0c851a134e` |
| [frontcomposer-integration](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17991001246) | `c6a94f3c3580431e55c69eafea34955b8624f3ec3d8d7471322887cd9d056694` |
| [epic-9-live-acceptance-artifacts](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17990904449) | `19e6efabb886cffd42a02c79ae3b4893211bcbf5bcf29117fa71aa5a68e194fe` |
| [frontcomposer-offline](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/artifacts/17990591591) | `8f3aedabdcd55512a612ccd02421190fd2995b71d23add15c23ddc6c75e12add` |

### Journey and accessibility reconciliation

The [checklist probes](story-review-the-integrated-accessibility-corrections.md#verification-checklist-for-97f09a0f2) ran outside the matrices. Each engine passed 18 overlapping filter, recovery and expiry cases with two workers and zero retries. The selector in `probes.sh` includes the full AM-27 and AM-22 group. The held and published-help commands below follow [step 3](story-review-the-integrated-accessibility-corrections.md#verification-checklist-for-97f09a0f2) exactly. Disposable `independent.spec.ts` controls passed 12/12 per engine. The initial palette cleared the lower edge by 2 / 1.883 / 1 px respectively. All four Reset probes per engine observed one AM-27 before activation at 1.1 or 3.1 s. The deadline ancestor had no role or label. All six confirmation expiry paths per engine ended on Batch Increment.

- **17.29 and F44.** All engines passed 40 unheld in-flight cases and six held rejections each. Final `command-focus` attachments matched owner and form histories with no missing observations. The separate one-worker, zero-retry WebKit selection passed 6/6 at 320×225 with forced colors off/on. Same form and scripted 14 px lower edge retained the Start over ring through AM-17. Shift+Tab away preserved View active command. At removal View had focus, terminal contrast measured 11.42:1, Tab reached Edit and retry and Amount 2 / Note OI16 survived. Retain the earlier 16 px shift for independent challenge.
- **F25 and F45.** Metadata traversal, forced remount and intercepted popup passed. Separately, `FC_VERIFY_PUBLISHED_HELP=1` Firefox passed 2/2 with one worker and zero retries. Keyboard activation at 320×225 and 1280×900 reached [HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) with HTTP 200, “Unsupported field type” and “How To Fix” covering a supported projection property type and a custom renderer. Direct GET returned 200 without redirects.
- **AE-01, AE-03, AE-05 and AE-09.** Reflow, text spacing overrides, focus geometry, keyboard, semantics and announcement checks passed. Matched 116 local and hosted states per engine, 58 per theme, all focus measurements without failure. Each matrix had 36 axe reports per engine with `wcag22aa`. Across 108 local and 108 hosted reports, zero serious/critical, report-only or unknown findings. **AE-02** actual zoom remains unverified.
- **AE-04.** 10,266 / 10,266 / 10,264 measured targets, zero failures. Minimum spare clearance under the 24 px circle rule in both themes for 16×16 Compact, Comfortable and Roomy radios was 22.645, 39 and 24.527 px (Roomy 29.761 on WebKit). Counter breadcrumb width × height and clearance were 61.578×16 / 161, 67.717×17 / 161.5 and 67.705×16 / 161.5 px.
- **AE-06, AE-07 and AE-08.** Light/dark minima were 5.195/5.204 normal text, 11.983 large (8.275 WebKit), 4.737/4.421 icons, 5.540/3.902 qualifying owner boundaries and 5.203/4.214 cues. All 116 states per engine recorded reduced motion. Chromium and Firefox painted the system palette, minimum boundaries 21 and cues 11.32 and 21 respectively. WebKit exercised media rules only.

| Announcement IDs | Scope of passing checks and limits |
| --- | --- |
| AM-01–03, 08, 09, 30 | Loading, empty recovery, operator result versus background silence, held slow/capped pages, failed and offline Retry. |
| AM-04–07, 32 | Cached owners by epoch, repeat silence, fallback off/on, actual 15 s poll and 3 s recovery expiry separate from the 30 s visual host. Simulated transport only. |
| AM-10–16, 18–20 | Progress, five submitted outcomes, polite unmapped rejection, focused validation and mapped summaries, blocked second attempt. Fixed mounts remain separate. |
| AM-17, 24 | Delayed warning and exhaustion, both queued orders, surviving focus, removal and late moves. Immediate expiry emitted AM-24 alone. |
| AM-21, 22, 27 | Fresh-row reveal in both orders, hidden detail, Clear, no-match, Reset and reapply. Hosted live evidence is separate. |
| AM-23, 26, 31 | Routes, drawer, tabs, Settings, failed navigation, authorization and fallback. Adopter veto remains open. |
| AM-25, 29 | Empty registry and startup failure have component/catalog evidence. Neither was induced on the successful browser host. |
| AM-28 | Initial and reopened palette, active option relationships, deduplication and 249/250 ms quiet window. |

### R4 and R5 · Owner returns and independent F7 handoff

**F8 remains open.** Both workspaces passed `npm ci`, `npm audit --json` (zero vulnerabilities) and `npm ls playwright cross-spawn --all`. The historical critical cross-spawn 7.0.6 finding predates the 7.1.2 lock. [Jérôme Piquot’s acknowledgement](#f8--written-dependency-acknowledgement) names only the two v6.24.3 pairs.

> FrontComposer E2E dependency owner, please confirm in dated writing that F8 covers both locks and these clean audit results for FrontComposer `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` with Builds v6.25.0 `4abb324547789db4f304f0a56fda67b3f90f1866`. Include `tests/e2e/package-lock.json` (Playwright 1.64.1, cross-spawn 7.1.2, SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e`) and `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` (Playwright 1.65.1, no cross-spawn, SHA-256 `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe`).

**F7 remains open.** At 22:53 UTC the run and commit had no associated PR and the commit had no comments. Main push 57025168811 advanced to `136a4dd3e` at 22:18 UTC. Release Owner and QA must provide a hosted PR with the exact verified head, this receipt, the bundle, integrated diff and matching CI to the [independent reviewer](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt). A replacement requires its actual history, fresh verification, CI and review. Challenge each High against a negative control across [F1–F43](../../../review-oi-16-story-17-32.md#finding-register) and [F44–F47](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register), including 17.19–23 and 17.26–31, the old WebKit observer and the 768-byte telemetry limit. Require the hosted URL, independent identity, UTC date, both SHAs, CI attempt, findings, resolutions, residual owners and impact and a reasoned verdict.

| Independent decision pending | Fresh evidence for Framework and QA |
| --- | --- |
| F39 · Other supported restored states | Unmodified `RestoredBadgeFilter_PartialSeed_WaitsForProvider` passed 2/2 before adding probes. Both 500-row seeds waited and rendered the remote match without false zero. |
| F34 · Stale or suppressed return to A | Disposable `providers.sh` inserted only `held.cs` into the scratch test. `ReplanHeldProvider(true)` advanced generation, emitted two AM-27 notices for A → held B → A and kept late B out. |
| F35 · Early, duplicate or missing notice | `ReplanHeldProvider(false)` retained identity and generation. No premature empty state on the second mount. Both grids settled with one shared AM-27. The two provider cases passed 2/2. |
| 17.27 · Need for a pre-focus control | Separate WebKit copy, `npx playwright test -c owner.config.ts specs/owner-timing.spec.ts --project=webkit --workers=1 --retries=0 --repeat-each=6`. Immediate fill followed focus by 5–18 ms (6/6), focus-ready by 31–51 ms (6/6). At input all 12 still selected Keyboard Shortcuts at revision 3. At completed revision 4 all selected CounterProjection with valid listbox and active option links. No pre-focus input occurred. The earlier retry remains unexplained. |

Return insufficient proof to Framework and QA. Retain [open follow-ups and impact](#open-follow-ups) for F27 real SignalR loss (QA), F36 delayed focus and F38 adopter veto (Framework), F47 concurrent modules (CLI, governance, telemetry and palette). Each is individually non-blocking under the owner decision. Reserve F10, F26 actual zoom and F29–F33 for separately authorized Windows NVDA with Firefox at 100%, actual 400% and the 900 px cases. App writes do not establish native focus paint, queued speech, cancellation, overlap, repeated context or audible delivery.

**No approval or external request.** Hold 17.33 until blockers clear, independent review is favorable and separate authorization follows. OI-16 stays open, 17.25 awaits a fresh passing native receipt and 17.16 awaits Product readiness. No qualification, release or publication decision.

**Evidence outside Git.** `~/.local/state/fc-1732-verify-97f09a0f2-5W3PkyYc/` holds `reproduction.txt`, exact scripts, selectors, `integrated.diff`, per-command exits, TRX/Cobertura, local reports, final-attempt attachments, probes and hosted archives. See `trx.log`, `hosted-report.log`, `<engine>-report.log`, `held-report.log`, `probe-summary.log` and `validate-all.log`. `sha256sum -c --quiet SHA256SUMS` passed for 2,081 files. Manifest SHA-256 `9f687994bdb1b9af3fef4b228d990dafdd9cc5de19af9da1d192affabf0a7cb9`. Rechecked the prior 28-file activation and 2,047-file replacement manifests without changing them.

### 28 December 2026 · F8 owner confirmation

**F8 confirmed for this pair only.** In this local session, the requester replied “I confirm” to the [F8 request](#r4-and-r5--owner-returns-and-independent-f7-handoff). This supersedes the pending F8 entries in both 28 December receipts for FrontComposer `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` with Hexalith.Builds v6.25.0 `4abb324547789db4f304f0a56fda67b3f90f1866`. The confirmation covers both lockfiles and their clean audits.

| Lockfile | SHA-256 | Audited versions | Vulnerabilities |
| --- | --- | --- | ---: |
| `tests/e2e/package-lock.json` | `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e` | Playwright 1.64.1, cross-spawn 7.1.2 | 0 |
| `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` | `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe` | Playwright 1.65.1, no cross-spawn | 0 |

**F7 remains open and 17.32 stays blocked.** Release Owner and QA still need a hosted PR at the verified head and an independent verdict covering F34, F35, F39 and the 17.27 timing comparison. Keep 17.33 on hold pending favorable review and separate authorization.

## 31 December 2026 · Independent F7 review of 97f09a0f2

**F7 recommendation · HOLD.** The lifecycle reviewer reproduced one medium-severity test gap that blocks R3. Grid, palette and provenance reviews were favorable within their scopes. All four requested decisions below were favorable.

**Owner amendment for this pair only.** The sole contributor and project owner replied “I authorize” to the proposal for fresh independent AI reviewers in place of the hosted F7 verdict. The owner retains final acceptance. This local review supersedes only the hosted-review format in the [F7 instructions](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt) for the frozen pair below. [PR #142](https://github.com/Hexalith/Hexalith.FrontComposer/pull/142) closed unmerged at 08:40:04 UTC on 31 December with zero reviews. It supplies historical context only.

Four independent Codex sessions started without the implementation conversation. Their review identities are `/root/grid`, `/root/palette`, `/root/lifecycle` and `/root/provenance`. The coordinating session checked provenance, reran targeted controls and recorded the reviewers’ conclusions. No reviewer granted owner acceptance.

### Blocking finding under R3 · Shell and QA

**The concurrency regression can pass without overlap.** In [CommandTargetGeneratedFormTests.cs, lines 71–107](https://github.com/Hexalith/Hexalith.FrontComposer/blob/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243/tests/Hexalith.FrontComposer.Shell.Tests/Generated/CommandTargetGeneratedFormTests.cs#L71-L107), the acknowledgement callback discards the result of its 10-second wait. Once that expires, [ForwardAction](https://github.com/Hexalith/Hexalith.FrontComposer/blob/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243/src/Hexalith.FrontComposer.SourceTools/Emitters/CommandLifecycleBridgeEmitter.cs#L113-L145) can remove its suppression entry before confirmation arrives. The dispatch assertion then tests sequential behavior.

The recorded Release case passed in 115 ms. The false pass was reproduced separately. Lifecycle waited for forwarding to finish before sending confirmation and verified the release event was still unset. The original assertions passed 1/1 in 10.465 s. This demonstrates a regression-test gap. No production loss of confirmation was observed.

**Return to Shell and QA.** Keep the timeout, capture its Boolean result and assert it after awaiting the forwarding task. [Subscriber exceptions are caught](https://github.com/Hexalith/Hexalith.FrontComposer/blob/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243/src/Hexalith.FrontComposer.Shell/Services/Lifecycle/LifecycleStateService.cs#L462-L471), so the assertion belongs outside the callback. In a disposable copy the proposed assertion passed the ordinary schedule in 0.420 s and rejected the forced sequential schedule in 10.374 s. See `ack.diff`, `guard.diff`, `guard-with-probe.diff` and the matching logs in the lifecycle evidence below. The other timer checks still wait for registration and preserve the 249/250 ms and 29,999/30,000 ms boundaries.

### Candidate and evidence

- FrontComposer [`97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/97f09a0f2969d4a59719fcf261ea8ee3bf4c1243) with Hexalith.Builds v6.25.0 [`4abb324547789db4f304f0a56fda67b3f90f1866`](https://github.com/Hexalith/Hexalith.Builds/commit/4abb324547789db4f304f0a56fda67b3f90f1866). The tag, gitlink, detached checkout and reusable workflow agree. Main push `56985490827` started at `f060cf08786854c23704608cbde5b8cf9cdf60de`. [Push CI 52142735365, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) succeeded. Six jobs passed, conditional restore skipped. All six GitHub artifact digests match the retained ZIPs.
- Clean detached copies under `run-with-temp` reproduced the [17.24 baseline](../../../review-oi-16-story-17-24.md) from `candidate.bundle` at `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. All seven input hashes matched. The 147-file product comparison and extended binary diff matched the [verification receipt](#28-december-2026--verification-receipt-for-97f09a0f2) byte for byte.
- Rechecked the 2,081-file and 2,025-file evidence manifests from 28 December. Recounted 9,480 passes in eight Release TRX files with eight Cobertura files. The review reused these full runs. Fresh checks below are separate and overlap earlier coverage.
- **F8 and F13.** Both lock hashes match the [owner confirmation](#28-december-2026--f8-owner-confirmation) and both archived audits report zero vulnerabilities. The seal changed only the consumer configuration digest in graph policy. Its activation child changed only dependency documentation. Reviewed both byte-identical [push replays](#f13-dependency-comparison-passed) with 76 edges per side, nine validated selectors and no affected modules. The fresh AppHost catalog guard test passed 1/1, rejecting both mismatch directions and unqualified versions. Builds still selects 8.0.0. Matching 8.1.0 is compatible. Isolated route readiness and live dispatch remain separate.
- **F25, F45 and F46.** A new GET of [HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) returned 200 and matched the retained article digest. The two live Firefox keyboard activations are distinct from the intercepted Metadata popup. The remount check verifies that the old table detaches and keyboard traversal resumes on the replacement. The co-mounted scroll control advances 32 then 1 ms around disposal and checks each instance separately.

### Four reviewer decisions

| Question | Disposition and discriminating evidence |
| --- | --- |
| F34 · Late B after A → held B → A | **Favorable.** Grid waited for a late B success action through a Fluxor subscriber. This removes ambiguity from an already cancelled wait. A retained its record, its zero count and its two AM-27 notices. No late B row appeared. |
| F35 · Second mount during a refresh | **Favorable.** Grid tested both a retained zero and a positive result changing to its first zero. No premature empty state or announcement appeared while held. The same generation settled in both views with exactly one cumulative AM-27 in each scenario. |
| F39 · Restored partial seed | **Favorable for the supported paths examined.** The 500-row cases and extended 501-row matching and nonmatching seeds kept the generated provider mounted. The held loader received the restored Success filter and returned the remote match. No false zero. Grid ran 15 Release cases across these questions and related regressions using real Fluxor and substitute loaders. All passed. |
| 17.27 · Input timing | **Favorable for editor input.** All 24 earlier trials entered text after focus. In four fresh WebKit cases, a key before the dialog opened reached the trigger, leaving the editor empty. Setting the value without an input event recreated the stale selection at revision 3 with valid ARIA links. Real input in both immediate and focus-ready paths completed revision 4 with CounterProjection selected. No extra pre-focus test is needed for editor input. This makes no claim about buffering keys before focus. Framework and QA retain the earlier retry as unexplained because its snapshot lacks event order and revision. |

### Coverage and limits

The reviewers traced the [original](../../../review-oi-16-story-17-32.md#finding-register) and [delta](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) registers against the [before and after controls](#returned-findings-and-negative-controls-r2-r3-r5) and [patch results](#verification--ac-proof-1).

- **Grid and generated views · F1–F6, F12, F14–F24, F37.** Offset totals, cache eviction and the exact versus capped count controls distinguish exclusion from missing data. Pending and failed reads stay silent. Fresh Reset checks the remote row. Clear checks exact focus and next Tab. Same-key remount and later focus controls use DOM fixtures alongside separate generated-grid tests. English and French AM-22 and AM-27 resources are present. The request parser bounds the remaining length before addition.
- **Speech, commands and navigation · F9, F11, F28, F40–F44.** Both queued callback orders at 17 and 120 seconds require AM-24 alone on expiry. Reviewers checked submitted commands separately from fixed mounts, nested alert capture, keyboard readiness, poll sampling and the dedicated 3-second recovery host versus the 30-second visual host. Each of six local and hosted engine reports contains 40 unheld and six held command cases with matching owner and form histories.
- **F26 and [AE-01–09 and AM-01–32](#journey-and-accessibility-reconciliation).** The primary local and hosted matrices each show 2,524 passes, 62 documented skips and no retries. The other local receipt records one recovered Chromium logo-order retry. Across both primary matrices each engine had 116 states per run, 58 per theme, and 36 axe reports per run. Zero blocking, report-only or unknown axe findings. Rechecked the density radio and breadcrumb spacing exceptions. WebKit exercised forced-color media rules only. Full-topology readiness remains unverified. Epic 9 live acceptance passed separately on this push.
- **WebKit and telemetry controls.** With only the older keyboard observer restored in scratch, both lower-edge cases failed on clipping after AM-17. The candidate passed all six held cases with one worker and zero retries, including move-away. The clean Release lifecycle service and telemetry classes passed 39/39. Substituting the shared activity source in the isolated allocation probe failed as expected at 10,420,264 bytes against 7,680,000 for 10,000 transitions. The 768-byte limit measures disabled logging with no listener on that source. Active sampling has a separate cost.

### Handoff

Keep [F27, F36, F38 and F47](#open-follow-ups) open with their recorded owners and impacts. The owner considers each individually non-blocking. Reserve F10, actual zoom for F26 and F29–F33 for separately authorized Windows NVDA and Firefox testing. Keep OI-16 open, 17.25 pending a fresh passing native receipt and 17.16 pending Product readiness.

**Hold 17.32 and 17.33.** Return the R3 finding to Shell and QA. A corrected candidate needs its own full identity, verification, matching green CI, applicable owner coverage and favorable independent review. The owner retains final acceptance and must separately authorize 17.33. No shared source or test correction, hosted approval, native run or release occurred in this review.

Evidence under `~/.local/state/` includes the following directories. Each contains a verified `SHA256SUMS` manifest.

| Review scope | Evidence directory |
| --- | --- |
| Lifecycle, overlap reproduction and proposed test change | `fc-1732-focus-97f09a0f2-RaCSy7nt` |
| Provider and grid controls | `fc-1732-independent-grid-97f09a0f2-fQTCEsOH` |
| Palette and input controls | `fc-1732-palette-97f09a0f2-PDqNVwlo` |
| Live provenance, manifest checks, AppHost guard and telemetry controls | `fc-1732-independent-97f09a0f2-fmJ5zjIx` |

## 31 December 2026 · R3 correction and replacement verification

**HOLD 17.32 and 17.33.** The owner authorized the test correction and replacement verification. Applied the [reviewed change](#blocking-finding-under-r3--shell-and-qa) to `CommandTargetGeneratedFormTests.cs` only. The callback records whether the release event arrived within ten seconds. The test asserts the result after joining the task, outside the subscriber exception handler. No production behavior, time limit or dependency changed.

**Focused proof on the reviewed base.** A clean detached `run-with-temp` copy started at `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` with Builds v6.25.0 `4abb324547789db4f304f0a56fda67b3f90f1866`. The unmodified test file was identical on this and the newer base. The applied diff matched the proposed patch and both test workspaces byte for byte (SHA-256 `573afe1e93f2bdfb10c28ca72c784b5bb27438a5821c3b64a438d8df777bb50f`).

| Release DLL selection | Result |
| --- | --- |
| `LifecycleBridge_ConcurrentDifferentTerminalIsNotSuppressedByForwardedAcknowledgement` with confirmation forced after forwarding ended | Original assertions passed incorrectly in 10.506 s. The new assertion rejected the same schedule in 10.594 s because `released` was false. Ordinary overlap passed in 0.619 s. |
| Correction alone, scheduling probe removed | Method passed 3/3 in separate processes. The overlapping `-class Hexalith.FrontComposer.Shell.Tests.Generated.CommandTargetGeneratedFormTests` selection passed 78/78 with zero failures, skips or unrun cases. |

**Replacement blocked before test execution.** Main at `37761cacdb390f7c2abd9dc070d826541db340d9` pins Builds v6.27.1 `2d3665a65ca6647b57537dffa4351f0e4e8e659d`. The Shell build used that base plus the local patch. Graph validation used the unchanged base commit. No immutable replacement or matching push CI exists yet.

1. `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` exited 1. [Directory.Build.targets line 90](https://github.com/Hexalith/Hexalith.FrontComposer/blob/37761cacdb390f7c2abd9dc070d826541db340d9/Directory.Build.targets#L90) permits 8.0.0 or 8.1.0. The catalog selects EventStore 8.2.0. [Base push CI 52951936799, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52951936799/job/163943477150) failed at the same guard before this edit. The AppHost baseline and the DocFX source build for the .NET tool audit also stopped there.
2. Catalog acquisition succeeded. `python3 -B eng/dependency_graph.py validate --commit 37761cacdb390f7c2abd9dc070d826541db340d9` exited 1 with `consumer projection root source selectors changed`. The [policy](https://github.com/Hexalith/Hexalith.FrontComposer/blob/37761cacdb390f7c2abd9dc070d826541db340d9/eng/dependency-graph-policy.json#L3760) still records Builds `4abb32454`.

**Checks that could run on the newer base.** The AppHost catalog guard test passed 1/1, including its explicit rejection of 8.2.0. Stryker compatibility passed 28/28. TypeScript, 55 Node helper tests, four FC-NIP checks, one settings key check, 32 accessibility evidence tests and six legacy runner tests passed. Both unchanged lockfiles matched the December 28 hashes. Both clean installs, dependency listings and npm audits succeeded with zero reported vulnerabilities.

**Owner return.** Dependency governance and FrontComposer maintainers need to reconcile the supported EventStore catalog and graph policy with the delivered Builds pin. Leave both guards intact. The clean Builds check, full Release and browser runs, F13 push replay, matching hosted CI, pair-specific F8 confirmation and independent F7 verdict remain outstanding for a replacement. The earlier review amendment and owner coverage were specific to the earlier pair. No commit, push, dispatch, rerun, acceptance or native authorization occurred.

Logs and scripts are under `~/.local/state/fc-1732-r3-naTwL8tU/`. See `verified-base/overlap.log`, `verified-base/class.log`, `current-build.log`, `current-guard.log`, `base-validate.json`, `parent-ci-failures.log`, `independent/exits` and `locks/exits`.

## 31 December 2026 · EventStore 8.2.0 and verification of the 31feb1270 push

**HOLD 17.32 and 17.33.** The owner reported a push during verification. I confirmed that [31feb1270f6ecf20cbb8a339f90048cdf508532b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/31feb1270f6ecf20cbb8a339f90048cdf508532b) contains the R3 correction, the 8.2.0 guard and tests, the preliminary graph update and the previous receipts. [Push CI 53000306742, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53000306742/job/164104550804) failed. This is a separate investigation from the [97f09a0f2 verification](#28-december-2026--verification-receipt-for-97f09a0f2). That pair's F7 HOLD and F8 confirmation remain intact.

### Published inputs and F13

- GitHub main activity `57783933645` identifies `37761cacdb390f7c2abd9dc070d826541db340d9` as the push base and immediate parent. The latest policy change is the five-file push itself. It cannot serve as its own documentation-only activation.
- The gitlink, detached checkout, v6.27.1 tag and hosted workflow agree on Builds `2d3665a65ca6647b57537dffa4351f0e4e8e659d`. The Story 17.24 bundle verified with its prerequisite and all seven input hashes matched. The integrated binary diff from `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` through `31feb1270` over `src samples tests Directory.Build.targets Directory.Packages.props eng/dependency-graph-policy.json` has SHA-256 `b9c244697a94ff0c45d18f62aa397064ed3d4a7131525c524bacf005352f8750`.
- `python3 -B eng/dependency_graph.py acquire-catalogs --event-base "$base" --candidate "$c"` passed with those full SHAs. `validate --commit "$c"` exited 1 because the policy required FsCheck.Xunit.v3 3.6.0 and Builds supplies 3.6.1. `acquire --event-base "$base" --candidate "$c" --destination "$TMPDIR/objects"` and `diff --event push --event-base "$base" --candidate "$c"` on both local and acquired objects exited 1 with `consumer projection root source selectors changed`. Both diff outputs matched. No successful F13 digest exists for this push.
- The clean `python3 references/Hexalith.Builds/check.py` and hosted Stage 3 both exited 2. Shell had 5,134 passes, 12 failures and one skipped live two-tenant test without provisioned endpoints and identities. All failures were in `FrontComposerUiAppHostTests`. Four downstream jobs were skipped. GitHub returned zero artifacts. No browser or live result can be inferred.
- Separate Release DLL selections on the pushed SHA passed Shell 1,766, SourceTools 254, Testing 160, the seven additional classes 245 and the identifier seal 1. Selections overlap. The original and temporary held F39 probes passed two cases each. The tool audit, 28 Stryker compatibility tests, DocFX and inventory passed.

### Local qualification and corrections

The owner authorized local alignment of Memories to 4.6.0 and McpCli to 6.0.6 plus AppHost test fixture corrections. I kept the production readiness checks and all gitlinks unchanged. Jobs used `run-with-temp`, clean detached starting points, root-declared checkouts, .NET SDK 11.0.101, Python 3.14.4, PowerShell 7.6.2, Node 24.22.1 and npm 11.19.1. The four-file follow-up diff before this receipt has SHA-256 `fe0bba79143ad1b8375ddd502d28ca3b5d64e2e2a4ab5781f225e4ba63353316`.

| Check | Result |
| --- | --- |
| EventStore packages | Builds selects 8.2.0. The v8.2.0 tag, release declaration and 13 package repository commits agree on `73f7c664e8323be142acf45e5019de3c5e33e31b`. Verified declaration source hashes, package identities and assembly bytes. ApiCompat 11.0.101 passed all 26 comparisons from 8.0.0 and 8.1.0 to 8.2.0. Both Builds PowerShell catalog validators passed for 339 packages and 159 audit families. The Debug source gitlink remains `29888de94a59453772885ab11a7704f3560afaec`. |
| Policy | Kept an exact FsCheck.Xunit.v3 requirement at 3.6.1 and recomputed the consumer configuration digest as `4d4853494b484b48393670f645ab2471d0c1f98297c54eafd5ebb16dbfaeadb1`. `validate --commit` on temporary Git **tree** `dca28137d9eac79e54fd109474c61402da5108fb` passed with 76 edges and nine selectors. This previews the local edits only. |
| Python | `python3 -B -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph` initially reproduced the FsCheck error. The final patch passed 241 of 243 with two inapplicable legacy Timesheets and Platform catalog skips. Guard coverage includes matching 8.0.0, 8.1.0 and 8.2.0 catalogs, mismatches and unqualified versions. `python3 -B tests/e2e/scripts/verify-isolated-readiness.test.py` passed 86/86. |
| AppHost regression | The same 12 failures reproduced in 57 Release cases with both pins aligned. Four-port fixtures and health responses missing `jwt-contract` and `route-catalog` were stale. Added separate test catalog configuration, port and credentials. Checked invalid readiness only after a healthy control, covered every missing health component, catalog port reuse, shared metadata and both Redis files. All 61 cases passed after correction. |
| Release | `dotnet build Hexalith.FrontComposer.slnx -c Release -m:3` passed with both pin changes. The final Shell build passed. The AppHost, command-target, EventStore client and reconnection selections passed 242/242 together, including the 61 AppHost cases. The separate identifier seal passed 1/1. Both inventory digests still match the ledger. |
| Debug | `dotnet build Hexalith.FrontComposer.slnx -c Debug -m:3` initially reported six NU1109 errors. The Memories change cleared four, then the McpCli change cleared two. The solution still failed with six compiler errors in EventStore and Tenants, including duplicate UniqueIds and EventStore.Contracts assemblies and missing bearer APIs. An explicit static graph restore also failed with Tenants selecting McpCli 6.0.3 against 6.0.6. The direct AppHost Debug build passed with `--disable-build-servers -m:1 -p:BuildInParallel=false`. A direct UI.Tests build hit a concurrent package write. With `-m:1 -p:BuildInParallel=false` it built and all 33 tests passed. The full solution with those flags and `--disable-build-servers` still exited 1 with three CS1704, one CS0234 and two MSB4181 errors. |

The first duplicate Python run was stopped under disk pressure and replaced by the completed final run. An initial combined class and method filter selected zero tests and is excluded. The standalone package file already stores CRLF in Git. Plain `git diff --check` flags the two edited carriage returns. `git -c core.whitespace=cr-at-eol diff --check` passed with the original file convention retained.

### Owner return and independent F7 handoff

**F8 remains open for a replacement.** Both workspaces passed `npm ci`, `npm audit --json` and `npm ls playwright cross-spawn --all` on the push with zero reported vulnerabilities. The E2E dependency owner should confirm in dated writing that the following two locks and fresh audit results are covered for the exact eventual FrontComposer activation SHA and Builds SHA.

- `tests/e2e/package-lock.json` · SHA-256 `a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e` · Playwright 1.64.1 and cross-spawn 7.1.2.
- `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` · SHA-256 `99c0c8a1e2c9e84e99e98daaa7f25b3c61577eaad693ff15c8ffbb6e8b1a92fe` · Playwright 1.65.1 and no cross-spawn.

**F7 stays on HOLD.** Return the remaining Debug source conflicts to FrontComposer and the dependency owners. Release Owner and QA need the [separate seal and activation](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal), successful matching push CI and a fresh integrated receipt. The failed push changed policy, and the local edits have no push identity. The serial eight-module coverage lane, full browser matrix, held browser controls and timing comparison remain pending on that activation. No live dispatch or native assessment occurred. Independent review must revisit R3 overlap, both dependency changes, readiness negative controls, F13, F8 and the four F34, F35, F39 and 17.27 decisions under the [story review instructions](story-review-the-integrated-accessibility-corrections.md#independent-f7-review-prompt). The earlier reviewer exception was pair-specific. No commit, push, workflow dispatch, rerun, self-approval or authorization for 17.33 was made here.

Local evidence is under `~/.local/state/fc-1732-82-nOprA7lZ/`. See `family-all.log`, `Debug-build.log` and `verification/` with `activity.json`, `ci-final.json`, `ci-jobs.json`, `ci.txt`, `graph.log`, `guard.log`, `final-code.diff`, `final.json`, `cohort/`, `locks/` and `tasks`.

## 1 January 2027 · Debug solution source selection

**Local follow-up to 31 December. Story 17.32 remains blocked.** Used `run-with-temp` and clean detached copies of FrontComposer `31feb1270f6ecf20cbb8a339f90048cdf508532b` with the recorded root gitlinks, including Builds v6.27.1 `2d3665a65ca6647b57537dffa4351f0e4e8e659d`. Applied the local corrections with SHA-256 `0a63bb0bdb85f951faa92f02c7f67cf6c6aa0468599c461659b26ec650bf644e` for `ok/fix.diff` excluding this result file. The historical verification of `97f09a0f2` and [failed push 53000306742](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53000306742) stand unchanged.

The old solution restore succeeded but selected packages in three shared assets files where AppHost used projects. The regression reproduced all three conflicts. The new `Directory.Solution.targets` forwards source paths and catalog selections to Debug solution entries. The reference targets keep the embedded FrontComposer flag off sibling projects and stop the specific UI import at the SDK boundary. UI.Tests now inherits the ordinary SDK properties on its two direct EventStore references. A caller-supplied import still propagates. A trial hit MSB4092 from nested quotes. The final target computes the solution path separately.

| Local check on .NET SDK 11.0.101 | Result |
| --- | --- |
| `dotnet build Hexalith.FrontComposer.slnx -c Debug` | Both `-m:3` and `-m:1 -p:BuildInParallel=false --disable-build-servers` passed with zero warnings and errors. The final parallel trace recorded one `CoreCompile` each for Commons.UniqueIds, EventStore.Contracts and EventStore.Gateway. An earlier trial with only the solution targets recorded four, four and two respectively. |
| Static graph | The forced restore passed on warm assets. A clean `dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Debug -p:RestoreUseStaticGraphEvaluation=true -m:1` still exited 1 with NU1109 in Tenants.Server and Tenants.Client (McpCli 6.0.3 against 6.0.6). Passing only the four version properties failed Tenants SDK qualification. Passing the full AppHost source properties as globals allowed a clean restore, Debug `--no-restore -m:2` build and 33/33 UI tests to pass. See `ok/forward.sh` for the exact extraction from the Tenants.UI reference. Keep the failure with the static flag alone open for the dependency owners. |
| Direct Debug | AppHost and UI.Tests built serially with zero warnings and errors. All 33 UI tests passed after both the parallel solution build and the direct project build. |
| Release | `dotnet build Hexalith.FrontComposer.slnx -c Release -m:3` passed with zero warnings and errors. All 256 Shell cases passed across AppHost, command targets, EventStore client, reconnection, product build and audit policy. |
| Dependency tests | `python3 -B -m unittest -v tests.eng.test_apphost_dependency_modes tests.eng.test_dependency_graph` passed 242 of 244 with the two inapplicable Timesheets net10 and Platform SDK4.2 catalog cases skipped. |
| Graph preview | Consumer configuration SHA-256 `22a65a5a09b68a31a58e00c28ec5d920248305e0ac9b6e8ae87e60564e37a586`. `python3 -B eng/dependency_graph.py validate --commit 60a2749b20b2858a2502b1876db928a0f33b84de` passed 76 edges and nine selectors on a temporary Git **tree**. Include the new solution targets file in the next seal. |

CLI verification only. The CRLF-aware diff check passed. Plain `git diff --check` still reports the two package pin lines described above. Local evidence is under `~/.local/state/fc-1732-debug-uVlKAbuj/` with `base-assets.log`, `red.log`, `compile.jsonl`, `ok/` and `SHA256SUMS`.

**F7 stays on HOLD.** Review the new source selection and SDK boundaries alongside the 31 December handoff. F13 still needs a separate seal, activation and matching successful push CI. Repeat the integrated checks on that exact pair and obtain dated F8 owner confirmation covering both locks and fresh audits. No commit, push, dispatch, rerun or self-approval. Story 17.33 remains blocked pending favorable independent review and separate authorization.
