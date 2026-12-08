---
project_name: 'Hexalith.FrontComposer'
user_name: 'Administrator'
date: '2026-07-19'
sections_completed: ['technology_stack', 'language_rules', 'framework_rules', 'testing_rules', 'code_quality', 'workflow_rules', 'critical_rules']
status: 'complete'
rule_count: 79
optimized_for_llm: true
---

# Project Context for AI Agents

_This file contains critical rules and patterns that AI agents must follow when implementing code in this project. Focus on unobvious details that agents might otherwise miss._

---

## Technology Stack & Versions

- **.NET 10** — `global.json` pins SDK `10.0.401` with `rollForward: latestPatch`; root props enable
  `Nullable`, `ImplicitUsings`, `LangVersion=latest`, and **`TreatWarningsAsErrors=true`**
- **Source-resource SDK compatibility:** full Debug/Aspire source topology also requires SDK
  `10.0.302` installed side-by-side because the remote-equal Commons, Memories, Parties, and
  PolymorphicSerializations roots still pin that SDK. The repository root/default remains `10.0.401`;
  this is a narrow source-resource exception, not permission for other stale workflow pins
- **Solution format:** `Hexalith.FrontComposer.slnx` only. Do not create or use `.sln`
- **Central package management:** `Directory.Packages.props` owns all package versions; never add
  `Version=` to `.csproj`
- **Contracts kernel split (implemented Stories 11.11-11.14, 2026-07-11):** `Contracts` targets
  `net10.0;netstandard2.0` and both faces are UI-clean. Packable net10-only `Contracts.UI` owns the
  Blazor/Fluent rendering, typography, and keyboard-shortcut contracts under their unchanged public
  namespaces. Packable `SourceTools` remains `netstandard2.0` and references/embeds only `Contracts`
- **Ownership cleanup:** Testing owns `InMemoryStorageService`; Shell owns `FcShellOptions`,
  `FcShellDevModeOptions`, `CustomizationContractValidationMode`, `InlinePopoverRegistry`, the 18
  DataGrid actions, and the two expanded-row actions. `IStorageService`, `IInlinePopover`, and
  `GridViewSnapshot` remain kernel seams
- **Query composition:** `ProjectionQuery` owns projection criteria; `QueryRequest.Create` composes
  criteria with tenant/routing/ETag/cache metadata. HFC0001/CS0618 retains the v1.12 flattened source,
  19-value deconstruction, and exact flat JSON shape throughout 2.x, with removal targeted for `3.0.0`
- **Roslyn:** `Microsoft.CodeAnalysis.*` **5.9.0**; SourceTools is a Roslyn component and must remain
  compiler-host compatible
- **Blazor UI:** `Microsoft.FluentUI.AspNetCore.Components` **`5.0.0-rc.5-26219.1`**; exact RC pin.
  UI code uses FrontComposer/Fluent v5 components, not raw interactive HTML controls
- **State:** `Fluxor.Blazor.Web` **6.11.0**
- **MCP:** `ModelContextProtocol.AspNetCore` **2.2.0**
- **Aspire/AppHost:** `Aspire.Hosting.AppHost` **13.5.4**; Keycloak hosting
  **`13.5.4-preview.1.26464.4`**. Bump in lockstep with sibling AppHosts only in an owned story
- **Identity:** `NUlid` **1.7.3**; `messageId`/`correlationId` are ULIDs, never GUIDs
- **Runtime support:** `System.Collections.Immutable`/`System.Text.Json` **10.0.12**,
  `Microsoft.Extensions.*` **10.0.12**, SignalR/OIDC **10.0.12**, `System.Reactive` **7.0.0**
- **Testing:** xUnit v3 **4.0.0**, bUnit **2.11.3**, Microsoft.NET.Test.Sdk **18.10.1**, Verify/Verify.XunitV3 **33.0.2**,
  NSubstitute **6.2.0**, Shouldly **4.3.0**, FsCheck.Xunit.v3 **3.4.0**, PactNet **5.0.1**,
  BenchmarkDotNet **0.15.8**
- **E2E:** Playwright **1.63.0**, TypeScript **7.0.2**, Node types **26.6.1**, Node engine `>=24.10.0`,
  npm `>=10`; `tests/e2e/.nvmrc` pins Node `24`. The blocking quality lane runs both the maintained
  `tests/e2e` suite and the legacy Story 2.2 result-contract/live-browser checks under
  `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd`
