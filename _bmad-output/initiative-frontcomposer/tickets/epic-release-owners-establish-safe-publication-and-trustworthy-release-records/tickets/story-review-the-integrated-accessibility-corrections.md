---
id: 32
type: "story"
title: "Review the integrated accessibility corrections"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R1", "R2", "R3", "R4", "R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
after: [26, 27, 28, 29, 30, 31]
refined: true
hitl: true
risk: "high"
---

# Review the integrated accessibility corrections

## Description

An independent reviewer checks the combined corrections and regression evidence from 17.26 through 17.31. QA receives one reviewed candidate for 17.33.

The previous local bundle has no matching hosted review or CI. Its automated passes coexisted with three native High findings. This review covers the replacement including test and fixture changes.

## Requirements

- **R1** — When corrections converge, the reviewer shall identify one immutable candidate by full source and Builds SHAs.
- **R2** — When reviewing the candidate, the reviewer shall check each changed journey against its regression evidence.
- **R3** — If a test can pass without exercising the transition, then the reviewer shall require a discriminating regression.
- **R4** — If review or CI provenance is missing or mismatched, then QA shall withhold the native handoff.
- **R5** — If a blocking finding remains, then the reviewer shall return it to its owning correction.
- **R1** — If the candidate changes, then the reviewer shall repeat review on the replacement.

## Invariants & Boundaries

Review integrated fixes after all six correction and coverage stories. Keep verification-only unknowns explicit for 17.33. A missing native result cannot become a pass during code review.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Scope | Inspect the integrated diff against the 17.24 baseline, including prior 17.19–23 behavior, specimens, generated paths, localization, focus and observer changes. | Each High, Medium and gap maps to an owner, evidence and disposition. Require a failing-before and passing-after demonstration for reproduced defects. Separate unverified risks from confirmed defects. | Independent code review |
| Regression | Run focused lifecycle, polling, surface status, grid, generated output, focus, filter and fresh-row tests. Run browser typecheck, palette, route, sidebar, speech, authorization, table, reconnect, projection and accessibility suites. | Record exact commands, environments, pass/fail/skip/retry counts and overlap. Include Chromium and Firefox, supported WebKit coverage and the governed CI lanes. No weakened checks or unexplained omissions. | Test records and hosted CI |
| Accessibility | Check AE-01–09 on changed states in light and dark themes. Include spacing overrides, 24 px targets, focus paint, contrast, forced colors, reduced motion, semantic keyboard checks and axe with wcag22aa. | No serious or critical axe impact. Identify unclassified results and capability limits. Remeasure each exception including density radios and breadcrumb spacing. | State matrix and visual review |
| Release to QA | Match review URL, reviewer, date, findings and resolutions to successful hosted CI run and attempt and both SHAs. Reconcile the historical critical npm audit with fresh results and written dependency-owner coverage for both lockfiles on this pair. | Only a reviewed candidate with passing regressions and applicable gates goes to 17.33. No suppressed audit, inherited approval or unsupported waiver. Residual Medium items have named owners and impact. | Signed or attributed review record |

Verify: Match full source and Builds revisions to review and green hosted CI. Check the regression matrix, resolve blocking findings and document each residual.

## References

