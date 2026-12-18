---
title: 'Retain keyboard focus through recovery'
type: bugfix
ticket: 20
created: '2026-12-18'
status: in-review
baseline_revision: '20fa9c46c7574f09a98ad4bdf22853067a5d1e79'
route: full
route_source: auto
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R3, R4, R5

**Problem:** When the command deadline removes Start over or a projection retry replaces the error card, keyboard users can lose focus to the document and restart navigation outside their task.

**Approach:** Transfer focus locally only when the disappearing control owns it. Verify the destination, focus indicator, next Tab and status messages on the real generated surfaces.

## Boundaries & Constraints

**Always:** Preserve surviving focus, including a last-moment change. Keep scope checks, retry dispatch, lifecycle timing and single polite announcement ownership intact. Follow AE-05 and AE-09 at ordinary and zoom-equivalent sizes.

**Never:** Change the global polling defaults, focus a live region, or restore into another view. Leave wider geometry to 17.21 and speech investigation to 17.23. Keep OI-16 open. Story 17.24 owns native NVDA verification at 100% and actual 400% on the integrated candidate, recording active element, speech and next Tab with zero body landings in three attempts per path per zoom. Story 17.25 owns the decision.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R5 | Deadline | Tab to Start over after AM-17 and before AM-24 | Focus returns to a named surviving command target | Stay within the same mounted command |
| R5 | Control | Batch Increment retains focus during both transitions | No focus change | Cancel stale restoration if the operator moves elsewhere |
| R3, R4 | Query failure | Activate focused Retry with Enter | Focus transfers to a persistent named target in this projection | Never target a stale scope or another mounted projection |
| R3, R4 | Repeat render | Retry is loading or another control owns focus | Preserve the active element | No replay or additional retry |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor` removes the action prompt and active-only heading at exhaustion. The form survives.
- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` has watchLifecycleSettle, focusFirstEditableWithin and focusTarget. Reuse local targeting. The global heading fallback is inappropriate here.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` emits FcSurfaceStatus before early returns. EmitFailureShell and EmitGridEnvelopeOpen share RetryProjectionAsync. The subtitle is optional and the grid can unmount.
- `tests/e2e/helpers/owned-process.ts` supports an isolated Counter.Web Test host. The default 6.5 s confirmation would race the required 10 s threshold.

## Tasks & Acceptance

**Execution:**

- [x] `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor` — expose a count of operator-initiated load requests and exercise a repeat render of the pending result without changing focus.
- [x] `tests/e2e/specs/projection-command-announcements.spec.ts` — cover the matrix with keyboard tests, including the late move. Use the generated Counter grid with column prioritization and a dedicated 10 s / 17 s host with confirmation held past the deadline. Establish failures before fixing.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` and `fc-focus.js` — guard the Start over transfer by focus ownership, wrapper identity and exhaustion. Release tracking on focus change or teardown.
- [x] `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` and `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionFailure.razor` — associate both Retry sites with one stable named projection target. Preserve the existing callback and render branches. Check affected generated baselines.
- [ ] Review the complete diff thoroughly, address findings and rerun affected checks.

**Acceptance Criteria:**

- R5 — When the deadline removes focused Start over, the Batch Increment form shall focus Amount with its entire indicator visible and Tab shall reach Note.
- R5 — When confirmation remains unresolved, AM-17 and AM-24 shall each occur once, including in the surviving-focus run.
- R3, R4 — When Retry replaces its card, the same named projection target shall hold visible focus immediately, during loading and through a repeat render. Tab shall reach the local column control.
- R3, R4 — When Enter requests recovery after AM-30, the fixture shall observe one operator request, one loading announcement and zero idle repeats.

## Implementation Notes

The user approved the full plan. Use `run-with-temp COMMAND [ARGUMENT ...]` for build and verification workspaces, with copies and build outputs under `$TMPDIR`. Keep useful logs outside that directory. Wait for child work before returning. Concurrent submodule changes are outside this task and must be preserved. Node 24 is available under `~/.nvm/versions/node/v24.22.1/bin`.

## Plan Change Log

## Review Triage Log

### Thorough review

11 medium, 9 low, 2 false, 0 high and 0 uncertain. The rows below retain each independent review observation.

| Review | Verdict | Disposition and evidence |
| --- | --- | --- |
| Blind 1 | medium | Patch. Registration tears down listeners without another focusin on the retained node. Re-arm on the current focus. |
| Blind 2 | medium | Patch. Static wrapper content in AccessibilityScenarioControls can leave no eligible editor. Provide a named local fallback. |
| Blind 3 | medium | Defer. The original prompt also disappears on confirmation, rejection, warning or needs review. These non-deadline transitions have separate focus policies and predate this change. |
| Blind 4 | low | Patch. A failed page can retain the Retry node. Drop the persistent activation flag and use current focus ownership. |
| Blind 5 | medium | Patch. The same guard now covers a background result removing focused Retry. |
| Blind 6 | medium | Patch. Opacity alone left an extra heading in the accessibility tree. Expose it only for recovery. |
| Blind 7 | low | Patch. Check the original status node survives so replacement cannot escape the revision observer. |
| Blind 8 | low | Patch. FcSurfaceStatus can suppress individual revisions. Check politeness at insertion. |
| Blind 9 | low | Patch. Account for time already spent locating the action in the seven-second interval. |
| Blind 10 | low | Patch. Exercise a retained retry and subsequent removal in the browser fixture. GeneratedProjectionAnnouncementTests independently covers inline page routing, multiple offsets, failures and success. |
| Blind 11 | medium | Patch. Exercise focus movement before the response, replacement and ownership loss. |
| Blind 12 | low | Patch. Exercise teardown with an armed watcher. An empty marker alone could not detect leaks. |
| Edge 1 | medium | Patch. Register on an already focused action and test a second registration. |
| Edge 2 | medium | Patch. When local targeting fails, keep focus inside the exhausted command. |
| Edge 3 | low | Patch. Require polite delivery for the counted status mutations. |
| Verification 1 | medium | Patch. Replace a captured target with the same ID and verify no focus crosses to the replacement or a sibling. |
| Verification 2 | medium | Patch. Move focus during Retry activation and check the survivor through the next render. |
| Verification 3 | low | Patch. Measure the submit ring while the action prompt is present as well as after exhaustion. |
| Verification 4 | medium | Patch. Reconnect while the recovery control is focused and exercise removal. |
| Alignment 1 | false | The browser criterion checks focus during the removal turn. The microtask sample runs before the next frame and the geometry check follows layout. No uninterrupted paint claim is made. |
| Alignment 2 | false | Native speech and actual zoom are explicitly reserved for 17.24. Browser focus repair can observe body transiently within the mutation turn. |
| Alignment 3 | low | Patch. Add scope and adjacent-view checks to complement the generated view and repeat-render cases. |

## Design Notes

Reuse Shell keyboard focus and scroll handling. Keep the projection target outside conditional content and separate from status text. Verify the active element at replacement as well as after rendering settles. Measure full indicator geometry with expectFocusVisible at 1280×900 and 320×225. These are browser regressions only.

## Verification

- `dotnet build samples/Counter/Counter.Web/Counter.Web.csproj -c Release` builds generated views for the Playwright host.
- From `tests/e2e/` on Node 24, run `npm ci`, `npm run typecheck` and `npx playwright test specs/projection-command-announcements.spec.ts --project=chromium --project=firefox`. Require both recovery paths and existing cases to pass.
- `git diff --check` must report no whitespace errors. Check relevant Shell and SourceTools tests for changed rendering contracts.
