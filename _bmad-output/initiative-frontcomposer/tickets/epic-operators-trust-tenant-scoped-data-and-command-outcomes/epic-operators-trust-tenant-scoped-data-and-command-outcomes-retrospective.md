---
epic: 13
date: "2026-10-22"
verdict: "rejected"
criteria: "declared"
headless: false
---

# Epic 13 retrospective

## Epic summary

**Machine verdict: rejected against the declared acceptance criteria.** Required manual accessibility evidence is missing, and a route-focus disposal race remains reproducible. This does not reverse completed delivery history or either owner decision. Story 13.8's historical fresh-row acceptance stands; Story 13.9 legitimately completed by recording **not approved** for Fluent 5.0.1. No new human acceptance or override of this retrospective has been supplied.

The user explicitly selected Epic 13, **Operators Trust Tenant-Scoped Data and Command Outcomes**. The script-backed completeness check found nine sprint story keys, all `done`, and `pending_stories: []`. This permits the retrospective; it does not establish that their acceptance criteria passed. Story 13.6's own record still says `in-review` and explicitly blocks completion. The 2026-10-21 storage amendment preserves its delivery status while retaining its original accessibility and manual-evidence obligations; it supplies no waiver.

The working tree was clean on `main` at `dfac0818e5a40b19145a01333cc5fc00bcd4b47e`. Analysis distinguishes historical delivery from checks at that HEAD. No source, dependency, story, approval record, baseline image, or submodule pointer was changed.

### Evidence inventory and scope

Paths below are repository-relative unless a bare implementation-artifact filename is used.

| Evidence | Source and scope |
| --- | --- |
| Declared epic/story criteria | `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:3277–3760`; `../../archive-v6/epic-13-context.md`; canonical `planning-artifacts/ux-design.md` |
| Story records | The nine primary `spec-13-{1..9}-*.md` records, their baselines, file lists, verification sections and review dispositions; bounded 13.6/13.7 continuation specs |
| Historical delivery range | `fc680685^..6a6f06fd`, including the first tenant-scope implementation and the final Fluent posture decision. The earlier planning-only introduction is `d0481fb0`; 13.1 records preimplementation baseline `3008cf19`. |
| Git evidence | `git_evidence.py --repo . --range 'fc680685^..6a6f06fd' --stories 13.1,13.2,13.3,13.4,13.5,13.6,13.7,13.8,13.9`: 205 commits, two merges, both measured. Merge churn was read separately and never added to nonmerge churn. |
| Attribution limitation | Subjects explicitly name a story on 49 commits: 13.1=3, 13.2=0, 13.3=8, 13.4=4, 13.5=5, 13.6=15, 13.7=10, 13.8=3, 13.9=1. Baselines/file lists supply additional attribution; zero subject matches does not mean no delivery. |
| Diff scope | Full unified diff staged locally; a separate code diff covers `src`, `tests`, `samples`, `eng`, and `.github`. The range contains interleaved Epic 12, infrastructure, tooling and submodule work. Its 26,568 changed paths and 272 `src` paths are range measurements, not an Epic-13-owned inventory. |
| Runtime/evidence records | `../../archive-v6/build-records/13-6-accessibility-result.md`; reviewed three-engine packet; 13.8 preserved archive/verifier; 13.9 exact-identity decision receipt; current read-only GitHub Quality job results |
| Prior retrospective | `../epic-adopters-launch-an-operations-ready-domain-shell/epic-adopters-launch-an-operations-ready-domain-shell-retrospective.md` and outstanding `action_items` in sprint status |
| Missing evidence | No complete conversation/session transcripts were found. Process conclusions below use committed review histories and command receipts, not inferred motives. Current live two-tenant and manual AT/device proof were not performed. |

The independent bmad-review lenses were adversarial, edge-case-hunter and verification-gap. They inspected targeted changed hunks and current sources, weighted toward scope, navigation, command recovery, announcements, fresh rows and their verification boundaries. The evidence-heavy full diff was not read exhaustively; generated report bodies were checked through manifests/replay instead. No exhaustive all-path security audit is claimed. Team discussion was not requested and did not run.

