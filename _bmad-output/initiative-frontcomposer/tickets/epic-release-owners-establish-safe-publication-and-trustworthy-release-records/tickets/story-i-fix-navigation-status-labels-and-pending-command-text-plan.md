---
title: '[I] Fix Navigation, Status Labels, and Pending Command Text'
type: bugfix
ticket: '17'
created: '2026-12-14'
status: done
baseline_revision: 'afbf9f0aa388830aa4e6f89df9d71d3311a55988'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-fluent-ui-v5.md
  - references/Hexalith.AI.Tools/hexalith-ux-instructions.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2, R3, R4, R5

**Problem:** Three open UX recheck findings block Story 17.16 (OI-16): (FL-1) on Phone (<768 px) and Tablet (768–1023 px) viewports, the hamburger drawer renders no Module destinations and fails to open on Tablet; (FL-2) generated annotated-enum projection status cells render only a glyph at rest with the label hidden inside a tooltip; (F3) `FcPendingCommandSummary` tells operators "FrontComposer is checking status" even when command-status polling is disabled (`PendingCommandPollingIntervalMs=0` or `MaxPendingCommandPollingPerTick=0`), and `PendingCommandPollingCoordinator.PollOnceAsync` does not block nudge/reconnect status requests when `PendingCommandPollingIntervalMs=0`.

**Approach:** Pass the authorized navigation surface into `FcHamburgerToggle`'s drawer on Phone and Tablet with `FluentLayout.MobileBreakdownWidth="1023"` and drawer close/focus handoff; render the localized status label beside the glyph inside `FcStatusIcon` in normal and forced colors; and make `FcPendingCommandSummary`, `PendingCommandPollingCoordinator`, and `PendingCommandPollingDriver` respect both zero polling settings while preserving the mounted wrapper's acknowledgement-based AM-17 (10,000 ms) and AM-24 (configured deadline) announcements.

## Boundaries & Constraints

**Always:**
- Preserve `#fc-nav`, `data-testid="fc-shell-navigation"`, and the skip-to-navigation link as unmounted on Phone and Tablet (`FrontComposerShellTests` and `sidebar-responsive.spec.ts`).
- **Decision (FL-1 Counter route):** Keep `CounterPage.razor` (`DefaultTabId="overview"` at `/counter`) and `FrontComposerNavigation` routing unchanged. Verify both keyboard activation of the `Counter` Module tile (opens `/counter` with default `Overview` tab selected, route heading focused, single current Module) and keyboard activation of Counter's `CounterProjection` menu item from the drawer (opens `/counter/counter-projection` with `Projection` tab selected, route heading focused, single current Module), noting the route distinction in OI-16 evidence.
- **Decision (F3 polling-disabled copy):** Switch both `Pending` and `DegradedExhausted` templates in `FcPendingCommandSummary` to truthful non-polling EN/FR copy when `PendingCommandPollingIntervalMs <= 0 || MaxPendingCommandPollingPerTick <= 0`, leaving default-polling templates untouched.
- Keep `FrontComposerShell`'s 12 public `[Parameter]` properties unchanged (`FrontComposerShellParameterSurfaceTests`) and keep all `PublicAPI.*.txt` and `docs/validation/api-summary-baseline.txt` signatures backwards-compatible.
- Preserve O2 drawer Escape direct-return focus (zero `frame:body` frames, single `focusin` back to the hamburger trigger), O4 single named `role="dialog"` ("Primary navigation"), and 320×225 no-overflow/no-clipping guarantees.
- Keep `FcStatusIcon` distinct from `FluentBadge` count pills, keep `FluentTooltip` with `Positioning.After`, preserve contextual `aria-label` (`Status: {Label}` / `Statut : {Label}`), and maintain EN/FR resource key parity (`FcShellResourcesTests`).
- Base `FcPendingCommandSummary`'s polling-disabled copy strictly on `FcShellOptions` (`PendingCommandPollingIntervalMs <= 0 || MaxPendingCommandPollingPerTick <= 0`), never on `NullPendingCommandStatusQuery`, so default-options Counter.Web behavior stays intact.
- Respect `SecurityLoggingGovernanceTests` (no direct `ILogger.Log*` in hot-path polling/lifecycle files) and `FluentConformanceTests` (no legacy Fluent v4/FAST tokens, explicit `Color=` on `FluentIcon`, no scoped CSS targeting Fluent component roots directly).

