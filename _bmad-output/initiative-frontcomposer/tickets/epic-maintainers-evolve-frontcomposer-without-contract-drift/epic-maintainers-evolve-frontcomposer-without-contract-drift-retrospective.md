---
epic: 15
date: "2026-11-01"
criteria: "declared"
headless: false
---

# Epic 15 retrospective

## Epic summary

The user explicitly selected Epic 15, **Maintainers Evolve FrontComposer Without Contract Drift**. The script-backed check `sprint_status.py detect-epic --epic 15` found 7 story keys, all `done`, with `pending_stories: []`. By human decision, `epic-15` itself stays `in-progress` until this retrospective runs (`sprint-status.yaml:224–226`). Stories 15.6 and 15.7 are recorded as `done` because the 2026-10-23 evidence policy superseded them (`sprint-status.yaml:243–246`, `epics.md:4010,4034`). They were never implemented as written.

The working tree was clean on `main` at `31fb36c0`. The epic's last story commit is `bd189a4e`. This retrospective changed no source, story, approval record, baseline or submodule pointer. Scratch files live only in the session scratchpad.

### Evidence inventory and scope

| Evidence | Source and scope |
| --- | --- |
| Declared criteria | `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:3859–4053` (Stories 15.1–15.7 ACs); epic summary `epics.md:367–375`; constraints in `../../archive-v6/epic-15-context.md` |
| Story records | `spec-15-1`, `spec-15-2`, `spec-15-3`, `spec-15-4` (plus the `-2` oneshot), seven `spec-15-5-*` records, `../../../implementation-artifacts/spec-evidence-storage-simplification.md` (supersedes 15.6/15.7), `../../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md` |
| Diff range | `6a6f06fd..bd189a4e` (`76a166ae^` = `6a6f06fd`, Story 15.1's recorded baseline and the Epic 13 retro's range end) |
| Git evidence | `git_evidence.py --range 76a166ae^..bd189a4e --stories 15.1,…,15.7`: 209 commits, 25 merges, of which 18 were measured. Subject attribution: 15.1 = 3, 15.2 = 10, 15.3 = 7, 15.4 = 4, 15.5 = 22, plus `a2ed597b` ("fix: epic 15") and the three evidence-simplification commits (`83544c6b`, `c1803435`, `a1789f86`). The other 163 commits are interleaved Story 13.6, Story 16.1, dependency and submodule work. |
| Review diff | 46 deduplicated non-merge Epic 15 commits with `_bmad-output/` excluded: 16,649 lines. Evidence-simplification deletions are listed by path only. `c1803435` (≡ `83544c6b`) and `6811bfd6` (≡ `b2f9fa4b`) were removed as patch-identical duplicates. |
| Hosted CI | `gh run view` for the closing commits and HEAD (cited in the findings) |
| Prior retrospective | `../epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md` (Epic 14 has no retro: `epic-14-retrospective: optional`). Outstanding `action_items` are in `../../archive-v6/sprint-status.yaml`. |
| Session logs | 22 transcripts under `~/.claude/projects/-home-administrator-projects-hexalith-frontcomposer/` mention Epic 15 specs. Only human-typed messages were extracted (119 messages); the full transcripts were not read. |

**Scope of analysis.** Three `bmad-review` lenses (adversarial, edge-case-hunter, verification-gap) ran as independent subagents over the review diff, weighted toward cross-story files. Three read-only subagents reconciled each story's spec against its ACs and HEAD. Every finding routed below was rechecked against the primary source by the parent. Findings that did not hold up are listed as dropped. The team discussion was not requested and did not run. The architecture delta compares `ProjectReference` edges across all non-submodule `.csproj` files at both range ends; it does not cover namespace-level edges.

## Findings

Each finding has two dispositions: one for the instance (fix now, defer, or accept) and one for prevention. "Verified" means the parent reopened the primary source or reproduced the behavior. Overlap between lenses is noted, because independent agreement raises confidence.

### Aggregate views

**AG-1: Main was red at epic close, and Story 15.5's closing test changes never ran on hosted CI.** Verified. *Instance:* fix now through the existing high deferral. *Prevention:* treat gitlink moves as seal transitions, and isolate the catalog step.

- **Red at close.** At `bd189a4e`, CI 41316126833 fails `dependency-governance`. Quality 41316126396 fails `build-and-test` at "Prepare exact governance catalog objects" with `github.com/hexalith/hexalith.platform@55592ec3…: consumer source projection owner pin changed`. CI 41325767416 at HEAD fails the same way.
- **Reproduced locally.** `dependency_graph.py validate` exits 1 at HEAD and `bd189a4e`, and exits 0 at `6811bfd6`, the last main commit with green CI and Quality (41229072774 / 41229072509).
- **Cause, outside Epic 15.** `e442544c` (`fix: submodules`, 2026-10-31, no story ID) moved six root gitlinks without renewing the consumer source projection. `1e1f3fde` (a `/pushall` sync) later moved Platform from `03a099bb` to `55592ec3`. Both are tracked at `deferred-work.md:11105–11106` (high) and `:11119–11121`.
- **Effect.** Quality has skipped Gates 2b–4a ever since. The Gate 4 override-guard rows added by `c46c1fb5`, `589d63aa` and `bd189a4e` have never executed hosted. This retro ran them locally: 10 passed.
- **Amplifier.** Story 15.5's `b7bd8ea6` placed network catalog acquisition and owner-pin validation inside the sequential `build-and-test` job ahead of Gate 2b (`quality.yml:134–159`). A governance refusal therefore masks every later gate. This was raised independently by the adversarial lens (#19) and the edge-case lens: a force-push makes `github.event.before` unreachable (`quality.yml:146–147`).
- **Prevention.** Run `dependency_graph.py validate` (or reseal) before any `/pushall` or `fix: submodules` gitlink move. Move catalog acquisition into its own job so the offline gates still report. Relates to E12R-AI-1, which asked for the same gate independence for Gate 4a.