## Findings

### Aggregate views and acceptance reconciliation

**AG-1 — Completion records disagree. Instance: fix now through existing DW-1987.** Sprint status says 13.6 `done` (`sprint-status.yaml:206`); its primary spec says `in-review` (`spec-13-6-verify-responsive-and-assistive-accessibility.md:5`), retains unchecked evidence tasks, and its result says classification is blocked (`13-6-accessibility-result.md:5,21`). UX-A–UX-F aliases remain `proposed` (`sprint-status.yaml:999–1004`). The global artifact validator currently passes despite this recorded discrepancy; its pass is not semantic acceptance. The storage amendment explicitly preserves delivery status, so this retrospective does not silently reopen or close a story. **Prevention:** reconcile delivery, verification and approval states explicitly at closure. Proposed A3 refers to the existing owner and residual.

**AG-2 — Required human accessibility evidence is absent. Instance: fix now; blocks acceptance.** The declared 13.6 criterion says a manual assistive-technology and real-device pass is mandatory and missing evidence leaves the story incomplete (`epics.md:3628–3631`). MAN-136-NVDA, JAWS, VO, ZOOM, TABLET, PHONE and ZERO-FIELD remain `not performed`, with individual testers unassigned (`13-6-accessibility-result.md:228–234`); the checklist also records actual 400% zoom and real devices as unperformed (`:306–310`). Browser DOM assertions do not demonstrate heard speech or physical-device outcomes. **Prevention:** assign human evidence owners before claiming verification complete. Proposed A2 uses the existing OI-16 checklist.

**AG-3 — There is no approved, green single Fluent identity. Instance: defer through existing FLUENT-APP-1/DW-1985.** Story 13.9 records Administrator's dated Product Owner + Architect negative decision, the exact Components + Icons `5.0.1` GA identity, supported names, upgrade policy and revalidation triggers (`spec-13-9-decide-the-exact-fluent-ui-v5-posture.md:27–31,70–119`). Historical UX sets span RC, 5.0.0 and 5.0.1; UX-A/UX-D catalog provenance does not independently prove executing assembly identity (`:94–106,133`). The cited run is red, and latest HEAD Quality is also red. A negative decision satisfies this A-class story; it does not approve the dependency or close G-4. **Prevention:** present evidence per candidate/identity, with a separate named decision. No duplicate Fluent action is appended.

**AG-4 — Cross-story protocol complexity grew substantially. Instance: defer, measured maintenance debt rather than a correctness verdict.** Deterministic before/end line counts across the range are: `fc-focus.js` 43→1,088; `SurfaceAnnouncementCoordinator.cs` 0→958; `CommandFormEmitter.cs` 1,976→2,684; `LoadedPageReducers.cs` 247→768; `ProjectionFallbackRefreshScheduler.cs` 658→1,157. Current sizes match the range end. Coordinator inspection shows shared lifecycle, page, slow-query, limit and fresh-row arbitration, including string-protocol parsers (`SurfaceAnnouncementCoordinator.cs:307–403,698–845`). This warrants attention when those protocols next change; size alone does not justify a rewrite. **Prevention:** keep protocol ownership explicit and preserve boundary tests when separating responsibilities.

**AG-5 — Evidence retention became implementation work of its own. Instance: defer to approved Stories 15.6/15.7.** The range includes 24,619 `_bmad-output` paths. The final 13.6 packet alone verifies 2,079 files; its README retains earlier complete, failed and interrupted packets. The approved `planning-artifacts/sprint-change-proposal-2026-10-21.md:24–43` already specifies bounded receipts, durable external artifacts and consumer migration before retirement. Earlier oversized attempts are failed history; all six final reviewed results/HTML roots meet their recorded size limit (`13-6-accessibility-result.md:9–17`). **Prevention:** implement the approved storage boundary. No duplicate storage workflow, packet or action is created.

