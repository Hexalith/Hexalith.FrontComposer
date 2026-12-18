---
title: 'Expose the whole Metadata cell and focus rings'
type: bugfix
ticket: 21
created: '2026-12-18'
status: built
baseline_revision: '9e2809a4114ef50ccea81983924aefbc6b444ced'
route: full
route_source: pinned
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R3, R5

**Problem:** The grid exposes only 248 of 800.9 CSS pixels of focused Metadata. The Start over and Disconnected indicators lose edges. The existing D2 check accepts partial exposure.

**Approach:** Fit the diagnostic within the labelled grid, reserve space for Fluent focus indicators and verify actual keyboard navigation before any test helper can scroll.

## Boundaries & Constraints

**Always:** R1, R3, R5 apply at 320×225 and 1280×900, including forced colors. Preserve diagnostic content, keyboard order, sticky headers, row measurement, Story 17.20 recovery and announcement ownership. Follow AE-01, AE-02 and AE-05.

**Never:** Accept a partial target, force focus onto the stop under test, or change lifecycle timing. Leave fresh rows to 17.22 and speech to 17.23. Keep OI-16 open. Story 17.24 records native Firefox at actual 400% on the integrated candidate, including each target, ring and clipping boundary. Story 17.25 owns disposition.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R3 | Generated grid | Arrow into Metadata | Cell and ring fit below sticky header | Fail on any lost edge |
| R3 | Diagnostic | Tab, Shift+Tab, Tab, Enter | Link and cell remain exposed on return, keyboard opens documentation | Check the actual popup destination |
| R5 | Deadline | Tab to Start over while available | Entire ring visible, then Amount and Note remain reachable | Respect a late move to submit |
| R1 | Connection | Tab from Reconnecting to Disconnected | Whole button and ring clear of adjacent controls | Fail on overlap or page overflow |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/ColumnEmitter.cs` emits `fc-col-unsupported`. The Shell's `FcFieldPlaceholder.razor` supplies the text and new-tab link. Reuse those hooks.
- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js` measures growing rows and accounts for sticky headers. `fc-keyboard.js` schedules reveal and registers `fc-focus.js` recovery. Preserve ownership and teardown.
- `samples/Counter/Counter.Specimens/FrontComposerTypeSpecimen.razor.css` scopes control spacing to the parent. The connection buttons belong to a child.

## Tasks & Acceptance

**Execution:**

- [x] `tests/e2e/helpers/responsive-accessibility.ts` — combine untouched geometry with viewport pixel checks where adjacent paint is ambiguous. Retain the canonical checks.
- [x] `tests/e2e/specs/responsive-accessibility.spec.ts` — replace D2 partial visibility and cover Disconnected on the generated accessibility specimen. Establish pre-fix failures.
- [x] `tests/e2e/specs/projection-command-announcements.spec.ts` — verify Start over before removal and repeat in forced colors. Retain recovery, survivor, late-move and message checks.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css` — bound and wrap the placeholder and link using grid space. Preserve desktop and neighboring cell behavior.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.css` and `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor` — provide measured ring clearance in the prompt and connection group using Fluent layout and tokens.
- [x] Review the complete diff thoroughly, resolve findings and repeat affected checks.

**Acceptance Criteria:**

- R3 — When an arrow or reverse traversal reaches Metadata, the entire cell and indicator shall fit the labelled scrollport and viewport.
- R3 — When Tab reaches Learn how to customize this field, the link and ring shall fit both boundaries. Enter shall open the linked page.
- R1, R5 — While either button holds focus, its full indicator shall remain within the viewport and clipping ancestors, clear of sticky content.
- R1, R3, R5 — During traversal, only the labelled grid and tab strip may scroll horizontally. Each focus edge shall remain distinguishable from adjacent backgrounds.

## Implementation Notes

- Full plan approved. The isolated Aspire baseline reached Healthy for counter-web. Use `run-with-temp COMMAND [ARGUMENT ...]` with all disposable copies, package feeds and outputs beneath `$TMPDIR`. Keep useful logs in `$HOME/.local/state/frontcomposer-17-21` and wait for child work. Node 24 is at `~/.nvm/versions/node/v24.22.1/bin`. Preserve the workspace, with no staging, commits, dependency changes or submodule edits.

- The grid now gives the unsupported-field diagnostic intrinsic space, wraps its header and explanation within the grid container, and keeps sticky headers independent of measured body height. A Fluent caption fits desktop compact density. The inset cell contour replaces the dashed border during focus. The link keeps its own inset ring.
- The lifecycle prompt leaves clearance around Start over. Exhausted editors receive the Shell reveal margin. A wrapping FluentStack separates the specimen’s connection controls. The Story 17.20 focus observers, ownership checks, timing and live regions are unchanged.
- Keyboard regressions capture offsets, text ranges, clipping boundaries and viewport paint before the canonical geometry probe. Device-pixel contrast covers all four straight edges. Rounded corners use geometry. The popup test routes the exact HFC1002 URL to an offline response.
- Review patches check pinned header position and complete targets across two rows, detect hidden horizontal scrolling, verify media activation and palette replacement, and cover long titles and nested diagnostics. Comparing inset rings against both backgrounds exposed a Firefox glyph touching the contour. One pixel of top padding cleared it.

## Plan Change Log

- The required accessibility lane exposed an existing palette overlap at 320 CSS pixels with text spacing. On baseline `9e2809a4114ef50ccea81983924aefbc6b444ced`, the light and dark toolbar checks both measured the hint starting 2px above the sticky title’s lower edge. Clearing the title exposed clipping of the input’s 2px forced-colors ring. Added scoped block-start and inline padding in `FcCommandPalette.razor.css` to clear both edges. Keyboard behavior and lifecycle timing are unchanged.

