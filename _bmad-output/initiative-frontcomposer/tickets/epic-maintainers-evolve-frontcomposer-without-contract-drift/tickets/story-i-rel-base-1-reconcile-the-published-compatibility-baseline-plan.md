---
title: "Story 15.5: Advance the Published Baseline to 4.7.2"
type: "chore"
created: "2026-10-31"
status: "done"
route: "dispatch"
story_id: "15.5"
story_key: "15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline"
baseline_commit: "7e25d2b52a0becf265b7904cc157b42c7bff5b1d"
review_loop_iteration: 0
context: ["{project-root}/_bmad-output/initiative-frontcomposer/archive-v6/epic-15-context.md"]
ticket: 5
v6_source: "_bmad-output/implementation-artifacts/spec-15-5-advance-the-published-baseline-to-4-7-2.md"
baseline_revision: "7e25d2b52a0becf265b7904cc157b42c7bff5b1d"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Advance existing compatibility baseline sites and focused assertions from 4.7.1 to exactly 4.7.2. Immutable v4.7.2 publishes eight packages from 085026328a6ae6f9818b9529e7b79db374e1f055; Release 41111778787 and independent Release Evidence 41115667970 succeeded at attempt 1. Preserve the completed 4.7.1 spec and frozen amendment.

## Boundaries & Constraints

Reuse existing policy, inventories, package-boundary tests and ApiCompat. Only the consumer configuration seal may change with the two baseline XML inputs. Preserve selections, other seals, guards, contracts, the empty suppression ledger and history. No dependency update, new scanner, evidence bundle, publication, push, merge or approval.

Candidate validation cannot authorize its prior-policy event. Retain actual-base failures, including the Platform refusal. The merged precursor remains unreviewed; owner, publication, Fluent, Product and EventStore approvals remain separate. Keep Story 15.5 open while required transition gates remain unresolved.

</frozen-after-approval>

## Code Map

- `eng/release-package-inventory.json` defines eight packages and seven library ApiCompat targets; `.github/workflows/quality.yml` supplies the existing Gate 4 commands.
- `eng/dependency_graph.py` supplies `consumer_configuration`, `canonical_digest`, committed validation and event-base diff; reuse these without changing admission behavior.

## Tasks & Acceptance

**Execution:**

- [x] `eng/release_compatibility.py`, `Directory.Build.targets`, `src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj` — advance active baseline sites to 4.7.2; preserve unrelated historical/synthetic literals.
- [x] `.github/workflows/quality.yml` — align consumer/pack coordinates to 4.7.2 without changing blocking gates.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs`, `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`, `tests/Hexalith.FrontComposer.Contracts.UI.Tests/PackageBoundaryTests.cs`, `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/McpRuntimePackageBoundaryTests.cs` — align active baseline, candidate and binary expectations; retain missing-baseline failures.
- [x] `eng/dependency-graph-policy.json` — derive only the configuration seal from exact committed candidate inputs; compare every other policy value and root selector with the preserved baseline.
- [x] `docs/diagnostics/README.md` — explain the current 4.7.2 technical baseline and link its new ledger observation.
- [x] `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`, `_bmad-output/initiative-frontcomposer/archive-v6/build-records/spec-15-5-reconcile-the-activation-handoff.md` — append dated source, package and attempt-specific results; distinguish local/hosted proof and approvals.
- [x] `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md` — record verification, revisions, review disposition and actual changed File List.

Update `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` only when actual evidence supports a workflow transition.

**Acceptance Criteria:**

- Given the immutable release and eight NuGet packages, when the baseline is selected, then all active sites agree on 4.7.2 and retain the published source/run identities.
- Given unchanged contracts and suppression policy, when existing compatibility and package-boundary checks run, then seven library packs and focused assertions pass without a new exception or skipped baseline.
- Given prior-policy drift, when an actual-base transition is checked, then refusal remains a failure; candidate diagnostics and later evidence cannot relabel it or approve the unreviewed precursor.

## Implementation Notes

- User approved and continued on 2026-10-31; the frozen block is unchanged. The preserved starting HEAD remains 7e25d2b52a0becf265b7904cc157b42c7bff5b1d. Sprint and Epic 15 were already in-progress, so synchronization made no change.
- Before implementation, `aspire start --isolated --non-interactive --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj` exited 0 after 82.4 seconds. `aspire describe --apphost /home/administrator/projects/hexalith/frontcomposer/src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --format Json --non-interactive` exited 0 and captured 32 resources during startup: security was Unhealthy and dependent services were Waiting; this is not full runtime acceptance. `aspire stop --apphost /home/administrator/projects/hexalith/frontcomposer/src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive` exited 0 before test builds. Other running AppHosts were preserved. Exact command results and logs are local at `/tmp/fc-15-5-472-baseline-cpku162k/`.

## Verification

Run `python3 -m unittest tests.eng.test_pack_release_packages tests.eng.test_release_prepublish tests.eng.test_dependency_graph` and the existing DiagnosticRegistryTests, InfrastructureGovernanceTests, CiGovernanceTests, Contracts.UI/Testing PackageBoundaryTests and McpRuntimePackageBoundaryTests in their individual projects. Use Debug for local checks; use the existing Release Gate 4 pack lane for package-only compatibility. Run documentation and global/focused story-artifact validators plus `git diff --check`. Record exact commands/results and use the repository fallback ladder for blocked builds.

Run ordinary dependency validation and the actual event-base diff with full canonical commit IDs. Keep historical/current refusals distinct from candidate validation. Bind hosted observations to exact source/attempt.

## File List

- `eng/release_compatibility.py`
- `Directory.Build.targets`
- `src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj`
- `.github/workflows/quality.yml`
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs`
- `tests/eng/test_pack_release_packages.py`
- `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`
- `tests/Hexalith.FrontComposer.Contracts.UI.Tests/PackageBoundaryTests.cs`
- `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/McpRuntimePackageBoundaryTests.cs`
- `eng/dependency-graph-policy.json`
- `docs/diagnostics/README.md`
- `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/build-records/spec-15-5-reconcile-the-activation-handoff.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`


## Implementation Verification — 2026-10-31

The preserved root baseline is `7e25d2b52a0becf265b7904cc157b42c7bff5b1d`.
SDK 10.0.403 and runtime 10.0.14 were used. The active policy constant, two XML
baseline sites, Quality pack/consumer coordinates and four focused assertion
files now agree on 4.7.2. MCP candidate/binary identities are
`4.7.2-review.compat` / `4.7.2.0`; its missing-baseline negative assertion is
unchanged. Historical and synthetic 4.7.1 literals elsewhere are preserved.

Read-only API and inventory-derived NuGet observations establish immutable
release `429411190` / v4.7.2, published `2026-10-30T19:28:01Z`, source
`085026328a6ae6f9818b9529e7b79db374e1f055`, eight latest-stable 4.7.2 packages
with HTTP 200 and that exact nuspec repository commit, successful
[Release 41111778787 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41111778787/attempts/1)
and successful independent
[Release Evidence 41115667970 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41115667970/attempts/1).
The ledger records the exact API/flat-container input patterns and package rows.
This is fresh metadata/nuspec proof, not a repeated signature/member audit.

### Committed configuration and admission checks

`consumer_configuration(root, commit, policy)` and `canonical_digest` from the
unchanged existing graph engine enumerate 39 exact committed configuration
blobs. A temporary unreferenced XML-input object
`7355c600cbef4e7893f52d9562ce91e261b8f478` contains precisely the two baseline XML
changes. Its derived seal is
`c05817271c10b796ad652a868ca59a5bf076f36584acfb2190a821f24070a9be`, replacing
`576787166037b08cb25c3c21ae06c1135d7573ba8a47520c4b06208349841484`.
A deep JSON comparison against baseline policy proves this is its only changed
value. All nine root gitlinks, root-selector digest
`33d945a7f93d45f238dd749d0412c9823b85e6bae4d0266b8151fdf5a6f180bf`, Platform
owner/inventory/source seals, catalog selections, trust/expectations and guards
are unchanged. The empty suppression ledger, contracts, completed 4.7.1 spec
and frozen amendment are preserved.

A second unreferenced technical candidate
`67b483831d2104203379c19ae1f1559c4064e2ae` contains all nine code/policy paths
and those unchanged baseline gitlinks. It deliberately excludes documentation
and concurrent worktree changes; its configuration seal matches the final XML
bytes. Git objects live only in scratch `objects/` with read-only alternates for
the root and nine root-declared submodule object stores. The real index, branch,
HEAD and repository history are untouched. The diagnostic object's full message
was accepted by `node_modules/.bin/commitlint --edit <scratch>/candidate-message.txt --verbose`
(exit 0; successful output retained in `candidate-message-commitlint.log`).
No commit or proposed commit message is presented as delivery.

- `python3 eng/dependency_graph.py --root . validate --commit 7e25d2b52a0becf265b7904cc157b42c7bff5b1d`
  — exit 0, eight selectors validated under its own committed policy.
- With `GIT_OBJECT_DIRECTORY=<scratch>/objects` and
  `GIT_ALTERNATE_OBJECT_DIRECTORIES` containing the absolute root plus nine
  root-declared submodule object directories,
  `python3 eng/dependency_graph.py --root . validate --commit 67b483831d2104203379c19ae1f1559c4064e2ae`
  — exit 0, eight selectors. This is candidate diagnostics only.
- With the same read-only object lookup environment,
  `python3 eng/dependency_graph.py --root . diff --event push --event-base 7e25d2b52a0becf265b7904cc157b42c7bff5b1d --candidate 67b483831d2104203379c19ae1f1559c4064e2ae`
  — exit 1, `consumer Compile/ProjectReference configuration changed from its sealed source projection`.
  No candidate object is used as an event base.
- `python3 eng/dependency_graph.py --root . diff --event push --event-base 085026328a6ae6f9818b9529e7b79db374e1f055 --candidate 7e25d2b52a0becf265b7904cc157b42c7bff5b1d`
  — exit 1, `github.com/hexalith/hexalith.platform@097d663f79f409f723fc1d2bd0609d46be4a417a: consumer source projection owner pin changed`.
  This is the real previous parent event; its failure and the precursor's absent
  owner review are not repaired by ordinary candidate validation.

Initial scratch candidate invocations omitted submodule object stores from the
Git alternate environment and failed before semantic validation with `fatal: not a tree object`.
Correcting that local lookup setup produced the results above without fetching,
changing selectors, checking out dependencies or altering policy admission.
Exact environment paths remain in `configuration-seal.json` under scratch.

### Local tests and package compatibility

- `python3 -m unittest tests.eng.test_pack_release_packages tests.eng.test_release_prepublish tests.eng.test_dependency_graph`
  — exit 0, 202 tests passed in 21.454s; no skips.
- Each of the following projects was built individually with
  `dotnet build tests/<project>/<project>.csproj --configuration Debug --nologo -m:1 -p:NuGetAudit=false`:
  `Hexalith.FrontComposer.SourceTools.Tests`, `Hexalith.FrontComposer.Shell.Tests`,
  `Hexalith.FrontComposer.Contracts.UI.Tests`, `Hexalith.FrontComposer.Testing.Tests`
  and `Hexalith.FrontComposer.Mcp.Tests`. All exit 0 with zero warnings/errors.
  These are local Debug project-reference builds; no blocked build/fallback is
  relabeled as passing.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests`
  — exit 0, 98 passed, zero failures/skips.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`
  — exit 0, 107 passed, zero failures/skips.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests.dll -class Hexalith.FrontComposer.Contracts.UI.Tests.PackageBoundaryTests`
  — exit 0, four passed, including the clean package consumer build/run.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Testing.Tests.dll -class Hexalith.FrontComposer.Testing.Tests.PackageBoundaryTests`
  — exit 0, five passed, including the clean package-only consumer compilation.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Mcp.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Mcp.Tests.dll -class Hexalith.FrontComposer.Mcp.Tests.Skills.McpRuntimePackageBoundaryTests`
  — exit 0, two passed; cold/warm 4.7.2 baseline packs and the required missing
  baseline refusal ran. Candidate package and assembly expectations are checked.
- The exact existing `.github/workflows/quality.yml` Gate 4 `run` block was
  extracted unchanged to `<scratch>/gate4.sh` and run with
  `GITHUB_WORKSPACE=/home/administrator/projects/hexalith/frontcomposer bash <scratch>/gate4.sh`.
  It exits 0 and produces exactly seven `4.7.2-ci` library nupkgs and their
  symbols under the existing inventory-driven lane, with
  `EnableFrontComposerPackageValidation=true`, baseline `4.7.2` and
  `FrontComposerPackageValidationSkipBaseline=false`. Each pack has its own
  existing `BaseOutputPath`; the CLI's documented SDK tool exception is unchanged.
  Release pack validation is package-reference based and remains local evidence.

The concurrent source checkout observations below limit attribution of Debug
project-reference runs: they are local worktree evidence, not a claim that a
clean checkout of the technical candidate was built. They do not affect the
committed-object seal/root-selector comparison or authorize different selections.

### Hosted source-specific posture and open gates

At `2026-10-31T06:47:22Z`, starting source
`7e25d2b52a0becf265b7904cc157b42c7bff5b1d` has
[CI 41176684664 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41176684664/attempts/1)
completed/failure. Build/test job `124465587169` passed; dependency-governance
job `124466918079` failed the exact Platform owner-pin refusal. Hosted
[Quality 41176684504 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41176684504/attempts/1)
is still in_progress overall with no conclusion. Build job `124465587020` is
completed/failure: catalog preparation failed the same owner pin and skipped
infrastructure and ApiCompat Gate 4. The successful publication/verifier runs
belong to 085026 source; local passing packs are not hosted candidate CI proof.

The merged precursor remains unreviewed. Actual transition gates remain failed;
owner, publication, Fluent, Product and EventStore approvals stay separate.
Story 15.5 and Epic 15 were already in-progress and remain so; REL-BASE-1's
separate review action is preserved. No sprint-status edit is justified or made.
No dependency update, evidence bundle, publication, push, merge, activation or
approval was performed.

### Documentation, artifacts and review disposition

`pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`
exits 0. Full documentation, final global/focused story-artifact validation and
hygiene results are recorded after final execution below. Independent review is
pending the calling build workflow; this implementation record grants no owner
review or approval and leaves status in-progress.

Raw output, read-only API responses, downloaded package scratch and exact Git
object/environment receipts remain at
`/tmp/fc-15-5-472-implementation-9c0s47dg/`; no evidence files are committed.

## Documented Unrelated Changes

Concurrent external checkout movement was observed and preserved. During initial
Debug verification, root worktree gitlinks temporarily differed as follows:

| Path | Preserved baseline selection | Observed external worktree selection |
| --- | --- | --- |
| references/Hexalith.Builds | 849b0be6849f14c097ab05ff9bafbc115bdabe7e | ff1c2952fa6aec113975bbe78b4d2487d6ec0b3d |
| references/Hexalith.EventStore | e014af6c3f1c67732485f24012cdbe528a12b0f6 | 211fe67676a89c969eb8821798b52c7be124dc6b |
| references/Hexalith.Memories | 71a721a87ebbb34c557c08517b5c39884a7417da | 2537cad34e173d61d6bffad9e5c20cbe47cdd9d2 |
| references/Hexalith.Parties | 6b8f0f8637c9a3bc7596794e2f819e5015e40e8e | a8b2549cfacc43d75373a6e16ad372de525ab309 |
| references/Hexalith.Tenants | e45ed9d87de7800ebb02b1cedc9c64b720763e9e | 28cc8f159a8109de519abe0b2fc2ee4d5a6c7979 |

A subsequent read-only snapshot found all nine worktree coordinates equal to the
baseline tuple, with no checkout/update by this task. Later Platform independently
moved again and had staged changes; these belong to the external workspace work:

- `references/Hexalith.Platform` — Concurrent external checkout and staged changes are outside this task and preserved.
  The initial observed checkout was `eb6e478cd8969c22619499e89b726d147d71a3a4` with staged `README.md`,
  `eng/timesheets-deployment/README.md` and `global.json` changes. Preserved without
  staging, restoration or edits; excluded from the technical candidate and owned
  File List. Its baseline selection remains
  `097d663f79f409f723fc1d2bd0609d46be4a417a`.

A still-later read-only snapshot observed Platform worktree
`a8922b46ae272ef317d6b867f4fae68ec268b9d9` with independently staged changes.
That evolving external checkout is preserved and remains unrelated; its full
status and all nine root dependency coordinates are retained locally in
`final-worktree-dependency-coordinates.json`. No result above selects that
worktree revision as the committed candidate or changes its sealed gitlink.


These externally committed paths are preserved and are not owned by this story:

- `package.json` — External 4dfc5390 npm/tooling update; preserved.
- `package-lock.json` — External 4dfc5390 lock update; preserved.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcThemeToggle.razor` — External 4dfc5390 accessibility fix; preserved.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcThemeToggleTests.cs` — External 4dfc5390 accessibility tests; preserved.
- `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package.json` — External 4dfc5390 tooling update; preserved.
- `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json` — External 4dfc5390 tooling update; preserved.
- `tests/e2e/package.json` — External 4dfc5390 tooling update; preserved.
- `tests/e2e/package-lock.json` — External 4dfc5390 tooling update; preserved.


## Final Verification and Implementation Handoff

- Initial `pwsh -NoProfile -File eng/validate-docs.ps1` exited 1 at
  `dotnet docfx metadata docs/docfx.json`: `Run "dotnet tool restore" to make the "docfx" command available.`
  This was a local tool-registration prerequisite, not a documentation pass.
- `dotnet tool restore` exited 0 and restored exactly the existing manifest's
  DocFX 2.81.0 and dotnet-stryker 5.0.0. No manifest/version/dependency change.
- Repeating `pwsh -NoProfile -File eng/validate-docs.ps1` exited 0. Its manifest
  records DocFX 2.81.0, all eight compile snippets passed and no blocking failures;
  full solution build, API metadata generation and DocFX site generation ran.
- `python3 eng/validate-story-artifacts.py` — exit 0.
- `python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md`
  — exit 0; external Platform worktree changes are explicitly unrelated.
- `git diff --check` — exit 0. Exact historical-prefix SHA-256 comparisons prove
  both append-only documents preserve their original bytes. Approved frozen
  block SHA-256 remains
  `10d786d8fbc7afb90346ebb54c3fdc99ea3594409332fa0f37cf8d27855d15a4`.
  The old completed 4.7.1 spec, suppression ledger and sprint-status file have
  no diff; policy comparison still changes only the configuration seal.

The focused artifact check initially rejected the checked record task because
its same line also named the optional unchanged sprint-status file. The record
task and conditional sprint instruction were separated outside the frozen block;
no fictitious sprint modification or File List entry was added. Final artifact
checks use the actual 13-path owned File List. Independent implementation review
remains for the calling workflow; no protected owner review is claimed.

Implementation is handed back with all requested local technical checks passing.
The actual-base configuration and historical Platform refusals remain exit 1,
current-source hosted gates remain as dated above, and Story 15.5 stays open.


## Review Triage Log

### Independent implementation review — 2026-10-31

Three context-free reviewers ran at the parent model capability: Blind Hunter,
Edge Case Hunter and Verification Gap. No layer was skipped. The complete review
diff was 51,228 bytes; Blind Hunter's finding floor was eight. Every finding was
classified individually before grouping. Edge Case Hunter returned no findings.
This implementation spec is now in-review; the encompassing Story 15.5 stays
in-progress, and its unresolved transitions/independent decisions remain open.

- BH-1 — medium / patch: the real-tree production-plan case still supplies 4.7.1 at `tests/eng/test_pack_release_packages.py:115`. Its intent is a packable current production candidate, unlike the surrounding synthetic fixtures; align only this input with the active baseline and retain synthetic history.
- BH-2 — medium / patch: Quality Gate 4a's package coordinate changed, but only the seven preceding library packs were executed. Run the existing adopter smoke block against those 4.7.2-ci packages and record its result or exact blocker; no substitute fixture or new lane.
- BH-3 — medium / patch: Quality Gate 2a's baseline argument changed and the CLI is deliberately outside the seven-library lane. Execute the existing CLI packaging/local-tool smoke with CI shell failure semantics and record its result or exact blocker.
- BH-4 — false / reject: the finding would require clean-candidate Debug attribution which the record expressly disclaims. The approved verification requires local Debug checks plus separate committed-object validation; both ran, and every changed production input is covered by package-only Release packs. Moving external worktrees were preserved and their attribution limit remains explicit; no claim that they prove a clean candidate is made.
- BH-5 — low / reject: this requests a construction recipe inside this build's spec, so the workflow rejects that fix. The scratch identities are explicitly diagnostic, their exact parent and changed paths are recorded, the existing collector/digest implementation remains checked in, and no durable evidence packet is claimed. A real committed delivery, if reached, must receive its own actual-SHA validation rather than inherit scratch acceptance.
- BH-6 — medium / patch: the release ledger gives endpoint patterns rather than a directly runnable package-version/nuspec check and exact observation time. Append a bounded reproduction command with a timestamp, preserving its existing historical prefix and the distinction between availability/source checks and signature verification.
- BH-7 — low / reject: the requested change edits this build's spec. The implementation-phase in-progress observation is retained as history; this dated review entry records the later in-review state, independently of the still-open encompassing story.
- BH-8 — false / reject: these are exact recorded invocations from the actual checkout, including an exact-target Aspire start/stop amid other running AppHosts. They are not advertised as location-independent shell instructions; replacing their historical paths would reduce execution fidelity. The new ledger reproduction may use the current repository root without rewriting these receipts.
- VG-1 — medium / patch: pre-verified broken-verification gap. `QualityWorkflow_Gate4ValidatesEveryPackableLibrary` asserts YAML substrings but calls `EvaluatePackageValidation` with defaults, so a later duplicate override can select 4.7.1 without failing those assertions. Evaluate the real Gate 4 property arguments and assert the policy baseline, including a regression for the demonstrated later-override case. Reuse the existing governance test and MSBuild probe; no production API or alternate validator.

The five patch entries have distinct outcomes and remain separate. No intent
change, loopback, approval inference or deferred-work entry is required. The
implementation agent is re-engaged for the smallest corrections; final checks
follow after it returns.


### Review correction handoff and concurrent root advance — 2026-10-31

The implementation agent corrected BH-1 and VG-1 in the two existing test files.
The real-tree Python plan uses 4.7.2; the existing Gate 4 check evaluates ordered
actual Release properties and rejects the demonstrated later 4.7.1 override.
One focused Python case, three affected .NET cases and the Shell Debug build pass.
The existing Gate 2a block passes with CI bash failure semantics, including local
tool installation, help, inspect and both migration modes against its temporary
fixture. The ledger now retains exact smoke commands, timestamps and a runnable
eight-package observation. No production behavior or workflow guard was changed.

During that check, an external commit advanced root main from the preserved
baseline to `4dfc5390e117b601b88254304985f60d74981acd`. It changes eight unrelated
accessibility/npm paths; our staged files were preserved. The baseline frontmatter
is not rebased. Gate 4a correctly exited 1 with `package-candidate-mismatch`:
the seven earlier packages identify 7e25d2b5, while its command read the new HEAD.
That failed first smoke remains evidence. Final verification will use an isolated
local checkout with pinned root dependencies and newly source-aligned packages,
without weakening identity checks or moving the shared dependency worktrees.

The external lock now pins commitlint 21.2.4; the existing root installation is
21.2.2. New diagnostic/delivery messages must be validated with the new pinned
CLI in isolation, using the byte-identical tracked commitlint configuration.
The earlier 21.2.2 validation remains attributed to its then-effective baseline.


### Isolated verification prerequisites — 2026-10-31

A detached local clone froze external source 4dfc5390 and all nine approved root
dependencies, with no nested submodule initialization. Its 14 owned paths were
overlaid and committed only inside the disposable clone after pinned commitlint
21.2.4 validation. Initial diagnostic candidate
`e5ee2a807229c409636bb21f7461c35cd7aa4ac1` passed 202 Python and 98 diagnostic
cases. Its first 108-case governance run had two failures, preserved in local
logs: an unavailable ff1c2952 exact Builds catalog object, and the external npm
update's stale conventional-changelog assertions.

The exact ff1c2952 object already exists in the canonical local Builds repository.
A read-only alternate was added only to the isolated Builds object lookup; no
network fetch, selector, working dependency source or admission rule changed.
The existing analyzer-matrix test's two manifest/lock expectations were aligned
with the externally committed ^10.4.1 preset. Package manifests, lockfiles,
behavior matrix and all package selections remain untouched by this correction.
The affected Debug build and analyzer test pass. A fresh isolated candidate will
receive the full checks; the first failure is not relabeled as a passing run.


### Independent review closure and stable-source final verification — 2026-10-31

All five accepted review patches are resolved: BH-1 uses the current production
candidate; VG-1 evaluates actual ordered pack arguments and rejects a later old
baseline; BH-2/BH-3 now have passing adopter/CLI smoke executions; BH-6 has the
runnable timestamped package observation in the ledger. Rejected findings retain
their individual verdicts above. No review item is deferred or approval inferred.

Final technical candidate `ccf8250a5404aea3fca835de74d0a30858610364` is a detached,
clean, disposable local commit parented by external 4dfc5390. It contains the
14 owned changes and every approved root dependency at its preserved gitlink,
with no initialized nested submodules. The isolated npm install honors 4dfc5390's
lockfile and commitlint 21.2.4; shared local Git/NuGet caches mean this is not a
cold-network availability claim. Its full source/package tests are independent
of the moving shared worktrees. All 14 owning-workspace input hashes match this
tested snapshot before these result-only appendices.

The first isolated governance run's two failures remain recorded. The corrected
full run passes 202 Python cases plus 98 diagnostic, 108 infrastructure/CI,
four Contracts.UI, five Testing and two MCP cases: 419 total, zero failures/skips.
A fresh package-boundary run initially lacked the conventional Release outputs
its existing --no-build packs require. Normal Release builds of Contracts and
Testing supplied those package-fixture prerequisites; no assertion or gate was
weakened. The successful four/five boundary reruns follow that failed first run.

From the isolated checkout, the final commands are the same Python suite,
five individual Debug project builds and direct -class test invocations listed
above. The additional package prerequisites were:

- `dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false` — exit 0.
- `dotnet build src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false` — exit 0.

The exact unchanged Gate 4, Gate 4a and Gate 2a run blocks were extracted to local
scripts and executed with `bash --noprofile --norc -e -o pipefail`, with
GITHUB_WORKSPACE set to the isolated checkout and RUNNER_TEMP to its private
runner directory. All seven fresh library packs pass ApiCompat with baseline
4.7.2 and skipping false. Gate 4a exits 0: package identity verifies against
ccf8250a, and projection_rendered, command_rendered, bootstrap_rejected and
empty_registry_rendered are all true. The earlier shared-worktree mismatch is
retained as a distinct failure. Gate 2a also exits 0 with a fresh local tool
manifest and a private empty NUGET_PACKAGES directory; the CLI package identifies
ccf8250a, and help/inspect/dry-run/apply complete against temporary fixtures.

- `python3 eng/dependency_graph.py --root . validate --commit ccf8250a5404aea3fca835de74d0a30858610364` — exit 0.
- `python3 eng/dependency_graph.py --root . diff --event push --event-base 4dfc5390e117b601b88254304985f60d74981acd --candidate ccf8250a5404aea3fca835de74d0a30858610364` — exit 1, unchanged sealed-configuration refusal. This is a local direct-parent simulation, not a hosted activation event.
- The historical 0850263 -> 7e25d2b5 command above still exits 1 on the Platform owner pin.
- `pwsh -NoProfile -File eng/validate-docs.ps1` — exit 0; full documentation, eight compiled snippets, DocFX 2.81.0 metadata/site generation.
- Global and focused `python3 eng/validate-story-artifacts.py` commands — exit 0.
- `python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md --candidate ccf8250a5404aea3fca835de74d0a30858610364` — exit 0; external 4dfc5390 is unrelated, the technical candidate owns exactly 14 paths, and the isolated workspace is clean.
- `git diff --check` — exit 0.

Exact expanded argv, timestamps, expected failure results, source coordinates and
logs are local at `/tmp/fc-15-5-472-final-0yc9auae/`, particularly commands.jsonl
and results-v2.json. The local orchestration script only runs the existing lanes;
no product scanner, evidence bundle or hosted proof is introduced. This proves
the bounded implementation locally; it does not approve the policy transition,
precursor landing or independent release/runtime decisions. Story 15.5 remains
in-progress. The original baseline, frozen blocks, old ledger/handoff prefixes,
suppression ledger, dependency selections and user changes are preserved.


### Workflow handoff — 2026-10-31

The bounded successor is done after independent review and successful local
verification. The workflow now advances the encompassing Story 15.5 from
in-progress to review, which remains an open state; it does not mark that story
or Epic 15 done. This supersedes only the earlier phase's in-progress tracking
observations. The required policy transition and separate approvals remain
unresolved exactly as recorded. The sprint synchronization is the fifteenth
owned path; the tested candidate's fourteen implementation/documentation paths
are unchanged except these result/tracking appendices. No compiled input,
configuration seal or guard changed after the clean candidate verification.

No findings were deferred. New source/selector work and policy activation still
require their separately authorized event/review path; no push or merge is part
of this delivery. A local delivery commit will be validated against the actual
parent and receive ordinary/strict checks at its actual canonical SHA. Its final
SHA cannot be embedded in its own contents; post-commit receipts remain local.


## Code review — 2026-10-31

Post-delivery review of the story commit
4dfc5390e117b601b88254304985f60d74981acd..eb1f0f7158b254dfacf460b2e30199ac8912944f
(82.007 kB; Blind Hunter floor min(floor(sqrt(82.007) + 1), 10) = 10). External
4dfc5390 is excluded. Four independent reviewers ran at the parent model
capability: Blind Hunter, Edge Case Hunter, Verification Gap and Acceptance
Auditor. At review time main was eacc218d431e198e1d48d83f3e4260c4dd53991b; the
rebased copy decbb195f1c010460530fde6b662a6118a83ee7c and merge
5cd01bd8b501a4f64c0997e966c964dccaa2eb71 carry the same content, and every listed
path at HEAD equals eb1f0f71 except the later re-sealed
`eng/dependency-graph-policy.json`. Every finding was verified against HEAD, the
hosted runs and the story validators before triage.

### Review Findings

- [x] [Review][Decision] Story 15.5 `review` transition is not supported by current evidence — sprint-status moved the story in-progress → review, but `../../../archive-v6/build-records/spec-15-5-prepare-the-inactive-policy-precursor.md` is still `in-progress` with seven unchecked round-3 `[Review][Patch]` items, and the frozen intent keeps Story 15.5 open while transition gates remain unresolved. Hosted: CI 41182262969 for decbb195 (the seal change) was cancelled by `cancel-in-progress` when 05f01d72 was pushed; CI 41182438087 then used decbb195 as its event base (failing on its own `consumer projection root source selectors changed`), and CI 41183043376 (5cd01bd8) and 41184768444 (eacc218d) are green. The seal transition's actual-base check never completed — neither refused nor passed — and the new seal is now the active event-base policy. Options: return Story 15.5 to in-progress until the precursor patches and transition record are resolved, or keep `review` (an open state) and record the cancelled actual-base check as an open item. (Acceptance Auditor; Blind Hunter's companion claim that no admission route is recorded is refuted — the route lives in the precursor and policy-activation specs.) Resolved 2026-10-31: Story 15.5 returns to in-progress; this bounded 4.7.2 spec stays done. A local read-only replay of the cancelled event (`--event-base a9c66bfe… --candidate decbb195…`) exits 1 on the configuration seal, recorded in the ledger's `Story 15.5 code review: cancelled seal-transition check — 2026-10-31` entry; no hosted re-run was requested.
- [x] [Review][Patch] Gate 4 pack-argument collector drops overrides it cannot parse [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2081] — `(?<!\S)-p:` (line 2090) matches only the `-p:` spelling and `Single()` reads one physical line, so a `/p:`, `-property:`, `--property:` or `\`-continued override of `FrontComposerPackageValidationBaselineVersion` reaches ApiCompat while the test still evaluates 4.7.2 (pre-verified by Verification Gap). Join continuations, collect every property-switch spelling normalized to `-p:`, and add a `/p:` regression case beside `[InlineData("4.7.1")]`.
- [x] [Review][Patch] Real-tree hotfix test and production fixture still model a 4.7.1 candidate below the 4.7.2 baseline [tests/eng/test_pack_release_packages.py:299] — `validate_release_policy(ROOT, "4.7.1")` and its comment "`4.7.1` against published `4.7.0`" no longer describe the tree; `PRODUCTION_VERSION = "4.7.1-review.compat"` (line 40) is paired with the 4.7.2 `PUBLISHED_BASELINE_VERSION` while the MCP lane moved to `4.7.2-review.compat`. Use a `4.7.3` hotfix candidate against published `4.7.2` and align the fixture candidate.
- [x] [Review][Patch] VG-1 theory asserts indirectly and duplicates its property substitution [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2106] — `Should.Throw<ShouldAssertException>(() => baseline.ShouldBe(...))` is `ShouldNotBe`, and the `$GITHUB_WORKSPACE`/`$name` substitution block is copied into the library and tool loops, so a new placeholder can be added to one loop and not the other.
- [x] [Review][Patch] Published diagnostics page exposes undefined internal process terms [docs/diagnostics/README.md:9] — "prior-policy refusals, precursor review" name internal BMAD records adopters cannot resolve; keep the technical-baseline statement and the existing separately-owned disclaimer.
- [x] [Review][Defer] CI cancel-in-progress can erase a policy-changing push's dependency-governance verdict [.github/workflows/ci.yml:16] — deferred: pre-existing concurrency setting; observed on decbb195 (run 41182262969 cancelled, the next event used it as its base). The fix touches a release-chain-pinned workflow and needs its own authorized change.
- [x] [Review][Defer] Focused strict validation of this spec exits 1 at HEAD [_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md:65] — deferred: pre-existing; six later unrelated commits (5aeae9a9, d13fa361, 05f01d72, e9a0edd5, e08f0ef8, 126c43f6) touch listed paths and are reported as unmapped delivery commits; the global validator passes. Reconcile with `--base` on the next delivery that touches this spec.
- [x] [Review][Defer] Baseline advancement has no maintained site checklist [docs/diagnostics/README.md:9] — deferred: pre-existing; one patch advance touches about 16 hand-maintained literals across 13 files plus a seal recompute, and the line-299 drift shows sites can lag silently.

#### Rejected

- Spec self-contradictions (status, sprint-status "no diff", 13 vs 15 paths) — rejected: the fix edits the spec under review.
- Ledger and handoff state both in-progress and review — false: the closing paragraph explicitly records the transition to review as an open state that resolves no gate.
- Orphaned, duplicated handoff paragraph — false: it sits under the dated `### Story 15.5 isolated final verification — 2026-10-31` heading; repeating it in the self-contained handoff record is append-only convention.
- npm preset `^10.4.1` expectation is out of scope — low: documented in the isolated-verification record, the identical edit landed independently in 5aeae9a9, and HEAD is consistent; no correction remains without rewriting pushed history.
- Collector misses `env:` overrides, `${VAR}` forms, quoted values or leftover `$` — false: `-p:` global properties override environment variables, and unexpanded or quoted values either touch only `BaseOutputPath` or fail the evaluation loudly.
- CLI evaluated with Gate 4 arguments; Gate 2a baseline literal unasserted — low: the CLI branch only asserts validation is off, which PackAsTool guarantees for any arguments; the Gate 2a literal is inert by SDK design.
- Gate 4 and Gate 4a version literals are not tied — low: a mismatch fails the blocking Gate 4a with `package-missing` (`eng/adopter_proof.py:73-75`); a static guard adds complexity for an unlikely drift.
- Local-only proof, unresolvable candidate SHAs, no CI link for the delivered commit — rejected: recording post-delivery SHA/CI edits the spec under review; the hosted facts are captured in the decision and defer entries above.
- Hosted observations left stale — rejected: the fix edits the spec under review or the append-only ledger.
- Ledger reproduction script prints without asserting and lacks None guards — low: an eyeballed, recorded recipe in an append-only ledger; adding guards is more than a direct correction.
- Candidates sort below the published baseline, so ApiCompat compares the package with itself — false: candidates are built from current source, AssemblyVersion 4.7.2.0 equals the baseline, and `<baseline>-ci` is the pre-existing enforced convention.
- Counts and Tasks list disagree across the record — rejected: the fix edits the spec under review.
- `review_loop_iteration` not advanced — rejected: the fix edits the spec under review.
- Policy accepts a candidate at or below the baseline — low: pre-existing `eng/release_compatibility.py` behavior; semantic-release always computes a newer version and ApiCompat rejects a lower AssemblyVersion; the fix adds a guard.
- Removed default evaluation masks per-project overrides — false: every live pack passes the baseline as a global property, which wins over project or imported values, and `_validate_baseline` still scans every packable project through the real-tree release-policy test.
- Sprint-status `last_updated` key not advanced — low: superseded by this review's sprint-status synchronization.
- Story pushed and merged twice despite "no push or merge" — false as a code defect: user-performed delivery; listed paths at HEAD equal eb1f0f71 apart from the later re-sealed policy file.

### Review resolution — 2026-10-31

The decision resolved to returning Story 15.5 to in-progress (sprint-status and
the ledger entry above); this spec stays `done`, because its bounded 4.7.2 scope
has no open patch. All four patches were applied on main after
`34d0afde14c43b6079208c47f95297d0cf99b51d`:

- Gate 4's collector joins `\` continuations and accepts every `-`/`--`/`/`
  `p:`/`property:` switch, normalized to `-p:`. The override case is injected as
  a continued line and runs with both `-p:` and `/p:`; the redundant
  `Should.Throw` became `ShouldNotBe`, and one local function owns the
  `$GITHUB_WORKSPACE`/`$name` substitution.
- The real-tree hotfix test and `PRODUCTION_VERSION` derive the next patch from
  `PUBLISHED_BASELINE_VERSION` (now `4.7.3` and `4.7.3-review.compat`),
  following the fixture's history of sitting one release above the baseline.
- `docs/diagnostics/README.md` drops "prior-policy refusals, precursor review".

Local verification:

