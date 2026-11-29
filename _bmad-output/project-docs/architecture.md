# Hexalith.FrontComposer — Architecture

> **Source review.** Initial survey on 2026-06-02. Runtime boundaries, dependency selection and package targets checked against FrontComposer `3534155e` on 2026-11-29. [Project overview](./project-overview.md)

## 1. Executive summary

FrontComposer is a **source-generation-driven Blazor framework**. Domain assemblies annotate projections and commands using the UI-independent Contracts kernel. A Roslyn incremental generator turns those declarations into views, forms, Fluxor state, DI registration and an MCP manifest. The Shell renders the generated components. The compatibility HTTP host exposes the manifest to existing consumers, and the local compiler CLI inspects build output or migrates adopter source. Generated schema fingerprints identify drift between producers and consumers.

## 2. Layered structure

```
┌──────────────────────────────────────────────────────────────────────────┐
│ LAYER 0 — Contracts kernel  (net11.0 + netstandard2.0, no UI deps)         │
│   Hexalith.FrontComposer.Contracts                                         │
│   • Attributes ([Projection],[Command],[BoundedContext],[ProjectionRole]…) │
│   • Communication (ICommandService, IQueryService, lifecycle)              │
│   • Registration (IFrontComposerRegistry, DomainManifest)                  │
│   • MCP descriptors (McpManifest, McpCommandDescriptor…)                   │
│   • Schema (SchemaFingerprint, baseline, delta) + FcDiagnosticIds          │
│   Hexalith.FrontComposer.Schema  → SchemaMigrationDeltaAnalyzer            │
│                                                                            │
│ LAYER 0A — Contracts.UI  (target: net11.0, Blazor/Fluent contracts)        │
│   • Typography/FcTypoToken, RenderFragment contexts, KeyboardEventArgs      │
│   • Projection slot/template/view rendering contracts                       │
├──────────────────────────────────────────────────────────────────────────┤
│ LAYER 1 — Producer  (netstandard2.0 analyzer)                              │
│   Hexalith.FrontComposer.SourceTools → FrontComposerGenerator              │
│   Parse (Roslyn → pure IR) → Transform (IR → emit models) → Emit (C#/Razor)│
│   Outputs: per-projection (5 files), per-command (7+page), MCP manifest    │
│   + opt-in drift detection vs a checked-in JSON baseline                   │
├──────────────────────────────────────────────────────────────────────────┤
│ LAYER 2 — Consumers  (net11.0)                                             │
│   Shell  ── Blazor runtime: composes generated views, Fluxor store,        │
│             nav/layout/dialogs, EventStore SignalR/HTTP clients            │
│   Mcp    ── ASP.NET Core MCP server: generated manifest → tools/resources  │
│   Cli    ── frontcomposer tool: inspect + migrate generated output         │
│   Testing── bUnit host + fakes for adopters of the generated components    │
├──────────────────────────────────────────────────────────────────────────┤
│ EXTERNAL (root-declared git submodules under references/)                  │
│   Hexalith.* dependencies are treated as external                          │
└──────────────────────────────────────────────────────────────────────────┘
```

**Package boundaries.** Contracts and Schema target `net11.0` and `netstandard2.0`. SourceTools targets `netstandard2.0` and references only Contracts among FrontComposer projects. Schema references Contracts. Contracts.UI owns the separate Blazor rendering contracts on `net11.0`. Shell references Contracts and Contracts.UI, Testing references Contracts and Shell, and the compatibility MCP host references Contracts and Schema. The local CLI has no project references. These last four packages target `net11.0`. [Project manifests](../../src) · [SDK selection](../../global.json)

## 3. The generation pipeline (Layer 1 detail)

`FrontComposerGenerator : IIncrementalGenerator` (in `src/Hexalith.FrontComposer.SourceTools/FrontComposerGenerator.cs`) registers `ForAttributeWithMetadataName` providers for `[Projection]`, `[Command]`, `[ProjectionTemplate]`, then runs **eight `RegisterSourceOutput` pipelines**:

1. **Parse → pure IR.** `AttributeParser` / `CommandParser` / `ProjectionTemplateMarkerParser` convert Roslyn symbols into Roslyn-free, fully-equatable IR (`DomainModel`, `CommandModel`, `PropertyModel`, `EquatableArray<T>`). *No `ISymbol` may escape this stage* — that is the incremental-cache key invariant.
2. **Diagnostics-as-data.** Parsers emit `DiagnosticInfo` records (not Roslyn `Diagnostic`s); these are converted to real diagnostics only inside `RegisterSourceOutput` where `SourceProductionContext` exists.
3. **Transform → Emit.** One transform + one emitter per artifact type produces:
   - **Per `[Projection]` (5 files):** `{T}.g.razor.cs` view (Loading/Empty/Data dispatched by `ProjectionRole`), `{T}Feature.g.cs`, `{T}Actions.g.cs`, `{T}Reducers.g.cs`, `{T}Registration.g.cs`.
   - **Per `[Command]` (7 non-page files, `.Command` segment, plus optional page):** `CommandForm`, `CommandActions`, `CommandLifecycleFeature`, `CommandRegistration`, `CommandRenderer`, `CommandLastUsedSubscriber`, `CommandLifecycleBridge`, plus `CommandPage` when density is `FullPage`.
   - **Compilation-level:** `FrontComposerMcpManifest.g.cs` (tool/resource manifest with schema fingerprints) and the projection-template manifest.
4. **Density rule (spec-locked):** non-derivable property count ≤1 → `Inline`, 2–4 → `CompactInline`, ≥5 → `FullPage`. Derivable fields (`MessageId`, `CorrelationId`, `TenantId`, `UserId`, timestamps, or `[DerivedFrom]`) are excluded from forms.
5. **Drift detection (opt-in):** when `HfcDriftDetectionEnabled=true`, the current snapshot is compared to a `frontcomposer.*-baseline*.json` `AdditionalText`; structural/metadata drift raises HFC1065/HFC1066. This pipeline deliberately does **not** depend on `CompilationProvider`.

