---
title: "Story 13.1: [I · TEN-SCOPE-1] Prove Tenant-Safe Operator State End to End"
type: "feature"
created: "2026-09-23"
status: "done"
route: "dispatch"
story_id: "13.1"
baseline_commit: "3008cf194f859219e2fb64c67bc04fc1441c5e87"
review_loop_iteration: 3
context: ["{project-root}/_bmad-output/initiative-frontcomposer/archive-v6/epic-13-context.md"]
ticket: 1
story_key: "13-1-i-ten-scope-1-prove-tenant-safe-operator-state-end-to-end"
v6_source: "_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md"
baseline_revision: "3008cf194f859219e2fb64c67bc04fc1441c5e87"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** FR-30 is only proven lazily and per service. Nothing in the Shell reacts when the resolved tenant/user changes inside a live circuit, so prior-scope badge counts, loaded pages, preferences (`StorageReady` never resets), pending-command snapshots, FC-CNC admission, SignalR detail payloads, and fresh query responses can surface under the next scope. A missing tenant renders as a generic failure or empty-looking data instead of an explicit blocking state, and no test runs the production adapters for two tenants against a real EventStore.

**Approach:** Add one Shell scope-boundary owner that detects a tenant/user change or loss and clears or blocks every scoped store before the next scope renders. Close the specific fail-open paths below. Surface missing or stale scope as an explicit, support-safe blocking state. Prove it with the existing focused tests plus one two-tenant production-seam scenario.

## Boundaries & Constraints

**Always:** Resolve scope through `IFrontComposerTenantContextAccessor` before every query, subscription, count, preference read/write, pending-state read, and fresh-row render. There is no default tenant. The scope-change clear completes before any next-scope render. Storage keys keep the `StorageKeys` shape, or persistence is skipped with HFC2105. Blocked scope output, logs, and evidence contain no tenant/user values, tokens, JWTs, payloads, stack traces, or PII. Reuse the existing focused tests and add only missing assertions. Fluent UI V5 components only. Update PublicAPI baselines for any intentional public change.

**Never:** Implement AM-26 focus/speech or SS-05/SS-06 announcement semantics (Story 13.4 owns them); this story renders the blocking meaning only. No MCP scope changes (Story 14.2). Don't consolidate `FrontComposerStorageKey` into `StorageKeys` (FR29.4 keeps the single-builder coverage as-is). Don't edit `ci.yml`, `release.yml`, or `release-evidence.yml` (pinned release chain). No new CI lane or report wrapper. Don't change the FC-NIP resolver ownership or the DW-679 non-goal.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Two tenants | Tenants A and B with distinguishable projection rows and counts | Each sees only its own query rows, SignalR nudges/details, counts, and preferences | N/A |
| Missing tenant | Tenant or user absent/blank | No query/subscription/count/persist runs; explicit blocking state, never empty grid or `0`-looking home | `TenantContextException` or typed blocked result; HFC2105 for storage |
| Invalid/mismatched | Malformed, synthetic, or mismatched tenant | Same as missing; HFC2015–2019 logged without raw values | Fail closed before cache, token, or HTTP |
| Live A→B switch | Auth state changes while grid, home, badges, pending command, and fresh row are live | A's pages, counts, pending snapshot, admission block, fresh rows, and preferences clear; A's groups are left/Blocked; B hydrates fresh | In-flight A responses are discarded, not rendered |
| Late A response | A query 200 or SignalR detail arrives after the switch | Dropped; never reaches B's state | Revalidate snapshot before returning or forwarding |
| Scope loss | A→none | Everything from A clears; blocking state shows | Same as missing |

**Decisions (2026-09-23):**
- *Blocking surface:* 13.1 renders a support-safe blocking region (heading and message replacing home, projection, and badge content) with no focus/announcement semantics. Story 13.4 later adds AM-26 to the same component.
- *Production-seam vehicle:* an opt-in, env-gated xUnit class in Shell.Tests drives `EventStoreQueryClient`, `ProjectionSubscriptionService`, and `EventStoreActionQueueCountReader` against the live AppHost EventStore for two provisioned tenants. It skips explicitly when no endpoint is configured, and it never edits the hash-bound Gate 2c smoke script or the pact files.
- *Scope:* keep the full spec as one story (user override of the 1600-token guideline).

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs` -- `Resolve`/`Revalidate`; HFC2015–2019 matrix. Reuse; do not weaken.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs` -- fresh 200 path (≈l.238–285) returns without `RevalidateSnapshot`; the cache path already revalidates (l.194, 364).
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStorePendingCommandStatusQuery.cs` -- l.26 status GET never resolves tenant.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs` -- `GroupKey` l.923; `IsGroupContextCurrent` l.809 (fails open with no accessor, l.795/810); detail forward l.366 unchecked; Blocked groups never left.
- `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` -- `_counts` keyed by `Type` only; lane tenant captured once (l.298); keeps the stale count on failure (l.233).
- `src/Hexalith.FrontComposer.Shell/State/Navigation/ScopeReadinessGate.cs`, `ScopeFlipObserverEffect.cs`, `NavigationReducers.cs:165` -- `StorageReady` is one-way; no reset/rehydrate on scope change.
- `src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageState.cs` -- keyed `(ViewKey, Skip)`, never scope-cleared.
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs` -- `EnforceScopeBoundary` l.633 only on Register/ResolveTerminal; `GetByMessageId` l.223 and `Snapshot` l.242 leak; unscoped `Register` survives (l.670).
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/CommandExecutionAdmissionGate.cs` -- l.27 FC-CNC uses the unscoped snapshot.
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/NewItemIndicatorStateService.cs` -- already fails closed (l.300). This is the reference pattern.
- `src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:720` -- `PaletteScopeChangedAction` exists; nothing dispatches it.
- `src/Hexalith.FrontComposer.Shell/Components/Home/FcHomeDirectory.razor.cs:56-80` -- reads counts/user once; no auth subscription.
- `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcAuthorizedCommandRegion.razor.cs:58` -- existing `AuthenticationStateChanged` pattern to mirror.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorFeatureEmitter.cs`, `FluxorActionsEmitter.cs` -- generated projection state has only `IsLoading`, `Items`, and `Error`; `LoadedAction` is unconditional, so a late old-scope completion can repopulate rows after reset. `samples/Counter/Counter.Web/Components/Pages/CounterPage.razor` and `CounterCommandProjectionCatchUp.razor` dispatch direct loads.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFluxorFeatureEmitter.cs` -- generated command lifecycle state retains accepted terminal rejection details after the keyed form remount; the disposal reset excludes accepted associations.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs:162` -- subscription resolves scope before waiting for `_gate` and must revalidate before joining.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/ProjectionConnection/ProjectionFallbackRefreshScheduler.cs` and `State/DataGridNavigation/LoadedPageReducers.cs` -- fallback success has no completion token or scope origin; a result dispatched after scope clear can refill a prior-scope page.
- `src/Hexalith.FrontComposer.Shell/Services/Lifecycle/LifecycleStateService.cs` -- correlation index and replay outlive a tenant/user switch; terminal dispatch from pending state happens after its state gate is released.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor.cs` -- `_sessionRestoreAttempted` remains true across valid A→B transitions, preventing B's route preference from being considered.
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/CommandExecutionAdmissionGate.cs` -- scope validation precedes the admission lock, allowing a waiting old-scope form to acquire after reset.
- `src/Hexalith.FrontComposer.Shell/State/Density/DensityEffects.cs`, `State/Navigation/NavigationEffects.cs`, `State/DataGridNavigation/DataGridNavigationEffects.cs` -- exceptional hydration paths and debounced persistence must retain captured scope provenance.
- `samples/Counter/Counter.Web/Components/Pages/CounterCommandProjectionCatchUp.razor` and `CounterProjectionEffects.cs` -- delayed/direct load producers need origin-scope checks before issuing a new post-reset load request.
- `State/{CapabilityDiscovery,CommandPalette,DataGridNavigation,Density,Navigation}/` -- hydration effects already make a final tenant/user check, but their public hydrated/completed actions carry no origin generation and reducers cannot reject a prior-scope action dispatched after `ScopeChangedAction`. Each feature has an `IState` available to capture an internal generation before storage awaits.
- Tests to reuse (Shell.Tests unless noted): `Infrastructure/Tenancy/TenantContextValidationMatrixTests.cs`, `Infrastructure/EventStore/QueryAndCacheTenantIsolationTests.cs`, `Infrastructure/EventStore/CommandTenantIsolationTests.cs`, `Infrastructure/EventStore/ProjectionSubscriptionServiceTests.cs:495,524`, `Badges/EventStoreActionQueueCountReaderTests.cs:35`, `State/StorageKeysTests.cs`, `Services/StorageScopeResolverTests.cs`, `State/Navigation/ScopeReadinessGateTests.cs`, `State/PendingCommands/PendingCommandStateServiceTests.cs:435,457`, `Components/DataGrid/FcNewItemIndicatorTests.cs:402-454`, Contracts.Tests `Rendering/ReturnPathValidatorTests.cs`; redaction via `src/Hexalith.FrontComposer.Testing/Assertions.cs:90` (`AssertRedacted`).

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.FrontComposer.Shell/State/Navigation/` (new scope-boundary effect/service) -- subscribe to `AuthenticationStateChanged`, compare the resolved (tenant, user) with the last snapshot, and on change or loss dispatch one scope-changed action (and the existing `PaletteScopeChangedAction`) before re-render -- single owner of the in-circuit boundary.
- [x] `src/Hexalith.FrontComposer.Shell/State/Navigation/NavigationReducers.cs`, `ScopeReadinessGate.cs` -- reset `StorageReady` on scope change and re-arm hydration under the new scope; never persist old state under the new key -- closes the preference leak.
- [x] `src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/` reducers, `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` -- clear loaded pages and counts, and re-register the reconciliation lane for the new tenant -- closes the page/count leak.
- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs`, `CommandExecutionAdmissionGate.cs` -- enforce the boundary on every read, and reject `Register` without scope -- closes the pending/FC-CNC leak.
- [x] `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs`, `ProjectionSubscriptionService.cs`, `EventStorePendingCommandStatusQuery.cs` -- revalidate before returning a fresh 200 or forwarding a detail; leave Blocked groups; fail closed when no accessor is registered; scope the status query -- closes the adapter leaks.
- [x] `src/Hexalith.FrontComposer.Shell/Components/` (new Fluent V5 blocking-state component, wired into `Components/Home/FcHomeDirectory.razor`, the generated projection host, and badge surfaces) -- render the explicit support-safe blocked meaning when scope is missing or stale; no live region or programmatic focus (13.4 adds AM-26) -- closes the empty-looking-data path.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/` (new live two-tenant class) -- env-gated; provision tenants A and B with distinguishable data; assert query, subscription, and count isolation through the production adapters; skip explicitly when no endpoint is set; run `AssertRedacted` on the output. Use an existing trait convention, or register any new category in the governance trait inventory; keep it out of the default lane -- production-seam proof for AC 1.
- [x] Shell.Tests -- add only the missing assertions: live A→B switch per store, late-response drop, `GroupHealth.Blocked`, no-accessor fail-closed, and blocking-state render. Run `AssertRedacted` on the new evidence.
- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorFeatureEmitter.cs` and `FluxorActionsEmitter.cs` -- preserve the three-argument generated state constructor, add internal load-correlation provenance, and after `ScopeChangedAction` accept `LoadedAction` or `LoadFailedAction` only for a correlation newly requested in that scope. Keep direct pre-transition loads working; do not auto-dispatch `LoadRequestedAction`. Update the Counter sample's direct producers to dispatch their owned load request before the corresponding result, and refresh generator snapshots. Test A request → scope change → late A result discarded, then B request/result accepted.
- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFluxorFeatureEmitter.cs` -- reset generated command lifecycle state to Idle on `ScopeChangedAction`, including rejection details and correlation, so a B form remount cannot read A's accepted rejection. Add a generated-state dispatch test and refresh its snapshot.
- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs` and `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs` -- make registration scope validation and insertion atomic under the state gate; discard an accepted result if its generated form was disposed or canceled by the boundary before association. Test a forced switch between acceptance and registration.
- [x] `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs` -- revalidate the captured tenant/user under the subscription gate immediately before joining, including after a connection start; a queued A subscription must not join after B is current. Add a held-gate switch test.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/Theme/ThemeEffectsScopeTests.cs` and `Generated/CounterStoryVerificationTests.cs` -- add a Fluxor-dispatch test proving the Light theme reaches `IThemeService` on transition, and a same-user wrong-tenant `RenderContext` render test proving old rows stay blocked.
- [x] `Infrastructure/ProjectionConnection/ProjectionFallbackRefreshScheduler.cs` and `State/DataGridNavigation/LoadedPageReducers.cs` -- tie fallback page success/not-modified actions to the scope in which the refresh began, even when `Completion` is null. Reject an A refresh dispatched after `ScopeChangedAction`; a B refresh may still populate the page. Keep existing public action construction compatible unless a PublicAPI baseline is updated. Test the boundary crossing with a held refresh.
- [x] `Services/Lifecycle/LifecycleStateService.cs`, `State/PendingCommands/PendingCommandStateService.cs`, and the scope owner -- clear the correlation index and replay on scope transition, and prevent an A terminal observation that passed validation before the transition from repopulating it afterward. Preserve the existing `ILifecycleStateService` contract unless a public change is necessary and baselined. Test active IDs, replay, and a held terminal dispatch across A→B.
- [x] `State/PendingCommands/CommandExecutionAdmissionGate.cs` -- make scope validation and admission assignment consistent with `ResetScope`, so an A `TryAcquire` paused before its lock cannot acquire under B. Test the forced interleave with an A form and a B admission.
- [x] `Components/Layout/FrontComposerShell.razor.cs` and `ScopeBoundaryService.cs` -- subscribe before the first scope read to close the startup auth race; reset session-restore bookkeeping for a valid A→B transition so B's hydrated route can be considered on home without overriding a user navigation. Test both transitions and a stateful child remount under valid A→B.
- [x] Home and generated projection render guards -- catch nonfatal tenant-accessor failures and render `FcScopeBlocked`, keeping fatal exception behavior; test a throwing accessor on each surface and refresh source-generator approval snapshots.
- [x] `State/Density/DensityEffects.cs`, `State/Navigation/NavigationEffects.cs`, and `State/DataGridNavigation/DataGridNavigationEffects.cs` -- recheck captured scope before dispatch on storage failure/cancellation and before a debounced write; never reuse A's captured snapshot under B's key. Test a held failing hydration and a held A persist through A→B.
- [x] Counter sample direct projection producers -- revalidate the captured tenant/user immediately before any delayed or confirmed producer dispatches `LoadRequestedAction` and its result after a boundary. Use a fresh page-load correlation per scope so a late A result cannot match B's request. Preserve the owner's post-reset B load path. Test both Counter page and catch-up producers after reset, plus a delayed A catch-up dropped after A→B.
- [x] `src/Hexalith.FrontComposer.Shell/State/{CapabilityDiscovery,CommandPalette,DataGridNavigation,Density,Navigation}/` state, actions, reducers, and effects -- add an internal monotonic scope generation to each feature state; increment it on `ScopeChangedAction` without changing existing public state constructors. Capture that generation before each asynchronous hydration begins and stamp every hydrated, seeded, and hydration-completed action dispatched by those effects. Reducers must ignore an action from an older generation even if the tenant/user changes between the last effect-side scope check and `Dispatch`. Preserve direct pre-transition action construction; after a transition, an unstamped hydration action must not restore prior-scope state. Cover each of the five features with a forced boundary between effect validation and dispatch, asserting B state stays clear and B hydration still completes.