**AG-2: Story 15.5 grew into dependency-governance transition work that Epic 17 owns.** Verified from the 15.5 records. *Instance:* accept the delivered work. *Prevention:* size stories that touch sealed configuration as separate, explicitly owned transitions.

- **The AC work was small.** The baseline moved 4.7.0 → 4.7.1 (`0b469e03`) → 4.7.2 (`decbb195`).
- **What added the rest.** The volume came from AD-12a consumer-configuration seals, adopted 2026-10-28 through a Story 13.6 amendment (`ARCHITECTURE-SPINE.md:432–436`). Editing `Directory.Build.targets` and `Contracts.UI.csproj` changed the sealed projection, so each baseline bump became a governed policy transition. That produced:
  - 7 specs and about 17 review rounds;
  - 11 status transitions on the 15-5 row: 4 deliberate reopens, plus 1 corruption by `3a0803da` (`fix: platform`) that `0873b5fd` restored;
  - about 75 of the roughly 106 deferral entries filed under Epic 15 headings (`deferred-work.md:10792–11129`).
- **Ownership.** `epics.md:397` assigns dependency governance to Epic 17. The event-base-policy constraint at `epic-15-context.md:35` was added by 15.5's own delivery commit, `a2ed597b` ("fix: epic 15").
- **Closure.** The story closed by human decision, "option 2" (`spec-15-5-qualify-the-governance-transition.md:519`; `sprint-status.yaml:240–242`). Precursor owner acceptance was left in a flat deferral that says it "has no tracker" (`deferred-work.md:11095–11096`).

**AG-3: The published-baseline version is hand-maintained in 14 places.** Verified. *Instance:* defer. *Prevention:* keep one source of truth.

- `git grep -F 4.7.2` across workflow, targets, Python, project and test files returns 14 hits. Examples:
  - `quality.yml:94,411,425`
  - `Directory.Build.targets:5`
  - `eng/release_compatibility.py:17`
  - `Contracts.UI.csproj:8`
  - `PackageBoundaryTests.cs:67`
  - `McpRuntimePackageBoundaryTests.cs:16–20`
  - `CiGovernanceTests.cs:1932`
  - `DiagnosticRegistryTests.cs:963`