See [api-contracts.md](./api-contracts.md) for the full attribute→output contract and the HFC1001–HFC1070 diagnostic catalog.

## 4. Runtime composition (Shell)

> **FC-NIP remediation amendment (2026-08-12):** the 2026-08-11 Epic 9 retrospective rejected
> composed acceptance. Story 9.3 approved the successor explicit target-identity contract at
> `_bmad-output/contracts/fc-nip-command-target-identity-contract-2026-08-12.md`; Stories 9.4-9.8
> own implementation and composed/live proof of the invariants below.

A consuming app reduces its layout to `<FrontComposerShell>@Body</FrontComposerShell>`. At startup:

- `services.AddHexalithFrontComposerQuickstart()` chains localization, authorization core, shell localization, and `AddHexalithFrontComposer(...)`, registering Fluxor (scanning the Shell assembly for every state slice), `IStorageService` (scoped `LocalStorageService`), `IFrontComposerRegistry` (singleton), `ICommandService` / `ICommandServiceWithLifecycle` / `ICommandServiceWithLifecycleObservations` (backed by `StubCommandService` wrapped in `AuthorizingCommandServiceDecorator`), badge/lifecycle/registry services, and projection slot/template/view-override registries. It does not register `IQueryService`.
- `services.AddHexalithDomain<TMarker>()` reflects each domain assembly for generated `*Registration` types and `[Command]`/`[BoundedContext]` attributes, populating the registry.
- `services.AddHexalithEventStore(...)` swaps the stub command service for `EventStoreCommandClient` (still wrapped by `AuthorizingCommandServiceDecorator`), registers `IQueryService` (`EventStoreQueryClient`) and **SignalR projection subscriptions** (`ProjectionSubscriptionService`), and replaces the default `NullActionQueueCountReader` and `NullPendingCommandStatusQuery` with their EventStore-backed implementations.

These three calls are **order- and presence-validated at startup** (Story 1.1): each entry point appends an immutable `IFrontComposerBootstrapMarker` (`TryAddEnumerable`) and registers an idempotent hosted gate (`FrontComposerBootstrapValidationGate`) that runs `FrontComposerBootstrapValidator` in DI-insertion order. A missing foundational `AddHexalithFrontComposerQuickstart()` or a mis-ordered call throws an `InvalidOperationException` naming the offending call — **failing fast at startup instead of with an opaque `IFrontComposerRegistry` DI error at first render.** `AddHexalithDomain<TMarker>()` is optional (an empty shell is valid). The gate depends only on the singleton markers + a logger, so it stays scope-safe under `ValidateScopes=true` (ADR-030).

`FrontComposerShell` (`src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor`) mounts the Fluxor `StoreInitializer`, skip links, a `FluentLayout` with Header / Navigation / Content / Footer areas, global keyboard shortcuts (`Ctrl+,` settings, `Ctrl+K` palette), and `FluentProviders`. Generated projection pages render to `FluentDataGrid` with filter/expand/status components; generated commands render through `FcAuthorizedCommandRegion`, generated forms, and `FcLifecycleWrapper`, which surfaces Submitting, Acknowledged, Syncing, Confirmed, Rejected, idempotent-confirmed, and NeedsReview paths. Levels 2–4 customization (`ProjectionTemplate`, field-slot, full-view overrides) let external assemblies inject alternate render fragments. The generated body resolution order is deterministic: Level 4 full-view override → Level 2 projection template → generated default body; Level 3 field slots compose only inside whichever body explicitly delegates to the generated field/row/section/default renderers. Level 3 and Level 4 contract mismatches are registry/startup/runtime diagnostics today, while HFC1050-HFC1055 are build-time SourceTools accessibility analyzer warnings for statically inspectable override components. Development-only contract-mismatch panels render only in DEBUG + `IsDevelopment()`. The shell header's right cluster includes a framework-owned **account control** (`FcAccountMenu` — a `FluentAvatar` opening a Sign in / Sign out menu wired to the framework `/authentication/{challenge,sign-out}` endpoints, reading the principal from `AuthenticationStateProvider`), rendered **always** so it survives adopter `HeaderEnd` customization. The navigation hamburger (`FcHamburgerToggle`) is **always visible** and at Desktop toggles `SidebarCollapsed` (full nav ↔ 48px rail) via `SidebarToggledAction` — **superseding the earlier "D9 / no Desktop hamburger" decision (2026-06)**. The framework-owned sidebar (`FrontComposerNavigation`) keeps **at most one active item**: `RecomputeActiveNavHref` normalizes the current URL and registered module/enabled nav-entry hrefs (stripping query and fragment), picks the **longest segment-prefix** match via `LongestNavPrefix` (resolving to `null` when no registered route matches, so no item highlights), and maps an owning nav entry to its module route when present. `IsHrefActive` and `IsContextActive` then emit `aria-current="page"` (or omit it when inactive) on matching rail tiles and flyout items and `data-active="true"` / `"false"` on rail tiles, so container routes do not co-highlight with sub-routes, query-string pages still resolve to their item, and detail pages keep their section ancestor lit. The **server-side security wiring** that powers the account control is **framework-owned** (2026-06): a Blazor Server host calls `AddHexalithFrontComposerServerSecurity(...)` (or the granular `AddHexalithFrontComposerAuthentication` + `AddHexalithFrontComposerServerAuthenticationState` + `AddHexalithFrontComposerTokenRelay`) from `Hexalith.FrontComposer.Shell.Extensions`. These helpers replace the quickstart's fail-closed `NullAuthenticationStateProvider` with `ServerAuthenticationStateProvider`, add cascading authentication state, and register the circuit-safe per-user bearer-token relay (`FrontComposerUserTokenStore` / `FrontComposerGatewayAuthorizationHandler`). Domain modules supply only domain-specific security *configuration* (provider choice, claim mapping, authorization policies, which gateways to authorize) — this generic plumbing must not be duplicated per domain module.