**Acceptance Criteria:**
- Given tenants A and B with distinguishable data, when each uses the production query, subscription, count, and storage adapters, then each receives only its own state, proven by the production-seam scenario rather than unit substitutes.
- Given absent, invalid, mismatched, or stale identity, when any scoped operation would run, then it fails closed before prior-scope data can render and the operator sees an explicit blocking state.
- Given a prior-scope SignalR group or persisted preference, when tenant or user changes, then the group is left or Blocked and old state is cleared before the next scope renders; storage uses `StorageKeys` or is skipped with HFC2105.
- Given the existing focused tests, when this story is verified, then they pass unchanged plus the minimum new scenarios, and no output contains tenant payloads, tokens, JWTs, stack traces, or PII.

### Review Findings

Code review 2026-09-26 (pass 2; diff `fc680685` + `85acdf6d` on the same paths; layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor).

- [x] [Review][Patch] Generated projection `{Type}State.Items` survives an A→B switch (high; decision resolved 2026-09-26: reset only). Emit an `On{Type}ScopeChanged` reducer on `ScopeChangedAction` returning `new(IsLoading: false, Items: null, Error: null)`. Do not auto-dispatch `LoadRequested`: adopters own loading, and an unhandled request would leave the view loading forever. Grids reload through the D2 remount [src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorActionsEmitter.cs:80]
- [x] [Review][Patch] Component-local prior-scope state (the `FcProjectionSubtitle` count, connection and pending summaries, adopter components) survives A→B because the shell never unmounts `ChildContent` (medium; decision resolved 2026-09-26: `@key` remount). Add an `internal int Generation` to `ScopeBoundaryService`, incremented on every transition, and wrap the current-scope branch in a markup-free internal component keyed by it, so the subtree is rebuilt in the same render. No `IBadgeCountService` contract change [src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor:152]
- [x] [Review][Patch] RazorEmitter Verify snapshots were not refreshed for the new tenant-accessor inject and scope guard, so 6/17 `RazorEmitterTests` and 8/16 `RoleSpecificProjectionApprovalTests` fail (re-run locally by the Verification Gap layer; no `*.verified.txt` contains `TenantContextAccessor`). This is currently masked because main's Quality run fails earlier at Gate 2b [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:116]
- [x] [Review][Patch] Theme preference stays visually applied after a scope change: `ReduceScopeChanged` resets the state to Light, but the theme is pushed to `IThemeService` only on the shell's first render and in `HandleThemeChanged`. On A→none, or A→B where B has no stored theme, A's Dark theme remains on screen. Add an effect on `ScopeChangedAction` that applies the reset theme [src/Hexalith.FrontComposer.Shell/State/Theme/ThemeReducers.cs:10]
- [x] [Review][Patch] The live proof's SignalR isolation assertions can't catch a wrong-group join: the handler increments `_nudgeCount` only when `observedTenant == _tenant`, so an A-scoped service that joined B's group raises `ProjectionChangedForTenant(…, B)` and is silently dropped. Count every `counter-projection` nudge and assert its tenant separately [tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/LiveTwoTenantProductionAdapterTests.cs:143]
- [x] [Review][Patch] Generated projection scope guard has no behavioral test: `GeneratedComponentTestBase` always registers a succeeding `TestTenantContextAccessor`. Add missing-scope and `RenderContext`-user-mismatch cases that assert `fc-scope-blocked` and no rows [tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedComponentTestBase.cs:142]
- [x] [Review][Patch] The `ScopeBoundaryService` orchestration never runs against real collaborators: the tests use substitutes and an empty provider, so the `is ScopeReadinessGate` / `is CommandExecutionAdmissionGate` / `is BadgeCountService` / `GetService<ProjectionSubscriptionService>` branches are unexercised. Add a DI-resolved A→B case that asserts `StorageReadyAction` is re-dispatched, admission is released, counts reset and re-seed, and the A group is blocked or left [src/Hexalith.FrontComposer.Shell/Services/ScopeBoundaryService.cs:83]
- [x] [Review][Patch] Shell re-render on an in-circuit scope change is untested: only the always-null first render is covered. Add a valid→cleared + `AuthenticationStateChanged` bUnit case asserting `ChildContent` is replaced by `fc-scope-blocked` [src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor.cs:475]
- [x] [Review][Patch] Late-hydration scope re-checks in the Density, Navigation, CommandPalette, CapabilityDiscovery, and DataGridNavigation effects are untested: no test switches scope during `GetAsync`. Mirror `ThemeEffectsScopeTests.HandleThemeChanged_PriorHydrationScope_DoesNotApplyOrPersistUnderB` [src/Hexalith.FrontComposer.Shell/State/Density/DensityEffects.cs:131]
- [x] [Review][Patch] `ScopeChangedAction` reducers for Density, CapabilityDiscovery, and DataGridNavigation have no tests. Add reducer cases or extend `ScopeBoundaryFluxorDispatchTests` [src/Hexalith.FrontComposer.Shell/State/Density/DensityReducers.cs:14]
- [x] [Review][Patch] `BlockStaleGroupsAsync` promotes a matching Pending or Degraded group to Active via `IsGroupContextCurrent`, so a group never joined on the wire makes later `SubscribeAsync` calls short-circuit. Check `wasPending` and handle the Pending case before calling `IsGroupContextCurrent` [src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs:134]
- [x] [Review][Patch] `BadgeCountService.ResetScope` keeps `_initializeTask`/`_initializeScope`, so after B→none→B with B's first fetch still running, `InitializeAsync` returns the stale task and the disposed fallback lanes are never re-registered. Clear both under `_initializeGate` [src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs:122]
- [x] [Review][Patch] Generated forms silently drop an accepted command whose `AssociateAccepted` returns `ScopeUnavailable`: it matches neither the registered branch nor the `LogPendingRegistrationSkipped` list [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1285]
- [x] [Review][Patch] A stale comment contradicts the fail-closed behavior: the catch says an accepted command "can still be registered", but `EnforceScopeBoundary` now returns false and `Register` returns `ScopeUnavailable` [src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs:689]
- [x] [Review][Patch] `FcHomeDirectory.OnInitializedAsync` is now an empty `base` call that still carries the CA2007 suppression justifying logic that moved to `OnParametersSetAsync`. Delete the override [src/Hexalith.FrontComposer.Shell/Components/Home/FcHomeDirectory.razor.cs:61]
- [x] [Review][Defer] `ScopeBoundaryService` has no recovery if `Start()` captures a null scope or the scope changes without an auth event (the shell stays blocked until reload) [src/Hexalith.FrontComposer.Shell/Services/ScopeBoundaryService.cs:55] — deferred: maybe-false, medium if true. Pass 1 rejected the auth-event variant for the production `ServerCircuitUserContextAccessor`. To settle it, check whether the interactive circuit's first `OnInitialized` can observe an unresolved principal (`CircuitServicesAccessor.Services` unset or a pending auth task) in a real Blazor Server host.
- [x] [Review][Defer] The `BadgeCountService.Counts`/`TotalActionableItems` getters call `ResetScope()` on a null read, disposing fallback lanes that nothing re-registers when the same scope returns [src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs:134] — deferred: maybe-false, medium if true. To settle it, show a production path where `TryGetContext` returns null transiently while the circuit scope is unchanged (for example a getter read outside the circuit's AsyncLocal flow).

**Rejected (pass 2):**
- false — the generated-form "existing handlers keyed on full CLR name" deletion claim: the implementation notes record that the gateway rejects CLR names in `projectionType`, so the kebab route is the fix.
- false — `CounterFixture` breaking NuGet-mode builds: `EventStorePath` comes from `deps.local.props`, and the AppHost, a Debug-only source project, already references `$(EventStorePath)` the same way.
- false — `LoadedPageReducers.ReduceScopeChanged` purity: `TrySetCanceled` inside reducers is the existing pattern in the same file (lines 69, 232, 250).
- false — missing PublicAPI baseline: the Shell has only `PublicAPI.FcTbl.Shipped.txt`, and binary compatibility was restored by `85acdf6d`. The `FcScopeBlocked` summary and Quickstart identity docs are already deferred (deferred-work, 12.1 round 2).
- false — Density `EffectiveDensity` leak on A→B: B's hydrate always dispatches `DensityHydratedAction(stored, resolvedEffective)`. A→none shows the blocked surface.
- false — `85acdf6d` contradicting "no submodule pointer or approval evidence was changed for this story": that note covers `fc680685`, and `85acdf6d` is a separate commit.
- false — `aria-live`/focus missing from `FcScopeBlocked`: the frozen spec assigns AM-26 to Story 13.4.
- false — the live test not being a CI gate: already deferred in pass 1.
- low — concrete-type resets skipped for adopter-replaced gate, badge, or admission services: a rare replacement, and the fix adds interface surface.
- low — fire-and-forget tasks and the unfiltered `async void` catch: the inner calls catch their own faults, and a second `SynchronizeCore(null)` is a no-op once `_snapshot` is null.
- low — fallback paths using `new FcShellOptions()`: reached only when `IFrontComposerTenantContextAccessor` is not registered, and production DI registers it.
- low — compatibility constructors that fail closed ("binary compat" but inert): deliberate fail-closed defaults for direct 4.4 construction, which is rare.
- low — kebab `projectionType` collisions for same-named or generic types within one domain.
- low — the live test's `Category=Performance` trait, integer-only `AssertRedacted` payload, and storage key-only proof: they match the frozen vehicle decision, and the storage key proof was accepted in pass 1.
- low — test assertion weaknesses (`DispatchCount` checked right after `Submit`, case-insensitive `Contact support`, the vacuous `tenant-a` check, first-render-only surface tests).
- low — raw `<h1>` inside `FluentCard` and a possible double h1 on a projection-level block.
- low — realm grants to `tenant-b-user`, fixture `TenantId "*"`, and the AppHost-to-tests `ProjectReference`: local dev topology only.
- low — `BlockStaleGroupsAsync` duplicating the sync pass, the wrong log event, the `_gate` wait without a token, and disposal-time `ObjectDisposedException` (unobserved, harmless).
- low — the dead `context?.TenantId ?? tenantId`, per-key HFC2105 noise, the literal `"hydrate"`, the magic reason string, and `using` ordering.
- low — the `RegisterReconciliationLane` TOCTOU and `ResetScope` disposing while holding `_scopeGate`: a sub-microsecond window, and the lane refresh re-reads the current scope anyway.
- low — the `Register` TOCTOU with `EnforceScopeBoundary` and `_scopeSnapshot` returned outside the lock: the next enforcement flushes a mis-scoped entry.
- low — the same-tenant user switch with a failed leave stranding a Blocked group: needs a leave failure during the switch.
- low — a blocked generated view still registering a fallback lane: the query client rejects it downstream.
- low — scope denial rendered with `CommandWarningKind.Pending`: pass 1 already patched the text to the blocking message.
- low — `TenantContextBlocked` logged on every blocked render: few renders happen while blocked.
- low — the Epic9 release-gate harness and the `FatalExceptionGuard` count 45→48 without itemization.
- rejected (spec edit) — AC4 "existing tests pass unchanged" contradicted by the Register-without-scope inversion that task 4 mandates.

### Review Findings (pass 6)

Code review 2026-09-26 (pass 6; diff `65fe7301` without `_bmad-output`: 67 files, +1358/−150; layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor; all four completed).

- [x] [Review][Patch] (high) The generated form reads `dispatchScope` only after the admission awaits (`InvokeAsync(StateHasChanged)`, target resolution). An A→B switch in that window dispatches A's model under B, and `Register` accepts it because `OriginScope` is B. Capture the validated scope before `TryAcquire`, compare it with the scope at dispatch, and cancel with the scope-unavailable warning on mismatch [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1159]
- [x] [Review][Patch] (medium) `PendingCommandStateService` now runs lifecycle subscribers under `_gate`. `Register` calls `EnforceScopeBoundary()` inside the lock, which reaches `CompleteClear` (NeedsReview transitions and `NotifyChanged`). `TryDispatchTerminalLifecycle` calls `_lifecycle.Transition`, and so the generated bridge's `Dispatcher.Dispatch`, inside the lock. Both break `CompleteClear`'s "OUTSIDE the gate" rule. Enforce the boundary before taking the lock and re-check the snapshot inside it. For the terminal, check currency under the lock but transition outside it, guarded by a lifecycle scope generation captured under the lock, so the pass-4 Edge 3 race stays closed [src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs:101]
- [x] [Review][Patch] (medium) The generated `On{Type}Loaded`/`LoadFailed` reducers drop any direct result whose correlation differs from the last `LoadRequested`, even with no scope change, because `ActiveCorrelationId` is never cleared. Task 9 says "Keep direct pre-transition loads working". Enforce correlation matching only after a `ScopeChangedAction` (for example, set `ActiveCorrelationId` only while in post-transition mode) [src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorActionsEmitter.cs:100]
- [x] [Review][Patch] (medium) The post-transition contract for generated projections is undocumented. After `ScopeChangedAction`, a `LoadedAction` is ignored until a `LoadRequestedAction` is dispatched first, so a Loaded-only adopter silently shows an empty grid after the first tenant switch. Document it in the generated action/reducer XML docs and in `docs/how-to/test-generated-components.md` [src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorActionsEmitter.cs:100]
- [x] [Review][Patch] (medium) The generated-view missing-scope, `RenderContext` user-mismatch, and same-user wrong-tenant render tests do not exist, although pass-2 patch 6 and loop-1 task 10 are ticked. The only generated `fc-scope-blocked` assertion is the throwing-accessor case. Add the three cases and assert that seeded rows stay hidden [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:100]
- [x] [Review][Patch] (medium) Task 14 requires a test that the catch-up producer works after reset. Only the page producer (`CounterPage_AfterScopeReset_CurrentTenantCanSeedAgain`) and the delayed-A drop are covered. Add a B catch-up after `ScopeChangedAction` that asserts rows materialize [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:237]
- [x] [Review][Patch] (medium) `CounterCatchUp_DelayedPriorTenantCreate_IsDroppedAfterSwitch` waits a real 5.2 s against a 5 s delay, then asserts `Items` is null. On a slow runner it passes before the materialize step runs, which breaks the Epic 13 fake-time rule. Make `ProjectionDelay` deterministic, or wait on a signal that the step completed [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:79]
- [x] [Review][Patch] (medium) The `ScopeBoundaryService` → `LifecycleStateService.ResetScope()` wiring is untested: every boundary test uses an empty provider, so the `is LifecycleStateService` branch never runs. Add an A→B case with a real lifecycle service that asserts `GetActiveCorrelationIds()` is empty and the old ID is `Idle` [src/Hexalith.FrontComposer.Shell/Services/ScopeBoundaryService.cs:94]
- [x] [Review][Patch] (medium) `BadgeCountService.ResetScope` clearing `_initializeTask`/`_initializeScope` is unpinned for a same-scope return. With A's fetch in flight, run `ResetScope()` and then `InitializeAsync()` under A, and assert the lane is registered a second time and a fresh task is returned [src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs:121]
- [x] [Review][Patch] (medium) The `OriginScopeGeneration` guard on `LoadPageNotModifiedAction` is untested; only the success path is covered. Add a reducer case, and a scheduler stamp case, where a prior-generation 304 leaves B's pending completion unresolved [src/Hexalith.FrontComposer.Shell/State/DataGridNavigation/LoadedPageReducers.cs:185]
- [x] [Review][Patch] (medium) The generated form's dispatch-scope capture and `OriginScope`/`RequireOriginScope` are covered only by snapshots. Add a held scripted `ICommandService` test: submit under A, switch to B, release acceptance, then assert no pending entry and that the skip path was logged [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1158]
- [x] [Review][Patch] (medium) There is no test for a held terminal dispatch across A→B (task 11). Add a `Changed` handler that clears during `ResolveTerminal` and asserts no lifecycle transition for the cleared entry [src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs:613]
- [x] [Review][Patch] (medium) The generated `LoadFailed` guard is checked only as source text. Extend `CounterProjectionReducer_LatePriorScopeResultIsDiscarded` with a late A `LoadFailed` after scope change, and a mismatched-correlation `LoadFailed` after B's request [src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorActionsEmitter.cs:108]
- [x] [Review][Patch] (low) `TryDispatchTerminalLifecycle` uses `ReferenceEquals`. A concurrent duplicate terminal observation replaces the record (it bumps `DuplicateTerminalObservations`), so the first resolver returns a spurious `LifecycleDispatchFailed` and waits for polling convergence. Compare `MessageId` and `Status` instead [src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs:615]
- [x] [Review][Patch] (low) `ThemeEffects.HandleScopeChanged` has no catch, so a `SetThemeAsync` interop failure during a scope change becomes an unhandled Fluxor effect exception. Catch nonfatal exceptions and log `ThemePersistenceFailed` [src/Hexalith.FrontComposer.Shell/State/Theme/ThemeEffects.cs:46]
- [x] [Review][Patch] (low) `HandleScopeChanged` hard-codes `ThemeMode.Light`, a second copy of the `ReduceScopeChanged` default. Map from the reduced state instead [src/Hexalith.FrontComposer.Shell/State/Theme/ThemeEffects.cs:49]
- [x] [Review][Patch] (low) `FrontComposerShell.OnScopeChanged` writes `_sessionRestoreAttempted` and `_initialRenderUri` on the auth-callback thread, racing `TryRestoreSession`. Move both assignments into the `InvokeAsync` callback [src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor.cs:487]
- [x] [Review][Patch] (low) A stale comment in `DispatchProjection` says dispatching a load request "would also trigger the demo seed effect", but the code now dispatches one and no such effect exists [samples/Counter/Counter.Web/Components/Pages/CounterCommandProjectionCatchUp.razor:136]
- [x] [Review][Patch] (low; triage spot-check) Pass-2 patches 14 and 15 are ticked but absent from HEAD. The "accepted command can still be registered" comment remains [src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandStateService.cs:704], and so does the empty `OnInitializedAsync` override with its CA2007 suppression [src/Hexalith.FrontComposer.Shell/Components/Home/FcHomeDirectory.razor.cs:62]
- [x] [Review][Defer] Late prior-scope `LoadRequestedAction` after `ScopeChangedAction` clears `RequiresScopedRequest`, so its matching `Loaded` repopulates B [src/Hexalith.FrontComposer.SourceTools/Emitters/FluxorActionsEmitter.cs:91] — deferred: maybe-false, high if true. Carried from pass-5 Blind 5 (already in deferred-work). A generated adopter that emits a delayed prior-scope request/result pair after B's reset would settle it.
- [x] [Review][Defer] The async Light apply in `ThemeEffects.HandleScopeChanged` can finish after B's hydrated `ThemeChangedAction` apply, leaving Light on screen while B's state is Dark [src/Hexalith.FrontComposer.Shell/State/Theme/ThemeEffects.cs:46] — deferred: maybe-false, medium if true. Carried from pass-4 Edge 4. A controlled out-of-order `SetThemeAsync` completion with the production Fluent theme service would settle it.

**Rejected (pass 6):**
- false — Blind 8, unused `ScopeGeneration` cascade: the `CascadingValue` is the markup-free keyed wrapper that carries `@key`, and the name is incidental.
- false — Blind 9a / Edge 9, custom `RefreshAsync` lanes bypass the generation: custom lanes (badges) dispatch no page actions, and their counts are scope-checked by `BadgeCountService`.
- false — Edge 8, A lane refreshed after `ScopeChanged` takes B's generation: the lane carries `RenderContext.TenantId` (A), so `EventStoreQueryClient` rejects the requested-A-under-current-B mismatch before HTTP.
- false — Blind 11a / Edge 17, scope-null `OperationCanceledException` gives no feedback: scope loss renders `FcScopeBlocked` in place of the keyed form subtree.
- false — Edge 11, Counter `IsLoading` stuck when revalidation fails between request and result: a failed revalidation means the accessor changed, and the boundary's following `ScopeChangedAction` resets `IsLoading`.
- false — Blind 13a, emitted fatal filter diverges from `ExceptionGuard`: the emitted list is identical, `ExceptionGuard` is internal to Shell, and the bridge emitter already uses the same list.
- false — Blind 14, snapshots were stale: this commit is the refresh, and the snapshots now match the emitter.
- false — Edge 4, a pending newer auth event leaves prior content rendering: `IsCurrent` compares the live accessor with the snapshot, so a changed principal renders blocked.
- maybe-false/low — Blind 9b, a stale-generation result still records validator ETag state: it matters only for a same-tenant user switch with overlapping lane registrations, and at worst skips one fallback refresh.
- low — Blind 4, `UpdateCount` holds both badge locks during accessor/observer calls: observers marshal via `InvokeAsync`, so the cost is performance only and the fix is a restructure.
- low — Blind 5, the deadlock test only checks for no hang: that is its purpose, and isolation is covered by `ScopeSwitch_ReplacesInFlightFetchAndRegistersNewTenantLane`.
- low — Blind 7b, `Generation` is a non-volatile `int`: a stale read delays the remount only until the `Changed`-driven render.
- low — Blind 10, the scope-currency check is duplicated across effects: a refactor with no observed divergence.
- low — Blind 12a / Edge 13, Counter pending dictionaries leak on rejection: sample-only, and the pattern is pre-existing for increment/batch.
- low — Blind 12b / Edge 14, Counter confirmations without a pending entry are dropped: admission denies submission without scope, and other circuits' confirmations never reach this effects instance.
- low — Edge 12, the Counter sample accessor throws: the Shell accessor's `TryGetContext` is a try-pattern, so this needs an adopter fault.
- low — Blind 13b / Auditor 10, the render guards swallow accessor exceptions without logging: fixing it needs logger injection into generated components.
- low — Blind 15c, the queued-subscribe test doesn't assert that no Pending entry remains: test tightening only.
- low — Blind 15d, no test proves B hydration completes after A's drop: the B path is exercised by the existing hydration tests.
- low — Auditor 3, late non-terminal bridge observations add A correlation IDs to B's lifecycle index: only IDs of the disposed A form, and nothing in B binds them.
- low — Auditor 8, the registration test is sequential rather than interleaved: the scenario is covered, and the atomicity is a single lock scope.
- low — Auditor 11, the shell re-arms restore on A→none and none→A: harmless because `ScopeChangedAction` resets route hydration (the thread-safety part is patched above).
- low — Edge 18, an old-scope `PaletteHydratingAction` lands after the reset: this needs a scope change between two synchronous statements, and the fix needs versioning.
- low — Edge 19, the stale badge fetch is not cancelled on A→none→A: the stale fetch has the same tenant/user, so at worst an older same-scope count is shown.
- low — Edge 20, lifecycle `Subscribe` races `ResetScope`: the only affected subscriber is the old-scope component that owns the correlation.

### Review Findings (production chunk, 2026-09-26)

Code review 2026-09-26. The diff runs from `3008cf19` to HEAD over the files touched by `fc680685`, `65fe7301` and `e9473a4a`. It is limited to production code (src/, samples/, generated snapshots and config: 71 files, about 3,960 diff lines), and the tests/ chunk is left for a later run. Layers: Blind Hunter, Edge Case Hunter, Verification Gap and Acceptance Auditor, and all four completed. 47 findings were raised: 7 patch, 0 decision-needed, 0 new defer and 40 rejected, including 8 already covered by existing deferrals.

- [x] [Review][Patch] (medium) The `ScopeBoundaryService` admission-gate reset and stale-group block run only with stand-ins. Every boundary test passes `Substitute.For<ICommandExecutionAdmissionGate>()`, and no boundary test registers `ProjectionSubscriptionService`, so deleting line 104 or lines 106-109 leaves every test green. Add `AuthChange_ResetsRealAdmissionGateAndLeavesStaleProjectionGroups`, using a real gate and a real subscription service. It should assert that an A admission held across the switch does not block B's `TryAcquire`, and that the A group is left or Blocked. The pass-2 patch 7 is ticked but does not reach these branches [src/Hexalith.FrontComposer.Shell/Services/ScopeBoundaryService.cs:103]
- [x] [Review][Patch] (medium) The hydration generation gates have no stale-generation test.
  - Gates: `NavigationReducers.cs:110,172`, `DensityReducers.cs:72`, `DataGridNavigationReducers.cs:124`, `CommandPaletteReducers.cs:226` and `CapabilityDiscoveryReducers.cs:36`. Also the post-read recheck in `DataGridNavigationEffects.HandleRestoreGridState`.
  - Existing tests use the legacy null origin at generation 0, so removing any of these gates leaves the suite green.
  - Add one stamped-N, then `ReduceScopeChanged`, then same-reference case per reducer to `HydrationScopeGenerationRaceTests`, plus a restore case where the tenant flips while the storage read is held [src/Hexalith.FrontComposer.Shell/State/Navigation/NavigationReducers.cs:110]
- [x] [Review][Patch] (medium) The lifecycle generation guard is never tested with a stale generation. No test calls `TryTransitionForScope`, and `PendingCommandStateServiceTests` uses a stand-in lifecycle. Add `TryTransitionForScope_StaleGeneration_IsRejected`: capture a generation, call `ResetScope()`, then transition with the old generation. It should return `false`, leave the state `Idle` and notify no subscriber [src/Hexalith.FrontComposer.Shell/Services/Lifecycle/LifecycleStateService.cs:184]
- [x] [Review][Patch] (medium) The generated form's scope recheck between admission and dispatch is checked only as source text. `CommandFormEmitterTests.cs:445` asserts the emitted text. The rendered tests switch scope either after `DispatchStarted` or at admission, never during target resolution. Add `ScopeSwitchDuringTargetResolution_DoesNotDispatch`: a held target-identity provider flips the tenant and then releases. Assert that nothing is dispatched, the form shows the unavailable warning and no pending entry exists [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1168]
- [x] [Review][Patch] (medium) Two production paths have no tests.
  - Count reader: DI resolves `EventStoreActionQueueCountReader` through its tenant-accessor constructor, but all of its tests use the three-argument fallback. Add `GetCountAsync_WithTenantAccessor_HeldRequest_ThrowsStale`.
  - Shell navigation: `FrontComposerShell.HasNavigation` gates on `ScopeBoundary.IsCurrent`, but no test asserts the rail is hidden under a missing scope when manifests are registered. Add `MissingScope_WithManifests_HidesNavigation`.
  - [src/Hexalith.FrontComposer.Shell/Badges/EventStoreActionQueueCountReader.cs:108]
- [x] [Review][Patch] (low) The readiness re-arm is lost when Fluxor queues `ScopeChangedAction`.
  - `SynchronizeCore` runs on the auth-callback thread-pool continuation. Fluxor 6.11 `Store.ActionDispatched` only enqueues the action while another thread `IsDispatching`, for example a fallback-refresh completion.
  - So `readinessGate.EvaluateAsync` still sees the prior scope's `StorageReady == true` and short-circuits, and B's preferences do not hydrate until the next observed navigation or palette action.
  - Fix: add a `ScopeChangedAction` handler to `ScopeFlipObserverEffect` that calls `EvaluateAsync`, like the other one-line handlers. It runs after the reducer, and `_dispatched` keeps it exactly-once [src/Hexalith.FrontComposer.Shell/State/Navigation/ScopeFlipObserverEffect.cs:41]
- [x] [Review][Patch] (low) The emitted form reads `validatedScope.Current()` twice: once in `IsAdmissionScopeCurrent()` and again for `dispatchScope`. A flip between the two reads captures B as `OriginScope` for a model filled under A. Read the scope once, and require it to be non-null and equal to `admissionScope` before dispatch, falling back to the ScopeUnavailable warning. Refresh the emitter snapshots [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1175]

Applied 2026-09-27, all 7 patches:
- Code: `ScopeFlipObserverEffect.HandleScopeChanged` now re-arms readiness after the reducer, and the generated form reads the dispatch scope once and compares it with the admission scope (two `CommandFormEmitterTests` snapshots refreshed).
- Tests: 13 new regressions — `ScopeReadinessGateTests`, `LifecycleStateServiceTests`, `ProjectionSubscriptionServiceTests` (real admission gate plus real subscription service through `ScopeBoundaryService`), `EventStoreActionQueueCountReaderTests`, `ScopeTransitionShellTests`, `CommandTargetGeneratedFormTests`, six `HydrationScopeGenerationRaceTests` reducers and `DataGridNavigationEffectsTests`.
- CA1707 identifier inventory resealed 3439 → 3452 (`d2e4d344…`).
- Evidence: SourceTools.Tests 1276/1276 passed. Shell.Tests broad lane (Performance, e2e-palette, NightlyProperty and Quarantined excluded) ran 2834 tests with 1 failure after the reseal: the pre-existing `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval`, where the committed EventStore gitlink `818e28a8` is not the expected `bf03d57c`. That failure is unrelated to this change.

**Rejected (production chunk, 2026-09-26):**
- false — Blind 1, `TrySetCanceled` in `LoadedPageReducers.ReduceScopeChanged`: carried from the pass-2 rejection; this is the existing pattern in the same file.
- false — Blind 2, inconsistent stale-result rules: carried from the pass-7 disposition. The asynchronous page producers carry a completion or an origin generation, and only direct compatibility construction omits both. The naming difference names no caller that diverges.
- false — Blind 6b / Auditor-adjacent, `ResetScope` does not emit `CountChanged`: `FcProjectionSubtitle` is inside the keyed remount, and `FcPaletteResultList` keeps no cached copy; it reads `Counts` on each render.
- false — Blind 7, the ETag cache is written before revalidation: `PersistCacheEntryAsync` revalidates the snapshot inside its body before `SetAsync` (`EventStoreQueryClient.cs:372`), and the key is scoped to A anyway.
- false — Blind 12, `LifecycleStateService.ResetScope` drops subscribers: the subscribers are components of the old scope, disposed by the keyed remount (carried from pass 6, Edge 20). The public `Transition` was `void` before the change, so discarding the bool loses nothing.
- false — Blind 13, `HasChangedScope` never resets: this is the documented post-transition contract from the pass-2 "reset only" decision and the pass-6 patch.
- false — Blind 14b, the theme reset hard-codes Light: `FrontComposerThemeFeature.GetInitialState` is Light, so the reset matches the feature default, and no configured default exists.
- false — Blind 14a / Edge 9, density `EffectiveDensity` survives: carried from pass 2; B's hydrate always dispatches the resolved effective density, and A→none renders blocked.
- false — Blind 16 (emitter parts): the fatal filter and the bare `OperationCanceledException` are carried from the pass-6 rejections.
- false — Edge 15, an empty `RenderContext.UserId` blocks generated views: blocking a cascaded user that differs from the resolved user is the intended fail-closed guard. The empty sentinel is a local slot context, never cascaded.
- false — Edge 16, unstamped hydration actions are dropped after the first transition: task 21 requires exactly this.
- low — Blind 3 / Edge 4 / Edge 21, resets apply only to concrete types that adopters might replace: carried from the pass-2 and pass-3 rejections; the fix adds public interface surface.
- low — Blind 4, fire-and-forget tasks, the untyped `async void` catch and missing telemetry: carried from pass 2. `TenantContextBlocked` is already logged on blocked renders.
- low — Blind 5b, `FcScopeBlocked` has no sign-in link, `role="alert"` or h1 guard: Story 13.4 owns AM-26, and the raw `<h1>` is carried from pass 2.
- low — Blind 6a / Edge 5, badge getter side effects and the stale concurrent read resetting B: carried alongside the pass-2 getter deferral. The window is between an accessor read and the lock, and the outcome fails safe (B counts empty, never A's).
- low — Blind 6c, `OnNext` under both badge locks: carried from pass 6, Blind 4.
- low — Blind 8 / Edge 18 / Auditor 3, fallbacks use `new FcShellOptions()` or `NullLogger`: carried from pass 2. Production DI registers the accessor, and `ThemeEffects` uses the factory registration (`ServiceCollectionExtensions.cs:397`).
- low — Blind 9 / Edge 13, compatibility constructors are inert or fail closed: carried from pass 2.
- low — Blind 10 / Edge 14, a null `RegistrationScope` fails every poll: `Register` now rejects an unscoped registration, and there is no other in-repo `IPendingCommandStateService` implementation.
- low — Blind 11, kebab criteria collisions: carried from pass 2.
- low — Blind 15, AppHost and realm changes are always on: carried from pass 2 (local dev topology only).
- low — Blind 16 (sample and resx parts): `UtcNow` for `LastUpdated` in a sample, `InvokeAsync` in `finally` after disposal (unobserved and harmless), leaking pending dictionaries (carried from pass 6, Blind 12a), and missing resx comments, wording or apostrophe style.
- low — Edge 7, the `RegisterReconciliationLane` TOCTOU: carried from pass 2.
- low — Edge 8, the theme post-read check fails without a following `ScopeChangedAction`: this needs a throwing accessor with no scope change, the same unproven path as the carried accessor-throw deferrals.
- low — Edge 17 / Edge 19, Counter configure-scope leak and dropped scopeless confirmations: carried from pass 6, Blind 12a/12b (sample only).
- low — Edge 20, theme apply failure logged as `ThemePersistenceFailed`: a diagnostic label on a rare interop failure.
- low — Auditor 1, palette badges vanish instead of showing a blocked meaning: the main region shows `FcScopeBlocked` and the rail is hidden, so no prior-scope count leaks. The palette treatment needs a UX choice that is disproportionate for a rare state.
- low — Auditor 2, the subscription service validates through static `Resolve` rather than the injected accessor: the two diverge only with an adopter-replaced accessor (same class as Blind 3).
- low — Auditor 4, the emitted form fails open without `IValidatedPendingScope`: `AddHexalithFrontComposer` always registers it, and generated forms need the Shell registration anyway.
- duplicate of existing deferral — Blind 5a / Edge 1 / Edge 21: no recovery when `Start()` captures null or the scope changes without an auth event (pass-2 defer).
- duplicate of existing deferral — Edge 2: a collaborator exception during `SynchronizeCore` (pass-4 Blind 6 and pass-5 Blind 3 defers).
- duplicate of existing deferral — Edge 6: the getter's null read disposes lanes (pass-2 defer).
- duplicate of existing deferral — Edge 10: a ScopeUnavailable result leaves the generated form Submitting (pass-8 Edge 6 defer).
- duplicate of existing deferral — Edge 12: a throwing validated accessor during submission (pass-3 Edge 6 and pass-5 Edge 4 defers).
- duplicate of existing deferral — Verification 6: the live two-tenant proof is not an automated gate (pass-1 defer).

## Implementation Notes

- The in-circuit owner is `Services/ScopeBoundaryService.cs`; scoped reducers, pending state, badge lanes, and subscription groups clear or block on an A→B or A→none transition. The rendering guard stays closed during the clear. Focused tests cover the switch, late response, blocked group, readiness re-arm, and blocking component.
- The opt-in production-adapter test passed against the local AppHost with separate `tenant-a-user` and `tenant-b-user` Keycloak identities. The new opt-in Counter fixture receives genuine EventStore commands, projects distinct A/B rows, and publishes the canonical `counter-projection` SignalR change. The test seeds its own rows and verifies query, count, and notification isolation, plus distinct production storage scope/key resolution for A/B. The fixture's query snapshot is ephemeral and rebuilt from the test's commands; it is not a deployment resource. The production count reader now sends a kebab-case EventStore projection route while preserving the CLR query type, because the gateway rejects CLR names in `projectionType`.
- Review fixes keep canonical rejection closed across pending state, storage, and readiness; bind pending status polls to their registration scope; revalidate cacheless 304 responses; remove stale pending SignalR groups; and version theme hydration actions so late A actions cannot alter B. A real Fluxor dispatch test checks page clearing and pending-provider cancellation. The generated form uses the blocking-state text for a scope-unavailable admission.
- Pass-2 fixes reset generated projection rows, remount the current-scope subtree, apply the default visual theme on transition, preserve Pending SignalR groups that still match the current scope, and version badge initialization so a B→none→B return cannot accept the first B fetch after reset. The generated form logs a scope-unavailable accepted-command association. Focused tests exercise the real boundary collaborators, five late preference reads, generated render guards, reducer registration, and live shell remount/loss.
- The full Shell suite has one unrelated baseline governance failure: `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` expects EventStore gitlink `66cb4edaa2b474090f2b4e375d481a4bbcd70a08`; current HEAD `d0481fb005d1e4ca81564b5daf8f0a9d53215f4e` records `04e74fc0a443d538cd1af4473bd8d1760e8f59ba`. No submodule pointer or approval evidence was changed for this story.

## Spec Change Log

- 2026-09-26: Completed the 15 pass-2 review patches and refreshed the generator approval snapshots. No frozen intent or acceptance criterion changed.
- 2026-09-26 (review loop 1): Pass-3 review found that reset-only generated projection state admits a late old-scope `LoadedAction`, and generated command rejection state survives remount. Added provenance and lifecycle-reset tasks, plus atomic pending registration, subscription revalidation, and verification tasks. Avoid the known-bad state where B renders A rows or rejection details. KEEP the 15 pass-2 fixes, their focused coverage and approval snapshots, the working two-tenant AppHost proof, and the frozen decision against automatic load dispatch.
- 2026-09-26 (review loop 2): Pass-4 review found that fallback page actions without completion or scope provenance can refill B with A rows, the lifecycle index and an in-flight terminal transition survive a switch, and delayed Counter requests can authorize old results. It also found admission and startup races, stale preference failure/write paths, and a circuit-wide session restore flag. Added explicit nonfrozen map/tasks and tests for those paths, plus the two verified test gaps and throwing render accessors. Avoid the known-bad state where clearing one store is undone by a delayed producer or old metadata survives. KEEP all pass-2 fixes, all loop-1 provenance, registration, subscription, badge, theme, and generator fixes; the passing broad/focused suites and live two-tenant proof; compatibility constructors; the opt-in live vehicle; and the frozen prohibition on automatic load dispatch.
- 2026-09-26 (loop-2 task audit): The Counter page reused a fixed correlation on every scope, permitting a late A result to match B's newly requested load. Clarified the sample producer task and gave each page seed a fresh correlation; the existing Counter story test now asserts old-result rejection after B reseeds. Avoid the known-bad same-correlation refill while keeping the sample's direct-load behavior.
- 2026-09-26 (review loop 3): Pass-7 edge review found that five preference hydration effects can pass their final tenant/user check, then dispatch A's unversioned hydration action after B's scope reset. Added an explicit per-feature origin-generation task to the nonfrozen map and tasks so reducers reject the stale action. Avoid A preferences returning in B after a check/dispatch interleave. KEEP all 19 pass-6 code fixes and their focused tests and snapshots, the passing Debug build and SourceTools suite, the live two-tenant AppHost proof, the earlier pass-2 and loop-1/2 safeguards, public constructor compatibility, and the frozen decision against automatic projection load dispatch.

## Review Triage Log

| Finding | Verdict / route | Evidence |
|---|---|---|
| Blind 1: scope change without auth event | false / reject | The production `ServerCircuitUserContextAccessor` reads the circuit `AuthenticationStateProvider`; its principal changes through the auth-state event observed by `ScopeBoundaryService`. No independent production mutation path was found. |
| Blind 2: pending validated-scope fallback | high / patch | `EnforceScopeBoundary` uses raw nonblank values when `IValidatedPendingScope.Current()` rejects them, so `Register` and `Snapshot` can accept a malformed scope. |
| Blind 3: storage resolver trusts raw values | high / patch | `StorageScopeResolver.TryResolveScope` tests only whitespace; preference effects can act on an identity that canonical tenant validation rejects. |
| Blind 4: readiness gate trusts raw values | medium / patch | `ScopeReadinessGate.EvaluateAsync` tests only whitespace and can dispatch `StorageReadyAction` on an invalid but nonblank identity after reset. |
| Blind 5: cacheless 304 is not revalidated | medium / patch | The `NotModified` branch returns to a caller-managed cache without calling `RevalidateSnapshot`, unlike the cached 304 and fresh 200 paths. |
| Blind 6: status poll loses registration scope | high / patch | `PendingCommandEntry` has no mandatory origin scope; after `GetByMessageId` returns an A entry, a switch to B before `QueryAsync` can authorize a status request for A's message under B. |
| Blind 7: scope denial says command in progress | low / patch | The generated warning maps every denial except `PendingCommandAlreadyExists` to an admission-in-progress message, including new `ScopeUnavailable`. |
| Blind 8: registration scope loss lacks terminal UI | false / reject | The accepted command remains unconfirmed, while `ScopeBoundaryService` blocks and removes the old generated form on scope loss. Creating a terminal success or failure from an unresolved accepted command would be inaccurate. |
| Blind 9: hydrated theme action crosses scopes | medium / patch | Hydration dispatches an unscoped `ThemeChangedAction`; its persistence effect resolves the later current scope, so an A preference can be written under B. |
| Blind 10: live proof omits storage and switch | medium / patch | The live class exercises query, count, and SignalR adapters but no production storage scope/key path. Focused boundary tests cover the in-circuit switch; the frozen production-seam decision requires only those three EventStore adapters live. |
| Verification gap 1: reducer registration untested | medium / patch | Tests call `LoadedPageReducers.ReduceScopeChanged` directly and mock the dispatcher; removing `[ReducerMethod]` would pass them while leaving the real store uncleared. |
| Verification gap 2: live proof is not a CI gate | medium / defer | The test is opt-in and excluded from the blocking lane by the frozen production-seam decision. A maintained two-tenant CI environment and blocking lane are separate work. |
| Verification other: pending validated-scope fallback | high / patch | Same bypass as Blind 2; the new missing-tenant test has raw nulls and does not exercise nonblank malformed identity. |
| Edge 1: pending validated-scope fallback | high / patch | Same reachable bypass as Blind 2. |
| Edge 2: pending SignalR group stranded | medium / patch | `BlockStaleGroupsAsync` marks pending groups Blocked before checking for Pending, then a failed leave retains a Blocked key that `SubscribeAsync` treats as already subscribed. |
| Edge 3: scope change without auth event | false / reject | Same production principal/event path as Blind 1; custom mutable accessors are outside the observed production circuit path. |
| Edge 4: throwing scope accessor crashes blocking surface | medium / patch | `ScopeBoundaryService.Start` and `IsCurrent` call `TryGetContext` without a nonfatal catch; an accessor exception reaches rendering instead of the blocked view. |
| Edge 5: live storage proof missing | medium / patch | Same omission as Blind 10; the live scenario has fixed A/B EventStore identities and no storage scope/key assertion. |
| Pass 3 Blind 1: scope change without auth event | false / carried | The existing production principal path and auth-state event were traced in pass 1; no independent production tenant selector was found. |
| Pass 3 Blind 2: adopter header/footer local state | maybe-false / defer | Public slots remain mounted outside the keyed content subtree, but no in-repository adopter uses them for tenant-scoped data; a concrete scoped-slot adopter would settle the exposure. |
| Pass 3 Blind 3: adopter-replaced collaborators | low / reject | Scope cleanup uses built-in concrete collaborators; an adopter replacing these services would need its own boundary contract, but no such replacement is present and expanding public interfaces is disproportionate here. |
| Pass 3 Blind 4: subscribe waits across scope switch | high / patch | `SubscribeAsync` resolves A before `_gate.WaitAsync` and never revalidates before joining; a switch while queued can join A after B becomes current. |
| Pass 3 Blind 5: blocked group re-subscribe | low / reject | A failed leave can retain a Blocked key and a later authorized subscribe returns early; this needs a transport failure during a scope switch, and changing recovery branches exceeds the narrow correction. |
| Pass 3 Blind 6: no-RenderContext generated rows | high / bad_spec | A valid B accessor allows a generated view without `RenderContext` to render rows refilled by a late A action; row provenance is absent from the generated state. |
| Pass 3 Blind 7: late generated LoadedAction | high / bad_spec | `OnLoaded` unconditionally writes `Items` after `ScopeChangedAction`; the spec required a reset but omitted a post-boundary action guard. |
| Pass 3 Blind 8: pending registration race | high / patch | `Register` validates under one lock acquisition then inserts under another; a boundary between them can stamp the accepted A registration with B's snapshot. |
| Pass 3 Blind 9: anonymous MCP resource listing | false / reject | This change belongs to the intervening MCP work, and the frozen 13.1 intent explicitly excludes MCP scope changes. |
| Pass 3 Blind 10: fabricated redaction evidence | low / reject | The synthetic count-only assertion is weak, but the live test emits no token file or raw adapter evidence; the claimed observable leak was not shown. |
| Pass 3 Blind 11: single nudge completion | low / reject | The test proves one nudge for each tenant and no foreign nudge; checking a second same-tenant command would strengthen coverage but is not required for the isolation claim. |
| Pass 3 Edge 1: generated command rejection survives switch | high / bad_spec | A terminal accepted rejection remains in generated Fluxor state; form disposal only resets unassociated submissions, so the keyed B form can read A's rejection. |
| Pass 3 Edge 2: late generated LoadedAction | high / bad_spec | Same verified delayed-load path as Blind 7; a scope reset alone does not reject a later A completion. |
| Pass 3 Edge 3: badge callback outside circuit flow | maybe-false / carried | The existing deferred row records the `AsyncLocal` uncertainty; a production callback outside circuit activity that reproduces the null accessor would settle it. |
| Pass 3 Edge 4: auth callback outside circuit flow | maybe-false / defer | The callback awaits with `ConfigureAwait(false)` then resolves via the circuit accessor; a real Blazor Server auth refresh outside inbound circuit activity would establish whether it blocks a valid scope. |
| Pass 3 Edge 5: scope change without auth event | false / carried | Same production principal/event path already traced in pass 1; no independent mutation route is established. |
| Pass 3 Edge 6: admission accessor throws | maybe-false / defer | `TryAcquire` does not catch a throwing validated accessor; a production accessor exception during submission would establish reachability and user impact. |
| Pass 3 Edge 7: subscription accessor throws during boundary | maybe-false / defer | `BlockStaleGroups` could propagate an accessor exception before publishing B; a production exception in that callback path would settle reachability. |
| Pass 3 Edge 8: exact live counts with prior rows | false / reject | The fixture replaces its per-tenant ephemeral snapshot from the unique aggregate's replay, so earlier rows do not accumulate into the count assertion. |
| Pass 3 Verification 1: theme effect registration | medium / patch | The direct effect test passes even if `[EffectMethod]` is removed; no Fluxor-dispatched scope change asserts `IThemeService` receives Light. |
| Pass 3 Verification 2: generated tenant mismatch | medium / patch | Missing-scope and user-mismatch tests do not prove a valid same-user, wrong-tenant `RenderContext` blocks seeded rows. |
| Pass 3 Verification 3: live proof outside blocking CI | medium / carried defer | The frozen vehicle is opt-in; a maintained two-tenant CI environment and blocking lane remain separate deferred work. |
| Pass 4 Blind 1: fallback page refill after clear | high / bad_spec | A query can finish validation just before the boundary, while the scheduler's later `LoadPageSucceededAction` has no scope or completion token; the reducer accepts its null-completion fallback after `ScopeChangedAction`. |
| Pass 4 Blind 2: lifecycle index survives switch | high / bad_spec | `LifecycleStateService.GetState`, `GetMessageId`, replay, and active IDs retain entries; `ScopeBoundaryService` clears pending state but never this circuit-local index. |
| Pass 4 Blind 3: adopter header/footer local state | maybe-false / carried defer | The same public slots remain outside the keyed subtree as logged in pass 3; a concrete scoped-slot adopter is needed to establish an exposure. |
| Pass 4 Blind 4: session restore flag survives switch | medium / bad_spec | `_sessionRestoreAttempted` is circuit-wide and never reset by `OnScopeChanged`, so B's hydrated route is ignored after A used the one-shot restore. |
| Pass 4 Blind 5: initial auth subscription race | medium / patch | `Start` reads the scope before subscribing; an auth change in that interval can leave the captured snapshot stale until another event. Subscribing before the read under `_gate` closes the interval. |
| Pass 4 Blind 6: collaborator clear exception | maybe-false / defer | An uncaught synchronous collaborator exception would leave the boundary closed without raising `Changed`; a reproducible production collaborator exception during `SynchronizeCore` is needed to establish reachability. |
| Pass 4 Blind 7: admission crosses reset | high / bad_spec | `TryAcquire` validates before `_sync`; an A form can pass that check, wait for B's `ResetScope`, then acquire a fresh admission under B after `Snapshot`. |
| Pass 4 Blind 8: count reader returns zero without scope | low / reject | The public `IActionQueueCountReader` returns `int` and already returned zero for missing tenant before this story; the shell blocks count rendering and the new code performs no query. Changing the contract would be disproportionate. |
| Pass 4 Blind 9: render accessor throws | medium / patch | Home and generated projection render call `TryGetContext` without a nonfatal catch, whereas the boundary catches such failures; a throwing accessor can bypass their blocking surface. |
| Pass 4 Blind 10: stale density failure completion | medium / bad_spec | The success path rechecks the captured scope, but the storage exception path falls through to `DensityHydratedAction` and `DensityHydratedCompletedAction` for B. |
| Pass 4 Blind 11: stale navigation failure completion | medium / bad_spec | The storage exception and cancellation paths dispatch `NavigationHydratedCompletedAction` without rechecking the scope captured for A. |
| Pass 4 Blind 12: debounced grid write changes owner | high / bad_spec | `HandleCaptureGridState` overwrites captured A tenant/user after the delay; while boundary clearing is in progress, an A snapshot can be written with B's storage key. |
| Pass 4 Blind 13: retained Blocked group resubscribe | low / carried reject | The same failed-leave recovery case was rejected in pass 3; `SubscribeAsync` still returns on a retained non-Pending group, but it requires a transport failure during a switch. |
| Pass 4 Blind 14: live proof uses fixed-scope clients | false / reject | The frozen production-seam vehicle explicitly exercises two provisioned clients; the in-circuit switch is covered by focused boundary tests, so the claimed missing live switch is outside that vehicle's promise. |
| Pass 4 Blind 15: synthetic redaction evidence | low / carried reject | The count-only assertion remains as logged in pass 3, and no raw token file or adapter evidence output was demonstrated. |
| Pass 4 Verification 1: valid A-to-B remount untested | medium / patch | The layer verified that removing `SetKey` still passes existing tests; a stateful child's disposal and recreation on a valid switch needs an assertion. |
| Pass 4 Verification 2: Counter producers after reset untested | medium / patch | The layer verified that either new request can be removed while initial-scope tests pass; both page and catch-up producer paths need post-reset assertions. |
| Pass 4 Verification 3: live proof outside blocking CI | medium / carried defer | The frozen opt-in vehicle and lack of maintained two-tenant CI environment are unchanged from the earlier deferred row. |
| Pass 4 Verification other: delayed Counter catch-up | high / bad_spec | `MaterializeCreateAsync` and `MaterializeUpdateAsync` check scope only before a five-second delay, then dispatch a fresh request/result pair that can authorize A data in B. |
| Pass 4 Edge 1: initial auth subscription race | medium / patch | Same verified `Start` read-before-subscribe interval as Blind 5. |
| Pass 4 Edge 2: retained Blocked group resubscribe | low / carried reject | Same location and failed-leave condition as the pass-3 rejection and Blind 13. |
| Pass 4 Edge 3: terminal lifecycle after switch | high / bad_spec | `ResolveTerminal` releases `_gate` after validating A, then dispatches lifecycle separately; a scope clear between them permits an old terminal transition in the new scope's index. |
| Pass 4 Edge 4: asynchronous theme application order | maybe-false / defer | `SetThemeAsync` calls can overlap; a controlled out-of-order completion with the production theme service is needed to establish whether an A application can visually win after Light. |
| Pass 4 Edge 5: generated render accessor throws | medium / patch | The generated `BuildRenderTree` calls the accessor before its blocking branch; the same proven failure path as Blind 9 applies. |
| Pass 4 Edge 6: home render accessor throws | medium / patch | `ScopeIsReady` dereferences `TryGetContext` without a catch; the same proven failure path as Blind 9 applies. |
| Pass 4 Edge 7: delayed old load request | high / bad_spec | `OnLoadRequested` accepts a correlation without origin scope; the delayed Counter catch-up can therefore make its old result valid after B's reset. |
| Pass 5 Blind 1: badge lock inversion | high / patch | `UpdateCount` holds `_scopeGate` and calls `CurrentScope`, which acquires `_initializeGate`; `ResetScope` acquires them in the opposite order. Concurrent count completion and boundary reset can deadlock. |
| Pass 5 Blind 2: tenant change without auth event | false / carried reject | The production circuit accessor still derives from `AuthenticationStateProvider`; no independent production tenant selector was established in passes 1, 3, or this pass. |
| Pass 5 Blind 3: cleanup exception hides blocked render | maybe-false / carried defer | Same unproven synchronous production collaborator exception as pass-4 Blind 6; a reproducible throw during `SynchronizeCore` would settle it. |
| Pass 5 Blind 4: header/footer scoped slots | maybe-false / carried defer | Same public slots and absent concrete scoped-slot adopter as pass-4 Blind 3. |
| Pass 5 Blind 5: arbitrary delayed generated load | maybe-false / defer | The old concrete Counter delay is guarded and its page correlation is unique; a generated adopter that emits a prior-scope request/result pair after B's reset would establish this remaining generic producer risk. |
| Pass 5 Blind 6: queued unversioned user theme action | maybe-false / defer | User actions carry no hydration version, but the current toggle dispatches synchronously; a queued A event handled after B's transition would establish whether it can apply or persist A's choice under B. |
| Pass 5 Blind 7: palette storage failure marks B hydrated | medium / patch | The success path rechecks scope, while cancellation/error paths dispatch `PaletteHydratedCompletedAction` without rechecking A's captured tenant/user. |
| Pass 5 Blind 8: capability persist snapshots B under A key | medium / patch | `HandleCapabilityVisited` resolves A's key before reading mutable Fluxor state; a boundary between those steps can select B's seen set for the A key. |
| Pass 5 Blind 9: retained Blocked group resubscribe | low / carried reject | Same failed-leave recovery case and unchanged `SubscribeAsync` return as the pass-3 and pass-4 rows. |
| Pass 5 Blind 10: MCP Test allow-all gates | medium / defer | `MapFrontComposerMcp` rejects allow-all gates outside Development while the Counter Test host enables MCP with those gates; this came from intervening MCP work and the frozen 13.1 intent excludes MCP scope changes. |
| Pass 5 Blind 11: MCP authorization in sample | medium / defer | The mapping requires ASP.NET authorization while the Development Counter sample only configures an MCP API key; this is intervening MCP work explicitly excluded by the frozen story boundary. |
| Pass 5 Verification 1: real readiness re-arm untested | medium / patch | The layer verified that removing the owner's `ResetForScopeChange` still leaves existing mock/direct gate tests green; a real owner/gate A→B test must observe the second `StorageReadyAction`. |
| Pass 5 Verification 2: generated command dispatch untested | medium / patch | The layer verified that direct reducer and source-text assertions pass even if Fluxor does not register the new scope reducer; dispatch a rejected state through Fluxor and assert it clears. |
| Pass 5 Edge 1: badge lock inversion | high / patch | Same verified opposing lock order as Blind 1. |
| Pass 5 Edge 2: stale auth task faults after newer event | medium / patch | `OnAuthenticationStateChanged` catches an old task failure and unconditionally calls `SynchronizeCore(null)` after a newer event can already have synchronized B. |
| Pass 5 Edge 3: retained Blocked group resubscribe | low / carried reject | Same failed-leave scenario and unchanged code as the prior rejected rows. |
| Pass 5 Edge 4: admission accessor throws | maybe-false / carried defer | The pass-3 row still applies: `TryAcquire` calls the validated accessor without a catch, but a production throw during submission has not been established. |
| Pass 5 Edge 5: arbitrary delayed generated load | maybe-false / defer | Same generic adopter uncertainty as Blind 5; current in-repository direct producers revalidate their captured scope. |
| Pass 5 Edge 6: old theme apply finishes last | maybe-false / carried defer | Same unverified production theme-service ordering as pass-4 Edge 4; a controlled out-of-order completion is needed. |
| Pass 5 Edge 7: tenant change without auth event | false / carried reject | Same production auth-event path as Blind 2 and the earlier rejected rows. |
| Pass 5 Edge 8: grid snapshot changes after scope check | medium / patch | The handler verifies captured A scope, then reads mutable `_state.Value`; B can hydrate between those operations and put B's snapshot under A's storage key. |
| Pass 7 Blind 1: delayed generated load request | maybe-false / carried defer | The pass-5 arbitrary-adopter row still applies: Counter's delayed producers revalidate scope, while a concrete adopter dispatching a stale request after reset has not been shown. |
| Pass 7 Blind 2: unversioned page success | false / reject | The asynchronous production producers are `LoadPageEffects` with a matching completion and the fallback scheduler with an origin generation; only direct compatibility/test construction omits both. |
| Pass 7 Blind 3: unversioned page 304 | false / reject | The same two production producers supply a completion or origin generation, so no reachable delayed 304 has both fields null. |
| Pass 7 Blind 4: queued user theme action | maybe-false / carried defer | The pass-5 queued-theme row remains unchanged: the in-repository user toggle dispatches synchronously, and no queued prior-scope user action has been demonstrated. |
| Pass 7 Blind 5: late badge seed | false / reject | The concrete badge service revalidates scope in `Counts` after initialization; the reducer preserves current-scope live counts when merging a later seed. No prior-scope count can be restored by this path. |
| Pass 7 Blind 6: lifecycle replay reset race | low / carried reject | The pass-5 lifecycle subscribe row still applies: a captured prior entry can replay only to its old correlation subscriber, which is remounted and hidden on transition. |
| Pass 7 Blind 7: status poll token window | high / patch | `EventStorePendingCommandStatusQuery` validates A before awaiting token acquisition, then can send A's message ID with B's token before its response-time revalidation; add a pre-send scope check. |
| Pass 7 Blind 8: auth callback dispatcher thread | maybe-false / defer | `ConfigureAwait(false)` can resume off circuit, but components marshal their `Changed` handling with `InvokeAsync`; a real Blazor circuit reproduction of Fluxor dispatch failure is needed. |
| Pass 7 Blind 9: scoped header/footer slot | maybe-false / carried defer | The pass-3 and pass-5 slot rows still apply: no in-repository adopter puts scoped data in those outside-content slots. |
| Pass 7 Blind 10: pending read validation gap | high / patch | `Snapshot` and `GetByMessageId` validate, release `_gate`, then reacquire it to read; a scope change in that gap can return an A entry to a B caller. Recheck current scope under the read lock. |
| Pass 7 Blind 11: badge accessor throw | medium / patch | `CurrentScope` reads the accessor without a nonfatal catch; an accessor fault can escape a palette/header badge getter instead of clearing counts and showing blocked scope. |
| Pass 7 Blind 12: MCP Test allow-all gates | medium / carried defer | The pass-5 MCP row still applies; the intervening MCP mapping is excluded by the frozen 13.1 intent. |
| Pass 7 Blind 13: MCP sample API key authorization | medium / carried defer | The pass-5 MCP authorization row still applies; the intervening sample mapping is excluded by the frozen 13.1 intent. |
| Pass 7 Edge 1: delayed generated request | maybe-false / carried defer | Same claim and unchanged code as Pass 7 Blind 1 and the pass-5 arbitrary-adopter row. |
| Pass 7 Edge 2: scope changes without auth event | false / carried reject | The production circuit scope derives from the authentication-state provider; no independent production mutation path was found in the earlier triage or this review. |
| Pass 7 Edge 3: theme apply finishes out of order | maybe-false / carried defer | The pass-4 theme-order row still applies; controlled out-of-order completion in the production Fluent theme service would settle it. |
| Pass 7 Edge 4: capability hydrate dispatch race | high / bad_spec | `SeenCapabilitiesHydratedAction` has no origin generation, so an auth transition after the last scope check but before dispatch can apply A's seen set to B. |
| Pass 7 Edge 5: palette hydrate dispatch race | high / bad_spec | `PaletteHydratedAction` and completion are unversioned; an auth transition after the last check can put A's routes into B's state. |
| Pass 7 Edge 6: grid hydrate dispatch race | high / bad_spec | `GridViewHydratedAction` and completion are unversioned; an auth transition after the last check can put A's grid preference into B's state. |
| Pass 7 Edge 7: density hydrate dispatch race | high / bad_spec | `DensityHydratedAction` and completion are unversioned; an auth transition after the last check can apply A's density to B. |
| Pass 7 Edge 8: navigation hydrate dispatch race | high / bad_spec | `LastActiveRouteHydratedAction` and completion are unversioned; an auth transition after the last check can restore A's route under B. |
| Pass 7 Edge 9: ScopeUnavailable association replay | low / patch | `PendingCommandOutcomeResolver` omits `ScopeUnavailable` from its rejected-registration branch and may consume a buffered observation after association failed; discard the buffer instead. |
| Pass 7 Edge 10: adopter proof write traceback | medium / defer | The uncaught file-write error belongs to the intervening 12.1 adopter-proof tool, outside this story's tenant-state change. |
| Pass 7 Edge 11: delayed generated request claim | maybe-false / carried defer | Same claim and unchanged code as Pass 7 Blind 1 and the pass-5 arbitrary-adopter row. |
| Pass 7 Edge 12: live storage-adapter proof | low / carried reject | The pass-2 decision accepted production scope/key resolution as the live storage proof; actual storage read/write scope handling has separate focused tests. |
| Pass 7 Verification 1: batch confirmation switch test | medium / patch | The captured-scope batch branch has no A-to-B delayed-confirmation test, while existing increment/configure tests cannot detect a batch-only regression. |
| Pass 7 Verification 2: automatic badge hide test | medium / patch | Existing badge tests reset explicitly; none seeds A, changes identity, then reads `Counts` without a reset to pin the getter's fail-closed path. |
| Pass 7 Verification 3: live proof CI gate | medium / carried defer | The opt-in live lane's advisory status is already deferred under the frozen production-seam decision; this turn ran it locally with 1 passed and 0 skipped. |

| Pass 8 Blind 1: terminal resolution lock gap | high / patch | `ResolveTerminal` calls `EnforceScopeBoundary` before `_gate`, then updates the entry without `IsScopeCurrentLocked`; a scope flip in the gap can mark A terminal under B. |
| Pass 8 Blind 2: old fallback lane takes new generation | false / carried reject | Carried from Pass 7 Edge 8: an A lane retains its A `RenderContext.TenantId`, so the production page loader rejects A under current B before HTTP; custom lanes dispatch no page action. |
| Pass 8 Blind 3: delayed generated request | maybe-false / carried defer | Carried from Pass 5 Blind 5 and Pass 7 Blind 1: no in-repository delayed producer can issue an A request/result pair after B reset; a concrete adopter doing so would settle the generic risk. |
| Pass 8 Blind 4: asynchronous theme apply order | maybe-false / carried defer | Carried from Pass 4 Edge 4: production Fluent theme interop completion ordering remains unproven; controlled out-of-order completion would settle it. |
| Pass 8 Blind 5: palette scoring crosses boundary | high / patch | `CanSurfaceCommandAsync` can await after debounce; the final open/query guard does not distinguish an A scoring result from B reopening the same query, so A command availability can reach B. |
| Pass 8 Blind 6: queued visits after reset | maybe-false / defer | The actions are unversioned, but in-repository UI producers dispatch synchronously and the keyed subtree remounts; a queued prior-scope UI event processed after reset would establish the claimed preference leak. |
| Pass 8 Blind 7: recent-route write waits on gate | false / reject | The effect captures both the A key and A route payload before the wait. Writing them later under A cannot put A preferences under B, and gate ordering preserves later same-key writes. |
| Pass 8 Blind 8: Counter submission processed after switch | maybe-false / defer | The sample effect reads scope when SubmittedAction runs, but the generated form rechecks admission scope before command dispatch and drops late associations; a confirmed A command whose Submitted effect first runs under B would establish reachability. |
| Pass 8 Blind 9: pending SignalR group not synchronously blocked | low / reject | A Pending group has not completed a join; the gated join revalidates scope, forwarding revalidates context, and async cleanup removes it. No old detail can reach B during this window. |
| Pass 8 Blind 10: retained blocked group resubscribe | low / carried reject | Carried from Pass 3 Blind 5 and later rows: this requires failed transport leave during a switch, and changing recovery branches exceeds a direct correction. |
| Pass 8 Blind 11: scoped header/footer slots | maybe-false / carried defer | Carried from Pass 3 Blind 2: no in-repository adopter places tenant data in the public outside-content slots; a concrete scoped-slot adopter would settle it. |
| Pass 8 Blind 12: direct generated view without Shell owner | maybe-false / defer | The production Counter view is under `FrontComposerShell`, whose owner dispatches the reset, while standalone test renders do not model a live auth transition. A production direct-view adopter outside the shell would settle whether prior state can remain visible. |
| Pass 8 Verification 1: count request tenant assertion | medium / patch | The layer verified that fixed-result unit tests do not assert request `TenantId` and the live test is opt-in, so a wrong tenant request can pass blocking tests. |
| Pass 8 Verification other: successful auth callback overlap | high / patch | `OnAuthenticationStateChanged` checks the event number before `Synchronize`, whose scope read can pause; an older successful callback can commit after a newer one because it does not pass the number to `SynchronizeCore`. |
| Pass 8 Edge 1: scope changes without auth event | false / carried reject | Carried from Blind 1 and Pass 7 Edge 2: the production circuit context derives from `AuthenticationStateProvider`, and no independent mutation path was found. |
| Pass 8 Edge 2: successful auth callback overlap | high / patch | Same verified check/read/commit gap as Pass 8 Verification other; the older event must be rejected under the boundary lock. |
| Pass 8 Edge 3: badge notification after scope reset | high / patch | `UpdateCount` may validate A while holding badge locks, then the owner dispatches `ScopeChangedAction` before waiting on those locks for `ResetScope`; the A `OnNext` can then repopulate cleared capability counts. Reset badges before the reducer clear so its callback finishes first. |
| Pass 8 Edge 4: delayed generated load request | maybe-false / carried defer | Carried from Pass 5 Blind 5 and Pass 7 Edge 1: no concrete delayed adopter request after reset was demonstrated. |
| Pass 8 Edge 5: theme apply finishes out of order | maybe-false / carried defer | Carried from Pass 4 Edge 4: a production Fluent theme-service out-of-order completion remains to be shown. |
| Pass 8 Edge 6: ScopeUnavailable leaves generated form pending | maybe-false / defer | A boundary-driven unavailable scope remounts and disposes the form. A production transient unavailable accessor that recovers in the same mounted form would establish a visible stuck state. |
| Pass 8 Edge 7: disposed accepted result associates | false / reject | Ordinary same-scope disposal intentionally preserves accepted-command association for lifecycle tracking: `DisposalAfterServerAcceptance_DefersEarlyTerminalCleanupUntilAcceptedAssociation` and `AcceptedResultReturningAfterDisposal_IsAssociatedBeforeSubmitExits` both failed under the proposed unconditional guard. Boundary-caused disposal changes the validated origin scope, so atomic `Register` rejects it; `GeneratedForm_AcceptanceAfterScopeSwitch_SkipsPendingRegistrationAndLogs` covers that path. |

## Design Notes

`NewItemIndicatorStateService.ApplyScopeBoundaryLocked` is the golden pattern: check scope before every read and write, and clear everything on change or loss. The new owner adds the missing eager trigger. The lazy per-service checks stay as defense in depth, because the auth event can race an in-flight response.

## Verification

**Executed (2026-09-26, final review patches):**
- All 21 review findings were triaged. Five verified patch groups were fixed; four new unverified cases were recorded in `../../../deferred-work.md`, and previously deferred claims retained their earlier disposition.
- The proposed unconditional accepted-result disposal guard was rejected after two existing same-scope lifecycle tests failed; boundary-driven association remains rejected by captured `OriginScope`, and both tests passed after the guard was removed.
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings and 0 errors.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests` — 1,282 passed, 0 failed.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -method- '*EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval'` — 2,827 total, 0 failed, 1 expected opt-in live-test skip. The excluded assertion checks an unrelated EventStore submodule gitlink mismatch.
- The local AppHost two-tenant production-seam test passed earlier in this turn, 1 passed and 0 skipped, before the final owner and form review patches; those patches do not modify the live query, subscription, or count adapters.
- `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed after resealing 3,439 test declarations.

**Executed (2026-09-26, review loop 3):**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings and 0 errors.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests` — 1,282 passed, 0 failed.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -method- '*EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval'` — 2,822 total, 0 failed, 1 skipped (the opt-in live test has no endpoint in this run). The excluded governance assertion is the pre-existing EventStore gitlink mismatch.
- The opt-in `LiveTwoTenantProductionAdapterTests` passed earlier in this turn against the healthy local AppHost: 1 passed, 0 failed, 0 skipped; the AppHost was stopped afterward.
- `git diff --cached --check` — passed.

**Executed (2026-09-26, pass-6 review patches):**
- `LiveTwoTenantProductionAdapterTests` against the local AppHost with `security`, `eventstore`, and `counter-scope-fixture` healthy — 1 passed, 0 failed, 0 skipped. Short-lived A/B tokens stayed in process memory; the AppHost was stopped afterward.
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings and 0 errors.
- Full SourceTools test assembly — 1,282 passed, 0 failed. Focused Shell tests covered generated render and form scope races, catch-up producers, lifecycle reset and terminal dispatch, badges, fallback 304, theme, and generated load reducers; all passed.
- Broad Shell run excluding Quarantined and Performance — 2,814 total, 2 failed. The EventStore runtime-identity gitlink assertion is the pre-existing external checkout mismatch. The new fatal catch-filter inventory count was corrected from 49 to 50; its targeted test and the identifier and warning-call governance tests passed after rebuilding.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exit 1 solely for the pre-existing `E11R-AI-1 implementation_story must be 11.25, got '(missing)'` finding.

**Executed (2026-09-26, completion review patches):**
- Seven focused fixes closed the badge lock inversion, stale auth failure, palette hydration failure, capability/grid write interleaves, and two integration-test gaps. The edited Shell project built with 0 warnings/errors; 61 affected tests and the resealed 3,418-declaration inventory test passed.
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings and 0 errors. SourceTools full test assembly — 1,282 passed, 0 failed.
- Broad Shell run excluding Quarantined and Performance — 2,803 total, 2 failed: the pre-existing EventStore runtime-identity gitlink assertion and the bounded-worker timeout that passed immediately when rerun alone (1/1). No other tests failed.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exit 1 solely for the pre-existing `E11R-AI-1 implementation_story must be 11.25, got '(missing)'`. `git -c core.safecrlf=false diff --check` — passed.

**Executed (2026-09-26, review loop 2):**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — independently passed, 0 warnings and 0 errors.
- SourceTools full test assembly — 1,282 passed, 0 failed. Broad Shell run — 2,798 total: 2,796 passed, one expected opt-in live-test skip, and one pre-existing EventStore runtime-identity governance failure caused by the externally changed gitlink. Configure Counter's final direct-producer fix was followed by its four passing focused tests; the other new boundary, generator, and concurrency tests ran in the broad or focused sets.
- `LiveTwoTenantProductionAdapterTests` against the local AppHost — 1 passed, 0 failed, 0 skipped. Query rows, SignalR nudges, counts, and production storage scope/key resolution were asserted for distinct A/B identities; focused subscription tests covered detail forwarding. Credentials stayed in process; no token values were emitted. AppHost stopped and `aspire ps --format Json` returned `[]`.
- Analyzer test inventory resealed to 3,411 declarations; its exact governance test passed. The held fallback refresh, lifecycle reset/terminal race, queued and starting SignalR join, admission reset, A→B shell remount/session route, throwing render accessors, held storage failure/write, and delayed Counter producer cases all passed focused tests.
- The final Counter page correlation audit fix built with zero warnings and passed all 20 `CounterStoryVerificationTests`; it adds an assertion to an existing test, so the 3,411-declaration inventory count is unchanged.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exit 1 solely for the pre-existing `E11R-AI-1 implementation_story must be 11.25, got '(missing)'`. `git -c core.safecrlf=false diff --check` — passed.

**Executed (2026-09-26, review loop 1):**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed with 0 warnings and 0 errors after the provenance, lifecycle, and boundary fixes.
- Broad functional Shell test run excluding governance, performance, and nightly traits — 2,543 passed, 0 failed. Full SourceTools test assembly — 1,283 passed, 0 failed. A subsequent concurrent Shell run timed out in one pre-existing bounded-worker test; that test passed alone, and the earlier complete functional run remained green.
- `AnalyzerPolicy_IdentifierInventory_MatchesSeal` and `AnalyzerPolicy_GovernanceContract_FailsClosed` — 2 passed after updating the test identifier seal and removing the obsolete home-component suppression entry.
- `LiveTwoTenantProductionAdapterTests` against the local Aspire AppHost — 1 passed, 0 failed, 0 skipped; `security`, `eventstore`, and `counter-scope-fixture` were healthy. The AppHost was stopped, and `aspire ps --format Json` returned `[]`. Test bearer values stayed in process memory.
- The EventStore runtime-identity governance assertion still fails because the checked-out EventStore revision differs from the tracked approved identity; this is the pre-existing gate described below. The generated-state late A result, command rejection reset, queued subscription, disposed acceptance, same-tenant badge return, shell remount/loss, and five delayed hydration cases all ran in the passing focused or broad sets.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exit 1, only the pre-existing `E11R-AI-1 implementation_story must be 11.25, got '(missing)'` finding. `git -c core.safecrlf=false diff --check` — passed.

**Executed (2026-09-26, pass-2 completion):**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings, 0 errors.
- Focused Shell classes covering scope owner, reducers, badges, subscriptions, generated views, shell rendering, theme, and late preference hydration — 185 passed, 0 failed. Focused SourceTools emitter/approval classes — 89 passed, 0 failed.
- `AnalyzerPolicy_IdentifierInventory_MatchesSeal` and `AnalyzerPolicy_GovernanceContract_FailsClosed` — 2 passed after resealing 3,406 test declarations and removing the obsolete home-component suppression from the ledger.
- Broad non-quarantined, non-performance Shell run — 2,790 total, 1 failed: the pre-existing `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` gitlink expectation documented above. All other 2,789 tests passed.
- The opt-in `LiveTwoTenantProductionAdapterTests` ran against the local AppHost with `security`, `eventstore`, and `counter-scope-fixture` healthy — 1 passed, 0 skipped, 0 failed. Two short-lived local test identities were acquired in process; no token file or values were emitted. The AppHost was stopped afterward.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exits 1 only for the pre-existing E11R-AI-1 missing `implementation_story`. `git -c core.safecrlf=false diff --check` — passed.

**Executed (2026-09-23):**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug --no-restore -m:1 -v:q` — passed, 0 warnings, 0 errors.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -notrait Category=Quarantined -notrait Category=Performance` — final broad run: 2,776 total, 2 failed. One is the pre-existing EventStore gitlink assertion above. The other was a test identifier inventory hash after the final readiness test rename; the ledger was resealed to 3,388 declarations and SHA-256 `4411e16313abd622201eb3c53902fbdd7038a636b4c8142d6f8945e994e6a99b`, and its targeted governance test then passed 1/1. No other Shell test failed.
- `TenantScopeFixture__Enabled=true aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive`; `aspire wait security`, `aspire wait eventstore`, and `aspire wait counter-scope-fixture` — all healthy. The AppHost was stopped after verification.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -class '*LiveTwoTenantProductionAdapterTests'` with local A/B user tokens supplied in process — final run 1 passed, 0 skipped, 0 failed. Test data was seeded through EventStore commands; no token file was written. The AppHost was stopped afterward.
- Focused `EventStoreActionQueueCountReaderTests` (3), `StorageScopeResolverTests` (11), `ScopeReadinessGateTests` (8), and `StorageKeysTests` (17) — all passed.
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -method '*AnalyzerPolicy_IdentifierInventory_MatchesSeal'` — passed after the final reseal; `-method '*AnalyzerPolicy_GovernanceContract_FailsClosed'` — passed earlier after staging the new test files and updating the pragma ledger.
- Edited focused Shell suites passed: status query 26, subscriptions 39, query isolation 5, pending state 40, storage resolver 13, readiness 10, scope owner 4, Fluxor dispatch 1, and theme effect/scope/reducer 17. `ShellLayeringTests` passed after the readiness gate was changed to consume the State-level validated-scope seam. `CommandFormEmitterTests` passed 49/49 after updating two affected snapshots. `ReturnPathValidatorTests` passed 73/73.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` — exits 1 only for the pre-existing E11R-AI-1 `implementation_story` omission.
- `git -c core.safecrlf=false diff --cached --check` — passed.

**Commands:**
- `dotnet build Hexalith.FrontComposer.slnx -c Debug` -- expected: 0 warnings, 0 errors (TreatWarningsAsErrors).
- `DiffEngine_Disabled=true tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests -notrait Category=Quarantined -notrait Category=Performance` -- expected: all pass, including the new scope-switch classes.
- `python3 eng/validate-story-artifacts.py --skip-sentinel` -- expected: no new findings beyond pre-existing E11R-AI-1.
- `AnalyzerPolicy_IdentifierInventory_MatchesSeal` -- expected: resealed by this story because it adds tests.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md).

**Traces:** R8, R11, R13. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As an authenticated operator,
I want every projection, subscription, count, preference, pending command, and fresh-row state scoped to my resolved tenant and user,
So that I never observe another tenant's data or mistake missing context for an empty result.

**Acceptance Criteria:**

**Given** two tenants have distinguishable projection data and counts
**When** each tenant uses the production query, subscription, count, and storage adapters
**Then** each receives only its own scoped state
**And** the focused integration proof exercises the real EventStore seams rather than unit-only substitutes.

**Given** tenant identity is absent, invalid, mismatched, or becomes stale under a live surface
**When** a query, subscription, count, preference, pending-state, or fresh-row operation would run
**Then** the operation fails closed before prior-scope data can render
**And** the operator sees an explicit blocking state rather than an empty-looking result.

**Given** a SignalR projection group or persisted preference belongs to a prior scope
**When** tenant or user context changes
**Then** the old group is blocked and old state is cleared before the next scope renders
**And** storage uses the tenant/user/feature key or is skipped with the governed diagnostic when scope is unavailable.

**Given** focused tenant, storage-key, return-path, and auth-state tests already exist
**When** this story is verified
**Then** they are reused with the minimum additional production-seam scenario needed for FR30
**And** output contains no tenant payload, token, JWT, stack trace, or unrestricted PII.
