---
title: 'Reset shell key filter on circuit reconnect (DW-995)'
type: task
ticket: 'DW-995'
created: '2026-12-14'
status: built
baseline_revision: 'afbf9f0aa388830aa4e6f89df9d71d3311a55988'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Deferred-work item `DW-995` tracks `registerShellKeyFilter(element)` in `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` returning early whenever `element.__fcShellKeyFilter` is already present. After an abrupt Blazor Server circuit disconnect and reconnect (where `FrontComposerShell.DisposeAsync` cannot invoke `unregisterShellKeyFilter` across the dead circuit), the marker remains on the shell root element, causing the new circuit's `registerShellKeyFilter` call to skip teardown and keep stale closure state (`announcedHeading`, `pointerHeading`, `pointerHeadingLocation`, `headingLocation`, `tabFocusPending`, `pendingInitialFocus`, `visibleHeading`, `headingLayout`, `resizeTarget`, `resizeSizes`), prior observers, and pending animation frames.

**Approach:** Update `registerShellKeyFilter(element)` to guard against missing/non-`EventTarget` inputs and cleanly invoke `unregisterShellKeyFilter(element)` whenever `element.__fcShellKeyFilter` is already set before attaching fresh listeners, observers, and closure state. Tighten `unregisterShellKeyFilter` and `__fcShellStopHeadingVisibilityWatch` so both observers always disconnect and `__fcShellFocusFrame` resets to `0`. Add deterministic browser regression tests in `tests/e2e/specs/shell-key-filter-reconnect.spec.ts` verifying zero listener/observer/rAF leaks, full closure-state reset on reconnect, and idempotency across Chromium, Firefox, and WebKit.

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js`:
  - `registerShellKeyFilter(element)`: rejects null/undefined or non-`EventTarget` objects (`typeof element.addEventListener !== "function"`); when `element.__fcShellKeyFilter` is already present, calls `unregisterShellKeyFilter(element)` before registering fresh listeners (`pointerdown`, `focusout`, `focusin`, `wheel`, `keydown`, `window` `resize`), `IntersectionObserver`, `ResizeObserver`, and closure state.
  - `__fcShellStopHeadingVisibilityWatch`: calls `intersectionObserver.disconnect()` unconditionally after `watchHeadingVisibility(null)` so idle observers are also explicitly disconnected on teardown.
  - `unregisterShellKeyFilter(element)`: resets `element.__fcShellFocusFrame = 0` immediately after `cancelAnimationFrame(element.__fcShellFocusFrame)` so no stale frame handle persists on the shell root.
- `tests/e2e/specs/shell-key-filter-reconnect.spec.ts`:
  - Server-independent Playwright regression suite serving the actual `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js` ES module via `page.route` over a minimal shell fixture.
  - `re-registering over an already-marked shell root detaches prior listeners, observers, and pending frames with zero leaks`: tracks exact `(type, listener, capture)` entries on the shell root and `window`, tracks `IntersectionObserver` / `ResizeObserver` `observe` and `disconnect` calls, and tracks `requestAnimationFrame` / `cancelAnimationFrame` across 3 consecutive `registerShellKeyFilter` calls (with active heading focus and blurred idle state) followed by `unregisterShellKeyFilter`. Proves exact listener counts (`5` on root, `1` on `window`, `0` after unregister), prior listener detachment, observer disconnection, pending frame cancellation, and complete marker cleanup.
  - `re-registering resets stale pointer and pending-Tab closure state and preserves shortcut filtering`: proves pre-reconnect `pointerdown` (cleared `announcedHeading`) and pre-reconnect `Tab` (dangling `tabFocusPending = true`) are both cleanly reset on re-registration so forward skip-link traversal works on `Tab`, confirms `Ctrl+K` and editable bare-letter guards remain intact, and verifies null/undefined/non-target/double-unregister safety.

## Review Triage Log

- Low, patched during test execution: replaced ES private field `#record` inside `page.evaluate(...)` observer subclasses in `shell-key-filter-reconnect.spec.ts` with a `WeakMap` so Playwright's transpiler does not emit `_classPrivateFieldInitSpec` helpers into serialized browser evaluation functions.
- Low, patched during self-review: removed a redundant `root.dispatchEvent(new FocusEvent('focusin'))` call in Test 1 so only the bubbling `heading` `focusin` arms `ResizeObserver` and `rAF`, added explicit detachment assertions for the replaced `keydown` handler, and exercised blurred idle teardown between registrations 2 and 3.
- Hygiene verified: all touched files (`fc-keyboard.js`, `shell-key-filter-reconnect.spec.ts`, `deferred-work.md`, and this plan) use pure CRLF line endings with no UTF-8 BOM, no `Debugger.Launch()`, no `.csproj` / `package.json` / `references/` / `.github/` edits, and clean `eng/check-committed-files.sh --staged`.

## Verification

- TypeScript check: `cd tests/e2e && npm run typecheck` — Passed (exit 0).
- Cross-browser reconnect regression tests (3x repeat across all 3 engines): `cd tests/e2e && PLAYWRIGHT_SKIP_WEBSERVER=1 npx playwright test specs/shell-key-filter-reconnect.spec.ts --project=chromium --project=firefox --project=webkit --repeat-each=3` — `18 passed (4.0s)` (6 passed per engine across Chromium, Firefox, WebKit).
- Release build: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Shell xUnit & analyzer governance tests: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellTests -class Hexalith.FrontComposer.Shell.Tests.EndToEnd.CommandPaletteE2ETests -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests` — `Total: 125, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