State is managed in Fluxor slices under `src/Hexalith.FrontComposer.Shell/State/` (Theme, Density, Navigation, CommandPalette, ETagCache, PendingCommands, ProjectionConnection, ReconnectionReconciliation, …) following a **single-writer discipline** (ADR-007): each action type has one dispatch source; effects own persistence and JS interop. EventStore-enabled hosts run command-status polling through a scoped `PendingCommandPollingDriver`. `IPendingCommandOutcomeResolver` is the single owner of terminal pending-command application and eligible fresh-row publication; polling, generated callbacks, reconnect reconciliation, and other adapters emit observations through that boundary rather than mutating terminal pending state directly.

Three runtime boundaries affect what an operator sees after a form opens or a request fails.

- A generated form accepts commands constructible with zero arguments, including public constructors with explicit defaults for every parameter. For field defaults, each form renderer resolves its own provider. When reflection can create a parameterless instance, related properties read from that same instance within the form. A later form gets fresh defaults. The provider declines when it cannot create the instance. [Command parser](../../src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs) · [Default value provider](../../src/Hexalith.FrontComposer.Shell/Services/DerivedValues/ConstructorDefaultValueProvider.cs)
- When a framework-cached HTTP 304 refers to unreadable projection data, the query client evicts the affected scoped entry and retries once without its validator. A repeated 304 with no compatible entry fails. Callers that own their ETag cache receive the no-change result directly. [EventStore query client](../../src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs)
- A queued browser write can fail after the caller returns. The scoped storage worker keeps draining later writes and reports a per-call interop failure at a flush boundary. [Browser storage service](../../src/Hexalith.FrontComposer.Shell/Infrastructure/Storage/LocalStorageService.cs)

The combined Tenants and Parties UI resolves Parties administration through the signed-in caller’s Tenants query gateway. It requires one authenticated identity, one active tenant selection (`eventstore:current-tenant`), and current evidence for the same tenant and user. The active tenant must authorize the user as `TenantOwner`. An authentication change during lookup causes the host to discard the old result. The combined host can therefore enforce ownership with its invocation-only Dapr access. [Host registration](../../src/Hexalith.FrontComposer.UI/Program.cs) · [Authorization adapter](../../src/Hexalith.FrontComposer.UI/Services/PartiesAdminAuthorizationService.cs) · [Boundary tests](../../tests/Hexalith.FrontComposer.UI.Tests/PartiesAdminAuthorizationTests.cs)

#### 4.0.1 Shell sublayer declaration

The Shell's internal dependency direction is explicit:

- **Components** is render composition. Blazor components consume Routing derivations, State snapshots/actions, and application Services.
- **Routing** is pure route/label derivation. It has no dependency on Components, State, Services, or Infrastructure. `ProjectionRouteBuilder` owns projection URLs and simple-name labels; `FrontComposerNavigation` retains public delegating compatibility methods only.
- **State** owns Fluxor slices/effects, state contracts, and mutation. `IProjectionFallbackRefreshScheduler`, its lane/result models, `IPendingCommandPollingCoordinator`, state services, and Fluxor state remain here. State may consume Routing and Services but never Components.
- **Infrastructure** owns external adapters and concrete background orchestration. The scoped `PendingCommandPollingDriver`, `ProjectionFallbackPollingDriver`, and `ProjectionFallbackRefreshScheduler` implementations live here and retain their existing start/dispose, reconnect, fallback, nudge, and reconciliation behavior.
- **Infrastructure.Telemetry** is deliberately cross-cutting and may be imported by every sublayer. This is an explicit exception, not evidence of a general Infrastructure dependency.

One non-telemetry legacy edge remains: `State/DataGridNavigation/LoadPageEffects.cs` consumes the exact `Infrastructure.EventStore.ProjectionSchemaMismatchException` seam (via the `Infrastructure.EventStore` namespace import). Its `IProjectionPageLoader` dependency is a same-layer `State.DataGridNavigation` type, not a cross-layer seam. No other State-to-Infrastructure edge is permitted. `ShellLayeringTests` uses Roslyn source analysis to enforce folder/namespace agreement, reject State-to-Components and Routing-outward dependencies with the offending path and edge, pin the three concrete worker locations, and allowlist only telemetry plus that named legacy EventStore seam.

Command submission has an explicit safety boundary. Generated forms validate local input, evaluate
`[RequiresPolicy]` authorization before `BeforeSubmit`, run destructive confirmation or other
`BeforeSubmit` hooks, re-authorize protected commands, then acquire the scoped
`CommandExecutionAdmissionGate` before dispatching lifecycle actions, calling the command service,
or registering pending state. `AuthorizingCommandServiceDecorator` remains the direct-dispatch
backstop for generated and custom callers. FC-CNC v1 blocks later local submits rather than queueing
or batching them. EventStore dispatch retry sits inside `EventStoreCommandClient` after
authorization/tenant resolution and is limited to pre-`202 Accepted` transient failures; it reuses
the same `MessageId` and surfaces retry exhaustion as warning feedback, not as a terminal lifecycle
state.