**Architecture/duplication scope:** XML reference comparison found no new dependency edge among the existing production libraries. Epic-related additions are AppHost→CounterFixture and the new UI.Tests references; adopter-kit project additions are interleaved Epic 12 work. This checks project references, not every namespace edge. Inspection found shared scope and announcement owners rather than enough evidence for a new duplication defect; no repository-wide clone analysis is claimed. SourceTools remains a producer consuming the Contracts kernel under the documented architecture (`planning-artifacts/architecture.md:19–35`).

### Diff-scope review and verified runtime boundaries

**R-1 — Route focus work can start after disposal. Lens: edge-case-hunter. Instance: fix now (A1).** `src/Hexalith.FrontComposer.Shell/Components/Layout/FcRouteFocus.razor.cs:56–69` awaits the JavaScript module import, then creates a .NET reference and calls `focusRouteHeading`. `DisposeAsync` (`:155–169`) disposes only references already present and records no disposed state. Hold the import, await disposal, then complete the import: a scratch harness linking the actual production class reports **`focus_calls_after_disposal=1; module_disposal_count=0`**. The parent independently reran it. This demonstrates post-disposal browser work and missed interop cleanup; it does not claim a particular visible focus theft occurred in a full browser. **Prevention:** revalidate component lifetime after every awaited resource acquisition and cover the held-import/dispose sequence.

**R-2 — The documented accessibility replay depends on mutable live helper bytes. Lens: parent evidence replay. Instance: fix now (A4).** The reviewed packet's `audit-relocation.mjs:19–28` hash-checks three live repository inputs. The documented command exits 1 at current HEAD: `Runtime input digest mismatch: tests/e2e/scripts/a11y-state-evidence.mjs`. Commit `1b2b813d` changed that file after capture, within the retrospective range. Expected hash is `ea400943e29009ce23428c54654af77629e50040e927ca25fd1571ed014ea1ea`; current worktree hash is `d619336cd0a892fa6abc00049af7f1581a5bf0974ceea36f3559b47913ae6183`. A scratch replay restoring historical `397dac34` runtime files with their recorded CRLF bytes matches all three original hashes and passes structural integrity. The raw artifact gates still fail on the original visual outcomes. The archives are intact; the current documented replay lacks a supported historical-runtime restoration step. **Prevention:** bind replay dependencies as well as evidence bytes, including their exact line-ending representation. Preserve the fail-closed check.

**VG-1 — Real two-tenant regression proof is outside normal blocking verification. Lens: verification-gap. Instance: defer delivery policy decision; proposed process action A5.** `LiveTwoTenantProductionAdapterTests.cs:38–49` is Performance-tagged and skips without seven provisioned `FC_TEN_SCOPE_*` inputs. Its real query/count/SignalR assertions are at `:63–93`. Quality excludes Performance from the default lane and runs that category with `continue-on-error: true` (`.github/workflows/quality.yml:561,579–583`). Repository-wide environment/symbol searches found manual fixture instructions, not workflow provisioning. Recording-handler and fake-hub unit tests protect client guards but do not exercise server routing. The historical 13.1 live pass remains evidence for its own candidate (`spec-13-1-…md:486,493`). **Prevention:** repeat the provisioned scenario, with zero skips, when approving a candidate affected by scope/server changes; use existing infrastructure rather than a duplicate lane.

The following adversarial findings were rechecked against primary sources and retain their existing routing:

