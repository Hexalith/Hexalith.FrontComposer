---
epic: 11
date: "2026-09-10"
verdict: "rejected"
criteria: "declared"
headless: false
---

# Epic 11 Retrospective

## Epic summary

Epic 11, **Release Readiness Remediation Program**, was selected explicitly. Its declared goal is to close release-readiness gaps across runtime reliability/security, adopter testing, route/package integrity, and maintainability without adding user-facing scope or reopening Epics 1–10 (`_bmad-output/initiative-frontcomposer/archive-v6/epic-11-context.md:5-7`). The epic and each delivery story have declared acceptance criteria in `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:1632-2345`.

- **Completion gate:** `sprint_status.py detect-epic --epic 11` found 24 scoped story keys and no unfinished stories. The source status file marks every Epic 11 queue key `done`, while the epic container itself remains `in-progress` and the retrospective was `optional` before this run (`_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml:143-168`).
- **Story evidence:** all 24 sprint-status entries have an implementation artifact or an explicit decision/decomposition record. Canonical artifacts include `11-0-*.md`, `11-1-*.md`, `spec-11-2-*.md` through `spec-11-9-*.md`, `11-11-*.md`/`spec-11-11-*.md` through `11-16-*.md`, the four 11.17 child records, three 11.18 child records, four 11.19 child records, `11-20-*.md` through `11-23-*.md`, and `spec-11-24-*.md`. Stories 11.17–11.19 are deliberately nonimplementable parents whose materialized children carry the delivery evidence (`_bmad-output/initiative-frontcomposer/archive-v6/epic-11-context.md:27-40,67`). Story 11.8 is represented by its signed decision contract rather than a standalone story file (`_bmad-output/initiative-frontcomposer/archive-v6/epics.md:1872-1897`).
- **Diff range:** `3b96613811791b86e815d1ecf5eb318900a79acc^..da178ddbda6bfe7b6fbf397d4cc31a3191fbc74c`. The left commit introduced Story 11.0 and the Epic 11 decision proposals; the right commit closed Story 11.24 in sprint tracking. The `git_evidence.py` pre-pass measured 706 commits, 63 merges (59 first-parent merges measured), 4,324 changed paths, 886,367 measured additions, 685,129 measured deletions, and 39 binary revisions. This is a co-mingled calendar range: only 13 commits name a supplied Epic 11 story ID in their subject, so per-story commit attribution is incomplete and aggregate review must be narrowed using story file lists and contracts rather than treating all 706 commits as Epic-owned.
- **Planning/context:** `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`, `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md`, `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md`, `_bmad-output/initiative-frontcomposer/archive-v6/epic-11-context.md`, the route/IA/kernel decision contracts, and story-specific evidence are available. The planning files currently have pre-existing uncommitted user changes; this retrospective reads them as current evidence and does not modify them.
- **Previous retrospective:** `_bmad-output/initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/epic-tooling-governance-follow-through-retrospective.md` is available, and Epic 10 action items are tracked with status/evidence in `sprint-status.yaml:499-557`.
- **Session evidence:** six persisted auto-run result summaries exist for Stories 11.1, 11.3, 11.6, 11.11, 11.16, and 11.23. Each records an invocation blocked by branch or dirty-worktree safety checks; no complete successful-session transcript was found. Process analysis is therefore limited to those recorded blockers and the story completion/review notes.
- **Working-tree boundary:** the repository already contained unrelated modified/untracked planning artifacts and modified submodule pointers before this run. They are excluded from the retrospective write set.

No unfinished Epic 11 story was accepted over; `pending_stories` was empty.

## Findings

### What landed well