## Review Triage Log

### Thorough review

0 high, 9 medium, 4 low, 4 false, 2 maybe-false. The table keeps the observations separate. The two unverified reports concern one possible issue.

| Review | Verdict | Disposition and evidence |
| --- | --- | --- |
| Blind 1 | maybe-false | Defer. Auto layout depends on materialized content. The density tests cover a real height remount but do not establish that a different virtual page with a long neighboring value will lose focus. |
| Blind 2 | low | Patch. ColumnEmitter retains the unsupported class for a custom slot. Limit header sizing to grids with the diagnostic. |
| Blind 3 | medium | Patch. The first row leaves the lower boundary untested. Exercise both directions between two real rows. |
| Blind 4 | medium | Patch. A header can scroll out of sight and still clear the cell. Check the pinned header after vertical movement. |
| Blind 5 | low | Reject. Geometry covers the full rounded bounds and painted checks span each straight side. A defect isolated to an antialiased arc would require separate shape sampling and is unlikely in these controls. |
| Blind 6 | medium | Patch. The outer pixel alone cannot detect an inset stroke against identical inner paint. Include the interior adjacency. |
| Blind 7 | medium | Patch. DOM text remains available when the explanation overflows. Measure its visible bounds. |
| Blind 8 | low | Patch. Verify forced-colors activation and distinguish WebKit media emulation from palette replacement. |
| Edge 1 | medium | Patch. ColumnEmitter accepts long identifiers. Allow unbroken title text to wrap within the capped header. |
| Edge 2 | false | Reject. The measured controls all have space around them. Grid padding and the inset outlines keep the sample inside the viewport. The button rows have additional clearance. An unavailable exterior pixel would fail closed. |
| Edge 3 | medium | Patch. RenderSlotField permits a wrapper around default content. Its nested link could inherit the grid's nowrap rule. |
| Edge 4 | maybe-false | Defer with Blind 1. Width redistribution is expected to let the full diagnostic fit. A harmful remount needs a varied virtual page and active-element trace. |
| Verification 1 | medium | Patch. The overflow inventory misses hidden horizontal scrolling. Check offsets through keyboard navigation, including a negative fixture. |
| Verification 2 | medium | Patch. Exercise the second row in the short grid and require the header to stay pinned. |
| Alignment 1 | medium | Patch. Compare scroll positions across keys. The deadline case also checks a late move and the removal turn. |
| Alignment 2 | false | Reject. The resting-paint probe blocks focus events and restores with preventScroll after the untouched screenshot. The measured and restored bounds must agree. |
| Alignment 3 | low | Patch. Extend the single-row traversal. The separate compact test already checks measured ItemSize, remount recovery and density restoration. |
| Alignment 4 | false | Reject. The test verifies keyboard activation and the exact destination. Live documentation availability is outside the story. The corner limitation is recorded above. |
| Alignment 5 | false | Reject. The extra palette spacing corrects a reproduced ring failure in the required accessibility lane. No palette behavior changed. |

## Design Notes

Use shared browser assertions for all four targets. Capture paint before any focus simulation. Keep layout fixes scoped to the owning surface. A narrow viewport provides automated reflow coverage only.

## Verification

- Use `run-with-temp` for disposable verification. Build with `dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release`.
- In `tests/e2e` with Node 24 run `npm ci`, `npm run typecheck` and `npx playwright test specs/responsive-accessibility.spec.ts specs/projection-command-announcements.spec.ts specs/shell-key-filter-reconnect.spec.ts --project=chromium --project=firefox`. Run the repository accessibility lane with `npm run test:a11y`. Require all applicable regressions to pass.
- Run `git diff --check` and confirm the tested sources match the working files.

### Local verification after review

At baseline `9e2809a4114ef50ccea81983924aefbc6b444ced` plus the working changes, Linux, SDK 11.0.100, Node 24.22.1 and Playwright 1.64.1. All disposable jobs used `run-with-temp`. No CI or native verification claim.

- Initial regression run on unchanged product code failed 21 of 24 checks. The narrow cell exceeded its region, adjacent buttons covered Disconnected and the message bar cut off the lower Start over edge.
- Counter.Web Release build passed with zero warnings and errors. `npm ci` and `npm run typecheck` passed. npm reported one critical audit finding in the existing dependency tree. No dependency changes.
- The verification command for the three specs above with `--workers=6` passed 659 with one existing Firefox bevel-rendering capability skip. All new checks, late movements, survivor cases, Amount to Note, retry, reconnect and announcement checks passed.
- `npm run test:a11y -- --workers=5` passed 432 of 432 including the six unchanged image baselines. A prior concurrent run intermittently failed the light degraded-state text inventory. Six isolated repeats and the final full run passed.
- `npx playwright test specs/fc-tbl-contract.spec.ts --project=chromium --workers=3` passed 4 of 4. Targeted review checks across Chromium, Firefox and WebKit passed 42 responsive and 36 deadline cases, plus three disposable slot-rendering probes. The palette adjustment also passed all 15 palette accessibility checks and six short-height denial probes. These runs overlap.
- All seven source and test files matched the final tested copy by SHA-256. `git diff --check` passed. The working tree includes the plan and one deferred investigation into variable content during desktop virtualization.
- WebKit only emulates the forced-colors media query. OI-16 stays open for Story 17.24’s integrated native verification, including Firefox at actual 400%, and the Story 17.25 decision.
