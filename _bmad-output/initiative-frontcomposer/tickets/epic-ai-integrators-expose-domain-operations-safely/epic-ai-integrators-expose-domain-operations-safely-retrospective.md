---
epic: 14
date: "2026-11-06"
verdict: "rejected"
criteria: "declared"
headless: false
---

# Epic 14 Retrospective — AI Integrators Expose Domain Operations Safely

## Epic summary

- **Epic:** 14 — MCP security (MCP-SEC-1, MCP-SEC-2, MCP-APP-1).
- **Completeness gate:** `sprint_status.py detect-epic --epic 14` → `story_count: 3`, `pending_stories: []`, `retro_status: optional`.
- **Diff range:** `e5666650^..1f33be41` (2 commits, 0 merges). Base `4dcf1c6f` (2026-09-26 07:41) → implementation `e5666650` (08:06) → closure `1f33be41` (08:55).
- **Stories completed:** 14.1 (MCP-SEC-1), 14.2 (MCP-SEC-2), 14.3 (MCP-APP-1), all `done` (`sprint-status.yaml:216–220`). No stories were unfinished.
- **Working tree:** clean `main` at `6059af7e`. This retro changed no source, story, spec, or sprint-status entry before Phase 5.

### Evidence inventory

| Evidence | Source and scope |
| --- | --- |
| Declared criteria | `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:3766–3858` (three stories, 13 Given/When/Then ACs); epic summary `epics.md:359–365`; PRD FR-19/FR-19a/G-7/OI-2/OI-3 (`prd.md:37,392–415,698,710,722–723`) |
| Story files | **None.** There is no `spec-14-*` or story file under `_bmad-output/`. The only per-epic record is the G-7 packet `_bmad-output/initiative-frontcomposer/tickets/epic-ai-integrators-expose-domain-operations-safely/legacy-evidence/tests/mcp-g7-security-review-2026-09-26.md`. |
| Git evidence | `git_evidence.py --range e5666650^..1f33be41`: 2 commits, `merge_count: 0`. Neither commit subject names a story ID (`stories: []` for both). Code churn: `FrontComposerMcpEndpointRouteBuilderExtensions.cs` +17/−1, `McpSecurityGovernanceTests.cs` +214, three test helpers +46, `ToolAdmissionTests.cs` +2, `HostingTests.cs` +1, `package-and-hosting.md` +5/−2, and a `references/Hexalith.EventStore` gitlink move `c8127b7e→04d99aba`. |
| Sprint transitions | `d0481fb0` (2026-09-23) added the keys as `backlog`; `1f33be41` (2026-09-26) moved all four directly from `backlog` to `done`. No `ready-for-dev`, `in-progress`, or `review` state was ever recorded. |
| Bound candidate | v2 manifest at `git show e5666650:_bmad-output/implementation-artifacts/tests/mcp-g7-candidate-v2-2026-09-26.json`. **Re-verified:** its SHA-256 is `942847d1…a00b`, matching the packet. Under the evidence policy, the manifests and logs were deleted from the tree by `83544c6b` (2026-10-23) and stay recoverable from history. |
| Hosted CI at the candidate | CI ✅ and Quality ❌ on both commits (runs 36222759256, 36225234304). Quality `build-and-test` failed at "Gate 2b: Infrastructure governance and telemetry contracts", which runs the Governance trait that includes the new audit. It then skipped 31 steps, including Gate 3a (the full MCP suite). `accessibility-visual` failed at submodule init. The run logs return HTTP 410 (expired), so the failing test cannot be named. `ci.yml:37–41` does not run `Mcp.Tests`. |
| First green hosted Quality afterwards | 2026-10-01 at `95010161` (run 36854262472), after the `b7384b97` repair. |
| Previous retros | `../epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md` (previous epic). `../epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md` covered follow-through up to 2026-11-01. This run checked only the delta since then. |
| Session logs | **Missing.** There is no transcript of the implementation, the `/root/security_review` technical review, or the `/root` sign-off session. Process lessons below rest on commits, the packet, and ledger entries, not on any session record. Reviewer independence cannot be verified from the evidence available. |

## Findings

Sources: the three `bmad-review` lenses (adversarial: 19 findings, edge-case-hunter: 15, verification-gap: 8) over `scratchpad/epic14-code.diff`, plus the parent's own aggregate views and probes. Every finding routed below was rechecked against the primary source. Two probes and one HEAD browser log turned lens claims into observations. Findings that did not hold up are listed at the end of this section.