Fresh-row indicators are not produced from the projection nudge seam. The current nudge carries only
projection type and tenant id, while `FcNewItemIndicator` requires row identity. FC-NIP target metadata
comes from a generated descriptor backed by an explicit command-to-projection declaration. Dynamic
values resolve only through typed `ICommandTargetIdentityProvider<TCommand>`; declared
`SameAsSource` may copy one immutable generated source snapshot, but source-row placement is never an
ambient fallback. Before asynchronous dispatch, the runtime validates exactly one snapshot containing
`ProjectionTypeName`, canonical `ViewKey`, exact `EntityKey`, `ChangeKind`, applicable `PriorStatus` /
`ExpectedStatus`, and framework-stamped `CapturedAt`. The accepted `MessageId` is associated afterward.
Terminal adapters keep `ObservedAt` separate and classify materiality as `Material`, `NoOp`, or
`Unknown`; no-op and unknown evidence fail closed, as do unknown target identity and incomplete status
moves. Visible-row diffs, EventStore `AggregateId`, routes, property-name conventions, projection
nudges, and untyped result payloads are not universal row identity or materiality. Indicator state is
observable and enforces tenant/user scope before reads and renders. Active `(ViewKey, EntityKey)`
entries use atomic first-wins semantics across duplicate and distinct message IDs without replacing
provenance or extending the accepted ten-second expiry.

### 4.1 UI component policy (project-wide governance)

**Every UI page and component across all FrontComposer surfaces** — the framework Shell, the samples,
and the domain consumers (`Hexalith.Tenants.UI`, `Hexalith.EventStore.Admin.UI`) — renders through
**FrontComposer components or Fluent UI Blazor v5**. Raw interactive HTML controls (`<button>`,
`<input>`, `<select>`, `<textarea>`) are **forbidden**: in Fluent UI v5 the design system only styles
its own custom elements (`<fluent-button>`, `<fluent-text-input>`, …), so a native control falls back
to unstyled browser rendering *and* drops the `aria`/`role`/focus affordances Fluent components
guarantee (NFR6). Raw `<a>` navigation links are permitted. (Generalizes ADR-003 from the Tenants-only
rule established by the 2026-06-09/06-16 correct-course passes into a project-wide policy — 2026-06-17.)

The rule is enforced per surface by `…FluentConformanceTests` governance guards
(`[Trait("Category","Governance")]`, blocking lane) that statically scan each surface's `.razor`
sources for raw interactive controls. **Documented carve-outs** — custom-styled, fully-accessible
interactive elements where a Fluent control would cause visual regression — are listed below and
mirrored in each guard's allowlist, so every exception is self-documenting and cannot silently widen:

| Surface | File | Element | Justification |
|---|---|---|---|
| Shell | `Components/Home/FcHomeCard.razor` | full-card link button | framework chrome; `role="link"` + custom keyboard activation; scoped `.fc-home-card-button` CSS; hosts `<h2>` + projection `<ul>` a `FluentButton` cannot contain without regression |
| Counter sample | `Counter.Specimens/FrontComposerTypeSpecimen.razor` | raw-control specimens | the raw controls **are** the a11y/visual specimen fixtures; not a shipped UI page (the guard excludes the `Counter.Specimens` tree entirely) |
| Admin.UI | `Components/ActivityChart.razor` | clickable bar-chart bar | data-visualization element (height-scaled `<div>`); `aria-label` present; `FluentButton` destroys the bar |
| Admin.UI | `Pages/Streams.razor` | inline monospace click-to-copy aggregate-ID cell | grid-cell affordance; `aria-label`/`data-testid`/`stopPropagation` present; `FluentButton` breaks the cell layout |

**No theme redefinition (project-wide).** Hand-authored styles express typography, color, and spacing
through **Fluent UI v5 component parameters** (`FluentText` `Size`/`Weight`/`Color`, `FluentStack`
`Width`/`*Gap`, …) or **Fluent 2 design tokens** (`--colorNeutralForeground*`, `--fontSizeBase*`,
`--lineHeightBase*`). Hand-authored CSS **must not** recreate what a Fluent component already provides
(a heading ramp via `font-size`/`font-weight`/`line-height`, a foreground role via `color:`) and **must
not** use legacy Fluent v4 / FAST tokens (`--type-ramp-*`, `--neutral-foreground-*`, `--neutral-fill-*`,
`--neutral-stroke-*`, `--neutral-layer-*`, `--accent-*`, `--palette-*`, `--design-unit*`,
`--elevation-shadow-*`, `--corner-radius`, `--focus-stroke-*`) — these belong to the previous major
version and do not track the active theme. Custom CSS is allowed only for layout the design system does
not own (flex/grid, gaps, user-agent resets) or a feature Fluent has no component/token for (e.g. the
focusable route-level `<h1>` in `FcPageHeader`). (Directive 2026-06-19; extends ADR-003 + this §4.1.)

This is enforced by a second `…FluentConformanceTests` guard,
`Shell_styles_use_no_legacy_fluent_v4_tokens_except_migration_backlog`, which scans every Shell
`.css`/`.razor` source (build output excluded) for legacy kebab-case tokens. **Migration backlog —
fully burned down (correct-course 2026-06-19).** The allowlist is now **empty**, so the guard blocks
*any* legacy Fluent v4 / FAST token anywhere in the Shell, with no carve-outs. The list could only ever
shrink (a stale-entry assertion fails the build the moment an allowlisted file goes clean), and the last
15 pre-v5 files have all been migrated:

- **Color / stroke / shadow / radius / type** → Fluent 2 tokens (`--colorNeutralForeground1`,
  `--colorNeutralBackground{1,2,3}`, `--colorNeutralStroke{1,2}`, `--colorSubtleBackground{,Hover}`,
  `--colorBrandStroke1`, `--colorBrandBackground`, `--colorStrokeFocus2`, `--colorPaletteRedBorder2`,
  `--shadow4`/`--shadow8`, `--borderRadiusMedium`, `--fontSizeBase*` + `--lineHeightBase*`, `--fontFamilyBase`).
- **Density-coupled spacing** (`calc(var(--design-unit) * Npx)`) → `calc(var(--fc-spacing-unit, 4px) * N)`
  (ADR-041). This also fixed a latent v4→v5 bug: `--design-unit` was never defined under v5, so those
  gaps/paddings silently collapsed; they now scale with the `data-fc-density` cascade as intended.