- Only the Python packer tests derive the value from `PUBLISHED_BASELINE_VERSION`.
- 15.5 review caught a site that lagged (`test_pack_release_packages.py:299`). The 4.7.2 change landed twice, as two different patches (`decbb195`, `eb1f0f71`).
- HFC2122 still says `removedIn: "4.7.0"` (`diagnostic-registry.json:2512`) although the member ships in the 4.7.2 baseline. This is deferred (primary 15.5 spec:545).
- Raised by the adversarial lens (#17) and the 15.5 reconciliation.

**AG-4: Docs validation accreted in one script, and one contract is implemented twice.** Verified. *Instance:* defer. *Prevention:* split by concern behind the same gate, and give the CLI tests a scoped entry point.

- **Growth over the range:**

  | File | Lines at range start → end |
  | --- | --- |
  | `eng/validate-docs.ps1` | 759 → 1,328 |
  | `DocsSiteValidationTests.cs` | 204 → 785 |
  | `FcDocComponentDocumentationContractTests.cs` | 294 → 697 |
  | `MigrationCommandTests.cs` | 1,051 → 1,978 |

- **Four stories extended `validate-docs.ps1`:**
  - 15.2: `dfa06286`, `f8ae3b58`, `8b8bcdb3`
  - 15.3: `51a9bd04`, `05dec310`, `110bc0ef`, `386ec94f`
  - 15.4: `ca11e95a`, `3fd62e49`, `0f40ab06`
  - 15.5: `62e3664c`
- **What one script now holds:** component-inventory parity, a hand-written C# tokenizer for `MigrationCatalog.cs` (`:184–345`), Git-object parsing of the Fluent catalog (`:369–452`), and a DocFX glob matcher loaded by reflection.
- **Duplicate implementation.** The component-documentation contract exists both in PowerShell (`:582–737`) and in C# (`FcDocComponentDocumentationContractTests.cs:441–610`). The pair predates the epic, but every 15.2 review fix had to land twice, and the two already differ on `bin`/`obj` exclusion (adversarial #5).
- **Planning files as live registries.** The published docs gate reads two planning files: `validate-docs.ps1` → `_bmad-output/project-docs/component-inventory.md` and `_bmad-output/contracts/fc-doc-component-documentation-2026-06-03.md` (adversarial #6). It aborts with a raw error if either moves (edge-case lens).
- **Cross-story coupling.** The CLI tests run the whole docs script against a hand-maintained copy list that already differs from the docs tests' list: it lacks `.config/dotnet-tools.json` (`MigrationCommandTests.cs:1712–1724` vs `DocsSiteValidationTests.cs:506–512`; adversarial #8, edge-case lens).
- **Incident.** 15.4's DocFX matcher broke hosted Gate 2b on 2026-10-25 (`13-6-accessibility-result.md:365`). It was repaired under the mislabelled `62e3664c`.
- This keeps the letter of the epic's "no parallel scanners" rule.

**AG-5: Integration practice produced unreviewed content and unreliable attribution.** Verified. *Instance:* fix the published duplication now (A5); the rest is a process lesson.

- **Commits whose subject does not match their content:**
  - `31988721` ("fix: story 15.3") carries 13 Epic 13 / 13.6 paths, including `FcRouteFocus.razor.cs`, `quality.yml` and the replay tooling.
  - `02af2219` ("fix: story 15.3") adds the Epic 13 follow-through spec.
  - `73768df6` ("fix: story 15.4") carries Story 13.6 work.
  - `62e3664c` ("fix: story 15.5") contains only Story 13.6 paths: the bearer helper and the DocFX repair.
  - `0b7c85f1` ("fix: story 13.6") edits a 15.5 spec.
- **Story records contradicted by those commits.** The 15.3 spec says `31988721` "touches no Story 15.3 code or docs path" (spec:107). Its Documented Unrelated Changes says the story did not create the retro spec, which `02af2219` did.
- **Duplicate patches on main.** `83544c6b` ≡ `c1803435`, and `b2f9fa4b` ≡ `6811bfd6` (the second arrived through `44453a45`, a merge of a pre-rebase backup branch). The evidence branch was merged three times in two minutes (`8a593c48`, `351c95bb`, `a1c82fa2`).
- **Parallel branches for one story.** Story 15.3 ran on two branches: `05dec310` on main and `110bc0ef` on `fix/platform-pinned-110bc0ef`. Each had its own "R2" review with clashing finding IDs.
  - Merges `335a3ce1` and `224fb53a` resolved the same parents differently, and `8c61143e` then joined them.
  - The merges introduced `MigrationAllowsProjectWhoseDirectoryIsALink` (`MigrationCommandTests.cs:1589`).
  - They left duplicated sentences in the published CLI reference (`docs/reference/cli.md:56–57,72–74,91`).
  - They probably left a dead "prefer non-linked" selector in `ProjectDocumentLoader.cs:41–42`: the grouping key became the lexical full path, so every group member has the same linked status. This was flagged by the adversarial and edge-case lenses but not reproduced.
  - No recorded review range covers `110bc0ef` or the merge resolutions.
- **Consequence.** Story 15.1's strict mode fails for every Epic 15 primary spec at its closing commit (see Behavior verification), so it cannot serve as closure evidence under this workflow. The same was recorded for 15.5 (`../../deferred-work.md` ≈ 11098).
- **Prevention.** Auto-commits must not cross story scope, one branch per story, and merge resolutions get reviewed.

**AG-6: The epic's own proof rule was not met in practice.** Verified. *Instance:* accept, with this record. *Prevention:* closure records the last green hosted run, or an explicit "unavailable" line.

- **The rule.** `epic-15-context.md:26` and PRD §7 (`prd.md:577`) require each story to record exact commands, pass/fail counts, the commit SHA and a CI link.
- **Delivery commits.** No primary spec records a passing hosted run for its delivery commit:
  - 15.1: no CI link; the rule entered the context on 2026-10-26, after the story finished.
  - 15.2: Quality 39761896795 at `9b8cbf28` failed Gate 2c, and the spec has no link.
  - 15.3: no link, and nothing was verified after the merges.
  - 15.4: no link, and the delivery SHAs are not recorded.
  - Evidence simplification: the link still reads "pending push".
  - 15.5: most specs have no delivery link; the last executed hosted Gate 4 is Quality 41229072509 at `6811bfd6`.
- **Why.** Main's hosted lanes were red for unrelated reasons through most of the epic: first the Gate 2c EventStore successor, then the Platform owner pins. Local logs live in `/tmp` and in session scratch only.

**AG-7: Review effort was heavy and syntax-shaped, and one guard still misses the outcome.** Verified. *Instance:* defer the guard gap (A4). *Prevention:* guard outcomes, and probe semantic premises.

- **Volume.**
  - Review passes per story: 15.2 had 8 (4 in-build, 4 post-commit; reopened by `683da5ff`), 15.3 about 5, 15.4 had 3, and 15.5 about 17.
  - The session extract shows `/bmad-code-review` invoked 7 times for 15.5 and 4 times for 15.2.
  - Human input was almost entirely menu choices: "yes", "1"/"2"/"3", "apply recommended", and a templated "Go deeper on each proposed solution…".
- **The Gate 4 guard.**
  - The override collector was widened over four consecutive rounds, one argument spelling at a time (`188d8b73`, `c46c1fb5`, `589d63aa`, `bd189a4e`).
  - The guard still compares only `EnablePackageValidation` and `PackageValidationBaselineVersion` (`CiGovernanceTests.cs:2131–2138,2149–2166`).
  - The SDK skips the baseline when `DisablePackageBaselineValidation=true` (`~/.dotnet/sdk/10.0.403/Sdks/Microsoft.NET.Sdk/targets/Microsoft.NET.ApiCompat.ValidatePackage.targets:30`), and `PackageValidationBaselinePath` or `PackageValidationBaselineName` can redirect it. None of these is checked or pinned in the repository.
  - Found independently by the verification-gap and edge-case lenses. The edge-case lens adds two more bypasses: shell variable expansion and trailing comments on the pack line.
- **A false premise.** 15.4 round 3 made attribute matching case-insensitive because "MSBuild attribute names are case-insensitive" (`validate-docs.ps1:433`). That premise is false: MSBuild rejects lowercase item attributes with MSB4066 or MSB4232 (Behavior verification). The extra branches are unreachable and fail closed. *Accepted as harmless.* It is recorded so that nobody extends the rule.

### Story-level and diff-scope findings

**R-1: `migrate --apply` rewrites files under a project-root `Generated/` directory, but refuses `src/generated/`.** Verified end to end. *Instance:* fix now (A3), small. *Prevention:* match path segments, not substrings.

- `PathUtilities.cs:22–23` matches `"/generated/"` only with a leading slash, so a first-segment `generated/` directory is never refused.
- That contradicts `MigrationPlanner.cs:63` and `docs/reference/cli.md:91`.
- Impact is bounded: FrontComposer's canonical generated output is under `obj/` (`generated-output.md:19`), which is refused.
- Found by the edge-case lens and the 15.3 reconciliation, then reproduced by the scratch probe.

**R-2: Contract diagnostics publish a provider report even after the redaction scan rejects it.** Verified as structure. *Instance:* fix now (A3). *Prevention:* make the privacy gate block publication, not just mark the run red.

- In `quality.yml:284–292`, "Upload contract diagnostics" runs with `if: always()` and uploads `artifacts/contracts/**`, including `provider-verification.json`. That happens even when "Gate 2c: Validate contract artifacts" (`-RequireProviderVerification`, `eng/validate-contract-artifacts.ps1:167–195`) has failed on a leak.
- The repository is **public**, so any signed-in GitHub user can download the artifact for 14 days.
- Introduced by `83544c6b`. Edge-case lens.
- Not checked: whether the provider run can contain non-synthetic credentials.

**R-3: Faults in the generated fallback are silent and mis-worded.** Verified in code. *Instance:* defer. *Prevention:* fallback paths need the same telemetry as primary paths.

- `FcCustomizationFallbackBoundary.cs:20–21` (`OnErrorAsync` returns `Task.CompletedTask`) means a fault inside the generated fallback is never logged.
- `:33–38` renders an assertive `role="alert"` bar with `Am30QueryFailed` ("Data could not be loaded") for what is a render fault.
- The outer host still logs the original customization fault.
- A per-cell repetition through `FcFieldSlotHost` is plausible but was not exercised.
- Found by the adversarial (#1, #2) and edge-case lenses.

**R-4: The customization diagnostics panel and its Retry exist only in DEBUG + Development builds.** Verified. *Instance:* accept as declared design. *Prevention:* none.

- Before 15.2, the panel with Retry rendered on any fault, in any build (`6a6f06fd:…/FcProjectionViewOverrideHost.cs` ≈ 158–162). Now `CustomizationDiagnosticPublisher.cs:13–20` gates it on `#if DEBUG` inside the Shell library.
- In NuGet-consumed (Release) builds, adopters therefore get fallback rendering with no Retry, until the component remounts.
- This matches `epic-15-context.md:41` and AC 15.2 #4. It is recorded so later reviews stop re-flagging it (adversarial #3; edge-case lens rated it a medium-confidence deletion).

**R-5: A validator registration fix is also a startup break, shipped as a patch.** Verified. *Instance:* accept, under the recorded decision. *Prevention:* breaking-startup changes need a release note.

- `7f36c5e3` switched to `TryAddEnumerable` (`ServiceCollectionExtensions.cs:262`). That activates the cross-property `FcShellOptions` rules under `ValidateOnStart`, so hosts with previously accepted values can fail at startup.
- Human decision R6-B7 in `spec-15-2` published the startup rules with no migration guide. No manual-only migration classification exists for it.
- The commit body claims 12 rules; the validator implements 11 (`FcShellOptionsThresholdValidator.cs:27–86`; edge-case lens).

**R-6: Published Fluent contingency docs carry point-in-time status that is now stale.** Verified. *Instance:* fix now (A5, together with A6). *Prevention:* publish durable decisions, not live CI status.

- `docs/fluent-ui-v5-contingency.md:38` says no identity has green evidence and cites red run 39554582583.
- Quality 41229072509 at `6811bfd6` is green on every job. Its Builds `bb1b71eb` selects Components and Icons 5.0.1.
- The dated decision citation at `:36` is correct and is what the AC requires.
- `Contracts.UI.csproj:9–10` still suppresses NU5104 with the comment "pinned Fluent UI v5 RC" (adversarial #16).

**R-7: Evidence simplification removed a machine-checked status that was not evidence.** Verified. *Instance:* defer.

- `83544c6b` deleted `evidenceRevalidationStatus: revalidation-pending` from `docs/ide-parity-matrix.json` along with its contract assertion.
- "Not revalidated on SDK 10.0.403" now exists only as prose (adversarial #15).

**R-8: Tracking state lags delivery.** Verified. *Instance:* fix now (A5), as a reconciliation. *Prevention:* close aliases and deferrals in the story's own closure commit.

- **Aliases.** PLAN-INT-2, DOC-A, DOC-B and DOC-C still read `status: "proposed"` (`sprint-status.yaml:1058,1081–1083`) although Stories 15.1–15.4 are done. REL-BASE-1 was closed (`:1105`). Story 15.1's validator, whose AC3 covers residual-alias state, passes anyway.
- **Superseded stories.** 15.6 and 15.7 are `done` although superseded. The sprint vocabulary has no `superseded` state, and 15.1's epic-lifecycle rule requires every child of a done epic to be done (`validate-story-artifacts.py:566–600`; adversarial #12).
- **Stale AC text.** 15.5's AC still says "advance from 4.4.0 … currently expected to be v4.5.0" (`epics.md:3990`; `prd.md:731`). The baseline was already 4.7.0 before the story started (`ee9762e6`, 2026-10-19).
- **Deferral ledger.**
  - About 106 entries sit under Epic 15 headings (`deferred-work.md:10626–11129`).
  - Of the 112 top-level bullets after the 15.1 heading, only 13 carry a status line, and only one has a DW ID (DW-1988). The rest cannot be addressed by DW ID.
  - At least one looks satisfied but was never closed: 15.2 R4-B9, now covered by `migration-guides.md:46–53`.

**R-9: Pre-existing defects were documented rather than fixed.** Verified. *Instance:* defer to the Shell and localization backlog.

- `FcDestructiveConfirmationDialog.razor:50` falls back to a hard-coded English `"Confirm"`.
- `FcModuleLandingPage.Tab` and `FcExpandInRowDetail.ViewKey` are documented as unused public parameters (`docs/reference/components/command-lifecycle.md:86` and siblings; adversarial #14).
- 15.2 documented this behavior; it did not introduce it.

**Swept-in Epic 13 code.** The edge-case lens reports that `FcRouteFocus.razor.cs:57–67` can overwrite a pending module import if a second `OnAfterRenderAsync` call starts before the first import resolves, which would leak an `IJSObjectReference`. This code arrived in `31988721` (Epic 13 follow-through work under a 15.3 label). It was not reproduced. It is routed to the existing Shell owner as plausible, not as an Epic 15 defect.

### Confirmed wins

- **Evidence storage simplification landed cleanly.**
  - Tracked files went from 30,955 to 6,357; tracked `evidence/` paths from 24,632 to 0.
  - Ignore rules are at `.gitignore:452–457`. The guard runs in the `.husky` hooks and in the `committed-files` job (`quality.yml:997–1011`), and `eng/check-committed-files.sh` passes.
  - Source-owned baselines are unchanged: 6 Pact, 45 Verify, 24 snapshot.
  - Residual: a committed manifest with per-file SHA-256 values, `home-card-native-name-verification-2026-10-31.json` (`8836d8ef`, not an Epic 15 commit), falls in PRD §7's banned "manifest" category (`prd.md:577`), but the path-based guard cannot see it.
- **15.4's identity is exact.** `docs/fluent-ui-v5-contingency.md:20–23` names 5.0.1 / 5.0.1, which matches the gitlink-selected Builds `d3fb9d3d` (`Props/Directory.Packages.props:268–269`). The drift check reads the gitlink object, not the checkout (`validate-docs.ps1:369–452`).
- **15.5's baseline is backed by packages, not tags.** Evidence: immutable release 429411190, Release run 41111778787, the independent Release Evidence run 41115667970, and eight NuGet flat-container reads (`rel-ai-1-release-evidence-ledger.md:1086–1126`). Gate 4 ApiCompat at 4.7.2 executed green in Quality 41229072509.
- **15.2's diagnostics fail closed and are redacted.** Null, Production and Staging environments and payload/tenant/user sentinels are all tested (`FcProjectionViewOverrideHostTests.cs:210–307`). The Debug lane exists and runs (`quality.yml:942–990`; 113/113 here).
- **15.3's write safety holds for the cases it claims.** Dry-run is the default, symlinks and nested `generated/` directories are refused, out-of-root targets are untouched, and `frontcomposer.cli.migrate.v1` / `frontcomposer.cli.inspect.v1` are unchanged since the baseline (`MigrationJson.cs:12`, `InspectJson.cs:6`).
- **No new `ProjectReference` edge came from Epic 15 commits.** The two new AppHost edges (Builds.Tooling, Tenants.Api) arrived in `29f865e9` ("fix: story 13.6") and `28d2c7f4` ("fix: submodules").

### Dropped or not routed

- **Verification-gap lens: lowercase `Include`/`Update` evades the Fluent catalog check.** Dropped. MSBuild rejects those attributes (MSB4232), so such a catalog cannot evaluate at all, and there is no silent divergence.
- **Plausible, not verified, not routed:**
  - `validate-docs.ps1:372,384` compares a physical path with a logical one, case-sensitively (adversarial #7, edge-case lens).
  - DEBUG-gate discovery misses `#elif DEBUG` and `#if (DEBUG)` (`CiGovernanceTests.cs:517`; both lenses).
  - The empty-File-List diagnostic no longer lists paths (adversarial #20).
  - Duplicate epic keys differing only by case or leading zeros (edge-case lens).
  - A baseline version with a prerelease suffix breaks `test_pack_release_packages.py:46` (edge-case lens).
- **Adversarial #9–#11** (MigrationCatalog tokenizer, root-level how-to special cases, BMAD internals in published docs) are folded into AG-4 and R-6 rather than routed separately.

## Behavior verification

Checks ran on 2026-11-01 against source at HEAD `31fb36c0`, which is `bd189a4e` plus one EventStore gitlink and spec commit. Test assemblies were the prebuilt ones in the shared tree; each was built after the last change to the code it exercises. To avoid colliding with other sessions, nothing was rebuilt.

| Check | Exact command or scope | Observed result |
| --- | --- | --- |
| Story-artifact validator (15.1), default mode | `python3 eng/validate-story-artifacts.py` | Exit 0, "Story artifact validation passed" in 0.26 s. On a clean tree this checks repository-wide rules only. |
| Story-artifact validator (15.1), strict mode on Epic 15's own records | `python3 eng/validate-story-artifacts.py --story <primary spec> --candidate <closing sha> --skip-sentinel --unrelated <this retro> --reason …` for 15.1@`8d964189`, 15.2@`9b8cbf28`, 15.3@`386ec94f`, 15.4@`0f40ab06`, 15.5@`bd189a4e` | **Exit 1 for all five**: `unmapped story delivery commit` (other stories' commits touching shared ledgers) and `interleaved story commit` (for example `31988721`, `73768df6`, `62e3664c`). See AG-5. |
| Migration CLI tests (15.3) | `tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Cli.Tests -class '*MigrationCommandTests'` (built 10-31 15:56; last Cli source change 10-23) | **127 passed**, 0 failed or skipped |
| Docs parity tests (15.2/15.3/15.4) | `…SourceTools.Tests/bin/Release/net10.0/Hexalith.FrontComposer.SourceTools.Tests -class '*DocsSiteValidationTests' -class '*FcDocComponentDocumentationContractTests'` | **155 passed**, 0 failed or skipped |
| Customization hosts and options (15.2), DEBUG lane classes | `…Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests` with the five `debug-gated-tests` classes from `quality.yml:969–973` plus `*FcShellOptionsValidationTests` | **113 passed**, 0 failed or skipped |
| Gate 4 override guard (15.5) | `…Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests -method '*QualityWorkflow_Gate4ValidatesEveryPackableLibrary*'` | **10 passed**. This is the only execution found: hosted Quality has skipped it since `e442544c` (AG-1). |
| Dependency governance | `python3 eng/dependency_graph.py --root . validate --commit <sha>` | Exit 1 at HEAD and `bd189a4e` (`hexalith.platform@55592ec3…: consumer source projection owner pin changed`); exit 0 at `6811bfd6` (8 selectors validated). Reproduces the hosted failure. |
| `frontcomposer migrate` end to end (15.3) | Prebuilt Release CLI against a scratch project: ordinary file, `src/generated/`, project-root `Generated/`, an in-project file symlink, and a symlink to an out-of-root file | Dry run (the default) changed no bytes (hash compare). `--apply` exit 0, `schemaVersion: frontcomposer.cli.migrate.v1`, `applied: true`. It rewrote the ordinary file, the real target and **project-root `Generated/RootGen.cs`** (R-1). It skipped the symlink and `src/generated/` with HFCM0000 and left the out-of-root target unchanged. Unsupported edge `--from 9.0.0` exits 2. |
| MSBuild attribute semantics (15.4 premise) | `dotnet msbuild -getItem:PackageVersion` on scratch projects using lowercase `update`, `condition` and `exclude` | MSB4232 (lowercase `update`) and MSB4066 (`"condition" … is unrecognized`). MSBuild item attribute names are case-sensitive (AG-7). |
| Hosted CI at epic end and HEAD | `gh run view` / job logs for runs 41316126833, 41316126396, 41325767416 and 41229072509 | `bd189a4e`: CI fails `dependency-governance`; Quality fails `build-and-test` at "Prepare exact governance catalog objects" (same owner-pin error) and `epic9-live-acceptance` ("all advertised endpoints were unreachable"). HEAD CI fails the same way; HEAD Quality was still running. Last fully green main is `6811bfd6` (CI 41229072774, Quality 41229072509). |

Not exercised: the full Aspire topology, a live EventStore backend, the Counter host in a browser with an injected customization fault, manual assistive technology, Windows or macOS path semantics for the CLI, and an actual ApiCompat pack against 4.7.2. That last one ran on hosted CI at `6811bfd6`, not here.

## Previous-retro follow-through

The previous retrospective is Epic 13's (`../epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md`); Epic 14 has none. Every `action_items` entry that is not `done` was checked within this run's scope. Proposed transitions are proposals only. Statuses change only when the user confirms them in Phase 5.

| Exact selector | Follow-through evidence | Proposed transition |
| --- | --- | --- |
| `E13R-AI-2` | Partly landed, through a human waiver. On 2026-10-27, Owner Jérôme Piquot reported all seven MAN-136 records as Pass and waived the supporting details (`13-6-accessibility-result.md:181`). The eighteen itemized observation boxes stay unchecked, and Story 13.6 stays `in-progress` (`sprint-status.yaml:210`). The action asked for candidate-bound observations, which the waiver did not supply. | Proposed `in-progress` or `done`. **User decision 2026-11-01: leave `open`**, so no transition was written. |
| `E13R-AI-5` | No recorded revalidation trigger and no zero-skip live run. The follow-through spec records that the live test skipped and that the full topology was blocked (`spec-epic-13-retrospective-follow-through.md:74`). | None |
| `FLUENT-APP-1` | **New evidence.** Quality 41229072509 at `6811bfd6` (main, 2026-10-31) passed every job: Chromium, Firefox, WebKit, accessibility-visual, and Gate 3a bUnit. Its Builds gitlink `bb1b71eb` pins Components and Icons 5.0.1. That meets `evidence_required[0]`. Per `closure_rule`, only a dated Product Owner + Architect decision closes the item, and none exists. | None (decision-gated; see Open questions) |
| `E11R-AI-1` | Owned by Epic 16 (Story 16.1 is `in-progress`). No closure evidence in range. | None |
| `E12R-AI-1` | Not landed. "Gate 2b: Adopter proof runner tests" (`quality.yml:198`) and Gate 4a (`:418`) still sit in the sequential job behind the governance and Gate 2b steps, and today's Quality 41316126396 skipped both (AG-1). | None |
| `E12R-AI-2` | Not landed. Quality is red at HEAD, now on the Platform owner pin (AG-1). | None |
| `E12R-AI-3` | Not landed. Only `samples/AdopterProofKit/v1` exists. | None |
| `E12R-AI-4` | Not landed. Story 15.2 edited `docs/reference/components/front-composer-shell.md` five times (`dfa06286` … `9b8cbf28`), yet the Quickstart (`:51`) still names no required tenant/user source. 15.2 was the natural place to close this. | None |
| `E12R-AI-5` | No addendum found. `../../legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md` is unchanged in range. | None |
| `E12R-AI-6` | Not landed. `eng/adopter_proof.py` still has no `zlib.error` or `EOFError` handling and is unchanged in range. | None |
| `epic: governance`, action starting `GOV-1: Replace historical SHA compatibility assertions…` | Epic 17 scope. Not audited. This is a legacy entry with a non-integer epic, so the script cannot select it. | None |
| `epic: release`, action starting `REL-AI-1: Own the FR24 exact-artifact gate…` | Epic 17 scope. Not audited. Same legacy-selector limitation. | None |

Two items are already `done` but worth noting:

- **`E13R-AI-1` holds.** `FcRouteFocus.razor.cs:22,53,60,171` guards on `_disposed`, and `ImportCompletedAfterDisposalReleasesModuleWithoutFocus` covers it.
- **`E13R-AI-4` is `done`, but its delivered replay tool no longer exists.** `eng/replay_story_13_6.py`, its tests and the historical-runtime JSON (added in `31988721`) were deleted the next day by `83544c6b`. The obligation was superseded by the 2026-10-23 evidence policy (`prd.md:577`). The status needs no change, only a dated "superseded" note in place of the deleted evidence (A6).

## Action items

These are proposed for their owners and the normal development flow. The retrospective applies none of them. Already-owned follow-ups are referenced rather than duplicated: FLUENT-APP-1, DW-1985/1986/1988, the 15.5 precursor owner-acceptance deferral (`deferred-work.md:11095`), and E12R-AI-1.

| ID | Owner | Proposed work and completion evidence | Kind |
| --- | --- | --- | --- |
| **E15R-AI-1** | Release Owner + CI maintainer | Close `deferred-work.md:11105` (high) with a separately authorized Platform owner-pin seal transition. Then record a Quality run on a later non-seal commit in which Gates 2b–4a execute green, including the `c46c1fb5`/`589d63aa`/`bd189a4e` Gate 4 theory rows; that closes `:11119–11121`. Cite the run in `../../archive-v6/build-records/spec-15-5-qualify-the-governance-transition.md`. (AG-1) | Remediation |
| **E15R-AI-2** | CI maintainer | Keep the offline gates reporting when governance refuses: move catalog acquisition (`quality.yml:134–159`) into its own job, handle an unreachable `github.event.before`, and make the `/pushall` gitlink-move path run `dependency_graph.py validate` before pushing. Coordinate with E12R-AI-1. (AG-1) | Remediation |
| **E15R-AI-3** | CLI maintainer + CI maintainer | Two hardening fixes. (a) `PathUtilities.HasExcludedSegment` refuses a `generated` segment at any position, with a test for a project-root `Generated/` (R-1). (b) "Upload contract diagnostics" stops publishing `provider-verification.json` unless the redaction scan passed (R-2). | Remediation |
| **E15R-AI-4** | CI / governance maintainer | Make the Gate 4 guard outcome-based. Reject `DisablePackageBaselineValidation`, `PackageValidationBaselinePath`/`Name` and suppression-file generation, and refuse shell expansion or comments on the pack line, or else assert that ApiCompat compared against the expected baseline package. Collapse the 14 hand-written `4.7.2` sites onto one source of truth read by the tests and the workflow. (AG-3, AG-7) | Remediation |
| **E15R-AI-5** | Technical writer + Shell maintainer | Fallback telemetry and wording (R-3); a release note for the startup-validation change (R-5); and restore a machine-checked IDE-parity revalidation status that is not evidence (R-7). | Remediation |
| **E15R-AI-6** | Sprint tracking owner + Product Manager | One reconciliation pass, with evidence attached and applied by humans:<br>• Set PLAN-INT-2 and DOC-A/B/C to done, citing their closing commits.<br>• Reconcile `epics.md:3990` and `prd.md:731` to the baseline's actual history (4.7.0 → 4.7.1 → 4.7.2).<br>• Remove the stale run status at `docs/fluent-ui-v5-contingency.md:38` and keep the dated decision citation.<br>• De-duplicate `docs/reference/cli.md:56–57,72–74,91`.<br>• Correct the NU5104 comment in `Contracts.UI.csproj`.<br>• Add a dated "superseded by the evidence policy" note to E13R-AI-4.<br>• Close satisfied deferrals, such as 15.2 R4-B9.<br>• Give Epic 15's legacy deferrals DW IDs. (R-6, R-8, AG-5) | Spec reconciliation |
| **E15R-AI-7** | Scrum Master / process owner | Process changes, each recorded in repository guidance:<br>(a) Auto-commit and `/pushall` subjects match their content and never cross story scope.<br>(b) One branch per story, and merge resolutions are reviewed.<br>(c) Story closure records the last green hosted run on the delivery commit or a descendant, or says "hosted proof unavailable: \<run\>, \<reason\>".<br>(d) Add a terminal `superseded` sprint status that the epic-lifecycle validator accepts.<br>(e) Plan sealed-configuration edits as their own governed transition stories (AG-2, AG-5, AG-6, R-8). | Process |

## Acceptance verdict

**Verdict: accepted-with-open-items. Criteria: declared (`epics.md:3863–4053`). Human decision, 2026-11-01: Administrator accepted the machine verdict in this retrospective session ("Accept machine verdict"). The seven action items are tracked as open.**

`pending_stories` is empty, so unfinished stories do not force this verdict.

| Story | Assessment against declared ACs |
| --- | --- |
| 15.1 PLAN-INT-2 | AC1 met (Story 11.32 scope reconciles; history unchanged). AC2 met for epic/child lifecycle and missing or empty File Lists. Two gaps are deferred: stale queue rows outside Epic 11, and File Lists on done dispatch specs (`deferred-work.md:10638`, ≈ 10690). AC3: closed history is intact. The four aliases have since drifted to stale (R-8), a later tracking failure rather than one present at closure. AC4 met. |
| 15.2 DOC-A | AC1–AC5 met with evidence. The Development-only panel, Level 4 → 2 → default resolution, redaction and the Debug lane are verified (113/113). Residuals: R-3, R-5 and R-9, plus 8 deferrals. |
| 15.3 DOC-B | AC1–AC3 met. Parity fails on unclassified or falsely executable edges, and the write-safety claims hold end to end. The exception is R-1, an edge outside the canonical generated location. AC4 partial: scope grew under the recorded R4-E1 decision. The merge-introduced duplicate text is R-6/A6. |
| 15.4 DOC-C | AC1–AC3 met: exact identity, actual decision state, and a drift check reading the gitlink object. AC4 not applicable. The cited CI status has since gone stale (R-6). |
| 15.5 REL-BASE-1 | AC1 met: the baseline is 4.7.2, backed by packages; the AC text itself is stale (R-8). AC2 partial (HFC2122 `removedIn`, AG-3). AC3 not applicable. AC4 met: existing lanes reused, and Gate 4 executed green on hosted CI at `6811bfd6`. The closing guard changes have not yet executed on hosted CI (AG-1). |
| 15.6 / 15.7 | Superseded by the 2026-10-23 owner policy. The replacement work is verified: zero tracked evidence, the guard is wired in, and source baselines are kept. |

**Why not "accepted":** main is red at close (AG-1), so the epic's own rule, "proof is tests plus CI", is not satisfied for the final state. The cause is an out-of-epic gitlink move, already tracked as high. The local reruns of every affected Epic 15 suite pass (Behavior verification).

**Why not "rejected":** every declared AC is met, partially met under a recorded human decision, or not applicable. No finding invalidates a delivered criterion. R-1 and R-2 are real but bounded hardening gaps outside the AC wording. A human decision may override this verdict either way. None is inferred from invoking the retrospective.

## Open questions

- **Resolved 2026-11-01, verdict.** Administrator accepted the machine verdict, accepted-with-open-items.
- **Resolved 2026-11-01, E13R-AI-2.** Administrator chose to leave it `open`. The waiver is recorded here only, and no status was changed.
- **FLUENT-APP-1.** Is Quality 41229072509 (`6811bfd6`, Fluent 5.0.1) the exact-identity evidence the Product Owner + Architect re-decision needs? OI-16 also requires the human AT evidence to name the same identity.
- **Precursor owner acceptance.** Should 15.5's precursor owner acceptance get a tracked owner and closing condition? Today it is an untracked flat deferral (`deferred-work.md:11095–11096`).
- **R-2 exposure.** Can provider verification ever capture non-synthetic credentials? That decides whether R-2 is hygiene or an incident.
- **Not settled here.** Analyses were bounded to the deduplicated Epic 15 diff, the story records and focused reruns. They do not settle every deferral in the ledger, and they do not claim an exhaustive security or clone analysis.
- **Follow-up for the tracking owner.** `epic-15` itself is still `in-progress`. The 2026-11-01 comment holds it there "until epic-15-retrospective runs" (`sprint-status.yaml:224–226`). The retrospective script does not change epic rows, and this run did not hand-edit them.

## Finalization

The retrospective document is complete. Its machine-readable verdict is `accepted-with-open-items`, and Administrator accepted it.

`sprint_status.py update --epic 15 --set-retro-done --add-action … --ref … --verdict accepted-with-open-items` returned `ok: true`:

- `epic-15-retrospective` moved from `optional` to `done`.
- `action_items_added: 7` (E15R-AI-1 to E15R-AI-7, all `open`).
- `action_items_updated: 0`, and `last_updated` is `11-01-2026 17:52`.
- No `--set-action-status` was passed.

`done` means this retrospective ran, not that the epic passed.

A semantic before/after YAML comparison confirmed that only the retro key, the seven new items and `last_updated` changed; all 54 earlier items are identical. The script rewrapped seven long flow-mapping lines without changing their values. It also wrote LF line endings, so the working copy was restored to CRLF to match `.gitattributes` (`eol=crlf`).

Final checks passed: `python3 eng/validate-story-artifacts.py` (excluding only this document and the sprint update, both declared) and `git diff --check`.

This run did not stage, commit, push, branch, edit source or change any dependency. Scratch probes live only in the session scratchpad.
