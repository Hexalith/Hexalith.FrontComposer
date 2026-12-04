---
title: "Story 15.4: Reject Excluded Fluent Catalog Identities"
type: "bugfix"
created: "2026-10-23"
status: "done"
route: "oneshot"
story_id: "15.4"
story_key: "15-4-i-doc-c-correct-the-fluent-ui-v5-contingency-identity"
baseline_commit: "73768df6d2dcd8e15e9c6f023f0a60f9cb3a3609"
review_loop_iteration: 0
context: []
ticket: 4
v6_source: "_bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity-2.md"
baseline_revision: "73768df6d2dcd8e15e9c6f023f0a60f9cb3a3609"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 15.4's selected-catalog parser accepts a Fluent PackageVersion with an Exclude attribute, although MSBuild can exclude that package entirely. Documentation validation then claims an identity that is not selected.

**Approach:** Extend the existing fail-closed parser to reject Exclude on either governed Fluent entry. Add committed-object regression fixtures for Components, Icons and an unresolved exclusion, plus a passing unrelated-package exclusion. Preserve current published identity, decision, dependencies and gitlinks.

</frozen-after-approval>

## Implementation Notes

- Follow-up to the completed original Story 15.4; its spec and accepted history are preserved. No intent gaps, irreversible operations or new APIs. Scope is the existing validator, its existing test helper and this spec.
- Reuse `Get-FluentCatalogVersions` in `eng/validate-docs.ps1` and `AssertFluentCatalogParityAsync` in `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs`. Reject any Exclude attribute on a governed entry, consistently with the existing conservative handling of conditional entries; unrelated items remain outside the identity predicate.
- MSBuild reproduction: `dotnet msbuild <temporary-catalog.proj> -nologo -getItem:PackageVersion` returns only Icons when Components excludes itself; exit 0. Evidence: `/tmp/frontcomposer-15-4-exclude-msbuild.log`.
- Baseline checks: focused Debug test-project build passed with zero warnings/errors; `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` and `python3 eng/validate-story-artifacts.py` passed. Existing 53-case documentation suite is running. Baseline logs use `/tmp/frontcomposer-15-4-recheck-*`.
- Sprint row is already at review, later than in-progress; the workflow's monotonic synchronization preserves it and Epic 15 in progress.
- Baseline AppHost command: `aspire start --non-interactive --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj` exited 2 before startup with CS1704 for duplicate Hexalith.Memories.Contracts and Hexalith.Memories.Client.Rest assemblies. Full log: `/tmp/frontcomposer-15-4-exclude-aspire-baseline.log`. This unrelated runtime dependency failure does not prevent the focused documentation lane; no dependency repair is in scope.
- New four-case regression method built successfully. Before the parser fix, the actual committed-object fixtures failed for all three governed-exclusion cases and passed for the unrelated excluded package: 4 total, 3 failed, exit 1. Command: `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -method '*FluentCatalogParityHandlesExcludedItemsAsync'`; log `/tmp/frontcomposer-15-4-exclude-red-tests.log`.
- Added the Exclude-attribute guard to the existing governed-entry predicate; no new resolver, registry or MSBuild evaluation. Test fixture messages were validated before fixture execution using the pinned commitlint CLI; successful evidence `/tmp/frontcomposer-15-4-recheck-fixture-commitlint.log`.
- After the guard, the same four fixtures pass: 4 total, zero errors/failures/skips/unrun cases, exit 0; `/tmp/frontcomposer-15-4-exclude-green-tests.log`. The actual documentation command also passes with zero blocking failures on the root HEAD-selected catalog; `/tmp/frontcomposer-15-4-exclude-docs.log`.
- The existing documentation suite, started before the patch, completed successfully: 53 total, zero errors/failures/skips/unrun cases, exit 0; `/tmp/frontcomposer-15-4-recheck-doc-tests.log`. Together with the post-fix four-case suite, 57 documentation cases passed.

## Review Triage Log