| Finding | Instance disposition and source | Prevention |
| --- | --- | --- |
| Mounted production-router project is excluded from Release | Defer; `Hexalith.FrontComposer.slnx:63–65`, `quality.yml:561`, existing 13.9 review BH-2 and ledger follow-up at `deferred-work.md:10618`. A green default lane alone does not prove this project ran. | Cite separately executed router evidence when preparing the Fluent re-decision. |
| Browser artifact retention is 14 days | Defer; `quality.yml:955,1048`, 13.9 review BH-5 and its existing retention residual. A durable run URL does not retain screenshots/traces. | Apply approved 15.6/15.7 durable retrieval rules. |
| Unsupported info alias | Defer to DW-1986; `FrontComposerShell.razor.css:15` maps to absent `--colorStatusInfoForeground1`; 13.9's verified inventory and `SlotMappingRegressionTests.cs:18,39` record the dead alias. No current runtime consumers were found in that decision. | Verify retained token names against the selected package. |
| Historical fresh-row proof contains four subscriber faults | Accept the existing Product disposition; DW-1984 and `tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md`, Product Decision Receipt. The proof does not establish fault-free delivery to every subscriber. | Investigate under DW-1984 without reopening G-5 or rewriting accepted history. |
| Optional named constructor call loses source compatibility | Defer to the existing Shell residual; `LoadPageEffects.cs:60`, 13.7 review R5-E4 (`spec-13-7-…md:423`), `deferred-work.md:10540`. A `userContextAccessor:` call that omits previously optional time/localizer parameters no longer matches the new overload. | Cover both supported source calls and binary constructor compatibility. |
| Diagnostic export scanner misses generic token/unlabelled-JWT cases | Existing interleaved infrastructure debt; defer to CI/security owner, 13.7 R5-B3 (`:411`), `deferred-work.md:10532`, `eng/pact_provider_apphost_smoke.py:3468`. Not attributed to Testing-helper delivery. | Test the actual exported artifact boundary. |
| Credential-shaped log category is exported outside sanitization context | Existing interleaved infrastructure debt; defer to the recorded CI/security owner, 13.7 R7-E3 (`:509`), `deferred-work.md:10568`, `eng/pact_provider_apphost_smoke.py:3262–3276`. | Include category metadata in credential-context checks. |

The adversarial lens also reported AG-1/AG-2/AG-3; those duplicates were consolidated above. Speculative queued-confirmation, typed-exception and helper-input concerns from path tracing were dropped when the available evidence did not establish a new reachable defect. No action relies on an unverified reviewer report.

### Confirmed wins

- **Tenant proof used production adapters.** 13.1 records the opt-in live test passing with EventStore/security/CounterFixture healthy and no token files emitted (`spec-13-1-…md:486,493`).
- **Reviews found actual composed failures.** The palette delayed-entry/native-return failure was reproduced across all three engines, then the causal correction passed 18/18; failed attempts remain visible (`13-6-accessibility-result.md:25–43`).
- **Reusable assertions exercise failure states.** The current `TestingFailureModeTests` suite passed 139 cases; source includes negative cases for channel/sequence, geometry, timing and silent-surface behavior (`TestingFailureModeTests.cs:441–476,618–683,692–1020`).
- **Approval was explicit.** 13.8 preserved and accepted one historical candidate with disclosed limits, while 13.9 recorded a negative decision rather than projecting historical passes onto a new Fluent identity. Both decisions remain unchanged.

## Behavior verification

Checks below ran on 2026-10-22 at source HEAD `dfac0818`, except explicitly historical replays.