- **`FrontComposerShell`'s dynamic accent var** was renamed `--accent-base-color` → `--fc-accent-base-color`
  (the `--fc-*` bridge namespace), updating `SlotMappingRegressionTests` + its `.verified.txt` baseline.

The earlier `fc-page-header.css` removal (`--type-ramp-plus-3-*` heading ramp → `FluentText`
`Size`/`Weight`, correct-course 2026-06-19) was the first burn-down; this pass cleared the remaining 15.

**Accent is a thread, never a chrome fill (Epic 8 / correct-course 2026-06-25).** The brand accent
(`FcShellOptions.AccentColor`, default `#0097A7`, applied via `IThemeService.SetThemeAsync`) is used **only
as a thread** — active-nav indicator, focus ring, primary buttons, links, and badge/selected states — and
**must not paint a chrome surface**. Header, navigation rail, and footer backgrounds stay
`--colorNeutralBackground{1,2}` with `--colorNeutralStroke2` dividers (the Aspire Dashboard's neutral-chrome
principle, translated off its banned v4 `--neutral-layer-*` tokens). The earlier teal **header band** was
the accent used *as a fill* — Story 8.1 neutralizes it. This is enforced by a **third
`…FluentConformanceTests` guard** (Story 8.2): it fails if `--fc-color-accent`/`--fc-accent-base-color`
appears in a `background`/`background-color` declaration in Shell chrome CSS, with an empty shrink-only
allowlist mirroring this section's token-backlog discipline. Epic 8 also restyles the navigation into an
**icon-over-label rail with a projection flyout** (Story 8.5, refining UX-DR3): labeled rail tiles stack
the icon above the visible label through a Fluent layout primitive, while count and "New" badges stay
as separate overlay indicators outside that icon/label stack. Epic 8 also tightens **default density** +
grid (Story 8.4), adds a reusable **`FcPageToolbar`** (Story 8.6), and **amends UX-DR2** so *status* renders
as a **colored Fluent icon** (success = green checkmark, error = red cross, unknown/neutral = grey question)
with a hover/focus-revealed label and an always-present `aria-label` — superseding the pill-only
`FcStatusBadge` model (Story 8.7; touches the `[ProjectionBadge]` generator emit). Source of record:
`sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh.md`.

### 4.2 Page-section layout pattern (FluentAccordion) — project-wide guideline

**Every titled page section renders inside a `FluentAccordion` / `FluentAccordionItem`.** A *titled
page section* is a content region introduced by its own section heading (`<h2>`/`<h3>`, a
`<header>`/`<section>` carrying a heading, or `Heading=` on a Fluent container) that sits alongside
one or more **sibling** titled regions. When a page or page-like surface (dialog body, detail panel)
presents **two or more** sibling titled sections, those sections are grouped under a single
`FluentAccordion`, one `FluentAccordionItem` per section. The first/primary item defaults
`Expanded="true"` so primary content is never hidden behind a click (NFR6).

This generalizes a pattern the framework already emits — generated projection detail bodies render
`[ProjectionFieldGroup]` buckets as `FluentAccordionItem`s (`ProjectionRoleBodyEmitter`), and
`FcHomeDirectory` collapses zero-urgency contexts into a `FluentAccordion` — into the standard layout
for hand-authored multi-section pages across all surfaces (Shell, samples, `Hexalith.Tenants.UI`,
`Hexalith.EventStore.Admin.UI`). Directive 2026-06-17; reinforces ADR-003 + §4.1.

**Not a section (never converted):** the page-level `<h1>` title, breadcrumb, toolbar, and navigation
chrome; and any page whose primary content is a **single** region — one `FluentDataGrid`, one command
form, one detail view, or a single titled block. A grid-first or visualization-first page keeps its
primary grid/chart always-visible; only genuinely supplementary sibling sections may be
accordion-grouped. Source-generator output already conforms (no emitter change required).

Unlike the §4.1 Fluent-only rule, this is a **design guideline, not a governance-test guard**:
accordion-appropriateness is contextual (single-section and grid-first pages are legitimate
exceptions) and cannot be asserted mechanically without false positives. It is enforced by code review
against this definition, not by a `…FluentConformanceTests` guard.

**First in-repo conversions (correct-course 2026-06-19, deferred-work follow-up pass).**

- **`FcSettingsDialog`** (`.fc-settings-body`) — the three bare `<h3>` sections (Density / Theme /
  Preview) became one `FluentAccordion`, one `FluentAccordionItem` per section, Density `Expanded="true"`
  (canonical conversion). The dialog body reverted from the §4.3 single-child `FluentStack` back to a
  plain `<div>` (the accordion now owns sectioning); the now-dead `.fc-settings-body h3` ramp CSS was
  removed. a11y/e2e preserved: `Id="fc-theme-section"` keeps the e2e theme anchor, the density radio
  group keeps its accessible name via `aria-label`, `data-testid="fc-settings-dialog"` retained.
- **`CounterPage`** (Counter sample) — the three `<h2>` command-density specimen sections grouped into
  one `FluentAccordion ExpandMode="AccordionExpandMode.Multi"` with every item `Expanded="true"` and
  `HeadingLevel="2"`. All-expanded Multi is the correct §4.2 application here: the specimen's purpose
  (and the a11y/visual + command-form e2e gate) is the three densities visible side-by-side, so the
  accordion adds the collapse affordance without hiding any specimen. The `.command-section` /
  `.inline-section` / `.fullpage-section` classes ride on the items so the e2e descendant selectors and
  visibility survive (no e2e spec edits required; the live Playwright run remains the CI gate). The data
  grid stays an always-visible primary region below the accordion (grid-first, not a section).
- **`FcHomeDirectory`** — assessed and left unchanged: it already conforms (the urgent cards are the
  always-visible primary region; only the zero-urgency "other areas" collapse into a `FluentAccordion`).
  Wrapping the urgent cards in an accordion would *violate* §4.2 by hiding primary content.