- Blind Hunter ran at the parent model capability; Edge Case Hunter and Verification Gap were skipped by the oneshot route. Every finding was checked against the actual code and fixtures.
- BH-1 — low / patch: the old literal-version diagnostic hid the unsupported Exclude attribute. The shared failure now explicitly names Exclude and retains bounded, relative, deterministic output.
- BH-2 — low / patch: the new cases did not distinguish the conservative attribute-presence policy from evaluating only matching exclusions. Added empty and unrelated-value exclusions on a governed entry; both must fail. The unrelated-package exclusion remains a passing control.
- BH-3 — low / reject: duplicating the disposable manual MSBuild fixture XML in this spec would add another example without improving normal validation. The complete catalog builder, mutations and assertions are checked in under FluentCatalogParityHandlesExcludedItemsAsync and AssertFluentCatalogParityAsync; the exact repeatable regression command is recorded above. No evidence is needed from the temporary log to rerun the regression. No work deferred.

## File List

- `eng/validate-docs.ps1`
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-doc-c-correct-the-fluent-ui-v5-contingency-identity-plan.md`

## Verification

- `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0, zero warnings/errors on the final tree; `/tmp/frontcomposer-15-4-exclude-final-build.log`.
- `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests` — baseline suite: 53 passed, zero errors/failures/skips/unrun; `/tmp/frontcomposer-15-4-recheck-doc-tests.log`.
- `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -method '*FluentCatalogParityHandlesExcludedItemsAsync'` — final six-case suite: 6 passed, zero errors/failures/skips/unrun, exit 0; `/tmp/frontcomposer-15-4-exclude-final-tests.log`. The two review regressions and passing unrelated-item control ran successfully.
- `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — exit 0 after the review patches, zero blocking failures; `/tmp/frontcomposer-15-4-exclude-final-docs.log`. DocFX and snippet compilation were intentionally skipped because publication content and snippet inputs did not change.
- `node node_modules/@commitlint/cli/cli.js --edit /tmp/frontcomposer-15-4-exclude-commit-message.txt --verbose` — exit 0, zero problems/warnings before the local commit; `/tmp/frontcomposer-15-4-exclude-commitlint.log`.
- Review is complete, both accepted findings are patched, and no work is deferred. Spec is done; the sprint row remains at review and Epic 15 remains in progress, as required by monotonic workflow synchronization.
- `python3 eng/validate-story-artifacts.py` — exit 0, Story artifact validation passed; `/tmp/frontcomposer-15-4-exclude-artifacts-global.log`.
- `python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-doc-c-correct-the-fluent-ui-v5-contingency-identity-plan.md` — exit 0, complete three-file ownership matches the preserved baseline; `/tmp/frontcomposer-15-4-exclude-artifacts-story.log`.
- `git diff --check` — exit 0. The final worktree contains only this follow-up's three owned files; no dependencies, gitlinks or published documentation changed.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity-2.md).

**Traces:** R6, R7. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As an adopter evaluating FrontComposer's Fluent dependency,
I want contingency documentation to identify the exact catalog-owned Fluent UI V5 version currently selected,
So that I do not follow guidance written for a stale release candidate.

**Acceptance Criteria:**

**Given** the selected Hexalith.Builds catalog and docs/fluent-ui-v5-contingency.md
**When** the documented Fluent identity is resolved
**Then** the document names the exact catalog-owned package identity and supported API/token posture
**And** it does not retain the stale rc.2 label when the selected catalog resolves another identity.

**Given** FLUENT-APP-1 is pending, accepted, or rejected
**When** contingency status is documented
**Then** the page reports that actual decision state without implying approval from package selection alone
**And** it cites the dated decision when one exists.

**Given** a future catalog change
**When** existing documentation validation runs
**Then** a focused mechanical drift check detects identity mismatch
**And** the check reuses the catalog/document validation path instead of introducing a second package-version registry.

**Given** an exact update cannot be made and Product grants a bounded exception
**When** the exception is recorded outside story completion
**Then** it names owner, rationale, expiry, and revisit trigger
**And** absence of either an updated document or valid exception leaves DOC-C open.

## Prior builds

### spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md

[Unchanged archived record](../../../archive-v6/build-records/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md)

> title: 'Story 15.4: Correct the Fluent UI V5 Contingency Identity'
> type: 'bugfix'
> created: '2026-10-23'
> status: 'done'
> route: 'dispatch'
> story_id: '15.4'
> story_key: '15-4-i-doc-c-correct-the-fluent-ui-v5-contingency-identity'
> baseline_commit: '386ec94fe6de8c027edb7d108dcece0bf5b0f4e4'
> review_loop_iteration: 0
> context:
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-15-context.md'
>
>
> <frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">
>
> ## Intent
>
> **Problem:** The page describes rc.2 although the selected catalog supplies Components and Icons 5.0.1 GA. Its API/upgrade guidance is obsolete; validation and publication exclude it.
>
> **Approach:** Publish accurate identity, API/token and contingency guidance, cite Story 13.9's dated decision, and extend the existing documentation gate to reject catalog/document drift.
>
> ## Boundaries & Constraints
>
> **Always:** Read root HEAD's gitlink-selected catalog object. Document both package IDs/versions in one table. Report the 2026-10-21 Product Owner + Architect decision as **not approved**; keep OI-4, FLUENT-APP-1, D-13 and G-4 open. Preserve receipt lifecycle and evidence rules. Fail missing/ambiguous authority with deterministic relative diagnostics.
>
> **Never:** Infer approval; change dependencies, gitlinks, runtime, evidence or unrelated statuses; implement canary/info-alias fixes; add registries, validators or evidence bundles. Correct the document without an exception.
>
> ## I/O & Edge-Case Matrix
>
> | Scenario | Input / State | Expected Output / Behavior | Error Handling |
> |---|---|---|---|
> | Identity parity | Selected catalog and document table | Exactly one matching row per package | Missing, duplicate, unresolved or mismatched identities fail |
> | Checkout divergence | Builds checkout differs from root-selected revision | Comparison still uses selected Git object | Missing gitlink/object fails; no checkout fallback |
> | Approval posture | Selected GA version; dated negative decision | Explicit not-approved state, date and receipt citation | Selection never grants acceptance |
> | Publication | Contingency page and normal docs command | Metadata, navigation, content and manifest include the page | Removed publication wiring is detected |
>
> </frozen-after-approval>
>
> ## Code Map
>
> - `Directory.Packages.props` imports Builds; HEAD selects `4248b8c70cb35ba79fdd7e4dd63049d4c73211a0`. Its `Props/Directory.Packages.props` pins both packages to `5.0.1`.
> - Story 13.9's `## Product Decision Receipt` supplies verified names and lifecycle rules.
> - `eng/validate-docs.ps1`: reuse content enumeration, failures and manifest. Migration parity tests extract actual PowerShell functions through the AST.
> - `DocsSiteValidationTests.ContentFiles()` omits the page; `MigrationCommandTests.CreatePublicationCopy()` lacks Git authority and needs isolated committed objects.
>
> ## Tasks & Acceptance
>
> **Execution:**
> - [x] `docs/fluent-ui-v5-contingency.md` — add metadata; replace stale identity, RC APIs, local pin/rollback commands, test counts and canary skeleton. Describe catalog-owned updates/rollback, Fluent 2 names, unsupported info token and FAST exclusion. Cite the dated receipt through a publication-safe repository link. Cover hosted Quality, separate human evidence, owner re-decision, patch/minor/major and breaking-change rules. State canary absence.
> - [x] `docs/docfx.json`, `docs/toc.yml` — publish the page under How-to, retaining the four existing top-level sections.
> - [x] `eng/validate-docs.ps1` — include the page in content/manifest inputs; invoke parity using selected catalog XML. Compare both table rows; reject absent/ambiguous authority and nonliteral versions. Derive expectations from the catalog; keep diagnostics bounded and relative.
> - [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs` — cover metadata, decision semantics and publication wiring. Exercise actual PowerShell with offline Git fixtures: match, either package missing/stale, duplicates, unresolved version, missing gitlink/object and advanced checkout. Prove integration with a full publication-command identity-drift case. Use PascalCase names.
> - [x] `tests/Hexalith.FrontComposer.Cli.Tests/MigrationCommandTests.cs` — adapt isolated publication fixtures to supply selected catalog objects; preserve migration-only failure assertions.
> - [x] This spec and `_bmad-output/implementation-artifacts/sprint-status.yaml` — record checks, review and File List; reconcile 15.4, retaining Epic 15 in progress.
>
> **Acceptance Criteria:**
> - Given the selected catalog, when documentation validation runs, then identities match and negative fixtures reject drift.
> - Given the receipt, when reading the published page, then API/token and upgrade guidance agrees, with explicit dated not-approved posture and unchanged approval gates.
> - Given final changes, when publication/regression checks run, then the page is validated, reachable and published; migration probes retain their intended failures.
>
> ### Review Findings
>
> - [x] [Review][Patch] Case-sensitive Exclude and Condition checks accept an MSBuild-effective exclusion [eng/validate-docs.ps1:432]
> - [x] [Review][Patch] An empty contingency page crashes validation instead of recording a failure [eng/validate-docs.ps1:454]
> - [x] [Review][Patch] Non-literal version fixtures stay green when the table repeats the non-literal token [tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs:403]
> - [x] [Review][Defer] Git catalog reads have no timeout [eng/validate-docs.ps1:358] — deferred: maybe-false, unverified medium. Settle by showing `rev-parse`, `ls-tree`, or `show` blocks on a prompt or lock while stdout and stderr are redirected.
> - [x] [Review][Defer] Package-cache lookup has no timeout when NUGET_PACKAGES is unset [eng/validate-docs.ps1:503] — deferred: maybe-false, unverified medium. Settle by showing `dotnet nuget locals global-packages --list --force-english-output` does not return when that variable is unset.
>
> #### Rejected
>
> - Story 15.4 commit `73768df6` did move Story 13.6 from `review` to `in-progress`. Commit `9c4166e4` (Story 13.6, 2026-10-25) kept `in-progress` and recorded that Quality gates remain blocked. The live row stays `in-progress`.
> - Choose/Otherwise pins are not recorded as selected identity. The item group's parent must be `Project`, so an Otherwise-nested entry fails closed (`eng/validate-docs.ps1:435`).
> - A four-part literal such as `5.0.1.0` fails closed. The governed packages use three-part versions, and widening the version grammar is extra surface.
> - A `PackageVersion` document element throws on a null parent. That shape is not the selected catalog, and the fix is a null guard on a path validation does not meet.
> - Git path, `GIT_DIR`, and symlink mismatches fail closed as unavailable authority. A hang was not shown for these local read commands.
> - A missing Builds checkout and a missing catalog blob share one unavailable-object diagnostic. Both already fail, and splitting the message adds a branch for a healthy-checkout case maintainers do not hit.
> - Exclusion fixtures do fail when the Exclude guard is removed. The table still matches `7.8.9`, so an empty failure list fails `ShouldNotBeEmpty`.
> - Prose and HTML tables sit outside the one markdown identity table. A missing markdown table already fails, and the `5.0.1` token sentence is a statement about that version.
> - A DocFX matcher load failure is reported as a publication miss. The pinned matcher loads in the normal docs run, and a more specific catch is extra branching.
> - `Get-ContentFiles` includes the page through the allowlist, and the metadata test asserts that inclusion. The unused pattern is a future-edit hazard, not a missed page.
> - `status: authored` is the value the story test locks. The page is in the How-to TOC. `how-to/index.md` lists guides that live in that folder. The receipt URL is the tested repository link.
> - A catalog Import is absent from the selected object. The story forbids MSBuild evaluation, and rejecting every Import is a new policy.
> - `git ls-tree` with no gitlink throws in the documentation publication fixture. The superproject has the gitlink, and the throw is a loud stop when that input is absent.
> - `git ls-tree` with no gitlink throws in the migration publication fixture for the same reason.
>
> ## Implementation Notes
>
> No intent gaps or irreversible actions. Dispatch covers publication wiring, Git-object authority and isolated consumers. Preserve Story 15.3's gates, diagnostics and ownership conventions.
>
> Approval recorded on 2026-10-23. Implementation starts at HEAD `8c61143ef4c6a983bfe1d25865857b9b4cd240c9`; the original baseline is preserved. Initial unrelated changes were captured in `/tmp/frontcomposer-15-4-initial-workspace.json` and `/tmp/frontcomposer-15-4-initial-workspace.diff`. Preserve the concurrent Story 13.6 change in sprint-status and all other existing edits.
>
> Baseline check: `aspire start --non-interactive --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj` exited 2 before startup: MSB3030, nine missing Hexalith.Commons.UniqueIds DLL/PDB/XML copy inputs in referenced EventStore/Parties Debug outputs. Log: `/tmp/frontcomposer-15-4-aspire-baseline.log`. No AppHost resource assertions ran; do not repair unrelated runtime/dependency work for this documentation story.
>
> ## Spec Change Log
>
> - 2026-10-23: Implemented the approved scope without changing frozen intent. The existing documentation validator now resolves root HEAD's Builds gitlink and reads its catalog Git object, rejects unresolved/ambiguous identities, checks the single two-package table and publication wiring, and includes the page in normal content/manifest inputs. Offline fixture commits are confined to temporary directories; the real repositories' index, dependencies and gitlinks are unchanged.
>
> ## Review Triage Log
>
> - 2026-10-23: Parent performed an independent read-only audit of the owned code/documentation diff and found no runtime or catalog changes. Required workflow review and final closure remain with the parent; implementation is ready for review.
>
> ### Workflow review — 2026-10-23
>
> All three layers ran at the parent model capability: Blind Hunter, Edge Case Hunter and Verification Gap. Each finding was graded before grouping. The broad baseline diff includes changes already present at implementation start; the user requested the Fluent contingency story, so unrelated runtime and accessibility work is outside that intent and is preserved.
>
> | Finding | Verdict / disposition | Verified evidence |
> |---|---|---|
> | BH-1 | medium / patch, grouped with EC-2 | PowerShell `-like` misses DocFX's zero-directory `**/*.md` exclusion; the old gate accepted a page DocFX omitted. Reused the pinned DocFX matcher and added negative plus unrelated-exclusion positive cases. |
> | BH-2 | medium / patch | The old TOC regex accepted an indented href inside a YAML description scalar. Require an items collection and named item; both description and item-name scalar spoofs now fail. |
> | BH-3 | medium / patch | Fence/comment filtering left a table inside raw HTML pre content countable although it rendered as code. Track raw pre blocks outside fences and regress both hidden tables and unrelated pre examples. |
> | BH-4 | medium / reject, outside requested intent | Contrast sampling starts outside-edge background resolution at the parent, losing target positioning. This helper predates 15.4 implementation and concerns concurrent Story 13.6 qualification, not the requested contingency guidance. No helper changes made. |
> | BH-5 | medium / reject, outside requested intent | The helper resets out-of-flow state at the containing block before its fill coverage check. The reported escaped-fill case concerns concurrent Story 13.6 and is outside this story's documentation goal. |
> | BH-6 | medium / reject, outside requested intent | Background coverage checks apply only to absolute/fixed escape, leaving relative offsets untreated. The existing contrast helper belongs to concurrent Story 13.6; it is preserved. |
> | BH-7 | medium / reject, outside requested intent | The helper exempts body unconditionally even when opaque html prevents canvas propagation. This pre-existing helper behavior is outside the requested Fluent contingency correction. |
> | BH-8 | medium / reject, outside requested intent | Bounding rectangles alone do not model rounded/background-clip fill footprints. This contrast qualification issue belongs to the concurrent accessibility work and is not changed here. |
> | BH-9 | medium / reject, outside requested intent | A hidden host returns before pseudo-element paint sampling despite visible pseudos. This is a concurrent Story 13.6 helper issue; no runtime or browser helper change is part of this story. |
> | BH-10 | low / reject, outside requested intent | Warning body comparison uses raw server Title while the rendered title can use the fallback, permitting duplicate fallback text. The emitter change was present before 15.4 implementation and is outside the contingency-document goal. |
> | EC-1 | medium / patch | Exact package filtering ignored an expression target such as `Update="@(PackageVersion)"`, which can change both effective versions. Reject unresolved item targets; preserve unrelated literal targets and add negative/positive fixtures. |
> | EC-2 | medium / patch, grouped with BH-1 | Independently reproduced the recursive exclusion false pass; the same pinned-matcher patch covers this finding. |
> | EC-3 | medium / reject, outside requested intent | Independently reproduced BH-9's visible pseudo omission. It belongs to the concurrent accessibility helper, outside the requested documentation story. |
> | EC-4 | low / reject, outside requested intent | Independently confirmed BH-10's effective-title mismatch. The pre-existing concurrent emitter work is preserved. |
> | VG-1 | medium / reject, outside requested intent | Pre-verified: the AppHost timing test checks source strings, while Playwright starts Counter directly; commenting the call leaves the source assertion green. The reviewer identifies existing R-VG02 ownership under Story 13.6. This runtime-harness work is outside the requested Fluent contingency correction. |
>
> Four owned root causes were patched through the original implementation agent. No owned finding remains unresolved, and no new deferred ledger entries were created. Ten review regressions cover six catalog/parser scenarios and four full publication cases. The first combined run exposed DocFX framework-copy selection in its positive exclusion case; the loader now chooses the highest compatible framework, and the final publication regression run passed 4/4.
>
> ### Matrix test audit
>
> - Identity parity: `FluentCatalogParityUsesRootHeadSelectedObjectsAsync` plus review-regression catalog cases exercise actual PowerShell against isolated committed objects.
> - Checkout divergence: AdvancedCheckout and DirtyCheckout cases pass using the selected object; missing gitlink/object/repository cases fail deterministically.
> - Approval posture: `FluentContingencyPreservesDatedDecisionAndReceiptLifecycle` covers the date, negative decision, receipt, open gates and evidence/lifecycle wording.
> - Publication: `FluentContingencyPublicationCommandChecksIdentityAndWiringAsync`, review publication cases and the metadata/navigation test cover real command integration, page input, DocFX exclusion, TOC and metadata.
>
> The initial 43-case class passed without skips; the final parent run below covers all original and added cases on the patched tree.
>
> ## Verification
>
> - Build affected test projects individually in Debug; run built xUnit v3 assemblies for docs and publication methods.
> - `pwsh ./eng/validate-docs.ps1` — snippets/parity/DocFX pass; inspect HTML identity and decision.
> - `python3 eng/validate-story-artifacts.py` plus per-story ownership checks — tracking/File List agree.
> - `git diff --check` — clean. Record expanded commands and environmental blockers.
>
> ### Implementation verification — 2026-10-23
>
> - `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0, zero warnings/errors. Log: `/tmp/story15_4_sourcetools_build.log`.
> - `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests` — exit 0, 43 passed, zero failed/skipped/errors. Includes 25 offline Git scenarios, six full publication-command scenarios, metadata and dated decision/lifecycle checks. Actual PowerShell functions are extracted through the AST; repeat execution verifies bounded, relative, deterministic failures. Log: `/tmp/story15_4_doc_tests.log`.
> - `dotnet build tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0, zero warnings/errors. Log: `/tmp/story15_4_cli_build.log`.
> - `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — exit 0, publication/metadata/parity manifest has zero blocking failures.
> - `python3 eng/validate-story-artifacts.py` — exit 0, `Story artifact validation passed`. Log: `/tmp/story15_4_artifacts_global.log`.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/story15_4_fixture_commit.txt --verbose` — exit 0, zero problems/warnings for the exact full fixture message `test: seed catalog fixture`, before any fixture execution. Successful pinned-CLI evidence is preserved in `/tmp/story15_4_fixture_commitlint.log`. Commits exist only inside disposable offline fixture repositories.
> - `dotnet tests/Hexalith.FrontComposer.Cli.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Cli.Tests.dll -class Hexalith.FrontComposer.Cli.Tests.MigrationCommandTests` — exit 0, 127 passed, zero failed/skipped/errors. Both publication probes preserve their migration-only failures, and all migration safety/parity regressions pass. Log: `/tmp/story15_4_migration_tests.log`.
> - `pwsh ./eng/validate-docs.ps1` — exit 0. All eight compile snippets pass; normal Release build, DocFX metadata and DocFX build complete; manifest has zero blocking failures. Log: `/tmp/story15_4_full_docs.log`.
> - Published `docs/_site/fluent-ui-v5-contingency.html` was parsed with Python `HTMLParser`: both package IDs and exact 5.0.1 rows, the dated not-approved decision, all four open gates and the repository receipt link are present. `docs/_site/toc.html` links the page and the normal manifest includes its input path. Generated API inputs are byte-identical to their pre-command backup; no unrelated generated changes were retained.
>
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md --base 8c61143ef4c6a983bfe1d25865857b9b4cd240c9` — exit 0, complete eight-path File List reconciles the actual implementation-start working changes and documented concurrent accessibility edits. Log: `/tmp/story15_4_artifacts_scoped.log`. The original baseline is retained; pre-existing Story 15.3-only paths since that older baseline are documented separately below.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md` — exit 0 against the preserved original baseline with the pre-existing Story 15.3 paths classified as unrelated. Log: `/tmp/story15_4_artifacts_baseline.log`.
> - `git diff --check` — exit 0. The existing `CommandFormEmitter.cs` LF/CRLF notice remains unrelated; it is not a whitespace-check failure.
>
> ### Final parent verification after review patches — 2026-10-23
>
> - `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0, zero warnings/errors; `/tmp/frontcomposer-15-4-parent-source-build.log`.
> - `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests` — exit 0, 53 passed, zero errors/failures/skips/unrun cases, including all ten review regressions; `/tmp/frontcomposer-15-4-parent-docs-tests.log`.
> - `dotnet build tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj --configuration Debug --no-restore --nologo -v:minimal` — exit 0, zero warnings/errors; `/tmp/frontcomposer-15-4-parent-cli-build.log`.
> - `dotnet tests/Hexalith.FrontComposer.Cli.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Cli.Tests.dll -method '*MigrationPublicationCommand*'` — exit 0, both publication probes passed without errors/failures/skips/unrun cases; `/tmp/frontcomposer-15-4-parent-cli-publication.log`. The unchanged migration behaviors retain the earlier 127-case full-class pass.
> - `pwsh ./eng/validate-docs.ps1` — exit 0 on the patched tree; eight compiled snippets, Release solution build and DocFX publication pass with zero blocking failures; `/tmp/frontcomposer-15-4-parent-docs-publication.log`.
> - Parent HTMLParser inspection confirms exactly one selected-identity table with both package IDs and two 5.0.1 values, dated not-approved posture, open gates, receipt citation, generated navigation and manifest inclusion.
> - `node node_modules/@commitlint/cli/cli.js --edit /tmp/frontcomposer-15-4-commit-message.txt --verbose` — exit 0, zero problems/warnings for the exact local commit candidate; successful evidence in `/tmp/frontcomposer-15-4-commitlint.log`.
>
> - `python3 eng/validate-story-artifacts.py` — exit 0; `/tmp/frontcomposer-15-4-parent-artifacts-global.log`.
> - `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md` — exit 0 with the preserved baseline and complete eight-file ownership; `/tmp/frontcomposer-15-4-parent-artifacts-story.log`.
> - `git diff --check` — exit 0; `/tmp/frontcomposer-15-4-parent-whitespace.log`.
>
> All matrix cases ran and passed. No new work was deferred. The unrelated AppHost baseline failure is recorded above. The workflow marks this spec done while retaining the sprint row at review and Epic 15 in progress.
>
> ## Documented Unrelated Changes
>
> - `_bmad-output/implementation-artifacts/deferred-work.md` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline, plus a concurrent Story 13.6 ledger append observed during verification; outside Story 15.4 ownership. This story did not edit the ledger.
> - `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `docs/how-to/migration-guides.md` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `docs/migrations/9.1-to-9.2.md` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `docs/reference/cli.md` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `docs/validation/producer-fingerprints.json` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `src/Hexalith.FrontComposer.Cli/MigrationPlanner.cs` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `src/Hexalith.FrontComposer.Cli/PathUtilities.cs` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
> - `src/Hexalith.FrontComposer.Cli/ProjectDocumentLoader.cs` — pre-existing Story 15.3 hardening merged before implementation HEAD `8c61143e`, after the preserved original baseline; outside Story 15.4 ownership.
>
> - `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `src/Hexalith.FrontComposer.AppHost/Program.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/RecordingHiddenDetailFocusModule.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Generated/CommandRendererWrapperIntegrationTests.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.CommandForm_DerivableFieldsHidden_OmitsHiddenFieldsOnly.verified.txt` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.CommandForm_ShowFieldsOnly_RendersOnlyNamedFields.verified.txt` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.cs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/helpers/responsive-accessibility.ts` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/scripts/a11y-state-evidence.mjs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/scripts/a11y-state-evidence.test.mjs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/scripts/validate-a11y-artifacts.mjs` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/specs/accessibility-state-matrix.spec.ts` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
> - `tests/e2e/specs/responsive-accessibility.spec.ts` — pre-existing concurrent accessibility work, outside Story 15.4 ownership.
>
> ## File List
>
> - `docs/fluent-ui-v5-contingency.md`
> - `docs/docfx.json`
> - `docs/toc.yml`
> - `eng/validate-docs.ps1`
> - `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs`
> - `tests/Hexalith.FrontComposer.Cli.Tests/MigrationCommandTests.cs`
> - `_bmad-output/implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md`
> - `_bmad-output/implementation-artifacts/sprint-status.yaml`