| Check | Exact command or reproducible scope | Observed result |
| --- | --- | --- |
| Full topology | `aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json` | Exit 2 before readiness: NETSDK1004, missing source restore assets for Commons.UniqueIds and Memories Contracts/Client.Rest. No live-backend assertion ran. |
| Topology cleanup | Exact-target `aspire stop`, then `aspire describe` with the same AppHost and `--non-interactive` | No AppHost running. |
| Narrow runtime fallback | Test-environment `dotnet run --project samples/Counter/Counter.Web/Counter.Web.csproj --configuration Debug --no-build --no-launch-profile --urls http://127.0.0.1:5087`; Specimens enabled, existing timeout/abandonment Test overrides | Counter started. Existing Chromium route-contract journeys ran against current Debug assets. Host stopped with Ctrl+C after verification. |
| Browser flows | `PLAYWRIGHT_SKIP_WEBSERVER=1 BASE_URL=http://127.0.0.1:5087 npm --prefix tests/e2e test -- specs/route-contract.spec.ts --project=chromium --grep 'palette and settings return focus|invalid module tab selects Overview|specimen module tile' --workers=1 --retries=0 --reporter=line` | **3 passed**: module Overview routing, invalid-tab persistent fallback, palette/settings return to captured header triggers. Output roots were redirected to scratch. Synthetic Test host; no live EventStore or manual-AT claim. |
| Testing build | `dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj -c Debug --no-restore -m:1 -v:q` | First attempt blocked by missing test-project assets. `dotnet restore ... -p:Configuration=Debug -v:q` succeeded; repeated focused build passed, zero warnings/errors. |
| Failure-mode helpers | `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Testing.Tests.dll -class '*TestingFailureModeTests'` | **139 passed, zero failures/skips/errors**. |
| Route disposal probe | `dotnet run --project /tmp/frontcomposer-epic13-routefocus-race/race.csproj --no-restore --verbosity quiet`; linked production class, held IJSRuntime import, notifier stub | Reproduced R-1: one focus call after disposal; imported module disposed zero times. This is a focused lifecycle probe, not an end-to-end browser journey. |
| Historical fresh-row proof | 13.8's documented archive/hash/manifest/verifier procedure for candidate `7a5737630611b4d54b0180a3fa4c9c4ccd23a28c` | Both published hashes match; all **39 files** pass the manifest; preserved verifier exits **0**. |
| Current accessibility replay | `node _bmad-output/implementation-artifacts/evidence/story-13-6/2026-10-18-repeatable-browser-reviewed/audit-relocation.mjs` | Exit **1** on the runtime helper digest mismatch (R-2). |
| Historical-runtime replay | Same immutable packet copied to scratch; three runtime files restored from `397dac34` using their hash-matching CRLF bytes; installed pinned workspace dependencies and existing unchanged baseline fixtures supplied | Structural integrity passes: **2,079 files**, 116 required state rows per engine, six support logs, three runtime hashes and all engine/run identities. Raw replay exit remains **1**; original visual failures and blocked accessibility classification remain unchanged. No repository file was replaced. |
| Current artifact integrity | `python3 eng/validate-story-artifacts.py --skip-sentinel` | Exit **0**. Sentinel scan was deliberately excluded at this intermediate check; final full validation is recorded below. |
| Hosted current state | `gh run view 39793654598 --json headSha,conclusion,jobs` | HEAD matches `dfac0818`; overall **failure**. Debug-gated tests, Firefox and accessibility-visual pass; build-and-test fails Gate 2c successor validation; live fresh-row job fails; Chromium/WebKit jobs are cancelled. No inference of current all-engine green evidence. |

Current hosted evidence: [Quality run 39793654598](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/39793654598). The earlier [decision-bound run 39554582583](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/39554582583) is also failure, as its receipt states. Later partial successes do not amend that owner decision.

Not exercised: current full EventStore topology, two provisioned live tenants, all current browser specs/engines, manual AT/heard speech, actual 400% zoom, physical devices, Windows, or every declared epic criterion end to end. Existing historical results remain bounded to their recorded candidates. No new visual baseline was approved.

## Previous-retro follow-through

All earlier outstanding entries were checked for evidence within this run's available scope. No complete landed action was established that would justify proposing a status transition. Earlier statuses remain untouched; no `--set-action-status` was used. E9-APP-1 and E11R-AI-2 through AI-8 are already done and need no transition.

