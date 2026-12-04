---
epic: 9
date: "2026-08-11"
verdict: "rejected"
criteria: "declared"
headless: false
---

# Epic 9 Retrospective

## Epic summary

Epic 9, **Fresh-Row Producer and Row Identity**, attempted to close the deferred row-level fresh-item indicator gap through two stories. The current sprint status records `epic-9` and both story keys as `done`, while this retrospective was `optional` before this run (`_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml:124-127`). The script-backed completeness gate found 2 stories and no unfinished stories. The retrospective nevertheless found source-proven acceptance gaps in the delivered runtime composition.

### Stories and declared criteria

- **9.1 — FC-NIP row-identity producer decision record:** `done`; declares three acceptance criteria covering the exact payload, rejection of imprecise EventStore/nudge identities, and FC-NIP documentation ownership (`_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-fc-nip-row-identity-producer-decision-record-plan.md:5-24`).
- **9.2 — Wire `FcNewItemIndicator` producer and generated-grid consumer:** `done`; declares four acceptance criteria covering producer invocation, lane-scoped accessible rendering, dismissal semantics, and intentional SourceTools snapshot/public-surface treatment (`_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-wire-fcnewitemindicator-producer-and-generated-grid-consumer-plan.md:9-29`).
- The current epic specification retains the same decision and delivery contract and explicitly states that both stories are done (`_bmad-output/initiative-frontcomposer/archive-v6/epics.md:1329-1390`). The acceptance verdict therefore uses **declared** criteria.

### Git evidence

- Epic diff range: `e6dc465fa238f9913bb6fe855da8744692c01cae^..77db14b7e06c6093b9b564b0a922c022d62fdf30`. This includes the first Story 9.1 commit and ends at the commit that moved Story 9.2 to `done` (`77db14b7`).
- `git_evidence.py` measured 21 non-merge commits and 0 merges over that range. Subject matching with story selectors `9.1,9.2` attributed only 6 commits: Story 9.1's `e6dc465f` and five Story 9.2-labelled commits (`c23a1890`, `914279b4`, `f30a8ec4`, `88f0342c`, `8fff5ee5`). The implementation itself is bundled into `3b966138`, review/finalization changes into `712c5838`, and the `done` transition into `77db14b7`; none of those subjects names the story. The range therefore contains substantial unrelated Epic 10, Epic 11, planning, dependency, and visual-baseline churn that cannot be treated as Epic 9 output without path/commit reconciliation.
- The authoritative Epic 9 production implementation paths recorded by Story 9.2 are the pending-command row identity/resolver, EventStore status query, the command/grid emitters, focused Shell/SourceTools tests, and Verify baselines (`_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-wire-fcnewitemindicator-producer-and-generated-grid-consumer-plan.md:244-276`).

### Evidence inventory

| Evidence | Availability | Source |
|---|---|---|
| Epic specification and acceptance criteria | Available | `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:1329-1390` |
| Epic context | Available | `_bmad-output/initiative-frontcomposer/archive-v6/epic-9-context.md:1-34` |
| Story artifacts | Available | `_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-fc-nip-row-identity-producer-decision-record-plan.md`; `_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-wire-fcnewitemindicator-producer-and-generated-grid-consumer-plan.md` |
| FC-NIP decision contract | Available | `_bmad-output/contracts/fc-nip-row-identity-producer-contract-2026-07-04.md` |
| Full diff and commit history | Available, but heavily interleaved with other epics | `e6dc465f^..77db14b7`; `git_evidence.py` result summarized above |
| Sprint status | Available | `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml:124-127` |
| Previous retrospective | Available | `_bmad-output/initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/epic-aspire-grade-visual-refresh-retrospective.md` |
| Session/process record | Partially available | Story Dev Agent Records plus historical orchestration log `77db14b7:_bmad-output/story-automator/orchestration-9-20260704-182122.md:1-149` |
| Raw per-session transcripts | Missing | The orchestration log's `completedSessions` and Session References are empty; process-root-cause analysis is limited to timestamped orchestration actions and story records |

## Findings

### Consolidated review findings

The adversarial, edge-case, and verification-gap lenses were consolidated against current source. Reports already adjudicated by the Story 9.2 reviews, reports without a production trigger, and reports based only on historical line numbers were dropped or recorded as accepted/deferred rather than re-opened as defects.