- The main architectural changes are deliberate and traceable: generated command routes now use the approved `/commands/{BoundedContext}/{CommandTypeName}` family; MCP lifecycle state moved to a singleton store behind a scoped facade; Contracts became a UI-clean dual-TFM kernel with a separate `Contracts.UI`; and `ProjectionQuery` owns criteria while the v1.12 flat JSON shape remains compatible. The relevant current contract, route, package, and layering tests pass.
- Stories 11.15 and 11.16 consolidated the explicitly approved storage/snapshot, hydration, JSON, fatal-classification, and generated-literal clusters without falsely claiming every similar mechanism was unified. Focused consolidation tests pass: Shell layering 7/7, fatal-exception governance 2/2, `FcJson` 2/2, hydration 6/6, and generated literals 2/2.
- Story 11.23 activated Recommended analyzers with warnings-as-errors, and the Release solution build is currently clean: zero warnings and zero errors.
- Three real gaps visible at the Epic 11 endpoint were subsequently repaired: fatal fallback-polling hot restart and fatal-failure loss were fixed by `d6154159`, and the generated provider timeout now captures its cancellation token before the CTS can be disposed (`01744176`). Current source and focused tests preserve those repairs.
- Epic 10 follow-through was effective: its four retrospective actions are already `done`, and the corresponding validator, documentation-drift, Testing privacy, and route-decision evidence remains present.

### Blocking findings

1. **Story 11.24 identity/compatibility evidence is not coherent at current HEAD.** `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` expects the current Builds gitlink `35c3d1e5…`, while HEAD records `a32cb422…` (`tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:3862`). More fundamentally, the original epic criterion requires successful provider verification and AppHost smoke against the exact approved `bb94d93… / 3.91.1 / a8a50859…` tuple; the frozen story later allowed identity adoption independently of compatibility, and the archived evidence for that approved tuple records provider and smoke failures. The later passing evidence uses a different tuple. This is both a current red governance gate and an unresolved epic-to-story contract deviation.
2. **Story 11.23's analyzer seal is stale.** `AnalyzerPolicy_IdentifierInventory_MatchesSeal` reports 3,327 public test identifiers with SHA-256 `e33cb6e8…`, while the approval ledger seals 3,325 and `36c57e1b…` (`_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json:100-101`; `AnalyzerPolicyGovernanceTests.cs:464`). Recommended activation still builds cleanly, but the declared anti-drift gate does not pass.
3. **Two automated acceptance pins are red.** The Story 11.7 Playwright route test stops before activation because `getByRole('heading', { name: 'Counter' })` matches both the banner and main `<h1>` (`tests/e2e/specs/route-contract.spec.ts:18`); manual activation reaches `/commands/Counter/ConfigureCounterCommand`, so behavior works but its automated proof is broken. The SourceTools FC-NIP document contract also expects stale PRD text such as `Resolved 2026-08-12`, causing `SharedManifest_WhenApplied_PinsDocumentsAndExactTables` to fail (`tests/contract-fixtures/fc-nip-command-target-identity-contract.json:146-149`; `FcNipCommandTargetIdentityContractTests.cs:24`).

### Current cross-boundary risks

- The review lenses independently found that `ProjectionFallbackRefreshScheduler` treats a no-ETag response as unchanged when row count and total count are unchanged, even if row values differ, and retains the first lane when a `ViewKey` is re-registered with a changed tenant/query (`ProjectionFallbackRefreshScheduler.cs:48-64,289-312,449-453`). Both paths can leave a grid displaying stale or wrong-scope data and need deterministic regression coverage.
- Lifecycle identifiers are not fully consistent across packages. `TestCommandService` emits `test-message-0001`/`test-correlation-0001` although `CommandResult` documents ULIDs and Shell consumers validate them; MCP's regex accepts 26-character Crockford strings beginning with `8`–`Z`, which overflow canonical ULID range (`TestCommandService.cs:64-69`; `FrontComposerMcpLifecycleStore.cs:159-179,296-297`). Testing evidence serialization can also turn a configured fake outcome into a serializer exception, and its sensitive-key list covers only `token`, `secret`, and `password`, not common credential fields such as `Authorization`, `ApiKey`, `Cookie`, `PrivateKey`, or `ConnectionString` (`Evidence.cs:51-130`).
- The operator correlation contract remains split. `ScopeReadinessStorageReadyDispatched` passes short correlation IDs through `Bounded` unchanged, while lifecycle/HotPath events always use `sha256:<16 hex>`; Diagnostic and HotPath digest helpers also produce different formats. These are already tracked as open, implementation-approved DW-1769 and DW-1770 (`deferred-work.md:8596-8614`) and should not be duplicated as new debt.