- **Tooling:** dotnet-stryker **5.0.0**, semantic-release **25.0.9**, commitlint **21.2.2**, Husky **9.1.7**
- **Release posture:** latest stable baseline is `v1.12.0`; Release Owner approved `2.0.0` for the
  binary-breaking Contracts.UI and Story 11.12 assembly/type ownership moves. The release commit
  range must contain `!` or a `BREAKING CHANGE:` footer; `CHANGELOG.md` stays semantic-release-owned
- **Packages:** the explicit release inventory contains eight packable NuGet packages: `Cli`,
  `Contracts`, `Contracts.UI`, `Mcp`, `Schema`, `Shell`, `SourceTools`, and `Testing`. `AppHost` and
  the combined `UI` host are explicitly non-packable. Contracts.UI and Testing have owned
  `PublicAPI.Shipped.txt` baselines; Shell retains its focused FC-TBL public-API baseline

## Critical Implementation Rules

### C# Language-Specific Rules

- **File-scoped namespaces** (`namespace X.Y.Z;`), **namespace = folder path**; `using` directives
  **outside** the namespace, System directives sorted first; **Allman braces** (newline before `{`)
- **NO file copyright/license headers** — 0 of 483 handwritten files have one. Do **not** add
  MIT/ITANEO headers (matches EventStore/Tenants; **opposite of `Hexalith.Commons`**)
- **`sealed record` / `sealed class` by default** — Contracts are overwhelmingly `sealed record`
  (immutable descriptors, rendering models, schema types) or `sealed class`; use plain
  `record`/`class` only when inheritance is intended; `readonly record struct` for small values
- **`ConfigureAwait(false)` on every awaited call** — CA2007 is `warning` in `.editorconfig`, but
  `TreatWarningsAsErrors=true` makes a missing one break the build (used pervasively across `src/`)
- **Nullable enabled** — validate public-boundary args with `ArgumentNullException.ThrowIfNull(...)`
  / `ArgumentException.ThrowIfNullOrWhiteSpace(...)`
- **Naming (`.editorconfig`, `warning` → error via TWAE):** `I`-prefixed interfaces, `_camelCase`
  private fields, **`Async` suffix** on async methods
- **ULIDs, never GUIDs** for `messageId`/`correlationId` — generate via the `IUlidFactory`
  abstraction (NUlid), not `Guid.NewGuid()`; don't `Guid.TryParse` these fields
- **XML docs:** `GenerateDocumentationFile=true`. Compiler `NoWarn` in `src/Directory.Build.props`
  still suppresses 0419/1570/1572/1573/1574/1734, but **not** `1591`. Default `.editorconfig`
  sets `CS1591=none`; the four Contracts freeze globs (`Attributes`, `Rendering`, `Mcp`,
  `Conformance` with `**.cs`) set `CS1591=warning`, which fails Release builds under
  `TreatWarningsAsErrors=true`. Do not re-add `1591` to `NoWarn`, `WarningsNotAsErrors`, CLI
  `/nowarn`, or a broad `#pragma warning disable`. Owned `PublicAPI*.Shipped.txt` baselines pin
  strict public surfaces
- **Contracts kernel guard:** do not add new net10/Blazor/FluentUI dependencies to the `Contracts`
  kernel. Blazor/Fluent rendering contracts belong in Contracts.UI, keeping both Contracts targets
  and the netstandard2.0 analyzer build clean
- **Formatting:** 4-space indent, **CRLF**, UTF-8, final newline, trim trailing whitespace

### Source-Generator Rules (Producer — `Hexalith.FrontComposer.SourceTools`)

- **One incremental generator:** `FrontComposerGenerator : IIncrementalGenerator`; pipeline is
  **Parse → pure IR → Transform → Emit**, fed by `ForAttributeWithMetadataName` for `[Projection]`,
  `[Command]`, `[ProjectionTemplate]`
- **IR must be pure & fully equatable — no `ISymbol` may escape the parse stage** (the
  incremental-cache key invariant). Use `EquatableArray<T>` for collections; hand-write
  `Equals`/`GetHashCode`. A missing field silently breaks caching (`DomainModel`/`CommandModel`/`PropertyModel`)
- **Diagnostics travel as `DiagnosticInfo` data**, converted to Roslyn `Diagnostic` **only inside
  `RegisterSourceOutput`**. Never create a Roslyn `Diagnostic` in the parse/transform stages