| Exact selector | Follow-through evidence | Proposed transition |
| --- | --- | --- |
| `E11R-AI-1` | Still open, with v3 reconciliation explicitly lacking migration receipts (`sprint-status.yaml:776–803`). Current Quality fails the successor target gate. No evidence found that the full current-tuple proof plus approval obligation landed. | None |
| `E12R-AI-1` | Runner tests and kit smoke remain later steps in build-and-test (`quality.yml:181,635–646`); smoke still selects only the ASP.NET patch. No recorded fully landed bundle or green Gate 4a closure found. | None |
| `E12R-AI-2` | Current Quality is red; current G-3/successor obligation remains. No evidence found that the entire requested closure landed. Historical pin-assertion failures have evolved; the old exact failure is not asserted to remain current. | None |
| `E12R-AI-3` | Only the v1 kit/Proof surfaces were found (`eng/adopter_proof.py:39–55`, `samples/AdopterProofKit/v1`). No committed v2 domain manifest/kit identity found. | None |
| `E12R-AI-4` | Shell Quickstart still presents the service chain without its required identity source (`docs/reference/components/front-composer-shell.md:40–55`); kit's empty-registry fixture remains identity-backed. No evidence found for full reconciliation. | None |
| `E12R-AI-5` | No requested dated addendum found in `_bmad-output/initiative-frontcomposer/legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md`; historical acceptance stands. | None |
| `E12R-AI-6` | `adopter_proof.py:94,156–162` retains the narrow exception/endpoint handling; guide hash checks still use Python `assert` (`adopter-bootstrap-proof.md:53–59`); proof accessor remains public. No full hardening closure found. | None |

Two legacy nonnumeric-epic entries have no IDs. Their exact selectors/text are recorded for continuity; they cannot be selected by the script's integer-epic legacy selector without a separate data-model decision:

- `epic: governance`, action: `GOV-1: Replace historical SHA compatibility assertions with semantic catalog profiles for every Builds selector in the defined depth-1/2 v1 graph; add exact-revision graph diff, bounded affected-module proof, policy-authorized evaluator closure, both exact-candidate handoffs, and sealed graph/policy/workflow provenance.` Current architecture records an approved GOV-1 amendment, but both exact-candidate handoffs were not audited here. **No closure evidence established; no transition proposed.**
- `epic: release`, action: `REL-AI-1: Own the FR24 exact-artifact gate for unsigned release candidates, symbols, SBOM, checksums, package inventory, consumer validation, sealed manifest/readiness, durable GitHub Release evidence, NuGet.org repository-signature/content verification, and historical reconciliation.` Release closure was outside this retrospective's checked scope. **No closure evidence established; no transition proposed.**

## Action items

These five items are proposed for their existing owners/normal development flow. They do not authorize or claim implementation by this retrospective.

| ID | Owner | Specific proposed work and completion evidence |
| --- | --- | --- |
| **E13R-AI-1** | FrontComposer Shell maintainer | Fix R-1: make route-focus disposal invalidate a pending import, dispose any module acquired after invalidation, and avoid allocating/calling interop after disposal. Verify the held-import→dispose→complete sequence and normal route focus. |
| **E13R-AI-2** | Accessibility/Stakeholder + Quality/Test roles | Assign individuals to the existing MAN-136 checklist and complete required AT/heard-speech, actual zoom and physical-device observations on an identified candidate. Record versions, journeys and outcomes in the existing result; unmet cases remain explicit blockers. No duplicate packet. |
| **E13R-AI-3** | Sprint tracking owner | Resolve existing DW-1987 against reviewed evidence and the storage amendment: reconcile the primary 13.6 spec, sprint row and UX aliases with a dated rationale, distinguishing delivery, verification and approval. Do not infer OI-16/Fluent/G-4 closure. |
| **E13R-AI-4** | Quality/Test evidence tooling maintainer | Fix R-2 through the existing 15.6/15.7 consumer-migration work: provide a supported hash-verified historical-runtime restoration/materialization procedure, including exact bytes and dependency/baseline inputs. A clean checkout must replay the retained packet with unchanged outcomes; drift must still fail closed. |
| **E13R-AI-5** | Quality/Test + tenant-scope maintainer | Decide and record the candidate-revalidation trigger for the existing live two-tenant test. At that boundary, provision its inputs through existing infrastructure and require one zero-skip execution of query/count/SignalR isolation. Preserve the historical pass and disclose advisory default-lane coverage. |