### Spec-to-implementation reconciliation (declared ACs)

| AC | Status | Evidence |
| --- | --- | --- |
| 14.1 #1: shipped `AllowAll*` rejected outside Development, no endpoint published | **Met** | `FrontComposerMcpEndpointRouteBuilderExtensions.cs:20–30`; `McpSecurityGovernanceTests.cs:36–66` pass at HEAD. **The AC text was narrowed at closure:** `1f33be41` removed "or an equivalent permissive escape hatch" from `epics.md`, and the sign-off accepted the narrowed scope (F-5). |
| 14.1 #2: missing gate → documented exception, no sensitive detail | **Met** (pre-existing) | `HostingTests.cs:90–113`; `FrontComposerMcpServiceCollectionExtensions.cs:56–64` |
| 14.1 #3: authorization required before dispatch; an unprotected mapping fails the assertion | **Partly met** | 401 before dispatch for the framework's own mapping (`McpSecurityGovernanceTests.cs:68–120`). A host policy object silently removes the requirement, and the assertion checks only that metadata is present (F-2). |
| 14.1 #4: authenticated list+invoke succeeds with server-side injection; only three classes reach side effects | **Unproven at the composition boundary** | Injection is covered by unit tests (`CommandInvokerTests.cs:61–64`), and side-effect classes by `Schema/SchemaNegotiationPrecedenceMatrixTests.cs`. No authenticated `tools/list`/`tools/call` passes through the mapped host; the HTTP test sends only `initialize` (F-6e). |
| 14.2 #1: absent/hidden/unauthorized/tenant-less/policy-denied tool calls are byte-identical, with `unknown_tool`, `HFC-MCP-UNKNOWN-TOOL`, visible list, `Request failed.` | **Partly met** | Hidden (always-throwing gate) vs absent over the SDK (`McpSecurityGovernanceTests.cs:163–168`); full-byte unit comparison (`ToolAdmissionTests.cs:156–157`). Gate-false, policy-denied and tenant-less are not compared over the SDK, and `HFC-MCP-UNKNOWN-TOOL` is asserted nowhere in `tests/` (0 hits) (F-6a/b). |
| 14.2 #2: unauthenticated / missing-tenant / authenticated list and read | **Partly met** | The audit uses one synthetic `("", "", empty principal)` context for both unauthenticated and tenant-less. The real accessor throws `AuthFailed`/`TenantMissing` instead (F-6d). |
| 14.2 #3: registered hidden, SDK-unregistered, skill, incompatible projection | **Met** (with reuse) | `McpSecurityGovernanceTests.cs:170–190`; `ProjectionReaderTaxonomyTests`, `ProjectionReaderSchemaGateTests` |
| 14.2 #4: **cross-tenant and cross-user lifecycle access fails through the opaque shape** | **Not met — reproduced at HEAD** | F-1 |
| 14.2 #5: reuse existing focused results; one candidate-bound result | **Partly met** | The reused tests are not bound to the audit, and `AuthRedactionStressTests` was not rerun for the candidate (packet "Checked boundaries", last row) (F-6g). |
| 14.3 #1–#4: independent reviewer, dated decision, residual dispositions, no expanded guarantees | **Recorded, independence unverifiable** | F-5 |

### Defects and verification gaps