Verified: full solution Release build clean (TWAE), `FluentConformanceTests` green, full Shell default
lane **1905 passed / 0 failed** (`DiffEngine_Disabled=true`), incl. `FcSettingsDialogTests` and
`CounterStoryVerificationTests`, which render the converted components.

### 4.3 Layout-component policy (project-wide guideline)

**Hand-authored layout the design system owns is expressed through Fluent v5 layout components, not
bare `<div>` + CSS flex/grid.** This is the layout companion to §4.1 (components) and §4.2 (page
sections), and like §4.2 it is a code-review guideline, not a governance guard.

- A `<div>` whose only role is **one-dimensional flex stacking** (`display:flex` + `flex-direction` +
  `gap`, ± alignment) → **`FluentStack`** (`Orientation`, `HorizontalGap`/`VerticalGap`,
  `HorizontalAlignment`/`VerticalAlignment`, `Wrap`, `Width`). Note `FluentStack` defaults `Width="100%"`
  — set `Width="fit-content"` (or an explicit width) when replacing an `inline-flex` / fixed-width `<div>`.
- A `<div>` forming a **responsive 12-point column grid** → **`FluentGrid`/`FluentGridItem`**
  (`Xs/Sm/Md/Lg` spans, `Spacing`).
- **Page header/nav/content/footer scaffold** → **`FluentLayout`/`FluentLayoutItem`** (already used by
  `FrontComposerShell`).

**Stays a `<div>` — layout the design system does *not* own (never converted):**

- Positioning contexts & overlays (`position: absolute|fixed|sticky`, `inset`, `z-index`) — drawers,
  badges, the dev-mode overlay.
- Visually-hidden / sr-only / `aria-live` regions (clip-rect / off-screen).
- Accessibility/semantic landmarks where the **role/element is the point** (`role="status|alert|region|
  group"`; `role="dialog"` bodies carrying `@onkeydown`/`@ref`; semantic `<header>`/`<section>`/`<aside>`).
  When such a landmark *also* needs flex, the flex moves to a `FluentStack` **nested inside** — the
  landmark element stays.
- **`grid-template-columns: repeat(auto-fill|auto-fit, minmax(...))` card walls.** `FluentGrid` is a
  fixed 12-point breakpoint grid and cannot express content-driven auto-fill; converting changes the
  responsive behavior, so these stay CSS grid.
- **Responsive flow/direction flips via `@media`** (e.g. `flex-direction: column-reverse` at a breakpoint)
  — `FluentStack` has a single static `Orientation`.
- **Gaps/spacing bound to the density token system** (`--fc-spacing-unit`-driven scaling). These now
  **convert cleanly**: `FluentStack`'s `HorizontalGap`/`VerticalGap`/`Padding` are `string?`, so pass the
  `calc(var(--fc-spacing-unit, 4px) * N)` expression verbatim and density scaling survives (proven by
  `FcHomeDirectory`/`FcDensityPreviewPanel`, 2026-06-19). The earlier blocker — the undefined legacy
  `--design-unit` token tripping the §4.1 guard — is gone now that §4.1 migrated all spacing to
  `--fc-spacing-unit`. (Do **not** pass a unitless number for a `calc()`-based gap; pass the full string.)
- Single-child wrappers with no flex/grid (nothing to delegate).