- [Epic 17 requirements R1, R2, R3, R4, R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#accessibility-floor)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Command lifecycle](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)
- [Responsive navigation](../../../ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html)

## Notes

### 2 January 2027 replan for Builds v6.28.0 and EventStore 8.2.2 activation

**17.32 remains blocked. Only verification on `0d8a7a6fd` + Builds `v6.28.0` is ready.** Use the [2 January activation check](story-review-the-integrated-accessibility-corrections-result.md#2-january-2027-eventstore-822-activation-and-builds-v6280-replan) and [matching push CI 53299252235, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/attempts/1). This checklist supersedes the Dec 27 `97f09a0f2` pickup order and the legacy plan’s pickup instructions; all historical receipts (including the Dec 31 independent F7 HOLD on `97f09a0f2`, the R3/8.2.0 and 1 Jan Debug records, and all prior owner decisions) stay intact. Do not push another child on `main` ahead of verification without a new replan.

**Blast radius (`97f09a0f2` → `0d8a7a6fd`).** Zero runtime changes under `src/Hexalith.FrontComposer.{Shell,SourceTools,Contracts,Contracts.UI,Testing,Cli,Mcp}` or `samples/` (the `17.19`–`17.23`, `17.26`–`17.31` and `backlog/1` fixes remain intact; `backlog/1` is now `done`). Changed inputs requiring fresh verification and independent review:
- **R3 overlap fix (`31feb1270`):** `CommandTargetGeneratedFormTests.cs` now captures and asserts the 10-second `ManualResetEventSlim.Wait` boolean after awaiting forwarding (closing the Dec 31 F7 HOLD finding pending independent verification).
- **EventStore `8.2.2` / Builds `v6.28.0` / AppHost (`23950718b`, `c0d3d6057`, `ea8e6f2fb`, `0cdbfcc27` → `0d8a7a6fd`):** Builds `v6.28.0` selects EventStore `8.2.2`; `Directory.Build.targets` qualifies `8.0.0`/`8.1.0`/`8.2.0`/`8.2.2`; standalone `Directory.Packages.props` pins Memories `4.6.0` and McpCli `6.0.6`; `Directory.Solution.targets` and `eng/FrontComposer.SourceReferences.targets` fix Debug solution source selection; `src/Hexalith.FrontComposer.AppHost/*` restores isolated gateway readiness with the route catalog; `FrontComposerUiAppHostTests.cs` grows to `61` cases; `eng/dependency-graph-policy.json` requires `FsCheck.Xunit.v3` `3.6.1` and seals the 46-file consumer configuration (including `eng/docfx/FrontComposer.Docfx.csproj`). Runtime approval stays separate in `16.3`/G-3.
- **Visual baseline & replay stabilization (`7c6fbd7f4`):** `tests/e2e/helpers/visual-baseline.ts` and `scripts/visual-baseline-footer.{d.mts,mjs,test.mjs}` assert the live footer copyright year and pin only that 4-digit year to `2026` in `generated-command-visual.spec.ts` and `specimen-accessibility.spec.ts`; `ProjectionFallbackRefreshSchedulerTests.cs` replaces a racy `SpinWait` with an explicit async replay completion signal.
- **Browser workflow, helpers, product checks & `EndToEnd` lockfile (`beaa21079`):** `.github/actions/browser-regressions/action.yml` raises `--workers 2` → `--workers 4`, runs Counter/CLI build, browserless helpers (including `visual-baseline-footer.test.mjs`), `a11y-state-evidence.test.mjs`, and `validate:visual-governance` on `chromium` only; `responsive-accessibility.ts` and `accessibility-state-matrix.spec.ts` add DOM style/parent/Euler-tour caching, split `expectMeasuredSurfaceContrast`, and batch `IntersectionObserver` visibility checks; `mcp-fail-closed-security.spec.ts` (8), `mcp-resources.spec.ts` (4), and `mcp-schema-fingerprint-negotiation.spec.ts` (7) skip outside Chromium (+19 skips on Firefox/WebKit: `48` vs `29`); `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd` aligns from Playwright `1.65.1` to pinned `1.64.1` (new lockfile SHA-256 `04f07a4c0b083795121b913cc7e88274bd0a05226cd0eba527472f5f90ea5ce3`) and reuses prebuilt Release `Counter.Web.dll` under `CI`. Note that seal CI `53297932384` (`0cdbfcc27`) failed WebKit under `--workers 4` (`one-at-a-time-execution-policy.spec.ts:68` 3/3 + `accessibility-state-matrix.spec.ts:350` flake), and activation CI `53299252235` (`0d8a7a6fd`) had 1 Firefox retry (`palette-native-accessibility.spec.ts:877`) and 1 WebKit retry (`accessibility-state-matrix.spec.ts:350` `needs-review`).
- **GOV-1 spec fold (`fea5f123b`, `2669dfc9b`):** Folded `spec-gov-1/` into `initiative-frontcomposer.md` (`R39`–`R44`) and moved `owner-decisions.md` to the initiative root. No Epic 17 scope, ordering, or companion contracts (`prd`, `ux`, `architecture`) were invalidated.

1. Framework and QA run the full verification checklist below on `0d8a7a6fd` + Builds `v6.28.0`. Verify F13 replay, the R3 overlap fix and negative control, the `7c6fbd7f4` and `beaa21079` changes, the hosted Firefox/WebKit retries and `0cdbfcc27` WebKit contention signal, and resolved F25 as a regression.
2. In parallel, the dependency owner must explicitly confirm **both** lockfiles in dated writing for `0d8a7a6fd` + Builds `v6.28.0` (including the changed `EndToEnd/package-lock.json` SHA-256 `04f07a4c0b083795121b913cc7e88274bd0a05226cd0eba527472f5f90ea5ce3`). Release Owner and QA must supply a hosted PR with exact head `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` for F7 (`commits/0d8a7a6fd.../pulls` returned `[]`; the Dec 31 local AI-reviewer exception applied only to `97f09a0f2`). If a replacement commit is required, return its actual history for replan and repeat verification, CI, F8 and review.
3. After verification, use the [independent F7 review prompt](#independent-f7-review-prompt). Hold `17.33` until all blockers clear and separate authorization follows a favorable hosted verdict. Keep `OI-16` open, `17.25` pending a fresh passing native receipt and `17.16` pending Product readiness.

#### Verification prompt

```text
$bmad-agent-dev Verify blocked Story 17.32 only. Read the working-tree story,
result and owner decisions. Follow “Verification checklist for 0d8a7a6fd”.
Use run-with-temp and clean detached copies of these exact revisions.
FrontComposer 0d8a7a6fd2240fbd8be8944a993156a15d1ec95a
Builds v6.28.0 50bc1e26ce3771775bb7be1ad49bb38692de382a
F13 push base 0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca
Match push CI 53299252235 attempt 1. Never substitute HEAD.
Replay F13, run the full checklist and append a dated verification receipt.
Preserve all prior evidence. Flag any missing F8 owner confirmation for both
lockfiles (including the updated EndToEnd lockfile) and prepare the hosted
independent F7 PR review handoff. No tracked changes beyond the receipt,
workflow dispatches or reruns, commits, pushes or self-approval.
Keep 17.33 blocked pending favorable hosted independent review and separate authorization.
```

#### Verification checklist for 0d8a7a6fd

**1. Freeze the inputs and replay F13.** Read the [17.24 baseline](../../../review-oi-16-story-17-24.md), [original findings](../../../review-oi-16-story-17-32.md#finding-register), [additional findings](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) and dated receipts (including the Dec 31 F7 HOLD and 2 Jan activation check). Read instructions in the shared checkout and append the receipt there. Run all checks in disposable copies. Check GitHub main activity `58088227371` (`2027-01-02T12:45:27Z`), the immediate parent, latest first-parent policy commit and actual push base against seal `0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca`. Confirm only `eng/dependency-governance.md` changed (`+9/−0`). Match the Builds gitlink, detached checkout, `v6.28.0` tag and hosted reusable workflow to `50bc1e26ce3771775bb7be1ad49bb38692de382a`. Stop on identity drift and report it for replan.

Use `run-with-temp` with clean detached FrontComposer copies under `$TMPDIR/FrontComposer`, only root-declared pins, .NET SDK `11.0.101` and Node `24` (`v24.22.1`, npm `11.19.1`; do not substitute Node 26). Save logs outside Git in a new directory under `~/.local/state/`. For GitHub use `GH_CONFIG_DIR="$HOME/.config/gh"` per command, unset `GH_TOKEN` and `GITHUB_TOKEN`, verify `gh api user --jq .login` returns `jpiquot` and use `gh auth git-credential` for HTTPS. Stop on denial. Verify all seven `17.24` inputs from `~/.local/state/frontcomposer-17-24/candidate.bundle` (fetching into a clone with prerequisite `c2f53697...`), confirm `git -c core.whitespace=cr-at-eol diff --check` is `0` across `src samples tests` (`175` files, `+13,515 / −2,271`), and match both the standard 6-path binary diff SHA-256 (`6831ab12a6dd5d0feeeabf439ed01621ca8463c3a8e099609224e09b37bdd853`) and extended 14-path binary diff SHA-256 (`eaf46057f4078de8c6d7dfd43f2cbe2b2728b96ec5a061e3e9fbb2be129c688c`) to the 2 January activation check. Run the [replay procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal) with `seal=0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca` and `candidate=0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` using a fresh nonexistent `$TMPDIR/objects` destination. Require all five commands to exit `0` with `ok: true`, `76` edges, `9` validated selectors, `changes: []`, `affected_modules: []`, byte-identical diffs and evidence digest `b510a0969f0166af785ac405e15d6d5eaa7f64ebf640871ec183184e87428881`. Recheck the AppHost guard matrix for matching `8.0.0`, `8.1.0`, `8.2.0` and `8.2.2` catalogs, rejected mismatches in both directions and unqualified versions (Builds `v6.28.0` selects `8.2.2`). Keep `16.3`/G-3 runtime approval, live dispatch and static-graph Debug restore follow-up separate.

**2. Run the local `.NET`, guard, seal, Python and npm checks.** Repeat the [Release commands](story-review-the-integrated-accessibility-corrections-result.md#reproduction) and [28 December verification](story-review-the-integrated-accessibility-corrections-result.md#28-december-2026-integrated-verification-on-97f09a0f2) on this pair. Use the prior `Shell.args`, `SourceTools.args` and `Testing.args` from `~/.local/state/fc-1732-2f3e33125-20261227-091403/` as selectors only, and additionally include `GovernanceProcessRunnerTests`, `AppHostNuGetAuditPolicyTests`, `ProductBuildContractTests`, `MutationReportValidationTests`, `CommandTargetGeneratedFormTests`, `FrontComposerUiAppHostTests` (`61` cases), `ProjectionFallbackRefreshSchedulerTests`, `EventStoreClientTests`, `ReconnectionReconciliationCoordinatorTests` and `AnalyzerPolicy_IdentifierInventory_MatchesSeal`. Confirm `CommandTargetGeneratedFormTests.LifecycleBridge_ConcurrentDifferentTerminalIsNotSuppressedByForwardedAcknowledgement` passes and separately verify in a disposable scratch copy that forcing sequential completion after forwarding now fails on `released.ShouldBeTrue()`. Confirm `ProjectionFallbackRefreshSchedulerTests` replay completion signal and `backlog/1` listener-isolation tests (`InformationDisabledOversizedIdentifiers*`, 768 B ceiling) pass. Run the clean Builds guard (`python3 references/Hexalith.Builds/check.py`), serial Release default lane (`--max-parallel-test-modules 1`, all eight TRX/Cobertura pairs, five default trait exclusions, `--no-artifact-post-processing`), identifier seal, Python graph/AppHost/readiness tests (`tests.eng.test_apphost_dependency_modes`, `tests.eng.test_dependency_graph`, `tests.eng.test_mutation_triage`, `tests.eng.test_pack_release_packages`, `tests/e2e/scripts/verify-isolated-readiness.test.py`), unmodified `.NET` tool security audit, Stryker compatibility (`tests.eng.test_stryker_compat`) and DocFX (`pwsh -NoProfile ./eng/validate-docs.ps1`). Also verify Debug `FrontComposer.UI.Tests` (`33/33`) and note the static-graph Debug restore follow-up separately. Keep all limits and exclusions unchanged.
Run `npm ci`, `npm audit --json` and `npm ls playwright playwright-core cross-spawn --all` under Node `24` in **both** browser workspaces (`tests/e2e` and `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd`). Record both lockfile SHA-256 digests (`a718990a1fb8345bd4db0c310ffd35b5d5f12c8a82265b349a0f5fb5ca79e35e` and `04f07a4c0b083795121b913cc7e88274bd0a05226cd0eba527472f5f90ea5ce3`, both Playwright `1.64.1`, `cross-spawn@7.1.2` in `tests/e2e` only, `0` vulnerabilities) and check for dated written F8 owner confirmation naming this exact pair and both lockfiles. If missing, return the precise owner request. Do not post externally or infer consent.

**3. Run the browser matrix and challenge `beaa21079` / `7c6fbd7f4`.** Follow the [browser action](../../../../../.github/actions/browser-regressions/action.yml) and [browser runs](story-review-the-integrated-accessibility-corrections-result.md#browser-runs). Use fresh IDs, one engine at a time in its own detached checkout, `Counter.Web` Release built with `-p:EmitCompilerGeneratedFiles=true`, `Cli` Release, `Counter.Web` Debug `--disable-build-servers`, CI retries and 60 min including setup per full engine. Recount with `--list` (expect `862` cases per engine, with `4` skips on Chromium and `48` skips on Firefox/WebKit after `beaa21079` scoped `19` browser-independent MCP cases to Chromium). Run Chromium, Firefox and WebKit specs (note that hosted CI now uses `--workers 4`; run the full local solo matrix at `--workers 2` to match prior local baselines or match `--workers 4` explicitly and state the choice — do not hide contention), browserless helpers (including `scripts/visual-baseline-footer.test.mjs`), typecheck, `a11y-state-evidence.test.mjs`, legacy Chromium (`npm run test:runner` + `npm run story2.2:e2e`, checking `run-story-2-2-e2e.cjs` prebuilt-binary behavior), `validate:a11y-artifacts` and `validate:visual-governance`. Verify all `7/7` visual baselines per engine pass with `pinFooterCopyrightYearForVisualBaseline` asserting live year `2027` before pinning to `2026`. Preserve JSON, JUnit, HTML and final-attempt attachments before separate probes. Explain every skip and retry, require zero final failures, interruptions and unrun cases and keep each output root within `50 MiB`.

Run these separately from `tests/e2e` with `--workers=1 --retries=0`, plus targeted zero-retry checks for the hosted `0cdbfcc27`/`0d8a7a6fd` retried/failed specs:

```bash
npx playwright test specs/projection-command-announcements.spec.ts --project=webkit --grep 'in-flight Rejected blocked (same form|lower edge|move away)' --workers=1 --retries=0
FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0
npx playwright test specs/one-at-a-time-execution-policy.spec.ts --project=webkit --grep 'accepted pending command blocks another generated form until terminal confirmation' --workers=1 --retries=0 --repeat-each=3
npx playwright test specs/accessibility-state-matrix.spec.ts --project=webkit --grep 'actual lifecycle wrapper (warning|needs-review) retains immediate text and system-color cues' --workers=1 --retries=0 --repeat-each=3
npx playwright test specs/palette-native-accessibility.spec.ts --project=firefox --grep 'Configure Counter permits immediate Tab reopen at 320px' --workers=1 --retries=0 --repeat-each=3
```

Check the six held cases against [CI and focused checks on `c5452b1d3`](story-review-the-integrated-accessibility-corrections-result.md#ci-and-focused-checks-on-c5452b1d3), and report whether the `0cdbfcc27`/`0d8a7a6fd` WebKit/Firefox failures reproduce or reflect `--workers 4` contention vs `beaa21079` helper changes (`responsive-accessibility.ts` / `accessibility-state-matrix.spec.ts`). Retain unheld outcomes, expiry, grid, navigation, Metadata and recovery controls.

**4. Prepare the four independent decisions and AE/AM reconciliation.** Replay the disposable F34/F35 probes, F39 partial seeds and `17.27` timing comparison apart from unchanged suites. Copy `held.cs`, `providers.sh` and `setup-long.sh` from the selector directory to a new external `$r`, set `$c=0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` and `$b=50bc1e26ce3771775bb7be1ad49bb38692de382a`, never write into an earlier evidence directory, and check `RestoredBadgeFilter_PartialSeed_WaitsForProvider` before adding `ReplanHeldProvider`. Copy `owner-timing.spec.ts` and `owner.config.ts` from `~/.local/state/fc-1732-owners-2f3e33125-pEcquKF7/` into a separate disposable copy under `tests/e2e/specs` and `tests/e2e` respectively:

```bash
npx playwright test -c owner.config.ts specs/owner-timing.spec.ts --project=webkit --workers=1 --retries=0 --repeat-each=6
```

Report actual focus/input order, completed search revision and selected option. Reconcile AE-01–09 and AM-01–32, light/dark, spacing, 24 px exceptions, keyboard, contrast, forced colors, motion and `wcag22aa`, confirming `beaa21079`'s DOM caching and batched `IntersectionObserver` preserve exact target counts (`10,266`/`10,266`/`10,264`), `116` states, `36` axe reports (`0` serious/critical/unknown) and contrast minima per engine. Report unknowns, platform limits, live topology and native gaps separately.

**5. Record the result.** Match all seven jobs and all six artifact digests to [Push CI `53299252235`, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/attempts/1). Compare hosted counts, retries (`1` Firefox, `1` WebKit), and skips (`4` Chromium, `48` Firefox/WebKit) with the [2 January activation check](story-review-the-integrated-accessibility-corrections-result.md#2-january-2027-eventstore-822-activation-and-builds-v6280-replan). Keep seal CI `53297932384` WebKit failure, unrun `qualification.yml`, separate `Release` `53311642959`, and Epic 9 live acceptance separate from matrix skips. Return commands, versions, pass/fail/skip/retry/unrun counts, overlaps, links, digests, owners and limitations in a new dated receipt. Hold on any failure or missing proof. No self-review, `17.33`, Product decision or release.

#### Independent F7 review prompt

```text
Independent hosted PR reviewer for Story 17.32, review only. Release Owner and QA
must supply a hosted PR at exact head 0d8a7a6fd2240fbd8be8944a993156a15d1ec95a,
the exact verified pair below, the fresh 2 January (or later) verification receipt,
fresh written F8 lockfile coverage for both lockfiles, and green Push CI 53299252235
attempt 1. Note that the Dec 31 local AI-reviewer amendment applied only to 97f09a0f2
and does not carry forward. Verify identities independently. Reject a different PR
head, inherited CI, self-approval or a local-only review. Without that evidence return HOLD.

Compare the complete delta from local 17.24 candidate.bundle
2d2a135cfc749ae7ca920707bdab8073b2c98dcd / Builds 3702ce2dfe9a505339def782e7c5871205cea3b4
through 97f09a0f2969d4a59719fcf261ea8ee3bf4c1243 and seal
0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca to FrontComposer
0d8a7a6fd2240fbd8be8944a993156a15d1ec95a with Builds v6.28.0
50bc1e26ce3771775bb7be1ad49bb38692de382a and push CI 53299252235 attempt 1.
Check all seven 17.24 hashes and both binary diff digests.

Inspect every post-97f09a0f2 change in addition to the full 17.19–23 and 17.26–31
scope across F1–F47 and the dated receipts:
1. R3 blocking fix (31feb1270): verify CommandTargetGeneratedFormTests captures and
   asserts released.ShouldBeTrue() outside the subscriber exception handler, rejecting
   the forced-sequential schedule that caused the Dec 31 F7 HOLD.
2. Visual baseline & replay stabilization (7c6fbd7f4): verify pinFooterCopyrightYearForVisualBaseline
   strictly asserts the live calendar year before pinning only the 4-digit year to 2026
   without masking footer chrome/contrast/layout, and verify ProjectionFallbackRefreshSchedulerTests
   preserves its replay invariant.
3. Browser workflow, accessibility helpers, product checks & EndToEnd lockfile (beaa21079):
   verify --workers 4, Chromium-only helper/governance/MCP gating (+19 skips on Firefox/WebKit),
   DOM style/parent/Euler-tour caching in responsive-accessibility.ts, batched IntersectionObserver
   and reused icon samples in accessibility-state-matrix.spec.ts, and EndToEnd alignment to
   Playwright 1.64.1 weaken zero assertions or coverage. Challenge the seal CI 53297932384
   WebKit failure (one-at-a-time-execution-policy.spec.ts:68 + accessibility-state-matrix.spec.ts:350)
   and activation CI 53299252235 retries (Firefox palette-native-accessibility.spec.ts:877 and
   WebKit accessibility-state-matrix.spec.ts:350) to determine whether --workers 4 contention
   or helper changes mask a product or test defect.
4. EventStore 8.2.2 guard, Debug source targets, AppHost readiness & dependency seal
   (23950718b, c0d3d6057, 0cdbfcc27 -> 0d8a7a6fd): inspect Directory.Build.targets,
   Directory.Packages.props, Directory.Solution.targets, eng/FrontComposer.SourceReferences.targets,
   FrontComposerUiAppHostTests (61 cases), eng/docfx/FrontComposer.Docfx.csproj, F13 replay,
   and keep 16.3/G-3 runtime approval separate.
5. Product & regression controls: require a discriminating negative control for each High
   and before/after evidence for every reproduced defect. Challenge deadline speech, initial
   palette clipping, missing filter feedback, fixed mounts vs submitted commands, telemetry
   listener isolation (backlog/1 done in 2f3e33125, intact at 0d8a7a6fd) and 768-byte limit,
   Shell timeout changes, and the WebKit lower-edge fix/move-away/ordinary keyboard paths.

Give four explicit dispositions with reasons and evidence on this pair:
- F34: can late B replace A or suppress the second AM-27 after A -> held B -> A?
- F35: can a second mount during same-request refresh announce early, twice or never?
- F39: can a supported restored partial seed lose its provider or report false zero?
- 17.27: compare immediate and focus-ready input at completed search revision and decide
  whether a pre-focus control is needed (reconciling the Dec 31 favorable editor-input finding
  against fresh 0d8a7a6fd trials).

Verify F13 activation, fresh written F8 owner coverage for BOTH lockfiles
(tests/e2e SHA-256 a718990a... and updated EndToEnd SHA-256 04f07a4c..., 0 vulnerabilities),
F25 live help, retries and AE-01–09 / AM-01–32 coverage. Keep F27 real SignalR loss,
F36 delayed focus, F38 adopter veto and F47 concurrent --max-parallel-test-modules 2 open
with owners and impact (individually non-blocking under the Dec 27 owner decision).

Return the hosted PR review URL, independent reviewer identity, UTC date, both full SHAs,
matching green CI URL and attempt, findings, controls, resolutions, residual risks and a
reasoned recommendation or HOLD. Route blockers to owners. Reserve F10, F26 actual zoom
and F29–F33 for separately authorized Windows NVDA with Firefox at 100%, actual 400% and
the 900 px cases. Do not start 17.33 or grant OI-16/Product acceptance.
```

### 27 December 2026 replan for the EventStore 8.1.0 activation

**Historical pickup order for `97f09a0f2`.** Superseded by the [2 January 2027 replan](#2-january-2027-replan-for-builds-v6280-and-eventstore-822-activation) after main advanced to `0d8a7a6fd` + Builds `v6.28.0`. Preserved verbatim below for provenance alongside its [28 December verification receipts](story-review-the-integrated-accessibility-corrections-result.md#28-december-2026-integrated-verification-on-97f09a0f2), [28 December F8 confirmation](story-review-the-integrated-accessibility-corrections-result.md#28-december-2026--f8-owner-confirmation), and [31 December independent F7 HOLD](story-review-the-integrated-accessibility-corrections-result.md#31-december-2026--independent-f7-review-of-97f09a0f2).

**17.32 remains blocked. Only verification is ready.** Use the [activation receipt](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-eventstore-810-activation) and [matching push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1). This checklist supersedes the [legacy plan’s pickup instructions](story-review-the-integrated-accessibility-corrections-plan.md#implementation-notes) and earlier requests to arrange activation. Do not push another child.

1. Framework and QA repeat the integrated checks below. The [compatibility seal](../../../../../eng/dependency-governance.md#2026-12-27-eventstore-810-compatibility) admits a matching 8.1.0 catalog. The pinned catalog still selects 8.0.0. Preserve the [Shell and WebKit controls](story-review-the-integrated-accessibility-corrections-result.md#ci-and-focused-checks-on-c5452b1d3) and recheck resolved F25 as a regression.
2. In parallel, the dependency owner must explicitly cover both lockfiles on this pair for F8. Release Owner and QA must identify a hosted PR with this exact head for F7. No associated PR was found. If a replacement is necessary, return its actual history for replan and repeat verification, CI and review. Even a documentation-only successor changes the candidate.
3. After verification, use the [independent review prompt](#independent-f7-review-prompt). Hold 17.33 until all blockers clear and separate authorization follows a favorable verdict. Keep OI-16 open, 17.25 pending a fresh passing native receipt and 17.16 pending Product readiness.

#### Verification prompt for 97f09a0f2

```text
$bmad-agent-dev Verify blocked Story 17.32 only. Read the working-tree story,
result and owner decisions. Follow “Verification checklist for 97f09a0f2”.
Use run-with-temp and clean detached copies of these exact revisions.
FrontComposer 97f09a0f2969d4a59719fcf261ea8ee3bf4c1243
Builds v6.25.0 4abb324547789db4f304f0a56fda67b3f90f1866
F13 push base f060cf08786854c23704608cbde5b8cf9cdf60de
Match push CI 52142735365 attempt 1. Never substitute HEAD.
Replay F13, run the full checklist and append a dated verification receipt.
Preserve all prior evidence. Flag any missing F8 owner confirmation and
prepare the independent F7 handoff. No tracked changes beyond the receipt,
workflow dispatches or reruns, commits, pushes or self-approval.
Keep 17.33 blocked pending favorable independent review and separate authorization.
```

#### Verification checklist for 97f09a0f2

**1. Freeze the inputs and replay F13.** Read the [17.24 baseline](../../../review-oi-16-story-17-24.md), [original findings](../../../review-oi-16-story-17-32.md#finding-register), [additional findings](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) and dated receipts. Read the instructions in the shared checkout and append the receipt there. Run all checks in disposable copies. Check GitHub main activity 56985490827, the immediate parent, latest first-parent policy commit and actual push base against the seal in the prompt. Confirm only `eng/dependency-governance.md` changed. Match the Builds gitlink, detached checkout, tag and reusable workflow to the prompt. Stop on identity drift and report it for replan.

Use `run-with-temp` with clean detached FrontComposer copies under `$TMPDIR`, only
root-declared pins, SDK 11.0.101 and Node 24. Save logs outside Git in a new directory.
For GitHub use `GH_CONFIG_DIR="$HOME/.config/gh"` per command, unset `GH_TOKEN` and
`GITHUB_TOKEN`, verify `gh api user --jq .login` returns `jpiquot` and use `gh auth git-credential` for HTTPS. Stop on denial. Verify all seven 17.24 inputs and hash
the integrated diff using the [recorded path list](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-replacement-verification). Run the [replay procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal) with the actual base equal to the immediate parent and latest seal. Use a fresh
nonexistent `$TMPDIR/objects` destination. Require validation, catalog acquisition,
object acquisition and push diff on both local and acquired objects to succeed with
76 edges, no changes or affected modules. Compare the evidence digest with the activation receipt. Never reuse the old
`qualify.sh` base. Recheck the AppHost guard matrix for matching 8.0.0 and 8.1.0
catalogs, rejected mismatches in both directions and unqualified versions.
Keep the isolated route-catalog gap and live dispatch outside this proof.

**2. Run the local checks.** Repeat the [Release commands](story-review-the-integrated-accessibility-corrections-result.md#reproduction) and [December 27 verification](story-review-the-integrated-accessibility-corrections-result.md#verification--ac-proof)
on this pair. Use the prior Shell.args, SourceTools.args and Testing.args from
~/.local/state/fc-1732-2f3e33125-20261227-091403/ as selectors only. Include
GovernanceProcessRunnerTests, AppHostNuGetAuditPolicyTests, ProductBuildContractTests,
MutationReportValidationTests, CommandTargetGeneratedFormTests, EventStoreClientTests,
ReconnectionReconciliationCoordinatorTests and the AnalyzerPolicy_IdentifierInventory_MatchesSeal
method. Check bounded waits, timer registration and 249/250 ms and
29,999/30,000 ms boundaries. Run the clean Builds guard, serial Release default
lane with all eight TRX/Cobertura pairs, identifier seal, Python graph and AppHost
tests, tool audit, Stryker compatibility and DocFX. Keep all limits and the five default trait exclusions.
Run `npm ci`, `npm audit --json` and `npm ls playwright cross-spawn --all` in both browser
workspaces. Record lock hashes and check for written F8 coverage naming this pair.
If missing, return the precise owner request. Do not post externally or infer consent.

**3. Run the browser matrix.** Follow the [browser action](../../../../../.github/actions/browser-regressions/action.yml) and [browser runs](story-review-the-integrated-accessibility-corrections-result.md#browser-runs).
Use fresh IDs, one engine at a time, two workers, CI retries and 60 min including
setup per full engine. Recount with `--list` after building Counter.Web in Release with `-p:EmitCompilerGeneratedFiles=true`. Expect 862 cases per engine on unchanged inputs. Run Chromium, Firefox and
WebKit specs, helpers, typecheck, legacy Chromium
and artifact validators. Preserve JSON, JUnit, HTML and final-attempt attachments
before separate probes. Explain every skip and retry, require zero final failures,
interruptions and unrun cases and keep each output root within 50 MiB.

Run these separately from `tests/e2e`.

```bash
npx playwright test specs/projection-command-announcements.spec.ts --project=webkit --grep 'in-flight Rejected blocked (same form|lower edge|move away)' --workers=1 --retries=0
FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0
```

Check the six held cases against “CI and focused checks on c5452b1d3” in the result.
Retain unheld outcomes, expiry, grid, navigation, Metadata and recovery controls.

**4. Prepare the four independent decisions.** Replay the disposable F34/F35 probes, F39 partial seeds and 17.27 timing comparison
apart from unchanged suites. Use the retained held.cs and providers.sh procedure in
a separate scratch copy. Copy held.cs, providers.sh and setup-long.sh from the
selector directory to a new external `$r`. Set `$c` and `$b` to the full source and Builds
SHAs in the prompt. Never write into an earlier evidence directory. Check RestoredBadgeFilter_PartialSeed_WaitsForProvider
before adding ReplanHeldProvider. Use the 17.27 owner probe and config from
~/.local/state/fc-1732-owners-2f3e33125-pEcquKF7/ in a separate disposable copy under `tests/e2e/specs` and `tests/e2e` respectively.

```bash
npx playwright test -c owner.config.ts specs/owner-timing.spec.ts --project=webkit --workers=1 --retries=0 --repeat-each=6
```

Report actual focus/input order, completed search revision and selected option.
Reconcile AE-01–09 and AM-01–32, light/dark, spacing,
24 px exceptions, keyboard, contrast, forced colors, motion and wcag22aa. Report
unknowns, platform limits, live topology and native gaps separately. Require zero
serious or critical axe results. Compare 116 states and 36 axe reports per engine.

**5. Record the result.** Match all jobs and six artifact digests to CI 52142735365 attempt 1. Compare
the hosted matrix with the activation receipt. Keep the prior Epic 9 navigation
retries separate from this first-pass live result and the matrix skips. Return
commands, versions, pass/fail/skip/retry/unrun counts, overlaps, links, digests,
owners and limitations in a new dated receipt. Hold on any failure or missing proof.
No self-review, 17.33, Product decision or release.

#### Independent F7 review prompt for 97f09a0f2

```text
Independent hosted PR reviewer for Story 17.32, review only. Release Owner and QA
must supply the hosted PR, exact verified pair, fresh receipt and successful matching
push CI URL and attempt. Verify identities independently. Reject a different PR head,
inherited CI, self-approval or a local-only review. Without that evidence return HOLD.

Compare the complete delta from local 17.24 candidate.bundle
2d2a135cfc749ae7ca920707bdab8073b2c98dcd / Builds 3702ce2dfe9a505339def782e7c5871205cea3b4
through seal f060cf08786854c23704608cbde5b8cf9cdf60de to FrontComposer
97f09a0f2969d4a59719fcf261ea8ee3bf4c1243 with Builds v6.25.0
4abb324547789db4f304f0a56fda67b3f90f1866 and push CI 52142735365 attempt 1.
Check all seven hashes. Inspect the EventStore guard, tests and reseal.
Distinguish 8.1.0 compatibility from the pinned 8.0.0 selection.
Trace 17.19–23 regressions and 17.26–31 corrections through both finding registers
F1–F47 and the dated receipts. Inspect product, generated paths, localization,
specimens, observers, tests and dependencies. Require a discriminating negative
control for each High and before/after evidence for every reproduced defect.
Challenge deadline speech, initial palette clipping, missing filter feedback, fixed
mounts versus submitted commands, telemetry listener isolation and the 768-byte limit.
Check the Shell timeout changes preserve assertions and deadlines. Challenge the
WebKit lower edge with the old observer and new test in isolation, then verify the
fix, move-away and ordinary keyboard paths without focus theft or clipped paint.

Give four explicit dispositions with reasons and evidence. F34, can late B replace
A or suppress the second AM-27 after A → held B → A? F35, can a second mount during
same-request refresh announce early, twice or never? F39, can a supported restored
partial seed lose its provider or report false zero? For 17.27, compare immediate
and focus-ready input at completed search revision and decide whether a pre-focus
control is needed. All 24 comparison trials entered text after focus. Return
insufficient proof to Framework and QA. Check F13 activation, F8 owner scope,
F25 live help, retries and AE/AM coverage. Keep F27 real SignalR loss, F36 delayed
focus, F38 adopter veto and F47 concurrent modules open with owners and impact.
The four follow-ups are individually non-blocking under the December 27 decision.

Return the hosted review URL, independent identity, UTC date, both full SHAs,
matching green CI URL and attempt, findings, controls, resolutions, residual risks
and a reasoned recommendation or HOLD. Route blockers to owners. Reserve F10,
F26 actual zoom and F29–F33 for separately authorized Windows NVDA with Firefox
at 100%, actual 400% and the 900 px cases. Do not start 17.33 or grant acceptance.
```

### 27 December 2026 replan for Builds v6.25.0

**Historical pickup order for `c5452b1d3`.** The [earlier evidence](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-main-and-builds-v6250) and [original prompts](https://github.com/Hexalith/Hexalith.FrontComposer/blob/625ea8ed1624750bb2662338c4add6a72457aa3a/_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md#verification-prompt) apply only to that replan.

1. **Dependency governance and Release** must resolve the [F13 push comparison](story-review-the-integrated-accessibility-corrections-result.md#dependency-policy-and-provenance). The landed seal is `c5452b1d325d2df32677649a430eb75595533c2b`. Arrange the separate documentation-only activation under [the repository procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal). Return the actual push event and both revisions. A local note cannot activate policy.
2. **Framework and QA** verify that exact successor. The [Shell timeout mitigation](https://github.com/Hexalith/Hexalith.FrontComposer/commit/605d9af0b4d76f3a0c32b62a4ad8f5fbc0747009) and [17.29 WebKit fix](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8253fe2a42c807182cf159e5d021c43c4a628e93) are present. Review their behavior and any new failures. Confirm F8 scope with the dependency owner. F25 publication remains resolved.
3. **Release Owner and QA** arrange a hosted PR review tied to the verified source and Builds SHAs. Establish that review path early. A push to main with no associated PR leaves F7 open. Any changed head, including a documentation-only child, needs its own verification, green hosted CI and independent review. Return failures to their owners.

### 27 December 2026 owner decisions

**[Hosted CI 52080233100, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/job/161034986592) failed.** Shell and QA own the Stage 3 timeout (6,797.71 s). All 9,480 local Release tests passed on rerun. Framework and QA must examine the [WebKit focus retry](story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-results-on-the-replacement) in 17.29. Require green CI on the verified pair before F7 can clear the hold. The independent reviewer must disposition F34, F35, F39 and the 17.27 timing comparison. Keep 17.33 in the backlog pending separate authorization.

[Local acknowledgement and evidence](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-owner-decisions) supersede the outstanding owner requests below for both `4486ef32b` and replacement `2f3e33125`. Jérôme Piquot acknowledged F8. F34, F35, F39 and 17.27 await independent disposition. F27, F36, F38 and F47 remain open follow-ups that do not individually block 17.33.

**Keep 17.32 blocked and 17.33 held.** [F25 publication and live QA](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) resolved the earlier 404. See the [replacement verification and independent review handoff](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-replacement-verification). The December 26 CI result covers the earlier source only.

### 26 December 2026 replan

**17.32 remains blocked. Hold 17.33.** The [December 26 verification receipt](story-review-the-integrated-accessibility-corrections-result.md#26-december-2026-verification) supersedes the December 24 correction queue and development prompts. The [board record](story-review-the-integrated-accessibility-corrections-plan.md) keeps the hold for published help, owner responses and independent review. Native verification follows this review.

| Verified input | Identity |
| --- | --- |
| FrontComposer | `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` |
| Hexalith.Builds v6.24.3 | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` |
| Actual push base | `884e24f06300f8c71ffe807345c97d3636196179` |
| Hosted push CI | [51967603068, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1) passed. The later receipt commit `dad3e6c7d` records this result only. |

The grid now clears the stale row. Command focus and Metadata navigation passed on this pair. All 9,479 serial Release tests passed across eight modules. The Builds guard, dependency graph comparison against the actual push base, .NET tool audit, Stryker compatibility and both npm audits passed. Local and hosted Chromium, Firefox and WebKit accounted for all 858 selected cases per engine with explained skips and zero final failures. Local Chromium recovered one Metadata retry. Hosted browsers needed none.

#### F25 · Documentation owner and QA

The direct request and both live Firefox keyboard checks returned HTTP 404. Restore the [public HFC1002 page](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) through the DocFX and Pages publication process. Return the deployment link and date to [17.31 diagnostic help](story-verify-projection-recovery-and-diagnostic-help.md#notes). QA then runs the [unintercepted Firefox check](story-verify-projection-recovery-and-diagnostic-help-result.md#f25--published-hfc1002-help-tracked-separately) from `tests/e2e` at 320×225 and 1280×900. Record the canonical final URL, HTTP 200, “Unsupported field type”, HFC1002 and “How To Fix” covering both a supported projection property type and a custom renderer. The local article and intercepted popup leave publication unverified.

#### Owner acknowledgements and dispositions

Return dated evidence or an explicit disposition with owner and impact against the [open items in the receipt](story-review-the-integrated-accessibility-corrections-result.md#open-owner-returns-unrun-jobs-and-handoff-hold). Collect these in parallel with Documentation.

| Owner | Return to the independent reviewer |
| --- | --- |
| FrontComposer E2E dependency owner · F8 | Acknowledge both lockfiles in writing on the verified pair. Both clean audits found zero vulnerabilities with cross-spawn 7.1.2 and Playwright 1.64.1. |
| Framework and QA · 17.27 palette | Compare immediate input with input after focus is ready against the completed search revision. WebKit reopened successfully without that separate diagnostic. |
| Framework and independent reviewer · 17.28 filtering and 17.30 navigation | Record a decision on F34/F35 pending reads, F36 delayed focus, F39 provider coverage and F38 adopter veto without focus handling. F37 length handling passed 10/10. |
| QA · 17.31 recovery, F27 | Supply live SignalR loss and recovery evidence or document the remaining gap for review. Simulated events cover handlers only. |
| CLI, governance, telemetry and palette owners · F47 | Triage the earlier concurrent failures. Return comparable evidence with `--max-parallel-test-modules 2` or a documented disposition. The serial pass leaves concurrency unverified. |

**Coverage limits.** Dependency governance and Release should distinguish the green F13 push comparison from the unrun Product qualification and Release workflows. Three full-topology checks were skipped. Retain these limits in review. This replan requests no workflow dispatch.

#### F7 · Release Owner, QA and independent PR reviewer

Release Owner and QA, arrange a hosted independent PR code review of the exact pair above. The green push run has no associated PR review. Local checks and self-approval cannot fill that gap.

**Independent reviewer.** Compare the integrated diff with the [17.24 baseline](../../../review-oi-16-story-17-24.md), including 17.19–23 regressions and 17.26–31 corrections. Challenge each High finding with a negative control. Record the review URL, reviewer, date, both revisions, matching CI attempt, findings, resolutions and the owner and impact of each remaining risk. Resolve F25 and account for the owner returns before recommending handoff.

Keep the hold if provenance is missing or any blocker remains. Return failures to their owners. A replacement candidate needs fresh verification, hosted CI and independent review. Only after a favorable review and separate authorization may UX and QA start [17.33 native verification](story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md). Reserve F10, F26 native zoom and F29–F33 for Windows NVDA with Firefox at 100%, actual 400% and the 900 px cases. OI-16 stays open.

### 24 December 2026 replan

**Blocked.** Return the grid, command and Metadata checks to their existing owners in that order. Request the external evidence below in parallel. Repeat verification on the integrated corrections, then obtain independent review. **Do not start 17.33.**

[Development prompts](#ready-to-run-prompts) · [Verification](#4-repeat-verification-on-one-candidate) · [Owner evidence](#5-obtain-owner-evidence) · [Review gate](#independent-review-and-native-hold)

**HEAD at replan** — `9f1432abf50292ee2c3e56613ed719cd890d70c2`, Builds `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. This successor changed Tenants, McpCli, six source references, graph policy and the AppHost dependency test. The grid, command and browser test sources are unchanged. Reproduce the returned failures on the replacement before changing code. This replan repeated only the step 5 graph checks and tool audit on this HEAD. No matching hosted run was available at inspection.

The [December 24 recheck](story-review-the-integrated-accessibility-corrections-result.md#24-december-2026-recheck) covers source `8d1a488f873cd0eb2268380bca89a83b20c66afb` with the same Builds revision. Use the dated results for each case actually rerun. Keep the [original findings](../../../review-oi-16-story-17-32.md#finding-register), [delta findings](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register), prior plans and receipts as history. The December 20 checkboxes describe earlier candidates. The [blocked plan](story-review-the-integrated-accessibility-corrections-plan.md) owns board status. The recheck is supporting evidence.

- On `8d1a488f8`, preserve the 9,463/9,463 Release result, eight sets of reports, local Builds guard pass with one live skip, EventStore 7.5.1 catalog guard, navigation disposal fix and both clean npm audits. Each engine passed 14 focused checks. None covered the failing single-row probe or completed the full matrix.
- Preserve the 17.26 deadline fix. Framework and QA still owe confirmation that both queued callback orders at 17 and 120 seconds produce only AM-24 at expiry. Keep the separate native cancellation question open. The board still lists 17.26 in progress. Resolve its development handoff and 17.28 before 17.29, then check 17.30 navigation alongside the command work before 17.31. A built plan leaves returned findings open.

#### 1. Empty grid after reconciliation

**[17.28 · Framework and QA](story-announce-no-matches-and-hidden-details-after-filtering.md) · High, R3.** The disposable `EmptyFallbackAfterSingleLocalRowShowsCreationLink` probe failed on `47cacfda0` and `8d1a488f8`. AM-02 fired once but `single-result` remained, without a placeholder or action. Turn that probe into a regression alongside the passing empty-to-empty control. Start with one view and repeat with two views of the same query. The [empty-state contract](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) requires the rendered grid to agree with its announcement.

| Step | Required observation |
| --- | --- |
| Load 501 paged counters, reload one local `single-result` | One row, one accurate count, zero AM-02 writes before reconciliation. |
| Reconcile the same unfiltered query once with no rows and total zero | Both mounted views lose the stale row and old count. Show the empty placeholder in both views. The Create Counter link targets `/commands/Counter/CreateCounterCommand` when permitted and is absent on denial. One “No counters available.” (AM-02) for the shared result, no filtered AM-27 or spurious AM-03. |
| Repeat empty, then return a positive page | No duplicate AM-02. Both views show `remote-recovery` and the new count, with no stale action. In `EmptyFallbackPreservesLocalPlaceholderUntilRowsReturn` also assert one AM-02 **before** the scheduler runs and retain both later assertions. |

Keep 304 restoration, query identity, Reset/Clear focus, overlapping pages, caps, replacements, AM-22 hidden details and AM-27 no matches intact. Check pending A → B → A, a same-request refresh and malformed length separately (F34, F35, F37). Retain the scoped delayed-focus and provider proofs (F36, F39).

#### 2. In-flight command focus

**[17.29 · Framework and QA](story-verify-terminal-command-feedback-in-flight.md) · R5.** The [retained line reports](story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-evidence) show 39 in-flight failures (8 Chromium, 11 Firefox, 20 WebKit). Reproduce at 320×225 in both forced-colors modes. Record insertion of Start over around 5 s, each key and its completion, painted focus, terminal delivery around 8 s, removal, active element in that turn and next Tab. Establish whether all four reverse Tabs reached Note before removal. Compare low contention with the full run. Separate a product failure from an observation race. Load alone proves neither.

- Exercise Confirmed, IdempotentConfirmed, unmapped Rejected, NeedsReview and Warning on a submitted operation. Cover focused Start over, untouched submit, late return to submit and a deliberate move to Note. Recover to Batch Increment or preserve the newer focus. Reject BODY, stolen focus, clipped rings and measured focus contrast below 3:1.
- From submit, Tab reaches Hide for both confirmations, Edit and retry for rejection, or Inline + popover for the remaining outcomes. From Note it reaches Effective date. Retain Amount 2 and Note OI16. Require one eligible terminal write in the matching owner and whole-form histories through 3.1 s idle.
- Keep held rejection returning to View active command, fixed mounts, mapped dismissal and both Hide expiry paths as separate controls. None substitutes for unheld delivery.

#### 3. Metadata navigation and live help

**[17.31 · Framework and QA](story-verify-projection-recovery-and-diagnostic-help.md) · F45, R3/R4.** Both Chromium desktop media modes exhausted retries during focus or locator measurement at 60 s. Trace each render, remount, cell measurement and focus change. Traverse virtual rows 1 → 150 → 1 at 1280×900, plus two rows at 320×225, with forced colors off and on. Check the full target and ring clear of sticky headers on Right, Down, Up, Tab, Shift+Tab and Tab. Press Enter to open help. Check changing neighbor widths, row heights, forced remount and keyboard popup within existing limits. Retain Retry, settled AM-03, both polling profiles and the real 15 s fallback tick. QA must confirm live transport loss and recovery (F27) and label any simulated transitions separately.

**Documentation owner and QA · F25.** Both opt-in Firefox checks returned 404. The [source article](../../../../../docs/diagnostics/HFC1002.md) exists. Route [the public URL](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) through the owning publication process. Return deployment evidence and dated, unintercepted keyboard checks at both sizes showing the canonical final URL, HTTP 200, “Unsupported field type”, HFC1002 and “How To Fix” covering a supported projection property type and a custom renderer. Keep the intercepted popup as a separate navigation check.

#### 4. Repeat verification on one candidate

**QA and Framework · F26.** On `8d1a488f8` all three [full runs](story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-evidence) exited 137 at the local hour limit. The line reports below are diagnostic only. The earlier complete matrix on `47cacfda0` and raw state files cannot fill these gaps.

| Engine | First pass | Recovered | Failed | Skipped | Interrupted | Unrun | Retries |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Chromium | 486 | 12 | 10 | 1 | 2 | 345 | 37 |
| Firefox | 351 | 4 | 11 | 24 | 2 | 464 | 28 |
| WebKit | 354 | 6 | 20 | 25 | 1 | 450 | 47 |

1. Freeze full source and Builds SHAs after the fixes. Follow [reproduction](story-review-the-integrated-accessibility-corrections-result.md#reproduction) and the [browser commands](story-review-the-integrated-accessibility-corrections-result.md#browser-runs) with fresh run IDs, isolated outputs and one engine at a time locally. Keep two workers for the full suite, existing retries and the hosted 60-minute budget including setup. Preserve failures before another run. Diagnose every retry, including WebKit reopening with `counter` but stale Keyboard Shortcuts selected (17.27). Compare immediate input with focus-ready input against the completed search revision. Recheck vetoed navigation with 17.30 (F38).
2. Require complete, successful suites with every selected case accounted for (856 per engine on `8d1a488f8`), no interruptions or unrun cases and only explained existing skips. Report opt-in live/topology gaps explicitly. Reconcile recovered cases and retries separately. Require authoritative JSON, JUnit, HTML and final successful attempt attachments per engine. Repeat the helper, legacy Chromium, attempt, accessibility artifact and visual governance checks. Recover missing type, command focus, formatting and toolbar evidence. Chromium produced 287,640,871 bytes of results. Keep each output root within 50 MiB. Firefox and WebKit validation remains unverified.
3. Reconcile AE-01–09 in light and dark. Compare the candidate inventory with 116 states and 36 axe reports per engine on `47cacfda0`. Verify focus paint, contrast, keyboard order, spacing, reflow, reduced motion and forced colors. Distinguish WebKit media-only coverage. Remeasure the three density radios and breadcrumb under the 24 px rule. Require wcag22aa, no serious or critical violations and explicit disposition of unclassified results.
4. Repeat focused regressions, identifier checks, full Release default lane with eight TRX/Cobertura pairs and the clean committed-input Builds guard. Retain the local 300 s Debug AppHost timeout despite the separate successful direct build. Recheck it without changing limits. CLI, governance, telemetry and palette owners retain F47 until comparable concurrent evidence is reviewed.

#### 5. Obtain owner evidence

| Responsible owner | Required return before handoff |
| --- | --- |
| Dependency governance with Hexalith.CiCd · F13 | [GitHub main activity](https://github.com/Hexalith/Hexalith.FrontComposer/activity?ref=main) push `56469413056` at 2026-12-24 19:01 UTC confirms the actual base below. Resolve the rejected Platform transition under the previous policy. Supply the governed seal and separate documentation-only activation with that landed seal as immediate parent and actual push base, successful event replay and hosted evidence under the [activation procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal). The local comparison from `8e9d57b5d` passed, but its child changed a navigation test. This replan cannot activate a seal. |
| DocFX and Stryker maintainers, FrontComposer tool and [Stryker compatibility owners](../../../../../eng/stryker-compat/README.md) | [Build and tests](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51648885336/job/159649595095) failed after unit tests. The [audit record](story-review-the-integrated-accessibility-corrections-result.md#hosted-ci-on-the-integrated-commit) identifies YamlDotNet 18.1.0 in both DocFX 2.82.0 and dotnet-stryker 5.1.0. Obtain fixed payloads (18.1.2 or later for this advisory), qualify both tools and the Stryker base, then show clean compatibility tests, a passing unmodified audit and green hosted jobs. The examined 5.2.0 payload still failed. Project overrides cannot repair bundled tools. Recheck `python3 -m unittest -v tests.eng.test_stryker_compat` with the qualified base. |
| FrontComposer E2E dependency owner · F8 | Confirm the lock resolving cross-spawn 7.1.2 and zero findings from clean installs and audits in both browser workspaces on the final pair. Preserve Playwright 1.64.1. |

**Checks from the module root.** Validation passed 76 edges on each source. The following commands reproduce historical findings. Both comparisons exited 1 with `consumer source projection owner pin changed` for Platform. The first replays the recorded push. The second compares the new HEAD to its parent, pending confirmation of the actual push base. The unchanged tool audit on clean `9f1432abf` also exited 1 (two tools, 117 bundled dependencies, GHSA-r5w3-c3gf-w53h). Run each check independently. For a replacement, verify the approved activation separately, substitute the final candidate and its actual event base, and require successful validation, event comparison and audit.

```bash
candidate=9f1432abf50292ee2c3e56613ed719cd890d70c2
previous=8d1a488f873cd0eb2268380bca89a83b20c66afb
base=29480593ebb588f8df05c3a3b82dcf7bb99d8688
python3 eng/dependency_graph.py --root . validate --commit "$previous"
python3 eng/dependency_graph.py --root . diff --event push --event-base "$base" --candidate "$previous"
python3 eng/dependency_graph.py --root . validate --commit "$candidate"
python3 eng/dependency_graph.py --root . diff --event push --event-base "$previous" --candidate "$candidate"
python3 eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit
```

#### Independent review and native hold

**Release and QA · F7.** [Hosted attempt 1 on 8d1a488f8](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51648885336/attempts/1) failed. Browser regressions, the test-source router and Epic 9 live acceptance were skipped. No associated PR was found. Report pipeline defects with the failing job link to Hexalith.CiCd. Require successful applicable hosted jobs, run URL and attempt on the verified pair. After verification, an independent reviewer must compare the full change against the [17.24 baseline](../../../review-oi-16-story-17-24.md), cover 17.19–23 and 17.26–31, challenge each High with a negative control and record a hosted review URL, identity, date, both SHAs, findings, resolutions and residual owners with impact. Local review cannot grant handoff.

Keep **17.32 blocked** on any failure, missing proof or unresolved blocker. Return failures to their owners. Changed inputs require fresh verification and independent review. Only a separate authorized [17.33 native recheck](story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md) can then establish Windows NVDA with Firefox at 100% and actual 400%, plus 900 px cases. Reconcile AE-01–09 and AM-01–32, including cancellation, keyboard overlap, browse-mode focus and repeated context. Separate app writes, accessibility events, queued speech and human listening. OI-16 stays open for [17.25 Product decision](story-decide-oi-16-accessibility-acceptance.md). 17.16 final readiness and publication remain pending.

#### Ready-to-run prompts

> Historical prompts from December 24. Use the [December 26 handoffs](#26-december-2026-replan) for current work.

Use one prompt per fresh chat when its prerequisites are met. Each prompt refers to the December 24 replan above. Follow the [epic handoff rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes). Use `run-with-temp` for disposable copies, .NET 11, Node 24, clean installs and the recorded Test host setup. Use `DiffEngine_Disabled=true` for .NET tests. Run focused Playwright checks from `tests/e2e` with `--workers=1 --retries=0` for diagnosis. Keep these reports separate from the full runs. Record exact inputs, commands, results, skips, retries, evidence locations and digests. Preserve earlier records. Keep raw logs, traces and screenshots outside Git. Leave references, gitlinks, pins, dependency policy and CiCd-owned files to their owners. No audit suppression, extra retries, timeout increases, weakened assertions or skipped projects. Keep 17.32 blocked. No publication, acceptance or 17.33 start.

**Grid correction**

```text
$bmad-agent-dev Resume 17.28 only.
Read Story 17.32, December 24 replan step 1 and its recheck.
Preserve the existing plan and logs.
Reproduce the 501 → single-result → same-query zero defect before fixing it.
Add the failing variant and strengthen the passing control in GeneratedProjectionAnnouncementTests,
including pre-refresh timing, authorization, two mounts and positive recovery.
Trace RazorEmitter and ProjectionRoleBodyEmitter.
Correct the proven cause in owned source.
Run both methods, surrounding Shell and SourceTools regressions and identifier checks.
Run filter-announcements.spec.ts --workers=1 --retries=0 on all three engines.
Return before/after evidence and remaining risks.
Keep 17.32 blocked.
```

**Command correction**

```text
$bmad-agent-dev Resume 17.29 only after the 17.26 and 17.28 handoffs.
Read Story 17.32, December 24 replan step 2 and its recheck.
Run projection-command-announcements.spec.ts on Chromium, Firefox and WebKit with
--grep 'in-flight |confirmation expiry |fixed terminal mounts' --workers=1 --retries=0.
Instrument input completion, removal and focus paint without delaying the real terminal.
Demonstrate a failing control before changing product or observer.
Prove the five outcomes, late moves, values, next Tab and write histories.
Report unresolved timing separately.
Preserve the held and immediate paths.
Keep 17.32 blocked and native delivery unverified.
```

**Metadata correction**

```text
$bmad-agent-dev Address 17.31 F45 only after the 17.29 and 17.30 checks.
Read Story 17.32, December 24 replan step 3 and its recheck.
Start with desktop Chromium in both media modes.
Run responsive-accessibility.spec.ts --grep 'D2 Metadata' --workers=1 --retries=0 on each engine.
Isolate the failing keyboard or measurement step, demonstrate it before correction, and preserve
the original deadline, geometry, remount and popup assertions.
Recheck recovery and polling.
Record the failing URL for Documentation under F25.
Keep 17.32 blocked.
```

**Live help check after the documentation owner reports deployment**

```bash
FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0
```

**Integrated verification**

```text
$bmad-agent-dev Verification only for blocked Story 17.32.
Read its December 24 replan and receipt.
After corrections converge, identify one immutable source and Builds pair.
Follow steps 4 and 5 with the original gates.
Use the actual new push base and candidate for qualification.
Keep the historical graph replays separate.
Record each missing owner return or hosted job as open.
Preserve old evidence and report all failures, retries, skipped and unrun cases separately.
Collect the verified inputs for an independent reviewer only if the gates pass.
Do not repair dependencies, reseal, alter CI, self-approve, start 17.33 or grant acceptance.
```

### Earlier review notes

The December 24 recheck above updates the timer and Hide controls. Keep the original risks below for comparison.

High risk because a green automated run missed all three failures. Independently challenge one negative control per High and compare the candidate identities across every receipt.
- Check the 17.26 Q1 delayed timer regression with Framework before QA handoff. At expiry a queued degraded tick can still publish AM-17 immediately before AM-24.
- 17.29: Review the six native body landings when focused Hide this message expires, default NVDA browse-mode focus-ring loss, and keyboard overlap with speech. See the 17.29 plan and deferred work. Keep audible completion unverified for the fresh run.

## Code Review

### 2026-12-20

**Code review complete.** 0 decision-needed, 23 patch, 20 defer, 1 rejected.

**Hold 17.33.** [Hosted CI attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50636199348/attempts/1) failed on the pinned pair. Independent review by OpenAI Codex with four BMAD reviewers. See the [verification record](../../../review-oi-16-story-17-32.md) for the frozen revisions, negative controls, test results, audit and hosted CI. Product acceptance remains with Story 17.25. A checked deferral records routing only. An unresolved blocker still prevents handoff.

The requester selected the following five recommended defaults as Framework action items on 20 December 2026. All remain open.

- [ ] [Review][Patch] F2 · Conflicting offset totals (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1389,2778–2781] — Use one settled result for both the empty state and speech. Replay changing totals at nonzero offsets through the provider.
- [ ] [Review][Patch] F3 · Filtered exclusion inferred from cache (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:537–553] — Require proof that the filter excludes the expanded row. Test an evicted matching row before claiming it is hidden.
- [ ] [Review][Patch] F15 · Local expansion uses remote cache (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:539–541] — Resolve expansion from the same data displayed by the grid. Test a background fallback read over local rows.
- [ ] [Review][Patch] F18 · Fallback filter metadata (medium, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:863–878] — Carry the actual fallback request’s filter classification into its outcome. Test a restored search without a previous request.
- [ ] [Review][Patch] F20 · Deleted expanded row on Clear (medium, Framework 17.28) [src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcExpandedRowHiddenBanner.razor.cs:144–150] — When Clear disappears after row deletion, focus the missing-row heading. Check the ring and next Tab.

Remaining corrections and regression tests

- [ ] [Review][Patch] F1 · Silent remounted result (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1405,1432] — Use a shared, scoped transition identity and test remount after reset with a different filter.
- [ ] [Review][Patch] F4 · Capped total described as all (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:312–315] — Omit an exact total when capped and add a 10001-row control.
- [ ] [Review][Patch] F5 · Recovery crosses same-key grids (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:795–807,842–850] — Bind restoration to the initiating physical grid before dispatch, including Clear.
- [ ] [Review][Patch] F6 · Recovery takes a later focus (high, Framework 17.28) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:788–807] — Reject a late call if a different reset or banner has focus.
- [ ] [Review][Patch] F12 · Premature no-match publication (high, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1424–1435,2346] — Suppress no-match feedback through registration and pending or failed reads, then announce the settled success exactly once.
- [ ] [Review][Patch] F14 · Absent data called empty (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2777–2781] — Distinguish unknown data from a settled empty result in the rendering predicate.
- [ ] [Review][Patch] F16 · Override context inconsistent (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2816–2873] — Keep template and replacement lifecycle consistent with the items provided.
- [ ] [Review][Patch] F17 · Header count uses local seed (medium, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:2946–2949] — Display only authoritative counts and avoid competing labels.
- [ ] [Review][Patch] F19 · Reset supplied by specimen (medium, Framework and QA 17.28) [tests/e2e/specs/filter-announcements.spec.ts:48–70] — Require the generated provider to reload without the specimen subscriber. Verify returned row identity.
- [ ] [Review][Patch] F21 · Clear target unproven (medium, Framework and QA 17.28) [tests/e2e/specs/filter-announcements.spec.ts:126–145] — Assert the exact restored row and the expected following stop via real keyboard input.
- [ ] [Review][Patch] F22 · Pending and failed AM-27 unobserved (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedProjectionAnnouncementTests.cs:2412–2474] — Subscribe before filtering, assert no early speech and check one eligible write after a successful retry.
- [ ] [Review][Patch] F23 · Replacement contents untested (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:1385–1481] — Check full-view cards, detail and context on zero and reset with retained seed.
- [ ] [Review][Patch] F24 · Whitespace normalization untested (medium, Framework and QA 17.28) [tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/RoleSpecificProjections/RoleSpecificProjectionApprovalTests.cs:154–160] — Render a padded persisted status and replay its normalized form without another notice.
- [ ] [Review][Patch] F28 · Nested announcement missed (medium, QA 17.26) [tests/e2e/helpers/announcement-observers.ts:38–92] — Add an inserted nested-owner negative control that fails until the observer counts the inner alert.

- [ ] [Review][Patch] F40 · Drawer key can reach the dialog (medium, Framework and QA 17.30) [tests/e2e/specs/sidebar-responsive.spec.ts:424–445] — Wait for drawer readiness and exact tile focus. Record the incidental key and destination URL before checking heading and next Tab.
- [ ] [Review][Patch] F41 · Poll and recovery checks sample too late (medium, QA 17.31) [tests/e2e/specs/speech-transitions.spec.ts:238–261] — Timestamp poll, paint and removal at their sources. Assert duration and order against those events with early-tick and early-expiry controls. Keep the actual fallback tick.
- [ ] [Review][Patch] F42 · Palette pending-state assertion races the render (medium, Framework and QA 17.27) [tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:514] — Synchronize the test with the pending render before supplying results. Preserve the 249/250 ms boundary and assert the live write history.
- [ ] [Review][Patch] F43 · Reconnect test inherits the 30-second notice (high, Framework and QA 17.31) [tests/e2e/specs/speech-transitions.spec.ts:185–189,257–261] — Declare 3,000 ms on the dedicated host and assert the effective duration. Retain the 30,000 ms visual host and revalidate the complete browser lanes with unchanged evidence limits.
- [x] [Review][Defer] F7 · Candidate provenance (high, Release owner and QA) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-31.md:142,176] — deferred. The Actions API matches both SHAs on attempt 1 but the commit has no associated PR or hosted independent review URL. The native handoff lacks required provenance.
- [x] [Review][Defer] F8 · Dependency disposition (high, FrontComposer E2E dependency owner) [tests/e2e/package-lock.json:456] — deferred. The unchanged E2E development lock resolves cross-spawn 7.0.6. npm audit exits 1 with one critical package. No owner disposition is evidenced.
- [x] [Review][Defer] F9 · Delayed deadline warning (high, Framework 17.26) [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:625–647] — deferred. Holding both callbacks until expiry at 17 and 120 seconds produced AM-17 immediately before AM-24 in both warning-first cases. This can obscure the final instruction.
- [x] [Review][Defer] F10 · Speech cancellation (high, Framework and UX 17.26) [_bmad-output/initiative-frontcomposer/deferred-work.md:9746–9749] — deferred. Six prior cancellations within 124–174 ms of queueing coincide with Amount recovery. Hearing the entire outcome is unverified. Treat as open risk, not six proven inaudible instructions.
- [x] [Review][Defer] F11 · Confirmation expiry drops focus (high, Framework 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:1026–1034] — deferred. Chromium and Firefox lost focus on both confirmation types when Hide expired, four of four. All eight submit and move-away controls retained focus.
- [x] [Review][Defer] F13 · Builds qualification (medium, Dependency governance) [eng/dependency-graph-policy.json:3760] — deferred. Pinned graph validation returned “consumer projection root source selectors changed” at the first check. The next comparison would also encounter the stale Builds value. Dependency qualification needs its owner even if the CI guard succeeds.
- [x] [Review][Defer] F25 · Published help fails (medium, Documentation owner 17.31) [tests/e2e/specs/responsive-accessibility.spec.ts:1238–1248] — deferred. Both live Firefox activations and a direct GET returned HTTP 404. Operators have no published fix instructions.
- [x] [Review][Defer] F26 · Integrated accessibility matrix (medium, QA 17.32) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md:41] — deferred. The baseline measurements cannot transfer. This review remeasures the changed candidate, with native zoom and platform limits explicit.
- [x] [Review][Defer] F27 · Connection simulation (medium, QA 17.31) [samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor:245–267] — deferred. Direct state events prove the handlers and announcements. They leave live transport recovery unverified. Keep this explicit as a scope limit.
- [x] [Review][Defer] F29 · Browse-mode focus paint (medium, UX and QA 17.29) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-verify-terminal-command-feedback-in-flight-plan.md:99] — deferred. Earlier pass-through trials cannot settle focus paint in default NVDA browse mode. Missing ring can obscure the current control.
- [x] [Review][Defer] F30 · Keyboard overlap (medium, UX and QA 17.29) [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-verify-terminal-command-feedback-in-flight-plan.md:140] — deferred. Prior queue records overlapped keyboard speech. UX and QA need to separate overlap from loss or cancellation.
- [x] [Review][Defer] F31 · Repeated native context (medium, UX and QA 17.30) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-30.md:32] — deferred. Repeated platform context can slow navigation. The previous single app writes and returns do not establish duplicate app speech or current audibility.
- [x] [Review][Defer] F32 · Repeated stale context (medium, UX and QA 17.31) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-31.md:61] — deferred. Separate stale owners are expected but listening cost is unresolved. Keep manual refresh and off/on epochs distinct.
- [x] [Review][Defer] F33 · Fixed mounts and transition attribution (medium, QA 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:926–1034] — deferred. A mounted status and a write to an existing owner differ. The submitted cases exercise a new outcome, but silent fixed mounts and real-reader delivery require separate results.
- [x] [Review][Defer] F34 · A to pending B to A (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1383–1401] — deferred. A controlled switch through ReduceLoadPage returned two notices. The path that would silently reuse A still needs a discriminating provider-level trace, since changing a request removes retained results and can advance the session.
- [x] [Review][Defer] F35 · Pending same-request refresh (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1389–1424] — deferred. A same-request read retains the last page, but the normalized key and page group also deduplicate. A new component receiving that retained page mid-refresh would distinguish these cases.
- [x] [Review][Defer] F36 · Recovery stops before settlement (medium unverified, Framework 17.28) [src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcFilterResetButton.razor.cs:49–57] — deferred. A 300 ms limit exists, but grid fallback can survive a slow read. Prove a late focus loss with a delayed provider and a disappearing early target.
- [x] [Review][Defer] F37 · Malformed request length (medium unverified, Framework 17.28) [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:915–920] — deferred. The length addition is unchecked but normal request identities are emitted from actual string lengths. No malformed-identity producer was found. A standalone caller would have to provide one.
- [x] [Review][Defer] F38 · Vetoed navigation (medium unverified, Framework 17.30) [_bmad-output/initiative-frontcomposer/deferred-work.md:9777–9778] — deferred. The built-in guard focuses Stay. An adopter veto without focus handling still needs a controlled test before this can be called a product defect.
- [x] [Review][Defer] F39 · Virtualized provider missing (high unverified, Framework 17.28) [src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:577–584] — deferred. The empty-state return precedes provider registration. Establish whether the server-side seed can omit matching badges on a supported restored snapshot by tracing the initial request.

#### Rejected

- R47 · Overlapping palette import during disposal (false for the claimed sequence). Late imports are released at [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:414–418] and the caller checks disposal again before registering containment at lines 110–116. This does not resolve other potential import races.

### 2026-12-20 · Recheck after Builds v6.22.4 push

**Hold 17.33.** Companion recheck on candidate `355ebc88ee24190901f5caa564d031f258c1abda` with Builds `27a6f6b1123fdc961388b149a0145ffa406a9f97` (`v6.22.4`); [hosted CI #2046 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50647861249/attempts/1) failed all three browser jobs. See [the companion recheck record](../../../review-oi-16-story-17-32-recheck.md) and its [delta finding register](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register). All 23 prior patch items and 20 routed items remain open (with upgraded reproduction evidence for F2, F3, F15, F19 and F21), local `check.py` was not re-run on `v6.22.4`, and four newly surfaced follow-ups are added below:

- [ ] [Review][Patch] F44 · Blocked-rejection timing race (medium, Framework and QA 17.29) [tests/e2e/specs/projection-command-announcements.spec.ts:994] — Hold rejection until the pre-removal focus check completes, release it, and assert recovery to View active command.
- [ ] [Review][Patch] F45 · Desktop Chromium Metadata focus and popup timeout (medium, Framework and QA 17.31) [tests/e2e/specs/responsive-accessibility.spec.ts:1203,1240] — Verify Metadata cell focus across remount and keyboard activation opening the locally intercepted popup independently of F25.
- [ ] [Review][Patch] F46 · Co-mounted grid scroll-throttle race (medium, Framework and QA 17.31) [tests/e2e/specs/projection-command-announcements.spec.ts:462] — Control time around the 33 ms throttle at `fc-datagrid.js:40` to prove pending-call cancellation on disposal and isolation of the surviving grid.
- [ ] [Review][Patch] F47 · Parallel Release module-run failures (medium, CLI, governance, telemetry and palette owners) [default-final.log] — Retain the `--max-parallel-test-modules 2` failures (CLI abort 134 after 295/393 leaving 98 CLI tests unexecuted, migration/mutation failures, disabled correlation logging 5,024 vs 4,096 B, and F42) for owner triage and confirm concurrent stability.