**F-1: MCP lifecycle snapshots are readable across tenants and users (AC 14.2 #4). Lenses: all three, independently. Instance: fix now (A1).**
- *Cause.* `LifecycleEntry` stores only `Descriptor`, `CorrelationId` and `MessageId` (`FrontComposerMcpLifecycleStore.cs:307–322`), and the store is a process-wide singleton (`FrontComposerMcpServiceCollectionExtensions.cs:43`). `ReadCoreAsync` only re-checks that the *current* caller can still see the same tool (`FrontComposerMcpLifecycleTracker.cs:46–61`).
- *Reproduced.* The probe shows `tenant-a/user-b` and `tenant-b/user-b` both receive `tenant-a/user-a`'s snapshot (Behavior verification). The snapshot carries state history and the terminal outcome, including `entityId` and `message` (`McpLifecycleModels.cs:68–89`).
- *Handles are guessable.* The singleton `FrontComposerMcpUlidFactory` increments within the same millisecond, shared across every caller (`FrontComposerMcpUlidFactory.cs`; registration `FrontComposerMcpServiceCollectionExtensions.cs:51`). The invoker draws two consecutive ULIDs per command (`FrontComposerMcpCommandInvoker.cs:402–410`), so handles issued in the same millisecond are adjacent values.
- *Why the evidence missed it.* The packet cited "cross-scope lifecycle tests". Those tests keep one identity and toggle visibility (`CommandLifecycleTests.cs:228–275`; `McpCommandToolAdapterTests.cs:385–449`), and the named audit has no lifecycle step.
- *Prevention.* An AC naming two principals needs a test with two principals; reuse claims must be checked against what the reused test actually varies.

**F-2: The framework's "requires authorization" guarantee is silently substitutable. Lenses: adversarial, verification-gap. Instance: fix now (A2).**
- *Cause.* `MapMcp(route).RequireAuthorization()` (`…RouteBuilderExtensions.cs:34`) adds an empty `[Authorize]`. Once any `AuthorizationPolicy` object is appended, ASP.NET stops applying the default authenticated-user policy.
- *Reproduced.* An anonymous POST to the framework-only mapping gets **401**; the same mapping plus any host policy gets **200** (`scratchpad/authz-probe`).
- *In-repo reliance.* The Counter `Test` host relies on exactly this (`samples/Counter/Counter.Web/Program.cs:233–236`). At HEAD, the anonymous `mcp-fail-closed-security.spec.ts:38` passes on Chromium and Firefox (Quality 42210402990).
- *Why the test misses it.* The governance assertion checks only that `IAuthorizeData` is present and `IAllowAnonymous` is absent (`McpSecurityGovernanceTests.cs:96–97`), not the effective policy.
- *Contract.* PRD `prd.md:403` and `package-and-hosting.md:40` state that authorization is required on every mapped endpoint.
- *Prevention.* Assert effective outcomes, not metadata shapes. This matches the E15 lesson AG-7, "guard outcomes".

**F-3: A breaking host-composition change shipped as `fix:` in v4.6.0, and it disabled the built-in API-key path. Lenses: all three. Instance: fix now (A3).**
- *How it shipped.* v4.6.0 (2026-10-05) lists `e566665` under Bug Fixes with no breaking-change note (`gh release view v4.6.0`). `CHANGELOG.md` stops at 4.0.1, and `docs/` never mentions `ApiKeys`.
- *What breaks.* Three things: startup now throws outside Development for `AllowAll*` gates; `RequireAuthorization()` is now enforced; and `FrontComposerMcpOptions.ApiKeys` is unreachable. The API key is matched inside the handler (`HttpFrontComposerMcpAgentContextAccessor.cs:82–96`), which runs only after the authorization middleware, so an API-key-only host gets 401 unless it registers its own ASP.NET scheme.
- *Coverage.* No test pins the API-key-only behavior; `AuthContextAccessorTests` calls the accessor directly, with no middleware.
- *Workaround in the sample.* The in-repo repair duplicated credential validation in `CounterMcpSampleAuthenticationHandler.cs:25`, using an ordinal `string.Equals` rather than the store's matcher.
- *Prevention.* Treat host-composition changes as breaking: Conventional Commits `!`/`BREAKING CHANGE`, plus a migration note. The same gap recurs in E15R-AI-5 (the FcShellOptions startup-validation change).

**F-4: The epic broke the in-repo MCP host, and the break crossed a story boundary unnoticed. Lenses: all three. Instance: already resolved by `b7384b97`; ledger hygiene (A6). Prevention: A7.**
- *What broke.* At `1f33be41`, Counter enabled MCP for `Development || Test` with `AllowAll*` gates and no ASP.NET authentication. Under `Test` (the Playwright environment), mapping threw at startup; under `Development`, every request faced the new authorization requirement.
- *Who saw it.* Story 13.1's code review saw both problems **the same day** and deferred them as "intervening MCP work" (`deferred-work.md:9869,9873`).
- *Repair.* Five days later, by `b7384b97` (`spec-repair-tests-ci-and-release-publication.md:71,75`). The G-7 candidate bound only `Mcp`/`Mcp.Tests` files and ran only `Mcp.Tests` (429/429).
- *Ledger.* Both legacy deferrals are still unclosed even though they are resolved.

**F-5: MCP-APP-1 was signed by an AI agent whose independence cannot be verified. Lens: adversarial, re-checked against the packet. Instance: human decision (A5, Open question 1). Prevention: A7.**
- *Who signed.* The sign-off is "Codex `/root`" (packet, "Independent G-7 / OI-2 signoff"). That is the root of the same agent tree whose subagent `/root/security_review` did the technical review, and that review stated it "does not claim organizational security approval".
- *What changed between the two reviews.* The sign-off upgraded four "bounded follow-up" dispositions (static catalog, host responsibility, custom gates, candidate scope) to "Accept".
- *Timing and records.* It was committed 49 minutes after the implementation commit, with no session logs and no human name.
- *Comparison.* Epic 13's A-class decisions were recorded by named human owners (13.8 Product Decision Receipt; 13.9 Administrator decision; see `../epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md`, Epic summary).
- *Material misses.* The accepted candidate did not meet AC 14.2 #4 (F-1), its authorization guarantee was substitutable (F-2), and it broke the only in-repo host (F-4).
- *Contract.* AC 14.3 states that "an unsigned or non-independent review leaves G-7 open".

**F-6: Verification gaps in the named SM-4 audit. Lenses: all three. Instance: fix now as one test-hardening bundle (A4).**
- a) The hidden case uses a gate that always throws (`ThrowingAuditTenantToolGate.cs`), so no visible sibling exists and SDK-level suggestion or visible-list influence is never exercised. The near-match influence cases exist only at unit level (`ToolAdmissionTests.cs:57–99`).
- b) `docsCode: HFC-MCP-UNKNOWN-TOOL` is never asserted. `grep` over `tests/` returns 0 hits.
- c) `McpServer.Create(serverTransport, options, serviceProvider: provider)` (`McpSecurityGovernanceTests.cs:142`) passes no logger factory, and SDK 2.3.x documents "If null, logging will be disabled". So the "no secret in captured logs" claim covers FrontComposer loggers only, at the default Information level.
- d) Unauthenticated and tenant-less callers are one synthetic context. The production accessor's `AuthFailed`/`TenantMissing` paths are not exercised over the SDK.
- e) There is no authenticated `tools/list`/`tools/call` through the mapped host (AC 14.1 #4).
- f) No test shows Development + `AllowAll*` mapping succeeding. The added `EnvironmentName = "Development"` line (`HostingTests.cs:206`) is never reached, because the URI collision throws first at `…RouteBuilderExtensions.cs:19`.
- g) The reused focused tests are not bound to the audit (trait, existence, not-skipped), and `AuthRedactionStressTests` was not rerun for the candidate.