- **Don't hand-edit generated code** — change the generator or the annotated types. Output lands in
  `obj/{Config}/{TFM}/generated/HexalithFrontComposer/`; this path is a **public contract**
  (`GeneratedOutputPathContract.Template`), validated in **Debug *and* Release**
- **Emitted artifacts:** per `[Projection]` → 5 files (`{T}.g.razor.cs` + `Feature`/`Actions`/
  `Reducers`/`Registration`); per `[Command]` → 7 non-page files (`.Command` segment:
  `CommandForm`, `CommandActions`, `CommandLifecycleFeature`, `CommandRegistration`,
  `CommandRenderer`, `CommandLastUsedSubscriber`, `CommandLifecycleBridge`) plus `CommandPage` when
  density is `FullPage`; compilation-level `FrontComposerMcpManifest.g.cs` + projection-template manifest
- **Customization precedence:** generated projection body resolution is Level 4 full-view override →
  Level 2 `[ProjectionTemplate]` → generated default body. Level 3 field slots compose only when the
  selected body delegates to the generated field/row/section/default renderers. Do not change this
  order outside an FC-CUST contract story.
- **Customization diagnostics phase:** HFC1038-HFC1041 and HFC1043-HFC1045 are currently
  call-site/startup/runtime registry diagnostics for Level 3/4 registrations, not proven SourceTools
  build diagnostics. HFC1050-HFC1055 are build-time SourceTools analyzer warnings over Level 2
  templates and Level 3/4 registration-discovered components.
- **Density rule is spec-locked:** non-derivable property count ≤1 → `Inline`, 2–4 → `CompactInline`,
  ≥5 → `FullPage`. Derivable fields (`MessageId`, `CorrelationId`, `TenantId`, `UserId`, timestamps,
  `[DerivedFrom]`) are excluded from forms. Change only via a story/ADR
- **Drift pipeline must NOT depend on `CompilationProvider`** (decision P12; only the trim/AOT
  advisory may, isolated). Opt-in `HfcDriftDetectionEnabled=true` compares the snapshot to a
  checked-in `frontcomposer.*-baseline*.json` `AdditionalText` → HFC1065/HFC1066
- **New diagnostics:** add a `public const string` to `FcDiagnosticIds` (Contracts) + a
  `DiagnosticDescriptor` (SourceTools) with full XML docs; bands are **`HFC1xxx` = build-time,
  `HFC2xxx` = runtime**; document each under `docs/diagnostics/HFCxxxx.md`
- **`Debugger.Launch()` is forbidden in `src/**/*.cs`** (IDE-parity suite source-scans for it) —
  contributor-local branches only, removed before review

### Blazor Shell & Fluxor Rules (Consumer — `Hexalith.FrontComposer.Shell`)

- **Startup wiring order:** `AddHexalithFrontComposerQuickstart()` (Fluxor + storage + registry +
  command/query stubs + badge/lifecycle/slot/template/view registries) → `AddHexalithDomain<TMarker>()`
  (reflects domain assemblies for generated `*Registration` types) → `AddHexalithEventStore(...)`
  (swaps the stub for real SignalR+HTTP clients). App layout reduces to `<FrontComposerShell>@Body</FrontComposerShell>`
- **Fluxor single-writer discipline (ADR-007):** each action type has exactly one dispatch source;
  **effects own persistence + JS interop**, reducers stay pure. Slices live under `Shell/State/`
- **Scoped-lifetime discipline (ADR-030)** for storage/effects/auth/tenant accessors — never capture
  them in singletons
- **Fluent-only UI (project-wide):** every `.razor` page/component — Shell, samples, **and** domain
  consumers (Tenants.UI, EventStore Admin.UI) — uses **FrontComposer or Fluent v5 components**, never raw
  `<button>/<input>/<select>/<textarea>` (Fluent v5 leaves them unstyled and strips NFR6 a11y). Raw `<a>`
  nav links are allowed. Enforced per surface by `…FluentConformanceTests` Governance guards; documented
  carve-outs (Shell `FcHomeCard`, `Counter.Specimens` fixtures, Admin.UI `ActivityChart` bar + `Streams`
  aggregate-id-copy cell) are listed in `architecture.md` §4.1 and each guard's allowlist