### Evidence and process integrity

- Sprint tracking marks nonimplementable parents 11.17/11.18/11.19 `done` and contains no materialized child keys, contrary to the epic's decomposition rule that only children carry queue state (`epics.md:1643-1648,2048-2056,2089-2096,2128-2134`; `sprint-status.yaml:143-167`). This did not create a non-empty `pending_stories` result, but it weakens what that completion gate proves.
- Three done specs cite nonexistent `final_revision` objects: 11.7 `d481e8f…`, 11.9 `1946da3…`, and 11.12 `3c71ebbb…`. Stories 11.6 and 11.17c retain 8 and 15 unchecked top-level/review tasks respectively, and the 11.15 shadow spec remains `blocked` while its canonical artifact is `done`. Current artifact validation does not fail a done story solely for these contradictions.
- Architecture and epic planning still label several delivered 11.17–11.24 items `in review`, `backlog`, or blocked, and project context still describes the old Contracts.UI package baseline. These are planning/context drift, not evidence that the corresponding implementation did not land.

### Deferred or accepted findings

- CLI migration/inspection limits identified again by the code lenses—SDK default compile items, incomplete MSBuild `Remove`/`Exclude` evaluation, unreadable project handling, submodule-boundary read failure, and path-like `--configuration`—are already open as DW-1613, DW-1614, DW-1616, DW-1628, DW-1630, and DW-1631. They remain deferred; this retrospective does not duplicate them.
- The large `ProjectionSubscriptionService` and SourceTools emitter classes remain maintainability hotspots, but their growth is coupled to complex lifecycle and generated-code behavior. Decomposition is recommended as separately specified work, not as an acceptance blocker or an opportunistic retrospective patch.
- QueryRequest's zero-value write/read asymmetry is accepted as-is because Story 11.13 explicitly records it as faithful v1.12 wire compatibility. The Contracts.UI assembly move, public hydration-enum replacement, MCP benchmark relocation, and limited 11.15 consolidation scope are likewise documented intentional deviations.

## Behavior verification

- `dotnet build Hexalith.FrontComposer.slnx --configuration Release -m:1 -p:NuGetAudit=false`: **passed**, 0 warnings, 0 errors.
- Current project lanes: MCP **391/391**, Contracts **233/233**, Testing **59/59**, Contracts.UI **10/10**, and CLI **73/73** passed. SourceTools finished **1,276 passed / 1 failed**; Shell finished **2,724 passed / 2 failed**. Each of the three failures reproduced in an isolated filtered run.
- The isolated failures are the current Builds-gitlink mismatch, analyzer identifier-seal drift, and stale FC-NIP documentation fixture described above.
- Aspire runtime verification recovered from an initial locked Shell DLL by stopping the stale host and restarting cleanly. Security, EventStore, Tenants, Parties, FrontComposer UI, and Counter Web all became healthy. The unauthenticated FrontComposer tenant page failed closed as intended; its Blazor connection established successfully, with only a favicon 404 in the browser console.
- Live route behavior passed manually: the Counter command palette opened `ConfigureCounterCommand` at `/commands/Counter/ConfigureCounterCommand` and rendered the five-field form. The automated Playwright route contract failed before that step because of the duplicate-heading locator ambiguity.
- Aspire and browser sessions were stopped after verification; no application host was left running.

## Previous-retro follow-through

No Epic 10 action requires a proposed status transition; all four are already `done` in `../../archive-v6/sprint-status.yaml`.