| ID | Lens and evidence | Finding | Instance disposition | Upstream prevention |
|---|---|---|---|---|
| F9-01 | Verification gap / acceptance; `CommandFormEmitter.cs:751-768`; `PendingCommandPollingCoordinator.cs:10-13,40-53`; `StubCommandService.cs:73-121`; `CommandFormEmitterTests.cs:123-140` | A lifecycle-aware command service can report `Confirmed` through the generated form callback, but that callback calls `PendingCommandState.ResolveTerminal(...)` directly. Only the polling coordinator consumes `IPendingCommandOutcomeResolver`, which owns indicator publication. With the default stub's normal delayed callback, the pending entry can therefore become terminal without ever calling `INewItemIndicatorStateService.Add(...)`; the emitter test explicitly pins the bypass. This fails Story 9.2 AC1 for a shipped terminal path. | **Fix now** through E9-AI-1. | Require every command-terminal adapter to pass a composition test through the one producer boundary; prohibit direct terminal mutation in generated adapters. |
| F9-02 | Edge case / acceptance; `RazorEmitter.cs:797-814`; `CommandFormEmitter.cs:775-790`; repository-wide `PendingCommandRowIdentity` use search | The only generated `PendingCommandRowIdentity` cascade is inside stable-key grid field-slot rendering. A standalone create command has no existing row and therefore no framework-owned target identity; its generated form registers null projection/lane/entity metadata. Cross-row and target-status commands likewise inherit the source row rather than an explicit target. The story's primary “rows created or materially changed” intent is not implemented for those commands. | **Fix now**, with spec reconciliation, through E9-AI-2. | Make target projection/lane/entity/change-kind metadata an explicit command-to-projection contract, not an ambient consequence of where a form happens to render. |
| F9-03 | Verification gap / acceptance; `INewItemIndicatorStateService.cs:4-13`; `NewItemIndicatorStateService.cs:35-90,188-209`; `RazorEmitter.cs:1436-1445,1857-1862`; `CounterStoryVerificationTests.cs:145-194`; `FcNewItemIndicatorLaneIntegrationTests.cs:73-111` | Indicator state exposes no change notification. `Add`, timer expiry, filter/materialization removal, and clear mutate the dictionary, while generated grids only re-read `Snapshot` on another render. Existing tests add before initial render or manually call `cut.Render()`. Consequently a produced badge may not appear promptly and an expired/cleared badge can remain in the DOM until unrelated state changes, which fails the observable part of AC2 and AC3. | **Fix now** through E9-AI-3. | Every mutable UI service must declare how consumers are invalidated; tests must mutate after initial render and must not manually force the render under test. |
| F9-04 | Edge case / acceptance; `NewItemIndicatorStateService.cs:35-90,93-105,211-236`; repository-wide `Clear`/scope search | Tenant/user separation is checked only from `Add`; `Snapshot` does not enforce the scope boundary and there is no external scope-transition clear call. If scope changes before another add, the previous scope's entry remains readable/renderable. Story 9.2 AC3 explicitly names tenant/user scope dismissal. | **Fix now** as part of E9-AI-3. | Pin a scope-change test that changes user/tenant and reads/renders before any subsequent producer mutation. |
| F9-05 | Adversarial / contract; FC-NIP contract `Duplicate behavior`; `PendingCommandOutcomeResolver.cs:24-35,108-136`; `NewItemIndicatorStateService.cs:35-90` | Duplicate terminal observations for one `MessageId` are first-wins, but two confirmed message IDs for the same `(ViewKey, EntityKey)` each reach last-wins `Add`, replacing provenance and resetting the timer. The approved contract says to call `Add` exactly once per row as well as deduplicate by message ID. | **Fix now** through E9-AI-4. | Test both duplicate-observation and distinct-message/same-row cases at the producer boundary. |
| F9-06 | Verification and process; `e6dc465f^..77db14b7`; commits `3b966138`, `712c5838`, `77db14b7` | The formal epic range has 21 non-merge commits, but only 6 subjects match `9.1`/`9.2`. Implementation, review, and completion were hidden in unrelated proposal/submodule subjects and interleaved with other epics. Story artifact reconciliation eventually passed, but history cannot isolate the change for audit, bisect, or revert. | **Fix now** as a process action through E9-AI-5; do not rewrite published history. | Gate story completion on a mechanical story-id/commit-scope report in addition to changed-file/File List reconciliation. |
| F9-07 | Adversarial / performance; `RazorEmitter.cs:797-814`; Story 9.2 review `:411-440` | Stable-key grids allocate a row-identity value and `CascadingValue` per field cell. The Story 9.2 reviews already deferred the safe per-row hoist because `IsFixed=true` is unsafe under virtualization and the refactor changes many Verify baselines. | **Defer**, preserving the existing low/optional debt; not acceptance-blocking. | Measure generated-grid render cost before choosing a structural emitter seam; retain virtualization-reuse tests. |
| F9-08 | Prior human decisions; Story 9.2 review `:403-440` | An already-visible row or `IdempotentConfirmed` result may show a badge until the 10-second cleanup, and sort/search/page-size changes broadly clear badges. Both were explicitly adjudicated on 2026-07-05. | **Accept as-is**; do not re-flag without new product evidence. | Preserve the decisions in the contract or successor story so later reviews distinguish intentional UX from regressions. |