- **No theme redefinition (project-wide):** express typography/color/spacing via **Fluent v5 component
  params** (`FluentText` `Size`/`Weight`/`Color`, `FluentStack` `Width`/`*Gap`) or **Fluent 2 tokens**
  (`--colorNeutralForeground*`, `--fontSizeBase*`, `--lineHeightBase*`). Hand-authored CSS must **not**
  recreate what a Fluent component provides (a heading ramp via `font-size`/`font-weight`/`line-height`, a
  foreground role via `color:`) nor use **legacy v4/FAST tokens** (`--type-ramp-*`, `--neutral-*`,
  `--accent-*`, `--palette-*`). Custom CSS only for layout the design system doesn't own (flex/grid, gaps,
  UA resets) or a Fluent-absent feature (e.g. the focusable route `<h1>` in `FcPageHeader`). Guarded by
  `FluentConformanceTests.Shell_styles_use_no_legacy_fluent_v4_tokens_except_migration_backlog`
  (migration backlog **fully burned down 2026-06-19** — the allowlist is now empty, so the guard blocks
  **any** legacy token anywhere in the Shell; density-coupled spacing uses `--fc-spacing-unit`, not the
  undefined legacy `--design-unit`). See `architecture.md` §4.1
- **Page sections use FluentAccordion (project-wide guideline):** when a page/dialog/panel has **2+
  sibling titled sections** (heading-introduced content regions), group them in one `FluentAccordion`
  with one `FluentAccordionItem` per section; first item `Expanded="true"`. NOT sections: page `<h1>`
  title, breadcrumb, toolbar, nav chrome, and **single-region** pages (one `FluentDataGrid`/form/detail
  view) — never collapse a page's sole primary content. Grid-/viz-first pages keep the grid/chart
  always-visible. Generated output already conforms (field groups → accordion items). This is a
  **guideline enforced by review, not a Governance guard** (unlike the Fluent-only rule). See
  `architecture.md` §4.2