- `python3 -m unittest tests/eng/test_pack_release_packages.py`: 47 passed.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -nodeReuse:false --disable-build-servers`:
  0 warnings, 0 errors.
- Shell.Tests `-method …CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary`:
  3 passed. Mutation checks: restricting the switch to `-p:` fails only the
  `/p:` case; removing the continuation join fails both override cases.
- Shell.Tests `-class …CiGovernanceTests -class …AnalyzerPolicyGovernanceTests`:
  97 total, 94 passed, 3 failed. All three failures were the canonical Release
  build's MSB3277 AngleSharp 1.8.6/1.9.0 conflict from a stale local
  `Testing.Tests` restore, not this change. After
  `dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release`,
  `-class …AnalyzerPolicyGovernanceTests` passed 8 of 8, including the
  identifier-inventory seal.
- `pwsh -NoProfile -File eng/validate-docs.ps1`: exit 0.

No hosted run has observed these patches yet.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-15-5-advance-the-published-baseline-to-4-7-2.md).

**Traces:** R2, R7. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As a package maintainer,
I want ApiCompat to compare against the latest evidence-backed published release or an explicitly approved bounded lag,
So that breaking-change detection reflects the public package history consumers actually depend on.

**Acceptance Criteria:**

**Given** the release ledger and available published-package evidence
**When** the latest evidence-backed release is identified
**Then** PUBLISHED_BASELINE_VERSION advances from 4.4.0 to that release, currently expected to be v4.5.0
**And** the baseline is not advanced from a tag or version label without the required package evidence.

**Given** the baseline advances
**When** ApiCompat and affected public-surface checks run
**Then** intentional differences are handled through existing baseline, documentation, and migration/deprecation mechanisms
**And** schema canonicalization, diagnostic bands, CLI JSON, generated-output paths, analyzer policy, and Contracts boundaries remain governed public contracts.

**Given** evidence does not support advancement
**When** the Release Owner chooses a temporary lag
**Then** a dated decision records the reason, owner, expiry, and blocking evidence
**And** the story remains open until either the baseline advances or that bounded decision exists.

**Given** existing PublicAPI, ApiCompat, drift, snapshot, and migration lanes already prove contract behavior
**When** this story is verified
**Then** those focused results are reused
**And** no duplicate compatibility scanner, package reconstruction, or evidence bundle is introduced.

## Prior builds

### spec-15-5-governed-policy-transition.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-governed-policy-transition.md)

> title: 'Story 15.5: Record Later-Base Policy Activation'
> type: 'chore'
> created: '2026-10-29'
> status: 'done'
> route: 'oneshot'
> story_id: '15.5'
> baseline_commit: '0b469e03c5ae81cf6756f7cd8f2f78df7074514c'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md'
>
>
> <frozen-after-approval reason="user-authorized bounded activation under the existing contract">
>
> ## Intent
>
> Record and verify the existing AD-12 later-base activation of Story 15.5's
> published 4.7.1 compatibility baseline. Make this documentation-only successor
> of the already-landed implementation; evaluate it under that actual prior
> policy. Preserve the original refused transition and all historical evidence.
> Keep dependencies, policy, validator guards, runtime follow-ups and independent
> approval states unchanged. Do not push.
>
> </frozen-after-approval>
>
> ## Implementation Notes
>
> ### Investigation and supported path — 2026-10-29
>
> Original implementation and current HEAD:
> `0b469e03c5ae81cf6756f7cd8f2f78df7074514c`.
> Original event base: `612d23485d7e2845d22102621a38d6c904e1ea90`.
> The [original story](spec-15-5-reconcile-the-published-compatibility-baseline.md)
> retains its original baseline, accepted history and verification limits.
>
> AD-12 loads one immutable event-base policy for both graphs. AD-12a seals the
> defined committed MSBuild, SDK and NuGet configuration inputs. The original
> push therefore refuses
> with `consumer Compile/ProjectReference configuration changed from its sealed
> source projection`. Standalone candidate validation passes, but cannot authorize
> that earlier event. A scalar-only policy precursor also fails its next event's
> base validation, as confirmed with the existing temporary Git fixture.
>
> The supported path is a later change governed by the already-landed policy.
> This is covered by
> `ConsumerProjectionTests.test_candidate_cannot_authorize_its_own_projection_or_expectations`
> and the earlier Parties activation record. A local descendant alone does not
> change the remote event base.
>
> At investigation start, local `origin/main` was the original event base. During
> this task it advanced externally: its reflog records `update by push` at
> `2026-10-29T10:54:56+01:00`. Read-only
> `git ls-remote --exit-code origin refs/heads/main` then confirmed remote main
> at `0b469e03c5ae81cf6756f7cd8f2f78df7074514c` (exit 0). This task performed no
> push. Consequently that commit can now govern a later event under the existing
> contract. The investigated successor-hash contract extension is unnecessary and
> has not been implemented or approved.
>
> ### Preserved scope
>
> The prior active policy for the new activation is exactly
> `eng/dependency-graph-policy.json` at
> `0b469e03c5ae81cf6756f7cd8f2f78df7074514c`, raw SHA-256
> `49dfbe45fd1da400b8ee17815cb8272b63bf8370d14161c53e3a18381ef7391d`.
> Its configuration seal remains
> `f5186d1b483c33e065ac542374a4b90c0da8257782ebc871d29aaf0ef3613762`.
>
> The implementation changed only two of 39 configuration files:
> `Directory.Build.targets` and Contracts.UI's project. Exact committed-blob
> comparison confirms only the approved `4.7.0` to `4.7.1` substitutions. Every
> other policy value and all root dependency selections match the original base.
> This continuation changes only this record. No source, policy, selector,
> catalog, trust, suppression, runtime or validator behavior changes.
>
> The original `612d2348... -> 0b469e03...` refusal remains valid history. A green
> later event does not repair or reclassify it, grant release/publication approval,
> or establish hosted CI/runtime success. Story 15.5 and REL-BASE-1 stay in review;
> all inherited runtime follow-ups remain with their existing owners.
>
> ### Verification before finalization
>
> `python3 eng/dependency_graph.py --root . diff --event push --event-base 612d23485d7e2845d22102621a38d6c904e1ea90 --candidate 0b469e03c5ae81cf6756f7cd8f2f78df7074514c`
> — exit 1, original sealed-configuration refusal retained.
>
> `python3 eng/dependency_graph.py --root . validate --commit 0b469e03c5ae81cf6756f7cd8f2f78df7074514c`
> — exit 0, 69 raw edges.
>
> `python3 -m unittest tests.eng.test_dependency_graph tests.eng.test_dependency_handoff tests.eng.test_release_evidence_v2`
> — exit 0, 156 tests in 16.454s. Existing projection, drift, forgery, policy
> activation, affected-build, handoff and release-consumer regressions all pass.
> Log: `/tmp/fc-15-5-policy-transition-regression.log`.
>
> Exact commands/results, scope comparison and the scalar-precursor probe are
> local scratch in `/tmp/fc-15-5-policy-transition-8faxxmqv/`.
> The previously recorded 379 focused tests and seven ApiCompat packs remain
> attributed to the implementation; no package or runtime rerun is claimed.
> Finalization must additionally verify an actual committed descendant against
> `0b469e03c5ae81cf6756f7cd8f2f78df7074514c`, retaining that prior-policy coordinate,
> zero selector changes and zero affected modules. No pass is inferred from
> standalone validation or a self-to-self comparison.
>
> ### Committed-object activation proof
>
> After successful pinned commitlint 21.2.2 validation, an isolated temporary index
> produced scratch commit `f123554dfbb0b45f1aec19500798c0e84db80d26`, a direct child
> of `0b469e03c5ae81cf6756f7cd8f2f78df7074514c` changing only this record.
> No branch, HEAD or real index was moved by this probe.
>
> `python3 eng/dependency_graph.py --root . diff --event push --event-base 0b469e03c5ae81cf6756f7cd8f2f78df7074514c --candidate f123554dfbb0b45f1aec19500798c0e84db80d26`
> — exit 0, actual prior-policy commit/hash match the coordinates above; zero
> affected modules. Standalone validation of that scratch commit exits 0 with 69
> edges. The same scratch candidate against the original `612d2348...` base still
> exits 1 with the original seal refusal. Exact commands/results:
> `/tmp/fc-15-5-policy-transition-8faxxmqv/scratch-command-results.json`.
>
> The branch activation commit will retain these identical configuration/policy
> bytes and receive the same actual transition checks after creation. Those final
> results are recorded in `branch-final-results.json` in the external scratch
> directory; the final commit cannot contain its own hash. This record and the original story confer no hosted CI,
> runtime, publication or maintainer approval.
>
> ## Review Triage Log
>
> - Medium / patch: the bounded numbered continuation lacked explicit story and
>   commit-scope metadata. Added `story_id: '15.5'` and this continuation's actual
>   starting commit as `baseline_commit`; the original story's baseline is unchanged.
> - Medium / patch: the record lacked a File List, preventing owned-path checks.
>   Added its sole changed path and required focused/strict artifact validation.
> - Low / patch: "every committed configuration byte" overstated the seal's scope.
>   Named its bounded MSBuild/SDK/NuGet inputs; workflow/application settings are
>   not implied to be sealed by the consumer projection.
>
> All three independent Blind Hunter findings are patched; none deferred.
> Global artifact validation and the focused command with this record's `--story`
> and `--base 0b469e03c5ae81cf6756f7cd8f2f78df7074514c` pass. The strict command
> with `--candidate f123554dfbb0b45f1aec19500798c0e84db80d26` also passes:
> `story-id=match`, `disposition=owned`, sole path owned. Its exact output is
> `/tmp/fc-15-5-policy-transition-8faxxmqv/scratch-story-scope.log`.
> These use `python3 eng/validate-story-artifacts.py` with this record's path.
> Sprint and REL-BASE-1 were already at review and remain unchanged.
>
> ## File List
>
> - `_bmad-output/implementation-artifacts/spec-15-5-governed-policy-transition.md`
>   — Record existing-contract activation, exact verification and review disposition.

### spec-15-5-prepare-the-inactive-policy-precursor.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-prepare-the-inactive-policy-precursor.md)

> title: 'Story 15.5: Prepare the Inactive Policy Precursor'
> type: 'chore'
> created: '2026-10-30'
> status: 'done'
> route: 'oneshot'
> story_id: '15.5'
> story_key: '15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline'
> baseline_commit: 'b1d89648ae6feed1c89e48c265de013e1507fa97'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md'
>
>
> <frozen-after-approval reason="user-authorized bounded inactive precursor and draft owner-review PR; expected actual-base governance refusal explicitly permitted">
>
> ## Intent
>
> Prepare the smallest inactive AD-12/AD-12a projection-policy precursor for the exact committed source tuple, after reviewing Platform inventory, both helper sources, all root selectors and Builds.Tooling against existing authorization. Resolve the missing exact Builds 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9 catalog by permitted metadata acquisition, retaining any blocker. Preserve commits, original story baselines, catalog authority, dependency selections, validation guards, unrelated workspace changes and every independent approval. Never initialize nested submodules.
>
> Run focused regressions, ordinary committed-source validation, actual-base dependency diff and clean infrastructure/CI governance. Preserve the expected old-base refusal as failed evidence; candidate diagnostics grant no prior-base authorization. Record exact revisions, commands, results and blockers in this continuation, the handoff and ledgers. Once candidate validation and relevant regressions pass, push a draft precursor PR for owner review. Do not merge, bypass protection or claim activation. Activation needs a later real event after the reviewed precursor lands. Keep Story 15.5 open and a2ed597bfbf3e178928144963ad8c9cb63077b3c's strict attribution failure explicit.
>
> </frozen-after-approval>
>
> ## Implementation Notes
>
> - Starting HEAD b1d89648ae6feed1c89e48c265de013e1507fa97 includes the existing qualification commit. Remote main e7e892b6ed584501f6dd18e11acd299948c0113f is the real proposed PR base. Preserve both without rebasing or rewriting history.
> - Original workspace has unrelated Platform checkout aa8c66edc782b1735539e60b2b949f7f4015e3e3. Work is isolated in a new worktree with standalone clones of only the nine root-declared dependencies, checked out at committed gitlinks. The proposal binds Platform a8e6276b512186b1e9e35160b8c150a50a17f789, not the dirty checkout.
> - Intent gaps: none. The authorized draft PR is reversible; no deployment or irreversible data operation is needed. Footprint: four scalar changes in the existing projection row plus this record and append-only handoff/release/deferred-ledger updates. No implementation, workflow, trust, expectation, package, SDK, catalog or gitlink changes.
> - Source investigation confirms only owner_commit, inventory_sha256, builds_commit and root_selectors_sha256 need a proposed replacement. All other projection fields and every policy section remain unchanged. Substantive review precedes those replacements; the computed identities describe a proposal for owner review.
> - Receipt root: `/tmp/fc-15-5-policy-precursor-20261030-5womdkxt/`; exact argv, CWD, UTC time, result and logs are recorded in commands.jsonl. Clean npm install uses the existing lockfile; object and global NuGet caches are shared, so this is not a cold-network availability claim.
> - 2026-10-31 round-3 resolution: resolves the seven open round-3 `[Review][Patch]` items as documentation only; no policy, dependency selection, guard, workflow, test or gitlink change. Before it, the user asked to fast-forward the nine root-declared dependency checkouts in the original workspace to their origin/main (non-recursive, no nested initialization, no gitlink committed). The resulting checkouts are Builds 585ffbce4452d995ef09b9f65d21b4ba343d4993, EventStore 61e6fa853d81cf822d67d6abfd6a130bdbb14ce2, Memories 00919bdd6fe97284da5f4f1657da4a5b336867cc, Parties 05aeee0d647a34eab112b6f8282a0810d35b7bf6, Platform 03a099bba258c37a8f16c8b2e842ae842b1ad6d6 and Tenants 9e5a991d0ba304bac7b1a5809cd71797b47d78ed; Commons, PolymorphicSerializations and AI.Tools were already current. These unstaged checkout moves are not part of this delivery; staging only the File List paths keeps them out, because committing them would be another unsealed seal transition. Every lane ran in an isolated clean clone at HEAD 188d8b733090a83108bd006aaa9fa71cd9a5a2d8's committed gitlinks. Two inline corrections (DW-1988 wording here and in the deferred ledger) follow the review's explicit instruction; the handoff and release ledger stay append-only and receive dated corrections instead. Surprise: external a55960f5441239410107bda3d547b381fdfa6f3a moved root Builds without resealing the root selectors, so ordinary validation and clean infrastructure governance fail at HEAD for a reason unrelated to this precursor.
>
> ## File List
>
> - `eng/dependency-graph-policy.json`
> - `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
> - `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
> - `_bmad-output/implementation-artifacts/deferred-work.md`
> - `_bmad-output/implementation-artifacts/sprint-status.yaml`
>
> ## Proposed tuple and substantive source review
>
> This is a proposal for owner review, not an authorization or activation receipt.
> The actual PR base is e7e892b6ed584501f6dd18e11acd299948c0113f. Starting HEAD
> b1d89648ae6feed1c89e48c265de013e1507fa97 and that base select the same nine root
> gitlinks. Their prior policy SHA-256 remains
> `e9ad463b10e144c9117378c92f518306e914680e6ac9a2cc2542a9e8a07b5bd6`.
> The authorized tuple is reconstructed from historical activation
> e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e and checked against the existing policy.
> The proposed committed policy SHA-256 after Git normalization is
> `1d55bd290472beb0b8ef5fc44437c0ecea57d8df49330cf02e9e69d9832255d1`.
>
> Exactly four projection fields change:
>
> | Field | Currently authorized | Proposed |
> | --- | --- | --- |
> | `owner_commit` | `b742b1b7a496ac72d6961ca6db5213d3df42d234` | `a8e6276b512186b1e9e35160b8c150a50a17f789` |
> | `inventory_sha256` | `7f4753f5bd787b2948eafb6da1b28b103246f3022b57710129cc61b714a58a29` | `2145b99e0580abdb05a812dc81ea009b4364d12990fe176a6d0dc5988efccedb` |
> | `builds_commit` | `81225bcb6151c38ae891abd9110af17385e1b3b9` | `0b17f8022cdc23b8b242b000f5b2aa15580184ac` |
> | `root_selectors_sha256` | `ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef` | `b6534b18c7f4462366def97b1a0e5e79d1224e17c3543833de3042895dc4a40d` |
>
> All other policy values remain identical: trust, profiles and exact semantic
> expectations, limits, module dispositions, evaluators, release owners, approval
> capability and all remaining projection fields. The owner stays evidence-only.
> The unchanged consumer configuration seal is
> `f5186d1b483c33e065ac542374a4b90c0da8257782ebc871d29aaf0ef3613762`.
> The exact AppHost project, HexalithPlatformRoot binding, both Compile links and
> root Builds.Tooling project reference remain sealed. No source selection changes.
>
> Every root selector was reviewed against the authorized historical activation:
>
> | Root path | Authorized | Proposed committed selection |
> | --- | --- | --- |
> | `references/Hexalith.AI.Tools` | `3f194e17174994d308ec84af9ee2b5aa68674d0d` | `70dbf73e80787299c832d30d911b16b105ab194d` |
> | `references/Hexalith.Builds` | `81225bcb6151c38ae891abd9110af17385e1b3b9` | `0b17f8022cdc23b8b242b000f5b2aa15580184ac` |
> | `references/Hexalith.Commons` | `3edfbdafc7d4fa915286dce8a37dc4cc7c06085a` | `3edfbdafc7d4fa915286dce8a37dc4cc7c06085a` |
> | `references/Hexalith.EventStore` | `36c78f3435d2d492a73f1b0707cf865c8735d740` | `7b1df62102efb19da03553a890c62eb5ad6aeafe` |
> | `references/Hexalith.Memories` | `72c36c7113c750c8b809f9d72b945a2a8c2d4555` | `9ea24458f949589bb8e59f9334161009487509d1` |
> | `references/Hexalith.Parties` | `492a8cc1417c625cdfb7fd4c946686ef88adab9d` | `e2528a5d5853641f2b38e5e2e34bb02c0cc4be23` |
> | `references/Hexalith.Platform` | `b742b1b7a496ac72d6961ca6db5213d3df42d234` | `a8e6276b512186b1e9e35160b8c150a50a17f789` |
> | `references/Hexalith.PolymorphicSerializations` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` |
> | `references/Hexalith.Tenants` | `7ddb864cda5e942925b056391617eae4895c1253` | `0d469d7c8fedc383f6258cbf2798e62cf9847304` |
>
> Platform retains all 17 mappings; 16 selectors differ. Its .gitmodules raw
> SHA-256 remains `6da4f5297d79bfa54afcb8daacda70670af11868ba1738cc185f584db8eb6ab7`.
> Both source blobs are byte-identical across the authorized and proposed owners:
> DaprSelfHostedMtls.cs is
> `703072feb8b609c2661a1c7eaa955fbd2c9d838402520b4fc425bda2000ba1a8`;
> DaprSelfHostedMtlsSubscriber.cs is
> `55c280284d0a305b1d6b6667f31362b7c4e4a3cf39890b6175d913cd762bb9c6`.
> The seven inventory-only identities remain Agents, Chatbot, Conversations,
> Folders, Projects, Timesheets and Works. Their selectors are recorded as raw
> metadata; none is trusted, resolved, acquired, initialized or executed.
>
> | Platform inventory path | Authorized owner selection | Proposed owner selection |
> | --- | --- | --- |
> | `references/Hexalith.AI.Tools` | `3f194e17174994d308ec84af9ee2b5aa68674d0d` | `70dbf73e80787299c832d30d911b16b105ab194d` |
> | `references/Hexalith.Agents` | `703345f2e31148f44498e6673b00447c816f8dab` | `dd4aa1dbcfa5bce9c39567012b339fc6470cc690` |
> | `references/Hexalith.Builds` | `51a71cb1cfe860d5fc135eb3b8521fd80c413810` | `1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9` |
> | `references/Hexalith.ChatBot` | `f568d43e99d2779e8d81bcd49552c7441d34de69` | `03ed05ba73fddba39c0535a6d7b836682e1a8d14` |
> | `references/Hexalith.Commons` | `1663028fb6d9f46a0bf17919edeb21bb99be1587` | `3edfbdafc7d4fa915286dce8a37dc4cc7c06085a` |
> | `references/Hexalith.Conversations` | `c71e6ba924f42e7f5da62116f9e3b4fd5d77227e` | `6a6ed23dd3fdc05eba3c4d87ff1e7105d606135b` |
> | `references/Hexalith.EventStore` | `eff7066ed5c8c7ec57e1b42862fddee479044134` | `28ccd32c95ab521755d12deee5d7ad16927e7c92` |
> | `references/Hexalith.Folders` | `4d166c77df9c46e0600e5a22bb097a7385eb75b7` | `7e31dc1e8c0aaed1f1da41c0a614640beffecff0` |
> | `references/Hexalith.FrontComposer` | `5688c3eba98567133285b0f51843d9daa8f24f0b` | `f3fef9f2dad49638521d7bc2fd3bf43c8056b516` |
> | `references/Hexalith.McpCli` | `8d4a8c07636c1ad065dfc8dc28dbfc956d5deb82` | `c05335fc2ed90901bcaeef82a67263fb2d1c8703` |
> | `references/Hexalith.Memories` | `790670897c1fc684d41b980fc5e40934be796122` | `fc8b46f07f77b73c67cab6687feb07e0e600d585` |
> | `references/Hexalith.Parties` | `94f328fcf1a4c2a2b96dd962d89ad8a94d756203` | `1d84af20837f388c1605085c54109bd4b537a998` |
> | `references/Hexalith.PolymorphicSerializations` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` |
> | `references/Hexalith.Projects` | `515d49c93fc0544b4f49c1662578f348781c0320` | `29a61cb079328e6dffdafb77ff117f89d1930a1c` |
> | `references/Hexalith.Tenants` | `1436044bf6452bbc5bdb2eaa8b585ab2ce9362ca` | `4fa78baa94f939a2b752bce52d0bac77214ddd83` |
> | `references/Hexalith.Timesheets` | `69f3622b17de70bf3e9043f96577f2b6d1a4cbd9` | `7a8a89ca727f44b7b1fa6a58a79d8050f853af67` |
> | `references/Hexalith.Works` | `15d14fd82a92bbd277fe9394cd0b77281750de20` | `c3bb3e680723e8030dc0363a6e2f38ac22610e60` |
>
> The actual root Builds.Tooling source change is substantive: 25 paths,
> 1438 insertions and 161 deletions. Reviewed code adds CompositionAttachAdmission,
> CompositionAttachRequest, attachment documents/store/models and bounded hold
> admission; changes CompositionEngine and ModuleCommandExecutionService cleanup,
> withdrawal and failure-retention behavior; introduces checked Linux fsync through
> CompositionDurableFlush; and changes resource claims, native test outcome/report
> handling and source mapping's empty AdditionalProperties handling. Admission
> checks runner-issued identity, exact composition/mode and retry lineage, rejecting
> hosted/developer/CI owners. These are source observations, not behavior acceptance.
>
> The helper's directly referenced CompositionWorkspace, CompositionPortAllocator,
> CompositionRunPorts, CompositionDaprSidecarPorts and CompositionToolchainPins,
> plus the Builds.Tooling project file, have no diff. This narrows direct helper
> exposure but supplies no equivalence or owner adoption approval for the assembly.
> No changed dependency implementation was executed for this comparison.
>
> Reproduction commands (exit 0):
>
> - Root: `git diff --raw e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e b1d89648ae6feed1c89e48c265de013e1507fa97 -- references`.
> - Platform: `git diff b742b1b7a496ac72d6961ca6db5213d3df42d234 a8e6276b512186b1e9e35160b8c150a50a17f789 -- .gitmodules DaprSelfHostedMtls.cs DaprSelfHostedMtlsSubscriber.cs` (empty), plus `git diff --raw b742b1b7a496ac72d6961ca6db5213d3df42d234 a8e6276b512186b1e9e35160b8c150a50a17f789 -- references`.
> - Builds: `git diff --stat 81225bcb6151c38ae891abd9110af17385e1b3b9 0b17f8022cdc23b8b242b000f5b2aa15580184ac -- src/libraries/Hexalith.Builds.Tooling`.
> - Clean root: `python3 /tmp/fc-15-5-policy-precursor-20261030-5womdkxt/inspect-source-tuple.py` asserts historical seals and records raw proposed metadata; its successful reporting exit is not graph acceptance.
>
> ## Exact catalog acquisition and first independent candidate blocker
>
> Before acquisition, `git cat-file -e 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9^{commit}`
> in the isolated root Builds store exits 128, missing locally. The exact command
> `git -c submodule.recurse=false fetch --no-recurse-submodules --no-tags https://github.com/hexalith/hexalith.builds.git 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9`
> exits 0. This is the explicitly requested, AD-12a/AD-10 trusted canonical Builds
> metadata acquisition, independent of candidate projection authority. It changes
> only the isolated object store and FETCH_HEAD, never a gitlink or working tree;
> no nested repository or candidate executable is materialized. The ordinary
> active-base acquire-catalogs guard is preserved and will be tested separately.
>
> The fetched commit's raw Props/Directory.Packages.props SHA-256 is
> `fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10`, identical to
> root Builds 0b17f8022cdc23b8b242b000f5b2aa15580184ac's catalog. Equal bytes supply
> metadata identity, not transferable source, Fluent or publication approval. The
> historical authorized Platform nested Builds 51a71cb1cfe860d5fc135eb3b8521fd80c413810
> catalog remains `95622edbc970beea37bf22c2fbd5bfe43cf6e69f2087a8a0f6fac0e0b3097ef6`.
> The specific missing-object obligation is resolved locally; cold hosted execution
> has not yet acquired or accepted the proposed inventory under prior authority.
>
> `python3 eng/dependency_graph.py --root . --policy eng/dependency-graph-policy.json validate --commit b1d89648ae6feed1c89e48c265de013e1507fa97`
> exits 1. With the proposed policy explicit, collection/projection checks succeed,
> then Parties e2528a5d5853641f2b38e5e2e34bb02c0cc4be23 fails the unchanged
> parties-catalog-v1 no_inline_versions_in_tracked_files check. Its retained
> `_bmad-output/implementation-artifacts/tests/five-reconciliation-and-migration-2026-10-28/retained-source-mapping/pinned-tree/Props/Directory.Packages.props`
> contains 307 direct PackageVersion rows (30085 bytes; SHA-256
> `48b3abca2eb67bc09bde33f3f0203e10fbca810614d0582852be4ab54294dc9d`), introduced
> by 9332b8a3310d8ba719dfd47af825682058d4f493. The scanner deliberately covers
> every tracked matching .csproj/.props/.targets blob; import participation is not
> an exemption. The first exact refusal is `must inherit every package version
> from the pinned Builds catalog`. Later semantic results are not inferred.
>
> This cannot be fixed by acquiring metadata or changing a projection seal. A
> Parties content repair plus a new selection, or a narrowed guard/profile, exceeds
> this task's preservation constraints. It remains an upstream content prerequisite.
> Only the expected actual-base governance refusal was exempted for the precursor
> PR. This independent candidate failure is not exempted: the draft PR remains
> blocked until the stated candidate-validation prerequisite can pass. No remote
> write, merge, protection bypass, activation or independent approval is authorized
> by these diagnostics. Story 15.5 and REL-BASE-1 remain in review.
>
> ## Committed-source verification at f75d774d281aa6d4764d9576597ff98ecfbaa3a7
>
> This local commit is a direct child of the preserved starting HEAD
> b1d89648ae6feed1c89e48c265de013e1507fa97. It is not pushed or landed. Its policy
> SHA-256 is `1d55bd290472beb0b8ef5fc44437c0ecea57d8df49330cf02e9e69d9832255d1`.
> All commands below run from the isolated clean root unless otherwise stated.
> Full argv/results are in commands.jsonl under the receipt root above.
>
> - `npm ci --ignore-scripts --no-audit --no-fund` — exit 0, 352 packages from the existing lockfile. No original npm directory is reused or modified.
> - `python3 -m unittest tests/eng/test_dependency_graph.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_handoff.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_validate_contract_artifacts.py eng.tests.test_validate_story_artifacts` — exit 0, 427 run, 425 passed, 2 skipped, 234.799s runner time. Includes closed projection shapes, inventory-only trust, root and configuration drift, forged evidence, missing historical catalogs, candidate self-authorization, zero-base acquisition/execution refusal, actual workflow preparation, handoff and release checks.
> - `python3 eng/dependency_graph.py --root . --policy eng/dependency-graph-policy.json graph --commit b1d89648ae6feed1c89e48c265de013e1507fa97` — exit 0, 69 raw edges and eight Builds selectors, with projection checks enforced by the collector. This explicit working-policy diagnostic authenticates the described inventory/catalog metadata and bindings; it is not semantic validation or prior-base authority.
> - `python3 eng/dependency_graph.py --root . validate --commit f75d774d281aa6d4764d9576597ff98ecfbaa3a7` — exit 1, ordinary committed candidate-policy validation reaches the Parties retained-catalog inheritance refusal above. No --policy override is used here. Candidate validation has not passed.
> - `python3 eng/dependency_graph.py --root . diff --event pull_request --event-base e7e892b6ed584501f6dd18e11acd299948c0113f --candidate f75d774d281aa6d4764d9576597ff98ecfbaa3a7` — exit 1, real remote-main base's existing policy refuses Platform a8e6276b512186b1e9e35160b8c150a50a17f789: `consumer source projection owner pin changed`. This is the explicitly permitted expected actual-base refusal, preserved as failed evidence, not waived validation.
> - `python3 eng/dependency_graph.py --root . diff --event push --event-base b1d89648ae6feed1c89e48c265de013e1507fa97 --candidate f75d774d281aa6d4764d9576597ff98ecfbaa3a7` — exit 1, same refusal under the local commit's exact direct-parent policy. This local transition check is not a hosted push event or activation claim.
> - `python3 eng/dependency_graph.py --root . acquire-catalogs --event-base e7e892b6ed584501f6dd18e11acd299948c0113f --candidate f75d774d281aa6d4764d9576597ff98ecfbaa3a7` — exit 1 at the unchanged actual-base owner pin, even after the explicitly requested exact metadata fetch. Candidate policy never authorizes this preparation command.
> - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false` — exit 0, zero warnings/errors. This builds the package-based Release governance harness, not the changed Builds.Tooling source or a runtime topology.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate f75d774d281aa6d4764d9576597ff98ecfbaa3a7` — exit 0, story-id=match, disposition=owned, exactly five owned paths. This continuation uses its own baseline; no historical attribution is repaired.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md --candidate a2ed597bfbf3e178928144963ad8c9cb63077b3c` — exit 1, strict story-id=no-match, disposition=unmapped and the same four listed-unowned delivery paths. Rerun from the original workspace also reports its preserved unrelated dirty Platform pointer; no disposition or exemption is added.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/fc-15-5-policy-precursor-20261030-5womdkxt/precursor-commit-message.txt --verbose` — exit 0, pinned commitlint 21.2.2, zero problems/warnings before the local commit. `git diff --check` and `bash eng/check-committed-files.sh --staged` pass, five staged files.
>
> The two optional skips are ReviewVerifierTests.test_artifact_validation_failure_prevents_done_review_completion
> and ReviewVerifierTests.test_incomplete_review_reports_workflow_not_complete:
> `bmad-story-automator skill is not installed`. Neither integration is claimed
> passed. Earlier `gh run view --json ...attempt...` probes exited 1 because this
> installed gh has no attempt JSON field; corrected gh api calls at 09:30:29–30 UTC
> confirm both existing runs completed/failure, attempt 1. Failed probe logs remain.
>
> No new package, clean-consumer, ApiCompat, DocFX, runtime or hosted PR success is
> claimed. Those earlier qualification results retain their original revisions.
> The draft remains conditional on actual candidate validation and relevant
> regressions passing, separately from the permitted actual-base refusal. A later
> real event can select a reviewed, landed precursor as its prior policy; a local
> commit or diagnostic cannot do so. Upstream content repair would change the tuple
> and require renewed review before updating this proposal. Do not silently rehash.
>
> ### Clean infrastructure/CI result
>
> `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`
> — exit 1 at committed source f75d774d281aa6d4764d9576597ff98ecfbaa3a7;
> 106 total, 105 passed, one failed, zero errors/skips/unrun. The sole failure is
> CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds,
> on the Parties retained-catalog inheritance refusal. The unchanged
> GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns passes in the
> clean npm environment; the original self-link remains untouched. Log:
> clean-infrastructure-ci-governance.log. This is a failed candidate governance gate,
> not the separately permitted actual-base refusal, so draft-PR creation is blocked.
>
> All original Story 15.5 baselines remain unchanged: published-baseline
> 2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb, activation handoff
> 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6, repair
> 2fcb1e9b5802ed32fc387680c6e42369130e0384 and qualification
> e7e892b6ed584501f6dd18e11acd299948c0113f. Sprint and REL-BASE-1 remain review.
> Release Owner, publication, Fluent, Product, EventStore and GOV-1 approvals retain
> their independent previously recorded dispositions. No source adoption approval
> is created by the agent's comparison, test execution or local commit.
>
> ## External source movement and live-base disposition
>
> At 2026-10-30 09:34:14 UTC, fresh read-only history and ls-remote record an
> external advance. Original-workspace HEAD is now
> 12dd17c92d023735ea77fe2840bee00581b851b9, whose exact parents are
> b1d89648ae6feed1c89e48c265de013e1507fa97 and
> 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15. Remote main is the latter commit,
> whose parent is e7e892b6ed584501f6dd18e11acd299948c0113f. This task created
> neither external commit and did not stage, merge, push or change the original
> workspace. The originally dirty Platform checkout is unchanged at
> aa8c66edc782b1735539e60b2b949f7f4015e3e3; the external commit now records it,
> so the original workspace is clean rather than still showing that dirty pointer.
>
> The external delta versus the initial committed source is solely Platform's
> root gitlink a8e6276b512186b1e9e35160b8c150a50a17f789 to
> aa8c66edc782b1735539e60b2b949f7f4015e3e3. It is preserved in the original
> workspace and remote main. The isolated precursor still describes its exact
> reviewed starting tuple at b1d89648ae6feed1c89e48c265de013e1507fa97; it does
> not adopt or authorize the externally advanced tuple. References above to e7 as
> the real remote-main/PR base are timestamped initial-preflight observations;
> e7 is no longer live main. No PR exists, so none of these local probes claims an
> authenticated hosted event. Both the independent candidate refusal and renewed
> source/ancestry review block carrying this local proposal to a future PR.
>
> `python3 eng/dependency_graph.py --root . diff --event pull_request --event-base 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15 --candidate f75d774d281aa6d4764d9576597ff98ecfbaa3a7`
> — exit 1, live target-base policy refuses Platform
> aa8c66edc782b1735539e60b2b949f7f4015e3e3's owner pin. The check stops before
> candidate or ancestry evaluation; it proves neither. `git merge-base 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15 f75d774d281aa6d4764d9576597ff98ecfbaa3a7`
> returns e7e892b6ed584501f6dd18e11acd299948c0113f (exit 0), so this precursor
> does not include the new main commit. Do not rebase/rewrite historical commits,
> switch the proposed owner or refresh seals without substantive renewed review.
>
> At 09:34:15 UTC, `gh run list --repo Hexalith/Hexalith.FrontComposer --commit 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15 --limit 10 --json databaseId,name,status,conclusion,headSha,event,url`
> reports CI 41033896935 and Quality 41033896567 in_progress with no conclusion;
> Commitlint 41033896747 passed and CodeQL 41033896900 is in_progress. No result is
> inferred for unfinished work. Those are external push runs, not precursor PR
> runs. The existing initial-source CI/Quality failures remain historical failures.
>
> ### Reproduction and source-attribution clarification
>
> The complete raw tuple diagnostic is already preserved in the historical
> [qualification record](spec-15-5-qualify-the-governance-transition.md#reproduce-the-raw-tuple-inspection).
> Reproduce this continuation's exact inspect-source-tuple.py from that code block
> by changing only `commit` from e7e892b6ed584501f6dd18e11acd299948c0113f to
> b1d89648ae6feed1c89e48c265de013e1507fa97, and `base` from
> f3fef9f2dad49638521d7bc2fd3bf43c8056b516 to
> e7e892b6ed584501f6dd18e11acd299948c0113f. Run from a checkout with the exact
> root object stores and the independently acquired trusted catalog metadata.
> The historical spec remains unmodified; no unavailable scratch-only source is
> required to reconstruct the diagnostic. The exact executed copy is retained
> with the receipts below. It uses raw object helpers and never authorizes sources.
>
> The npm install, 427-case fixture regression suite, explicit working-policy
> diagnostics and Shell build ran with HEAD b1d89648ae6feed1c89e48c265de013e1507fa97
> and the four proposed working-policy replacements. They are pre-commit evidence;
> the suite is not a successful validation of the real candidate's catalogs.
> Ordinary validate, both initial-base diffs, initial-base acquire-catalogs, strict
> new-continuation attribution and the clean infrastructure/CI test execution
> ran after the actual f75d774d281aa6d4764d9576597ff98ecfbaa3a7 commit, using its
> committed policy without an override where specified. Later documentation-only
> additions are separately attributed by the final strict check; the f75 receipt
> does not cover their unstaged content. No f75 hash is assigned to a pre-commit
> working-tree state.
>
> ### Source review reproduction and retained receipts
>
> The complete reviewed source delta is reproduced from the root Builds repository
> with `git diff --no-ext-diff --no-renames 81225bcb6151c38ae891abd9110af17385e1b3b9 0b17f8022cdc23b8b242b000f5b2aa15580184ac -- src/libraries/Hexalith.Builds.Tooling`
> (exit 0; tooling-source-diff.log). In that immutable diff, Runtime/CompositionAttachAdmission.cs
> and CompositionAttachRequest.cs contain owner/mode/hold admission; CompositionEngine.cs
> and ModuleCommandExecutionService.cs contain withdrawal, retention and cleanup
> changes; CompositionDurableFlush.cs and the document/native snapshot callers
> contain checked fsync before rename; CompositionResourceClaimStore.cs contains
> empty-resource verification; TestEnvironment/TestResultWriter.cs and native
> report/execution files contain attachment-aware results; and
> Workspace/SourceMappingReconciliationTask.cs changes empty-property splitting.
> These exact source locations support the earlier code-reading observations.
> Neither the stat nor this review is runtime or owner-adoption acceptance.
>
> A verified machine-local receipt snapshot is retained outside temporary storage:
>
> - Archive: `/home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261030/precursor-receipts.tar.gz`.
> - SHA-256: `2c91b227148d46b97a1b0c24af2554c67e4ff95dc49b0e63011b9029b36f844f`.
> - 76 members include exact command argv/CWD/UTC/result logs, raw tuple JSON, full tooling diff, executed diagnostic/setup/preservation scripts, messages and receipt-members.json. The latter gives each other member's byte count and SHA-256; all hashes were verified against extracted member bytes.
> - Verify with `sha256sum /home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261030/precursor-receipts.tar.gz`; list/retrieve with `tar -tzf /home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261030/precursor-receipts.tar.gz` and `tar -xzf /home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261030/precursor-receipts.tar.gz -C <existing-local-receipt-directory>`.
>
> This snapshot ends after the full source-diff/preservation checks and precedes
> final documentation finalization. A final-results/ annex under the same persistent
> directory retains exact final commit, ownership, whitespace, ordinary validation,
> live-base refusal and Git-state checks. The final commit cannot embed its own
> identifier. This local retention is not hosted release evidence or a remote
> access guarantee; another machine can reproduce from the tracked diagnostic
> block and exact canonical objects, or must explicitly obtain the local archive.
> No receipt archive, manifest or raw-output packet is committed to the repository.
>
> The preservation script confirms exactly four changed policy scalars, all other
> policy values identical, unchanged proposed root gitlinks, complete historical
> document prefixes, unchanged original baseline files and no initialized nested
> Git entries in either workspace. SDK 10.0.403, runtime 10.0.14, Node v26.4.0,
> Python 3.14.4 and pinned commitlint 21.2.2 were used. Global NuGet and Git object
> caches are shared; no cold-cache qualification is inferred.
>
> ## Review Triage Log
>
> Independent Blind Hunter: 32.551 kB changed content; finding floor
> min(floor(sqrt(32.551)+1),10)=6. Every finding was checked against source/receipts.
>
> - BH-1 — medium / patch: /tmp-only receipts could disappear. Added the verified external archive, exact checksum, per-member manifest and retrieval instructions. Explicitly retain the machine-local/hosted-evidence distinction.
> - BH-2 — medium / patch: the diagnostic reproduction depended on a scratch-only script. Linked the historical tracked complete implementation and specified both exact revision substitutions; retained the executed copy in the archive.
> - BH-3 — medium / patch: diff --stat alone did not substantiate behavioral source observations. Recorded the full immutable source-diff command/log and the precise implementation files supporting each code-reading conclusion; runtime/owner acceptance remains unclaimed.
> - BH-4 — medium / patch: the committed-verification heading grouped pre-commit checks. Added explicit pre-commit versus post-commit source attribution and the relation to unchanged committed policy/source bytes; no pre-commit run is attributed to f75.
> - BH-5 — medium / patch: earlier strict/hygiene receipts omitted later documentation additions. Finalization runs fresh ownership and whitespace checks after all additions, records the exact resulting commit in the persistent final-results annex, and leaves the old snapshot receipts untouched.
> - BH-6 — medium / patch: the new Parties blocker lacked a stable actionable ledger coordinate. Added open DW-1988 with owner roles, exact evidence and completion criteria; prior entries remain append-only history. Completion requires separately authorized upstream content/selection work and renewed exact tuple validation, never an exemption or inferred approval.
>
> This continuation stays in-review: the initial bounded proposal is prepared
> locally, but the independent candidate failure and externally advanced tuple
> remain blocking. No review finding authorizes a guard or scope change. The
> conditional draft PR has not been created, and Story 15.5 remains open.
>
>
> ### Resumed review — 2026-10-30
>
> Step 4 reviewed the complete baseline-to-workspace diff at inspected source
> dd575b67c82c377bd17c34fb3d14366277d2ac62: 85.028 kB; Blind Hunter floor
> min(floor(sqrt(85.028) + 1), 10) = 10. Three independent context-free reviewers
> ran at the parent model capability. Edge Case Hunter returned no findings.
> Verification Gap returned no gaps after tracing ConsumerProjectionTests, ordinary
> InfrastructureGovernance validation and Quality's existing invocation. The diff
> also included independently owned pushall and Story 16.1 commits; inclusion does
> not transfer their ownership to this continuation. The human explicitly allowed
> continuation while preserving those changes.
>
> Every Blind Hunter finding was checked separately:
>
> - BH-R1 — high / defer: ordinary validation at dd575b67c82c377bd17c34fb3d14366277d2ac62 reproduces the owner-pin refusal: Platform 9e01ffacc45cb6a5ee12853d44f4b7f6e1f4084c differs from this precursor's a8e6276b512186b1e9e35160b8c150a50a17f789 seal. This external selection movement postdates the precursor. Renewed tuple review and a separately authorized successor are required; no seal is refreshed here. A new deferred entry records the latest subsequent movement too.
> - BH-R2 — medium / patch: the handoff and release ledger lacked a later ancestry observation of the precursor merge. Append that observation and the failed current gate to both records, retaining every earlier dated unpushed/unlanded observation. Ancestry proves inclusion; it supplies no protected-review, hosted-PR or successful-activation receipt.
> - BH-R3 — low / reject: the suggested final-annex checksum would edit this spec and create another local evidence identity without establishing hosted authority. The existing archive/annex already disclaim that authority. Fresh strict verification below checks the committed delivery range independently; no new evidence archive is introduced.
> - BH-R4 — medium / reject outside intent: Story 16.1 lacks a File List; its legacy validator command reproduces that failure. The user explicitly requested preservation of that independently owned spec. This review neither repairs it nor adds its paths to 15.5 ownership.
> - BH-R5 — medium / reject outside intent: Story 16.1 omits --candidate and therefore does not request strict attribution, as the validator reference confirms. Correcting the independently owned spec is excluded by the preservation instruction.
> - BH-R6 — low / reject outside intent: Story 16.1's first execution bullet omits its frozen human decision's current-selection comparison. That explicit decision remains authoritative. Aligning its task text would edit the preserved spec.
> - BH-R7 — false: Story 16.1 explicitly distinguishes the Quality-tested tuple SHA from the later record commit and requires release comparison with that tested tuple. No record descendant is claimed to have been tested merely because it records a result; no immutability exception is introduced.
> - BH-R8 — medium / reject outside intent: Story 16.1 names two commit paths in its frozen approach and three in its later task list. Reconciling its authorized scope belongs to its owner; this run preserves that spec.
> - BH-R9 — low / reject outside intent: Story 16.1 uses both overall-passing-run and individual-required-step wording; its frozen rule requires individual-step inspection, and no tuple record exists. Clarifying its independently owned plan would edit a preserved spec rather than repair this precursor.
> - BH-R10 — medium / reject outside intent: Story 16.1's planned record lacks an explicit run-attempt/job binding, which matters across reruns. No tuple record exists yet. That future requirement belongs to the preserved spec's owner; this run records its own hosted observation with attempt and job identities below.
>
> ## Resumed verification and external landing — 2026-10-30
>
> Superseded in part on 2026-10-31: the round-3 review resolution below corrects
> this section's delivery, hosted, nested-catalog, Parties and receipt statements.
>
> Local main at dd575b67c82c377bd17c34fb3d14366277d2ac62 includes merge
> 92eff2e7b1b0f53631c53fa8284b466e202ae921 and precursor delivery commits
> f75d774d281aa6d4764d9576597ff98ecfbaa3a7 and
> e65502da0b755e2299a32fe6c112cdb9fddff0b2. Earlier non-landing observations
> remain dated history. Inclusion supplies no independent owner approval.
> This resumed run performs no Git mutation or remote write.
>
> | Lane | Required command | Local result | Blocker timing | Fallback evidence | CI authority |
> | --- | --- | --- | --- | --- | --- |
> | Projection regressions | `python3 -m unittest tests.eng.test_dependency_graph.ConsumerProjectionTests tests.eng.test_dependency_graph.QualityCatalogPreparationWorkflowTests tests.eng.test_dependency_graph.ApprovedProjectionExpectationTests` | Passed: 33 run, zero failures/skips, 14.751s, at dd575b67c82c377bd17c34fb3d14366277d2ac62 | None | None needed | Local fixture evidence only |
> | Compatibility policy | `python3 -m unittest tests.eng.test_pack_release_packages tests.eng.test_release_prepublish` | Passed: 60 run, zero failures/skips, 1.830s, at the same source | None | None needed | Local regression evidence only |
> | Global integrity | `python3 eng/validate-story-artifacts.py` | Passed, exit 0 before record updates; final rerun follows below | None | None needed | Local artifact evidence only |
> | Strict ownership | `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate dd575b67c82c377bd17c34fb3d14366277d2ac62 --unrelated references/Hexalith.Platform --reason 'User authorized preserving the existing Platform workspace changes while continuing Story 15.5.'` | Passed, exit 0; both 15.5 delivery commits owned; interleaved commits unrelated | None | None needed | No semantic or approval authority |
> | Committed source | `python3 eng/dependency_graph.py --root . validate --commit dd575b67c82c377bd17c34fb3d14366277d2ac62` | Failed, exit 1 | Collection, before semantics: selected Platform 9e01ffacc45cb6a5ee12853d44f4b7f6e1f4084c, `consumer source projection owner pin changed` | Raw diagnostic is not a passing substitute | No hosted acceptance inferred |
> | Actual-parent transition | `python3 eng/dependency_graph.py --root . diff --event push --event-base 2255fb8a7fc135a04769c7b9df0f14de3796fb19 --candidate dd575b67c82c377bd17c34fb3d14366277d2ac62` | Failed, exit 1 | Base collection: Platform 8ff6db8feb5b3165bdaaf90899778199823bc59e, same owner-pin refusal | No candidate-policy override or self-comparison | Local parent/candidate reproduction only |
>
> Raw inspection reuses the tracked diagnostic in the qualification record with
> source dd575b67c82c377bd17c34fb3d14366277d2ac62, authorized-root example
> b1d89648ae6feed1c89e48c265de013e1507fa97 and parent
> 2255fb8a7fc135a04769c7b9df0f14de3796fb19. It reports metadata only, never
> authorization. The two helper hashes and consumer-configuration seal match the
> policy, but all 17 Platform gitlinks have changed from the a8e owner. A three-scalar
> preview was prepared in scratch only; it is not applied or accepted.
>
> Hosted observation at 2026-10-30 17:17–17:19 UTC: Quality
> [41097179475](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41097179475)
> on dd575b67c82c377bd17c34fb3d14366277d2ac62 is push attempt 1, in_progress,
> with no conclusion. Attempt-specific job 124205767715 has catalog preparation
> and all four Gate 2c steps pending; epic9-live-acceptance job 124205767773 is
> also in_progress. Read with `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/41097179475`
> and `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/41097179475/attempts/1/jobs --paginate`.
> These timestamped observations claim no later result or successful runtime gate.
>
> ### Subsequent external nine-selector advance
>
> Before these append-only notes were written, external commit
> f69562a2a1b0f11295278c4e715bbf7ecf2999f7 advanced all nine root gitlinks.
> It is preserved, and no dd575 result is relabeled as verification of that tuple.
> The exact selected Platform is now eba576951e61e9763341463516247dcbf8fc0b90,
> root Builds 1160a3a7ddc0f4c6927456b5735a2963261016a0, and Parties
> 8b0e23e437296691d0233fe86afc765063f9fef5. The prior three-scalar preview is
> therefore stale even as a proposal; it must not be applied to this new tuple.
>
> `python3 eng/dependency_graph.py --root . validate --commit f69562a2a1b0f11295278c4e715bbf7ecf2999f7`
> exits 1 at the unchanged projection owner-pin guard, before semantics. The raw
> diagnostic exits 0 as a metadata reporter: root selector digest
> 43ac5d825fb2b2d8fdb5cf74d3c4f47ad5d0db9c3711f7018900a85832bab747,
> Platform inventory digest 2bec644d9c20bcb8bbb68bbac9a61c191e05f9363123c6e90eb11d41ca0e6c69,
> and unchanged helper hashes. The new Platform selects nested Builds
> cc0db51b800be1d0d5badc3780395cfb5953d0f5; that object and the parent's nested
> 69701dfcf54cb9c69fc6cb0c51b031af8d218142 are absent in the inspected local
> Builds store (`fatal: not a tree object`). The old 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9
> object is now available there after the external dependency advance; its catalog
> hash still matches fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10.
> No fetch or nested-submodule initialization was performed by this run.
>
> The existing Parties `assert_no_inline_versions` predicate, invoked with the
> unchanged policy's selected profile/extensions/limits against exact committed
> 8b0e23e437296691d0233fe86afc765063f9fef5, independently rejects its root
> Directory.Packages.props: `must inherit every package version from the pinned
> Builds catalog`. This root refusal masks, rather than replaces, DW-1988's
> retained-file refusal: the identical retained blob is still present at
> 8b0e23e437296691d0233fe86afc765063f9fef5 and is rejected too (corrected
> 2026-10-31; see the round-3 resolution below).
> Neither reports that ordinary validation passed the Platform guard or that a full
> candidate graph was accepted. Earlier manual predicate probes failed on incorrect
> call arguments/policy lookup before evaluation; only the corrected existing
> predicate supplies this refusal evidence.
>
> Source/ancestry renewal must cover all nine new selectors and changed Builds.Tooling,
> exact current/parent catalogs and Parties owner content. The frozen preservation
> constraints do not authorize silently adopting that tuple, changing a dependency
> or weakening an owner guard. No current infrastructure, ApiCompat or hosted-CI
> success is claimed. All original baselines, historical failures, independent
> approvals, Story 16.1 and sprint status are preserved. This continuation remains
> in-review; the workflow's done/commit step is not reached while required gates fail.
> Commands, raw diagnostics and the stale unapplied preview remain local in
> `/tmp/fc-15-5-resume-review-dqivd22x/`; no evidence packet is committed.
>
>
> ### Final resumed checks
>
> The current Parties root refusal is the local Contracts.UI fallback ItemGroup:
> _PartiesContractsUiCatalogVersion plus a conditional PackageVersion for
> Hexalith.FrontComposer.Contracts.UI. The guard deliberately rejects any locally
> declared PackageVersion, including this conditional family-version fallback.
> An upstream repair must confirm the exact selected catalog supplies that package,
> remove the local fallback through the owning repository, address any further
> tracked-version refusals — including DW-1988's retained
> `_bmad-output/implementation-artifacts/tests/five-reconciliation-and-migration-2026-10-28/retained-source-mapping/pinned-tree/Props/Directory.Packages.props` —
> and separately authorize the resulting root selection.
> No scanner exemption or semantic-profile relaxation is proposed.
>
> After all resumed append-only updates:
>
> - `python3 eng/validate-story-artifacts.py` — exit 0.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate f69562a2a1b0f11295278c4e715bbf7ecf2999f7` — exit 0, both 15.5 delivery commits owned; external selector/skill/Story 16.1 commits remain unrelated; four owned unstaged documentation paths, no staged/untracked/unresolved paths.
> - `git diff --check` — exit 0.
> - SHA-256 comparisons with the pre-review snapshot confirm Story 16.1 and sprint-status are byte-identical. Policy is unchanged; the four updated documents preserve their entire pre-review content as a prefix and retain CRLF. External dependency commits are preserved rather than included in this run's changes.
>
> This run leaves four append-only documentation edits for review. No commit is
> created because required candidate/governance prerequisites remain failed and
> this spec must not be promoted to done. Completing the successor requires a
> human amendment permitting renewed current-tuple qualification and the necessary
> Parties content/dependency-selection repair; the preservation constraints and
> all independent approvals otherwise remain in force.
>
> ## Code review round 3 — 2026-10-30
>
> Follow-up review of the fix delta dd575b67c82c377bd17c34fb3d14366277d2ac62..e07e2f42605ffde307606f4ee027c382ef1e8aa4
> (25.051 kB; Blind Hunter floor min(floor(sqrt(25.051) + 1), 10) = 6). Four
> independent reviewers ran at the parent model capability: Blind Hunter, Edge
> Case Hunter, Verification Gap and Acceptance Auditor. Every finding was
> re-verified against the repository, hosted runs and the retained /tmp receipts
> before triage.
>
> ### Review Findings
>
> The seven `[Review][Patch]` items are resolved by the round-3 review resolution
> (2026-10-31) below.
>
> - [x] [Review][Patch] Record the precursor's direct-merge landing as unreviewed [spec-15-5-prepare-the-inactive-policy-precursor.md:381] — human decision 2026-10-30: state the frozen-intent deviation; the landed policy is unreviewed and must not serve as a reviewed prior policy for activation; owner acceptance stays a separate open item. 92eff2e7b1b0f53631c53fa8284b466e202ae921 (`build: merge fix/story-15-5-policy-precursor into main`) is on origin/main; `gh pr list --repo Hexalith/Hexalith.FrontComposer --head fix/story-15-5-policy-precursor --state all` returns none; candidate validation was failing when it merged. The frozen intent requires a draft precursor PR for owner review, forbids merging or bypassing protection, and needs a later real event after the reviewed precursor lands. The records call this an external landing / ancestry observation without recording the deviation or whether the owner's direct merge counts as owner review. The f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy is now main's committed policy.
> - [x] [Review][Patch] Records are stale at their own delivery commit [spec-15-5-prepare-the-inactive-policy-precursor.md:419] — they state no Git mutation, no commit and no push/remote write (this record, the handoff and the release ledger) and name Platform eba576951e61e9763341463516247dcbf8fc0b90 as the current selection, but e07e2f42605ffde307606f4ee027c382ef1e8aa4 delivers them to origin/main and selects Platform a185bfaa5541f8de675fb82e4f553e1e49931201; `python3 eng/dependency_graph.py --root . validate --commit e07e2f42605ffde307606f4ee027c382ef1e8aa4` refuses that owner pin. Append a dated delivery observation to this record, the handoff and the release ledger.
> - [x] [Review][Patch] DW-1988's retained-file refusal is still current, not historical [spec-15-5-prepare-the-inactive-policy-precursor.md:439] — retained-source-mapping/pinned-tree/Props/Directory.Packages.props blob dae4eaa21e728002a0304104327e5f4de8fff7c3 (SHA-256 48b3abca2eb67bc09bde33f3f0203e10fbca810614d0582852be4ab54294dc9d, 307 PackageVersion rows) is byte-identical at selected Parties 8b0e23e437296691d0233fe86afc765063f9fef5. `assert_no_inline_versions` raises on the first rejected file and the root Directory.Packages.props sorts first, masking it. Correct the historical wording in all four records and name the retained file in the repair plan.
> - [x] [Review][Patch] Resumed receipts are /tmp-only and several new results lack exact commands [spec-15-5-prepare-the-inactive-policy-precursor.md:426] — the f69562a2 raw-diagnostic parameters, the corrected Parties predicate invocation, the nested Builds `fatal: not a tree object` probe and the stale three-scalar preview exist only in /tmp/fc-15-5-resume-review-dqivd22x/, regressing accepted patches BH-1/BH-2. Archive them persistently with a checksum and member manifest, and record the exact invocations.
> - [x] [Review][Patch] Intent-required lanes are missing from the resumed lane table [spec-15-5-prepare-the-inactive-policy-precursor.md:390] — no row, result or blocker for clean InfrastructureGovernance/CiGovernance, the actual-parent diff of the current tuple or acquire-catalogs; only validate ran for f69562a2a1b0f11295278c4e715bbf7ecf2999f7. Run them at the current committed source and record exact results or blockers.
> - [x] [Review][Patch] Hosted Quality observation superseded before delivery [spec-15-5-prepare-the-inactive-policy-precursor.md:407] — run 41097179475 failed "Prepare exact governance catalog objects" at 17:19:14Z, skipped every Gate 2b–4a step and ended cancelled at 17:20:39Z, before e07e2f42 was committed (17:27:48Z); f69562a2's Quality 41097863471 and CI 41097864370 also ended cancelled. Append the final hosted state.
> - [x] [Review][Patch] New deferred block has no section heading [deferred-work.md:11066] — it follows DW-1988 directly without a `## Deferred from:` heading, so the sweep migration's section context attributes it to the 2026-10-29 full-history review. Insert a dated heading above it. (The block stays visible as its own legacy item: the bmad-loop parser ends DW entries at a flat block.)
> - [x] [Review][Defer] Story-labelled delivery commit carries an unowned Platform gitlink [commit e07e2f42605ffde307606f4ee027c382ef1e8aa4] — deferred (human decision 2026-10-30): pushed history cannot be rewritten and the validator has no per-commit exception outside Story 13.7; an authorized exception needs its own guard-change story. e07e2f42605ffde307606f4ee027c382ef1e8aa4 (`fix: story 15.5`, on origin/main) also moves references/Hexalith.Platform eba576951e61e9763341463516247dcbf8fc0b90 → a185bfaa5541f8de675fb82e4f553e1e49931201. `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate e07e2f42605ffde307606f4ee027c382ef1e8aa4` exits 1: `interleaved story commit ... touches unowned paths: references/Hexalith.Platform`. `--unrelated` does not suppress it, and the historical-owned recovery is hardcoded to two Story 13.7 commits. Strict attribution therefore fails for every candidate at or after e07e2f42; the recorded exit-0 strict check ran at f69562a2a1b0f11295278c4e715bbf7ecf2999f7 and does not cover the delivered commit.
> - [x] [Review][Defer] Nine selector bumps have no executed Gate 2b–4a evidence [references/* at f69562a2a1b0f11295278c4e715bbf7ecf2999f7 and e07e2f42605ffde307606f4ee027c382ef1e8aa4] — deferred: pre-existing/external; Quality's catalog preparation fails first on the owner-pin guard, so Gate 2c provider verification, Gate 3a and Gate 4 ApiCompat are skipped for the bumped tuple. Closing it needs separately authorized seal renewal or gate reordering.
> - [x] [Review][Defer] Story 16.1 findings BH-R4–BH-R10 were rejected without a ledger pointer [spec-15-5-prepare-the-inactive-policy-precursor.md:373] — deferred: their fixes belong to the independently owned, in-progress Story 16.1 spec, which still has no File List; recorded for its owner.
>
> #### Rejected
>
> - Landing commit 92eff2e7 broke main's ordinary validation — false: pre-merge main 0873b5fdd9bcba876638a1dd198b616358023102 already fails `validate` on the same Platform deee5d2f8633ea77527c3151f52a56bf4f2656e4 under the old seal. The governing-policy concern is carried by the merge decision above.
> - BH-R3's rejection rationale contradicts this run's spec edits; the final-results annex lacks a tracked checksum — low, carried: repeats round-2 rejected BH-R3.
> - No authorization path for acquiring the missing nested Builds catalogs — false: the deferred entry conditions acquisition on permitted metadata, and the exact authorized fetch form is tracked in this record's catalog-acquisition section.
> - `review_loop_iteration` stays 0 after a resumed review — false: bmad-build step-04 increments it only before intent_gap/bad_spec loopbacks, not for code-review rounds.
>
>
> ## Round-3 review resolution — 2026-10-31
>
> This continuation resolves the seven round-3 `[Review][Patch]` items above.
> Starting HEAD and origin/main are 188d8b733090a83108bd006aaa9fa71cd9a5a2d8,
> actual parent a55960f5441239410107bda3d547b381fdfa6f3a. Every lane ran from an
> isolated clean clone of that HEAD with standalone clones of only the nine
> root-declared dependencies at its committed gitlinks; no nested repository was
> initialized. Earlier dated observations stay as written apart from the two
> DW-1988 wording corrections named below.
>
> ### Unreviewed direct-merge landing
>
> The precursor deviated from its frozen intent. That intent required a draft
> precursor PR for owner review once candidate validation passed, and forbade
> merging or bypassing protection. Instead, branch `fix/story-15-5-policy-precursor`
> landed on main through direct merge commit
> 92eff2e7b1b0f53631c53fa8284b466e202ae921 (`build: merge
> fix/story-15-5-policy-precursor into main`, 2026-10-30T15:34:17Z), while ordinary
> candidate validation was failing. At 2026-10-31T16:03:01Z, and again in the
> archived receipts at 16:03:31–16:03:32Z,
> `gh pr list --repo Hexalith/Hexalith.FrontComposer --head fix/story-15-5-policy-precursor --state all --json number,state,title`
> returns `[]` and `gh api repos/Hexalith/Hexalith.FrontComposer/commits/92eff2e7b1b0f53631c53fa8284b466e202ae921/pulls --jq length`
> returns `0`: no PR ever carried the precursor.
>
> Per the 2026-10-30 human decision, the landed f75d774d281aa6d4764d9576597ff98ecfbaa3a7
> policy is unreviewed. It must not serve as a reviewed prior policy for any
> activation event, and the direct merge is not recorded as owner review. Owner
> acceptance of that policy remains a separate open item. Later policy commits
> (3725144b19cf3453fe1f607f9711c1d33743cc60 through
> 126c43f670cfa3a36f31e9281271f54d8779b322) have since replaced the f75 projection
> row. Their review status belongs to their own records; this record grants them
> nothing.
>
> ### Delivery observation for the resumed records
>
> The 2026-10-30 resumed records were stale at their own delivery commit. They state
> that the resumed run made no Git mutation, commit or remote write, and they name
> Platform eba576951e61e9763341463516247dcbf8fc0b90 as the current selection. Commit
> e07e2f42605ffde307606f4ee027c382ef1e8aa4 (`fix: story 15.5`,
> 2026-10-30T17:27:48Z, parent f69562a2a1b0f11295278c4e715bbf7ecf2999f7) then
> delivered this record, the handoff, the release ledger and the deferred ledger to
> origin/main. The same commit moved references/Hexalith.Platform to
> a185bfaa5541f8de675fb82e4f553e1e49931201; its strict-attribution consequence stays
> deferred as recorded above.
>
> `python3 eng/dependency_graph.py --root . validate --commit e07e2f42605ffde307606f4ee027c382ef1e8aa4`
> exits 1: `github.com/hexalith/hexalith.platform@a185bfaa5541f8de675fb82e4f553e1e49931201: consumer source projection owner pin changed`.
> Hosted, both attempt 1:
>
> - [CI 41099330117](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41099330117) — completed/failure. Dependency-governance job 124216571609 failed "Collect exact graph diff and affected-module proof" at 17:39:59Z.
> - [Quality 41099329667](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41099329667) — completed/cancelled at 17:59:56Z. Build-and-test job 124214027080 failed "Prepare exact governance catalog objects" at 17:40:37Z; Gate 1, 2 and 2a passed, every Gate 2b–4a step was skipped.
>
> ### Final hosted state of the superseded observations
>
> The 17:17–17:19 UTC in-progress observation above was superseded before delivery:
>
> - [Quality 41097179475](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41097179475) (dd575b67c82c377bd17c34fb3d14366277d2ac62, push, attempt 1) — build-and-test job 124205767715 failed "Prepare exact governance catalog objects" at 17:19:14Z and skipped every Gate 2b–4a step, including all Gate 2c steps; the run ended completed/cancelled at 17:20:39Z, before e07e2f42 was committed.
> - [Quality 41097863471](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41097863471) (f69562a2a1b0f11295278c4e715bbf7ecf2999f7, attempt 1) — build-and-test job 124208616695 failed the same step at 17:27:10Z, skipping Gate 2b–4a; completed/cancelled at 17:31:25Z.
> - [CI 41097864370](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41097864370) (same source, attempt 1) — all four jobs, including dependency-governance 124213535116, were cancelled at 17:30:25Z; completed/cancelled at 17:30:27Z.
>
> None of these runs supplies a governance verdict for its source.
>
> ### DW-1988 correction
>
> The 2026-10-30 records called DW-1988's retained-file refusal historical at
> Parties 8b0e23e437296691d0233fe86afc765063f9fef5. That was wrong. The retained
> `_bmad-output/implementation-artifacts/tests/five-reconciliation-and-migration-2026-10-28/retained-source-mapping/pinned-tree/Props/Directory.Packages.props`
> is still there as blob dae4eaa21e728002a0304104327e5f4de8fff7c3 (SHA-256
> `48b3abca2eb67bc09bde33f3f0203e10fbca810614d0582852be4ab54294dc9d`, 307
> PackageVersion rows). `assert_no_inline_versions` raises on the first rejected
> tracked file, and the root Directory.Packages.props sorts first, so the root
> refusal masked it. The archived `round3-resolution-20261031/parties-predicate.py`
> runs the unchanged predicate twice. First it runs once over every tracked file,
> exactly as validation does. Then it runs once per tracked file, with the file
> listing narrowed to that path, so every rule applies and no earlier file masks a
> later one. Run from the clean clone's root:
>
> - `python3 parties-predicate.py e07e2f42605ffde307606f4ee027c382ef1e8aa4 e2528a5d5853641f2b38e5e2e34bb02c0cc4be23 8b0e23e437296691d0233fe86afc765063f9fef5` — exit 0 (diagnostic; receipt `parties-predicate-e07-policy-v2.log`). Under parties-catalog-v1 (.csproj/.props/.targets), e2528a5d's 48 tracked files reject only the retained file. 8b0e23e4's 50 files reject both the root file and the retained file.
> - `python3 parties-predicate.py 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 9e29b203e1c5af9d92ef8172a507843e6cb0e068` — exit 0 (`parties-predicate-head-policy-v2.log`); none of HEAD's selected Parties' 53 files is rejected.
> - The earlier `parties-predicate-*-policy.log` receipts came from a first script version. Its per-file list re-implemented only the ItemGroup/PackageVersion rule, so the v2 runs supersede them; they reported the same files.
>
> Upstream state since then: Parties d651173dc4b9b121217a28a97b3090ddf9e60960
> (`fix: inherit package versions from the shared catalog`, 2026-10-30T18:08:01Z)
> removed the root Contracts.UI fallback. It also renamed the retained file to
> `…/Directory.Packages.props.snapshot` with the same blob, which puts it outside
> the scanned extensions. FrontComposer fa30a34785b27a1a95903e35a7a1c1507426a5ab
> sealed Parties 6b8f0f8637c9a3bc7596794e2f819e5015e40e8e, a descendant of that
> fix. Ordinary validation at 126c43f670cfa3a36f31e9281271f54d8779b322 validates
> Parties 9e29b203e1c5af9d92ef8172a507843e6cb0e068 under parties-catalog-v1.
> Whether renaming the retained file's extension satisfies DW-1988 is for its
> owners to decide; this record does not close DW-1988. The four records
> are corrected in place here and in the deferred ledger, and by dated corrections
> in the handoff and release ledger.
>
> ### Persistent receipts and exact invocations
>
> The 2026-10-30 resume receipts and this resolution's receipts are archived
> outside temporary storage:
>
> - Archive: `/home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261031/round3-receipts.tar.gz`.
> - SHA-256: `55b4d00df5d68170868d60734d929bbc87cbb858387e22625733723eb45c24e0`.
> - 66 members plus `receipt-members.json`, which lists each member's byte count and SHA-256; every hash was verified against extracted bytes. `resume-review-20261030/` is a byte copy of `/tmp/fc-15-5-resume-review-dqivd22x/`. `round3-resolution-20261031/` holds `commands.jsonl` (argv, CWD, UTC start/end, exit), every lane log, the hosted-API and failed-step-log receipts, `run.py`, `parties-predicate.py`, `projection-field-drift.py` and `setup-clean-checkout.sh`.
> - Verify with `sha256sum <archive>`; list with `tar -tzf <archive>`; extract with `tar -xzf <archive> -C <existing-directory>`.
>
> Exact invocations of the 2026-10-30 resume results:
>
> - f69562a2 raw diagnostic: `python3 /tmp/fc-15-5-resume-review-dqivd22x/inspect-latest-source-tuple.py`, run from the workspace root `/home/administrator/projects/hexalith/frontcomposer`. That CWD is evident from the store paths in its log. The retained script fixes source f69562a2a1b0f11295278c4e715bbf7ecf2999f7, authorized-root example b1d89648ae6feed1c89e48c265de013e1507fa97 and base dd575b67c82c377bd17c34fb3d14366277d2ac62, and writes `source-tuple-latest.json`. The original argv was not logged; this invocation is reconstructed from the retained script and log. To rerun it, extract the archive and run `resume-review-20261030/inspect-latest-source-tuple.py` from a FrontComposer root whose root stores hold those revisions. First point its hard-coded `scratch` path at an existing directory.
> - Corrected Parties predicate: the 2026-10-30 invocation was not retained, only its JSON results. It is replaced by the archived `round3-resolution-20261031/parties-predicate.py` v2 runs above. They reproduce both earlier first refusals and add the per-file view. Run the extracted script by path, with the CWD set to a FrontComposer root (here the clean clone created by `setup-clean-checkout.sh`); its exact argv and CWD are in `commands.jsonl`.
> - Nested Builds probe: the 2026-10-30 `fatal: not a tree object` came from `git ls-tree <commit> -- Props/Directory.Packages.props` (`dependency_graph.read_blob`) in the workspace's references/Hexalith.Builds store, as logged in `inspect-latest-source-tuple.log`. Rerun on 2026-10-31 in the clean clone's Builds store, `git ls-tree cc0db51b800be1d0d5badc3780395cfb5953d0f5 -- Props/Directory.Packages.props` and the same for 69701dfcf54cb9c69fc6cb0c51b031af8d218142 each exit 0 with blob 52c61818bc0a0f62489cb8bf91de143d73a7d07e. Both commits are now on Builds origin/main. Their availability today is no evidence about the earlier observation time.
> - Stale three-scalar preview: `proposed-current-platform-reseal.diff` (owner 9e01ffacc45cb6a5ee12853d44f4b7f6e1f4084c) is archived as stale and was never applied.
>
> ### Intent-required lanes at the current committed source
>
> All commands ran from the clean clone's root, created by `setup-clean-checkout.sh`
> at the ephemeral session scratch path
> `/tmp/claude-1000/-home-administrator-projects-hexalith-frontcomposer/9ed344d0-14bf-42c2-b4db-4061a520f965/scratchpad/fc155/checkout`.
> The clone is clean in its working trees and gitlink selections, but not in its
> objects. `git clone --shared` borrows the original workspace's object stores
> through alternates. Those stores had fetched every root dependency's origin/main
> earlier that day, so the `acquire-catalogs` pass is not a cold-network
> acquisition claim. Global NuGet and npm caches are shared too.
>
> | Lane | Command | Result at 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 | Blocker |
> | --- | --- | --- | --- |
> | Ordinary committed source | `python3 eng/dependency_graph.py --root . validate --commit 188d8b733090a83108bd006aaa9fa71cd9a5a2d8` | Failed, exit 1 | Collection: `consumer projection root source selectors changed` |
> | Actual-parent transition | `python3 eng/dependency_graph.py --root . diff --event push --event-base a55960f5441239410107bda3d547b381fdfa6f3a --candidate 188d8b733090a83108bd006aaa9fa71cd9a5a2d8` | Failed, exit 1 | Same refusal; validation of base a55960f5 itself exits 1, so the diff stops before candidate semantics |
> | Exact catalog preparation | `python3 eng/dependency_graph.py --root . acquire-catalogs --event-base a55960f5441239410107bda3d547b381fdfa6f3a --candidate 188d8b733090a83108bd006aaa9fa71cd9a5a2d8` | Passed, exit 0; seven exact catalog commits prepared in the clone's root Builds store | None |
> | Clean infrastructure/CI governance | `npm ci --ignore-scripts --no-audit --no-fund` (exit 0, 352 packages); `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --nologo -m:1 -nodeReuse:false --disable-build-servers -p:NuGetAudit=false` (exit 0, zero warnings/errors); `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests` | Failed, exit 1: 109 total, 108 passed, one failed, zero skipped/errors | Sole failure `CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds`, on the same root-selector refusal |
>
> The blocker is external to this precursor. Ordinary validation passes, with
> eight Builds selectors validated, at 34d0afde14c43b6079208c47f95297d0cf99b51d
> and at the last policy seal, 126c43f670cfa3a36f31e9281271f54d8779b322. Commit
> a55960f5441239410107bda3d547b381fdfa6f3a (`fix(build): resolve reviewed workspace
> dependencies`, 2026-10-31T15:22:25Z) then moved root Builds
> a22b55f0a4f6d2aaa3a5ccc505896064ac595364 → bb1b71ebc2b966b50b974e624e55cf540ad8a29c.
> It also changed `Directory.Packages.props` and `deps.local.props`, and renewed
> no seal.
>
> A raw comparison against the Platform projection row (receipt
> `projection-field-drift.log`) shows three sealed fields drift at a55960f5 and
> HEAD. In `evaluate_consumer_projections` order they are `root_selectors_sha256`,
> `builds_commit` (still a22b55f0) and `consumer_configuration_sha256`. All three
> match at 126c43f6. Only the first refusal is reported because the evaluation
> stops there, so the renewal must cover all three fields.
>
> Hosted failed-step logs (receipts `hosted-log-failed-<run>.log`) show the same
> refusal:
>
> - CI [41214552453](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41214552453) (a55960f5) and [41215250922](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41215250922) (HEAD) failed dependency-governance with `consumer projection root source selectors changed`.
> - Quality [41215250572](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41215250572) (HEAD) failed "Gate 2b: Infrastructure governance and telemetry contracts" in job 124578671464 and skipped the remaining Gate 2b–4a steps. Its log reports one Shell.Tests error, `CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds`, with the same message.
> - Quality [41214551987](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41214551987) (a55960f5) has the same Gate 2b refusal and ended cancelled.
>
> Renewing those seals is its own seal transition and is not attempted here; a
> deferred entry records it. No current infrastructure, ApiCompat, hosted or
> activation success is claimed. This resolution grants no publication, owner,
> Fluent, Product, EventStore or GOV-1 approval. Story 16.1, every original
> baseline and every independent approval keep their recorded dispositions.
>
> ### Round-3 resolution checks
>
> Final run in the original workspace after every edit, including the review
> patches and the sprint-status synchronization:
>
> - `python3 eng/validate-story-artifacts.py` — exit 0, `Story artifact validation passed.`
> - `git diff --check` — exit 0. All five edited files remain CRLF-only.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 --unrelated references/Hexalith.Builds --unrelated references/Hexalith.EventStore --unrelated references/Hexalith.Memories --unrelated references/Hexalith.Parties --unrelated references/Hexalith.Platform --unrelated references/Hexalith.Tenants --reason 'User asked to fast-forward the root-declared submodule checkouts to origin/main before this run; no gitlink is committed.'` — exit 1. Four Story 15.5 commits are `interleaved`. e07e2f42605ffde307606f4ee027c382ef1e8aa4 carries the already-deferred unowned Platform gitlink. fc17308d969129edc461c451e16dedacf777b2b0 (`docs: record story 15.5 as in progress`) touches this spec and `sprint-status.yaml`. It was interleaved in the first run and became `owned` once the status sync added `sprint-status.yaml` to this File List. decbb195f1c010460530fde6b662a6118a83ee7c, eb1f0f7158b254dfacf460b2e30199ac8912944f and 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 deliver the sibling 4.7.2 spec and its review. The existing high deferral covers only e07e2f42. No deferral covered these sibling-spec interleavings, because the validator attributes by story ID rather than by spec; a new deferred entry records that. The six documented-unrelated dependency checkouts are reported as such.
>
>
> ## Review Triage Log — round-3 resolution, 2026-10-31
>
> The oneshot route ran Blind Hunter only; Edge Case Hunter and Verification Gap
> were skipped. One context-free reviewer at the parent model capability reviewed
> the changed worktree: 47.875 kB of diff, floor min(floor(sqrt(47.9) + 1), 10) = 7.
> It returned 14 findings, each checked against the code, receipts and Git history.
>
> - BH-31-1 — medium / patch: the reseal scope was understated. `projection-field-drift.log` shows that `root_selectors_sha256`, `builds_commit` and `consumer_configuration_sha256` all drift at a55960f5 and HEAD and all match at 126c43f6; `evaluate_consumer_projections` reports only the first. All four records now name the three fields.
> - BH-31-2 — false / low / reject: the requested DW id, owner and completion criteria for the new high entry are false findings. The workflow prescribes the flat `source_spec`/`summary`/`evidence` defer format, and the sweep migration assigns DW coordinates. The malformed `validate --commit` command was real (low) and is patched to `--commit <sha>`. A cross-link inside DW-1988 is rejected (low): it would rewrite an old entry, and the new entry already names DW-1988.
> - BH-31-3 — low / reject: the resumed deferred entry's nested-catalog, Parties and tuple statements were true when observed. Only its DW-1988 sentence was wrong when written, and that sentence is corrected. The sweep re-verifies entries against current code, and the new entries record the overtaken state.
> - BH-31-4 — low / patch: added a superseded-in-part pointer at the top of the resumed section and a resolution pointer under the round-3 findings.
> - BH-31-5 — low / patch: the landing check now cites both the manual observation (16:03:01Z) and the archived receipts (16:03:31–16:03:32Z).
> - BH-31-6 — low / patch: "eight selectors" now reads "eight Builds selectors validated". `selectors_validated` counts Builds-selector edges, not the nine depth-1 root selectors.
> - BH-31-7 — medium / patch + defer: fc17308d is now described correctly (this spec plus `sprint-status.yaml`). The claim that the existing deferral covered sibling commits is withdrawn, and a new deferred entry records sibling-spec strict attribution.
> - BH-31-8 — medium / patch: v1's per-file list re-implemented one rule. v2 runs the unchanged predicate once per tracked file and reproduces the same results; its receipts supersede v1's.
> - BH-31-9 — low / patch: the hosted cause was correct but uncited. Archived failed-step logs show the same message; HEAD's Gate 2b reports one Shell.Tests error.
> - BH-31-10 — medium / patch: the record now says the `--shared` clone borrows the original object stores (fetched that day), so `acquire-catalogs` is not a cold-network claim. It also records the ephemeral clone path and the shared NuGet/npm caches.
> - BH-31-11 — low / patch: the fast-forwarded checkout SHAs are recorded. The delivery stages only File List paths, so no gitlink move is committed.
> - BH-31-12 — medium / defer: owner acceptance of the unreviewed precursor policy, and which policy may serve as the reviewed prior for activation, are now a deferred entry. Settling them needs the owner/protection process.
> - BH-31-13 — low / patch at finalize: this spec moves to `done`, because its bounded patches are resolved and its remaining blockers are external and deferred. Sprint-status gets a dated comment replacing the now-false seven-open-patches reason.
> - BH-31-14 — low / patch: the record now gives the archived member paths and the CWD for both diagnostics; "closed" is corrected to "resolves" in the handoff.
>
> The 2026-10-30 note that the done step is not reached while required gates fail
> applied to that run's own candidate gates. The precursor proposal has since been
> overtaken: it landed unreviewed and was re-sealed by later commits. The gates
> that still fail belong to the external a55960f5 seal gap. Story 15.5 stays open.
>
>
> ## Human amendment — 2026-10-31
>
> The 2026-10-30 resumed section says this spec "must not be promoted to done" and
> that completing the successor requires a human amendment. The round-3 resolution
> promoted it to `done` without one. In the
> [code review recorded in the qualification record](spec-15-5-qualify-the-governance-transition.md#code-review--2026-10-31),
> the human decision of 2026-10-31 keeps this spec `done`. This amendment
> supersedes the 2026-10-30 condition.
>
> `done` here means only that the bounded record work is closed. It does not review
> or accept the f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy, does not close owner
> acceptance, and grants no publication, activation, owner, Fluent, Product,
> EventStore or GOV-1 approval. The frozen-intent deviation recorded above stands.
> The open items stay with three round-3 deferrals: owner acceptance and the
> reviewed prior policy, DW-1988's closure, and sibling-spec strict attribution.
>
> The a55960f5 seal gap named above was already closed when the round-3 resolution
> landed: bf87ab6224979d7ba8a297b23365ec99db861cbf renewed all three sealed fields,
> and ordinary validation passes at 6811bfd6ca47e3272c692288503c68552040df4c. The
> deferred and release ledgers carry that correction. Story 15.5 stays open.

### spec-15-5-qualify-the-governance-transition.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-qualify-the-governance-transition.md)

> title: 'Story 15.5: Qualify the Governance Transition'
> type: 'chore'
> created: '2026-10-30'
> status: 'done'
> route: 'oneshot'
> story_id: '15.5'
> story_key: '15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline'
> baseline_commit: 'e7e892b6ed584501f6dd18e11acd299948c0113f'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md'
>
>
> <frozen-after-approval reason="user-authorized continuation of the existing governed transition and clean-environment qualification; no new policy authority inferred">
>
> ## Intent
>
> Continue the completed bounded repair by establishing the exact authorized source tuple under AD-12/AD-12a and qualifying current governance in a clean environment. Reconcile only through the existing prior-base policy workflow; preserve catalog authority, dependency selections, validation guards, Git history, original baselines, unrelated changes and the prohibition on nested-submodule initialization. Run focused regressions, ordinary committed-source graph validation, actual-base dependency diff, infrastructure/CI governance, clean-consumer checks and the unchanged seven-library ApiCompat lane. Record exact source coordinates, commands, results and blockers in this continuation and append to the repair, activation handoff, release ledger and deferred ledger. Keep concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c's strict attribution failure explicit. Create a PR for hosted verification only after the relevant local gates pass; hosted success never supplies independent approval or closes Story 15.5 prematurely.
>
> </frozen-after-approval>
>
> ## Implementation Notes
>
> - Initial HEAD and remote main were f3fef9f2dad49638521d7bc2fd3bf43c8056b516. Read-only hosted inspection preceded all edits. Quality 41019771520 attempt 1 failed catalog preparation because its actual base selected unavailable Platform a1965486cbcb23aa1693f4e7dc9bd4f21bbbc574; Gate 2b and Gate 4 were skipped. CI 41019771901 attempt 1 passed the reusable build/test job but failed dependency-governance exact-object acquisition for the same unavailable revision.
> - The original workspace had an unrelated dirty Platform checkout at a8e6276b512186b1e9e35160b8c150a50a17f789. During read-only investigation an external commit e7e892b6ed584501f6dd18e11acd299948c0113f landed locally and remotely, recording that pointer. This task did not create or push that commit. Qualification is pinned to it and uses its actual parent f3fef9f2dad49638521d7bc2fd3bf43c8056b516. Original story baselines remain unchanged.
> - Scratch directory: `/tmp/fc-15-5-governance-20261030-zqwjdxk5/`. A detached clean worktree at `checkout/` has independent local clones of only root-declared dependencies, checked out at committed gitlinks. No ignored npm folders, original build products or nested initialized repositories were copied. Commands and results are logged by `run.py` to `commands.jsonl` and named logs.
> - AD-12 requires one event-base policy for both graphs. AD-12a seals the owner, every root selector, consumer configuration and actual root Builds source. The active policy is unchanged. An inactive correction cannot authorize its own event, and a scratch descendant cannot substitute for a landed remote base. Current source authority is investigated as exact committed data, not established by rehashing it.
> - Intent gaps: none for evidence gathering and preservation. The blocked policy activation requires owner action before the requested passing transition can exist. No authority to bypass that prerequisite is inferred. Footprint: five documentation files; no source, policy, catalog, dependency, guard, workflow, API or runtime changes.
> - Sprint Story 15.5 and REL-BASE-1 remain at review; monotonic status synchronization makes no tracking edit.
>
> ## File List
>
> - `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
> - `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
> - `_bmad-output/implementation-artifacts/deferred-work.md`
>
>
> ## Source authority and transition disposition — 2026-10-30
>
> The exact authorized tuple comes from the committed active policy, not from a
> newly calculated candidate seal. Both e7e892b6ed584501f6dd18e11acd299948c0113f
> and its actual parent f3fef9f2dad49638521d7bc2fd3bf43c8056b516 contain identical
> policy bytes: SHA-256 `e9ad463b10e144c9117378c92f518306e914680e6ac9a2cc2542a9e8a07b5bd6`.
> The [approved root-fallback record](spec-13-6-repair-root-catalog-fallback.md)
> records that tuple's implementation f54ce542db8675d685c50408b390158152283106
> and later activation e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e. Recomputing the
> latter's exact committed root selectors reproduces the active seal. That history
> authorizes its recorded context; it does not authorize later selections.
>
> | Coordinate | Authorized by the active policy | Selected at qualification source e7e892b6ed584501f6dd18e11acd299948c0113f |
> | --- | --- | --- |
> | Platform owner | `b742b1b7a496ac72d6961ca6db5213d3df42d234` | `a8e6276b512186b1e9e35160b8c150a50a17f789` |
> | Root Builds | `81225bcb6151c38ae891abd9110af17385e1b3b9` | `0b17f8022cdc23b8b242b000f5b2aa15580184ac` |
> | Root selector SHA-256 | `ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef` | `b6534b18c7f4462366def97b1a0e5e79d1224e17c3543833de3042895dc4a40d` |
> | Platform raw inventory SHA-256 | `7f4753f5bd787b2948eafb6da1b28b103246f3022b57710129cc61b714a58a29` | `2145b99e0580abdb05a812dc81ea009b4364d12990fe176a6d0dc5988efccedb` |
> | Consumer configuration SHA-256 | `f5186d1b483c33e065ac542374a4b90c0da8257782ebc871d29aaf0ef3613762` | Identical |
> | Platform .gitmodules SHA-256 | `6da4f5297d79bfa54afcb8daacda70670af11868ba1738cc185f584db8eb6ab7` | Identical |
> | DaprSelfHostedMtls.cs SHA-256 | `703072feb8b609c2661a1c7eaa955fbd2c9d838402520b4fc425bda2000ba1a8` | Identical |
> | DaprSelfHostedMtlsSubscriber.cs SHA-256 | `55c280284d0a305b1d6b6667f31362b7c4e4a3cf39890b6175d913cd762bb9c6` | Identical |
>
> The consumer remains `github.com/hexalith/hexalith.frontcomposer`, project
> `src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj`.
> `HexalithPlatformRoot` binds exactly the two source files above, linked as
> `Platform/DaprSelfHostedMtls.cs` and `Platform/DaprSelfHostedMtlsSubscriber.cs`.
> Root Builds supplies `src/libraries/Hexalith.Builds.Tooling/Hexalith.Builds.Tooling.csproj`.
> Both Platform inventories have 17 mappings and the same seven inventory-only
> identities: Agents, Chatbot, Conversations, Folders, Projects, Timesheets and
> Works. They remain untrusted and uninitialized. Unchanged source-file hashes do
> not authorize a different owner inventory or tooling revision.
>
> Every root selector is part of the seal, including evidence-only dependencies:
>
> | Root path | Authorized tuple (actual activation e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e) | Current committed tuple |
> | --- | --- | --- |
> | `references/Hexalith.AI.Tools` | `3f194e17174994d308ec84af9ee2b5aa68674d0d` | `70dbf73e80787299c832d30d911b16b105ab194d` |
> | `references/Hexalith.Builds` | `81225bcb6151c38ae891abd9110af17385e1b3b9` | `0b17f8022cdc23b8b242b000f5b2aa15580184ac` |
> | `references/Hexalith.Commons` | `3edfbdafc7d4fa915286dce8a37dc4cc7c06085a` | `3edfbdafc7d4fa915286dce8a37dc4cc7c06085a` |
> | `references/Hexalith.EventStore` | `36c78f3435d2d492a73f1b0707cf865c8735d740` | `7b1df62102efb19da03553a890c62eb5ad6aeafe` |
> | `references/Hexalith.Memories` | `72c36c7113c750c8b809f9d72b945a2a8c2d4555` | `9ea24458f949589bb8e59f9334161009487509d1` |
> | `references/Hexalith.Parties` | `492a8cc1417c625cdfb7fd4c946686ef88adab9d` | `e2528a5d5853641f2b38e5e2e34bb02c0cc4be23` |
> | `references/Hexalith.Platform` | `b742b1b7a496ac72d6961ca6db5213d3df42d234` | `a8e6276b512186b1e9e35160b8c150a50a17f789` |
> | `references/Hexalith.PolymorphicSerializations` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` | `221ac4592ba908ae7661ba1fa9e2d1fcc23baee0` |
> | `references/Hexalith.Tenants` | `7ddb864cda5e942925b056391617eae4895c1253` | `0d469d7c8fedc383f6258cbf2798e62cf9847304` |
>
> Current raw root catalog SHA-256 is `fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10`;
> the sealed historical Builds revision's raw catalog SHA-256 is
> `6833662f8b6e49d6001a6b89c7ee6b9065a972554ab72c3c41fc935411f70966`. These are identity observations,
> not a new catalog authority or a version change. The exact command
> `git diff --name-only 81225bcb6151c38ae891abd9110af17385e1b3b9 0b17f8022cdc23b8b242b000f5b2aa15580184ac -- src/libraries/Hexalith.Builds.Tooling`
> from the root Builds repository identifies 25 changed paths, including runtime
> composition, durable state, attachment admission and native-test execution.
> Adopting that source is substantive authorization; matching the two helper files
> cannot establish tooling equivalence or replace its review.
>
> `python3 /tmp/fc-15-5-governance-20261030-zqwjdxk5/inspect-source-tuple.py`
> ran from the clean checkout, exit 0. It uses committed Git blobs, the existing
> canonicalization and raw inventory parsing helpers, and asserts the authorized
> historical seals. Its current inventory output is explicitly non-authorizing
> metadata. No modified policy is loaded into collection, validation, acquisition,
> build scheduling or release acceptance. Full raw coordinates are retained in
> `source-tuple-reproducible.json` and `source-tuple-inspection.log` in scratch.
>
> The actual event base is a third, separately refused source tuple:
> `f3fef9f2dad49638521d7bc2fd3bf43c8056b516` selects Platform `2cbb8a68d277bdd55e321972b8aa11ef015fc54e`;
> its root selector SHA-256 is `f33ed81f6900248864406f0fbd063b3c9835b4dc0fd82a5a732cc4dd29a61748` and
> Platform raw inventory SHA-256 is `5af47f04148037a80eeadeb47a7dfbee53466e8ff40c4338a25410b583345084`.
> All eight other root selectors equal the current column above. Actual-base
> refusal occurs while validating this tuple; standalone candidate refusal occurs
> at a8e6276b512186b1e9e35160b8c150a50a17f789. Neither refusal grants the other
> context authority.
>
> Raw nested Builds catalog metadata remains an independent obligation, even though
> the helper consumes root Builds:
>
> | Platform context | Exact nested Builds selector | Catalog availability in the clean root Builds object store | Raw catalog SHA-256 |
> | --- | --- | --- | --- |
> | Authorized owner b742b1b7a496ac72d6961ca6db5213d3df42d234 | `51a71cb1cfe860d5fc135eb3b8521fd80c413810` | Available | `95622edbc970beea37bf22c2fbd5bfe43cf6e69f2087a8a0f6fac0e0b3097ef6` |
> | Actual base owner 2cbb8a68d277bdd55e321972b8aa11ef015fc54e | `0b17f8022cdc23b8b242b000f5b2aa15580184ac` | Available | `fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10` |
> | Current owner a8e6276b512186b1e9e35160b8c150a50a17f789 | `1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9` | Missing locally: `fatal: not a tree object` | Unavailable; no digest invented |
>
> `python3 /tmp/fc-15-5-governance-20261030-zqwjdxk5/inspect-source-tuple.py`
> was rerun after review, exit 0, with each catalog lookup's own availability/error
> record preserved in `source-tuple-inspection-reviewed.log`. The diagnostic's
> successful exit means its report was produced, not that all metadata exists.
> No networking was performed and remote absence of 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9
> is not claimed. Ordinary commands still fail the owner seal before reaching
> this lookup. After an authorized policy activation, existing bounded preparation
> must acquire/verify this exact metadata from the canonical Builds identity;
> full raw graph acceptance must authenticate every in-boundary catalog.
>
> AD-12/AD-12a in the [architecture spine](../planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md)
> and [FC-DEP-1](../contracts/shared-catalog-dependency-governance-2026-07-19.md)
> requires both graphs to use the immutable event-base policy. Current main's base
> already fails its owner-pin seal. Consequently a candidate-only policy refresh
> cannot yield a passing actual-base diff. No policy was changed or hash refreshed.
>
> The existing governed sequence remains the required handoff:
>
> 1. Dependency-governance maintainers obtain substantive review of the exact
>    proposed owner/inventory/root/tooling tuple above and prepare a bounded inactive
>    policy precursor. Catalog authority, trust, expectations, limits, consumer
>    bindings and independent approvals must retain their existing boundaries.
> 2. That reviewed precursor must land through an independently authorized process;
>    preserve its old-base refusal. This task neither merges it nor bypasses any
>    protection. A scratch descendant or a self-to-self diff is not a landed base.
> 3. A later real event can then use the landed precursor as its prior policy.
>    Recheck the live base, ordinary committed-source validation, exact event diff,
>    infrastructure governance and hosted CI/Quality at that later source.
>
> The requested successful transition and PR are therefore **blocked**, not complete.
> The user's prerequisite to create a PR after relevant local gates pass is unmet.
> No PR or remote write was made, and no owner acceptance of a new tuple is inferred.
>
> ## Verification — clean checkout at e7e892b6ed584501f6dd18e11acd299948c0113f
>
> All commands below ran from
> `/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout`, unless explicitly stated.
> The checkout was initially clean and had no npm directories. Root-only dependency
> clones use local object-store alternates; this is a clean working-directory and
> npm qualification, not a cold-object availability proof. Global NuGet caches are
> shared. SDK 10.0.403 satisfies global.json's 10.0.402/latestPatch policy; runtime
> is 10.0.14, Node is 26.4.0, Python is 3.14.4. Release builds reproduce the
> package-based verification lanes; no source-mode runtime/topology acceptance is
> claimed. Exact argv, CWD, UTC start, exit, duration and logs are in `commands.jsonl`.
>
> `python3 eng/dependency_graph.py --root . validate --commit e7e892b6ed584501f6dd18e11acd299948c0113f`
>
> Exit 1: current Platform a8e6276b512186b1e9e35160b8c150a50a17f789: consumer source projection owner pin changed. This is ordinary committed-policy validation. Log: `graph-validate.log`.
>
> `python3 eng/dependency_graph.py --root . diff --event push --event-base f3fef9f2dad49638521d7bc2fd3bf43c8056b516 --candidate e7e892b6ed584501f6dd18e11acd299948c0113f`
>
> Exit 1: actual base Platform 2cbb8a68d277bdd55e321972b8aa11ef015fc54e: consumer source projection owner pin changed. The supplied base is the real direct parent, not a self-comparison. Log: `dependency-diff-push.log`.
>
> `python3 eng/dependency_graph.py --root . acquire-catalogs --event-base f3fef9f2dad49638521d7bc2fd3bf43c8056b516 --candidate e7e892b6ed584501f6dd18e11acd299948c0113f`
>
> Exit 1: the same actual-base owner-pin guard. No candidate policy is substituted to authorize acquisition. Log: `catalog-preparation.log`.
>
> `npm ci --ignore-scripts --no-audit --no-fund`
>
> Exit 0: 352 packages installed from the existing lockfile in the clean root only. No original npm folder, lockfile, dependency selection or guard was changed. Log: `npm-ci.log`.
>
> `python3 -m unittest tests/eng/test_dependency_graph.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_handoff.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_validate_contract_artifacts.py eng.tests.test_validate_story_artifacts`
>
> Exit 0: 427 tests run, 425 passed and 2 skipped; 125.522s runner time. Includes projection, forged evidence, candidate self-authorization, zero base, bounded acquisition, actual workflow preparation, handoff and release-consumer refusal regressions. Log: `dependency-regressions-qualified.log`.
>
> `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py`
>
> Exit 0: 60 passed. Log: `release-regressions.log`.
>
> `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>
> Exit 0: zero warnings/errors. Log: `shell-build.log`.
>
> `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`
>
> Exit 1: 106 total, 105 passed, 1 failed; zero errors/skips/unrun. Only CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds fails, on the preserved a8e6276b512186b1e9e35160b8c150a50a17f789 owner-pin guard. GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns passes without changing its scanner. The clean-environment self-link obstruction is avoided, while the governance gate remains failed. Log: `clean-governance-qualified.log`.
>
> `dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>
> Exit 0: zero warnings/errors. Log: `testing-build.log`.
>
> `dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Testing.Tests.dll -class Hexalith.FrontComposer.Testing.Tests.PackageBoundaryTests`
>
> Exit 0: 5 passed, zero errors/failures/skips/unrun. Existing clean temporary consumer actually packs, restores and compiles; its generated smoke test is compiled, not executed. Log: `testing-boundaries.log`.
>
> `dotnet build tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>
> Exit 0: zero warnings/errors. Log: `contracts-ui-build.log`.
>
> `dotnet tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests.dll -class Hexalith.FrontComposer.Contracts.UI.Tests.PackageBoundaryTests`
>
> Exit 0: 4 passed, zero errors/failures/skips/unrun, including its temporary consumer build/executable run. Log: `contracts-ui-boundaries.log`.
>
> `env GITHUB_WORKSPACE=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout bash -x /tmp/fc-15-5-governance-20261030-zqwjdxk5/quality-gate4.sh`
>
> Exit 0: all seven inventory-derived library packs pass against 4.7.1, with baseline skipping false and no new suppression. The existing Quality Gate 4 run block was extracted verbatim and run with bash tracing; 19.767s wall time. Its full seven expanded pack invocations are retained in api-compat-seven.log. Log: `api-compat-seven.log`.
>
> `dotnet pack src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Cli/bin/`
>
> Exit 0: additional inventory tool package/symbols; the SDK tool layout is separate from the seven-library ApiCompat lane. Log: `cli-pack.log`.
>
> `python3 scripts/validate-nuget-packages.py /tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/nupkgs-validation`
>
> Exit 0: all eight fresh inventory packages and kernel boundaries validate. The isolated output has no old package versions. Log: `package-validation.log`.
>
> `python3 scripts/validate-consumer-package-references.py /tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/nupkgs-validation --work-directory /tmp/fc-15-5-governance-20261030-zqwjdxk5/clean-consumers`
>
> Exit 0: both additional fresh PackageReference-only consumers restore/build with zero warnings/errors. Contracts-only has no Blazor/Fluent/Fluxor runtime output. This script compiles the programs; execution is not claimed. Log: `clean-consumers.log`.
>
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md --candidate a2ed597bfbf3e178928144963ad8c9cb63077b3c`
>
> Exit 1: story-id=no-match, disposition=unmapped and the same four listed-unowned delivery paths. This remains an independent strict failure, not repaired by this continuation’s scope accounting. Log: `strict-a2-attribution.log`.
>
> The two skipped Python cases are:
>
> - `eng.tests.test_validate_story_artifacts.ReviewVerifierTests.test_artifact_validation_failure_prevents_done_review_completion` — `bmad-story-automator skill is not installed`.
> - `eng.tests.test_validate_story_artifacts.ReviewVerifierTests.test_incomplete_review_reports_workflow_not_complete` — `bmad-story-automator skill is not installed`.
>
> These are optional Story Automator integration checks; their skip is retained,
> not a claim that those integration paths passed.
>
> The first broad regression run preceded npm installation and failed six planner
> assertions because `semantic-release` was absent. The first governance run was
> 104/106 with the missing `@semantic-release/commit-analyzer` failure plus the owner
> seal. Both first results remain in their original logs. The same broad suite and
> governance classes were rerun after pinned `npm ci`; their final results above
> supersede only those environment failures. No assertion, package selection or
> validation guard was weakened.
>
> Each of the seven ApiCompat invocations is recorded below exactly as expanded by
> the existing shell block:
>
> ```text
> dotnet pack src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Contracts/bin/
> dotnet pack src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Contracts.UI/bin/
> dotnet pack src/Hexalith.FrontComposer.Mcp/Hexalith.FrontComposer.Mcp.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Mcp/bin/
> dotnet pack src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Schema/bin/
> dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Shell/bin/
> dotnet pack src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.SourceTools/bin/
> dotnet pack src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/fc-15-5-governance-20261030-zqwjdxk5/checkout/artifacts/library-package-validation/Hexalith.FrontComposer.Testing/bin/
> ```
>
> ## Hosted observations and remaining gates — 2026-10-30
>
> Read-only GitHub connector calls used `github_fetch` for the exact main ref and
> `actions/runs?head_sha=e7e892b6ed584501f6dd18e11acd299948c0113f&per_page=15`,
> `github_fetch_workflow_run_jobs` for the two run IDs below, and
> `github_fetch_workflow_job_logs` for jobs 123957050415 and 123959451108.
> These are existing push runs of the concurrent source, not PR verification of
> this documentation continuation. Raw observations/logs are local scratch in
> `hosted-observation.json` and `hosted-e7-jobs-and-logs.json`.
>
> - [Quality 41023802429, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023802429/attempts/1),
>   build-and-test job 123957050415: failed catalog preparation on actual-base
>   Platform 2cbb8a68d277bdd55e321972b8aa11ef015fc54e, `consumer source projection
>   owner pin changed`. Infrastructure Gate 2b and ApiCompat Gate 4 were skipped.
> - [CI 41023803195, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023803195/attempts/1):
>   reusable build-and-test job 123957052919 succeeded, including the package-consumer
>   and unit-test steps. Dependency-governance job 123959451108 failed exact-object
>   acquisition on the same base Platform owner-pin guard; affected builds and
>   release-proof creation were skipped. A successful build/test job is not a
>   passing overall CI or dependency-governance result.
>
> The earlier f3fef9f2dad49638521d7bc2fd3bf43c8056b516 failures on unavailable
> base Platform a1965486cbcb23aa1693f4e7dc9bd4f21bbbc574 remain historical failures;
> the later source reaches the existing projection guard and does not repair the
> earlier attempt. Local ApiCompat and clean consumers do not establish skipped
> hosted gates or authorize publication.
>
> Concurrent commit a2ed597bfbf3e178928144963ad8c9cb63077b3c retains its strict
> failure. No shared/process disposition, exemption or owner acceptance was added.
> The original published-baseline spec retains
> 2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb, the activation handoff retains
> 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6, and the repair retains
> 2fcb1e9b5802ed32fc387680c6e42369130e0384. This qualification uses its own starting
> source; none of those baselines moved. Story 15.5 and REL-BASE-1 stay at review.
> Release Owner, publication, Fluent, Product and EventStore approvals remain open
> or at their previously recorded dispositions. No approval is inferred from tests,
> review, hashes, Git history or hosted workflow success.
>
> ### Timestamped hosted status distinction
>
> At **2026-10-30 08:20:37 UTC**, read-only `github_fetch` of
> `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/41023802429`
> reports Quality attempt 1 still **in_progress**, with no overall conclusion.
> Its build-and-test job 123957050415 is **completed/failure**; infrastructure and
> ApiCompat are skipped in that job. CI 41023803195 attempt 1 is
> **completed/failure**. References above to Quality's failure describe the failed
> job/step, not a completed overall-run result. No result is inferred for jobs
> still running. These observations belong to e7e892b6ed584501f6dd18e11acd299948c0113f,
> not a new PR.
>
> ### Reproduce the raw tuple inspection
>
> The full diagnostic implementation below runs from the checkout containing exact
> Git objects. It calls the tracked engine's raw object helpers and creates reports
> only; it neither edits nor substitutes policy. The same script is retained in the
> receipt archive. Missing catalogs are reported explicitly.
>
> ```python
> from pathlib import Path
> import hashlib,json,subprocess,sys
> sys.path.insert(0,'eng')
> import dependency_graph as dg
> root=Path.cwd();scratch=root.parent;commit='e7e892b6ed584501f6dd18e11acd299948c0113f'
> policy,raw,projection=dg.load_policy_at_commit(root,commit)
> identity='github.com/hexalith/hexalith.frontcomposer';owner='github.com/hexalith/hexalith.platform'
> def selectors(rev):
>  return [{k:e[k] for k in ('path','repository','commit')} for e in dg._owner_edges(root,rev,identity,1,policy,root)]
> def inventory(rev):
>  owner_path=root/'references/Hexalith.Platform';limits=policy['resource_limits']
>  modules=dg.read_gitmodules(owner_path,rev,limits['max_gitmodules_blob_bytes']);links=dg.list_gitlinks(owner_path,rev,limits['max_ls_tree_bytes_per_owner_commit'])
>  mappings={row['path']:dg.normalize_identity(row['url'],'raw diagnostic') for row in modules.values()}
>  assert set(mappings)==set(links)
>  return [{'owner_repository':owner,'owner_commit':rev,'path':path,'repository':mappings[path],'commit':sha,'depth':2} for path,sha in sorted(links.items())]
> current=selectors(commit);authorized=selectors('e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e');row=policy['consumer_source_projections'][owner]
> assert dg.canonical_digest(authorized)==row['root_selectors_sha256']
> actual_owner=next(r['commit'] for r in current if r['repository']==owner)
> assert dg.canonical_digest(inventory(row['owner_commit']))==row['inventory_sha256']
> assert dg.canonical_digest(dg.consumer_configuration(root,commit,policy))==row['consumer_configuration_sha256']
> result={'authority':'non-authorizing raw metadata comparison; no candidate policy used for admission', 'source':commit,'policy':projection,'authorized_projection':row,'authorized_root_example':'e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e','authorized_root_selectors':authorized,'current_root_selectors':current,'current_root_selectors_sha256':dg.canonical_digest(current),'current_raw_platform_inventory_sha256':dg.canonical_digest(inventory(actual_owner)),'current_platform_inventory':inventory(actual_owner),'current_source_hashes':{file:hashlib.sha256(dg.read_blob(root/'references/Hexalith.Platform',actual_owner,file,policy['resource_limits']['max_contract_tree_blob_bytes'],'raw diagnostic source')).hexdigest() for file in row['source_files']}}
> (scratch/'source-tuple-reproducible.json').write_text(json.dumps(result,indent=2)+'\n')
> base='f3fef9f2dad49638521d7bc2fd3bf43c8056b516'
> base_selectors=selectors(base);base_owner=next(r['commit'] for r in base_selectors if r['repository']==owner)
> result['actual_base']={'commit':base,'root_selectors':base_selectors,'root_selectors_sha256':dg.canonical_digest(base_selectors),'platform_inventory_sha256':dg.canonical_digest(inventory(base_owner)),'platform_owner':base_owner}
> result['catalog_metadata']={}
> builds_root=root/'references/Hexalith.Builds'
> for name,revision in [('authorized',row['owner_commit']),('actual_base',base_owner),('current',actual_owner)]:
>  selected_builds=[r for r in inventory(revision) if r['repository']==policy['builds_identity']]
>  reports=[]
>  for edge in selected_builds:
>   try:
>    blob=dg.read_blob(builds_root,edge['commit'],'Props/Directory.Packages.props',policy['resource_limits']['max_catalog_blob_bytes'],'non-authorizing nested catalog diagnostic')
>    reports.append({'commit':edge['commit'],'path':edge['path'],'catalog_sha256':hashlib.sha256(blob).hexdigest() if blob is not None else None,'available':blob is not None})
>   except dg.GraphError as error:
>    reports.append({'commit':edge['commit'],'path':edge['path'],'catalog_sha256':None,'available':False,'error':str(error)})
>  result['catalog_metadata'][name]=reports
> (scratch/'source-tuple-reproducible.json').write_text(json.dumps(result,indent=2)+'\n')
> print(json.dumps(result,indent=2))
> ```
>
> ### Receipt retention and documentation checks
>
> Raw receipts are retained outside temporary storage in the machine-local archive
> `/home/administrator/.local/share/hexalith/frontcomposer/story-15-5/2026-10-30-e7e892b6/verification-receipts.tar.gz`.
> SHA-256: `eb803d6eac893f15055b951c346b264c4cfba475c32f531072d1c7b647128920`.
> The 53,525-byte archive has 42 members, including commands/results, first and final
> gate logs, exact diagnostic implementation, source tuple reports, hosted job/log
> snapshots and per-member SHA-256 manifest. Every member hash was verified after
> archive creation. Retrieve it from that absolute local path and verify with
> `sha256sum -c verification-receipts.tar.gz.sha256` from its containing directory.
> This local archive is not a hosted or governed release-evidence artifact; no
> remote retention or release compliance is claimed. The inline commands, source
> coordinates and results remain in Git even if local receipts become unavailable.
>
> From the primary repository, the following all exit 0:
>
> - `python3 eng/validate-story-artifacts.py`.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`; no fresh DocFX/snippet build is claimed.
> - `git diff --check`.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/fc-15-5-governance-20261030-zqwjdxk5/qualification-commit-message.txt --verbose`; installed/pinned CLI 21.2.2, zero problems/warnings before commit.
>
> Preservation checks confirm complete historical prefixes of the repair, activation
> handoff, release ledger and deferred ledger after repository newline normalization;
> unchanged policy blob; unchanged production/configuration/guard/selector paths;
> unchanged original npm self-link; empty initialized nested Git-entry lists; and a
> clean verification checkout. All five new/updated documents use CRLF. The external
> concurrent commit is preserved. Original Story 15.5 and REL-BASE-1 remain review.
> This continuation remains in-review with a blocked governance transition and PR;
> it is not marked done.
>
> ## Review Triage Log
>
> The independent Blind Hunter reviewed all five files and their receipts at the
> parent model level: 37.969 kB, finding floor 7. The oneshot route skips Edge Case
> Hunter and Verification Gap. Every finding was checked against actual artifacts.
>
> - BH-1 — medium / patch: receipts existed only in scratch. Added a verified local archive, exact SHA-256, per-member manifest and retrieval path; distinguish local retention from hosted release evidence.
> - BH-2 — medium / patch: reproduction used a scratch-only script. Included the complete raw diagnostic implementation and retained it in the receipt archive.
> - BH-3 — medium / patch plus existing-prerequisite handoff: documented all three Platform contexts' nested Builds selectors and catalog availability/digests. Current nested 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9 is absent locally. Its acquisition remains behind the existing authorized-base workflow; no guard is bypassed to obtain a digest.
> - BH-4 — medium / patch: added actual-base f3fef9f2dad49638521d7bc2fd3bf43c8056b516's root/inventory digests and distinguished base and candidate owner-pin refusals.
> - BH-5 — low / patch: named both skipped integration tests and their optional missing-skill reason.
> - BH-6 — medium / patch: recorded timestamped overall-run versus failed-job status; Quality remained in progress at observation, while CI and the relevant Quality job had failed.
> - BH-7 — low / patch: corrected deferred evidence wording from source bytes to source hashes and exact Git coordinates.
>
> These patches improve the evidence record. They do not approve a new source tuple
> or remedy failed graph/governance gates. The existing policy/metadata prerequisites
> are handed off explicitly; no new behavior or independent approval is inferred.
>
>
> ## Code review — 2026-10-31
>
> Follow-up review of the three Story 15.5 commits that had no four-layer review:
> b1d89648ae6feed1c89e48c265de013e1507fa97 (this record),
> 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 (the 4.7.2 review patches, governed by
> [the 4.7.2 record](spec-15-5-advance-the-published-baseline-to-4-7-2.md#code-review--2026-10-31))
> and 6811bfd6ca47e3272c692288503c68552040df4c (the precursor round-3 resolution,
> governed by [the precursor record](spec-15-5-prepare-the-inactive-policy-precursor.md#code-review-round-3--2026-10-30)).
> Each commit was diffed against its own parent (147.235 kB; Blind Hunter floor
> min(floor(sqrt(147.235) + 1), 10) = 10). Four independent reviewers ran at the
> parent model capability: Blind Hunter, Edge Case Hunter, Verification Gap and
> Acceptance Auditor. Every finding was verified against HEAD
> e442544c, Git history, hosted runs and local probes before triage.
>
> ### Review Findings
>
> - [x] [Review][Decision] Precursor promoted to `done` without the human amendment its own record requires — 6811bfd6 sets `spec-15-5-prepare-the-inactive-policy-precursor.md` to `status: 'done'` on Blind Hunter BH-31-13 alone. The same record's 2026-10-30 resumed section (line 490) says "this spec must not be promoted to done. Completing the successor requires a human amendment permitting renewed current-tuple qualification and the necessary Parties content/dependency-selection repair". Its frozen intent (a draft owner-review PR, no merge) was never met: the precursor landed by direct merge 92eff2e7 with no PR, its policy is recorded as unreviewed and owner acceptance is open. No human amendment is recorded. Options: (1) keep `done` and record a dated human amendment that the bounded record work is closed, with the open items carried by the three round-3 deferrals; (2) set the precursor to a non-done state (for example `blocked`) until owner acceptance is settled. Resolved 2026-10-31: human decision, option 1. The precursor stays `done`; a dated human amendment is recorded in the precursor record (patch below).
> - [x] [Review][Patch] Record the human amendment that keeps the precursor `done` [_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md:721] — append a dated `Human amendment — 2026-10-31` section. It states that the 2026-10-31 human decision closes the bounded record work and supersedes the line-490 condition. It also states that `done` does not accept or review the f75d774d policy, close owner acceptance or grant activation, and that the open items stay with the three round-3 deferrals.
> - [x] [Review][Patch] Round-3 records say main is red on a55960f5's unsealed Builds move, but bf87ab62 had already resealed it [_bmad-output/implementation-artifacts/deferred-work.md:11089] — 6811bfd6 (authored 17:19+01:00, committed 19:22+01:00 on parent 51121f24) adds a high deferral saying main's dependency governance "has been red since" a55960f5 and "every later push stays red until a separately authorized seal transition renews all three fields"; its ledger entry calls the reseal "deferred here" and the sprint-status comment (sprint-status.yaml:232) says "main stays red on a55960f5's unsealed Builds move (deferred)". Ancestor bf87ab6224979d7ba8a297b23365ec99db861cbf (`spec-requalify-selected-hosting-helper`) had already renewed `builds_commit` (a22b55f0 → bb1b71eb), `root_selectors_sha256` and `consumer_configuration_sha256`. `python3 eng/dependency_graph.py --root . validate --commit <sha>` exits 0 at bf87ab62, 86e07bab, 51121f24 and 6811bfd6, and exits 1 only at 188d8b73. Hosted CI and Quality are success at 86e07bab (41223391369/41223391036), 51121f24 (41225916404/41225916043) and 6811bfd6 (41229072774/41229072509); bf87ab62's own CI 41223229013 and Quality 41223228512 were cancelled, the cancel-in-progress pattern already deferred for decbb195. Correct the high deferral in place as resolved by bf87ab62, append a dated ledger correction and rewrite the sprint-status reason. HEAD e442544c (`fix: submodules`, outside this review) is red again for a different reason: validate exits 1 with `github.com/hexalith/hexalith.platform@03a099bba258c37a8f16c8b2e842ae842b1ad6d6: consumer source projection owner pin changed`.
> - [x] [Review][Patch] Gate 4 collector misses quoted, space-delimited and `=`-delimited override switches [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2096] — 188d8b73's comment and commit claim the collector accepts every MSBuild property-switch spelling, but `propertySwitch` requires a colon and `(?<!\S)` fails after a quote. A local probe shows `dotnet pack` applies `-p Foo=X`, `-p=Foo=X` and `--property Foo=X`, and bash passes a quoted `"-p:FrontComposerPackageValidationBaselineVersion=4.7.1"` to the pack unquoted. None is collected, so such a later Gate 4 override would reach ApiCompat while the live row still evaluates 4.7.2. Accept `:`, `=` or whitespace after the switch, allow a leading quote in the lookbehind and add a row for each new form.
> - [x] [Review][Patch] No theory row exercises the `property:` or double-dash spellings [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2004] — the rows cover only `-p:` and `/p:`; narrowing `propertySwitch` to `(?:-|/)p:` still passes all three, so the `property:` hardening the 4.7.2 review asked for can be lost silently. Add `[InlineData("--property:", "4.7.1")]`; each row costs eight `dotnet msbuild -getProperty` evaluations.
> - [x] [Review][Patch] Hotfix comment says real-tree candidates "track every advance", but only patch advances are derived [tests/eng/test_pack_release_packages.py:40] — the `v4.7` release line stays literal at line 302 and in the `current_release="v4.7"` fixtures, so a minor advance still needs manual edits. Say "every patch advance".
> - [x] [Review][Patch] Checklist deferral cites a line its own commit fixed as still lagging [_bmad-output/implementation-artifacts/deferred-work.md:11084] — 188d8b73 adds "`tests/eng/test_pack_release_packages.py:299` has lagged since the 4.7.1 advance" in the commit that fixes line 299. A sweep that re-verifies the cited line can close the still-valid checklist deferral as already resolved. Reword it as past drift fixed by 188d8b73.
> - [x] [Review][Patch] Release ledger never records Story 15.5's return to review [_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:1340] — the ledger's last Story 15.5 status statement (line 1323) is 188d8b73's "returns Story 15.5 to in-progress"; 6811bfd6 moves sprint-status to `review`, but its ledger and handoff entries do not record the transition, although earlier transitions were recorded there. Append it with the ledger correction above.
>
> #### Rejected
>
> Findings whose fix would edit one of the three specs under review are rejected under the workflow rule; where the record defect behind one is real, the line says so.
>
> - Qualification record says "No PR or remote write was made", yet b1d89648 is on origin/main — false: the statement covers this record's own run; when the precursor started, b1d89648 was local and remote main was e7e892b6 (precursor Implementation Notes), and the later push came through user-performed merges, as in the 4.7.2 review's rejected "pushed and merged twice" row.
> - This record has no superseded note or final state for Quality 41023802429, and its three deferrals are stale — rejected: the fix edits the spec under review; the deferral part is carried from round-3 BH-31-3 (true when observed; the sweep re-verifies).
> - b1d89648's three deferrals sit under the 2026-10-29 section and lack severity markers — false: they sit under their own dated `### … — 2026-10-30` heading and each carries `source_spec:` naming this record; round 3's defect was a block with no heading. The flat format has no severity field (round-3 BH-31-2).
> - Copied continuation text says "this repair" and points at /tmp — false: in the ledger and handoff it follows the repair's own entry, and the ledger's review-qualified paragraph points to this record's archive and checksum.
> - Receipt archives use different directories, and "Verify with `sha256sum <archive>`" checks nothing — low: both paths are outside temporary storage and recorded exactly, the expected hash is on the line above, and the fix edits the precursor spec under review.
> - The override is injected after the first physical `dotnet pack` line — low: the live command is one line; a multi-line reformat degrades only the self-test override rows (the live row joins correctly), and the fix restructures the injection.
> - Response-file (`@args.rsp`) overrides are not collected — low: no Gate 4 step uses response files, and modelling them is more than a direct correction.
> - `PUBLISHED_BASELINE_VERSION.split(".")` fails at import for a prerelease or four-part baseline — false: the constant is a published stable baseline, and a malformed value fails loudly at import.
> - The hotfix version is derived from the constant under test, so the test cannot catch a wrong constant — false: the requested 4.7.3 is exactly what is computed, and a literal would not catch a wrong constant either, because the policy accepts candidates at or below the baseline (the 4.7.2 review's rejected `eng/release_compatibility.py` row).
> - 188d8b73's verification omitted ordinary validation and InfrastructureGovernance, and "No hosted run has observed these patches yet" was never revisited — rejected: the fix edits the 4.7.2 spec under review; the red base was external (a55960f5), 6811bfd6 recorded the 188d8b73 lanes, and hosted CI/Quality at 6811bfd6 ran the patched tests green.
> - The decbb195 replay lacks context on whether refusal is expected and on its base — low: nothing it states is false; replay base a9c66bfe is decbb195's direct parent.
> - Sprint-status keeps the old "seven open patches" comment instead of replacing it — low: stacked dated comments are this file's convention (Story 15.1), and the newer comment supersedes it.
> - `acquire-catalogs` passes at 188d8b73 but failed at e7e892b6 without explanation, so hosted preparation lets a drifted-seal base through — false: preparation is not admission; at 188d8b73 Quality 41215250572 still failed Gate 2b and CI 41215250922 failed dependency governance on the same seal. An explanation would edit the precursor spec under review.
> - DW-1988 has no pointer to its new decision entry — false, carried from round-3 BH-31-2: the new entry names DW-1988, and the adjacent in-place correction was required by round-3 Patch 3.
> - Hosted checks name connector tools instead of `gh` commands — rejected: the fix edits the spec under review; the exact REST paths are recorded and reproducible with `gh api`.
> - The inline reproduction script uses bare `assert` (stripped by `-O`), a private helper, an unused import and a double write, and raises `StopIteration`/`TypeError` or writes an empty or partial report on missing data — rejected: the fix edits the spec under review; each case either fails loudly or needs input never shown reachable for this diagnostic.
> - Round-3 diagnostics exist only in a machine-local archive — false: round-3 Patch 4 required a persistent archive with checksum, member manifest and exact invocations, and all four were delivered.
> - This spec is `in-review` while its text says the transition is blocked — false: `in-review` is the correct state while this review is pending; the blocked transition is an external prerequisite recorded in the body.
>
> ### Review resolution — 2026-10-31
>
> The decision resolved to option 1, and all seven patches were applied to the
> working tree on HEAD e442544ca2369a43c3e5244eb8005a551a713a77:
>
> - `deferred-work.md`: the round-3 a55960f5 entry is corrected in place as resolved
>   by bf87ab62, with the validation and hosted evidence above, and the checklist
>   entry now reads its line-299 lag as past drift fixed by 188d8b73.
> - `rel-ai-1-release-evidence-ledger.md`: a dated entry records the reseal
>   correction, e442544c's new owner-pin refusal, Story 15.5's return to review
>   and the human amendment's limits.
> - `sprint-status.yaml`: the false clause is removed from the round-3 reason, and
>   a dated comment records the correction.
> - `spec-15-5-prepare-the-inactive-policy-precursor.md`: a dated `Human amendment
>   — 2026-10-31` section keeps the spec `done` and states what that does not grant.
> - `CiGovernanceTests.cs`: the collector accepts `:`, `=` or whitespace after the
>   switch and a fully quoted switch argument; the theory now passes a template
>   per row and adds `--property:`, `-p `, `-p=` and quoted `"-p:…"` rows.
> - `test_pack_release_packages.py`: the comment says "every patch advance".
>
> Local verification:
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py`: 47 passed.
> - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --nologo -nodeReuse:false --disable-build-servers -p:NuGetAudit=false`:
>   0 warnings, 0 errors.
> - Shell.Tests `-method …CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary`:
>   7 passed. Mutation checks: the previous collector regex fails exactly the
>   `-p `, `-p=` and quoted rows; narrowing the switch to `(?:-|/)p` fails exactly
>   the `--property:` row. The file was restored byte-identically and rebuilt.
> - Shell.Tests `-class …CiGovernanceTests`: 93 passed.
> - `python3 eng/validate-story-artifacts.py`: exit 0. `git diff --check`: exit 0.
>   All seven edited files remain CRLF-only.
>
> No hosted run has observed these patches yet.
>
> By human decision on 2026-10-31, this spec moves to `done`. That supersedes the
> 2026-10-30 statement that it is not marked done while its governance transition
> and PR are blocked. `done` closes only the reviewed record work. The blocked
> transition remains an external prerequisite, Story 15.5 and REL-BASE-1 stay at
> review, and no publication, owner or independent approval is granted.
>
>
> ## Code review round 2 — 2026-11-01
>
> Follow-up review of the fix delta c46c1fb540604f76ce6754437ba68c894007ca8f,
> which applied the [2026-10-31 code review](#code-review--2026-10-31) patches. The
> diff is `git diff e442544c c46c1fb5` (34.402 kB; Blind Hunter floor
> min(floor(sqrt(34.402) + 1), 10) = 6). e442544ca2369a43c3e5244eb8005a551a713a77
> (`fix: submodules`) is outside Story 15.5 and is excluded. Four independent
> reviewers ran at the parent model capability: Blind Hunter, Edge Case Hunter,
> Verification Gap and Acceptance Auditor. Every finding was verified against HEAD
> c46c1fb5, Git history, hosted runs and local probes before triage.
>
> ### Review Findings
>
> - [x] [Review][Decision] Nothing tracks what closes Story 15.5 now that all seven of its specs are `done` — c46c1fb5 moves this spec, the last open Story 15.5 spec, to `done`. Story 15.5 and REL-BASE-1 stay at `review` only through a sprint-status comment ("stays at review while precursor owner acceptance remains open"). The deferral that holds owner acceptance says it "has no tracker" (deferred-work.md:11095), and no artifact names an owner or closing condition. A spec-to-story status sync, including this workflow's own status step, would set the story to `done` while owner acceptance is still open. Options: (1) keep Story 15.5 at `review` and add an open tracker for precursor owner acceptance, for example an `approved_change_backlog` approval item next to REL-BASE-1 that names the owner and the closing condition; (2) close Story 15.5 and REL-BASE-1 as `done` and carry owner acceptance only as the existing deferral, outside the story; (3) open a new non-done Story 15.5 spec (for example `blocked`) that owns owner acceptance. Resolved 2026-11-01: human decision, option 2. Story 15.5 and REL-BASE-1 close as `done`; precursor owner acceptance is carried only by the existing deferral (deferred-work.md:11095), outside the story (patch below).
> - [x] [Review][Patch] Close Story 15.5 and REL-BASE-1 as `done` [_bmad-output/implementation-artifacts/sprint-status.yaml:238] — apply the option-2 decision: set REL-BASE-1 in `approved_change_backlog` to `done` with its closing date and a reference to this decision, and add a dated sprint-status comment saying owner acceptance stays open in the deferred ledger, outside the story. The development-status entry moves to `done` in the review's status step. Closing the story grants no publication, activation, owner, Fluent, Product, EventStore or GOV-1 approval, and it does not accept the f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy.
> - [x] [Review][Patch] Theory rows do not pin every spelling the collector accepts [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2010] — c46c1fb5 adds a single-quoted branch `'{propertySwitch}[^']*'` and `Trim('\'')`, but no row passes a single-quoted argument. A probe that deletes the branch keeps all seven rows green. Bash still applies a single-quoted later override, so it would reach ApiCompat while the live row evaluates 4.7.2. The 2026-10-31 probe also named `--property Foo=X`, which has no row. Add `[InlineData("'-p:{property}'", "4.7.1")]` and `[InlineData("--property {property}", "4.7.1")]`; each row costs about 3 s (the seven rows take 21.2 s).
> - [x] [Review][Patch] Collector comment still claims every spelling `dotnet pack` applies [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2085] — a probe of the exact expression shows that `"-p" FrontComposerPackageValidationBaselineVersion=4.7.1` is not collected, although bash gives it the same argv as `-p Foo=X`. `"-p:Foo=4.7.2"-rc` is collected as `4.7.2`, and `"-p Foo=X"` is collected although pack rejects it (MSB1001). c46c1fb5's subject and body repeat the claim. Reword the comment to name the forms it models, and state that a switch quoted apart from its value, quoted text joined to an unquoted suffix and response files are not modelled.
> - [x] [Review][Patch] Hotfix comment still overstates what tracks an advance [tests/eng/test_pack_release_packages.py:40] — `test_real_script_packs_the_checked_in_release_line_under_release_policy` packs the literal `"4.7.2"` (line 119). The at-or-below policy keeps it green after the next advance, so it lags silently, as line 299 did. A major advance also moves the `v4.7` literals, and the checklist deferral's "about 16" sites (deferred-work.md:11084) omit those release-line literals. Derive line 119 from `PUBLISHED_BASELINE_VERSION`, say "a minor or major advance", and add the release-line literals to the deferral.
> - [x] [Review][Patch] Release ledger never records this spec's move to `done` [_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:1426] — c46c1fb5's body says it records "the qualification spec's move to done", but its ledger entry records only the precursor amendment. The move appears only in this spec and a sprint-status comment. Append a dated ledger line that records it and its limits.
> - [x] [Review][Patch] Resolved a55960f5 deferral still parses as an open high item [_bmad-output/implementation-artifacts/deferred-work.md:11089] — the entry now says "Resolved before this entry landed … filed as high" but keeps an open flat summary with no closure marker. Use the ledger's closure form (deferred-work.md:9760-9762): prefix the summary with `RESOLVED 2026-10-31 —` and add `status: done 2026-10-31`, so a sweep or `--migrate` does not import it as an open high deferral.
> - [x] [Review][Defer] Main is red again on the Platform owner pin, and no deferral tracks it [_bmad-output/implementation-artifacts/deferred-work.md:11090] — deferred: pre-existing, caused by e442544c outside Story 15.5. `python3 eng/dependency_graph.py --root . validate --commit <sha>` exits 1 at e442544c and c46c1fb5 with `github.com/hexalith/hexalith.platform@03a099bba258c37a8f16c8b2e842ae842b1ad6d6: consumer source projection owner pin changed`. CI 41246730936 for e442544c failed, and c46c1fb5's CI 41250039661 and Quality 41250039403 inherit it. The corrected entry says only "this entry does not track that".
> - [x] [Review][Defer] Activation handoff still says the a55960f5 drift is deferred and not repaired [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md:542] — deferred: the fix edits another spec. The 2026-10-31 release-ledger patch named the missing "ledger and handoff entries", but c46c1fb5 corrected only the deferred ledger, the release ledger and sprint-status. The handoff also never records Story 15.5's return to review, and this spec's intent requires appending to the handoff.
> - [x] [Review][Defer] Precursor amendment does not say it leaves the successor amendment unmet [_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md:731] — deferred: the fix edits another spec. The 2026-10-30 section sets two conditions: the spec "must not be promoted to done", and "Completing the successor requires a human amendment permitting renewed current-tuple qualification and the necessary Parties content/dependency-selection repair". The `Human amendment — 2026-10-31` section quotes both and "supersedes the 2026-10-30 condition" (singular). Its "does not" list omits renewed qualification and the Parties repair, so it can be read as that successor amendment. The human decision (option 1) granted only the bounded record closure.
> - [x] [Review][Defer] 4.7.2 record still describes 188d8b73's collector as current [_bmad-output/implementation-artifacts/spec-15-5-advance-the-published-baseline-to-4-7-2.md:504] — deferred: the fix edits another spec. Its resolution says the collector "accepts every `-`/`--`/`/`" spelling, and that record owns `CiGovernanceTests.cs` in its File List, but nothing points it to c46c1fb5's change.
>
> #### Rejected
>
> - Blind Hunter: c46c1fb5's local verification omits ordinary validation and InfrastructureGovernance — low: the fix edits this spec, and the red base it would show (e442544c) is already recorded in the resolution and deferred above.
> - Blind Hunter: seven rows of eight `dotnet msbuild` evaluations make the theory costly, so extract a string-only collector — low: all seven rows take 21.2 s, and the refactor is more than a direct correction.
> - Blind Hunter and Acceptance Auditor: the rejection rule contradicts the accepted patches — false: the precursor amendment was the human's option-1 decision recorded in the Decision row, and appending a review record to this spec is the workflow's own output, not a finding fix. The stale Quality 41023802429 `in_progress` state the auditor cites is real but is carried from the 2026-10-31 review, because its fix edits this spec.
> - Blind Hunter: rejected findings that are real defects are not tracked anywhere — false: each one is recorded with its reason in the 2026-10-31 Rejected list, and leaving them out of the deferred ledger is the workflow rule.
> - Blind Hunter and Acceptance Auditor: this spec moved to `done` without a Decision row or amendment section — low: the fix edits this spec, and the human decision is recorded and dated at the end of the 2026-10-31 resolution.
> - Blind Hunter and Acceptance Auditor: the File List and Footprint were not updated, and focused strict validation fails — medium, rejected because the fix edits this spec. `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md --base e442544c` exits 1 (four changed paths unlisted, two listed paths untouched), so the line-383 exit-0 claim does not cover the review delivery. The global validator exits 0.
> - Blind Hunter and Acceptance Auditor: the sprint-status round-3 comment and the deferral were corrected in place instead of stacked — false: the 2026-10-31 "Round-3 records" patch prescribed both in-place corrections. The stacked convention covers superseded but true comments, the removed clause was false, and the new dated comment and the deferral's "corrected 2026-10-31 by code review" say what changed.
> - Edge Case Hunter: a single-quoted value (`-p:Foo='4.7.1'`, `-p 'Foo=4.7.1'`) is mis-collected — false: the probe yields `'4.7.1` or an invalid `'Foo` property, so the live row fails loudly on the baseline assertion or the msbuild exit code. It never passes silently.
> - Edge Case Hunter: a quoted switch followed by an unquoted suffix is cut at the closing quote — low: it passes silently only when the quoted prefix equals the published baseline, no Gate 4 line does this, and modelling bash concatenation is more than a direct correction. The comment patch names it as unmodelled.
> - Acceptance Auditor: the verification record elides the Shell.Tests commands and records no commitlint run — low: the fix edits this spec, and the message passes local commitlint and hosted Commitlint 41250039616.
>
> ### Review resolution — 2026-11-01
>
> The decision resolved to option 2, and all six patches were applied to the
> working tree on HEAD c46c1fb540604f76ce6754437ba68c894007ca8f:
>
> - `CiGovernanceTests.cs`: the theory adds `'-p:{property}'` and
>   `--property {property}` rows. The collector comment now lists the modelled
>   spellings and names the unmodelled ones.
> - `test_pack_release_packages.py`: the real-tree release-line test packs
>   `PUBLISHED_BASELINE_VERSION` instead of `"4.7.2"`. The comment says that a minor
>   or major advance still moves the `v4.7` literals.
> - `deferred-work.md`: the checklist entry names the eleven release-line literals,
>   and the a55960f5 entry carries `RESOLVED 2026-10-31 —` and
>   `status: done 2026-10-31`. Four round-2 deferrals are appended.
> - `rel-ai-1-release-evidence-ledger.md`: a dated entry records this spec's move to
>   `done`, the Story 15.5 and REL-BASE-1 closure and its limits, and the open
>   owner-pin refusal.
> - `sprint-status.yaml`: REL-BASE-1 is `done` (closed 2026-11-01) with a reference
>   to this review, and a dated comment records the decision.
>
> Local verification:
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py`: 47 passed.
> - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --nologo -nodeReuse:false --disable-build-servers -p:NuGetAudit=false`:
>   0 warnings, 0 errors.
> - `tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests -method "Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary"`:
>   9 passed (20.2 s).
> - Mutation checks, each rebuilt and then run with the same `-method`: deleting the
>   `'{propertySwitch}[^']*'` alternative fails exactly the `'-p:{property}'` row,
>   and limiting whitespace to the short `p` form fails exactly the
>   `--property {property}` row. The file was restored byte-identically (SHA-256
>   compared), rebuilt and re-run green.
> - The same executable with `-class "Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests"`:
>   95 passed.
> - `python3 eng/validate-story-artifacts.py`: exit 0. `git diff --check`: exit 0.
>   All six edited files remain CRLF-only.
>
> `python3 eng/dependency_graph.py --root . validate --commit c46c1fb540604f76ce6754437ba68c894007ca8f`
> still exits 1 on the Platform 03a099bba258c37a8f16c8b2e842ae842b1ad6d6 owner pin
> (deferred above). No hosted run has observed these patches yet.
>
> By human decision on 2026-11-01, Story 15.5 and REL-BASE-1 close as `done`.
> Precursor owner acceptance stays open in the deferred ledger, outside the story.
> No publication, activation, owner or independent approval is granted.
>
>
> ## Code review round 3 — 2026-11-01
>
> Follow-up review of the fix delta 589d63aa1a91c9c602f4caa15deef48bcf035b0c,
> which applied the [round-2 code review](#code-review-round-2--2026-11-01) patches
> and closed Story 15.5. The diff is `git diff c46c1fb5 589d63aa` (34.321 kB; Blind
> Hunter floor min(floor(sqrt(34.321) + 1), 10) = 6). The later commits 5c8a89a0,
> 44453a45 and 1e1f3fde (gitlink syncs) and c092e8f9 (`fix(deps)`) are outside
> Story 15.5 and are excluded. Four independent reviewers ran at the parent model
> capability: Blind Hunter, Edge Case Hunter, Verification Gap and Acceptance
> Auditor. Every finding was verified against HEAD c092e8f9, whose reviewed paths
> are unchanged since 589d63aa, plus Git history, hosted runs and local probes
> before triage.
>
> ### Review Findings
>
> - [x] [Review][Decision] Epic 15 stays `in-progress` although all seven of its stories are `done` — 589d63aa closed Story 15.5, the last open Epic 15 story: 15-1 through 15-7 are `done`, and `epics.md` lists no Story 15.8. The status file's rule is "in-progress → done: Manually when all stories reach 'done' status" (sprint-status.yaml:17), and `epic-15: in-progress` (line 224) has no dated comment explaining the hold. The file has precedents for both choices: epic-14 is `done` while its retrospective stays `optional`, and epic-12 moved to `done` after its retrospective was accepted. Options: (1) set `epic-15: done` now with a dated comment, leaving `epic-15-retrospective: optional`; (2) keep `epic-15: in-progress` until the retrospective runs, with a dated comment saying so. Resolved 2026-11-01: human decision, option 2. Epic 15 stays `in-progress` until its retrospective runs; a dated sprint-status comment records the hold (patch below).
> - [x] [Review][Patch] Record the Epic 15 hold [_bmad-output/implementation-artifacts/sprint-status.yaml:224] — apply the option-2 decision: above `epic-15: in-progress`, add a dated comment saying that all seven Epic 15 stories are `done` and that, by human decision, the epic stays `in-progress` until `epic-15-retrospective` runs. No story status changes.
> - [x] [Review][Patch] Theory rows still do not pin the case-insensitive switch match [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2012] — `propertySwitch` matches `(?i:p|property)` (line 2109), but all nine rows are lowercase, so narrowing it to `(?:p|property)` keeps every row green. Two independent probes on SDK 10.0.403 show that `dotnet pack` applies `-P:Foo=X`, so an uppercase later override would reach ApiCompat while the live row still evaluates 4.7.2. 589d63aa's subject says "pin every Gate 4 collector branch". Add `[InlineData("-P:{property}", "4.7.1")]`. The tab delimiter and the embedded-quote value segment also have no row. They stay unpinned: no Gate 4 line uses a tab, and a mis-collected quoted value evaluates `PackageValidationBaselineVersion` as empty (probed), which fails the live row loudly.
> - [x] [Review][Patch] Collector comment omits case-insensitivity and lists a quoted whitespace form that pack rejects [tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2088] — it says the collector accepts "the property-switch spellings `dotnet pack` applies" and names "`p` or `property`" without case. The quoted branch also accepts whitespace, so it collects `"-p Name=Value"`, which pack rejects (MSB1001, round 2); that form fails loudly. Say "`p` or `property` in any case", and state that a quoted switch with whitespace before its value is collected although pack rejects it.
> - [x] [Review][Patch] Release-line checklist omits the ledger's own `currentRelease` sites [_bmad-output/implementation-artifacts/deferred-work.md:11084] — the amended entry names only the eleven `v4.7` literals in `tests/eng/test_pack_release_packages.py`. A minor or major advance also moves `docs/diagnostics/compatibility-suppressions.json:3` (`"currentRelease": "v4.7"`), `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs:701` (`ShouldBe("v4.7")`) and the diagnostics README's "active `v4.7` ledger" (`docs/diagnostics/README.md:7`). Add them to the entry's added sentence.
> - [x] [Review][Patch] Hotfix comment does not say that a ledger release-line advance also breaks the derived real-tree candidates [tests/eng/test_pack_release_packages.py:40] — the candidates derive from the baseline only. When `currentRelease` opens the next line while the baseline stays one line behind, which the policy permits, `run_plan(PUBLISHED_BASELINE_VERSION, release_policy=True)` (line 120) and `validate_release_policy(ROOT, HOTFIX_VERSION)` (line 304) fail with "does not match currentRelease" (`eng/release_compatibility.py:401-404`), even after the `v4.7` literals move. Say so in the comment.
> - [x] [Review][Patch] Sprint-status header date was not advanced [_bmad-output/implementation-artifacts/sprint-status.yaml:2] — 589d63aa moved `last_updated:` to `11-01-2026 07:46` but left `# last_updated: 2026-10-31`. The eight previous status commits kept the two in step. Set the header to `# last_updated: 2026-11-01`.
> - [x] [Review][Patch] An open deferral still names unblocking Story 15.5 as its purpose [_bmad-output/implementation-artifacts/deferred-work.md:11071] — the resumed-review entry asks maintainers to finish its work "before an authorized successor can unblock Story 15.5", and 589d63aa closed that story. A sweep can read the entry as moot and close work that is still open. Append a dated note under this review's deferred heading: Story 15.5 closed on 2026-11-01 by human decision, the line-11071 entry and the owner-acceptance entry (line 11096) stay open outside the story, and only line 11071's "unblock Story 15.5" purpose is obsolete.
> - [x] [Review][Patch] The 4.7.2 forward-pointer deferral misses 589d63aa [_bmad-output/implementation-artifacts/deferred-work.md:11113] — it names only c46c1fb5, but 589d63aa changed the same theory and collector comment again. Name both commits.
> - [x] [Review][Defer] No hosted run has executed the c46c1fb5 or 589d63aa test changes, or Gate 4, since e442544c [.github/workflows/quality.yml:162] — deferred: pre-existing, caused by the Platform owner-pin refusal already deferred as high. Quality fails "Prepare exact governance catalog objects" and skips every Gate 2b–4a step: 41250039403 at c46c1fb5 (failure), 41282260584 at 589d63aa (that step failed, run cancelled) and 41289068705 at HEAD c092e8f9 (failure). Push CI does not run Shell.Tests. The last executed Gate 4 is Quality 41229072509 at 6811bfd6 (success). Neither the high deferral nor the release-ledger closure entry says that these gates are skipped. Ordinary validation at HEAD now refuses Platform 55592ec3a57e26d11928971d5e04d9e50235a959, moved by 1e1f3fde, instead of 03a099bb.
> - [x] [Review][Defer] The activation handoff and the repair record neither Story 15.5's return to review nor its closure [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md:508] — deferred: the fix edits other specs. This spec's frozen intent requires appending to "the repair, activation handoff, release ledger and deferred ledger". The handoff's last section is the 2026-10-31 precursor round-3 resolution, and the repair's last section is dated 2026-10-30; neither has a 2026-11-01 entry. The round-2 deferral (deferred-work.md:11107) covers only the handoff and only the return to review.
>
> #### Rejected
>
> - Blind Hunter, Edge Case Hunter and Acceptance Auditor: the File List and Footprint omit this delivery's paths, and focused strict attribution now fails for good — medium, rejected because the fix edits this spec (carried from round 2). `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md --base c46c1fb5 --candidate 589d63aa` exits 1: 589d63aa is `interleaved` with three unowned paths (`sprint-status.yaml`, `CiGovernanceTests.cs`, `test_pack_release_packages.py`). With Story 15.5 `done`, no later delivery will reconcile it.
> - Blind Hunter and Acceptance Auditor: the verification record is inconsistent (nine rows in 20.2 s against seven in 21.2 s at "about 3 s" each), records the mutations only in prose and has no commitlint evidence — rejected: the fix edits this spec. The timings are run-to-run variance, and the pinned commitlint CLI accepts 589d63aa's message with 0 problems and 0 warnings.
> - Acceptance Auditor: the ledger says "the same human decision of 2026-10-31" moved this spec to `done`, but the 2026-10-31 Decision row offered only precursor options — maybe-false, low: the 2026-10-31 sprint-status comment records both moves in one human decision ("the precursor stays done (amendment) and the qualification spec is done"). Settling it needs the 2026-10-31 decision itself.
> - Blind Hunter and Acceptance Auditor: REL-BASE-1 closes on the superseded 4.7.1 receipt — false: `reconciled` and `evidence` are the dated reconciliation receipt, the same shape as UX-A through UX-F. The `done` receipt is the new `ref:` to the round-2 review, which leads to the 4.7.2 record.
> - Verification Gap: the high owner-pin deferral names 03a099bb, but main now refuses on 55592ec3 — false as a defect of this delta: validate still prints 03a099bb at 589d63aa, and the deferral asks for a renewed "Platform owner pin", not one SHA. 55592ec3 came from 1e1f3fde after this delta; the hosted-gates deferral above records it.
> - Blind Hunter: the owner-acceptance deferral (deferred-work.md:11096) still says it "has no tracker" — false: the round-2 Decision named exactly that, and option 2 chose to carry owner acceptance by that entry alone.
> - Acceptance Auditor: deferred-work.md:11026 still targets the closed story — false: it names no Story 15.5 target, and "the current request's passing-local-gates PR prerequisite remains unmet" is still true.
> - Edge Case Hunter: derive the real-tree candidates from `currentRelease` so that a ledger line advance keeps them green — low: the failure is loud, it occurs only at a ledger line advance, and the derivation is more than a direct correction. The comment patch above names the case.
>
> ### Review resolution — 2026-11-01
>
> The decision resolved to option 2, and all eight patches were applied to the
> working tree on HEAD c092e8f91ebb670fad4ab959f2d3c8e13d809e0f, whose reviewed
> paths are unchanged since 589d63aa:
>
> - `sprint-status.yaml`: a dated comment above `epic-15: in-progress` records the
>   hold until `epic-15-retrospective` runs. The header reads
>   `# last_updated: 2026-11-01`, and `last_updated:` reads `11-01-2026 15:17`. No
>   story status changes.
> - `CiGovernanceTests.cs`: the theory adds a `-P:{property}` row. The collector
>   comment says that `p` or `property` matches in any case, and that a quoted switch
>   with whitespace before its value is collected although pack rejects it.
> - `test_pack_release_packages.py`: the comment says that the real-tree candidates
>   do not follow the ledger, so a `currentRelease` line advance ahead of the
>   baseline fails the real-tree release-policy plan test and the hotfix-candidate
>   test.
> - `deferred-work.md`: the checklist entry names the three ledger release-line
>   sites, and the 4.7.2 forward-pointer entry names 589d63aa as well as c46c1fb5. A
>   dated note under this review's deferred heading says that only line 11071's
>   "unblock Story 15.5" purpose is obsolete, and that it and the owner-acceptance
>   entry stay open outside the story.
>
> Local verification:
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py`: 47 passed.
> - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --nologo -nodeReuse:false --disable-build-servers -p:NuGetAudit=false`:
>   0 warnings, 0 errors.
> - `tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests -method "Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary"`:
>   10 passed (31.0 s).
> - Mutation check, rebuilt and run with the same `-method`: replacing
>   `(?i:p|property)` with `(?:p|property)` fails exactly the `-P:{property}` row (9
>   passed, 1 failed). The line was restored, `git diff` shows only the patch lines,
>   and the file was rebuilt.
> - The same executable with `-class "Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests"`
>   on the restored file: 96 passed.
> - `python3 eng/validate-story-artifacts.py`: exit 0. The focused `--story` form
>   still exits 1 on the File List gap rejected above (carried). `git diff --check`:
>   exit 0. All five edited files remain CRLF-only, and `sprint-status.yaml` parses.
>
> `python3 eng/dependency_graph.py --root . validate --commit` still exits 1 at
> c092e8f9 on the Platform 55592ec3a57e26d11928971d5e04d9e50235a959 owner pin
> (deferred above). No hosted run has observed these patches yet.
>
> By human decision on 2026-11-01, Epic 15 stays `in-progress` until its
> retrospective runs, and Story 15.5 stays `done`. No publication, activation, owner
> or independent approval is granted.
>
> ## Hosted governance qualification — 2026-11-01 (E15R-AI-1)
>
> Epic 15 retrospective action E15R-AI-1 closes the two deferrals that kept this
> record's hosted gates unexecuted. The seal transitions were human-authorized. No
> policy rule, guard, selector or workflow changed.
>
> Seal transitions:
>
> - fdb61860e6eea6ce8f8bfb0bc3d6235406f7f222 resealed Platform
>   55592ec3a57e26d11928971d5e04d9e50235a959. That commit pinned Builds
>   74c1bc5ca68bc9856a5fa7d06323f60a0b48b604 and EventStore
>   9a962a1be8cdc0df814a63254eed0fca77328e54, two local sync commits that never
>   reached GitHub. CI
>   [41328585991](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41328585991)
>   at dbc846fa603fc861e312e00499b3a267b73fd524 passed build-and-test but failed
>   dependency-governance with `failed to acquire exact approved commit 74c1bc5c…:
>   not our ref`.
> - 1a4761d831bf51edb8c55ca7eba1fa66932f96f0 moved all nine root submodules to the
>   head of their main branches and resealed the Platform row: owner
>   4c43913231b54214b40574d02ce5ed5ed30c470d, Builds
>   17616d439b36957a7c5da078e293e598bb339790, and the inventory and root-selector
>   digests. The `.gitmodules` digest, canonical sources, inventory-only identities
>   and consumer configuration are unchanged. Every nested pin of the selected
>   commits is on its own repository's main branch.
> - 4436dd53643e3b9a8de121f231303744a51cb0f1 advanced EventStore to
>   69c0276a21bf0a9204593d69ea7f2f9e058aa109 and Tenants to
>   01803dc080d8c397450acc5dc7da3cc094d5ef00, and
>   78ba5c24cdad39bb3cf7b6b7926dadfaebd5670b renewed `root_selectors_sha256`.
> - Each later push cancelled the runs of the one before it (cancel-in-progress):
>   the seal pushes and the docs commit edb541bcd143c927964d068dc7361662489ac40e.
>
> Hosted proof on the non-seal descendant 0c9012a61a53519db160c7127a0c677c7e03b772
> (event base 78ba5c24):
>
> - CI
>   [41330569875](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41330569875):
>   success. dependency-governance passed "Collect exact graph diff and
>   affected-module proof", "Create exact-source release proof", "Create AD-13
>   dependency-release-handoff" and "Enforce dependency-governance result".
> - Quality
>   [41330569491](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41330569491):
>   build-and-test success. Every step from Gate 1 to Gate 4a executed and
>   succeeded, including "Prepare exact governance catalog objects", every Gate 2b
>   step ("Infrastructure governance and telemetry contracts", "Release suppression
>   lifecycle tests" and the rest), Gate 2c, Gates 3a–3d, Gate 4 "Library Package
>   Validation (ApiCompat baseline)" and Gate 4a "Adopter proof kit smoke". The
>   `test-results` artifact records all 10
>   `CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary` rows as
>   Passed: the null row, the c46c1fb5 and 589d63aa spellings, and the bd189a4e
>   `-P:{property}` row.
> - The Quality run's conclusion is still failure, because the separate
>   `epic9-live-acceptance` job failed "AppHost rejects invalid bearer tokens":
>   every advertised EventStore endpoint timed out. That job passed at 589d63aa
>   (Quality 41282260584) and has failed since 1e1f3fde (Quality 41283830089),
>   which is before both reseals. It is deferred in `deferred-work.md`.
>
> Local verification before the pushes:
>
> - `python3 eng/dependency_graph.py --root . acquire-catalogs --event-base <push base> --candidate <sha>`
>   and `validate --commit <sha>`: exit 0 for edb541bc over 1a4761d8, and for
>   0c9012a6 over 78ba5c24. With base dbc846fa, 1a4761d8 is refused with
>   `consumer source projection owner pin changed`, as designed.
> - The CI pair `acquire` then `diff --event push` for edb541bc over 1a4761d8: ok,
>   0 changes.
> - `python3 -m pytest tests/eng/test_dependency_graph.py`: 143 passed.
> - `dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release`: success.
>
> E15R-AI-1 stays `open` in sprint-status until the human decision. No
> publication, activation, owner or independent approval is granted.

### spec-15-5-reconcile-the-activation-handoff.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-reconcile-the-activation-handoff.md)

> title: 'Story 15.5: Reconcile the Activation Handoff'
> type: 'chore'
> created: '2026-10-29'
> status: 'done'
> route: 'oneshot'
> story_id: '15.5'
> story_key: '15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline'
> baseline_commit: '7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-15-context.md'
>
>
> <frozen-after-approval reason="bounded continuation of the requested story; existing approved intent preserved">
>
> ## Intent
>
> **Problem:** Story 15.5 already selects published 4.7.1 and has a completed
> later-base policy-activation record, but the release ledger ends with the
> original refused transition. Its handoff needs to distinguish that historical
> refusal, the subsequent activation, and the current checkout's verification.
>
> **Approach:** Append a dated handoff to the existing release ledger linking the
> completed implementation and activation. Check the latest published identity,
> existing compatibility policy, and committed activation transition. Record
> current CI and local graph limitations explicitly. Refresh the stale Epic 15
> context through the existing workflow. Retain the baseline, dependencies,
> configuration, historical evidence and separately owned approvals. Keep the
> numbered story and REL-BASE-1 at review; this continuation records verification,
> not maintainer acceptance or a repair of independently owned catalog/CI work.
>
> </frozen-after-approval>
>
> ## Implementation Notes
>
> - Investigation found no missing baseline implementation: the policy constant,
>   XML baseline sites and Quality coordinates already select 4.7.1. No intent
>   gaps, irreversible operations or new APIs. Footprint: the append-only release
>   ledger, regenerated Epic 15 context, this continuation record, and review-driven
>   handoffs for inherited CI failures in the existing deferred-work ledger.
> - Reuse `eng/release_compatibility.py`, the eight-package
>   `eng/release-package-inventory.json`, existing policy tests,
>   `eng/dependency_graph.py` and `eng/validate-story-artifacts.py`. Add no scanner,
>   test harness, reconstructed package, or committed evidence bundle.
> - Original specs and their baselines remain unchanged. The previous Story 15.4
>   continuity preserves publication validation, complete File Lists, catalog-owned
>   Fluent selection and independent approval gates. The context refresh restores
>   source-supported privacy and exact Fluent approval constraints.
> - Fresh GitHub release metadata reports immutable v4.7.1, ID 426062933,
>   published 2026-10-27T22:38:59Z. Its three recorded JSON asset digests still
>   match the prior ledger citations. Fresh inventory-derived NuGet index/HEAD
>   requests find all eight latest stable versions at 4.7.1 with HTTP 200.
>   This is availability/metadata verification, not a new package-byte audit.
> - `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py`
>   — exit 0, 60 passed in 4.455s. The existing seven passing real ApiCompat packs
>   remain attributed to the approved advancement; no new pack run is claimed.
> - `python3 eng/dependency_graph.py --root . diff --event push --event-base 0b469e03c5ae81cf6756f7cd8f2f78df7074514c --candidate cde40df71ebcef6c6c74c25a5a5644bebef3fc17`
>   — exit 0. This actual committed descendant uses the already-landed prior
>   policy; preserve the original earlier-base refusal. Current HEAD validation
>   separately exits 1 because catalog object
>   a9455fb3b57a65233020f4b3fc61426514521d7c is absent from the root Builds object
>   store. No dependency/object acquisition or nested-submodule initialization
>   is performed to mask the ordinary command's result.
> - Current HEAD's exact CI/Quality attempt-1 reads report failure; Quality's
>   Gate 4 is skipped. Record the bounded failures and links in the handoff.
>   Do not substitute release-publication runs or historical packs for those gates.
> - Logs/availability results stay in disposable local scratch:
>   `/tmp/fc-15-5-handoff-20261029-w3jwgj9i/`. Final hygiene, ownership,
>   documentation checks and independent review are recorded below.
>
> ## File List
>
> - `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
> - `_bmad-output/implementation-artifacts/epic-15-context.md`
> - `_bmad-output/implementation-artifacts/deferred-work.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
>
> ## Verification
>
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`
>   — exit 0, documentation validation passed. DocFX/snippet generation is
>   unchanged; no fresh compilation or publication is claimed.
> - `python3 eng/validate-story-artifacts.py` and
>   `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
>   — both exit 0 before review. Recheck after the documentation corrections.
> - `git diff --check` — exit 0 before review; all changed Markdown uses CRLF.
>   Ledger history is preserved as an unchanged prefix after repository newline
>   normalization. No production/configuration file changed.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/fc-15-5-handoff-20261029-w3jwgj9i/commit-message.txt --verbose`
>   — exit 0, zero problems/warnings. Installed CLI 21.2.2 matches package-lock.
>   Successful output is `commitlint.log` in that local scratch directory.
>
> ### Read-only query reproduction
>
> The GitHub connector's `github_fetch` was invoked with `url` set to each of:
>
> - `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/releases/latest`
> - `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs?head_sha=7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6&per_page=30`
> - `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/40884129895/attempts/1/jobs?per_page=100`
> - `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/40884129344/attempts/1/jobs?per_page=100`
>
> `github_fetch_workflow_job_logs` used `repo_full_name=Hexalith/Hexalith.FrontComposer`
> and `job_id=123483171783` / `123483170149`. These establish the failure details
> and exact skipped Gate 4; `hosted-observations.json` retains bounded API fields
> in local scratch. They do not establish CI for this later documentation commit.
>
> The actual inventory-derived NuGet query was:
>
> ```bash
> python3 - <<'PYQUERY'
> import concurrent.futures, json, pathlib, urllib.request
> root=pathlib.Path('.')
> rows=[r for r in json.loads((root/'eng/release-package-inventory.json').read_text())['packages'] if r['packable']]
> def check(row):
>  name=row['package_id']; p=name.lower(); base=f'https://api.nuget.org/v3-flatcontainer/{p}'
>  with urllib.request.urlopen(base+'/index.json',timeout=20) as response:
>   versions=json.load(response)['versions']
>  stable=[v for v in versions if '-' not in v]
>  latest=max(stable,key=lambda v:tuple(map(int,v.split('.'))))
>  url=f'{base}/4.7.1/{p}.4.7.1.nupkg'
>  with urllib.request.urlopen(urllib.request.Request(url,method='HEAD'),timeout=20) as response:
>   status=response.status
>  return {'package':name,'latest_stable':latest,'baseline':'4.7.1','http_status':status,'index':base+'/index.json','endpoint':url}
> with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
>  result=list(pool.map(check,rows))
> path=pathlib.Path('/tmp/fc-15-5-handoff-20261029-w3jwgj9i/nuget-availability.json')
> path.write_text(json.dumps(result,indent=2)+'\n')
> for r in result: print(r['package'],r['latest_stable'],r['http_status'])
> assert all(r['latest_stable']=='4.7.1' and r['http_status']==200 for r in result)
> PYQUERY
> ```
>
> Result: exit 0; eight rows, all latest stable 4.7.1 / HTTP 200. The scratch
> parent must exist before replay. This is the recorded one-off read-only query,
> not a new compatibility scanner or a CI live-feed dependency.
>
> ## Review Triage Log
>
> Blind Hunter completed independently; Edge Case Hunter and Verification Gap
> were skipped by the oneshot route. All five findings were checked directly:
>
> - BH-1 — medium / patch: the completion record still left checks/review pending.
>   Added exact documentation, ownership, hygiene and commitlint results outside
>   the frozen intent; final post-correction results follow.
> - BH-2 — low / patch: publication/availability observations omitted query inputs.
>   Added actual connector URLs/job IDs and the executed inventory-driven Python
>   query. Earlier publication-byte audits remain separately attributed.
> - BH-3 — medium / patch: current catalog/CI failures had no explicit handoff.
>   Appended two focused deferred-work records, linked from the release ledger,
>   with responsible maintainer roles, exact failures and closure criteria. Both
>   are inherited failures outside this documentation continuation; no repair is
>   claimed. Their original hosted attempts remain authoritative.
> - BH-4 — medium / patch: context omitted Shell's DEBUG build gate and missing
>   IHostEnvironment refusal. Confirmed in customization documentation and restored
>   both conditions without changing runtime behavior.
> - BH-5 — medium / patch: Fluent decision lacked its dated receipt and exact
>   candidate/Builds binding. Restored the 2026-10-21 receipt link and the rule that
>   equal versions across revisions transfer no approval evidence.
>
>
> ### Final local disposition
>
> All five review corrections are complete. Post-correction documentation validation
> and both global/focused artifact commands above exit 0; `git diff --check` exits
> 0. Both existing ledgers retain their complete historical prefixes; the owned
> Markdown newline checks pass. No new tests were needed for these documentation
> corrections, and the already-passing 60 policy tests were not rerun.
>
> The continuation is done as a documentation handoff. Story 15.5 and REL-BASE-1
> remain at review; both in-progress and final review workflow synchronizations
> preserve their already-later/current review state without editing sprint status.
> The current-source CI failures and skipped ApiCompat gate remain explicit. Two
> inherited CI blockers are deferred to their responsible maintainer roles; no
> baseline, runtime, dependency, policy or public API repair is claimed.
>
>
> ## Documented Unrelated Changes
>
> - `.config/dotnet-tools.json` — concurrent DocFX 2.78.5 to 2.81.0 update in
>   `9591708e442439dbf5b223685ac5f7fea5a58b80`, merged by
>   `7e2702791451f3dd0e72e961d6993ed6f2650c61`; outside this handoff and preserved.
>
> ### Concurrent delivery during finalization
>
> The final pre-commit guard detected that another session advanced main through
> that DocFX merge and then committed all four handoff documents as
> `a2ed597bfbf3e178928144963ad8c9cb63077b3c`. This session's prepared commit was
> not executed. The landed content matches the reviewed worktree, and the
> working tree was clean. Earlier source-specific observations above remain
> attributed to invocation source 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6;
> no graph/CI result is projected onto these later commits.
>
> Global artifact validation still passes. The legacy focused check then failed
> because the independently committed DocFX path was not declared; the unrelated
> entry above repairs that path accounting without changing this story's File
> List or original baseline. Separately,
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md --candidate a2ed597bfbf3e178928144963ad8c9cb63077b3c`
> exits 1: external delivery a2ed597bfbf3e178928144963ad8c9cb63077b3c is
> `story-id=no-match`, `disposition=unmapped`, and its four delivery paths are
> `listed-unowned`. Exact output: `concurrent-delivery-strict.log` in local scratch.
> No history rewrite, non-owning exemption, baseline movement or passing strict
> classification is claimed. This is an additional review limitation, not an
> accepted human disposition. This session's final follow-up records only this
> concurrency/accounting result and uses the already-validated Story 15.5 message.
>
>
> ### Authorized CI-blocker repair continuation — 2026-10-29
>
> The user subsequently authorized repair of the two deferred CI blockers. The
> [new bounded repair](spec-15-5-repair-verification-blockers.md) records the exact
> commands, counts and source attribution. This append preserves the original
> frozen intent, baseline 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6, File List,
> historical refusals and concurrency findings above.
>
> Before changes, HEAD and hosted main both remained
> 2fcb1e9b5802ed32fc387680c6e42369130e0384 with a clean root worktree.
> [CI 40921392978, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40921392978/attempts/1)
> and
> [Quality 40921392023, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40921392023/attempts/1)
> reproduce the same two blockers; hosted Quality Gate 4 remains skipped.
>
> The graph engine now has explicit `acquire-catalogs` preparation, invoked before
> Quality governance. It reads bounded committed base/candidate inventories under
> the active event-base policy, acquires only missing exact Builds catalog commits
> from the policy identity's canonical remote, and verifies the requested objects
> and catalog blobs. Graph/validate stay offline; no trust, projection or semantic
> guard is weakened. Local acquisition of a9455fb3b57a65233020f4b3fc61426514521d7c
> succeeded without checkout or nested initialization. Root Builds remains
> at e38700b3a8de8ef57342688e9dfbbe3f573201ff with unchanged catalog bytes.
> Testing's expectation alone now matches catalog-selected localization 10.0.14.
>
> Local repair results after review: 32 projection/acquisition/workflow regressions
> passed; the broader Python dependency/guard suite ran 427 cases (425 passed,
> 2 skipped); 60 release
> policy regressions passed; Testing and Contracts.UI boundary classes passed
> 5/5 and 4/4, including real clean consumers. The existing seven-library Quality
> ApiCompat lane passed locally against 4.7.1. CLI packing and all eight package
> boundary validations passed. Both additional PackageReference-only consumers
> restored and built with zero warnings/errors. These are fresh local results for
> the repair worktree rooted at 2fcb1e9b5802ed32fc387680c6e42369130e0384.
>
> The missing-object repair exposes a further existing fail-closed condition:
> ordinary committed-source validate and actual-parent push diff now both exit 1,
> `consumer projection root source selectors changed`. The selected current Builds
> and root selector tuple disagree with the existing projection seal. That seal
> and all selections are preserved. The infrastructure/CI governance run exits 1:
> 106 total, 104 passed, 2 failed. One is this selector guard; the other is a local
> pre-existing `tests/e2e/node_modules/node_modules` self-link causing
> `Too many levels of symbolic links`. No full-governance success is claimed.
>
> The concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c strict command above was
> rerun and still exits 1 with `story-id=no-match`, `disposition=unmapped` and the
> four `listed-unowned` paths. Neither its disposition nor either original story
> baseline is changed. Fresh local successes do not establish passing hosted CI,
> close either deferred blocker's hosted closure conditions, or grant any
> independent approval. Story 15.5 and REL-BASE-1 remain at review.
>
>
> ### Clean governance and source-authority continuation — 2026-10-30
>
> The [new qualification record](spec-15-5-qualify-the-governance-transition.md)
> continues this repair without changing its frozen intent, baseline, historical
> results or completed bounded-repair disposition. It records every exact command,
> source tuple, first/final environment result and remaining prerequisite.
>
> HEAD/hosted main initially matched f3fef9f2dad49638521d7bc2fd3bf43c8056b516.
> While this task was read-only, an external commit
> e7e892b6ed584501f6dd18e11acd299948c0113f recorded the existing Platform pointer
> and landed locally/remotely. Clean qualification is pinned to that source and its
> actual parent f3fef9f2dad49638521d7bc2fd3bf43c8056b516. This task made no change
> to dependency selections or unrelated workspace content.
>
> The active policy still authorizes Platform b742b1b7a496ac72d6961ca6db5213d3df42d234,
> root Builds 81225bcb6151c38ae891abd9110af17385e1b3b9 and root selector digest
> ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef. The exact
> current tuple selects Platform a8e6276b512186b1e9e35160b8c150a50a17f789 and Builds
> 0b17f8022cdc23b8b242b000f5b2aa15580184ac, root selector digest
> b6534b18c7f4462366def97b1a0e5e79d1224e17c3543833de3042895dc4a40d. Helper bytes,
> configuration and .gitmodules still match, but the inventory and root tooling
> source differ. No hashes were refreshed. AD-12 requires a reviewed inactive
> precursor to land before a later event can use that prior policy; candidate
> self-authorization and a scratch base remain forbidden. The ordinary current
> validate, actual-parent diff and catalog preparation all exit 1 on the owner pin.
>
> Clean checkout plus lockfile-only npm installation avoids the recorded self-link:
> infrastructure/CI governance is 105/106, with the projection guard the sole failure.
> The 427-case Python suite passes with two skips, 60 release regressions pass,
> Testing/Contracts.UI boundary classes pass 5/5 and 4/4, all seven existing ApiCompat
> library packs pass against 4.7.1, all eight package validations pass, and both
> additional fresh package-only consumers restore/build. No new suppression, guard
> change or nested initialization occurs. Exact logs are local scratch in
> `/tmp/fc-15-5-governance-20261030-zqwjdxk5/`.
>
> [CI 41023803195 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023803195/attempts/1)
> passes its build/test job but fails dependency governance; [Quality 41023802429
> attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023802429/attempts/1)
> fails catalog preparation. Both reach actual-base Platform 2cbb8a68d277bdd55e321972b8aa11ef015fc54e's
> owner-pin refusal. Hosted infrastructure and ApiCompat remain skipped. These are
> existing push runs of e7e892b6ed584501f6dd18e11acd299948c0113f, not PR results.
>
> The relevant local gates remain failed, so no PR/push/merge is made under the
> user's passing-gates prerequisite. Story 15.5 and REL-BASE-1 remain at review;
> all independent approvals retain their dispositions. Strict attribution for
> concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c was rerun and remains exit 1:
> story-id=no-match, disposition=unmapped, four listed-unowned paths. No exemption
> or reinterpretation is introduced.
>
> Review-qualified observation at 2026-10-30 08:20:37 UTC: CI 41023803195
> attempt 1 is completed/failure; Quality 41023802429 attempt 1 remains in_progress
> without an overall conclusion, while its build-and-test job 123957050415 is
> completed/failure with infrastructure and ApiCompat skipped. The current Platform
> also selects nested Builds 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9, whose catalog
> object is absent locally; its digest is unavailable and no remote absence is
> inferred. This remains an exact-metadata prerequisite after authorized policy
> activation. The qualification record now contains full diagnostic code, actual-base
> coordinates, named skip reasons and a verified archive outside temporary storage
> with its checksum/retrieval path. No failed gate, old attribution failure or
> independent approval is reclassified.
>
>
> ### Story 15.5 inactive precursor preparation — 2026-10-30
>
> The [new bounded precursor](spec-15-5-prepare-the-inactive-policy-precursor.md)
> uses starting HEAD b1d89648ae6feed1c89e48c265de013e1507fa97 and real remote-main
> base e7e892b6ed584501f6dd18e11acd299948c0113f. The existing qualification commit
> and unrelated dirty Platform checkout aa8c66edc782b1735539e60b2b949f7f4015e3e3
> are preserved. Only four fields of the Platform projection are proposed: owner
> and raw inventory for a8e6276b512186b1e9e35160b8c150a50a17f789, actual root Builds
> 0b17f8022cdc23b8b242b000f5b2aa15580184ac and the sealed nine-root selector tuple.
> The supporting record compares all root and Platform inventory selectors, both
> unchanged helper blobs, unchanged consumer configuration and substantive
> 25-file Builds.Tooling changes. No dependency selection, catalog, trust,
> expectation, evaluator or validation guard changes.
>
> Exact Builds 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9 was acquired into an
> isolated root Builds object store from the canonical URL with no recursive fetch,
> checkout or nested initialization. Its raw catalog SHA-256 is
> fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10. This resolves
> the historical locally-missing metadata observation; it grants no projection,
> source, catalog-adoption or runtime authority.
>
> Explicit candidate-policy validation now reaches an independent Parties
> committed-source refusal: at e2528a5d5853641f2b38e5e2e34bb02c0cc4be23, the
> retained-source-mapping/pinned-tree/Props/Directory.Packages.props artifact
> contains 307 direct PackageVersion rows, violating the existing all-tracked-file
> inheritance guard. The full path, exact blob hash and command are in the new
> record. No fixture exception or policy weakening is introduced. The user's
> exception permits only the expected actual-base refusal; candidate validation
> still blocks a draft PR. No activation or remote publication is claimed.
>
> CI 41023803195 attempt 1 and Quality 41023802429 attempt 1 on
> e7e892b6ed584501f6dd18e11acd299948c0113f are both completed/failure at the
> 2026-10-30 09:23:49 UTC pre-edit observation. CI's build/test job passed, but
> its dependency gate failed; Quality failed catalog preparation and skipped
> infrastructure/ApiCompat. These existing push results are not precursor PR
> verification. All independent approvals and Story 15.5/REL-BASE-1 remain at their
> previous dispositions. Concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c's
> strict no-match/unmapped/four-listed-unowned failure remains explicit and open.
>
>
> Local committed precursor f75d774d281aa6d4764d9576597ff98ecfbaa3a7 has policy
> SHA-256 1d55bd290472beb0b8ef5fc44437c0ecea57d8df49330cf02e9e69d9832255d1.
> The 427-case focused suite passes (425 passed, two optional integrations skipped),
> and the clean Shell build passes with zero warnings/errors. Ordinary committed
> validation fails the independent Parties retained-catalog rule; infrastructure/CI
> governance is 105/106 with the same sole failure. Actual remote-main PR diff,
> local direct-parent push diff and actual-base acquire-catalogs each exit 1 at the
> preserved old projection owner pin. The actual-base refusal is expressly
> permitted for a precursor PR and remains failed evidence; the separate candidate
> failure is not permitted, so no draft PR/push is made. Strict attribution for this
> new continuation passes at the local commit; that does not alter concurrent
> a2ed597bfbf3e178928144963ad8c9cb63077b3c's strict failure. Full exact commands,
> source review and limits are in the new record; no remote success is inferred.
>
>
> A later live-base observation supersedes the initial remote-main coordinate:
> at 2026-10-30 09:34:14 UTC, remote main is
> 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15 and original-workspace HEAD is
> 12dd17c92d023735ea77fe2840bee00581b851b9. These externally created commits
> record Platform aa8c66edc782b1735539e60b2b949f7f4015e3e3 and are preserved.
> The local precursor remains pinned to its reviewed initial b1/a8e tuple; it does
> not include the newer main commit (merge base remains e7) or authorize its owner.
> The live target-base diff exits 1 at aa8c66ed's old-policy owner-pin guard, before
> candidate/ancestry checks. Carrying the proposal forward requires renewed tuple
> and ancestry review as well as resolving the independent Parties candidate
> failure; no silent rehash or rewrite is made. CI 41033896935 and Quality
> 41033896567 on new main are in_progress at 09:34:15 UTC, without inferred
> conclusions. No precursor PR, push, merge, activation or approval is claimed.
>
>
> Independent precursor review found six documentation/receipt gaps, all addressed
> without policy/guard changes. Upstream candidate prerequisite DW-1988 is open
> with owner roles and explicit repair/review/validation completion criteria. Exact
> receipts are retained outside /tmp at
> `/home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261030/precursor-receipts.tar.gz`,
> SHA-256 `2c91b227148d46b97a1b0c24af2554c67e4ff95dc49b0e63011b9029b36f844f`, with a verified per-member manifest and retrieval
> instructions in the new precursor record. This is machine-local retention, not
> hosted release evidence. Its final-results/ annex separately records final
> commit/ownership/hygiene and committed-source/live-base results. The precursor
> remains unpushed and in-review; all Story 15.5 and independent approval blockers
> remain explicit. The historical qualification record is unchanged.
>
>
> ### Resumed review and external landing — 2026-10-30
>
> Local main dd575b67c82c377bd17c34fb3d14366277d2ac62 contains precursor merge
> 92eff2e7b1b0f53631c53fa8284b466e202ae921 and delivery commits
> f75d774d281aa6d4764d9576597ff98ecfbaa3a7 / e65502da0b755e2299a32fe6c112cdb9fddff0b2.
> This later ancestry observation preserves earlier dated unlanded observations;
> it establishes no protected owner review, successful activation or hosted PR.
>
> Resumed independent review completed with one externally caused tuple-drift
> handoff and a landing-observation correction. All 93 focused Python regressions
> and strict/global artifact checks pass at inspected dd575 source; ordinary
> committed-source validation and actual-parent diff fail the owner-pin guard.
> Quality 41097179475 attempt 1 was still in progress at the recorded 17:17–17:19
> UTC observation, with Gate 2c pending. No successful CI result is inferred.
>
> A subsequent external commit f69562a2a1b0f11295278c4e715bbf7ecf2999f7 changes
> all nine root selectors. Its selected Platform eba576951e61e9763341463516247dcbf8fc0b90
> still fails ordinary owner-pin validation. The unchanged inline-version predicate
> independently rejects current Parties 8b0e23e437296691d0233fe86afc765063f9fef5's
> root Directory.Packages.props. Current and parent nested Builds catalogs are
> missing locally. The [resumed precursor record](spec-15-5-prepare-the-inactive-policy-precursor.md#resumed-verification-and-external-landing--2026-10-30)
> records exact commands/revisions, review triage, distinct historical/current
> Parties failures and the need for renewed source/selection authorization.
> This run does not alter policy, dependencies, guards, Story 16.1 or sprint status,
> and makes no commit or remote write. Story 15.5/REL-BASE-1 remain review; all
> independent approvals and a2ed597bfbf3e178928144963ad8c9cb63077b3c's historical
> strict failure retain their prior dispositions.
>
>
> ### Published 4.7.2 technical baseline continuation — 2026-10-31
>
> The [new bounded advancement](spec-15-5-advance-the-published-baseline-to-4-7-2.md)
> and [append-only ledger observation](rel-ai-1-release-evidence-ledger.md#story-155-published-472-baseline-advancement--2026-10-31)
> select exactly published `4.7.2`, preserving this completed handoff, its frozen
> intent, baseline, File List and every historical result above. Immutable v4.7.2
> release `429411190` and all eight NuGet nuspecs identify source
> `085026328a6ae6f9818b9529e7b79db374e1f055`.
> [Release 41111778787/1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41111778787/attempts/1)
> and independent
> [Release Evidence 41115667970/1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41115667970/attempts/1)
> are completed/success at that source; these are not candidate-source CI results.
>
> The active baseline and focused candidate/binary expectations advance together;
> only the two XML baseline inputs change the consumer-configuration seal. All
> other policy values, root selectors, guards, contracts and the empty suppression
> ledger remain intact. Local 202-case Python, 98 diagnostic, 107 infrastructure/CI,
> four Contracts.UI and five Testing boundary results pass, as do all seven existing
> Release Gate 4 ApiCompat packs against 4.7.2. Exact commands and remaining checks
> are recorded in the new implementation artifact.
>
> Starting HEAD `7e25d2b52a0becf265b7904cc157b42c7bff5b1d` and local unreferenced
> technical candidate `67b483831d2104203379c19ae1f1559c4064e2ae` each pass ordinary
> committed validation. Their actual-base transition remains exit 1 on the sealed
> configuration guard; the previous actual-parent event remains exit 1 on Platform
> `097d663f79f409f723fc1d2bd0609d46be4a417a`'s owner pin. Candidate diagnostics do
> not authorize either event, approve the merged unreviewed precursor, or repair
> historical compliance/attribution failures.
>
> At the dated ledger observation, CI `41176684664` attempt 1 at starting HEAD is
> completed/failure. Quality `41176684504` attempt 1 remains in_progress overall,
> with failed catalog preparation and skipped infrastructure/ApiCompat in its
> completed failed build job. The successful publication/verifier attempts and
> local packs do not replace those source-specific hosted gates. Story 15.5 stays
> in-progress; REL-BASE-1 remains review. Publication, owner, Fluent, Product and
> EventStore approvals retain their independent dispositions. No push, merge,
> publication, dependency update or approval is performed by this continuation.
>
> The later local MCP boundary run also passes both cases, including cold/warm
> 4.7.2 validation and the unchanged missing-baseline refusal. This does not change
> the failed actual-base transitions or any separately owned approval.
>
> Full documentation validation subsequently passes, including eight compile
> snippets and DocFX 2.81.0 metadata/site generation, after restoring the existing
> pinned local tool manifest. Global/focused artifact checks and diff hygiene pass.
> The new spec retains the initial missing-command failure, exact commands, source
> coordinates and all unresolved transition/approval limits.
>
>
> ### Stable-source review completion — 2026-10-31
>
> The new 4.7.2 successor's independent review is complete and all five accepted
> corrections are resolved. A clean local candidate
> `ccf8250a5404aea3fca835de74d0a30858610364`, parented by preserved external
> 4dfc5390, passes 419 focused tests, all seven ApiCompat packs, matching-source
> Gate 4a adopter smoke, fresh-context Gate 2a CLI smoke, full documentation and
> strict artifact ownership. The earlier shared-worktree package mismatch remains
> failed history; the new pass uses freshly aligned package/source identities.
> Only the existing configuration seal changes. Its direct-parent transition
> still fails, the historical Platform refusal is retained, and Story 15.5 remains
> in-progress. No precursor owner acceptance, publication or independent approval
> is inferred. Exact commands and preserved prerequisite failures are in the new
> implementation record; this completed historical handoff's frozen intent,
> baseline, File List and earlier content remain unchanged.
>
>
> The final build-workflow handoff marks only the bounded 4.7.2 successor done and
> advances the encompassing Story 15.5 to review, an open state. This is a tracking
> transition after local verification and independent implementation review; it
> does not resolve the retained policy-transition failures or separately owned
> approvals. No push, merge or activation is authorized by that handoff.
>
>
> ### Precursor round-3 review resolution — 2026-10-31
>
> The [precursor's round-3 resolution](spec-15-5-prepare-the-inactive-policy-precursor.md#round-3-review-resolution--2026-10-31)
> resolves its seven review patches as documentation only. Earlier observations in
> this handoff stay as written; this entry corrects them where stated.
>
> - **Landing.** The precursor reached main through direct merge
>   92eff2e7b1b0f53631c53fa8284b466e202ae921, with no PR, while candidate validation
>   was failing. That deviates from the frozen intent. The landed
>   f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy is unreviewed, must not serve as
>   a reviewed prior policy for activation, and its owner acceptance remains open.
> - **Delivery.** The 2026-10-30 resumed entry above says that run made no commit or
>   remote write. Commit e07e2f42605ffde307606f4ee027c382ef1e8aa4 then delivered it to
>   origin/main and selected Platform a185bfaa5541f8de675fb82e4f553e1e49931201,
>   whose owner pin ordinary validation refuses. CI 41099330117 failed, and
>   Quality 41099329667 was cancelled after failing catalog preparation.
> - **Superseded hosted observation.** Quality 41097179475 failed catalog preparation
>   at 17:19:14Z, skipped Gate 2b–4a and ended cancelled at 17:20:39Z. Quality
>   41097863471 and CI 41097864370 for f69562a2a1b0f11295278c4e715bbf7ecf2999f7
>   also ended cancelled.
> - **DW-1988 correction.** The entry above describes "distinct historical/current
>   Parties failures". That is wrong: DW-1988's retained file is byte-identical at
>   Parties 8b0e23e437296691d0233fe86afc765063f9fef5, and the root refusal masked it.
>   Upstream Parties d651173dc4b9b121217a28a97b3090ddf9e60960 later cleared both,
>   and fa30a34785b27a1a95903e35a7a1c1507426a5ab sealed the result. DW-1988's
>   closure remains its owners' decision.
> - **Current lanes.** At HEAD 188d8b733090a83108bd006aaa9fa71cd9a5a2d8,
>   `acquire-catalogs` passes. Ordinary validation, the actual-parent push diff and
>   clean infrastructure governance (108/109) fail on
>   `consumer projection root source selectors changed`. Hosted failed-step logs
>   show the same message. The cause is external commit
>   a55960f5441239410107bda3d547b381fdfa6f3a, which moved root Builds and changed
>   consumer configuration without renewing the Platform projection seals.
>   `root_selectors_sha256`, `builds_commit` and `consumer_configuration_sha256`
>   all drift; only the first is reported. It is deferred and not repaired here.
> - **Open tracking.** Owner acceptance of the unreviewed precursor policy, and
>   which policy may serve as the reviewed prior for activation, are now
>   deferred items. So is strict attribution across sibling Story 15.5 specs.
>
> Receipts are archived at
> `/home/administrator/.local/state/hexalith/frontcomposer/story-15-5-policy-precursor-20261031/round3-receipts.tar.gz`
> (SHA-256 `55b4d00df5d68170868d60734d929bbc87cbb858387e22625733723eb45c24e0`).
> This is machine-local retention, not hosted evidence. The resolution changes no
> policy, dependency, guard or gitlink and grants no activation or approval.

### spec-15-5-reconcile-the-published-compatibility-baseline.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-reconcile-the-published-compatibility-baseline.md)

> title: 'Story 15.5: Reconcile the Published Compatibility Baseline'
> type: 'chore'
> created: '2026-10-26'
> status: 'done'
> route: 'dispatch'
> story_id: '15.5'
> story_key: '15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline'
> baseline_commit: '2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/references/Hexalith.AI.Tools/hexalith-llm-instructions.md'
>   - '{project-root}/.editorconfig'
>   - '{project-root}/.gitattributes'
>   - '{project-root}/Directory.Build.props'
>   - '{project-root}/Directory.Build.targets'
>   - '{project-root}/tests/Directory.Build.props'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-15-context.md'
>
>
> <frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">
>
> ## Intent
>
> **Problem:** Story 15.5 expects advancement from 4.4.0 to an evidence-backed release. Subsequent work already selected 4.7.0 consistently, but the formal release ledger ends at 4.1.1 and does not connect that baseline to the published packages and independent verification.
>
> **Approach:** Retain the verified 4.7.0 baseline, append a dated compatibility reconciliation to the existing release ledger, and link it from diagnostic governance documentation. Record the exact published source, Release and Release Evidence runs, inventory, evidence limits and existing compatibility checks. Preserve historical dispositions and independent owner approvals. Reuse existing ApiCompat, policy, public-surface and documentation lanes; add no scanner, reconstructed published packages or evidence bundle.
>
> ## Approved amendment — 2026-10-29
>
> The user approved advancing to the newly evidence-backed 4.7.1 and retaining
> this spec's historical evidence. This supersedes the original instruction to
> retain 4.7.0 for current implementation; the original dated observations above
> remain historical. Align the existing policy constant, shared default,
> Contracts.UI override, Quality pack/consumer coordinates, focused baseline and
> package-boundary tests, and current diagnostic guidance to 4.7.1. Append the
> exact v4.7.1 publication evidence and reuse existing verification lanes. Keep
> the empty v4.7 suppression ledger, historical release dispositions, original
> baseline_commit, independent approvals and public contracts. No dependency
> selection, AppHost/runtime change, new scanner or reconstructed historical
> package is authorized. The current Tasks & Acceptance below define the bounded
> implementation. Keep older Implementation Notes/Verification/Review Findings
> as dated history; they do not override this amendment.
>
> </frozen-after-approval>
>
> ## Code Map
>
> - `eng/release_compatibility.py` — `PUBLISHED_BASELINE_VERSION`, pack arguments
>   and same-release-line policy; change only the selected patch version.
> - `Directory.Build.targets` and
>   `src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj`
>   — shared baseline and reviewed explicit override; align both to 4.7.1.
> - `.github/workflows/quality.yml` — CLI and seven-library package-validation
>   commands plus validated synthetic package version; align their baseline and
>   4.7.x-ci coordinates together. Preserve all gates.
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs`
>   and `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`
>   — existing baseline expectations; update alongside configuration.
> - `tests/Hexalith.FrontComposer.Contracts.UI.Tests/PackageBoundaryTests.cs`
>   and `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/McpRuntimePackageBoundaryTests.cs`
>   — package-boundary baseline assertions and MCP candidate/binary versions;
>   advance together and run their existing focused checks. Python pack tests
>   derive the selected version from the existing policy constant.
> - `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt` — add the
>   existing `FcOptimisticReconcileRequest.WaitForSubscriptionAsync` signature
>   exposed by the required public-surface check; no runtime member is changed.
> - `docs/diagnostics/README.md` and
>   `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
>   — current baseline guidance and append-only dated publication observations.
> - `eng/dependency-graph-policy.json` — recompute only the existing consumer
>   configuration seal after the approved XML baseline updates; preserve raw
>   graph/source/selector/catalog identities and all validation semantics.
> - `docs/diagnostics/compatibility-suppressions.json` — remains v4.7, empty;
>   patch advancement does not change the release line or authorize suppressions.
> - Existing seven-project inventory-driven ApiCompat command above — reuse with
>   the policy constant after advancement. No new scanner, reconstructed historical
>   package or evidence bundle. AppHost/Keycloak changes remain owned by Story 13.6.
>
> ## Tasks & Acceptance
>
> The user approved this bounded plan and retained historical evidence on
> 2026-10-29. The frozen block now records that amendment; older statements
> that approval is pending describe the preceding investigation.
>
> - [x] `eng/release_compatibility.py`, `Directory.Build.targets`,
>   `src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj`
>   and `.github/workflows/quality.yml` — advance the selected baseline coherently
>   to 4.7.1 and align Quality's candidate/consumer coordinates. Update only the
>   derived `consumer_configuration_sha256` in `eng/dependency-graph-policy.json`
>   to match those approved XML bytes; preserve every dependency selection and
>   validator guard. Verify exact candidate graph semantics and retain the separate
>   prior-active-policy transition limitation if it still refuses.
> - [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs`
>   and `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`
>   plus `tests/Hexalith.FrontComposer.Contracts.UI.Tests/PackageBoundaryTests.cs`
>   and `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/McpRuntimePackageBoundaryTests.cs`
>   — align existing expectations and MCP candidate/binary versions; run Python
>   policy, diagnostic, governance and package-boundary checks and all seven real
>   ApiCompat packs against published 4.7.1. Record the independently added optional
>   callback in `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt`
>   using the existing exact-member inventory mechanism; preserve runtime APIs.
> - [x] `docs/diagnostics/README.md` and
>   `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
>   — describe 4.7.1, exact source and attempt identities, original published
>   metadata hashes and independent-verification limits; retain dated history.
> - [x] `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
>   and `_bmad-output/implementation-artifacts/sprint-status.yaml` — reconcile
>   review ownership, record fresh checks and preserve independent approvals.
>
> Acceptance: Given approval and published-package evidence, when the baseline
> advances, then all existing selected-baseline sites agree on 4.7.1, all seven
> ApiCompat packs pass, and affected public-surface/governance checks pass through
> existing mechanisms. Given no approval or a failed gate, when work stops, then
> story completion is not claimed. Historical source, evidence and accepted
> commit-scope defects remain attributed to their original revisions.
>
>
> ## Implementation Notes
>
> ### Current implementation handoff (2026-10-29)
>
> The baseline advancement plan is approved. Implement only its tasks. Original
> baseline `2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb` stays unchanged; current
> continuation begins at `612d23485d7e2845d22102621a38d6c904e1ea90` with only the
> two known draft documentation edits. Preserve historical notes and results;
> append fresh results with exact commands/counts and external scratch locations.
> Raw reports/packages/logs belong in temporary or ignored output, never tracked
> evidence packets. The historical strict story check has known accounting
> failures; do not move the baseline, delete old ownership or weaken validation.
> Ordinary development builds use Debug/source mode. Real ApiCompat and package
> boundary checks necessarily exercise Release/NuGet package mode. Run test
> projects individually; prefer built xUnit assemblies for focused filtering.
> No staging/commit/push by the implementation subagent; the parent handles the
> final diff audit, independent review and pinned commit-message validation.
> Record pass-3 stale/superseded/false findings with evidence. AppHost model-test
> coverage and the standalone bearer helper's merged stderr remain independently
> owned Story 13.6 follow-ups; append explicit deferred-work handoffs. Do not
> change those runtime/helper paths or claim to have fixed them. Historical
> "No runtime/configuration files changed" statements apply to their dated
> iterations, not this approved package-baseline amendment.
>
> ### Historical implementation notes (through 2026-10-26)
>
> - No intent gaps, irreversible actions or new APIs. Small documentation change: existing release ledger, diagnostic README, refreshed Epic 15 context, this spec and sprint status. The already correct baseline/configuration and all public contracts remain unchanged.
> - Verified latest stable release: v4.7.0, immutable release 416759469, published 2026-10-18T22:57:16Z; exact source/tag commit cf5fe8da100bd5224a0d7f597fc92e1ebb98a5f4. Release 39173030800 and independent Release Evidence 39174645465 succeeded for that source. All eight NuGet version indexes select 4.7.0 as latest stable and their package endpoints return HTTP 200 on 2026-10-26. Metadata queries download no package bytes.
> - Reuse eng/release_compatibility.py, Directory.Build.targets, Contracts.UI's explicit baseline, quality.yml Gate 4 and existing governance tests, all already pinned to 4.7.0. docs/diagnostics/compatibility-suppressions.json remains v4.7 with no suppressions. Do not derive publication from that planned-release ledger.
> - Previous Story 15.4 is done: preserve catalog-owned identity, publication validation, complete File Lists and separately owned approval gates. Cache was stale and regenerated from current planning artifacts. Concurrent commit 2c8e204c arrived during investigation; no initial user edits existed and its accessibility changes are outside this story.
> - Baseline policy command: python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py — exit 0, 60 tests passed in 5.642s.
>
> - Implemented the append-only ledger reconciliation and repository-safe diagnostic README link. The record distinguishes fresh metadata/availability checks from the existing independent downloaded-byte verification and grants no owner sign-off or publication permission. No runtime/configuration files changed.
> - All seven actual Release ApiCompat packs passed against published 4.7.0 with package validation enabled, baseline skipping disabled and isolated output per project; no suppression changes were needed. Packages are temporary validation output, not reconstructed historical evidence.
> - The documentation-only footprint does not require an AppHost startup; no runtime code or AppHost model changed. Focused publication validation skips unchanged snippet compilation and DocFX generation. Normal CI keeps its existing gates and performs no new live feed query.
>
> - Resumed on 2026-10-26 to close the seven remaining review patches. Corrected the ledger's three-commit baseline chronology and update date, separated technical publication evidence from FR24 disposition, and added reproducible inventory/hash queries and delivery/CI provenance below. Runtime code, package-validation configuration and historical owner decisions are unchanged.
> - The existing 2026-10-26 review decisions accept the two historical commit-scope defects without rewriting history or declaring delivery work shared. Their strict-validator failures remain explicit below; declaring concurrent Story 13.6 artifacts only completes unrelated-path accounting.
> - Concurrent edits to `spec-13-6-repair-hosted-verification-blockers.md` appeared after the initially clean worktree check. They are preserved and excluded from this follow-up's commit.
>
> ### Replanning trigger and fresh checks (2026-10-29)
>
> Resumed from initially clean `main` at
> `612d23485d7e2845d22102621a38d6c904e1ea90`. The original baseline and frozen
> intent are preserved. Stop/replan was triggered by the newly published 4.7.1,
> which the original "retain 4.7.0" intent does not authorize selecting. No
> runtime, workflow, baseline configuration or dependencies have been changed.
> The ledger's inventory citation is completed as an authorized documentation
> patch. Implementation of the proposed advancement awaits the human decision.
>
> Fresh published JSON reads confirm v4.7.1 inventory `683094182` is valid with
> eight packable rows (raw hash `c1e6662f6042c6ec72165a666a51935a626867a5c2e259382a822b2530d30f0a`),
> consumer validation `683094079` is valid, and sealed manifest `683094417` hashes
> to `f5ebb7d831c1a0c5b06a8f879109ab102b19c690c55f2e4ffa7af4ca64b782f8`.
> The manifest binds source `5688c3eba98567133285b0f51843d9daa8f24f0b`, tag v4.7.1
> and release run 40593684166. Exact attempt-1 API queries confirm the Release
> and Release Evidence successes. All eight NuGet indexes select 4.7.1, while
> HEAD requests for the eight 4.7.0 endpoints still return 200. No historical
> package bytes were rebuilt or downloaded. Published-JSON scratch and exact
> attempt/job API records: `/tmp/fc-story15-5-20261029-gyd2sf55/`.
>
> `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py`
> passed 60/60 in 4.843s against the unchanged 4.7.0 configuration.
> `python3 eng/validate-story-artifacts.py` passed. The legacy story-scoped
> command now exits 1 because later independently owned commits added paths
> since the original baseline; its older pass is historical. No baseline or
> validator is changed to hide that result. The known strict-history failures
> remain separate. The follow-up-only command
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md --base 612d23485d7e2845d22102621a38d6c904e1ea90`
> also exits 1: the four historical File List entries unchanged in this two-file
> follow-up have no matching change in that narrower range. These are accounting
> limitations, not passing gates; no original ownership list is deleted to obtain
> a pass. `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`
> passed; `git diff --check` passed. A focused comparison confirms the frozen
> block is identical to the starting revision after repository newline
> normalization. No ApiCompat rerun or new .NET result is claimed.
>
> A separate investigation agent checked the concrete draft, original frozen
> intent, exact publication metadata and impacted baseline sites. Its two
> missing-test-site findings were incorporated: Contracts.UI package-boundary
> assertions and MCP package-boundary baseline/candidate/binary identities. The
> active amendment proposal is about 1,100 tokens by character estimate; the
> existing full spec and historical review evidence remain about 12,400 tokens.
> Keeping that history avoids deleting prior evidence; the user can instead
> request a separate historical archive before approving implementation.
>
> Review pass 3 recheck: the consumed CI pin is now
> `6952b59c3486ee50d32056c3fee07a07e8120bd5`, whose exact workflow source has
> heredoc-isolated TRX verification; its adoption is documented by Story 13.6,
> so the old request to select 09af is superseded, not applied by this story.
> `LocalWorkloadRealm` and its regression now preserve `CreateDefaultClientScopes`;
> Story 13.6 records actual workload/user token exchanges and four 401s, so its
> former "unwired" result is historical. The claimed Boolean whitespace defect
> is false: `pwsh -NoProfile -Command` exercised `Boolean.TryParse` with `true`,
> space-padded true and tab/CRLF-padded true, all successful. The remaining
> AppHost source-text/model-test gap and standalone bearer's merged stderr are
> still present, independently owned Story 13.6 issues; no fix or new runtime
> verification is claimed here.
>
> ## Verification
>
> ### Approved advancement verification (2026-10-29)
>
> The approved baseline amendment is implemented from continuation source
> `612d23485d7e2845d22102621a38d6c904e1ea90`; the original `baseline_commit`
> remains unchanged. The selected configuration and focused expectations now
> agree on `4.7.1`. Quality builds/consumes `4.7.1-ci`; MCP package-boundary
> validation builds `4.7.1-review.compat` with binary identity `4.7.1.0`.
> The `v4.7` suppression ledger and public contracts are unchanged. No AppHost,
> runtime, dependency selection, publication or independent approval was changed.
>
> Fresh local logs, original published JSON, exact attempt/job API responses,
> and expanded pack commands are external scratch at
> `/tmp/fc-story15-5-implementation-20261029-e4k5a67r/`. No tracked evidence
> bundle or reconstructed published package was created.
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py`
>   — exit 0, 60/60 passed in 2.956s (`python-policy.log`).
> - The existing Repeatable ApiCompat command above, after the policy constant
>   advanced to `4.7.1`, ran all seven projects with candidate `4.7.1-ci`,
>   `EnableFrontComposerPackageValidation=true`, baseline `4.7.1`,
>   `FrontComposerPackageValidationSkipBaseline=false`, and a distinct temporary
>   `BaseOutputPath` per project. All seven `dotnet pack` processes exited 0.
>   Exact arguments/results are in `apicompat-results.json`; per-project
>   `*-apicompat.log` files retain the expanded commands. Inventory: Contracts
>   (net10.0/netstandard2.0), Contracts.UI, Mcp, Schema, Shell, SourceTools
>   (netstandard2.0), Testing.
> - Individually built SourceTools.Tests, Shell.Tests, Contracts.UI.Tests and
>   Mcp.Tests with `dotnet build tests/<project>/<project>.csproj --configuration Debug --nologo -v:minimal`.
>   Each exited 0 with zero warnings/errors. These ordinary development builds
>   use the repository's Debug/source mode; the existing real package checks
>   necessarily invoke Release/NuGet mode themselves.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests -class '*SchemaFingerprint*' -class '*Drift*'`
>   — exit 0, 289 passed; zero failed/errors/skipped/unrun (`source-tests.log`).
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -method '*CiGovernanceTests.PackageInventory_IsExplicitLockstepAndReviewable' -method '*CiGovernanceTests.SemanticReleasePack_EvaluatesThePublishedPackageValidationBaseline' -method '*CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary'`
>   — exit 0, 3 passed; zero failed/errors/skipped/unrun (`governance-tests.log`).
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests.dll -class Hexalith.FrontComposer.Contracts.UI.Tests.PackageBoundaryTests`
>   — exit 1, 4 executed / 3 passed / 1 failed; zero errors/skipped/unrun
>   (`contracts-ui-tests.log`). Baseline policy, ownership, and real packed
>   clean-consumer checks pass. `PublicApi_ExportedMembers_MatchIntentionalBaseline`
>   fails on exactly the independently added
>   `Hexalith.FrontComposer.Contracts.Freshness.FcOptimisticReconcileRequest.WaitForSubscriptionAsync:System.Func<System.IDisposable,System.Threading.CancellationToken,System.Threading.Tasks.Task>:get/set`.
>   Commit `5af87f9e5cc8db16896fc97d19b6a828b2ed0d0d` added the member;
>   unchanged HEAD source contains it and unchanged HEAD `PublicAPI.Shipped.txt`
>   omits it. The comparison has no missing members and that one added member
>   (`contracts-ui-public-api-diff.json`). The implementation subagent preserves
>   the failed gate and public contracts; the parent owns the inventory correction
>   and rerun during its final audit. Completion is not claimed at this handoff.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Mcp.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Mcp.Tests.dll -class Hexalith.FrontComposer.Mcp.Tests.Skills.McpRuntimePackageBoundaryTests`
>   — exit 0, 2 passed; zero failed/errors/skipped/unrun (`mcp-tests.log`). This
>   includes cold/warm baseline validation and actionable missing-baseline refusal.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`
>   — exit 0; documentation validation passed (`docs-validation.log`). Publication
>   inputs/snippets are unchanged; DocFX and snippet compilation were not rerun.
>
> Final local assertions verify the README URL against the actual heading-derived
> ledger anchor, all three raw published hashes against original asset digests,
> the empty `v4.7` suppression ledger, and the original story baseline (exit 0;
> `final-focused-assertions.log`). `python3 eng/validate-story-artifacts.py` passes.
> The exact legacy `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
> exits 1 because later independently owned changes since the original baseline
> are absent from this story's ownership list (`artifacts-legacy-story.log`).
> Adding the approved baseline sites to File List also makes strict
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md --candidate HEAD`
> report later unrelated commits touching those sites alongside the accepted
> original `unmapped` / `interleaved` defects (`artifacts-strict-story.log`).
> These are current accounting failures, not passing gates. No baseline, history,
> validator or unrelated-path inventory was rewritten to force a pass.
>
> Original publication observations are appended to the existing
> [release ledger](rel-ai-1-release-evidence-ledger.md#story-155-approved-compatibility-baseline-advancement-2026-10-29).
> Reproduction used `gh api repos/Hexalith/Hexalith.FrontComposer/releases/tags/v4.7.1`,
> `gh api repos/Hexalith/Hexalith.FrontComposer/git/ref/tags/v4.7.1`, exact
> `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/<run-id>/attempts/1`
> and `/attempts/1/jobs?per_page=100` for runs `40593684166` / `40596573358`,
> and `gh api repos/Hexalith/Hexalith.FrontComposer/releases/assets/<asset-id> -H 'Accept: application/octet-stream'`
> for original inventory `683094182`, consumer validation `683094079`, and sealed
> manifest `683094417`. SHA-256 was computed over raw response bytes before JSON
> parsing. Their hashes match the published digests and the ledger. Eight existing
> inventory-derived NuGet index reads select `4.7.1`; HEAD requests to their `4.7.1`
> package endpoints all return 200 (`nuget-availability.json`). No new byte/signature
> independent audit or original independent artifact download is claimed. These
> published-release runs do not test this later worktree amendment; parent review,
> delivery SHA/CI provenance, and all separately owned approvals remain outstanding.
>
> ### Historical verification (2026-10-26)
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py` — exit 0; 60 passed. Includes production/synthetic pack plans, baseline agreement, suppression lifecycle and failure paths.
> - For each of the seven projects returned by `eng/release_compatibility.py:packable_library_projects`, ran `dotnet pack <project> --configuration Release --output /tmp/frontcomposer-15-5-apicompat-_uwokzr9/packages -p:Version=4.7.0-ci -p:PackageVersion=4.7.0-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.0 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/tmp/frontcomposer-15-5-apicompat-_uwokzr9/<project-name>/bin/ --nologo -v:minimal` — all seven exited 0. Exact expanded commands and logs remain local at that scratch path. Inventory: Contracts (net10.0/netstandard2.0), Contracts.UI, Mcp, Schema, Shell, SourceTools (netstandard2.0), Testing. This reuses Quality Gate 4's actual package-validation mechanism.
> - `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0; zero warnings/errors. Local log `/tmp/frontcomposer-15-5-source-build.log`.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests -class '*SchemaFingerprint*' -class '*Drift*'` — exit 0; 289 passed, zero failed/skipped/errors/unrun. Includes real baseline/public-surface parity, diagnostic bands, canonical fingerprints and drift. Local log `/tmp/frontcomposer-15-5-contract-tests.log`.
> - `dotnet build tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` initially failed NETSDK1004 before compilation because the test assets file was absent. Repeating without `--no-restore` restored the project and exited 0 with zero warnings/errors. Logs `/tmp/frontcomposer-15-5-contracts-build.log` and `/tmp/frontcomposer-15-5-contracts-build-restored.log`.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Contracts.Tests.dll -class Hexalith.FrontComposer.Contracts.Tests.Architecture.ContractsPackageBoundaryTests -class Hexalith.FrontComposer.Contracts.Tests.Schema.CanonicalSchemaMaterialFingerprintVectorTests -class Hexalith.FrontComposer.Contracts.Tests.Schema.SchemaFingerprintContractsTests` — exit 0; 11 passed, zero failed/skipped/errors/unrun. Local log `/tmp/frontcomposer-15-5-public-contracts.log`.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — exit 0; documentation validation passed, no blocking failures. Local log `/tmp/frontcomposer-15-5-docs.log`. No publication input/configuration or snippet changed, so full site regeneration is unnecessary here.
> - `python3 eng/validate-story-artifacts.py` and `git diff --check` — exit 0 before review; final story-scoped ownership check follows review.
> - Reuse [Story 15.4's verification](spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md#verification), including 127 passing MigrationCommandTests and full DocFX/snippet publication proof, plus [its follow-up's verification](spec-15-4-correct-the-fluent-ui-v5-contingency-identity-2.md#verification), covering 59 passing documentation cases, for unchanged migration/publication behavior. Those are historical focused results, not claims of fresh execution in this story. All public API, generated-output and migration authorities remain unchanged by the five owned documentation/tracking files.
>
> ### Parent task audit (2026-10-29)
>
> The required Contracts.UI public-surface gate exposed one pre-existing inventory
> omission from `5af87f9e5cc8db16896fc97d19b6a828b2ed0d0d`. Added exactly its
> existing optional `WaitForSubscriptionAsync` signature to the existing
> `PublicAPI.Shipped.txt`; no runtime member, visibility, behavior or test assertion
> changed. This uses the story's existing public-surface baseline mechanism.
> The same full four-test class reran against the corrected inventory:
> `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests.dll -class Hexalith.FrontComposer.Contracts.UI.Tests.PackageBoundaryTests`
> — exit 0, 4 passed, zero failures/errors/skips/unrun, 3.030s; exact output
> `/tmp/fc-story15-5-implementation-20261029-e4k5a67r/contracts-ui-after-inventory.log`.
> This supersedes the earlier failed first attempt above. The correction changes
> only a text inventory, so the previously passed ApiCompat and compiled-assembly
> checks remain applicable. All four current implementation tasks and their
> acceptance criteria now pass; no I/O matrix was introduced. Independent review
> and final status reconciliation follow. Hosted CI for this continuation has not
> run: the approved workflow does not push or dispatch remote work, and no overall
> hosted-green claim is made for the new local commit.
>
>
> ### Delivery and CI provenance (review follow-up 2026-10-26)
>
> The original five-file delivery is commit `2f1dd0e128273706634374d7d66a0878662bd62f`.
> A fresh Actions API query for that exact SHA returned zero runs. The following
> commit `62e3664c51c7cb7b9475728f3bf02a266d098fa7` has cancelled
> [CI 40287030893](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287030893/attempts/1)
> and [Quality 40287030293](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287030293/attempts/1),
> so neither proves a passing delivery gate.
>
> The first completed, non-cancelled CI/Quality runs containing the delivery are push attempt 1 at descendant
> commit `29dcbfdeff32b964c581aa96a1b18d7dab20a71b`, queried again on 2026-10-26:
>
> | Lane | Durable run | Observed result |
> | --- | --- | --- |
> | CI | [40287567822, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287567822/attempts/1) | Completed, success. |
> | Quality | [40287567326, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287567326/attempts/1) | Completed, failure overall. The [build-and-test job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287567326/job/121455214432) succeeded, including `Gate 4: Library Package Validation (ApiCompat baseline)`. The separate [epic9-live-acceptance job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40287567326/job/121455214625) failed at `AppHost rejects invalid bearer tokens`. |
>
> These runs corroborate the delivered compatibility checks. They do not establish
> an overall green Quality workflow, owner acceptance or publication eligibility,
> and they do not test this later documentation follow-up. The bearer-verification
> failure remains separately owned by [Story 13.6's repair](spec-13-6-repair-hosted-verification-blockers.md).
> Existing local test counts above are historical results from the original delivery.
> Fresh follow-up checks are recorded separately below.
>
> Re-query attempt 1 with `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/<id>/attempts/1`
> for the exact `run_attempt`, `head_sha`, `event` and `conclusion`, and
> `gh run view <id> --attempt 1 --repo Hexalith/Hexalith.FrontComposer --json conclusion,status,headSha,url,jobs`
> for the job/step results. The absence/cancellation checks used
> `gh api 'repos/Hexalith/Hexalith.FrontComposer/actions/runs?head_sha=<full-SHA>&per_page=100'`
> for each delivery/following SHA above.
>
> ### Fresh follow-up verification (2026-10-26)
>
> Executed from review baseline `3668b603bf9cd176da86a2f3e020fd8fab2b58af` with
> this documentation follow-up in the worktree:
>
> - `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py` — exit 0; 60 tests passed in 2.569s. No package-validation code or configuration changed.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — exit 0; docs validation passed. DocFX and snippet compilation were skipped because neither publication configuration nor snippets changed.
> - `python3 eng/validate-story-artifacts.py` and `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md` — exit 0; artifact hygiene and unrelated-path accounting passed.
> - The strict `--candidate HEAD` command in Commit-Scope Reconciliation — exit 1, reporting exactly the historical `unmapped` delivery and `interleaved` Story 13.6 commit. No File List accounting failure remains. This is an accepted history limitation, not a passing gate.
> - The published-asset example below — exit 0; inventory `valid`, eight packable rows, both raw-byte hashes matching the recorded values. Exact-attempt CI/Quality API queries and `gh run view 40287567326 --attempt 1 --repo Hexalith/Hexalith.FrontComposer --json conclusion,status,headSha,url,jobs` confirmed the run/step results above.
> - Focused Python assertions passed: frozen intent equals the original tracked block; the README URL matches the actual ledger heading-derived anchor; all eight patch findings are checked; release-ledger observations before Story 15.5 are unchanged except the frontmatter update date.
> - `git diff --check` — exit 0.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/frontcomposer-15-5-followup-jph4ekwt/commit-message.txt --verbose` — exit 0; zero problems/warnings. Successful local validation evidence: `/tmp/frontcomposer-15-5-followup-jph4ekwt/commitlint.log`.
>
> The original seven ApiCompat packs and focused .NET tests were not repeated for
> this documentation follow-up; their recorded results and the successful descendant
> Gate 4 remain the compatibility evidence. No overall green Quality run is claimed.
>
> ### Repeatable ApiCompat command
>
> The following reruns the actual seven-library gate using the existing inventory authority and a fresh disposable output directory. It intentionally builds current packages for ApiCompat; it does not reconstruct previously published bytes.
>
> ```bash
> python3 - <<'PYCOMPAT'
> import pathlib, subprocess, sys, tempfile
> root = pathlib.Path.cwd()
> sys.path.insert(0, str(root / 'eng'))
> from release_compatibility import PUBLISHED_BASELINE_VERSION, packable_library_projects
> output = pathlib.Path(tempfile.mkdtemp(prefix='frontcomposer-apicompat-'))
> projects = packable_library_projects(root)
> assert len(projects) == 7
> for project in projects:
>     subprocess.run([
>         'dotnet', 'pack', str(project), '--configuration', 'Release',
>         '--output', str(output / 'packages'),
>         '-p:Version=' + PUBLISHED_BASELINE_VERSION + '-ci',
>         '-p:PackageVersion=' + PUBLISHED_BASELINE_VERSION + '-ci',
>         '-p:EnableFrontComposerPackageValidation=true',
>         '-p:FrontComposerPackageValidationBaselineVersion=' + PUBLISHED_BASELINE_VERSION,
>         '-p:FrontComposerPackageValidationSkipBaseline=false',
>         '-p:BaseOutputPath=' + str(output / project.stem / 'bin') + '/',
>         '--nologo', '-v:minimal',
>     ], check=True)
> PYCOMPAT
> ```
>
> ### Read-only publication queries
>
> - `gh release list --repo Hexalith/Hexalith.FrontComposer --limit 8` — latest stable v4.7.0.
> - `gh api repos/Hexalith/Hexalith.FrontComposer/git/ref/tags/v4.7.0 --jq .object` — exact commit cf5fe8da100bd5224a0d7f597fc92e1ebb98a5f4.
> - `gh api repos/Hexalith/Hexalith.FrontComposer/releases/tags/v4.7.0` — immutable release 416759469; small JSON asset IDs: manifest 654681307, readiness 654681225, consumer validation 654681092. Read their original published JSON with `gh api repos/Hexalith/Hexalith.FrontComposer/releases/assets/<id> -H 'Accept: application/octet-stream'`.
> - `gh run view 39173030800 --repo Hexalith/Hexalith.FrontComposer --json conclusion,headSha,url` and `gh run view 39174645465 --repo Hexalith/Hexalith.FrontComposer --json conclusion,headSha,url,jobs` — both success for the exact source; independent verification steps succeeded.
> - `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/39174645465/artifacts` — unexpired original artifact 12154181217, `release-verification-39174645465-1`; not downloaded. `gh run view --log` returned empty stdout with exit 0. Therefore exact historical independent ledger booleans are attributed to the tracked October 18 record, corroborated by live verification-step results.
> - For each packable package ID, queried `https://api.nuget.org/v3-flatcontainer/<lowercase-id>/index.json`, selected the last version without a prerelease suffix, and sent HTTP HEAD to `https://api.nuget.org/v3-flatcontainer/<lowercase-id>/4.7.0/<lowercase-id>.4.7.0.nupkg`. All eight selected 4.7.0 and returned 200 on 2026-10-26. Live queries were investigation only; normal tests remain offline.
>
> ### Published inventory and raw manifest hash
>
> Read the original JSON assets through the GitHub release-assets API; hash the raw
> response bytes before JSON parsing or any reserialization:
>
> ```bash
> python3 - <<'PYASSETS'
> import hashlib, json, subprocess
> for asset_id in (654681115, 654681307):
>     data = subprocess.check_output([
>         'gh', 'api', '-H', 'Accept: application/octet-stream',
>         f'repos/Hexalith/Hexalith.FrontComposer/releases/assets/{asset_id}',
>     ])
>     document = json.loads(data)
>     print(asset_id, hashlib.sha256(data).hexdigest())
>     if asset_id == 654681115:
>         print(document['status'], sum(row['packable'] for row in document['rows']))
> PYASSETS
> ```
>
> Fresh execution on 2026-10-26 returned inventory asset `654681115` with
> `status=valid`, eight packable rows and raw SHA-256
> `c1e6662f6042c6ec72165a666a51935a626867a5c2e259382a822b2530d30f0a`.
> Manifest asset `654681307` returned raw SHA-256
> `2aa2d01e8cc6b8b489b016c2828af478192dcf68850ea9c1978d14b7d19f24ba`,
> matching both the ledger's value and the release API's `sha256:` digest.
> Only published JSON metadata was read; package bytes were not downloaded or rebuilt.
>
> ## Commit-Scope Reconciliation
>
> The 2026-10-26 review decisions (option 1 for both findings) accept these history
> defects as recorded. They do not grant a strict-validation exemption:
>
> | Canonical commit | Actual contents | Strict classification and accepted defect |
> | --- | --- | --- |
> | `2f1dd0e128273706634374d7d66a0878662bd62f` | The original five-file Story 15.5 delivery. | `unmapped`: the subject lacks the story identity; its five paths are `listed-unowned` in this commit. This is delivery work, not `shared` work. |
> | `62e3664c51c7cb7b9475728f3bf02a266d098fa7` | Eleven concurrent Story 13.6 paths; no Story 15.5 delivery files. | `interleaved`: its subject incorrectly names Story 15.5 and all eleven paths are unowned by this story. Unrelated declarations below complete path accounting but cannot change that classification. |
> | `29dcbfdeff32b964c581aa96a1b18d7dab20a71b` | The `references/Hexalith.Builds` gitlink sync. | `unrelated`; outside Story 15.5. |
> | `3668b603bf9cd176da86a2f3e020fd8fab2b58af` | Story 15.5 review findings, deferred work and status reopening. | `owned`; its subject names Story 15.5 and its paths are in the File List. |
>
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md --candidate HEAD`
> continues to exit 1 for the two immutable history defects above. No history is
> rewritten, baseline moved, validator weakened or non-owning disposition declared.
> The legacy `--story` check validates File List/unrelated-path accounting separately;
> its success must not be presented as a strict commit-scope pass. This follow-up must
> use a validated commit message with Story 15.5 identity; verify its full SHA and
> `owned` classification after committing. The historical strict failures remain.
>
> ## Documented Unrelated Changes
>
> - `tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs` — concurrent Story 13.6 AppHost regression coverage; appeared during final checks and is excluded from this commit.
> - `src/Hexalith.FrontComposer.AppHost/Program.cs` — concurrent Story 13.6 local workload-identity amendment; appeared during follow-up review and is excluded from this commit.
> - `src/Hexalith.FrontComposer.AppHost/LocalWorkloadRealm.cs` — concurrent Story 13.6 helper under construction; preserved and excluded from this commit.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` — concurrent Story 13.6 test wiring; preserved and excluded from this commit.
> - `_bmad-output/implementation-artifacts/13-6-accessibility-result.md` — concurrent Story 13.6 result artifact committed in the mislabelled `62e3664c51c7cb7b9475728f3bf02a266d098fa7`; outside Story 15.5.
> - `_bmad-output/implementation-artifacts/spec-13-6-repair-hosted-verification-blockers.md` — concurrent Story 13.6 repair artifact committed in the same mislabelled commit; ongoing worktree edits are preserved and excluded from this follow-up.
> - `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` — concurrent Story 13.6 verification artifact committed in the same mislabelled commit; outside Story 15.5.
> - `references/Hexalith.Builds` — concurrent dirty submodule content appeared during verification; not edited or staged by Story 15.5.
> - `eng/verify-apphost-invalid-bearer.sh` — concurrent bearer-verification work appeared during final checks; preserved and outside Story 15.5.
> - `tests/e2e/package.json` — concurrent browser test wiring; preserved and outside Story 15.5.
> - `tests/e2e/scripts/verify-apphost-invalid-bearer.test.mjs` — concurrent bearer-verification tests; preserved and outside Story 15.5.
> - `.github/workflows/quality.yml` — earlier Story 13.6 CI/browser work remains unrelated historical content; the approved 2026-10-29 baseline-only changes to this file are Story 15.5-owned.
> - `eng/validate-docs.ps1` — concurrent documentation validator hardening; preserved and outside Story 15.5.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` — earlier concurrent CI/browser governance remains unrelated historical content; the approved 2026-10-29 selected-baseline expectation is Story 15.5-owned.
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs` — concurrent documentation validator tests; preserved and outside Story 15.5.
> - `tests/e2e/specs/adopter-historical-label-cleanup.spec.ts` — concurrent browser/adopter work; preserved and outside Story 15.5.
>
> ## File List
>
> - `_bmad-output/implementation-artifacts/deferred-work.md`
> - `_bmad-output/implementation-artifacts/epic-15-context.md`
> - `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
> - `_bmad-output/implementation-artifacts/sprint-status.yaml`
> - `docs/diagnostics/README.md`
>
>
> - `.github/workflows/quality.yml`
> - `Directory.Build.targets`
> - `eng/release_compatibility.py`
> - `src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj`
> - `tests/Hexalith.FrontComposer.Contracts.UI.Tests/PackageBoundaryTests.cs`
> - `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/McpRuntimePackageBoundaryTests.cs`
> - `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs`
>
> - `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt`
>
> - `eng/dependency-graph-policy.json`
>
> ## Review Triage Log
>
> Blind Hunter reviewed the five owned files at the parent model capability. Edge Case Hunter and Verification Gap were skipped by the oneshot route. All six findings were verified and patched; nothing was deferred.
>
> - BH-1 — low / patch: the source/run IDs were correct, but attempt identity was implicit. Fresh `gh api repos/Hexalith/Hexalith.FrontComposer/actions/runs/<id> --jq '{id,run_attempt,head_sha,conclusion}'` checks confirm attempt 1 and success for both runs at cf5fe8da100bd5224a0d7f597fc92e1ebb98a5f4. The ledger now names and links each exact attempt.
> - BH-2 — low / patch: parameterized commands plus temporary exact-command logs were harder to reproduce after cleanup. Added the runnable inventory-driven command above, reusing the existing policy and the same arguments that passed all seven projects.
> - BH-3 — low / patch: historical results were correctly attributed but lacked direct navigation. Added explicit links to the original Story 15.4 and separate follow-up verification sections; those results remain clearly distinguished from fresh execution.
> - BH-4 — medium / patch: the tracked REL-BASE-1 alias still said proposed. It now agrees with the numbered story at review and points to this spec. Epic 15 and unrelated approval rows remain unchanged.
> - BH-5 — low / patch: the fallback expiry was stated accurately without explaining its temporal scope. Clarified that expiry affects publication authorization and does not retroactively invalidate the published release or its use as an ApiCompat baseline.
> - BH-6 — low / patch: confirmed that Get-ContentFiles excludes docs/diagnostics/README.md; its generic docs pass cannot prove the new link. Added a focused local check of the exact repository URL, existing ledger path and heading-derived anchor, recorded below. No new validator or test lane was added.
>
>
> ### Final checks after review
>
> - The focused README link check derived the GitHub anchor from the actual ledger heading, constructed the exact repository URL from its tracked path, and asserted the README link matches. Exit 0; anchor `story-155-compatibility-baseline-reconciliation-2026-10-26`. Local log `/tmp/frontcomposer-15-5-ledger-link.log`. The newly added target is verified locally before publication; no remote-main availability is claimed before push.
> - Both original successful workflow attempts were queried directly: `run_attempt=1`, `conclusion=success`, and the same exact published source SHA for each. The ledger links `/attempts/1` explicitly.
> - Review changed documentation and tracking only; the previously green seven ApiCompat packs and 360 focused tests remain applicable. The complete spec is done; the numbered sprint row and REL-BASE-1 alias are review, while Epic 15 remains in-progress for maintainer acceptance.
> - Pinned commit-message validation: `node node_modules/@commitlint/cli/cli.js --edit /tmp/frontcomposer-15-5-commit-message.txt --verbose` — exit 0, zero problems/warnings; evidence `/tmp/frontcomposer-15-5-commitlint.log`.
> - Final `python3 eng/validate-story-artifacts.py` and story-scoped `--story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md` checks passed, as did `git diff --check`. Concurrent dirty paths are explicitly classified above and excluded from the five-file commit.
>
> ### Review Findings
>
> Code review pass 2 (`bmad-code-review`, 2026-10-26) covered `2c8e204c..62e3664c` over the five File List paths, which is byte-identical to `2f1dd0e1`. Blind Hunter (BH), Edge Case Hunter (EC), Verification Gap (VG) and Acceptance Auditor (AA) all completed. Result: 2 decision-needed (both resolved 2026-10-26 to patch, option 1), 6 patch, 5 defer, 15 rejected.
>
> - [x] [Review][Patch] Record the unmapped delivery commit as an accepted history defect [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md:Commit-Scope Reconciliation] — resolved from decision 2026-10-26, option 1 (record and accept; no history rewrite, no `shared` declaration): `2f1dd0e128273706634374d7d66a0878662bd62f` is the delivery commit but its subject carries no story ID, so strict mode reports it `unmapped` and its five paths `listed-unowned`. Review patches commit as `fix(15.5): …` so they classify `owned`. (VG, AA; medium)
> - [x] [Review][Patch] Record the mislabelled 13.6 auto-commit and declare its committed 13-6 artifacts [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md:Documented Unrelated Changes] — resolved from decision 2026-10-26, option 1: `62e3664c51c7cb7b9475728f3bf02a266d098fa7` (`fix: story 15.5`) holds only concurrent Story 13.6 work, so strict mode's `interleaved` failure is recorded as unrepairable without a history rewrite, and the three committed 13-6 artifacts are declared so legacy `--story` passes. (VG, EC, AA; medium)
> - [x] [Review][Patch] Record the delivery SHA and CI run link that the PRD §7 evidence policy requires [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md:Verification] — Verification cites only `/tmp` logs. `2f1dd0e1` received no workflow runs, CI/Quality for `62e3664c` were cancelled, and the first runs that include it are on `29dcbfde` (CI 40287567822, Quality 40287567326; in progress at review). Record their conclusions and whether Gate 4 ran. (BH, EC, AA; medium)
> - [x] [Review][Patch] Ledger attributes the whole 4.7.0 advance to `ee9762e6` [_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:609] — `ee9762e6` (2026-10-19) moved the policy constant, the shared default and Contracts.UI; Quality's package-validation gates moved from 4.6.0 to 4.7.0 in `a258b992` (2026-10-21), and the `v4.7` suppression ledger came from `15577f42`. (AA; medium)
> - [x] [Review][Patch] State that v4.7.0 has no FR24 disposition in this ledger [_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:613] — a "Publication authority" heading over `publish_authorized=true`, "succeeded" and "valid" inside a compliance ledger whose Summary ends at v4.1.1 reads as a disposition. Name the independent verifier's `compliant-candidate` classification and that v4.2.0+ rows remain REL-LEDGER-2 (Story 17.14) backfill. (BH, AA; low)
> - [x] [Review][Patch] Ledger front matter still says `updated: 2026-08-14` [_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:5] (BH; low)
> - [x] [Review][Patch] Record how package inventory and the manifest hash were read [_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md:Read-only publication queries] — the ledger states package-inventory `valid` and the sealed-manifest SHA-256, but asset `654681115` and the hash computation are not listed. (AA; low)
> - [x] [Review][Patch] Restore the canonical sprint-status `last_updated` format [_bmad-output/implementation-artifacts/sprint-status.yaml:51] — `2026-10-26` replaced the `MM-DD-YYYY HH:MM` form (`DATE_FORMAT` in `sprint_plan.py`); the fallback parser accepts it, so this is cosmetic. (BH, AA; low) Resolved 2026-10-26 by the review status sync, which wrote `10-26-2026 15:59`.
> - [x] [Review][Defer] HFC2122 still targets removal in 4.7.0 although 4.7.0 shipped the member [docs/diagnostics/diagnostic-registry.json:2512] — deferred: pre-existing (Story 9-4 lifecycle; baseline advanced in `ee9762e6`), medium. `removedIn`, the `[Obsolete]` text at `FrontComposerShortcutRegistrar.cs:259`, `HFC2122.md` and the message template all promise v4.7 removal, and any removal is now a CP0002 break against the 4.7.0 baseline.
> - [x] [Review][Defer] PRD OI-11/G-1 and the epics.md 15.5 AC still read "4.4.0 → currently v4.5.0" with OI-11 Open [_bmad-output/planning-artifacts/prd.md:731] — deferred: the fix edits PM/Release Owner planning artifacts, medium; also `prd.md:490`, `prd.md:621`, `epics.md:3990`.
> - [x] [Review][Defer] `phase_build` docstring says the baseline is "currently 4.5.0" [eng/release_prepublish.py:193] — deferred: pre-existing, low; check `eng/workflow_source_closure.py` coverage before editing a release-chain script.
> - [x] [Review][Defer] PLAN-INT-2 and DOC-A/B/C aliases stay `proposed` although Stories 15.1–15.4 are done [_bmad-output/implementation-artifacts/sprint-status.yaml:1044] — deferred: pre-existing since 2026-09-23, low. The 15.6/15.7 part is false: sprint-status records them as superseded and closed as done.
> - [x] [Review][Defer] Regenerated Epic 15 context dropped still-applicable details [_bmad-output/implementation-artifacts/epic-15-context.md:40] — deferred: agent-context file, low. It lost "tenant/user values" (`epics.md:3912`, `epics.md:3917`), the Story 13.9 decision reference and the PRD §7 "Components + Icons 5.0.1 GA not approved" posture.
>
> #### Rejected
>
> - BH/EC NuGet check ignores `listed` and `.snupkg` — false: on 2026-10-26 the registration reports `listed=true` for all eight 4.7.0 entries and 4.7.0 is the highest stable version; symbol packages are served by the symbol server, not the flat container.
> - BH nothing prevents future baseline lag — false: the release policy fails closed two or more lines behind, including the static check against the ledger's `currentRelease`; the fallback expiry is recorded and owned by publication governance.
> - BH Epic 15 context removed retention rules and added the 15.6/15.7 supersession — false: both follow the PRD §7 owner decision of 2026-10-23, which supersedes those stories and their retention protocol.
> - EC Epic 15 context dropped EventStore packet ownership and the cross-repository cleanup ban — false: PRD §7 scopes `evidence/` scratch to this repository, and its repository policy separately forbids modifying submodule files.
> - EC repeatable command checks a different baseline after advancement — false: rerunning against the current policy constant is intended.
> - BH repeatable command skips Gate 4's restore — false: `dotnet pack` restores implicitly with the same global properties.
> - EC repeatable command assumes the repository root as working directory — low: every command in this spec is repository-root relative.
> - EC `assert` is stripped under `python3 -O` — low: not an everyday invocation, and a guard adds code.
> - EC no `-nodeReuse:false` or timeout — low: a workspace-specific MSBuild wedge; Gate 4 runs the same flags.
> - EC `mkdtemp` output is never removed — low: a deliberately disposable directory.
> - AA repeatable command copies Gate 4 flags by hand — low: a dated record of the exact passing command, not a scanner.
> - BH README link uses a mutable `blob/main` anchor — low: verified locally; append-only ledger headings are not renamed.
> - EC same `blob/main` anchor concern — low: duplicate of the BH entry above.
> - BH spec front matter has `context: []` — low: the fix edits the spec front matter, and Implementation Notes already name the regenerated context.
> - EC duplicate of the NuGet flat-container ordering concern — false: see the first rejected entry.
>
>
> ### Follow-up Blind Hunter triage (2026-10-26)
>
> The oneshot route ran Blind Hunter and skipped Edge Case Hunter and Verification
> Gap. All five findings were checked. Four were patched; one question about the
> concurrent Story 13.6 amendment was deferred as unverified. The seven outstanding
> pass-2 patches above are complete; the eighth was already resolved by status sync.
>
> - BH-F1 — low / patch: the record promised fresh checks but only retained original-delivery results. Added Fresh follow-up verification with executed commands, counts and the strict failure limitation, separate from historical evidence.
> - BH-F2 — medium / patch: run-level queries select the latest attempt after a rerun. Changed reproduction to `/attempts/1` and `--attempt 1`; fresh exact-attempt queries confirm the recorded source, CI success, Quality failure and Gate 4 success.
> - BH-F3 — low / patch: cancelled preceding runs also contained the delivery. Corrected the description to first completed, non-cancelled CI/Quality runs.
> - BH-F4 — low / patch: wording asserted a committed follow-up before a commit existed. Changed it to a commit-message requirement and post-commit classification check; the exact candidate has passed pinned commitlint.
> - BH-F5 — maybe-false / defer, medium if confirmed: the concurrent Story 13.6 amendment requires existing realms and clients to be preserved, but its matrix currently names only fresh-realm verification. The implementation is still being authored, so missing preservation behavior is not established. Inspect its completed helper/tests and verify an existing-realm restart with differing generated credentials before judging the behavior. Recorded in deferred-work; no Story 13.6 intent or implementation was edited by this follow-up.
>
> ### Review Findings
>
> Code review pass 3 (`bmad-code-review`, 2026-10-26) covered `2c8e204c...5b8a8607` (22 files, +1359/−103). Blind Hunter, Edge Case Hunter, Verification Gap and Acceptance Auditor all completed. Acceptance Auditor reported no story-owned acceptance deviations. Result: 0 decision-needed, 7 patch, 5 defer, 8 rejected. The CI-pin decision was resolved on 2026-10-27: advance the hosted workflow pin to the gitlink.
>
> - [ ] [Review][Patch] Point hosted CI at the Builds gitlink that contains the stdin/TRX repair [.github/workflows/ci.yml:25] — resolved 2026-10-27, option 1: `references/Hexalith.Builds` is `09af6ef8`, whose `domain-ci.yml` keeps the TRX verifier off the project-list stdin. `ci.yml` still calls `domain-ci.yml@4eb33928a1d8c7775f97221cf9edc171db0cb5f8`. Advance that pin to `09af6ef818beb27490c87c00ed83dd581a7e6d8d`. (blind-hunter; medium)
> - [ ] [Review][Patch] Rendered realm adds `clientScopes` without `CreateDefaultClientScopes` [src/Hexalith.FrontComposer.AppHost/LocalWorkloadRealm.cs:64] — the checked-in realm has neither `clientScopes` nor `attributes`. The renderer always writes `clientScopes` and never sets `attributes.CreateDefaultClientScopes` to `"true"`. Keycloak 26 then skips built-in scopes (`openid`, `profile`, `roles`) for the existing user clients. `LocalWorkloadRealmPreservesUserRealmAndGeneratesPrivateMatchingCredentials` ignores added properties, and `LocalWorkloadRealmGrantsOnlyExplicitPlatformAudienceAndOperationScopes` requires the nine workload names only, so both stay green. (blind-hunter+edge-case-hunter+verification-gap; high)
> - [ ] [Review][Patch] AppHost workload wiring is asserted as source text [tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs:300] — `AppHostWorkloadWiringIsLocalAndUsesTheRenderedSecretParameter` reads `Program.cs` and checks substrings. It does not build the Aspire model, so a wrong `RealmImportPath` or secret callback still passes, and the invalid-bearer 401/403 script does not check secret agreement or the persistent refusal. (verification-gap+blind-hunter; medium)
> - [ ] [Review][Patch] `KeycloakPersistent` is parsed without the platform trim [src/Hexalith.FrontComposer.AppHost/Program.cs:29] — `bool.TryParse` does not trim, while `AddHexalithEventStoreSecurity` trims the same key before parsing. A padded `true` skips `LocalWorkloadRealm`'s refusal and still starts the persistent container, which does not re-import the generated secret. (blind-hunter; medium)
> - [ ] [Review][Patch] Invalid-bearer start merges stderr into the ownership JSON [eng/verify-apphost-invalid-bearer.sh:82] — `aspire start --format Json` is redirected with `2>&1` and then sliced from the first `{` line. A log line that begins with `{` makes the single-object check fail closed, and there is no `--log-file` child log. `eng/run-epic9-live-proof.sh` already separates that log. (blind-hunter; medium)
> - [ ] [Review][Patch] Accessibility result still says the workload client is unwired [\_bmad-output/implementation-artifacts/13-6-accessibility-result.md:28] — the same commit's `Program.cs` calls `WithEventStoreWorkloadClientCredentials`, and the repair spec's frozen block approves that amendment. The result still says the host never makes that call and that correction requires a separate amendment. (blind-hunter; medium)
> - [ ] [Review][Patch] Ledger omits the v4.7.0 inventory asset id and raw hash [\_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md:643] — the section stores the sealed-manifest SHA-256 and says the package inventory is `valid`, but it does not record asset `654681115` or raw SHA-256 `c1e6662f6042c6ec72165a666a51935a626867a5c2e259382a822b2530d30f0a`. Those values are in this spec's publication queries. (blind-hunter; low)
> - [x] [Review][Defer] Publish mode still sets a JWT authority without workload client credentials [src/Hexalith.FrontComposer.AppHost/Program.cs:24] — deferred: pre-existing. `WithJwtBearerSecurity` already set `Authentication__JwtBearer__Authority` before this change. The new call is limited to run mode. EventStore's publish path supplies external parameters; this AppHost did not. A published EventStore still fails `ValidateWorkloadAssertionIssuerOptions` when authority is set and client credentials are absent.
> - [x] [Review][Defer] HFC2122 still promises removal in 4.7.0 [docs/diagnostics/diagnostic-registry.json:2512] — deferred: pre-existing. `removedIn` is `4.7.0` and `FocusFirstColumnFilterAsync` remains in `FrontComposerShortcutRegistrar.cs:259`. This diff does not edit that lifecycle. Reconfirmed from the earlier deferral.
> - [x] [Review][Defer] Regenerated Epic 15 context dropped tenant/user and Fluent 5.0.1 posture [\_bmad-output/implementation-artifacts/epic-15-context.md] — deferred: agent-context file. The diff removes the mismatch/render-fault ban on tenant and user values and the "Components + Icons 5.0.1 GA not approved" sentence. Reconfirmed from the earlier deferral.
> - [x] [Review][Defer] Recorded invalid-bearer run is still exit 1 [\_bmad-output/implementation-artifacts/13-6-accessibility-result.md:24] — deferred, medium if confirmed: the committed result is the pre-wiring run (curl exit 28, task unchecked). Whether `5b8a8607`'s wiring returns four 401/403 responses was not run. Settle by running `eng/verify-apphost-invalid-bearer.sh` against that AppHost.
> - [x] [Review][Defer] Commit `62e3664c` is labelled Story 15.5 and contains only Story 13.6 paths — deferred: already accepted on 2026-10-26. Repair requires a history rewrite, which that decision declined.
>
> #### Rejected
>
> - Persistent Keycloak now throws — false: `LocalWorkloadRealm.Create` refuses `KeycloakPersistent=true` because a reused container does not re-import, and the amendment forbids resetting an existing user realm. The throw is the guard.
> - Audience list omits platform services — false: `sample`, `tenants`, `parties` and `counter-scope-fixture` are this AppHost's domain-service app ids. EventStore's smaller realm belongs to a different host.
> - Dispose leaves the secret behind — low: the unowned-file throw is the tested refusal in `LocalWorkloadRealmCleanupPreservesUnownedFiles`. A SIGKILL sweeper would add lease machinery for a path normal shutdown already cleans.
> - Describe fails when `eventstore-admin` exists — false: the script calls `aspire describe eventstore`, which selects that resource. Admin resources are a different describe argument.
> - DocFX setup failures all say "run dotnet tool restore" — low: the catch is intentional path redaction. `dotnet nuget locals` is not an everyday hang, and a timeout would be new process machinery. Already deferred as unverified from Story 15.4.
> - Spec `done` vs sprint `review`, and strict validator exit 1 — false: the spec records both. The sprint row stays `review` for maintainer acceptance, and the validator failure is the accepted `unmapped`/`interleaved` history.
> - README `blob/main` anchor is unresolved — false: the ledger heading is `Story 15.5 Compatibility Baseline Reconciliation (2026-10-26)`, the README uses that anchor, and `5b8a8607` is `main`.
> - Missing lock-directory preflight — low: the default lock root is `/tmp`, which is present for normal local and CI runs. A pre-check is an extra branch for a custom `FC_EPIC9_LOCK_ROOT`.
>
>
> ### Current review ownership reconciliation (2026-10-29)
>
> The pass-3 checkboxes above preserve that dated review snapshot. Their current
> ownership/dispositions are below; they are not seven new baseline-amendment tasks.
>
> | Historical pass-3 finding | Current disposition and evidence |
> | --- | --- |
> | CI pin requests `09af6ef8` | Superseded by independently owned Story 13.6 adoption. `.github/workflows/ci.yml:25` consumes `6952b59c3486ee50d32056c3fee07a07e8120bd5`. A fresh read of that exact GitHub workflow source confirms four heredoc-isolated `PYTRX` validators; no workflow pin was changed here. |
> | Missing `CreateDefaultClientScopes` | Resolved by Story 13.6. `LocalWorkloadRealm.cs:69` preserves/sets the attribute and its existing regression checks it. No realm code changed here. |
> | AppHost wiring asserted as source text | Still a verification gap at `FrontComposerUiAppHostTests.cs:326`; the existing case reads `Program.cs`. Explicit Story 13.6 deferred-work handoff appended; no Aspire model test or runtime fix claimed. |
> | `Boolean.TryParse` whitespace rejection | False. Fresh `pwsh -NoProfile -Command` checked `true`, space-padded true, and tab/CRLF-padded true; all parsed successfully as true (exit 0, `boolean-whitespace.log`). |
> | Invalid-bearer stderr merged into JSON | Still present at `eng/verify-apphost-invalid-bearer.sh:94`. Explicit Story 13.6 deferred-work handoff appended; no helper change claimed. |
> | Accessibility result says workload client unwired | Superseded historical observation. The current Story 13.6 result records token exchange and all four actual 401 responses, including attributed hosted results. No fresh bearer execution or whole-runtime pass claimed here. |
> | Missing original 4.7.0 inventory citation | Patched by the preserved October 29 draft observation: asset `654681115` and raw SHA-256 `c1e6662f6042c6ec72165a666a51935a626867a5c2e259382a822b2530d30f0a` are now explicit. The new approved observation separately cites the 4.7.1 assets. |
>
> At the implementation handoff, the numbered story and REL-BASE-1 alias remain
> `in-progress` pending the parent inventory correction and independent review;
> the Parent task audit above records the subsequent green gate. Epic 15 and all
> Fluent/Product, migration, publication and Release Owner approval states retain
> their existing independent ownership. Accepted original commit-scope defects,
> original baseline and historical unrelated-path declarations remain unchanged.
>
>
> ### Independent review of approved advancement (2026-10-29)
>
> All three current layers completed before classification. They reviewed the
> full original-baseline diff at `/tmp/fc-story15-5-full-history-411supss.diff`
> (1,219,068 bytes), including independently owned commits since the original
> baseline. Parent separately audited the complete 14-file current continuation
> and scoped runtime exclusions. Blind Hunter's ten findings all concern those
> inherited runtime/test additions; Edge Case Hunter found the affected derived
> configuration seal; Verification Gap found inherited ordinary Tenants wiring
> coverage. No public/runtime/dependency selection change is added by triage.
>
> | Finding | Verdict and evidence | Route |
> | --- | --- | --- |
> | B1 typed input mounts after first render | medium: `FcDestructiveConfirmationDialog.OnAfterRenderAsync` returns on later renders, while `RequiredName` is mutable and renders the input conditionally; its accessibility observer is not installed for a later mount. | defer to Story 13.6; inherited runtime excluded by approved intent. |
> | B2 reconciler UI callbacks resume off dispatcher | medium: `Reconcile`/`IssueCommand` await with `ConfigureAwait(false)` and then invoke Action callbacks without renderer dispatch; ordinary asynchronous Blazor adapters can update UI off context. | defer to owning feedback work; runtime/API change excluded. |
> | B3 one connected confirmation followed by failed/stale read stalls | medium: the failed/stale read leaves completion pending, while the fallback wrapper suppresses polls whenever `IsConnected()` is true; absent a new notification only cancellation completes it. | defer to owning feedback work; inherited behavior. |
> | B4 per-read cancellation token ignored | medium: `TryReconcileAsync(CancellationToken ignored)` uses only operation `token` for gate/read, so a caller fallback's bounded read token cannot cancel that read. | defer to owning feedback work; inherited behavior. |
> | B5 Current may describe a pre-command record | maybe-false, medium if confirmed: core accepts Current and its public freshness enum describes the current projection, but the request explicitly leaves domain mapping caller-owned. A real adapter returning Current for pre-command state plus a disconnected fallback reproduction would establish false confirmation; no such adapter failure was demonstrated here. | defer unverified to owning feedback/adapter work. |
> | B6 typed confirmation help lacks description association | medium: markup renders `ConfirmationHelp` in an unlabelled paragraph; `aria-describedby` names only the body, and the projection cannot discover that help. | defer to Story 13.6 accessibility work; inherited markup. |
> | B7 /tenants route assertion can pass a pending/error surface | medium: after the second navigation the live case checks only focused heading and three absent selectors; it does not reuse the stronger terminal data/empty checks above. | defer to Story 13.6 full-topology verification. |
> | B8 real .NET-to-browser download path is uncovered | medium: the browser suite fabricates `arrayBuffer()` and C# tests mock interop, leaving `DotNetStreamReference` transport unexercised. | defer to owning download work; no new failure claimed. |
> | B9 feedback manifest omits contract modifiers | medium: `FormatParameters` records only types; property formatting treats accessor existence as visibility and omits init/nullability/defaults, allowing some future source-contract changes to evade that snapshot. | defer to owning public-surface verification; existing ApiCompat remains required. |
> | B10 new service adopter documentation missing | medium: repository `docs/` has no registration/service/reconciler symbol matches, leaving adapters without stream/cancellation/dispatch/lifetime examples. | defer to owning feedback/download documentation work. |
> | V1 ordinary Tenants receiver binding lacks executable test | medium, pre-verified: the source-string AppHost case passes with the receiver-policy variable substituted; disposable verification overwrites that binding, and the live suite is opt-in. | defer to Story 13.6; approved intent excludes AppHost/runtime changes. |
> | E1 changed XML invalidates consumer configuration seal | medium: `evaluate_consumer_projections` hashes all committed build configuration and compares it to the enrolled seal, so changing the shared targets and Contracts.UI project rejects the candidate even with unchanged source selectors. | patch: recompute only that derived metadata; preserve guards and separately validate the actual prior-policy transition. |
>
>
> ### Review correction and final local disposition (2026-10-29)
>
> E1 was patched by changing only the existing derived consumer configuration
> seal in `eng/dependency-graph-policy.json` from
> `68386ed899cdef31131e081c321424fa18af8864b8d8efcd6f59eae99a870fca` to
> `f5186d1b483c33e065ac542374a4b90c0da8257782ebc871d29aaf0ef3613762`.
> A deep policy comparison confirms every other policy value is unchanged.
> The 39-file committed configuration map differs from the continuation base
> only in `Directory.Build.targets` and Contracts.UI's project baseline literal.
> No source, selector, catalog pin, trust identity, or validator guard changed.
>
> `python3 -m unittest tests.eng.test_dependency_graph.ConsumerProjectionTests tests.eng.test_dependency_graph.ApprovedProjectionExpectationTests`
> — exit 0, 21 passed in 7.947s; log
> `/tmp/fc-story15-5-implementation-20261029-e4k5a67r/consumer-seal-focused-tests.log`.
> All previously green package/test lanes remain applicable to this derived JSON
> metadata correction. Current total: 379 focused tests passed and seven real
> ApiCompat packs passed; the failed first UI inventory attempt remains recorded.
>
> Parent created isolated scratch commit
> `8ac611e0ac8eba0386cb63bac47148fa9fb014eb` after pinned-message validation,
> without moving HEAD or a branch. Its exact source/configuration includes the
> completed amendment and corrected seal; later changes are documentation/status
> only. `python3 eng/dependency_graph.py --root . validate --commit 8ac611e0ac8eba0386cb63bac47148fa9fb014eb`
> — exit 0, `ok=true`, 69 edges, eight unchanged selectors and the corrected
> consumer projection. Original Platform source/inventory and root Builds pins
> are preserved. Command/output records are in
> `/tmp/fc-story15-5-implementation-20261029-e4k5a67r/candidate-governance-results.json`
> and `candidate-graph.log`; these are disposable local verification artifacts.
>
> **Separate prior-policy push gate remains blocked:**
> `python3 eng/dependency_graph.py --root . diff --event push --event-base 612d23485d7e2845d22102621a38d6c904e1ea90 --candidate 8ac611e0ac8eba0386cb63bac47148fa9fb014eb`
> — exit 1, `consumer Compile/ProjectReference configuration changed from its sealed source projection`.
> This uses the actual prior active policy and is not relabelled as a pass or
> repaired by substituting candidate policy. The baseline configuration change
> requires a separately governed integration/activation path before a push from
> that prior base can qualify. No new transition mechanism, validation exception,
> publication authorization, push, or hosted CI run is implied by local completion.
> The accepted historical story-accounting failures remain separate limitations.
>
> All three review layers completed: one current-amendment metadata correction,
> eleven inherited follow-ups (including one unverified adapter concern) recorded
> individually in deferred-work, and no runtime/API changes made from that review.
> The spec records local implementation completion; sprint and REL-BASE-1 move to
> review for maintainer acceptance. Epic 15 and independent approval gates remain
> unchanged. This does not claim hosted/integration readiness.
>
> Pinned commit-message check:
> `node node_modules/@commitlint/cli/cli.js --edit /tmp/fc-story15-5-implementation-20261029-e4k5a67r/commit-message.txt --verbose`
> — exit 0, zero problems/warnings. Installed CLI 21.2.2 equals the repository's
> package-lock pin; successful evidence is `commitlint.log` in that scratch path.
>
>
> Final post-review documentation and artifact hygiene checks passed. The final
> scratch story-accounting run still exits 1 for preserved historical/later
> ownership failures, while scratch commit
> `8ac611e0ac8eba0386cb63bac47148fa9fb014eb` itself is `story-id=match` and
> `disposition=owned`, with all its paths owned. Its exact output is
> `/tmp/fc-story15-5-implementation-20261029-e4k5a67r/final-scratch-story-accounting.log`.
> The final diff check detected one trailing blank line in the appended deferred
> entries; removing that blank line is the only formatting correction.

### spec-15-5-repair-verification-blockers.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-5-repair-verification-blockers.md)

> title: 'Story 15.5: Repair Verification Blockers'
> type: 'bugfix'
> created: '2026-10-29'
> status: 'done'
> route: 'oneshot'
> story_id: '15.5'
> story_key: '15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline'
> baseline_commit: '2fcb1e9b5802ed32fc387680c6e42369130e0384'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-15-context.md'
>
>
> <frozen-after-approval reason="bounded repair explicitly requested by the user; prior completed specifications remain historical context">
>
> ## Intent
>
> **Problem:** Current HEAD's Quality governance cannot read EventStore's exact selected catalog object from the root Builds object store. Testing's package-boundary checks expect localization 10.0.13 although the selected catalog supplies 10.0.14.
>
> **Approach:** Extend the existing dependency-graph engine with explicit, bounded catalog-object acquisition from the active base policy's canonical Builds identity before Quality governance. Reuse committed depth-one/depth-two edge collection and exact-object verification; ordinary validation remains read-only and fails closed. Update only Testing's expectation to 10.0.14. Run focused regressions, dependency governance, actual clean-consumer checks and the existing seven-library ApiCompat lane. Append exact outcomes to the existing handoff and ledgers. Preserve dependency selections, catalogs, gitlinks, guards, Git history, original story baseline and all independent approvals. Never initialize nested submodules. Keep the concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c strict attribution failure explicit.
>
> </frozen-after-approval>
>
> ## Implementation Notes
>
> - This new bounded continuation follows the completed activation-handoff spec; its original baseline 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6 and frozen intent remain unchanged. The new baseline records this repair's starting source, not a replacement for prior attribution.
> - Intent gaps: none. Irreversibles: none; no history rewrite, dependency update, remote write or nested checkout. Footprint: existing Python graph engine/tests, Quality preparation, CI governance assertion, one Testing expectation, append-only handoff/ledgers and this continuation. No runtime or public library API changes.
> - Reuse `_owner_edges`, canonical identity URLs, bounded network retry and exact commit/blob checks. Gather and validate both base/candidate inventories before any fetch, deduplicate only Builds selectors, use the root Builds store, and refuse zero-base or untrusted mappings. No automatic networking in graph collection, semantic validation or C# tests.
> - Initial root/hosted main: 2fcb1e9b5802ed32fc387680c6e42369130e0384; clean main. CI 40921392978 attempt 1 fails Testing's two recorded cases; Quality 40921392023 attempt 1 job 123615929938 fails the catalog lookup and skips ApiCompat Gate 4. These hosted observations do not establish results for the repair.
> - Root Builds e38700b3a8de8ef57342688e9dfbbe3f573201ff stays selected. Root EventStore 71829366dd34406119f80d7a37a30ac48e9ed48c selects missing Builds a9455fb3b57a65233020f4b3fc61426514521d7c. Ordinary graph validation reproduced exit 1 before acquisition.
> - The original strict command against concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c reproduced exit 1: story-id=no-match, disposition=unmapped, four listed-unowned delivery paths. No exemption or acceptance is granted.
> - Scratch logs: `/tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/`. Sprint Story 15.5 and REL-BASE-1 already remain at review; monotonic synchronization preserves them.
>
> ## File List
>
> - `eng/dependency_graph.py`
> - `tests/eng/test_dependency_graph.py`
> - `.github/workflows/quality.yml`
> - `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`
> - `tests/Hexalith.FrontComposer.Testing.Tests/PackageBoundaryTests.cs`
> - `_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
> - `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
> - `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`
> - `_bmad-output/implementation-artifacts/deferred-work.md`
>
> ## Verification
>
> All runs use the local repair worktree rooted at
> `2fcb1e9b5802ed32fc387680c6e42369130e0384`, with unchanged production sources,
> dependency selections and policy. SDK 10.0.403 satisfies global.json's 10.0.402
> latestPatch policy; runtime is 10.0.14. Logs are in the scratch directory above.
> Release builds below reproduce the package-based CI lane required for the
> package/ApiCompat checks; no source-mode topology acceptance is claimed.
>
> - `dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>   — exit 0, zero warnings/errors. Its initial built boundary class reproduces
>   5 total / 2 failed (localization diagnostic and consumer precondition).
>   After the one-line correction,
>   `dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj --configuration Release --no-restore --nologo -m:1`
>   exits 0, zero warnings/errors.
> - `dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Testing.Tests.dll -class Hexalith.FrontComposer.Testing.Tests.PackageBoundaryTests`
>   — final exit 0: 5 passed, zero failures/errors/skips/unrun. The real clean
>   consumer packs four packages, restores and compiles with local package/fallback
>   sources and 10.0.14, and checks package-only assets. Its generated smoke test
>   is compiled, not executed by this existing test.
> - `dotnet build tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>   — exit 0, zero warnings/errors.
>   `dotnet tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Contracts.UI.Tests.dll -class Hexalith.FrontComposer.Contracts.UI.Tests.PackageBoundaryTests`
>   — exit 0: 4 passed, zero failures/errors/skips/unrun, including its actual
>   temporary consumer build/executable run.
> - `python3 -m unittest tests.eng.test_dependency_graph.ConsumerProjectionTests -v`
>   — exit 0: 26 passed in 28.704s, including six new acquisition regressions.
>   They retain missing-object refusal before acquisition, exact commit/catalog
>   verification, canonical remote use despite an untrusted origin, idempotence,
>   unchanged checkout/catalog bytes and absent nested initialization; candidate
>   self-authorization, zero base, unavailable refs, false fetch success and edge
>   limit overflow are rejected.
> - `python3 -m unittest tests/eng/test_dependency_graph.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_handoff.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_validate_contract_artifacts.py eng.tests.test_validate_story_artifacts`
>   — exit 0: 421 run, 419 passed, 2 skipped in 115.015s. These include the focused
>   graph cases above. Expected negative-fixture diagnostics are retained in the log.
> - `python3 -m unittest tests/eng/test_pack_release_packages.py tests/eng/test_release_prepublish.py`
>   — exit 0: 60 passed in 4.125s.
> - `python3 eng/dependency_graph.py --root . acquire-catalogs --event-base a2ed597bfbf3e178928144963ad8c9cb63077b3c --candidate 2fcb1e9b5802ed32fc387680c6e42369130e0384`
>   — exit 0, seven distinct exact catalog revisions prepared; only the missing
>   a9455fb3b57a65233020f4b3fc61426514521d7c required network acquisition. The actual
>   Quality preparation shell block, extracted verbatim into
>   `quality-catalog-preparation.sh`, also exits 0 with EVENT_NAME=push,
>   PUSH_BEFORE=a2ed597bfbf3e178928144963ad8c9cb63077b3c,
>   PULL_REQUEST_BASE empty and CANDIDATE=2fcb1e9b5802ed32fc387680c6e42369130e0384.
>   Builds HEAD remains e38700b3a8de8ef57342688e9dfbbe3f573201ff, worktree clean,
>   catalog SHA-256 03632e3d36f63806e757a618f72ecc887aeacaefc1725750e706ebf88c4526cf;
>   nested initialized Git entries remain empty.
> - `python3 eng/dependency_graph.py --root . validate --commit 2fcb1e9b5802ed32fc387680c6e42369130e0384`
>   — after acquisition exit 1: `consumer projection root source selectors changed`.
>   `python3 eng/dependency_graph.py --root . diff --event push --event-base a2ed597bfbf3e178928144963ad8c9cb63077b3c --candidate 2fcb1e9b5802ed32fc387680c6e42369130e0384`
>   — exit 1, same guard. This supersedes the missing-object diagnostic without
>   claiming graph acceptance. The committed projection seals selectors hash
>   ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef and
>   Builds 81225bcb6151c38ae891abd9110af17385e1b3b9; current committed selectors hash
>   fabdab5dcd3946836a4fbd519875f58bf5ba374b96f1c071f15201cf9c428a38 and selected
>   Builds e38700b3a8de8ef57342688e9dfbbe3f573201ff disagree. No seal is refreshed.
> - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --nologo -m:1 -p:NuGetAudit=false`
>   — exit 0, zero warnings/errors.
>   `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`
>   — exit 1: 106 total, 104 passed, 2 failed, zero errors/skips/unrun in 40.681s.
>   CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds
>   reports the selector-seal guard above. GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns
>   encounters the pre-existing self-link `tests/e2e/node_modules/node_modules`
>   and reports `Too many levels of symbolic links`. The changed Gate2b workflow
>   assertion passed. No local dependency folder or unrelated guard is changed.
> - Executed the existing Quality Gate 4 run block verbatim with
>   `GITHUB_WORKSPACE=/home/administrator/projects/hexalith/frontcomposer bash /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/quality-gate4.sh`
>   — exit 0, all seven inventory-derived library packs passed in 22.391s. Each
>   exact command is `dotnet pack <inventory-project> --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/home/administrator/projects/hexalith/frontcomposer/artifacts/library-package-validation/<project-name>/bin/`.
>   No bypass or new suppression is used. This is a local execution of the existing
>   lane; hosted Gate 4 remains skipped at the observed source.
> - `dotnet pack src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj --configuration Release --output ./nupkgs-validation -p:Version=4.7.1-ci -p:PackageVersion=4.7.1-ci -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=4.7.1 -p:FrontComposerPackageValidationSkipBaseline=false -p:BaseOutputPath=/home/administrator/projects/hexalith/frontcomposer/artifacts/library-package-validation/Hexalith.FrontComposer.Cli/bin/`
>   — exit 0. Tool-layout packaging is additional to the seven ApiCompat libraries.
> - Initial `python3 scripts/validate-nuget-packages.py ./nupkgs-validation` exits 1:
>   eight packages expected, 15 found because seven old 4.4.0-ci packages already
>   exist. Preserve those unrelated artifacts. Copy the eight inventory-selected
>   4.7.1-ci nupkgs byte-for-byte into the fresh scratch `packages/` directory;
>   SHA-256 comparisons confirm unchanged copies.
> - `python3 scripts/validate-nuget-packages.py /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/packages`
>   — exit 0: all eight packages and kernel boundary validated.
> - `python3 scripts/validate-consumer-package-references.py /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/packages --work-directory /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/clean-consumers`
>   — exit 0 in 4.077s: both fresh PackageReference-only consumers restored/built,
>   zero warnings/errors; Contracts-only has no Blazor/Fluent/Fluxor runtime output.
>   The shared consumer script compiles these programs; execution is not claimed.
>
> ### Hosted scope and preserved attribution
>
> The original published-baseline spec retains baseline
> 2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb; the activation handoff retains
> 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6. Neither is moved by this new repair spec.
>
> Read-only rechecks use the GitHub connector's `github_fetch` with
> `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/git/ref/heads/main`
> and
> `https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs?head_sha=2fcb1e9b5802ed32fc387680c6e42369130e0384&per_page=15`.
> Hosted main remains 2fcb1e9b5802ed32fc387680c6e42369130e0384. Initial CLI queries
> before any changes agreed. The connector's `github_fetch_workflow_run_jobs`
> used run IDs 40921392978 and 40921392023; `github_fetch_workflow_job_logs` used
> jobs 123615256106 and 123615929938, all in Hexalith/Hexalith.FrontComposer.
>
> - [CI 40921392978, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40921392978/attempts/1)
>   remains failed on the two old Testing cases.
> - [Quality 40921392023, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40921392023/attempts/1)
>   remains failed on the missing catalog object; hosted ApiCompat Gate 4 is skipped.
>
> No new hosted run is claimed. Local package/ApiCompat success does not pass the
> live dependency guard, repair independent approvals, or close the original
> hosted closure criteria. Story 15.5 and REL-BASE-1 remain at review, with
> Release Owner, publication, Fluent, Product and EventStore approvals unchanged.
>
> `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md --candidate a2ed597bfbf3e178928144963ad8c9cb63077b3c`
> — exit 1, reproduced before implementation: `story-id=no-match`,
> `disposition=unmapped`, and all four delivered documents `listed-unowned`.
> This repair's separate scope accounting must never be reported as a passing
> strict attribution of that concurrent commit. No human disposition is inferred.
>
> ### Validation and preservation checks
>
> - The exact committed pre-repair engine was exported with
>   `git show 2fcb1e9b5802ed32fc387680c6e42369130e0384:eng/dependency_graph.py`
>   to scratch `dependency_graph-head.py`. Running
>   `python3 /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/dependency_graph-head.py --root /home/administrator/projects/hexalith/frontcomposer validate --commit 2fcb1e9b5802ed32fc387680c6e42369130e0384`
>   after acquisition also exits 1 with `consumer projection root source selectors changed`.
>   This confirms the newly reachable guard failure predates the repair.
> - `python3 eng/validate-story-artifacts.py` and
>   `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
>   — both exit 0. These checks validate the new repair's scope; they do not
>   reclassify the original concurrent delivery.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`
>   — exit 0, documentation validation passed. No fresh DocFX/snippet compilation
>   is claimed.
> - `git diff --check` — exit 0. All nine owned files use CRLF; the original
>   activation handoff, release ledger and deferred ledger retain complete
>   historical prefixes after repository newline normalization. No dependency,
>   policy, gitlink, baseline configuration or independent gate status is changed;
>   initialized nested Git entries remain empty.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/fc-15-5-ci-repair-20261029-Bfm7Wx6a/commit-message.txt --verbose`
>   — exit 0, zero problems/warnings. Installed CLI 21.2.2 matches package-lock.
>   The validated candidate is retained in local scratch before any commit.
>
> ## Review Triage Log
>
> Blind Hunter ran independently at the parent model level. The oneshot route
> skipped Edge Case Hunter and Verification Gap. All seven findings were checked
> against the actual code; all were patched, with no additional review work deferred.
>
> - BH-1 — medium / patch: a missing base-only root Builds object prevented reading
>   its depth-two inventory. Preparation now validates both root mappings against
>   the active-base policy, acquires only approved exact root Builds prerequisites,
>   then validates both full bounded inventories before acquiring other selectors.
>   This refines the initial Implementation Notes plan: full inventories cannot
>   precede fetching a missing root object that contains the inventory. Existing
>   offline validation, active-policy, identity and resource guards remain intact.
> - BH-2 — medium / patch: manual dispatch could select an unmerged branch's policy.
>   Require SELECTED_REF=refs/heads/main before treating CANDIDATE as a landed base;
>   unsupported/manual branch or tag refs fail before acquisition.
> - BH-3 — low / patch: the success fixture previously used identical revisions.
>   It now uses distinct base/candidate root Builds selectors with a missing
>   base-only object shared by a nested selector, and asserts exactly one fetch.
> - BH-4 — low / patch: candidate self-authorization refusal previously had warm
>   catalog objects. The fixture now withholds the base's nested catalog object,
>   proving rejection of untrusted candidate mappings before any network call.
> - BH-5 — medium / patch: actual committed absent, directory and oversized catalog
>   fixtures now exercise the content/type/size guards after commit verification.
> - BH-6 — medium / patch: uninitialized root Builds and mismatched root gitlink
>   fixtures now assert refusal before networking.
> - BH-7 — medium / patch: execute the actual extracted Quality shell block with a
>   stub acquisition command for PR, push and manual-main events; verify full argv
>   and exact GitHub env bindings. Manual unmerged/tag refs and unknown events are
>   refused before invoking the stub. Shell substring checks remain supplemental.
>
> ### Review-patch validation
>
> `python3 -m unittest tests.eng.test_dependency_graph.ConsumerProjectionTests tests.eng.test_dependency_graph.QualityCatalogPreparationWorkflowTests -v`
> — exit 0: 32 passed in 11.033s (29 projection/catalog and 3 workflow cases).
>
> `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -method '*Gate2bGovernanceStep_IsNotMarkedAdvisory'`
> — exit 0: 1 passed, zero failures/errors/skips/unrun.
>
> `actionlint -oneline .github/workflows/quality.yml` — exit 0.
>
> Final explicit acquisition again exits 0. Ordinary graph validate and the
> actual-parent push diff again exit 1 with the unchanged selector-seal guard.
> The final Python suite and final scope/documentation checks are recorded below.
>
> Final run of the same seven-module Python dependency/guard command above exits
> 0: 427 run, 425 passed and 2 skipped in 108.401s. `dependency-governance-final.log`
> retains expected negative-fixture diagnostics separately from the successful
> runner result. Final acquisition/validate/diff results are retained in the
> corresponding `*-final.json` logs. Production/package inputs were unchanged by
> review; the seven-library ApiCompat, eight package validations and actual clean
> consumer results above remain applicable, without another pack run.
>
> This bounded repair and its independent review are complete. The original Story
> 15.5 and REL-BASE-1 remain at review; live graph/governance, hosted CI/Quality,
> original concurrent strict attribution and independent approval gates retain
> their explicit failed, skipped or open dispositions. No new review fix is deferred;
> the existing selector-policy and workspace/hosted follow-ups remain handed off.
>
>
> ### Clean governance and source-authority continuation — 2026-10-30
>
> The [new qualification record](spec-15-5-qualify-the-governance-transition.md)
> continues this repair without changing its frozen intent, baseline, historical
> results or completed bounded-repair disposition. It records every exact command,
> source tuple, first/final environment result and remaining prerequisite.
>
> HEAD/hosted main initially matched f3fef9f2dad49638521d7bc2fd3bf43c8056b516.
> While this task was read-only, an external commit
> e7e892b6ed584501f6dd18e11acd299948c0113f recorded the existing Platform pointer
> and landed locally/remotely. Clean qualification is pinned to that source and its
> actual parent f3fef9f2dad49638521d7bc2fd3bf43c8056b516. This task made no change
> to dependency selections or unrelated workspace content.
>
> The active policy still authorizes Platform b742b1b7a496ac72d6961ca6db5213d3df42d234,
> root Builds 81225bcb6151c38ae891abd9110af17385e1b3b9 and root selector digest
> ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef. The exact
> current tuple selects Platform a8e6276b512186b1e9e35160b8c150a50a17f789 and Builds
> 0b17f8022cdc23b8b242b000f5b2aa15580184ac, root selector digest
> b6534b18c7f4462366def97b1a0e5e79d1224e17c3543833de3042895dc4a40d. Helper bytes,
> configuration and .gitmodules still match, but the inventory and root tooling
> source differ. No hashes were refreshed. AD-12 requires a reviewed inactive
> precursor to land before a later event can use that prior policy; candidate
> self-authorization and a scratch base remain forbidden. The ordinary current
> validate, actual-parent diff and catalog preparation all exit 1 on the owner pin.
>
> Clean checkout plus lockfile-only npm installation avoids the recorded self-link:
> infrastructure/CI governance is 105/106, with the projection guard the sole failure.
> The 427-case Python suite passes with two skips, 60 release regressions pass,
> Testing/Contracts.UI boundary classes pass 5/5 and 4/4, all seven existing ApiCompat
> library packs pass against 4.7.1, all eight package validations pass, and both
> additional fresh package-only consumers restore/build. No new suppression, guard
> change or nested initialization occurs. Exact logs are local scratch in
> `/tmp/fc-15-5-governance-20261030-zqwjdxk5/`.
>
> [CI 41023803195 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023803195/attempts/1)
> passes its build/test job but fails dependency governance; [Quality 41023802429
> attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41023802429/attempts/1)
> fails catalog preparation. Both reach actual-base Platform 2cbb8a68d277bdd55e321972b8aa11ef015fc54e's
> owner-pin refusal. Hosted infrastructure and ApiCompat remain skipped. These are
> existing push runs of e7e892b6ed584501f6dd18e11acd299948c0113f, not PR results.
>
> The relevant local gates remain failed, so no PR/push/merge is made under the
> user's passing-gates prerequisite. Story 15.5 and REL-BASE-1 remain at review;
> all independent approvals retain their dispositions. Strict attribution for
> concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c was rerun and remains exit 1:
> story-id=no-match, disposition=unmapped, four listed-unowned paths. No exemption
> or reinterpretation is introduced.
>
> Review-qualified observation at 2026-10-30 08:20:37 UTC: CI 41023803195
> attempt 1 is completed/failure; Quality 41023802429 attempt 1 remains in_progress
> without an overall conclusion, while its build-and-test job 123957050415 is
> completed/failure with infrastructure and ApiCompat skipped. The current Platform
> also selects nested Builds 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9, whose catalog
> object is absent locally; its digest is unavailable and no remote absence is
> inferred. This remains an exact-metadata prerequisite after authorized policy
> activation. The qualification record now contains full diagnostic code, actual-base
> coordinates, named skip reasons and a verified archive outside temporary storage
> with its checksum/retrieval path. No failed gate, old attribution failure or
> independent approval is reclassified.