**F-7: Map-time enforcement edge cases (plausible, not reproduced). Lenses: adversarial, edge-case-hunter, verification-gap. Instance: defer, carried in A2's design review.**
- *Ordinal environment check.* `EnvironmentName == "Development"` compares ordinally (`:21`), so lowercase `development` is treated as production. That is the fail-closed direction, and it diverges from `IsDevelopment()`, which Counter uses (`Program.cs:30`).
- *Map-time resolution.* Gates are resolved in a synthetic scope with a synchronous `using` (`:22–29`). Request-bound or `IAsyncDisposable`-only gate dependencies could fail at startup, outside Development only. This contradicts the descriptor-based P-25 rationale in `FrontComposerMcpServiceCollectionExtensions.cs:54–58`.
- *Exact-type detection.* The check matches the exact type, so a decorator-wrapped `AllowAll*` passes.
- *No startup check for auth services.* Missing authentication or authorization services surface as per-request 500s.
- *Mapping-only enforcement.* SDK `MapMcp`, stdio and `McpServer.Create` bypass every check; this is residual 4, accepted by the sign-off.

**F-8: The Development Counter host accepts a fixed public API key on any interface. Instance: defer; already ledgered (`deferred-work.md:10044–10045`, from 13.3 review iteration 18) and still true at HEAD (`Program.cs:30–31,233–236`).** No new action. This is Epic 14 fallout repaired with its own residual.

### Aggregate views