### Aggregate views

- **Architecture delta:** Checked. `SourceTools` still references only `Contracts`, Shell owns EventStore/runtime state, and the generator refers to Shell runtime types only in emitted strings. No project-reference inversion attributable to Epic 9 was found.
- **Duplication:** Checked across the row-identity/resolver/status-query/emitter paths. No duplicate producer algorithm was found; the material issue is bypass of the single producer boundary, captured by F9-01.
- **Large-file pressure:** `RazorEmitter.cs` grew from 1,625 lines before the epic to 1,735 at the done transition and is 2,095 lines at current HEAD. Epic 9's safe per-row-cascade refactor remains deferred as F9-07; no speculative emitter split is proposed by this retrospective.
- **Test design:** Focused unit, bUnit, SourceTools string, and Verify coverage is substantial, but the producer, generated command, indicator service, and generated grid are verified in separate islands. The missing composition and post-render invalidation tests allowed F9-01 through F9-04 to remain green.
- **Evidence quality:** Story Dev Agent Records are detailed, but raw orchestration session references are empty and the commit range is interleaved. Root-cause conclusions are therefore limited to durable source, tests, artifacts, and Git history.

## Behavior verification

- **Live runtime attempt:** Not completed. The isolated command
  `aspire start --isolated --non-interactive --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --format Json`
  failed while building shared submodule outputs. MSBuild reported locked `deps.json`/resource files (`MSB4018`, `MSB3554`, and `CS1566`) in Hexalith.Commons/ServiceDefaults/Tenants outputs held by another process. `aspire ps` showed an unrelated Hexalith.Memories AppHost already running; it was not stopped. No FrontComposer AppHost or browser scenario was claimed as exercised.
- **Current focused executable verification:** Passed. The Release solution command filtered to `PendingCommandOutcomeResolverTests`, `EventStorePendingCommandStatusQueryTests`, `CounterStoryVerificationTests`, `RazorEmitterTests`, and `CommandFormEmitterTests` completed **108/108 succeeded, 0 failed, 0 skipped** in 65 seconds; the build completed with six expected “no test matches filter” warnings from unrelated test projects.
- **Interpretation:** The passing lane confirms the existing unit/emitter contracts, including the behavior that causes F9-01. It does not replace live-system verification and does not exercise post-render indicator add/expiry or standalone-create identity. Source tracing independently proves the blocking composition gaps.

## Previous-retro follow-through

Epic 8 is the previous completed epic retrospective. All five of its action items are recorded `done`; no status transition is proposed by this run.

| Previous item | Evidence checked | Result |
|---|---|---|
| E8-AI-1 — reusable visual-component evidence checklist | `_bmad-output/implementation-artifacts/visual-component-evidence-checklist.md:3-8` is an active review-promotion gate and names E8-AI-1. | Landed; sprint status `done`. |
| E8-AI-2 — synchronize shell/navigation references | `docs/reference/components/front-composer-shell.md:63-74` documents logo/header parameters; `docs/reference/components/navigation.md:17-23,64-75` documents the unified 72/48 px rail and hamburger behavior. | Landed; sprint status `done`. |
| E8-AI-3 — mechanical changed-file/story-task reconciliation | Carried by E10-AI-1: `eng/validate-story-artifacts.py:267-518` implements changed-file/File List checks, with regression coverage in `eng/tests/test_validate_story_artifacts.py`. | Landed through Epic 10; sprint status `done`. |
| E8-AI-4 — mandatory accent-as-thread guard | Sprint evidence names `FluentConformanceTests.Shell_chrome_styles_never_use_accent_as_surface_background`, `tests/README.md`, the dev-story gate, and the reusable checklist (`sprint-status.yaml:384-396`). | Landed; sprint status `done`. |
| E8-AI-5 — named browser/visual CI responsibilities | `_bmad-output/implementation-artifacts/browser-visual-ci-evidence-responsibilities.md:3-28` defines the active ledger and E8-CI-1 through E8-CI-3; sprint evidence records the closure rule (`sprint-status.yaml:398-414`). | Tracking landed; sprint status `done`; individual CI rows retain their own tracked status. |