**Never:**
- Do not touch terminal SignalR disconnection (`ProjectionFallbackPollingIntervalSeconds = 0`, SS-50/AM-32) — owned by Story 17.18 (`17.18`).
- Do not author or mutate OI-16 / PRD-APP-1 readiness approval records — owned by Story 17.16 (`17.16`).
- Do not modify `ColumnEmitter` to use `FcStatusBadge` or `IStringLocalizer` for enum labels (locked by `RazorEmitterBadgeColumnTests` and 5 SourceTools Verify snapshots).
- Do not commit `evidence/` directories or edit `references/Hexalith.*` submodules or CI workflows.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R1, R2 | FL-1 cold Phone (320 px) & cold Tablet (900 px) drawer | Authenticated Counter.Web at 320 px or 900 px; press Enter on hamburger | Drawer opens with `role="dialog"` ("Primary navigation"), lists each authorized Module once, excludes unauthorized orphan/policy-gated entries; keyboard activation of `Counter` opens `/counter` (default `Overview` tab) and `CounterProjection` opens `/counter/counter-projection` (`Projection` tab), focuses route `<h1>`, closes drawer, and marks exactly one Module `aria-current="page"` on reopen | Missing coordinator/JS disconnect degrades without throwing |
| R1, R2 | FL-1 Desktop (1440 px) → Phone (320 px) resize | Authenticated Counter.Web loaded at 1440 px, resized to 320 px; open hamburger | `_hamburger` registers post-`firstRender`; drawer lists authorized Modules once; Escape still returns focus directly to hamburger (O2) | Disposal clears coordinator ref safely |
| R3 | FL-2 status cell at rest (normal & forced colors) | Generated annotated-enum projection cell (`BadgeSlot` × 6) before hover/focus | Visible `@Label` rendered next to semantic `<FluentIcon>` in normal and `forced-colors: active` (`CanvasText`), single contextual `aria-label` preserved, `FluentTooltip` (`Positioning.After`) still reveals on focus/hover, no `fluent-badge` | Empty/missing header falls back to bare label |
| R4, R5 | F3 polling disabled via `PendingCommandPollingIntervalMs=0` | `IntervalMs=0`, `MaxPerTick=25`, mounted `FcLifecycleWrapper` + `FcPendingCommandSummary`, `MaxDurationMs > 10_000` | Visible & accessible summary conveys pending/unconfirmed status without claiming status checks for both `Pending` and `DegradedExhausted`; 0 `IPendingCommandStatusQuery.QueryAsync` calls (timer, nudge, reconnect); AM-17 once at 10,000 ms; AM-24 once at configured deadline | Null `IOptionsMonitor` defaults to polling-enabled copy |
| R4, R5 | F3 polling disabled via `MaxPendingCommandPollingPerTick=0` | `IntervalMs=1000`, `MaxPerTick=0`, mounted `FcLifecycleWrapper` + `FcPendingCommandSummary`, `MaxDurationMs > 10_000` | Same truthful non-polling summary copy, 0 `QueryAsync` calls, timer idle, AM-17 once at 10,000 ms, AM-24 once at configured deadline | Dynamic `OnChange` toggles copy & timer safely on non-disposed component |
| R4, R5 | F3 default polling enabled | `IntervalMs=1000`, `MaxPerTick=25` (including with `NullPendingCommandStatusQuery`) | Existing `"EventStore accepted it and FrontComposer is checking status."` copy and polling behavior unchanged | No regression to existing tests or E2E |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor` (L52, L59, L110–124) -- Add `MobileBreakdownWidth="1023"` on `<FluentLayout>`; pass drawer navigation fragment to `<FcHamburgerToggle>` only when `HasNavigation && IsSubCompactDesktopViewport`. Reuse `HasNavigation` and `IsSubCompactDesktopViewport` (`FrontComposerShell.razor.cs:339-368`).
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcHamburgerToggle.razor` (L22–45) & `.razor.cs` (L20–53) -- Accept optional `[Parameter] public RenderFragment? ChildContent { get; set; }`, forward into `<FluentLayoutHamburger>`, and register `_hamburger` in `OnAfterRender` whenever `_hamburger` reference changes (not `firstRender`-only).
- `src/Hexalith.FrontComposer.Shell/Components/Layout/LayoutHamburgerCoordinator.cs` (L15–34) -- Add `internal virtual Task HideAsync()` and optional navigation-close suppression hook so drawer closes on Module/item activation without fighting `FcRouteFocus`.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerNavigation.razor` (L62–265), `.razor.cs` (L66–72, L427–431, L518–575), `.razor.css` (L6–41) -- Detect drawer layout (`CurrentViewport is ViewportTier.Tablet or ViewportTier.Phone`), expand container to `width: 100%` without rail border/72 px clamp, keep horizontal/reflow-safe layout at 320 px, and call `HamburgerCoordinator?.HideAsync()` on tile/menu navigation while preserving `FcAnyAuthorized`/`AuthorizeView`.
- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` (L259–310, L1093) -- If Fluent drawer's 25 ms `previousActiveElement` close timer races with `focusRouteHeading`, clear `previousActiveElement` only on programmatic navigation-close (never on Escape) so O2 Escape return stays intact.
- `src/Hexalith.FrontComposer.Shell/Components/Badges/FcStatusIcon.razor` (L4–14) & `.razor.css` (L1–2) -- Render visible `<span class="fc-status-icon__label" aria-hidden="true">@Label</span>` beside `<FluentIcon ... aria-hidden="true" />` inside `<span class="fc-status-icon" ... role="img" aria-label="@_ariaLabel">`; replace bare `span` CSS selector with scoped `.fc-status-icon` / `.fc-status-icon__label` and add `@media (forced-colors: active)` `CanvasText` SVG + text rules. Do NOT edit `ColumnEmitter.cs`.
- `src/Hexalith.FrontComposer.Shell/Components/EventStore/FcPendingCommandSummary.razor.cs` (L12–18, L83–97, L142–167) -- Inject optional `IOptionsMonitor<FcShellOptions>?`, subscribe/dispose `OnChange`, and select non-polling localized template when `PendingCommandPollingIntervalMs <= 0 || MaxPendingCommandPollingPerTick <= 0`.
- `src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx` (L625–646) & `.fr.resx` (L539–556) -- Add localized EN + FR polling-disabled `Pending` and `DegradedExhausted` summary keys.
- `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` (L45–49) & `src/Hexalith.FrontComposer.Shell/Infrastructure/PendingCommands/PendingCommandPollingDriver.cs` (L57, L105–132) -- Gate `PollOnceAsync` and driver timer on `PendingCommandPollingIntervalMs <= 0 || MaxPendingCommandPollingPerTick <= 0` so nudge (`ProjectionSubscriptionService:477`) and reconnect (`ReconnectionReconciliationCoordinator:280`) also emit zero status requests.
- `tests/Hexalith.FrontComposer.Shell.Tests/` -- Update `FrontComposerShellTests.cs` (L608–633), `FcHamburgerToggleTests.cs`, `FrontComposerNavigationTests.cs`, `FcStatusIconTests.cs`, `BadgeProjectionRenderTests.cs`, `FcPendingCommandSummaryTests.cs`, `PendingCommandPollingCoordinatorTests.cs`, `PendingCommandPollingDriverTests.cs`, `FcLifecycleWrapperThresholdTests.cs`, `FcShellResourcesTests.cs`.
- `tests/e2e/specs/` -- Extend `sidebar-responsive.spec.ts` (FL-1 cold 320 px, cold 900 px, 1440→320 resize keyboard navigation + heading focus + single current Module), `specimen-accessibility.spec.ts` (FL-2 all 6 status cells visible text at rest in normal & forced colors + accessible names), and `retry-and-degraded-state-handling.spec.ts` (or focused E2E check for F3 if feasible alongside deterministic bUnit proof).

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/LayoutHamburgerCoordinator.cs` -- Add `HideAsync()` and drawer-navigation-close coordination -- allows `FrontComposerNavigation` to close the drawer cleanly on activation.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FcHamburgerToggle.razor` and `.razor.cs` -- Add optional `ChildContent` forwarded to `<FluentLayoutHamburger>` and sync coordinator registration across non-`firstRender` viewport transitions -- fixes empty drawer and Desktop→Phone resize registration.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor` -- Set `MobileBreakdownWidth="1023"` on `<FluentLayout>` and pass `@Navigation ?? <FrontComposerNavigation />` to `<FcHamburgerToggle>` when `HasNavigation && IsSubCompactDesktopViewport` -- enables Tablet (768–1023 px) drawer open and supplies authorized navigation once on Phone/Tablet.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerNavigation.razor`, `.razor.cs`, `.razor.css`, and (if needed) `wwwroot/js/fc-focus.js` -- Render full-width reflow-safe drawer layout on Tablet/Phone, close drawer on navigation without breaking `FcRouteFocus` heading focus or O2 Escape return -- satisfies FL-1 across 320 px, 900 px, and Desktop→Phone resize.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Badges/FcStatusIcon.razor` and `.razor.css` -- Render persistent visible `@Label` next to `<FluentIcon>` with `aria-hidden="true"` inside the `role="img"` wrapper, scoped CSS classes, and `@media (forced-colors: active)` `CanvasText` rules -- satisfies FL-2 across all generated projection roles without churning SourceTools snapshots.
- [x] `src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx`, `.fr.resx`, and `Components/EventStore/FcPendingCommandSummary.razor.cs` -- Inject optional `IOptionsMonitor<FcShellOptions>?`, subscribe/dispose `OnChange`, and select truthful EN/FR non-polling `Pending` and `DegradedExhausted` summary copy when `PendingCommandPollingIntervalMs <= 0 || MaxPendingCommandPollingPerTick <= 0` -- satisfies F3 copy requirement.
- [x] `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandPollingCoordinator.cs` and `Infrastructure/PendingCommands/PendingCommandPollingDriver.cs` -- Guard `PollOnceAsync` and timer scheduling on both `PendingCommandPollingIntervalMs <= 0` and `MaxPendingCommandPollingPerTick <= 0` -- closes the nudge/reconnect status-request leak under `PendingCommandPollingIntervalMs=0`.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/**` -- Update `FrontComposerShellTests.NavigationPaneHiddenAtSubCompactDesktopViewports` and add focused unit/bUnit tests for FL-1 (drawer content, unauthorized exclusion, resize registration, hide-on-navigate), FL-2 (visible label at rest, contextual `aria-label`, tooltip, generated grid), and F3 (each zero setting independently, zero `QueryAsync` calls, non-polling summary copy, AM-17 at 10,000 ms, AM-24 at configured deadline, EN/FR parity).
- [x] `tests/e2e/specs/sidebar-responsive.spec.ts` and `tests/e2e/specs/specimen-accessibility.spec.ts` -- Add Counter.Web Playwright E2E checks for FL-1 (cold 320 px, cold 900 px, 1440→320 resize keyboard activation, heading focus, single current Module, O2 Escape preserved) and FL-2 (all 6 status cells visible text at rest in normal and forced colors + accessible names).
- [x] Record focused deterministic test commands, pass/fail counts, and tested source revision in `## Implementation Notes` / `## Verification` (and re-seal CA1707 inventory if any new test files/underscore identifiers are added) for Story 17.16 OI-16 review.