- **Architecture delta.** No `.csproj` or project-reference change in range. `Mcp` gained `Microsoft.Extensions.Hosting` and `Microsoft.AspNetCore.Authorization` usings, both shared framework. No new dependency edge, and no cycle or layering violation was introduced. This checks project references only.
- **Duplication map.** API-key credential validation now exists twice: the framework's in-handler `FrontComposerMcpApiKeyCredentialStore` match and the sample's `CounterMcpSampleAuthenticationHandler`. The second is a direct consequence of F-3. The "is Development" decision also exists in two spellings, ordinal and `IsDevelopment()` (F-7).
- **God-class / size growth.** Not applicable: 360 diff lines; the largest file is the 214-line test class. No candidate.
- **Pattern divergence.** Map-time gate *resolution* vs the codebase's descriptor-based gate detection (P-25), and the ordinal environment compare (F-7). The commit type `fix:` on a breaking behavior change (F-3). No story ID in either subject, against the established delivery-subject convention (`git_evidence.py`, `stories: []`).
- **Process reconciliation.**
  - P-1 (accept as history; prevention A7): no story artifacts; `backlog`→`done` in one commit (`1f33be41`); no review state; the AC narrowed by the closure commit.
  - P-2 (accept as history; prevention covered by existing E15R-AI-7, "closure cites the last green hosted run"; no duplicate action): closed on red Quality, with the first green hosted Quality afterwards on 2026-10-01 (`95010161`).
  - P-3 (prevention covered by existing E12R-AI-2; no duplicate): the implementation commit bundled an unrelated `references/Hexalith.EventStore` gitlink move (`c8127b7e→04d99aba`), which the packet itself says the manifest does not bind. This is the exact pattern E12R-AI-2 named one day later.

### Confirmed wins

- **The shipped allow-all gates fail closed in Production and Staging before any endpoint exists.** The tests pass at HEAD, and the message names the gate type without sensitive detail.
- **The framework's own mapping returns 401 before SDK dispatch, and 200 with a valid principal.** Observed in the test run log.
- **The review loop caught a real defect.** The technical reviewer rejected the first candidate because the named audit lacked the Governance trait, and that rejected history was kept rather than relabelled (packet, "Candidate and result").
- **The residuals were disclosed in writing**, including the credential signal, static catalog, SDK URI echo and host responsibility.
- **The immutable candidate still verifies.** The v2 manifest digest reproduces from history after the evidence-policy deletion.
- **At HEAD the MCP suite passes 435/435**, and Quality Gate 2b (Governance) and Gate 3a (default lane) are green (run 42210402990).

### Dropped or unverified lens findings

- *Cookie/CSRF tool invocation through the Shell browser session* (adversarial). Not established: MCP POSTs are `application/json`, which needs a CORS preflight cross-site, and no reachable path was shown. Recorded as Open question 3, not routed.
- *The audit asserting the SDK's URI echo turns reflection into a contract* (adversarial). This is a design note on residual 3, which was accepted. Not routed.
- *Unused `using Microsoft.AspNetCore.Authorization;`* (adversarial). True, but the Release build has 0 warnings and there is no consequence. Not routed.
- *"`Request failed.` is never asserted"* (adversarial and verification-gap). **False:** 13 assertions in `Mcp.Tests`. Only the `docsCode` part holds (F-6b).
- *"Released in v4.7.0"* (adversarial). Corrected: v4.6.0 is the first tag containing `e5666650`.
- *Server-task teardown masking a failure* (edge-case-hunter, `McpSecurityGovernanceTests.cs:198–212`). Test hygiene with no reachable product defect. Not routed.

## Behavior verification

| What | How | Observed |
| --- | --- | --- |
| MCP suite at HEAD | `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/… -c Release -nodeReuse:false --disable-build-servers`, then the built xUnit v3 executable, unfiltered | Build: 0 warnings, 0 errors. **435/435 passed**, 0 skipped. The candidate had 429. The named audit's Kestrel 401→200 path ran (log: `POST /mcp … 200`). |
| AC 14.2 #4 cross-tenant/cross-user lifecycle | Scratch console probe, outside the repo, against HEAD Release binaries (`scratchpad/lifecycle-probe/Program.cs`): public `AddFrontComposerMcp`, a restrictive gate that requires an authenticated tenant, a lifecycle-aware fake dispatcher; invoke as `tenant-a/user-a`, then read the returned `correlationId` from new scopes | `read as tenant-a/user-a: snapshotReturned=True`; **`read as tenant-a/user-b: snapshotReturned=True`**; **`read as tenant-b/user-b: snapshotReturned=True`**. The singleton ULID burst was `…7N8H, …7N8J, …7N8K, …7N8M` (sequential within a millisecond). |
| Production composition (401 before dispatch) | The named audit test above | Passes at HEAD. |
| Counter sample hosts | Not launched in this run. The breakage and repair are documented history (`deferred-work.md:9869,9873`; `spec-repair-tests-ci-and-release-publication.md:71,75`; `b7384b97`). | — |
| Live deployed host | Not exercised. The packet itself excludes it (residual 6). | — |