Already-owned follow-ups are referenced, not duplicated: FLUENT-APP-1/DW-1985 (identity proof and owner re-decision), DW-1986 (info alias), DW-1984 (historical subscriber faults), the 13.7 constructor/security residuals, and Stories 15.6/15.7 (evidence storage/retention). Prior Epic 12 items remain their existing actions.

## Acceptance verdict

**Verdict: rejected. Criteria: declared. Human override: none recorded.**

The script's `pending_stories` list is empty, so rejection is based on substantive acceptance evidence, not unfinished sprint keys.

| Story | Assessment |
| --- | --- |
| 13.1 — tenant scope | Historical real-seam proof and focused guards support delivery; not repeated against a current full topology. VG-1 identifies ongoing verification exposure, not invalidation of the original pass. |
| 13.2 — navigation/focus | Three current runtime journeys pass, with historical mounted-router proof. R-1 exposes an unresolved disposal boundary. |
| 13.3 — command recovery | Historical focused/generated/browser evidence supports delivered recovery behavior; current helper failure-state suite supplements it. No all-scenario current reproof claimed. |
| 13.4 — announcements | Historical composed/three-engine evidence and current helper negative cases support the implemented contract; human speech observations remain absent. |
| 13.5 — fresh-row meaning | Historical green focused/configured runs and preserved composition proof support delivery; accepted non-goals and DW-1984 remain as recorded. |
| 13.6 — accessibility | **Declared completion criteria not met:** mandatory manual observations are unperformed. Final historical packet also retains 18 visual failures and four capability skips; its structural validity does not convert them to passes. |
| 13.7 — reusable assertions | Reviewed implementation and current 139/139 failure-mode suite support delivery. Public helper evidence does not certify every adopter or replace manual observations. |
| 13.8 — fresh-row acceptance | Dated Product acceptance exists and historical archive replay passes. G-5/E9-APP-1/OI-1 stay closed within the exact accepted scope. |
| 13.9 — Fluent posture decision | Dated negative Product Owner + Architect decision fulfils this decision story. OI-4/FLUENT-APP-1/D-13/G-4 remain open; this retrospective does not treat the negative decision as failed story delivery. |

The 2026-10-21 storage amendment changes storage/result links and preserves prior delivery status. It explicitly retains AE-01–AE-09 and manual evidence meanings. It does not supply the missing observations or approve the dependency identity. A later human acceptance may override this machine verdict; none is inferred from invoking the retrospective.

## Open questions

- Who will perform the required human observations, and which exact candidate/package identity will they test? The existing checklist assigns roles but no individuals.
- What candidate changes require repeating live tenant isolation and adopter proof? A5 and the earlier E12R-AI-5 need a recorded trigger.
- How should the tracking owner represent implementation delivered with required verification still blocked, while honoring the approved storage amendment? DW-1987 owns the reconciliation.
- Current aggregate and browser checks are intentionally bounded. They do not settle every pre-existing deferred security, compatibility, retention or maintenance item.

## Finalization

The retrospective document is complete. Its machine-readable verdict is `rejected`. The comment-preserving sprint update succeeded: `epic-13-retrospective` changed from `optional` to `done`, five open actions were added and zero previous action statuses were updated. `done` means this retrospective ran, not that the epic passed. Existing epic/story/approval states and previous action statuses are preserved.

Final verification: `python3 eng/validate-story-artifacts.py` passed with the sentinel scan enabled; `git diff --check` passed. YAML/frontmatter parsing and a semantic before/after comparison confirmed that only the retrospective lifecycle, five new open actions and last-updated timestamp changed in sprint data. The script also rewrapped several existing YAML strings without changing their values. This agent did not stage, commit, push, branch, change dependency versions or apply source fixes. During finalization, HEAD advanced externally to `58a901b5`, containing the report and sprint update; the finalization notes remain a working-tree edit. The runtime/source checks above remain attributed to `dfac0818`.