**Generated output already conforms** (the emitter renders through `FluentStack`/accordion; no emitter
change). **Guideline, not a guard** — like §4.2, enforced by code review, *not* a
`…FluentConformanceTests` guard: a regex cannot separate a delegatable flex stack from a
positioning/sr-only/landmark/auto-fill/density-coupled `<div>` without false positives. Conversion
progress is tracked as a **shrink-only backlog** (mirroring §4.1's token-backlog discipline) in the
correct-course proposal that introduced this section.

**RC attribute-splatting caveat.** When a converted `<div>` carried `data-testid`/`role`/`aria-*`/event
handlers, `FluentStack` must splat them onto its root element for the unit/e2e selector and a11y
contracts to survive. The June conversion tested attribute forwarding against `5.0.0-rc.5-26219.1`. Each conversion must check the component's bUnit lane against the selected catalog version.

**First burn-down (correct-course 2026-06-19).** Four clean Shell conversions landed:
`FcAccountMenu` (`.fc-account-menu`), `FcSettingsDialog` (`.fc-settings-body`), the former
`FcCollapsedNavRail` (`.fc-collapsed-rail`, later absorbed into `FrontComposerNavigation` by Story 8.5),
and `FcProjectionLoadingSkeleton` (`.fc-projection-skeleton-row`) — each div's flex moved to a
`FluentStack`, the now-redundant flex CSS removed (non-layout rules — padding, width, borders, the
`.razor.css` legacy `--neutral-stroke-rest` in the skeleton header — preserved).
(`FcSettingsDialog`'s `.fc-settings-body` `FluentStack` was subsequently reverted to a plain `<div>` by
the §4.2 accordion conversion — the single-child stack was no longer needed once the accordion owned
the sectioning.)

**Second burn-down (correct-course 2026-06-19, deferred-work pass).** With §4.1's `--design-unit` →
`--fc-spacing-unit` migration removing the legacy-token blocker, the remaining tracked candidates were
resolved:

- **`FcHomeDirectory`** (`.fc-home-directory`) — root `<div>` → `FluentStack` `Orientation="Vertical"`;
  the density-coupled inter-section gap rides as a `VerticalGap="calc(var(--fc-spacing-unit, 4px) * 4)"`
  string param (gap params are `string?`, so the `calc()` survives and density still scales), page padding
  kept in CSS, `aria-label`/`data-testid` splatted.
- **`FcDensityPreviewPanel`** (`.fc-density-preview`) — plain flex column → `FluentStack`; the local
  `data-fc-density` override splats onto the same element so the inline gap's `--fc-spacing-unit` still
  resolves per-density.
- **`FcPendingCommandSummary`** (`.fc-pending-command-summary__details`) — grid-used-as-stack `<div>` →
  `FluentStack`; the root stays a `<section aria-live>` landmark.
- **`FcCommandPalette`** (`.fc-palette-root`) — the `role="dialog"` landmark (`@ref`/`@onkeydown`) stays a
  `<div>`; its flex column moved to a **nested** `FluentStack` per the landmark-nesting rule above.
- **Kept (legitimate exclusions):** `FcPaletteResultList` `.fc-palette-option` (repeated `role="option"`
  rows with `flex:1 1 auto` / `margin-left:auto` item rules), positioning wrappers, and `display:block`
  nav items. The `<header>`/overlay/drawer divs called out earlier remain keep-as-div.

All conversions verified per the RC caveat: Release build clean (TWAE), Governance guard green with the
now-empty §4.1 allowlist, and the full Shell default lane at **1905 passed / 0 failed**.

## 5. HTTP MCP compatibility host and local compiler tooling

`Hexalith.McpCli` owns the target agent-facing interface. The FrontComposer HTTP host serves existing consumers until it and the Projects plug-in meet their coupled retirement criteria, including consumer cutover and live, release and rollback acceptance. Its current ASP.NET Core adapter presents tools and resources from the generated `McpManifest`. [Compatibility inventory and retirement criteria](../../README.md#legacy-compatibility-surfaces)

- **Tools.** Each `tools/list` evaluates generated command descriptors against current caller admission. The fixed `frontcomposer.lifecycle.subscribe` tool polls command state. An acknowledgement binds dispatcher callbacks to a singleton lifecycle entry, allowing a terminal update to survive request disposal. On every poll the scoped tracker verifies the creator’s tenant and user and rechecks admission for the originating tool. Hidden and missing handles yield the same response. [Lifecycle store](../../src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleStore.cs) · [Read admission](../../src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs)
- **Resources:** projection resources (`frontcomposer://<bounded-context>/projections/<projection-name>`, tenant-scoped, rendered as Markdown) and **skill-corpus** resources (`frontcomposer://skills/<id>`) — the embedded markdown docs under `docs/skills/frontcomposer/**/*.md`.
- **Security is fail-closed:** both `IFrontComposerMcpTenantToolGate` and `IFrontComposerMcpResourceVisibilityGate` must be registered or startup throws. Auth/tenant/unknown failures return a single opaque shape so callers can't fingerprint the cause. Server-controlled fields (`TenantId`, `UserId`, `MessageId`, `CorrelationId`) cannot be supplied by agents.
- **Schema negotiation:** `McpSchemaNegotiator` accepts both the runtime canonical-JSON (`Sha256CanonicalJsonV1`) and SourceTools text-blob (`Sha256SourceToolsBlobV1`) fingerprint algorithms and classifies client/server pairs. `Exact`, `CompatibleAdditive`, and `CompatibleWarning` permit side effects (`AllowsSideEffects: true`); only `Incompatible` (and fail-closed missing/unknown/stale/unsupported/integrity states) blocks side effects (`AllowsSideEffects: false`).

The retained `frontcomposer inspect` and `frontcomposer migrate` commands are local developer tooling. Inspection selects one project's configuration and framework. It reads the existing compiler output unless the developer requests `--build`. Migration defaults to a dry run. On apply, it rechecks each file's path and content hash immediately before atomic replacement. A later write failure can leave earlier successful edits on disk. [CLI contract](../../docs/reference/cli.md) · [Tool ownership](../../README.md#legacy-compatibility-surfaces)

## 6. Cross-cutting concerns & invariants

| Concern | Mechanism | Invariant |
|---|---|---|
| **Identity** | NUlid | ULIDs (26-char Crockford base32), never GUIDs, for `messageId`/`correlationId`. |
| **Schema integrity** | Runtime `CanonicalSchemaMaterial` (`Sha256CanonicalJsonV1`) + build-time `SchemaFingerprintTransform` (`Sha256SourceToolsBlobV1`) | Runtime serializes canonical JSON via `System.Text.Json` (`SchemaFingerprintJsonContext`, `JavaScriptEncoder.Create(UnicodeRanges.All)`). `netstandard2.0` SourceTools builds a newline-delimited `key=value` / pipe-delimited `field=` text blob with backslash delimiter escaping and EOL normalization. Both share `AbsentValueSentinel = "<absent>"`, `StringComparer.Ordinal` sorting, and UTF-8 SHA-256; changing any rule invalidates stored fingerprints. |
| **Incremental caching** | Pure equatable IR + `EquatableArray<T>` | No Roslyn symbols in IR; full structural `Equals`/`GetHashCode`. |
| **Contracts kernel split** | dual-TFM UI-clean `Contracts` + net11-only `Contracts.UI` | Contracts.UI owns typography, render-fragment contexts, and keyboard shortcut APIs under their existing namespaces. Shell owns runtime options/actions/registries; Testing owns `InMemoryStorageService`; SourceTools remains kernel-only. |
| **Query composition** | `ProjectionQuery` + `QueryRequest.Create` | Projection criteria are composed into the transport/cache envelope. The `[Obsolete(..., DiagnosticId = "HFC0001")]` flat source, deconstruction, and flat JSON compatibility surface remains available at `v6.3.0` (the earlier `3.0.0` removal target in the obsolete message is historical pending an owner decision). |
| **Generated output** | `obj/{Config}/{TFM}/generated/HexalithFrontComposer/` | Inspection accepts the flat layout and the SourceTools generator's compiler subdirectory. The compiler copy wins for duplicate filenames. Other generators' subdirectories are excluded. [Path reference](../../docs/reference/generated-output.md) |
| **Diagnostics** | `FcDiagnosticIds` / `DiagnosticDescriptors` / [diagnostic-registry.json](../../docs/diagnostics/diagnostic-registry.json) | Allocated across `HFC0xxx` (Contracts, incl. `HFC0001`), `HFC1xxx` (SourceTools build-time), `HFC2xxx` (Shell runtime), and `HFC4xxx` (MCP, incl. `HFC4001`), with `HFC3xxx`/`HFC5xxx` reserved for EventStore/Aspire; new IDs declared with full XML docs. |
| **Telemetry** | `FrontComposerActivitySource` | OpenTelemetry `ActivitySource`. |
| **Build strictness** | `TreatWarningsAsErrors=true` | Analyzer/style warnings fail the build. |
| **Versioning** | semantic-release + Conventional Commits | See [deployment-guide.md](./deployment-guide.md). |

## 7. Architecturally significant decisions (observed)

- **ADR-003.** Use Fluent UI Blazor v5. The original decision pinned an RC. The Builds catalog selected by `3534155e` pins Components and Icons to `5.1.0` GA. OI-4 still requires dated Product and Architect acceptance of this selection. [Catalog](../../references/Hexalith.Builds/Props/Directory.Packages.props) · [Fluent contingency](../../docs/fluent-ui-v5-contingency.md) · [PRD](../planning-artifacts/prd.md#01-v10-readiness-milestone-gates)
- **ADR-007:** Fluxor single-writer discipline per state slice.
- **ADR-030:** Scoped lifetime discipline for storage/effects/auth/tenant accessors.
- **Drift pipeline must not depend on `CompilationProvider`** (decision "P12") — the trim/AOT advisory and the command generator’s async-validation capability check use it in separate pipelines.
- **Stories 11.8/11.11-11.14 (2026-07-05 through 2026-07-11):** Contracts kernel split approved and implemented. Contracts.UI became a separate release package. The original 2.0.0 migration was measured against v1.12.0. Today the default package validation baseline is `6.2.0`. For packable libraries with a runtime baseline, validation compares the published `net11.0` assembly to the candidate `net11.0` assembly. [Package validation targets](../../Directory.Build.targets)
- Shell components select icons through `FcFluentIcons`, backed by the typed Fluent v5 Icons package. [Icon factory](../../src/Hexalith.FrontComposer.Shell/Components/Icons/FcFluentIcons.cs)
- **No third-party CLI framework** — the CLI uses a bespoke option parser and a fixed generated-output path contract.
- **Shared catalog.** The validator checks the canonical literal default for each governed package family. The FrontComposer profile recognizes explicitly scoped version assignments when it can prove which projects receive each value. The consumer’s build guard separately requires EventStore `5.7.1`. [Catalog semantics and dependency selection](../planning-artifacts/architecture.md#shared-catalog-compatibility-and-dependency-provenance)

## 8. External dependencies (submodules)

The superproject records ten direct dependencies under `references/`. Debug defaults to source project references, and Release defaults to published domain packages. `UseHexalithProjectReferences` selects the mode explicitly, with `UseNuGetDeps` as its legacy inverse. The non-packable Aspire AppHost consumes source from two external repositories in both modes. It links the two approved Platform Dapr mTLS files and references Builds.Tooling. The consumer projection binds the permitted source to the root selectors and the consumer configuration. [Declared submodules](../../.gitmodules) · [Build modes](../../Directory.Build.props) · [AppHost](../../src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj) · [Dependency governance](../../eng/dependency-governance.md)

At FrontComposer `3534155e` the SDK selection is `11.0.100` with `latestPatch` roll-forward. The selected Builds catalog supplies EventStore `5.7.1`. Root build targets require that version before restore or build and forward it across direct and transitive source project edges so the host loads one EventStore identity. Release provenance is read from the gitlinks of the candidate FrontComposer commit. [SDK](../../global.json) · [Build targets](../../Directory.Build.targets) · [Release architecture](../planning-artifacts/architecture.md)

The November 20 audit exercised Keycloak sign-in, the protected Tenants page, token relay and sign-out on its recorded host. Published deployment of the combined UI remains unqualified in that record because its Debug publish failed in SDK static-asset compression. Current-candidate runtime and release acceptance have separate evidence requirements. [Audit implementation record](../planning-artifacts/sprint-change-proposal-2026-11-20.md#implementation-record)

| Submodule | Repo | Role for FrontComposer |
|---|---|---|
| `references/Hexalith.AI.Tools` | github.com/Hexalith/Hexalith.AI.Tools | Shared LLM/UX/state instructions |
| `references/Hexalith.Builds` | github.com/Hexalith/Hexalith.Builds | Shared build/release assets |
| `references/Hexalith.CiCd` | github.com/Hexalith/Hexalith.CiCd | Workflow generation and delivered CI/CD policy |
| `references/Hexalith.Commons` | github.com/Hexalith/Hexalith.Commons | Shared primitives (e.g. ULID helpers, value/error patterns) |
| `references/Hexalith.EventStore` | github.com/Hexalith/Hexalith.EventStore | The CQRS/event-sourcing backend the Shell talks to via SignalR/HTTP |
| `references/Hexalith.Memories` | github.com/Hexalith/Hexalith.Memories | Memories contracts/client projects referenced by the solution |
| `references/Hexalith.Parties` | github.com/Hexalith/Hexalith.Parties | Parties domain and portals for the combined UI |
| `references/Hexalith.Platform` | github.com/Hexalith/Hexalith.Platform | Approved Dapr hosting source linked by the AppHost |
| `references/Hexalith.PolymorphicSerializations` | github.com/Hexalith/Hexalith.PolymorphicSerializations | Shared polymorphic serialization dependency |
| `references/Hexalith.Tenants` | github.com/Hexalith/Hexalith.Tenants | Multi-tenancy primitives and sample/UI services |

> Each submodule has its own `CLAUDE.md`/`project-context.md`. Do **not** recurse into nested submodules, and never modify submodule files without explicit approval (changes propagate across the Hexalith ecosystem).