## Action items

These actions are proposed by the retrospective; no production fix or spec edit was applied in this run.

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E9-AI-1 | Runtime remediation | Route every generated-command terminal path, including lifecycle callbacks, through `IPendingCommandOutcomeResolver`; buffer early callbacks until pending registration is durable. | Shell + SourceTools maintainer | A rendered row-context command test submits through the stub and an EventStore-status test polls the same contract; each produces exactly one lane entry and no adapter calls `PendingCommandState.ResolveTerminal` directly. |
| E9-AI-2 | Spec reconciliation / runtime remediation | Approve and implement a framework-owned target identity contract for standalone create, cross-row, delete/no-op, and status-move commands; capture the immutable target before asynchronous dispatch or virtualized-row reuse. | Architect + Product Owner | The contract names projection, lane, entity, change kind, prior status, and expected status sources; create and material-change scenarios produce the intended row indicator while non-material outcomes do not. |
| E9-AI-3 | UI state remediation | Make indicator mutations observable by generated grids and enforce tenant/user clearing independently of the next `Add`. | Shell + SourceTools maintainer | bUnit renders the grid first, then proves automatic DOM appearance and removal for add, materialization, filter/re-query, 10-second TTL, clear, and tenant/user transition without calling `cut.Render()` manually. |
| E9-AI-4 | Contract remediation | Enforce atomic first-wins behavior for `(ViewKey, EntityKey)` across distinct message IDs without resetting TTL or provenance. | Shell maintainer | Unit and concurrency tests prove duplicate observations and distinct messages for one row preserve the first entry and its original expiry. |
| E9-AI-5 | Process | Add a mechanical story-id/commit-scope report before review completion and keep unrelated epic, dependency, and orchestration commits outside story delivery ranges. | QA automation maintainer | A future epic evidence run can map implementation, review, and done-transition commits to one story without subject-less or unrelated interleaving. |
| E9-AI-6 | Acceptance evidence | After shared build locks are cleared, run the FrontComposer AppHost and capture a browser acceptance record for create/update production, lane-scoped rendering, materialization/filter/TTL/scope dismissal, and the fixed callback path. | QA Engineer | A durable command log and browser artifact show all Epic 9 scenarios against a running system; no passing unit lane is substituted for this record. |

## Acceptance verdict

**Rejected.** Both story keys are `done` and the completeness gate found no unfinished stories, but completion status cannot override failed criteria.

- Story 9.1's decision artifact and ownership/documentation criteria are supported.
- Story 9.2 AC1 is not met for lifecycle-callback terminal outcomes and is not implementable for standalone creates without a target-identity source (F9-01, F9-02).
- Story 9.2 AC2 and AC3 are not met as observable UI guarantees because indicator mutations do not invalidate an already-rendered generated grid (F9-03), and tenant/user clearing is not enforced until another `Add` (F9-04).
- The approved first-wins row contract is also incomplete for distinct message IDs targeting one row (F9-05).
- Focused tests pass, but they do not cross these composition boundaries. Live behavior verification was blocked by shared build-output locks, so there is no contrary running-system evidence.

No human override was recorded. The epic should return through normal product/spec/build/review flow using E9-AI-1 through E9-AI-6; this retrospective does not reopen or mutate the completed story records itself.

## Open questions

- Which framework-owned source is authoritative for the target row of standalone create and cross-row/status-move commands? E9-AI-2 requires an Architect/Product decision before implementation.
- Whether the accepted “already visible/idempotent may linger up to 10 seconds” UX remains desirable is closed for this retrospective; re-open only with new product evidence.