- **Layout uses Fluent v5 layout components (project-wide guideline):** a `<div>` whose only job is
  one-dimensional flex stacking (`display:flex`+`gap`) → `FluentStack`; a responsive 12-col grid →
  `FluentGrid`; page header/nav/content/footer chrome → `FluentLayout` (already used by
  `FrontComposerShell`). `FluentStack` defaults `Width="100%"` — set `Width="fit-content"`/explicit width
  when replacing an `inline-flex`/fixed-width div, and confirm it splats `data-testid`/`role`/`aria-*`
  (it does on the pinned RC). **Keep a `<div>`** for positioning/overlays, sr-only/`aria-live` regions,
  `role`/semantic-element landmarks (nest the `FluentStack` inside), `auto-fill`/`auto-fit minmax()` card
  walls (`FluentGrid` can't express them), and `@media` direction flips. Density-coupled gaps
  (`--fc-spacing-unit`) CAN now convert — pass the `calc(var(--fc-spacing-unit, 4px) * N)` as the
  `FluentStack` `*Gap` **string** param so density scaling survives (as done for `FcHomeDirectory`/
  `FcDensityPreviewPanel` on 2026-06-19); the legacy undefined `--design-unit` no longer exists. Guideline-by-review (no guard); shrink-only backlog (tracked
  candidates resolved 2026-06-19: `FcHomeDirectory`/`FcDensityPreviewPanel`/`FcPendingCommandSummary`/
  `FcCommandPalette` converted; `FcPaletteResultList` option rows kept as a documented exclusion). See
  `architecture.md` §4.3
- **Icons:** use the custom inline-SVG `FcFluentIcons` factory, **not** a FluentUI icons NuGet
- **NFR17 tripwire:** a new `IStorageService.SetAsync` call site in `Shell/State/` requires updating
  the tripwire whitelist + the story compliance matrix
- **Dev-only customization panel:** contract mismatch diagnostics may render through
  `FcCustomizationDiagnosticPanel` only when both gates hold: DEBUG build and
  `IHostEnvironment.IsDevelopment()`. Production/Staging and Release builds must not register or
  render the mismatch provider.

### MCP Server Rules (Consumer — `Hexalith.FrontComposer.Mcp`)

- **Fail-closed security:** both `IFrontComposerMcpTenantToolGate` and
  `IFrontComposerMcpResourceVisibilityGate` MUST be registered or **startup throws**. Auth/tenant/
  unknown failures return one **opaque** shape (callers can't fingerprint the cause)
- **Server-controlled fields are never accepted from tool input:** `TenantId`, `UserId`, `MessageId`,
  `CorrelationId` are injected server-side
- **Tools are built dynamically at each `tools/list`** from generated `McpCommandDescriptor`s + the
  fixed `frontcomposer.lifecycle.subscribe`. Resources: projections
  (`frontcomposer://<bounded-context>/projections/<projection-name>`, tenant-scoped Markdown) + skill-corpus
  (`frontcomposer://skills/<id>` from `docs/skills/frontcomposer/**/*.md`)
- **Schema negotiation:** `McpSchemaNegotiator` classifies fingerprint pairs (Exact /
  CompatibleAdditive / CompatibleWarning / Incompatible) and **blocks side-effects on mismatch**

### Schema Fingerprint & Integrity Rules

- **Fingerprints (SHA-256 over the supported v1 canonical-JSON or SourceTools-blob algorithms) bind producer ↔ all consumers.**
  `CanonicalSchemaMaterial` pins `JavaScriptEncoder.Create(UnicodeRanges.All)`, a STJ source-gen
  context, `AbsentValueSentinel = "<absent>"`, and `StringComparer.Ordinal` everywhere
- **Changing the encoder / sentinel / comparer / canonical serialization silently invalidates every
  stored fingerprint & baseline** — don't touch `CanonicalSchemaMaterial` without owning baseline regeneration
- **Don't relax the `SchemaBaselineProvenance` safe-identifier regex** — it is a security boundary

### Testing Rules

- **Stack:** xUnit **v3** (`xunit.v3`) + **Shouldly** (`ShouldBe`/`ShouldThrow` — never raw
  `Assert.*`) + **NSubstitute** mocks; **bUnit** for Blazor components; **Verify** snapshots;
  **FsCheck** property tests; **PactNet** for the EventStore REST boundary
- **Run SOLUTION-level Microsoft.Testing.Platform `dotnet test` + native trait filters** —
  `DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura`.
  **This is the OPPOSITE of the EventStore submodule's per-project rule** — follow FrontComposer's model here
- **MTP is repository-native:** `global.json` selects `Microsoft.Testing.Platform`, and
  `tests/Directory.Build.props` supplies the MTP code-coverage extension. Do not reintroduce VSTest
  `--filter`, `--logger`, or `--collect` syntax. The default lane retains one uniquely named TRX and
  Cobertura report per expected test module and fails unless the aggregate TRX total is nonzero and
  every coverage report contains measured lines. Governance uses its isolated results directory and
  likewise requires present, parseable, nonzero aggregate TRX evidence. The two live solution-build
  proofs use `GovernanceBuild`, run once in a blocking Shell-only lane, and authenticate their exact
  fully-qualified identities from the lane's sole TRX.
- **`DiffEngine_Disabled=true` is REQUIRED** when running tests — otherwise a Verify snapshot
  mismatch launches a diff tool and hangs CI/local runs
- **Trait categories:** `Governance`, `GovernanceBuild`, `Contract`, `Performance`, `e2e-palette`,
  `NightlyProperty`, `Quarantined`. CI runs Governance (`Gate 2b`), GovernanceBuild (`Gate 2b`), and
  the default unit/bUnit lane (`Gate 3a`) as **blocking**; Gate 3a excludes `Category=Governance`
  (already run authoritatively in Gate 2b) alongside `GovernanceBuild`, `Performance`, `e2e-palette`,
  `NightlyProperty`, and `Quarantined` across the 7 default unit/bUnit test modules (excluding
  `Shell.Tests.Bench`, which contains only `Performance` and `Governance` tests).
  `e2e-palette`, `Performance`, `NightlyProperty`, and `Quarantined` are advisory/warning-only in
  `.github/workflows/quality.yml` (authoritative high-count `NightlyProperty` verification runs in
  `.github/workflows/mutation-property-nightly.yml`). Release prepare-candidate `phase_tests()`
  keeps its five native `--filter-not-trait` exclusions (`GovernanceBuild`, `Performance`,
  `e2e-palette`, `NightlyProperty`, and `Quarantined`) so Governance still executes during release
  preparation.
- **Naming:** test files are **plural `{Class}Tests.cs`** (matches Tenants, not Commons' singular);
  methods are three-part **`Subject_Scenario_Expectation`**
- **Generator tests** go through `CompilationHelper.CreateCompilation()`; **Blazor component tests**
  use `GeneratedComponentTestBase` / `AddFrontComposerTestHost` with `JSInterop.Mode = Loose`
- **Verify snapshots:** use `Verify.XunitV3` (NOT `Verify.Xunit`); `.verified.txt` files are committed
  and updated **intentionally**
- **Public-API baselines:** `PublicAPI.Shipped.txt` (Testing library) is enforced by
  `PackageBoundaryTests`; `PublicAPI.FcTbl.Shipped.txt` (focused Shell FC-TBL DataGrid surface)
  is enforced by `FcTblPackageBoundaryTests` — update baselines intentionally when owned public
  surfaces change
- **Pacts:** CI **fails on a stale pact diff** (`tests/.../Shell.Tests/Pact`) — regenerate and commit
  intentional contract changes
- **Shared-catalog Governance (GOV-1, 2026-07-19):** `Gate 2b`'s catalog-compatibility checks
  (`InfrastructureGovernanceTests.CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds`)
  no longer pin
  historical `Hexalith.Builds` commit SHAs. They shell out to `eng/dependency_graph.py validate`, the
  single canonical semantic-policy implementation, which collects the depth-1/2
  `hexalith.dependency-graph.v1` graph from the current commit and validates every Builds-selector
  edge's **actually selected** catalog against `eng/dependency-graph-policy.json`. A compatible
  gitlink advance must pass regardless of its commit SHA; a Gate 2b failure here means a real
  semantic/policy problem, not a stale SHA constant to patch. Run
  `python3 -m unittest tests/eng/test_dependency_graph.py` for the engine's own fixtures.
  FrontComposer-local exact graph diff, root-subsumed affected-module proof/materialization, and
  release-manifest verification are implemented. Push CI emits a truthful exact-source proof binding
  the run/attempt, active base policy, and candidate graph; it does not fabricate an immutable closure
  for the shared CI workflow. Operator Release authenticates that proof for the exact current main SHA,
  enters the protected production environment, and invokes `domain-release.yml` at the approved literal
  Builds commit `3f0e3595be693fce56a37648c0bd0f89390f5fd3` with the identical execution input.
  FrontComposer does not mirror the selected Builds catalog's `Hexalith*Version` point values in
  `selected_catalog_required_properties`; a Builds gitlink re-pin therefore needs no local
  property-policy edit when retained package, structure, ownership, and affected-build checks pass.
  Every name in `selected_catalog_required_property_names` is nevertheless mandatory and must occur
  exactly once as a literal, global MSBuild property directly inside a top-level `PropertyGroup`.
  Either an unconditional declaration or the canonical self-default condition (`'$(Name)' == ''`)
  is allowed; properties under `Target`, `Choose`, conditional/nested groups, or other containers fail
  closed.
  EventStore, Memories, and Parties catalogs use presence-only
  `selected_catalog_required_package_names` plus the existing no-local-override owner check; they do
  not pin sibling package versions. `frontcomposer-catalog-v1` keeps exact
  `selected_catalog_required_packages` pins.
  The immutable Builds Release execution coordinate is a separate contract: whenever that approved
  coordinate changes, update in lockstep `release.yml` `env.BUILDS_EXECUTION_SHA`, the
  prepare-candidate checkout `ref`, `HEXALITH_BUILDS_EXECUTION_SHA`, `uses:@`, and
  `builds-execution-sha`, plus the `release-evidence.yml` Builds checkout `ref`. The catalog gitlink
  may advance without rewriting those execution pins.
  Follow the [two-phase AD-13 Builds pin procedure](planning-artifacts/architecture.md#ad-13-builds-pin-activation).
  Land authorizations for both the current and exact future workflow closures first. Move the pins
  only in a later push, after verifying the future caller against the policy at that push's actual base.
  A catalog-only Builds gitlink advance does not rewrite `uses:@` or `builds-execution-sha`.
- **Benchmarks** live ONLY in the separate `Shell.Tests.Bench` exe under
  `[Trait("Category","Performance")]`; use `FakeTimeProvider` for deterministic timer-driven tests
- **e2e (a11y/visual):** Playwright workspace in `tests/e2e` (`nvm use` or Node `>=24` →
  `npm ci` → `npx playwright install --with-deps chromium` for CI parity → `npm run test:a11y`;
  use `npm run install:browsers` only when local Firefox/WebKit projects are needed). The lane builds
  the `samples/Counter/Counter.Web` specimen host with `Hexalith__FrontComposer__Specimens__Enabled=true`
- **All configured tests must pass before a change is done**

### Code Quality & Style Rules

- **`.slnx` only** (`Hexalith.FrontComposer.slnx`) — never create or use a `.sln`
- **`TreatWarningsAsErrors=true` everywhere** — analyzer/style warnings fail the build; fix them,
  don't blanket-suppress (a scoped `#pragma`/`SuppressMessage` with justification only when truly warranted)
- **No third-party analyzer packages** — FrontComposer relies on the **built-in .NET/Roslyn analyzers
  + TWAE**, NOT the SonarAnalyzer/StyleCop/Roslynator stack used by `Hexalith.Commons`. Don't add them
- **`.editorconfig` scaffolding-phase severities:** `CA1062`, `CA1822`, `CA2007` are `warning`
  ("escalate once mature") but TWAE promotes them to build-breakers; `CA1014` is disabled (`none`)
- **Centralized package versions** — never add `Version=` to a `.csproj`; edit
  `Directory.Packages.props` (`PrivateAssets="all"` on analyzer/Roslyn refs lives in the project file)
- **Dependency direction points DOWN to the `Contracts` kernel** — `SourceTools` references **only**
  `Contracts` (to stay netstandard2.0-clean); `Schema` and `Mcp` stay on kernel contracts; Shell
  directly references Contracts + Contracts.UI; Testing references Contracts + Shell; CLI has no
  project references.
  Never add a reference that pulls net10-only deps into `SourceTools` or the netstandard2.0 face of
  `Contracts`
- **Package validation** is opt-in via `EnableFrontComposerPackageValidation=true` (existing-package
  baseline `1.12.0`, `Directory.Build.targets`). Contracts.UI overrides that shared baseline with its
  published `2.0.0` baseline
- **No third-party CLI framework** — the `frontcomposer` CLI uses a bespoke option parser + the fixed
  generated-output path contract; don't add System.CommandLine et al.

### Development Workflow Rules

- **Conventional Commits (required — semantic-release):** `feat`→minor, `fix`/`perf`→patch,
  `feat!`/`BREAKING CHANGE:`→major; `docs`/`refactor`/`test`/`chore`/`build`/`ci`/`style`→no release.
  Imperative, lowercase, no trailing period. **Don't use `feat` for refactors** (false minor bump +
  publish). commitlint validates the **PR title AND every commit** (husky `commit-msg` hook + CI)
- **Branches:** `feat/<desc>`, `fix/<desc>`, `docs/<desc>`. **No direct commits to `main`** — feature
  branches + PRs targeting `main`
- **Code review is mandatory per story** — run `/bmad-code-review` (adversarial: Blind Hunter / Edge
  Case Hunter / Acceptance Auditor) before flipping to Done; `/bmad-dev-story` is the main build
  command. Budget for review-found rework; **verify any CRITICAL finding before acting on it**
- **Submodules: root-declared under `references/` only** (`references/Hexalith.AI.Tools`,
  `references/Hexalith.Builds`, `references/Hexalith.Commons`, `references/Hexalith.EventStore`,
  `references/Hexalith.Memories`, `references/Hexalith.PolymorphicSerializations`,
  `references/Hexalith.Tenants`). **Never `--init --recursive`** or recurse into nested submodules;
  **never modify submodule files without explicit approval** (changes propagate across the Hexalith
  ecosystem). Debug builds use local `ProjectReference`s (`deps.local.props`); Release/package builds
  use published NuGet packages (`deps.nuget.props`). `UseHexalithProjectReferences` is the explicit
  source override; `UseNuGetDeps` remains the legacy inverse switch.
- **`docs/` is a PUBLISHED DocFX site** (Diataxis), CI-gated (Gate 2d, `pwsh ./eng/validate-docs.ps1`)
  and referenced by product code, tests, CI & fixtures — **do NOT use it as scratch space**.
  Generated/BMAD docs go to `_bmad-output/` (this file lives there)
- **Skill-corpus docs** (`docs/skills/frontcomposer/**/*.md`) are embedded into the MCP server — they
  must satisfy the front-matter + `agent-reference` section contract and are snippet/reference-validated
- **CI** (`ci.yml`, push/PR to `main`): commitlint · Gate 1 (Contracts on netstandard2.0) · Gate 2
  (full solution Release) · CLI pack+smoke · Governance & Contract tests · docs validation · unit+bUnit
  coverage · a11y/visual. Verify locally before pushing: `dotnet build -c Release` clean + default lane green
- **Release** (`release.yml`, operator dispatch from exact green `main`): semantic-release →
  build/pack/SBOM/evidence → publish the sealed unsigned `.nupkg`+`.snupkg` candidate to nuget.org +
  GitHub Release → verify NuGet.org repository signatures and non-signature package-content equality.
  `eng/release-package-inventory.json` pins the exact expected package set

### Critical Don't-Miss Rules

**Never:**
- **Never hand-edit generated code** (`obj/**/generated/HexalithFrontComposer/`) — change the
  generator or the annotated types; that path is a public contract
- **Never let an `ISymbol` escape the generator's parse stage** — it breaks incremental caching
  (keep IR pure & `EquatableArray`-based)
- **Never change `CanonicalSchemaMaterial`** (encoder / sentinel / `StringComparer.Ordinal` /
  serialization) without regenerating baselines — it silently invalidates every fingerprint
- **Never add `Version=` to a `.csproj`** — versions live in `Directory.Packages.props`
- **Never create/use a `.sln`** (`.slnx` only); **never** make per-project `dotnet test` the rule —
  FrontComposer is **solution-level + trait filters**
- **Never add copyright headers** (this repo has none) or the Sonar/StyleCop/Roslynator stack
  (built-in analyzers only)
- **Never use a GUID for `messageId`/`correlationId`** — ULIDs via `IUlidFactory`
- **Never `feat:` a refactor** (false minor bump + NuGet publish); **never commit directly to `main`**
- **Never recurse into nested submodules** (`--init --recursive`) or modify `references/Hexalith.*`
  submodule files without explicit approval
- **Never use `docs/` as scratch space** — it's the published, CI-gated DocFX site; generated docs go
  to `_bmad-output/`
- **Never commit evidence packets, captures, or files over 1 MiB** — proof is tests plus CI; record
  commands, pass/fail counts, commit SHA and CI run link in the story/spec (PRD §7). Every `evidence/`
  folder is ignored scratch; `eng/check-committed-files.sh` (pre-commit hook + Quality CI) rejects them
- **Never leave `Debugger.Launch()` in `src/**/*.cs`** — the IDE-parity suite fails on it
- **Never start the MCP server without both fail-closed gates registered**, and never accept
  `TenantId`/`UserId`/`MessageId`/`CorrelationId` from agent tool input

**Always:**
- **Always `ConfigureAwait(false)`** on awaits (CA2007 → build error via TWAE)
- **Always run tests with `DiffEngine_Disabled=true`** (else Verify hangs)
- **Always keep net10/FluentUI code out of both `Contracts` kernel targets**; UI rendering contracts
  belong in Contracts.UI
- **Always update `.verified.txt` snapshots, owned `PublicAPI*.Shipped.txt` baselines, and pacts intentionally** —
  CI fails on stale ones
- **Always build Release clean** (`TreatWarningsAsErrors=true`) and run `/bmad-code-review` before a
  story is Done
- **Always keep the dependency direction pointing down to `Contracts`** (`SourceTools` references only
  `Contracts`)

---

## Usage Guidelines

**For AI Agents:**

- Read this file before implementing any code in `Hexalith.FrontComposer`.
- Follow ALL rules exactly as documented; when in doubt, prefer the more restrictive option.
- Read root `AGENTS.md` / `CLAUDE.md` first, then
  `references/Hexalith.AI.Tools/hexalith-llm-instructions.md`; this file plus the BMAD docs under
  `_bmad-output/project-docs/` (architecture, api-contracts, data-models, dev/contribution/deployment
  guides) are the primary generated agent context.
- The root-declared submodules under `references/Hexalith.*` are **external dependencies** with their
  own `CLAUDE.md`/`project-context.md`, and their rules differ from this repo's (e.g. Commons uses
  copyright headers + the Sonar/StyleCop/Roslynator stack; EventStore runs tests per-project).
  **Don't apply sibling-repo rules here.**

**For Humans:**

- Keep this file lean and focused on agent needs.
- Update when the tech stack, analyzer policy, generator/IR contract, MCP gates, schema
  canonicalization, test lanes, or release pipeline change.
- Remove rules that become obvious over time.

Last Updated: 2026-08-29