**Acceptance Criteria:**
- R1, R2: WHEN an authenticated Counter.Web operator opens the hamburger drawer on cold Phone (320 CSS px), cold Tablet (900 CSS px), or after resizing Desktop→Phone and activates Counter by keyboard, the drawer shall list each authorized Module once, exclude unauthorized Modules, open `/counter` with its default `Overview` tab (and `/counter/counter-projection` when activating Counter's `CounterProjection` menu item), move focus to the route heading, close the drawer, and show exactly one current Module on reopen.
- R3: WHEN any generated annotated-enum projection cell renders in normal or forced colors before hover or focus, the cell shall display the localized/humanized status label beside its semantic glyph and retain its contextual accessible name without using a `FluentBadge`.
- R4, R5: WHEN a mounted command wrapper receives an accepted command with either `PendingCommandPollingIntervalMs=0` or `MaxPendingCommandPollingPerTick=0` (each tested independently) and `MaxPendingCommandPollingDurationMs > 10_000`, `FcPendingCommandSummary` shall render visible and accessible pending text without claiming status checks, zero `IPendingCommandStatusQuery` requests shall execute, and `FcLifecycleWrapper` shall announce AM-17 once at 10,000 ms and AM-24 once at the configured deadline.
- R1–R5: WHEN verification completes, this plan shall record focused deterministic test commands, pass/fail counts, tested commit SHA, and applicable CI links for Story 17.16 OI-16 evaluation.

## Implementation Notes

- The narrow drawer reuses the authorized navigation surface. At CompactDesktop the hamburger supplies an empty fragment so Fluent does not copy the mounted rail into its closed drawer. Navigation closes the drawer and clears Fluent's delayed return to the opener. Escape still follows Fluent's direct focus return.
- The Counter Module tile opens `/counter` with Overview selected. The CounterProjection menu item opens `/counter/counter-projection` with Projection selected. Both put focus on the route heading and show exactly one current Module when the drawer reopens.
- Generated status cells render visible label text alongside the semantic icon. The contextual accessible name and supplemental tooltip stay on the icon wrapper, and forced-colors mode uses `CanvasText`.
- Both zero settings stop the timer and skip direct polling calls. The summary responds to shell options changes and shows localized unconfirmed copy while the mounted lifecycle retains AM-17 and AM-24. The fake-clock proof checks 9,999 and 10,000 ms from acknowledgement and a 17,000 ms configured deadline for each zero setting.

The preserved plan baseline predates the working tree at the start of this build. The repository diff from that baseline includes other committed work and concurrent edits. The verification checkouts carried the ticket paths and each checkout's recorded base.

## Plan Change Log

## Review Triage Log

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| R3 long status label in a generated desktop table | medium | patch | The status label inherits the grid cell's no-wrap rule, and the fixed-layout cell permits overflow into its neighbour. |
| R3 generated-grid and forced-color regression coverage | medium | patch | The bare type specimen uses a custom status row template. The original check measured DOM visibility and names. The generated grid needs an explicit geometry and supported system-color paint check. |
| R4 and R5 live polling option changes during a batch | medium | patch | Each entry in the reserved batch can start a request using the batch's initial settings after the monitor has disabled polling. |
| R1 through R5 tested source attribution | low | verification record | The bases were recorded but the per-run patch identities were absent. This is an evidence omission. Record the captured hashes for the tested working copies. |
| R1 and R2 archived Counter route description | false | rejected | The approved frozen plan explicitly assigns `/counter` to the Module tile and `/counter/counter-projection` to the separate menu item. The implementations and browser assertions meet that current decision. |
| R1 and R2 query-only drawer activation | medium | patch | Chromium reproduced loss of focus when selecting Counter from `/counter?filter=active`. Explicit shell navigation now focuses the reused heading while ordinary in-page updates preserve focus. |
| R1 and R2 constrained layout | high | patch | At both 1024 and 1440 px, constraining the shell to 960 px left the only populated rail hidden. The shell now uses Fluent’s mobile breakpoint callback alongside the viewport tier to move navigation into the drawer and restore it on expansion. |
| R1 and R2 late menu import | medium | patch | The drawer can unmount while its import awaits a response. The continuation now releases a late reference and stops before closing another drawer or navigating from a disposed component. |

## Design Notes

- **FL-1 single-mount discipline:** Mounting `<FrontComposerNavigation />` inside `<FcHamburgerToggle>` only when `HasNavigation && IsSubCompactDesktopViewport` guarantees Desktop and CompactDesktop never render duplicate navigation DOM or duplicate `id`s, while Phone and Tablet mount the drawer content without restoring `#fc-nav` or `data-testid="fc-shell-navigation"`.
- **FL-1 Tablet breakdown alignment:** Fluent UI 5.1.0 checks `offsetWidth <= breakdownWidth` (default 768). Setting `MobileBreakdownWidth="1023"` aligns Fluent's mobile drawer mode with `fc-layout-breakpoints.js` (`Phone < 768`, `Tablet 768–1023`, `CompactDesktop >= 1024`).
- **FL-2 single fix point:** All four projection roles (`Default`, `StatusOverview`, `DetailRecord`, `ActionQueue`/`Timeline`) emit `FcStatusIcon` via `ColumnEmitter.EmitBadgeSwitch`, so adding the visible `@Label` span inside `FcStatusIcon` fixes every generated status surface uniformly without churning SourceTools Verify snapshots.

## Verification

### Resumed Quick review

- Tested the six changed product and test files in a disposable copy of `3c1f5781c394ec56e04edae8e2619fe5dc7683d1`. The output of `git diff --binary` had SHA-256 `56880bac58236573d5124261f4d96085b6e5795c06ef5cff7fb215d77c8bc392`. Other workspace changes were excluded. These checks ran locally with no hosted CI run.
- Before the fixes, the three new Chromium cases failed on query-only activation and a 960 px shell at 1024 and 1440 px viewport widths. After the fixes, the focused commands below passed 403 Shell cases, one inventory check and 12 Chromium cases with zero failures. Both Release builds had zero warnings and errors. The new disposal case extends an existing theory, so the identifier inventory is unchanged.
- The six-spec Playwright command below with `--workers=6` passed 1,086 cases with zero failures and three existing browser-specific skips. All 18 drawer route cases, six generated status checks and 18 visual comparisons passed. Counter.Web used the test host settings on a dedicated local port. `npm run typecheck` passed on Node 24.22.1.
- The Release solution command below passed all 9,211 tests in eight modules with zero failures and zero skips. The first attempt had 35 setup-related failures. The rerun used the same patch with the pinned Builds Git history, a separate temporary directory for test consumers and normal SIGINT handling. No test filters or dependency pins changed.

### Focused local results

The focused runs used disposable checkouts of `7a86f91c847190f212c7d6ddde7d68a8a8443465` with the ticket changes applied. They ran locally, with no hosted CI run associated with this candidate.

- Release Shell test project build succeeded with 0 warnings and 0 errors. The class filter below passed 400 tests with 0 failures. The separate CA1707 seal test passed 1 test with 0 failures. The follow-up naming pass uses the repository's three-part test method convention. The CA1707 comparison against 0a2dc9ec49517bf7a3fac85287afc9da4f8bc3c3 identified eight additions and two removals, raising the test declaration count from 3,761 to 3,767. The Contracts seal matched before and after.
- The Release Counter.Web build and focused Playwright command below passed 9 Chromium tests with 0 failures on Node 24.22.1. The checks cover the three keyboard drawer paths, all six status labels in each color mode, O2, O4, and 320×225 reflow with and without text spacing.
- `npm run typecheck` passed from `tests/e2e`.

```bash
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release
testAssembly=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
DiffEngine_Disabled=true dotnet "$testAssembly" \
  -class "*FrontComposerShellTests" -class "*FcHamburgerToggleTests" -class "*FrontComposerNavigationTests" \
  -class "*FcStatusIconTests" -class "*BadgeProjectionRenderTests" -class "*FcPendingCommandSummaryTests" \
  -class "*PendingCommandPollingCoordinatorTests" -class "*PendingCommandPollingDriverTests" \
  -class "*FcLifecycleWrapperThresholdTests" -class "*FcShellResourcesTests" \
  -class "*FluentConformanceTests" -class "*SecurityLoggingGovernanceTests" -class "*FrontComposerShellParameterSurfaceTests"
DiffEngine_Disabled=true dotnet "$testAssembly" -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"

dotnet build samples/Counter/Counter.Web/Counter.Web.csproj --configuration Release
cd tests/e2e
npx --no-install playwright test specs/sidebar-responsive.spec.ts specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts \
  --project=chromium --grep "drawer keyboard navigation|generated status cells display|O2.*drawer|O4 the responsive|open navigation at 320 by 225" --workers=3
npm run typecheck
```

### Release solution lane

- The Release solution command below passed 9,163 tests across all eight test modules with zero failures or skips on SDK 11.0.100. The disposable checkout was based on 0a2dc9ec49517bf7a3fac85287afc9da4f8bc3c3 with the ticket changes applied.
- After the naming and inventory update, the focused Release build succeeded with zero warnings and errors on the same base. All 400 focused Shell tests and the CA1707 inventory test passed again. The scanner command was `dotnet run --project eng/analyzer-identifier-inventory -c Release -- . --compare <clean-base-checkout>`.

### Supplemental verification records

- The first complete Release lane used binary ticket-diff SHA-256 `fd0a4ea61dc5f471c55de22c0684cc3dec41be362a60b6571505a63b76d2646c` at base `0a2dc9ec49517bf7a3fac85287afc9da4f8bc3c3`. The focused run after the test naming and seal update used `dfe6fdd728d6a37bacc749750d524052bc5b1f3ce74e05c492606d7d85d66533` on the same base.
- The pre-review three-browser run with refreshed screenshots used binary ticket-diff SHA-256 `632902b4d8b1a8d92ff41a86b349bf04325e7da9460f2652eb28e2af5be02e2d` at base `1242ccb5da340414c6497d77db697c05a8e58c08`. `pwsh ./eng/validate-docs.ps1` and `node tests/e2e/scripts/validate-visual-baseline-governance.mjs` passed on that candidate.

### Three-browser lane and acceptance matrix

- The six Playwright specs below passed 1,077 checks with zero failures and three existing browser-specific skips on Chromium, Firefox, and WebKit. The command used `--workers=6` with Node 24.22.1 and Playwright 1.64.1 in a disposable checkout based on 1242ccb5da340414c6497d77db697c05a8e58c08.
- R1 and R2, drawer navigation. All nine keyboard route cases passed across cold Phone, cold Tablet, and Desktop-to-Phone resize. The focused Shell tests proved authorized-only drawer contents and coordinator registration. Three Escape-focus checks, three named-dialog checks, and all six 320x225 navigation reflow checks passed.
- R3, status labels. All six normal and forced-color runs passed with six distinct named statuses per run. All 18 refreshed Linux visual comparisons passed, and the pixel changes in each baseline covered only the six status rows. The [visual baseline rationale](../../../../../docs/accessibility-verification/baseline-change-rationale.md) records the before and after evidence.
- R4 and R5, polling and announcements. The mounted-wrapper theory passed for both zero settings at the 10,000 ms and 17,000 ms boundaries. Focused timer and coordinator tests verified zero queries, and the summary and resource tests covered default copy, live options changes, and EN/FR resource parity. Timer, nudge, and reconnect all call the gated coordinator.

### Post-review verification

- The final Release solution lane ran all eight modules on SDK 11.0.100 with 9,170 passed, zero failures, and zero skips. Eight TRX reports confirm that the two mid-batch reload cases, both mounted-wrapper deadline cases, and the analyzer inventory check passed. The Release run used the same base and binary ticket-diff SHA-256 as the final browser runs below.

- The final browser lane and Chromium retry both used base `1242ccb5da340414c6497d77db697c05a8e58c08` and binary ticket-diff SHA-256 `b229759d8cbc9fe615dde310d361cc52dc65f1d6f953f4afc625b3581fb8174c`.
- Across the six Playwright specs, 1,076 checks passed and three existing browser-specific cases skipped. The existing Chromium light-theme specimen focus test failed once after a 320 px resize with the focused anchor outside its scrollport. It passed unchanged in a single isolated rerun, leaving 1,077 passing cases across the two runs. From `tests/e2e` the rerun was `npx playwright test specs/responsive-accessibility.spec.ts --project=chromium --grep "narrow specimen navigation and grid retain unobscured focus in light" --workers=1`.
- The final six status test cases use the native generated grid and measure long-label line geometry and glyph width. Chromium and Firefox also verified CanvasText for the labels and glyphs. WebKit exercised the forced-colors media query and label geometry, with its forced-palette capability recorded in the test report. All 18 Linux visual comparisons passed.
- The test declaration seal was recomputed against the same base after the mid-batch reload regression, with nine additions and two removals for 3,768 tracked identifiers. The Contracts seal matched.

**Commands:**
- `DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing` -- expected: all 8 test modules pass with 0 failures (including `FluentConformanceTests`, `FcShellResourcesTests`, `SecurityLoggingGovernanceTests`, `FrontComposerShellParameterSurfaceTests`, and `AnalyzerPolicy_IdentifierInventory_MatchesSeal`).
- Focused Playwright E2E against `samples/Counter/Counter.Web` (Node 24, `tests/e2e`): `npx playwright test specs/sidebar-responsive.spec.ts specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts specs/retry-and-degraded-state-handling.spec.ts specs/route-contract.spec.ts specs/shell-chrome.spec.ts` -- expected: all FL-1, FL-2, O2/O4, and F3-compatible E2E specs pass.
- `python3 references/Hexalith.Builds/check.py` (before any push, if pushing) -- expected: exits 0.

## OI-16 Acceptance Review (2026-12-16)

Candidate `7dab8a2c175146c842087cbbae22cdb91eda4639` was tested in a clean detached checkout under `run-with-temp`, with root submodules at their recorded revisions. The Release Shell and Counter.Web builds completed with zero warnings and errors using .NET SDK 11.0.100. Local Chromium used the Counter.Web Test host, Node 24.22.1 and Playwright 1.64.1. [Hosted CI run 49529253197](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49529253197) succeeded on the same SHA. Each hosted browser report (Chromium, Firefox and WebKit) recorded all 12 matching cases passing on the first attempt.

| Finding | Focused result |
| --- | --- |
| FL-1 | Passed. On cold 320 px and 900 px loads and after resizing from 1440 to 320 px, the keyboard opens the drawer and activates both destinations. The Counter Module tile opens `/counter` with Overview selected. The CounterProjection menu item opens `/counter/counter-projection` with Projection selected. Both close the drawer, focus the route heading and show exactly one current Module on reopen. Browser checks cover duplicate destinations and Escape focus return. Shell tests cover omission of unauthorized entries. |
| FL-2 | Passed. All six labels and glyphs are visible at rest in the generated projection grid in normal and forced colors. Each status has a contextual accessible name, and a long label wraps within its cell. Chromium and Firefox verify `CanvasText` paint for text and glyphs. WebKit verifies the forced-colors media query, visibility and geometry. Its forced-palette capability is limited. |
| F3 | Passed. Testing `PendingCommandPollingIntervalMs=0` and `MaxPendingCommandPollingPerTick=0` independently shows truthful pending and unconfirmed text with zero command-status queries. The mounted wrapper announces AM-17 once at 10,000 ms from acknowledgement and AM-24 once at the configured 17,000 ms deadline. |

**UX decision (Codex, UX reviewer) — Accept** FL-1, FL-2 and F3 for this candidate based on the observed keyboard flow, visible and accessible status labels, and command copy. The board carries a flag for its stale Counter default-route wording. The approved plan's two destinations are the acceptance basis.

**QA decision (Codex, QA reviewer) — Pass.** Local Shell checks passed 416/416 and Chromium passed 12/12, with zero failures or skips. Hosted WebKit retried a separate lifecycle-wrapper warning paint test successfully. All focused cases passed without retries. The local `npm ci` completed and reported one existing critical audit finding in the e2e dependency tree.

The UX and QA decisions above supply evidence for Story 17.16 (Final Product Readiness). The Product Owner decision is recorded below.

```bash
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --disable-build-servers -m:1
assembly=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
DiffEngine_Disabled=true dotnet "$assembly" \
  -class '*FrontComposerShellTests' -class '*FcHamburgerToggleTests' -class '*FrontComposerNavigationTests' \
  -class '*FcStatusIconTests' -class '*BadgeProjectionRenderTests' -class '*FcPendingCommandSummaryTests' \
  -class '*PendingCommandPollingCoordinatorTests' -class '*PendingCommandPollingDriverTests' \
  -class '*FcLifecycleWrapperThresholdTests' -class '*FcShellResourcesTests' -class '*FluentConformanceTests' \
  -class '*SecurityLoggingGovernanceTests' -class '*FrontComposerShellParameterSurfaceTests' -noColor

dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release --disable-build-servers -m:1
cd tests/e2e
PLAYWRIGHT_SKIP_WEBSERVER=1 BASE_URL=http://127.0.0.1:5187 npx --no-install playwright test \
  specs/sidebar-responsive.spec.ts specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts \
  --project=chromium --grep 'drawer keyboard navigation|generated status cells display|O2.*drawer|O4 the responsive|open navigation at 320 by 225' \
  --reporter=list --workers=3
```

## Product Owner Decision (2026-12-16)

- Decision: The requesting Product Owner accepted Story 17.17 for FL-1 (narrow navigation), FL-2 (visible status labels), and F3 (truthful pending command text with polling disabled) on candidate `7dab8a2c175146c842087cbbae22cdb91eda4639` based on the December 16 UX and QA evidence and [hosted CI run 49529253197](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/49529253197). The Counter Module tile opens `/counter` with Overview selected. The CounterProjection menu item opens `/counter/counter-projection` with Projection selected.
- Story 17.16 (Final Product Readiness) stays open pending its remaining readiness gates.