- **E10R-AI-1:** landed. `artifact_validation_failed` remains a hard completion blocker in `story-review-reconciliation-checklist.md:47`, with regression coverage in `eng/tests/test_validate_story_artifacts.py:3465`.
- **E10R-AI-2:** landed. Contract-document verification remains required by `story-review-reconciliation-checklist.md:45` and `doc-drift-sweep-checklist.md:5-21`.
- **E10R-AI-3:** landed. Story 11.6 carries the property-name/dictionary-key and path-redaction criteria, and the Testing lane passes 59/59.
- **E10R-AI-4:** landed. The approved route contract is recorded in `fc-route-generated-command-route-contract-2026-07-05.md`, implemented by `GeneratedCommandRoute`, and demonstrated in the live route check.

## Action items

1. **E11R-AI-1 — Architect + Release Owner:** reconcile Story 11.24's amended identity-adoption rule with the epic's exact-tuple compatibility criterion, align the current EventStore/Builds gitlinks and evidence, and produce one passing provider-plus-AppHost record for the tuple that release governance actually approves.
2. **E11R-AI-2 — Analyzer policy owner:** review the two new CA1707-scope identifiers, then intentionally reseal or correct the analyzer inventory so the approval ledger and governance test agree without weakening Recommended/warnings-as-errors policy.
3. **E11R-AI-3 — QA engineer:** make the Story 11.7 Playwright heading selector unambiguous and retain an assertion that command activation reaches the canonical generated route.
4. **E11R-AI-4 — Technical Writer + SourceTools maintainer:** update the FC-NIP semantic fixture to the current PRD contract and make the SourceTools documentation lane green; do not restore obsolete Epic 9 wording merely to satisfy the pin.
5. **E11R-AI-5 — Shell maintainer:** correct fallback-refresh change detection and duplicate-`ViewKey` registration semantics, with deterministic tests for equal-count changed rows, missing reducer pages under equal ETags, and changed tenant/query registrations.
6. **E11R-AI-6 — Testing + MCP maintainers:** make Testing fakes emit canonical deterministic ULIDs, reject overflow ULIDs at the MCP boundary, keep evidence serialization non-fatal, and cover common credential-key redaction.
7. **E11R-AI-7 — Shell observability owner:** implement the approved DW-1769/DW-1770 change using one canonical pseudonymization contract, then prove the same join token is emitted without raw correlation IDs across Diagnostic, lifecycle, and HotPath events.
8. **E11R-AI-8 — QA automation maintainer:** reconcile Epic 11 child queue keys, invalid `final_revision` values, unchecked tasks, and stale shadow-spec states; extend artifact validation so a future `done` story fails closed on the same contradictions.

Prevention lesson: run the default solution test lanes and a live browser pin again immediately before marking the retrospective/release gate complete; record exact immutable evidence identities in one authoritative contract; and make decomposed-child plus final-revision consistency mechanically enforceable rather than review-only.

## Acceptance verdict

**Rejected (machine verdict; declared criteria).** All 24 sprint-scoped story keys are `done` and `pending_stories` is empty, but acceptance still fails because declared criteria are not demonstrably met: the Story 11.23 analyzer anti-drift gate is red; Story 11.24's current identity proof is inconsistent and its original exact-tuple compatibility/smoke criterion remains unproven; and two automated acceptance/documentation pins fail. The successful Release build, broad passing test majority, healthy Aspire graph, and working manual generated-command route do not override those blocking findings.

No human override was provided during this run. Acceptance can be reconsidered after E11R-AI-1 through E11R-AI-4 are green and the remaining fix-now items have either landed or received an explicit owned disposition.

## Open questions

- Does the Story 11.24 human amendment supersede the original epic acceptance criterion, or must the approved historical tuple still pass provider and smoke verification? This requires Product Owner/Architect/Release Owner reconciliation; the retrospective does not rewrite the contract.
- Should the 11.17–11.19 parent entries be retained as summary keys in addition to materialized children, or removed so only child keys participate in completion detection?
- Which release milestone will own the already approved DW-1769/DW-1770 observability change and the existing CLI migration-safety debt?