## Previous-retro follow-through

The previous epic's retro is `../epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md`. The Epic 15 retro (`../epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md`, "Previous-retro follow-through") audited every outstanding item on 2026-11-01. This run rechecked each one against the evidence that landed since (`git log --since=2026-11-01`). Epic 15's own items (`E15R-AI-2…7`) belong to a later epic and are outside this follow-through. Transitions are proposals only.

| Exact selector | Follow-through evidence since 2026-11-01 | Proposed transition |
| --- | --- | --- |
| `E11R-AI-1` | Underway. A 2026-11-06 comment says "Story 16.1 captures the current main tuple with passing Gate 2c and Epic 9 steps", and that capture is in review (`sprint-status.yaml:249,252`). Migration approval is not claimed. | `in-progress` |
| `E12R-AI-1` | Not landed. "Gate 2b: Adopter proof runner tests" (`quality.yml:198`) and Gate 4a (`:418`) still sit in the sequential `build-and-test` job. | None |
| `E12R-AI-2` | Partly landed. Hosted Quality is green at `aa857831` (run 42141933127, 2026-11-06); at HEAD, Gate 2b and Gate 3a are green, though the run fails on unrelated Story 13.6 browser specs (42210402990). The "stop bundling gitlink bumps" half has no evidence (`fbb9c382` /pushall sync, `2ba32f42` "fix: submodules"). | `in-progress` |
| `E12R-AI-3` | Not landed. Only `samples/AdopterProofKit/v1` exists. | None |
| `E12R-AI-4` | Not landed. No change to `front-composer-shell.md` in the window. | None |
| `E12R-AI-5` | Not landed. No G-6 addendum in the window. | None |
| `E12R-AI-6` | Not landed. `eng/adopter_proof.py` still has no `zlib`/`EOFError` handling. | None |
| `E13R-AI-2` | Not landed. `13-6-accessibility-result.md:509` records the current-candidate human criterion as **pending**, with "No new human observation, tester identity, version set or Pass". | None |
| `E13R-AI-5` | No change in the window. | None |
| `FLUENT-APP-1` | No Product Owner + Architect re-decision in the window (`spec-13-9-…` unchanged since 2026-11-01). | None (decision-gated) |
| `epic: governance`, action starting `GOV-1: Replace historical SHA compatibility assertions…` | Epic 17 scope, not audited. A legacy non-integer `epic`, so the script cannot select it. | None |
| `epic: release`, action starting `REL-AI-1: Own the FR24 exact-artifact gate…` | Epic 17 scope, not audited. Same legacy-selector limitation. | None |

Epic 14 previously had no retrospective (`epic-15-retro-2026-11-01.md:27`), so no Epic 14 action items existed to follow through.

## Action items

All of these are **proposed**. Code remediation goes to the normal dev loop, and the PRD/spec reconciliation (A5) is for a human to apply. None was applied by this retrospective.

