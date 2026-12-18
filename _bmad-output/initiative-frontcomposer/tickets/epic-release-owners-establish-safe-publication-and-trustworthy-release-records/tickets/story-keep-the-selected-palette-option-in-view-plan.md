---
title: 'Keep the selected palette option in view'
type: bugfix
ticket: 19
created: '2026-12-18'
status: built
baseline_revision: '0d70cfeacac08d5c13d00ff218981d130bb96ed1'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2

At 320 × 225 a user can see CounterProjection while Enter opens ConfigureCounterCommand. Keep the rendered selection visible as the query, available space and active result change. Cover the keyboard journey from trigger through navigation and cancellation.

## Boundaries & Constraints

**Always** preserve the single named Fluent dialog, localized search name, combobox relationships, authorization, result order, keyboard editing, announcements and focus ownership. Exercise AE-01, AE-05 and FM-03/04 with the constrained viewport as automated coverage for the AE-02 scenario.

**Never** scroll or use a pointer to help the test, move focus to a result, or change route/state policy. Story 17.24 owns fresh Windows Firefox/NVDA and actual 400% browser zoom on the reviewed candidate. Leave OI-16 open and Story 17.16 pending. Story 17.25 owns the decision.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Failure to detect |
|----|----------|---------------|-------------------|-------------------|
| R1, R2 | Open and search | Enter from trigger, type `counter` at 320 × 225 | Query focused, CounterProjection selected | Clipped hint, horizontal overflow |
| R2 | Reverse | Down, Up, Down | ConfigureCounterCommand, CounterProjection, ConfigureCounterCommand | Stale or clipped selection |
| R1, R2 | Reflow | Narrow to `configure`, restore `counter`, resize while open and immediately use arrows | Visible active row follows results and keys | Stale scroll offset or lost input focus |
| R2 | Activate | Enter on visible ConfigureCounterCommand | Configure Counter route and focused heading | Wrong destination |
| R1 | Cancel | Reopen from trigger, search, Escape | Focus returns to the invoker | Focus falls back to body |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor` and its scoped CSS own the FluentStack and single-line placeholder. Reuse PaletteSearchPlaceholder from the Shell resources for wrapping text.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcPaletteResultList.razor.css` owns the results container and inset outline.
- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` resolves the current option inside registerPaletteAccessibility. Preserve shadow input replacement, reflection fallback and unregister cleanup.
- `tests/e2e/helpers/responsive-accessibility.ts` demonstrates composed ancestor clipping. Avoid helpers that refocus the target.

## Tasks & Acceptance

- [x] `tests/e2e/specs/palette-native-accessibility.spec.ts` reproduce the original failure and test the matrix using page keyboard input and passive geometry measurements.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor`, `FcCommandPalette.razor.css` and `FcPaletteResultList.razor.css` keep search and full hint visible while results scroll independently.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` reveal the selected option on render and resize, with cleanup on unregister.
- [x] Run the focused checks and record the results here.

**Acceptance criteria**

- R1 — While the palette is open, the query shall keep keyboard focus during arrow navigation.
- R1 — When results reflow, the full search hint shall remain readable without horizontal page scroll or loss of actions.
- R2 — After each arrow, the visible selected label shall identify the query's active descendant.
- R2 — When selection changes or the viewport resizes, the entire active option and indicator shall fit the results scrollport, every clipping ancestor and the viewport.
- R2 — When Enter activates the selection, the shell shall open its canonical destination and focus its route heading.
- R1 — When Escape cancels the reopened search, the invoker shall regain focus.

## Implementation Notes

Before edits, the isolated Aspire AppHost started, reported resources and stopped. The Release Counter sample in a run-with-temp copy reproduced the PR #137 bounds in Playwright Firefox on Linux. At 320 × 225 after counter and Down, ConfigureCounterCommand occupied y=232–280, the root scrollport y=60–189 and CounterProjection y=160–188. The checkout already contains unrelated work and a modified Builds gitlink, approved to preserve in place. For new disposable checks, run-with-temp with a copy of tracked files excluding gitlinks avoids the large ignored artifacts tree.

The search name now doubles as a visible wrapping hint. The existing active-descendant synchronization reveals the current row inside the results pane and disconnects its resize observer during teardown. In the final Firefox probe the selected command occupied y=151–179 inside the y=119–179 pane. Local screenshots are in the ignored TestResults/story-17.19 directory.

## Plan Change Log

## Review Triage Log

Quick review found one high and one medium issue, with zero low, false or uncertain findings.

| Finding | Verdict | Disposition and evidence |
|---|---|---|
| R2, results after denied activation | High | Patch. The reducer retains selection and results. A Firefox layout probe inserted the unavailable heading, then used Tab and Down. The 16 px pane clipped a 28 px row. The compact focusable denial now takes the title space. Disposable Firefox and Chromium probes injected a denial and verified Tab, arrows and Escape. |
| R1, focus visibility assertions | Medium | Patch. The journey checked the input host rectangle and only focus state at the route heading and trigger. The regression now measures the search underline wrapper, heading and trigger with its outline and shadow without changing focus. |

## Design Notes

Use the existing rendered active descendant as the single source for geometry and accessibility. Adjust only the results scroll position when necessary. Verify actual browser layout across engines, including the Fluent dialog's shadow tree.

## Verification

2026-12-18 · Linux, Node 24.22.1 and .NET 11.0.100, working changes over `0d70cfeacac08d5c13d00ff218981d130bb96ed1` in a `run-with-temp` copy with the local Builds package catalog and e2e helper. The keyboard regression reproduced the original clipping before the fix. It now checks the full hint, selection outline and label against the viewport and composed clipping ancestors, including after reopening with a current-context label.

- `dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release` passed with zero warnings and errors.
- In `tests/e2e`, `npm ci` and `npm run typecheck` passed. npm reported one critical audit finding in the existing `cross-spawn` dependency. Dependencies were unchanged.
- `npx playwright test specs/palette-native-accessibility.spec.ts --workers=1` passed 15/15 across Chromium, Firefox and WebKit.
- `npx playwright test specs/route-contract.spec.ts --project=chromium --grep palette --workers=1` passed 4/4.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release` and `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcCommandPaletteTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcPaletteResultListTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FcPaletteTriggerButtonTests` passed 40/40 with no skips.
- `git diff --check` passed on changed source and test paths.

Story 17.24 still owns fresh Windows Firefox/NVDA and actual 400% browser zoom checks. OI-16 stays open and Story 17.16 stays pending for the Story 17.25 decision.