| ID | Kind | Action | Owner | Finding |
| --- | --- | --- | --- | --- |
| A1 | Remediation (security) | Bind each MCP lifecycle entry to its creating `TenantId` and `UserId`. When a read comes from a different principal, return the hidden-unknown shape, byte-identical to an absent handle. Add the two-tenant and two-user cases AC 14.2 #4 names to `McpSecurityGovernanceTests`, while keeping same-scope polling green. Decide whether lifecycle handles should stop being sequential within a millisecond across callers. | MCP maintainer (Developer) + Security QA | F-1 |
| A2 | Remediation (security) | Make the `MapFrontComposerMcp` authentication requirement non-substitutable: attach an explicit `RequireAuthenticatedUser` policy object, and assert the *effective* combined policy (anonymous `initialize` gets 401 even with an appended host policy). Then either move the Counter `Test`-host anonymous probes behind an explicit, documented opt-out, or give them a principal. Review the F-7 edge cases in the same change. | MCP maintainer + Architect (owns the override contract) | F-2, F-7 |
| A3 | Remediation + docs | Resolve the `ApiKeys`/`RequireAuthorization` conflict. Either ship a FrontComposer MCP API-key authentication handler backed by `FrontComposerMcpApiKeyCredentialStore` and retire the Counter duplicate, or document that hosts must supply one. Publish a migration note for the v4.6.0 host-composition change (allow-all rejection outside Development, required authorization, API keys) and update `package-and-hosting.md`. Coordinate with E15R-AI-5's release-note item. | MCP maintainer + Technical writer | F-3 |
| A4 | Remediation (tests) | Harden the SM-4 audit: compare hidden, gate-false, policy-denied and tenant-less calls over the SDK with a visible sibling; assert `HFC-MCP-UNKNOWN-TOOL`; pass a Trace-level logger factory to `McpServer.Create`; exercise the real accessor's `AuthFailed`/`TenantMissing` paths; run an authenticated list+invoke through the mapped host asserting server-side injection; prove Development + `AllowAll*` mapping succeeds; pin the reused focused tests (exist, not skipped) and run `AuthRedactionStressTests` for the candidate. | Security QA / Test architect | F-6 |
| A5 | Spec reconciliation (human decision) | Re-decide MCP-APP-1/G-7: a named, human, independent security reviewer ratifies or rejects the 2026-09-26 acceptance in light of F-1, F-2 and F-4, and decides whether the AC 14.1 #1 narrowing stands. If G-7 reopens, update `prd.md` OI-2/OI-3 (`:722–723`), D-14 (`:698`), accepted residuals (`:710`) and the FR-19 rows (`:392–404`). | Product Owner + independent security reviewer | F-5 |
| A6 | Ledger hygiene | Close the two resolved legacy deferrals at `deferred-work.md:9869` and `:9873`, citing `b7384b97`. Keep `:10044` open, since it is still true at HEAD. | Sprint tracking owner | F-4, F-8 |
| A7 | Process lesson | Before any I/A item moves to `done`, it needs a story/spec artifact and a recorded review state. An A-class approval must name a human reviewer and record that reviewer's relationship to the implementing session. A framework host-composition change must boot every in-repo host (Counter in `Test` and `Development`) before closure, for example with a composition smoke test. This complements E15R-AI-7 and does not duplicate it. | Scrum Master / process owner + Developer | P-1, F-4, F-5 |

## Acceptance verdict

**Machine verdict: rejected** (criteria **declared**, `epics.md:3766–3858`).

- **Completeness:** all three stories are `done`, and `pending_stories` is empty. The verdict is not driven by unfinished delivery.
- **Blocking finding 1 (F-1):** AC 14.2 #4 is not met. Cross-tenant and cross-user lifecycle reads succeed at HEAD, reproduced by the scratch probe.
- **Blocking finding 2 (F-2):** AC 14.1 #3's guarantee can be removed by any appended host policy, while the assertion meant to catch an unprotected mapping stays green. Reproduced by the authorization probe and relied on by the in-repo `Test` host.
- **Material uncertainty (F-5):** AC 14.3's independence requirement rests on an AI-agent sign-off whose relationship to the implementer cannot be verified from the available evidence.
- **Met:** AC 14.1 #1 (as narrowed) and #2, and AC 14.2 #3, are met. The MCP suite and the Governance and default lanes are green at HEAD.

**Human decision (Administrator, 2026-11-06): keep `rejected`.** Administrator also chose to record all seven action items (A1–A7) and confirmed two prior-item transitions: `E11R-AI-1` → `in-progress` and `E12R-AI-2` → `in-progress`. This verdict does not rewrite delivery history, the 2026-09-26 packet, or the PRD. Reopening G-7/OI-2 remains A5's decision.

## Open questions

1. **Is an AI-agent sign-off acceptable for an A-class security approval (MCP-APP-1)?** If not, G-7 and OI-2 reopen (A5). If it is, the PRD should say so explicitly, because Epic 13's A-class decisions were human-signed.
2. **Is a host policy object meant to be able to override the framework's authentication requirement?** The Counter `Test` host depends on it. The answer decides whether A2 is a fix or a documented escape hatch.
3. **Does the MCP endpoint need a dedicated authentication scheme instead of "any authenticated scheme"?** The adversarial lens raised browser-cookie ambient authority. Exploitability was not established, so the security owner should decide.
4. **Should lifecycle handles act as bearer capabilities at all?** If A1 binds them to a principal, handle predictability matters less; if not, the shared monotonic ULID factory becomes the control that has to hold.
5. **Which Gate 2b test failed on the Epic 14 commits?** The logs are gone (HTTP 410). It cannot be determined whether the new audit itself was ever red in hosted CI.
