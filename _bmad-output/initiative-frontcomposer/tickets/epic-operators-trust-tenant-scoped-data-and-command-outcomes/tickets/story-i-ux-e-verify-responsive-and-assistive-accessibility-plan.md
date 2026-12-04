---
title: "Story 13.6: Verify Responsive and Assistive Accessibility"
type: "feature"
created: "2026-10-15"
status: "done"
route: "dispatch"
review_loop_iteration: 3
baseline_commit: "3c8679628ebdb8995afc09f712a04fcde623695c"
context: ["{project-root}/AGENTS.md", "{project-root}/_bmad-output/initiative-frontcomposer/archive-v6/epic-13-context.md"]
ticket: 6
story_id: "13.6"
story_key: "13-6-i-ux-e-verify-responsive-and-assistive-accessibility"
v6_source: "_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md"
baseline_revision: "3c8679628ebdb8995afc09f712a04fcde623695c"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Existing specimen checks do not establish AE-01–AE-09 across changed operator surfaces. The axe defaults omit WCAG 2.2, simulated zoom permits page overflow, and manual assistive/device evidence is missing.

**Approach:** Extend existing browser/component lanes, correct demonstrated accessibility failures, and assemble one candidate-bound result referencing reused and new evidence for shell, Home, navigation, tabs, toolbar, projection/detail, form, lifecycle, palette and dialogs.

## Boundaries & Constraints

**Always:** Follow canonical UX-AE-1/UX-VC-1/UX-RM-1. Preserve Fluent V5 ownership, nine typography mappings/version 3.1.0, default 32px compact rows, truthful virtualization, 72px/48px rails and 75rem constrained measure. Rows may grow under spacing/reflow. Preserve tenant isolation and 13.2–13.5 focus, lifecycle, speech and silent-expiry behavior. Missing human evidence leaves this story incomplete.

**Never:** Add independent palettes, type ramps, invented breakpoints, broad axe exclusions or duplicate workflows. Treat viewport resizing as actual browser zoom, DOM mutations as heard speech, or automation as manual evidence. Infer OI-16, G-4, FLUENT-APP-1 or Product approval.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior | Failure handling |
|---|---|---|---|
| AE-01–03 | 320px; actual 400% zoom from 1280px; WCAG text spacing | No loss/clipping/page overflow; only labelled grid/tab regions scroll horizontally | Record exact failing surface; fix and rerun |
| AE-04–05 | Every pointer target and keyboard stop, including active overlays | 24×24px or one evidenced permitted exception; whole target/focus ring visible and unobscured | Reject missing inventories, invalid spacing circles/equivalents |
| AE-06–08 | Both themes, forced colors, reduced motion | Required contrast; immediate text/icon/shape/focus; no essential meaning lost | Retain computed-style/state evidence |
| AE-09 | Semantics, keyboard and speech sequences | WCAG 2.2 tags; no critical findings, duplicate speech or hover-only actions | Retain scoped findings and dispositions |
| Manual | Supported AT/device journeys | Dated human observations tied to candidate and versions | Missing runs remain unperformed/blocked |

## Decisions (2026-10-15)

The user approved both recommendations and requested application.

- Missing item: retain neutral unavailable-item copy. Focus its non-live explanation only when removal of the focused detail loses focus; otherwise preserve focus and announce once through the shared polite owner. Suppress duplicate speech and repeated refreshes; cancel stale recovery after scope/navigation/operator focus changes. Reuse focus-before-replacement; AM-22 remains filter-only.
- Zero-field failure: show compact Fluent feedback beside its trigger, wrapping below when needed. Carry the existing safe outcome from hidden form to renderer; keep trigger focus and one speech owner. Retain feedback until next attempt/navigation/scope change. Accepted commands continue through the existing pending summary. No automatic retry or new dialog/service.

</frozen-after-approval>

## Code Map

- Reuse journey specs under `tests/e2e/specs/`; preserve the fresh-row live-only lane.
- `docs/accessibility-verification/README.md` and `manual-log-template.md`: human NVDA/Firefox, JAWS/Chrome, VoiceOver/Safari and tablet/phone evidence.

## Tasks & Acceptance

**Execution:**

- [x] `tests/e2e/helpers/a11y.ts`, `tests/e2e/specs/a11y-helper.spec.ts` — add and prove default `wcag22aa` coverage in both helpers without weakening existing checks.
- [x] `tests/e2e/helpers/responsive-accessibility.ts` (new), `tests/e2e/specs/responsive-accessibility.spec.ts` (new) — exercise the matrix with spacing, target exceptions, full focus/occlusion geometry, contrast and media assertions; test geometry failures with synthetic fixtures. Reuse existing journeys/artifacts.
- [x] `tests/e2e/specs/specimen-accessibility.spec.ts` — distinguish reflow from real zoom; remove overflow allowance; reuse visual/contrast proof.
- [x] `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor{,.css}`, `FcCommandPalette.razor.css`, `FcPaletteResultList.razor.css`, `FcPageToolbar.razor` in that directory — fix clipping and Fluent token ownership; preserve defaults.
- [x] `src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css`, `src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs`, `RazorEmitter.cs` in that directory — support lossless text spacing and bounded grid scrolling with truthful row sizing; update affected generator approvals and focused density/rendering tests.
- [x] `src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcExpandedRowHiddenBanner.razor{,.cs}`, `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs`, `CommandFormEmitter.cs` in that directory, `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` — implement decisions and focused regressions.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/build-records/13-6-accessibility-result.md` (new) — bind full candidate identity and sanitized references to every AE/surface; record manual journeys/outcomes, unresolved gates and opt-in UX review or authorized skip; disposition every Critical/High finding.

### Resumed implementation tasks — 2026-10-17

- [x] B1 — `tests/e2e/helpers/responsive-accessibility.ts`, `tests/e2e/specs/responsive-accessibility.spec.ts`: check text across composed ancestors/open shadow roots, detect demonstrated native-value vertical clipping, and reject or measure explicit text clips. Preserve nested scrollport and top-layer positives; add each reproduced negative and a valid positive.
- [x] B2 — same helper/spec: prevent images, positioned opaque pseudo paint and unrelated paint underneath exterior focus indicators from certifying ancestor-only contrast. Prefer a precise computed measurement where supported, otherwise fail explicitly for required pixel evidence. Preserve real Fluent controls, transparent slot/caret ownership, clipped visible paint and existing SVG/shadow negatives.
- [x] B3 — same helper/spec: inventory visible pointer-active menu checkbox/radio roles and aria-hidden controls; base minimum/spacing/equivalent checks on reachable clipped geometry. Retain all existing exception provenance and nonempty-inventory checks. Do not silently omit a clipped essential control.
- [x] B4 — same helper/spec: scale the actual indicator envelope or fail closed for demonstrated nontrivial transforms; retain normal translated Fluent controls and existing pseudo-focus clipping positives.
- [x] B5 — `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js`, responsive spec, existing missing-detail tests if needed: cancel old captures when query navigation changes the document identity. Trace duplicate ViewKey instances through the real component and group owner. Fix a reproduced physical-instance error with existing internal identity/DOM seams and no new public C# API; otherwise record the exact refutation/remaining uncertainty. Preserve co-mounted single-speech/focus ownership, handoff, cancellation and scope disposal.
- [x] B6 — `tests/e2e/scripts/a11y-state-evidence.test.mjs`: use node:path basename and node:url fileURLToPath for platform-native paths; retain the existing retry/CLI behavioral assertions and run all twelve Node tests. Do not claim Windows execution on Linux.
- [x] Evidence — update this spec's implementation/review notes and `../../../archive-v6/build-records/13-6-accessibility-result.md` with current candidate hashes, exact commands/results, every regression disposition and remaining manual/platform/owner/visual/catalog gates. Reuse the existing evidence lane at `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/`; preserve all historical packets.

Given these reproduced counterexamples, when the helper regressions execute on all three engines, then invalid evidence fails and corresponding valid cases pass without weakening thresholds or approved snapshots. Given component-level reproduction/refutation, when duplicate recovery is assessed, then its disposition cites that proof. These bounded checks supplement the original acceptance criteria; required manual observations and catalog/visual gates stay open.

### Native browser-zoom continuation — 2026-10-25

The user supplied no manual logs and requested that the agent perform available checks. Current base: `80782afc7fc2fd33ee365d4601cb6b5e91d215fa`. Human AT/device requirements are unchanged; machine observations must be labelled automated.

The isolated headed Chromium probe uses a temporary extension's `chrome.tabs.setZoom` in automatic per-tab mode, with viewport emulation disabled. It verifies a 1280×900 reference at DPR 1, then actual 400% browser zoom: 320×225 CSS pixels at DPR 4, unchanged outer width 1280, CSS zoom 1 and visual viewport scale 1. Fourteen cases reuse the existing helper and keyboard-cycle implementation: five page surfaces with/without combined spacing, plus palette/settings with/without spacing. Initial result: 2 passed / 12 failed; the palette cases pass. All ten page cases pass text-clipping, bounded horizontal scrolling, target inventory and blocking WCAG 2.2 axe checks, but fail focus geometry. Settings fails target inventory and focus geometry.

The Home diagnostic reproduces focus clipping independently with and without spacing. Native zoom wraps the mobile header to 157px (165px with spacing); the footer consumes 36px, leaving `.fc-shell-content` only 32px (24px with spacing). The focused Home card button is 88px/101px tall. Explicit `scrollIntoView` cannot expose it within that scrollport. Unclipped CDP viewport screenshots confirm actual obscuration. The first probe's Playwright viewport screenshots capture only a top-left portion under native zoom and are not whole-viewport visual evidence. Raw results remain local scratch under `/tmp/fc-story13-6-native-zoom-kg7smrug/`; the focused diagnostic and complete viewport captures are under `/tmp/fc-story13-6-native-diagnostic-elsiqnff/`.

Settings needs a separate production-versus-measurement disposition: focus geometry measures the whole expanded `FLUENT-ACCORDION-ITEM` host (380px/442px) although its shadow heading may own the actual focus indicator; its native-zoom target inventory also reports density-radio spacing collisions. Neither observation alone authorizes weakening a measurement or exception.

- [x] Z1 — `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor{,.css}` and relevant existing Shell layout tests: remove the demonstrated short-viewport content trap using existing Fluent layout capabilities where suitable. Preserve normal shell dimensions, typography/token ownership, rail widths, constrained measure, focus behavior and existing desktop/320px journeys. Do not invent a new breakpoint or suppress a failing helper.
- [x] Z2 — `tests/e2e/helpers/responsive-accessibility.ts`, `tests/e2e/specs/responsive-accessibility.spec.ts`: verify the actual delegated accordion focus owner and reachable density-radio geometry. Correct a demonstrated measurement defect with a valid native-control case and corresponding clipped/occluded negatives; fix a demonstrated product defect in its existing owning component. Keep all thresholds and exception provenance intact.
- [x] Z3 — same browser spec and existing specimen lane: add a narrow repeatable regression for the production short-viewport failure, verify the red control, rerun affected cases on all three engines, and rerun the actual native-zoom probe against the rebuilt owned Test runtime. Keep original failed runs separate and approved images unchanged.
- [x] Z4 — this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md`: record exact new commands/counts, current source attribution and the distinction between native browser zoom performed automatically and missing human zoom/AT/device observations. Retain the full-browser Firefox focus failure, twelve visual failures, .NET prerequisite/governance failures and independent owner gates unless new evidence actually resolves them.

**Acceptance Criteria:**

- Given each changed surface, when AE-01–AE-09 journeys run, then the matrix passes, including 1.5× line height, 2× paragraph spacing, 0.12em letter spacing, 0.16em word spacing; 4.5:1 normal text, 3:1 large text/non-text/focus; and individually justified Inline/Spacing/Equivalent/User Agent Control/Essential target exceptions.
- Given automated and dated human evidence, when readiness is assessed, then each requirement cites candidate-valid proof; actual 400% zoom, heard speech (including direct cues and silent-restore/new-message sequences) and real-device outcomes are never inferred, and missing evidence prevents completion.

### Review Findings

Code review 2026-10-16, pass 1 of 2 (`src/`, `samples/`, `.github/`, `docs/` of `3c867962..HEAD`; `tests/` pass pending).

- [x] [Review][Decision→Patch, applied] Home route title now neutral `HomePageTitle` ("Home"/"Accueil") [src/Hexalith.FrontComposer.Shell/Components/Pages/FcHomeRouteView.razor:11]
- [x] [Review][Decision→Defer] No code change; verify that a tenant switch recreates the renderer (hidden zero-field feedback scope-change clearing) although Decision 2 says "retain until next attempt/navigation/scope change"; confirm whether renderer survives scope change before adding a clear [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs]
- [x] [Review][Patch] Hard-coded English "Retry after N seconds." appended to localized hidden warning; add a resx key (en + fr) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:~1752]
- [x] [Review][Patch] `_serverWarning.Detail ?? _serverWarning.Title` at three call sites passes a whitespace Detail through, so no bar/announcement; reuse the first-non-blank chain with `CommandWarningFallback` [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:~436,~1385,~1430]
- [x] [Review][Patch] `containDialogFocus` Tab handler: `!tabbables.includes(active)` still fires when focus is on a light-DOM child of fluent-dropdown/combobox, so Tab jumps to the first control; treat owned children as in-list [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:~291]
- [x] [Review][Defer] `await Task.Run(cancellation.Dispose)` is still awaited, so a blocked provider callback may still delay completion — deferred: maybe-false; settle by checking whether `EventStoreClientTests` blocking-cleanup tests (:1246, :1361) assert the returned task completes before dispose finishes
- [x] [Review][Defer] `observeRowMetrics` MutationObserver on `documentElement` forces row re-measure on any style/class change — deferred: maybe-false/perf; settle with a profile of a multi-grid page
- [x] [Review][Defer] Detail-focus tracker eviction at 32 and per-render JS import in `FcExpandedRowHiddenBanner` — deferred: unlikely at realistic counts
- [x] [Review][Defer] `AccessibilityScenarioControls.SetConnection` can await a cancelled/stale `_pageCompletion` — deferred: Counter specimen fixture only
- [x] [Review][Defer] Forced-colors `--colorNeutralForeground*` override on `.fc-shell-root` vs "no Fluent theme redefinition" rule — deferred: maybe-false; scoped to forced-colors, owner to confirm the exception

#### Rejected

- Thread-safety of `AccessibilitySpecimenState`, hard-coded specimen deny reason, `FcStatusIcon` bare `span` selector, global `fluent-tablist`/`[data-fc-datagrid]` CSS, disabled-option opacity removal, 40rem specimen breakpoint, rationale-doc evidence gaps, duplicate-sequence in renderer lambda, missing-episode re-announce, manual-evidence docs not updated, focus-return rework, unlabelled scroll: low/speculative or refuted by cited tests/forced-colors affordance; no demonstrated harm.

#### Pass 2 (`tests/`)

- [x] [Review][Decision→Patch, applied A: run id shared via quality.yml env] Evidence validator not bound to the current run: `validate-a11y-artifacts.mjs:60` passes `expectedEngine` but never `expectedRun`, so a complete stale run in the artifact directory can satisfy the gate while the current run is partial (AC2 "candidate-valid"); `FC_A11Y_EVIDENCE_RUN_ID` is a per-process UUID, so the validator process cannot see it without a handoff [tests/e2e/scripts/validate-a11y-artifacts.mjs:60]
- [x] [Review][Decision→Patch, applied A: AddAccessibilitySpecimenSeams + theory test] Only the command-service seam of the Counter Test-host replacements (authorization evaluator, page loader, admission gate, auth-state provider in `Program.cs:102-114`) has a gating test; moving them out of the `IsEnvironment("Test")` block fails nothing [samples/Counter/Counter.Web/Program.cs:102]
- [x] [Review][Patch] `a11y-state-evidence.test.mjs` splits light/dark with hard-coded `i = 58`; derive from the state list [tests/e2e/scripts/a11y-state-evidence.test.mjs:49-54]
- [x] [Review][Patch] `MissingWithoutFilterEvidenceShowsNeutralReasonAndDoesNotAnnounceAm22` now asserts the reason is spoken once; rename (confirm `AnalyzerPolicy_IdentifierInventory_MatchesSeal` after) [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs:~64]
- [x] [Review][Defer] AE-01..03 actual 400% browser zoom is not exercised (only viewport reflow) — deferred: manual/owner evidence lane, must stay "unperformed" in the result file
- [x] [Review][Defer] "Only labelled grid/tab regions scroll horizontally" is never asserted (only page overflow) — deferred: new inner-scroller inventory helper, own story
- [x] [Review][Defer] Keyboard-cycle proof covers only palette and settings; destructive alertdialog, abandonment warning, filter popover, view menu lack it; `verifyKeyboardCycle` resumes via programmatic focus at boundaries — deferred
- [x] [Review][Defer] 320px reflow loop checks text clipping only with text spacing on — deferred
- [x] [Review][Defer] `Essential` target-exception kind accepted on non-empty strings alone; stale exceptions not flagged when the target already conforms (`used.add` on match) — deferred
- [x] [Review][Defer] Decision 1/2 scope-change cancellation and clearing untested (no tenant-switch case) — deferred with pass 1 scope-change item
- [x] [Review][Defer] No fr-culture assertion for `RetryAfterSeconds`; Test-only seam registrations lack negative-environment test if D2 resolves to rename — deferred

##### Rejected (pass 2)

- `AnalyzerPolicy_IdentifierInventory_MatchesSeal`: refuted, run green locally against the current tree.
- Reflection/`closeAfterJoin!`/`VerifyInvoke` diagnostics, hard-coded evidence literals (`heardSpeech: not observed` is explicit), icon-sampler shape/alpha corners, multi-dialog selection, `settlePaint` no-throw, route-rewrite pattern guard, `expectTextContrast` colour parsing, behaviour-change notes, trait addition, style nits: speculative or no demonstrated harm.

#### Pass 3 (`src/` + `samples/Counter`, re-review 2026-10-18)

- [x] [Review][Patch] (applied: clear moved after the admission check; 2 snapshots updated, CommandFormEmitterTests 68/68) Hidden zero-field `SubmitAsync` awaits `PresentHiddenOutcomeAsync(null)` (an `InvokeAsync` into the parent) before the synchronous idle/terminal state guard, so two rapid activations can both clear feedback and both read an idle lifecycle; run the state guard first, then clear the outcome [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:~1314]
- [x] [Review][Defer] Zero-field inline branch emits the button/form/bar inside the new `FluentStack` `ChildContent` lambda using the outer `seq++`, so sequence numbers may differ per child re-render — deferred: maybe-false (same pattern as existing popover/card lambdas); settle with a bUnit/Playwright re-render that asserts the trigger button keeps focus and identity across a hidden-outcome update [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs:981-1034]
- [x] [Review][Defer] `HandleRowMetricsAsync` silently drops a height when `defaultHeight` mismatches the current density, yet `fc-datagrid.js` marks it `acknowledged` on promise resolution, so JS will not resend until the height changes — deferred: maybe-false (transient during density switch); settle by switching density with a wrapping-row grid and asserting `data-fc-grid-item-size` converges [src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:~2507, src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js:~1746]
- [x] [Review][Defer] Hidden-form rejection paths call `PresentHiddenOutcomeAsync(..., announce:false)` into an `aria-live="off"` bar — deferred: maybe-false; confirm the lifecycle wrapper speaks exactly once for a rejected zero-field command (no silence, no double speech) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:~2230,2257]
- [x] [Review][Defer] `FcExpandedRowHiddenBanner` Dispose can leave `_missingFocusModule` set while an in-flight `OnAfterRender` uses it (possible `ObjectDisposedException`) and a stale `focusReplacementHeading` with the same `_recoveryKey` can delete a newer episode's captured focus — deferred: maybe-false; settle with a bUnit case that disposes mid-import and a Playwright case with two consecutive missing episodes

##### Rejected (pass 3)

- Already dispositioned in pass 1 (Task.Run dispose, `observeRowMetrics` global observer, tracker eviction at 32, `_pageCompletion`, forced-colors tokens, status-icon `span` selector, global tablist/datagrid CSS, retry-after resx): duplicates.
- 480px lifecycle-bar breakpoint: spec note cites Fluent's multiline message-bar breakpoint; not an invented layout tier.
- Always-focusable grid region (`tabindex="0"`): intended for scrollable-region accessibility; low.
- Retry text "0/1 seconds": pre-existing wording, only moved to resx; low and non-trivial fix.
- Radio-group Tab boundary in `containDialogFocus`: radios are never last in the only radio-bearing dialog (settings has trailing action buttons); latent.
- Specimen/Test-only seams (`Action<bool>` resolution, fake-auth replacement, `Select` throwing, cascading RenderContext, scenario toggle query), `PresentHiddenOutcomeAsync` claim race, and palette 11px→12px token change: Test-host or specimen fixtures, or negligible.
- Missing tests in this diff: refuted, tests are in the `tests/` group (pass 2) and Verification Gap found no gaps.

#### Pass 4 (`tests/` since pass 2 + `src/` fix delta, 2026-10-23)

Scope: `fc0cfaeb..386ec94f` over the 25 Story 13.6 test files plus `02626ead..386ec94f` for `CommandFormEmitter.cs` and the specimen CSS (27 files, +3,877/−319). Evidence packets, spec/ledger narrative and unrelated sync files are excluded; `FrontComposerShellTests.cs` lines 128–153 belong to Story 15.2 (`e08a8ab4`). Four layers returned 41 raw findings (`R4-A/V/B/E#`); each verdict is in the Review Triage Log.

- [x] [Review][Decision→Patch, chosen 2026-10-23: clear on blocked attempts too; applied] Blocked activation leaves the earlier hidden outcome visible — since `9265b09f` the null clear runs only after admission, so a state-guard or admission denial (`PendingCommandAlreadyExists`, `AdmissionAlreadyInProgress`, policy) announces AM-20 through `_blockedOutcome` while the renderer's visible bar keeps the previous attempt's text (for example "Retry after 17 seconds."). Decision 2 retains feedback "until next attempt"; the emitter itself calls a blocked submission an attempt. `EarlierHiddenOutcomeIsClearedOnlyByAnAdmittedAttempt` pins the current behavior. Decide whether a denied activation clears the prior hidden outcome; clearing inside the denial branch does not reintroduce the pass-3 race (R4-A1) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:1333]
- [x] [Review][Patch] (applied) The ordinary warning bar repeats `CommandWarningFallback` as both title and body when Title, Detail and EntityLabel are all blank, so the sentence shows twice and the implicit status region speaks it twice; omit the body sentence when the title already carries the fallback, keep the RetryAfter line, and update `OrdinaryBlankWarningUsesSafeLocalizedFallbackAndRetryHint` plus the two CommandForm snapshots (R4-A2, R4-B11) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:2050]
- [x] [Review][Patch] (applied) The reduced-motion fixture can pass vacuously: it asserts only an absent transition/animation under `reduce`, so an unloaded stylesheet or renamed class still passes. First assert motion under `no-preference`, then its removal under `reduce`, and assert that the `.fc-reconciliation-sweep` outline still paints (R4-A4, R4-B7, R4-E15) [tests/e2e/specs/responsive-accessibility.spec.ts:598]
- [x] [Review][Patch] (applied) The AppHost Test branch omits `Hexalith__Shell__ProjectionReconnectedNoticeDurationMs=30000` although it claims the browser lane's timings, while state evidence records `fixtureOptions` from Playwright config metadata; add the variable and pin every `webServer.env` timing in `AppHostCounterAccessibilityOverridesAreConfinedToExplicitLocalTestRuns` (R4-A5, R4-B2, R4-E14) [src/Hexalith.FrontComposer.AppHost/Program.cs:171]
- [x] [Review][Patch] (applied) Prove the admission lease is released when the parent clear callback disposes the form: add the existing settlement probe to the `disposeOnClear: true` case (R4-V1) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:87]
- [x] [Review][Patch] (applied) `visibility:hidden` on any ancestor excludes a painted `visibility:visible` descendant from the target, clipping and competing-paint inventories (a probe's visible 10px button was omitted). Test the element's own inherited computed visibility and keep the ancestor walk for display/opacity/inert (R4-E3) [tests/e2e/helpers/responsive-accessibility.ts:90]
- [x] [Review][Patch] (applied) `clippedPaint(content=true)` clips absolute/fixed text by overflow ancestors that are not its containing block, so `sample()` returns early (a probe's visible 1.2:1 escaped label produced no sample). Resolve the containing block for out-of-flow content, or fail for pixel evidence (R4-E4) [tests/e2e/helpers/responsive-accessibility.ts:1171]
- [x] [Review][Patch] (applied) `validate-a11y-artifacts.mjs` parses the report, each state JSON and the capability attachment without guards: a truncated file crashes with a stack trace, and zero or multiple capability attachments surface as "Missing actual forced palette paint". Report each as a validation error (R4-B3, R4-E13) [tests/e2e/scripts/validate-a11y-artifacts.mjs:64]
- [x] [Review][Patch] (applied) `glyphPaint` runs before the overlap test, so any unrelated `text-shadow` or text stroke on the page makes every text contrast measurement throw (reproduced by probe). Compute glyph boxes first and call `glyphPaint` only for intersecting text (R4-E1) [tests/e2e/helpers/responsive-accessibility.ts:1329]
- [x] [Review][Patch] (applied) Assert the `#fc-main-content h1` focus move (`toBeFocused`) before the `zero-accepted` evidence (R4-B8) [tests/e2e/specs/accessibility-state-matrix.spec.ts:207]
- [x] [Review][Patch] (applied) The target inventory overwrites an earlier exception failure with the limitation/clipping reason; retain every reason (R4-B9) [tests/e2e/helpers/responsive-accessibility.ts:259]
- [x] [Review][Patch] (applied) `RecordingHiddenDetailFocusModule.FocusCalls` merges `focusFirstButtonWithin` and `focusReplacementHeading`; count each identifier and assert the replacement-heading call in the co-mounted missing test (R4-B14) [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/RecordingHiddenDetailFocusModule.cs:36]
- [x] [Review][Defer] Consecutive missing episodes with an identical `ResultIdentity` share one episode group, so a stale `focusReplacementHeading` completion could pass `IsCurrentRecovery` (R4-E17) [src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcExpandedRowHiddenBanner.razor.cs:246] — deferred: maybe-false (medium if true), carried by pass 3's "two consecutive missing episodes" ledger entry, so no new entry; settle by showing that a generated view can repeat page `Identity`/`LastResultCorrelationId` across two missing episodes, then add a bUnit case.

Patches applied 2026-10-23, uncommitted (12 entries; R4-B1/R4-E12 reclassified as rejected before any change). Verification:
- SourceTools: CommandForm/CommandRenderer emitter classes 103/103; the two CommandForm approvals were updated with only the intended three hunks.
- Shell Debug: build clean; the five affected classes 214/214 (ZeroFieldFailureAccessibility, CommandRendererWrapperIntegration, FcExpandedRowHiddenBanner, FrontComposerUiAppHost, CommandTargetGeneratedForm); `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passes.
- Node evidence suite 26/26. The two new CLI cases fail against the HEAD validator.
- Browser regressions fail against the HEAD helper and pass after the fix: the three new R4 synthetic tests plus the updated offscreen-target test on Chromium, Firefox and WebKit (12 red, 9 + 3 green).
- Complete Story 13.6 browser selection against a Playwright-started Release Test host: 891 cases, 875 passed / 12 failed / 4 skipped, no retries. All 12 failures are Firefox/WebKit specimen visual-baseline height mismatches, the visual gate the result already records as open; they were not re-run on an unmodified HEAD build. TypeScript typecheck passes.
- Blocked: `dotnet build src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj -c Debug` fails with MSB3030 file locks held by another session's running Aspire AppHost, plus CS1704 duplicate `Hexalith.Memories.*` (source vs NuGet 2.27.1). No error is in `Program.cs`, and Release is not a valid AppHost configuration. The one added `.WithEnvironment` call is pinned by `AppHostCounterAccessibilityOverridesAreConfinedToExplicitLocalTestRuns`.

##### Rejected (pass 4)

- R4-A3 (low): the 320px page Tab cycle includes the offscreen skip link and runs `expectFocusVisible` on it once revealed (AE-05). The unmeasured size and contrast are low-risk (8px/12px padding, Fluent foreground/background tokens), and the skip link is not a 13.6-changed surface.
- R4-A5 sub-claim (false): the shipped 3,000ms notice is covered by `FcProjectionConnectionStatusTests`; only the AppHost lockstep survives, as the patch above.
- R4-A6 (false): the remount assertion (`ReferenceEquals` false) proves a fresh renderer whose `_hiddenOutcome` is a per-instance field, so the carried BH02 premise holds; the redundant empty-feedback check does not weaken it.
- R4-A7 (low): no aria-hidden horizontally scrolling surface exists; removing the exclusion needs a composed walk and a review of why it was added.
- R4-B1/R4-E12 (low; reclassified from patch on 2026-10-23 before any change): a two-project probe with the pinned Playwright 1.63.0 shows that the JSON reporter merges specs across projects only when the working directory is the `testDir` itself. Its merge compares an already-relative `spec.file` with `relative(rootDir, spec.file)` resolved from the working directory. Every documented invocation runs from `tests/e2e` or the repository root, so each project keeps its own spec and `spec.id` equals that project's `info.testId`; earlier three-engine replays accepted 116 rows per engine. A run launched from `tests/e2e/specs` fails closed with "Unbound" errors. Recheck on a Playwright upgrade.
- R4-B4 (false): snapshot bytes must equal the final passed attempt's own `image/png` attachment. The PNG-integrity spec records that element screenshots are not viewport-sized and scopes the contract to decodability.
- R4-B5 (low): reusing the pinned Playwright decoder without dependency changes was a recorded decision of the PNG-integrity spec. `./lib/utilsBundle` is in playwright-core 1.63.0's exports map, and an upgrade fails loudly in the Node suite.
- R4-B6 (low): a failing normal-mode geometry or contrast measurement fails its test, and the validator accepts only final passed attempts. Only the removal of an opt-in goes unnoticed, and guarding it would mean new validator rules and fixtures.
- R4-B10/R4-E7 (low): fails closed. Current exception records each match one element (density radio by value, the single abandonment breadcrumb link), and per-record staleness would also need a validator change.
- R4-B12 (low; upper-bound claim false): leaving out a cap was deliberate (R-G01: JS acknowledges every positive finite measured height), and the generated guards are pinned by approved RazorEmitter snapshots.
- R4-B13 (low): reflection is the established pattern in these suites and fails loudly; `InternalsVisibleTo` hooks would add test-only surface.
- R4-B15 (low): the seams register after quickstart/domain (`Program.cs:176`), `Replace` makes them resolve, and the Test-host browser lane exercises each one; the test's purpose is environment gating.
- R4-B16 (false): neither Shell nor Fluent 5.0.1 sets `color-scheme` on html/body (only on `.fluent-datepicker`), so both probes resolve the same Canvas; as `color` and as `background-color` it resolves to the same system color.
- R4-E2 (low): fails closed, and no current page triggers it (lanes green). A correct prefilter needs pseudo-envelope geometry, because flow pseudos can overflow their host.
- R4-E5 (low): real Fluent focus strokes against elevation layers of at most 0.28 alpha keep more than a 10:1 margin; the fix would restructure the conservative shadow bound.
- R4-E6 (low): the shell's single modal reservation prevents stacked modals, and no current surface stacks them.
- R4-E8 (low): reproduced as a fail-closed false failure, but no current surface triggers it, and a correct inline-host envelope proof is not a direct fix.
- R4-E9 (low): the evidence intentionally binds to the currently painted 320×900 state, matching its PNG. Scrolling would disturb the root-scroll/transient-state protocol, and the boundary paint uses shared Fluent tokens.
- R4-E10 (false): `ready()` applies text spacing (`accessibility-state-matrix.spec.ts:13-22`).
- R4-E11 (low): fails closed, every current page cycle passes, and deep shadow active-element tracking is nontrivial.
- R4-E16 (false): `ResolveHiddenWarningText` receives only Shell-built warnings with localized non-blank Title/Detail and no EntityLabel/RetryAfter; server warnings take the catch path.

#### Pass 5 (pass 4 fix delta, 2026-10-23)

Scope: the uncommitted pass 4 fix delta `git diff HEAD -- src tests` (15 files, +247/−54); spec and sprint narrative excluded. Four layers returned 40 raw findings (`R5-A/V/B/E#`); each verdict is in the Review Triage Log. Several entries correct the pass 4 patches themselves.

- [x] [Review][Patch] (applied) `background()` composites a `visibility:hidden` ancestor's background, which never paints, under the visible descendants that R4-E3 now samples. Two probes certified 13.08:1 and 21:1 for text whose real backdrop is white. Skip hidden layers there and in the opaque-plane proof, and extend the R4 fixture with a background-bearing hidden ancestor (R5-V3, R5-A1, R5-E4) [tests/e2e/helpers/responsive-accessibility.ts:1053]
- [x] [Review][Patch] (applied) While an out-of-flow escape is in progress, a nested absolute ancestor replaces the fixed element's viewport containing block, so a positioned overflow box re-clips the fixed text and drops its sample (probe-confirmed). Assign `outOfFlowBlock` only when not already escaped (R5-V6, R5-A2, R5-E6) [tests/e2e/helpers/responsive-accessibility.ts:1193]
- [x] [Review][Patch] (applied) Escaped out-of-flow text is composited against intermediate ancestors' backgrounds even where those boxes are not behind it. Include such a layer only when its box contains the sampled boxes; otherwise skip it when disjoint, or fail for pixel evidence on partial overlap (R5-E5) [tests/e2e/helpers/responsive-accessibility.ts:1053]
- [x] [Review][Patch] (applied) `expectNoTextClipping` still returns at a `visibility:hidden` element, so the visible descendants R4-E3 meant to include are never visited. Descend through own-visibility-hidden elements while keeping the other exclusions (R5-E14) [tests/e2e/helpers/responsive-accessibility.ts:990]
- [x] [Review][Patch] (applied) Add visibility fixtures for `focusGeometry` (painted descendant of a hidden ancestor covering the ring), `expectNoTextClipping` (clipped visible text in a hidden ancestor), competing paint, and a contrast negative control (inherited-hidden text yields no sample) (R5-V4, R5-B3) [tests/e2e/specs/responsive-accessibility.spec.ts:2138]
- [x] [Review][Patch] (applied) Overlap is now tested on glyph boxes only, so unrelated text whose shadow or stroke (not its letters) reaches the sample is skipped instead of requiring pixel evidence. Expand the glyph boxes by the shadow offset/blur and stroke extent before the overlap test (R5-B1) [tests/e2e/helpers/responsive-accessibility.ts:1364]
- [x] [Review][Patch] (applied) No test disposes the form during a blocked attempt's hidden-outcome clear; removing the new `_disposed` return would still publish "Command not run" and invoke `OnBlockedSubmission`. Add blocked (admission-busy and in-flight) disposal cases asserting nothing is published, and pin the guard in the emitter test (R5-V1, R5-B9) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:88]
- [x] [Review][Patch] (applied) No rendered test keeps `CommandWarningFallback` in the body when the server title is non-blank and Detail/EntityLabel are blank; add en/fr cases asserting title, body fallback and retry hint (R5-V2, R5-B14) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CommandRendererWrapperIntegrationTests.cs:41]
- [x] [Review][Patch] (applied) R4-A1 is proven only at the form callback. Add a renderer-level case: an earlier RateLimited outcome is visible, a blocked click removes `fc-zero-field-outcome`, AM-20 is presented once, and focus stays on the trigger with nothing dispatched (R5-A4, R5-B9) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:124]
- [x] [Review][Patch] (applied) Validator robustness: a report, state file or capability that parses to `null` or a non-object still crashes or is silently ignored; zero capability attachments still surface only as per-file "Missing actual forced palette paint" while evidence declares media-only forced colors; the unreadable-capability branch is untested (R5-A3, R5-B6, R5-E10, R5-E11, R5-E12) [tests/e2e/scripts/validate-a11y-artifacts.mjs:62]
- [x] [Review][Patch] (applied) `containingBlock` misses `will-change: translate|scale|rotate|contain`, `content-visibility` other than `visible`, and `transform-style: preserve-3d`, and accepts a positioned `display: contents` ancestor; add those direct cases. Applying `contain: paint` clipping in `clippedPaint` is pre-existing and stays out of scope (R5-E7, R5-B5) [tests/e2e/helpers/responsive-accessibility.ts:1142]
- [x] [Review][Patch] (applied) The warning bar still repeats itself when a non-blank Detail or EntityLabel equals the server Title; skip a body candidate equal to the title (R5-E2) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:2055]
- [x] [Review][Patch] (applied) The lease-release probe lacks a negative control; assert inside the clearing callback that the gate denies a probe (the lease is held) before disposing (R5-B10) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:101]
- [x] [Review][Patch] (applied) Other banner focus tests still assert the merged `FocusCalls`; assert the identifier-specific counters where the path is known (R5-B11) [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs:376]
- [x] [Review][Patch] (applied) The reduced-motion sweep-outline assertion runs under forced colors and ignores color; check a non-transparent outline with forced colors off as well (R5-B15) [tests/e2e/specs/responsive-accessibility.spec.ts:634]
- [x] [Review][Patch] (applied) `visible(element, ownVisibility = true)` has one caller, which passes `false`; drop the dead parameter and the duplicate `getComputedStyle` in `visit` (R5-B16) [tests/e2e/helpers/responsive-accessibility.ts:1067]
- [x] [Review][Defer] The AppHost Test-run timing is pinned only as source text; nothing proves that the AppHost-launched host binds 30000 ms or that a reused/manual host matches the recorded `fixtureOptions` (R5-V5, R5-B12) [src/Hexalith.FrontComposer.AppHost/Program.cs:177] — deferred: carried by the existing R-VG02 ledger entry (effective Counter resource configuration needs an AppHost launch harness); no new entry.

Patches applied 2026-10-23, uncommitted (16 entries). Red/green and broad checks:
- The four new R5 browser tests fail against the Pass 4 helper (12 failures across three engines) and pass after the fix.
- The two new validator CLI cases fail against the Pass 4 scripts; the Node evidence suite passes 28/28.
- The blocked-attempt disposal theory fails with the new `_disposed` guard temporarily removed, then passes after it is restored and rebuilt.
- SourceTools emitter classes 103/103: the two CommandForm approvals changed only in the R5-E2 body hunk.
- Affected Shell classes 220/220; `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passes.
- Complete Story 13.6 browser selection against a rebuilt Release Test host: 903 cases, 887 passed / 12 failed / 4 skipped. Failures are the same twelve Firefox/WebKit specimen visual-baseline height mismatches, with no non-visual failure. TypeScript typecheck passes.

##### Rejected (pass 5)

- R5-E1/R5-B8 (low): for a newer attempt to be admitted during the blocked clear, the blocking condition must clear within one parent render, and the pre-existing `InvokeAsync` hop before `OnBlockedSubmission` already allows the same interleaving. An attempt sequence would add state for an undemonstrated window.
- R5-E3/R5-B2 (low): a `visibility:visible` pseudo-element inside a hidden host was excluded before this delta as well; sampling it needs the visit body restructured per sample kind.
- R5-E8 (low): propagated html/body overflow leaves offscreen escaped boxes unclipped, which only adds conservative samples.
- R5-E9 (low): `visibility: collapse` follows the helpers' existing `hidden`-only pattern; collapsed table tracks are not a current surface.
- R5-E13 (low): `FC_E2E_STORY_3_6_CONFIRM_DELAY_MS` is an explicit developer override of the lane default; the AppHost pins the default.
- R5-B4 (low): the target and clipping helpers clipped every overflow ancestor before this delta and fail closed; unifying the containing-block walk across helpers is a separate refactor.
- R5-B7 (false): Decision 2 covers zero-field feedback only; ordinary-form warning lifetime is Story 13.3 behavior and unchanged.
- R5-B13 (low): the reachable area of an unreachable target really is below 24px, so both retained reasons are accurate.
- R5-B14 fallback-chain sub-claim (false, carried R4-E16): `ResolveHiddenWarningText` receives only Shell-built warnings.

#### Pass 6 (pass 5 fix delta, 2026-10-23)

Scope: the pass 5 fix delta (pass 4 working state → current, 12 files, 610 diff lines). Four layers returned 50 raw findings (`R6-A/V/B/E#`); most are coverage gaps on the pass 5 helper branches. Verdicts are in the Review Triage Log.

- [x] [Review][Decision→Patch, chosen 2026-10-23: supplementary cue; rationale corrected in pass 7, R7-A1] Disposition: the sweep is a transient 700ms (`SweepTtl`) reinforcement, dispatched in the same render cycle as the "Reconnected -- data refreshed" notice for the same changed lanes; the text carries the meaning, so WCAG 1.4.11 does not apply. It is subtle by Story 5.4 design in both motion modes (45%/35% brand outline). This is an engineering classification, not a UX approval; UX may later raise it to a ≥3:1 Fluent stroke token as a Story 5.4 follow-up. Patch: reword the test to assert that a static, non-moving marker remains, without claiming preserved meaning. Original finding: reduced-motion reconciliation sweep contrast — under `prefers-reduced-motion` the sweep keeps only `outline: 1px solid` brand at 35% alpha (about 1.6:1 on white; at most about 2.4:1 at 35% alpha), below AC1's 3:1 non-text threshold. The pass 4 test asserts only alpha > 0 yet comments "no essential meaning is lost". Decide whether the sweep is supplementary to the Reconnected notice (record the disposition and reword the assertion) or essential (raise it to ≥3:1 through a Fluent stroke token, a Story 5.4 visual change needing owner approval) (R6-A2, R6-B15, R6-E16) [src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css:151]
- [x] [Review][Patch] Pin the pass 5 helper branches with three-engine fixtures. Mutation probes passed all 146 synthetic fixtures for each of: the `display:contents` skip and new containing-block conditions; `background()` `paints = inside` and its nested-absolute guard; the opaque-plane visibility guard; shadow blur reach, stroke-only reach, and a shadow that stops short (R6-V1, R6-V2, R6-V3, R6-V4, R6-A4, R6-A5, R6-B16) [tests/e2e/specs/responsive-accessibility.spec.ts:2185]
- [x] [Review][Patch] The `will-change` containing-block regex treats `contain-intrinsic-size` as `contain`; match comma-separated tokens exactly (R6-E12) [tests/e2e/helpers/responsive-accessibility.ts:1174]
- [x] [Review][Patch] Outside samples (focus rings, borders) start `background()` at the parent, so an absolute/fixed focused element never seeds its containing-block escape; seed it from the element itself (R6-A7, R6-B11, R6-E6) [tests/e2e/helpers/responsive-accessibility.ts:1426]
- [x] [Review][Patch] A zero-area escaped ancestor fill that the sample boxes straddle throws a spurious partial-background error; treat zero-area fills as not painting (R6-E8) [tests/e2e/helpers/responsive-accessibility.ts:1073]
- [x] [Review][Patch] `expectTextContrast` still composites `visibility:hidden` ancestors' backgrounds; skip them as `background()` now does (R6-A8, R6-B13) [tests/e2e/helpers/responsive-accessibility.ts:905]
- [x] [Review][Patch] The renderer-level blocked test omits the speech-once and trigger-focus assertions that R5-A4 named; subscribe to the renderer surface and verify no focus move (R6-A1, R6-B7) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:175]
- [x] [Review][Patch] The blocked-disposal theory cannot distinguish the blocked path from the admitted path; probe inside the callback that this attempt holds no lease (R6-A9, R6-B4, R6-E15) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:136]
- [x] [Review][Patch] The scope-unavailable blocked branch calls `FocusAttemptedControlAsync` after a parent callback that may dispose the form; add the `_disposed` return and a scope-unavailable disposal arm (R6-B5, R6-E5) [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:562]
- [x] [Review][Patch] The lease negative control accepts any denial; require `AdmissionAlreadyInProgress` (R6-E4) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:111]
- [x] [Review][Patch] The warning-dedupe theory lacks padded-equal, EntityLabel-equal and Detail-equal-with-different-EntityLabel rows (R6-B3, R6-E3, R6-V5) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CommandRendererWrapperIntegrationTests.cs:73]
- [x] [Review][Patch] Filter-path banner tests no longer rule out a stray `focusReplacementHeading` call, and `CoMountedHeldFocusImportHandsCurrentEpisodeToSurvivingOwner` still uses the merged counter (R6-A3, R6-B6, R6-E14) [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs:316]
- [x] [Review][Patch] The validator still throws `TypeError` on nested bad shapes (`{"suites":[null]}`, non-array `results`/`attachments`) and on `{"suites":{}}`, which is untested; the capability loop in the new test is order-dependent (R6-A10, R6-B8, R6-B9, R6-E13, R6-V6) [tests/e2e/scripts/validate-a11y-artifacts.mjs:65]
- [x] [Review][Patch] The media-only status literal is duplicated in three files; export one constant (R6-B10) [tests/e2e/scripts/a11y-state-evidence.mjs:109]
- [x] [Review][Patch] The competing-paint visibility fixture has no valid counterpart (inherited-hidden cover must pass) (R6-A6) [tests/e2e/specs/responsive-accessibility.spec.ts:2197]
- [x] [Review][Defer] An absolute box placed outside its containing block (negative offsets, `top:100%` menus) still composites that block's fill and every ancestor above it; pre-existing compositing scope (R6-B12, R6-E7) [tests/e2e/helpers/responsive-accessibility.ts:1064] — deferred: pre-existing, medium; settle with a non-top-layer menu fixture outside a filled containing block.
- [x] [Review][Defer] Pass 4/5 change contrast/clipping semantics but no candidate digest binds them and `13-6-accessibility-result.md` predates them (R6-A11) — deferred: covered by the open Evidence task; record after the fixes are committed.

##### Rejected (pass 6)

- R6-B1/R6-E1/R6-E2 (low): normalizing case/punctuation or comparing against the localized fallback adds locale heuristics; the demonstrated duplicate was an exact title match.
- R6-B2 (low): the hidden zero-field outcome is intentionally one sentence; a server title is meaningful content there.
- R6-B14/R6-E11/R6-V-Other (low, carried R5-E3): a `visibility:visible` pseudo-element in a hidden host is now probe-confirmed in a synthetic page, but no current surface uses it; sampling it needs per-kind restructuring.
- R6-E9 (low): multi-line inline/border/background-clip fill geometry is an approximation outside any current surface.
- R6-E10 (low, carried R5-E9): `visibility: collapse`.

#### Pass 7 (pass 6 fix delta, 2026-10-23)

Scope: the pass 6 fix delta `git diff 4a4051c2..HEAD -- src tests` (code-only commit `6f6eb898`; 14 files, +241/−39, 625 diff lines); spec, result and receipt narrative excluded. Four layers returned 33 raw findings (`R7-A/V/B/E#`): Blind Hunter 18, Edge Case Hunter 9, Verification Gap 2 (one pre-verified gap plus one probe-confirmed other finding) and Acceptance Auditor 4. Each verdict is in the Review Triage Log. A three-engine triage probe confirmed that `will-change: backdrop-filter|transform-style|offset-path` and the `backdrop-filter` property create containing blocks; the Acceptance Auditor's probe confirmed the in-flow zero-height false pass.

- [x] [Review][Decision→Patch, chosen 2026-10-24: keep supplementary on a corrected rationale] The sweep stays an engineering-classified supplementary cue, independent of the Reconnected notice: it is a transient 700ms (`SweepTtl`) marker on rows whose refreshed values are themselves the content, and it is never the only carrier of information. It is not guaranteed to accompany the notice, because a partial reconnect paints it with no notice. This replaces the pass 6 "same render cycle" rationale; it is still not a UX approval, and the ≥3:1 Fluent stroke token stays an optional Story 5.4 follow-up. The patch below rewords the test comment. Original finding: Sweep disposition premise is false for partial reconnects — The pass 6 decision classified the reduced-motion reconciliation sweep (35% brand outline, about 1.6:1) as supplementary because it is "dispatched in the same render cycle as the Reconnected notice". `ReconnectionReconciliationCoordinator` dispatches `MarkReconciliationSweepAction` whenever `ChangedViewKeys.Count > 0` (`:228`), but completes `succeeded: false` when any lane failed, was skipped or read incompletely; `Complete` maps that to `Idle`, and `FcProjectionConnectionStatus` shows and announces Reconnected only for `Refreshed` (and also suppresses it offline or after an epoch change). A partial reconnect therefore paints the sub-3:1 sweep with no notice, and the new test comment (`responsive-accessibility.spec.ts:623-624`) states the false premise. Options: (a) keep the supplementary classification on a corrected rationale (the transient 700ms marker highlights changed data that itself carries the content; no notice dependency) and reword the comment; (b) dispatch the sweep only for a fully successful pass, coupling it to the notice (Story 5.4/5-5 behavior change); (c) raise the reduced-motion marker to a ≥3:1 Fluent stroke token (Story 5.4 visual change needing owner approval) (R7-A1, R7-B18)
- [x] [Review][Patch] (applied) Reword the sweep test comment to the corrected rationale: a supplementary transient marker on changed rows whose refreshed values carry the content, with no dependency on the Reconnected notice, and no contrast claim (R7-A1 resolution, R7-B18) [tests/e2e/specs/responsive-accessibility.spec.ts:623]
- [x] [Review][Patch] (applied) `containingBlock` misses demonstrated containing-block triggers: the R6-E12 exact-token rewrite dropped `will-change: backdrop-filter` and `transform-style` (the old regex matched them across hyphen word boundaries), and neither version handles `will-change: offset-path`, the `backdrop-filter` property, or WebKit's `-webkit-backdrop-filter` (property and `will-change` token). A fixed label inside such an `overflow:hidden` ancestor is really clipped in all three engines but is still sampled as escaped. Add the tokens and property checks, and extend the R6 containing-block fixture loop with those rows (R7-V2, R7-B12, R7-E9; the bare `offset-path` property is not demonstrated and stays out) [tests/e2e/helpers/responsive-accessibility.ts:1177]
- [x] [Review][Patch] (applied) No test proves that a non-disposed scope-unavailable attempt still focuses its attempted control: `ScopeUnavailableIsVisibleWithoutDispatchOrHiddenFocusAndEachAttemptSpeaksOnce` never asserts `focusAttemptedControl`, so an always-true `_disposed` guard would pass every runtime test, and the disposed row's `VerifyNotInvoke` has no positive control. Assert one `focusAttemptedControl(<form>-submit, false)` per click there (R7-V1, R7-B3) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:301]
- [x] [Review][Patch] (applied) The blocked-disposal theory was not updated coherently for its scope row: the comment and `noLeaseDuringClear` still say "clear" although the scope row disposes during its warning; the tenant restore is outside `finally`; and the in-callback `probe.IsAdmitted.ShouldBeTrue()` duplicates the post-callback assertion while throwing inside the component (R7-B4) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:140]
- [x] [Review][Patch] (applied) The warning-dedupe theory has no row with a non-blank Detail distinct from the title, so Detail-over-EntityLabel precedence is unverified, and the `"Affected item"` row never asserts the localized fallback is absent ("one body"); rename `fallback` to `expectedBody` (R7-B5, R7-E4 distinct-Detail part) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/CommandRendererWrapperIntegrationTests.cs:79]
- [x] [Review][Patch] (applied) The emitter ordering test throws `ArgumentOutOfRangeException` instead of a named assertion when the scope-presentation line is missing (`IndexOf(..., -1, ...)`), and checks the guard against `scopeBranchEnd` before asserting that branch exists; assert both anchors first (R7-B8, R7-E3) [tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.cs:1327]
- [x] [Review][Patch] (applied) The negative half of "R6 simple contrast ignores hidden ancestor fills" uses an unconstrained `rejects.toThrow()`; any locator or "needs pixel evidence" error satisfies it. Match the contrast assertion failure (R7-B14, R7-A4) [tests/e2e/specs/responsive-accessibility.spec.ts:2280]
- [x] [Review][Patch] (applied) The validator CLI prints the prefix twice ("Invalid authoritative Playwright report <path>: Invalid authoritative Playwright report: …"), and the now-redundant `isRecord` pre-check claims a required suites array although `suites` is optional (R7-B15) [tests/e2e/scripts/validate-a11y-artifacts.mjs:65]
- [x] [Review][Defer] `background()` composites every non-escaped ancestor fill without geometry. Beyond the pass 6 containing-block case (R6-B12), in-flow text overflowing a zero-height filled ancestor is a probe-confirmed false pass (15.46:1 against black for text actually on white, about 1.4:1) [tests/e2e/helpers/responsive-accessibility.ts:1058] — deferred: pre-existing, medium; extends the R6-B12 entry. Settle with an in-flow overflow fixture plus the non-top-layer menu fixture, then apply the inside/disjoint/empty fill test to in-flow and containing-block layers (R7-A3, R7-B10, R7-E8).
- [x] [Review][Defer] `../../../archive-v6/build-records/13-6-accessibility-result.md` does not record the sweep's sub-3:1 non-text classification or the UX follow-up it permits [_bmad-output/initiative-frontcomposer/archive-v6/build-records/13-6-accessibility-result.md] — deferred: covered by the open Evidence task; record after the R7-A1 decision (R7-A2).

##### Rejected (pass 7)

- R7-B1/R7-E1 (false): after disposal, `PresentScopeUnavailableAsync` and the authorization-denied branches only queue `StateHasChanged` and log. The renderer ignores a render queued for a disposed component, and no speech, focus or dispatch follows.
- R7-E2 (false): `_formDomId` is instance-unique (`Interlocked` sequence), so a disposed form's control is disconnected and `focusAttemptedControl` returns false without moving focus.
- R7-B7 (false): the whole-test `VerifyNotInvoke` checks are stricter than a windowed check, and `restoreOverlayOrigin` is emitted only on the overlay renderer path (`CommandRendererEmitter.cs:642`), not the inline zero-field renderer.
- R7-B16 (false): no TypeScript consumer imports the module's other exports; a future one fails loudly at typecheck.
- R7-B17 (false): the single exported constant (R6-B10) changes writer and validator together; re-validating older evidence after a change fails loudly. `'painted system palette'` is informational; validity is gated on `forcedColorsPaint`.
- R7-B2 (low): the post-admission scope exits return immediately and the `finally` releases the lease; there is no disposal-sensitive continuation to test, and the code is unchanged by this delta.
- R7-B6/R7-E4 case part (low, carried R6-B1/E1/E2): case-insensitive dedupe adds locale heuristics.
- R7-B9/R7-E5 (low, carried R5-E9/R6-E10): `visibility: collapse`.
- R7-B11/R7-E7 (low): positioned exterior pseudo paint on a static host is pre-existing with no current surface; fixing it means threading pseudo position through `sample()` and `background()`.
- R7-B13 (low): skipped `content-visibility:hidden` contents only add conservative samples; no current surface; needs a new `visible()` branch.
- R7-E6 (low): a `visibility:hidden` target was measured before this delta as well; callers target visible text, and failing closed needs a new guard.

#### Pass 8 (pass 7 fix delta, 2026-10-24)

Scope: the pass 7 fix delta `git diff 6f6eb898 HEAD` over seven test files (the source/test part of `482206ca` plus `5b8bae10`; +64/−20, 252 diff lines). The spec, ledger, gitlinks, `adc0dbe2`, `aee73e58` and the evidence-simplification merges are excluded. Four layers returned 30 raw findings (`R8-A/V/B/E#`): Blind Hunter 12, Edge Case Hunter 11, Verification Gap 2 (no gaps; two other findings) and Acceptance Auditor 5. Each verdict is in the Review Triage Log. A three-engine triage probe (Chromium 153, Firefox 155, WebKit 26.6) confirmed that computed `will-change` keeps the authored case (`TRANSFORM`) although every engine contains, that `offset-path: ray(0deg)` contains in all three while Chromium and Firefox keep `transform: none`, and that `path("M0 0")` computes to `none`.

- [x] [Review][Decision→Defer, chosen 2026-10-24: option (b)] Scope-unavailable attempted-control focus targets the hidden form's submit — The new positive control in `ScopeUnavailableIsVisibleWithoutDispatchOrHiddenFocusAndEachAttemptSpeaksOnce` pins `focusAttemptedControl(fc-command-form-…-submit, false)`. In the zero-field inline renderer that button sits inside `<div style="display:none">` (`CommandRendererEmitter.cs:1005-1006`), so `focusTarget` cannot focus it and returns false. Every other blocked reason in the same renderer uses the visible trigger (`FcCommandBlockedOutcome` `AttemptedControlId = _triggerButtonId`, `:998`; asserted at `ZeroFieldFailureAccessibilityTests.cs:239-241`), and Decision 2 says "keep trigger focus". The scope branch (`CommandFormEmitter.cs:567`, Story 13.3 `b3744b3e`) is pre-existing; the pass 7 test now cements its hidden target. Keyboard activation and Chromium/Firefox pointer activation already leave focus on the trigger, so the visible gap is pointer activation that does not focus the button (Safari/WebKit); no browser test covers scope-unavailable focus. Options: (a) patch: generated forms take the host's attempted-control id, the zero-field renderer passes `_triggerButtonId`, the scope branch focuses it and the test asserts `triggerId` (adds a generated `[Parameter]` and approval updates); (b) defer as pre-existing 13.3 behavior, settled by a WebKit pointer-activation fixture, and reword the new assertion to say it pins the current hidden-form target rather than the AM-20 contract; (c) accept the current behavior (R8-B1, R8-V2) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:330] — deferred: pre-existing Story 13.3 behavior (`b3744b3e`); only Safari-style pointer activation is affected, so settle it with a WebKit pointer-activation fixture before changing the generated form contract.
- [x] [Review][Patch] Reword the scope-unavailable positive control so it pins the current hidden-form `-submit` target as a known limitation (deferred R8-B1), not as the AM-20 attempted-control contract; keep the once-per-attempt count (R8-B1 option (b), R8-V2) [tests/Hexalith.FrontComposer.Shell.Tests/Generated/ZeroFieldFailureAccessibilityTests.cs:325]
- [x] [Review][Patch] `containingBlock` ignores a computed `offset-path`: `ray(0deg)` contains a fixed label in Chromium and Firefox while computed `transform` stays `none` (WebKit reports an identity matrix the transform check already catches). Add a computed `offset-path` ≠ `none` check and an R6 `offset-path:ray(0deg)` row (R8-B2, R8-E3) [tests/e2e/helpers/responsive-accessibility.ts:1177]
- [x] [Review][Patch] `will-change` token matching is case-sensitive: computed `willChange` keeps `TRANSFORM` as authored and all three engines contain, yet `containingHints.includes` misses it. Lower-case each token and add a mixed-case R6 row (R8-E1) [tests/e2e/helpers/responsive-accessibility.ts:1181]
- [x] [Review][Patch] The computed `backdrop-filter` clause in `containingBlock` is unobservable: `background()` (`:1083`) and `clippedPaint()` (`:1192`) throw "Filtered or blended paint needs pixel evidence" on every backdrop-filter ancestor they walk, escaped or not; two layers deleted the line and every R5–R7 fixture still passed in all three engines. Delete the clause and retitle/re-comment R7 as the fail-closed filtered-paint pin it is; it does not prove containment (R8-B4, R8-A2, R8-E4, R8-V1) [tests/e2e/helpers/responsive-accessibility.ts:1178]
- [x] [Review][Patch] The prefixed R6/R7 rows never pin which engine contains: their `contained` result can flip silently (it also relies on the `<p>` offsetting the block from the viewport top), and the R7 comment "fails closed in every engine" is false for `-webkit-backdrop-filter` in Chromium and Firefox, which take the escaped branch. Assert that `contained` equals `browserName === 'webkit'` for prefixed rows and correct the comment (R8-A3, R8-B5) [tests/e2e/specs/responsive-accessibility.spec.ts:2241]
- [x] [Review][Patch] The tightened CLI regexes match the report path with `\S+`, so a temp path containing a space (a Windows profile such as `C:\Users\John Doe\…`) fails a correct message. Match the escaped `join(root, 'playwright.json')` path instead (R8-B6, R8-A4, R8-E9) [tests/e2e/scripts/a11y-state-evidence.test.mjs:440]
- [x] [Review][Patch] The emitter ordering test still slices `source[present..presentEnd]` and searches from `present` before asserting that either anchor exists, so a missing method header throws `ArgumentOutOfRangeException` (the R7-B8 defect one level up), and the new comment calls `scopeBranchEnd` a search start. Assert `present` and `presentEnd` first, and reword the comment to cover every anchor that bounds a slice, search or comparison (R8-E6, R8-B8 comment part) [tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.cs:1315]
- [x] [Review][Patch] The corrected R7-A1 test comment says the sweep "briefly marks changed rows", but `GridHostClass()` adds `fc-reconciliation-sweep` to the whole grid host for a changed view key (`RazorEmitter.cs:1816-1820`), not to individual rows. Reword it to a refreshed grid (R8-B11 wording part, R8-E11) [tests/e2e/specs/responsive-accessibility.spec.ts:623]

##### Rejected (pass 8)

- R8-B3/R8-E2 (low): prefixed or alias `will-change` hints (`-webkit-transform|filter|perspective|transform-style`, `offset`, `-moz-transform`) contain in some or all engines, but no surface uses them, and complete coverage needs a per-engine table that `CSS.supports` cannot derive (WebKit supports `offset` yet does not contain; `-webkit-transform-style` rejects `none`).
- R8-B7 (low): the duplicated prefix literal drifts loudly, because the CLI regexes at `:440` and `:487` fail on any mismatch; a shared export adds module and declaration surface.
- R8-B8 return part (false): removing the scope branch's `return;` withdraws the outcome and presents `FcCommandBlockedOutcome`, whose second `focusAttemptedControl(trigger)` breaks `ShouldHaveSingleItem` in the runtime scope test, which also waits for the withdrawn "workspace identity" outcome.
- R8-B9 (low): busy and in-flight rows never focus inside the form by design (the renderer owns that focus); their `VerifyNotInvoke` still catches a focus call added ahead of the disposed guard, and the scope row has its R7-V1 positive control.
- R8-B10 (low): the remaining suggested rows exercise no new branch; the case-variant part is carried R6-B1/E1/E2 and R7-B6.
- R8-B11 contrast part: decided by R7-A1 (supplementary on partial reconnects, chosen 2026-10-24).
- R8-B12 (false): the positive half certifies 21:1 only against white, and the negative half can fail only on the ratio; a composited black fill would pass rather than throw.
- R8-A1 (low): the pass 7 negative-control record undercounts: 10 rows fail, not 7, because Firefox fails `backdrop-filter`, `transform-style` and `offset-path` like Chromium (two layers reproduced it). Correcting it edits the spec under review, so it is recorded here instead.
- R8-A5: carried R7-A2 (Evidence task); no new ledger entry.
- R8-E5 (maybe-false, low): no fc-focus interop is pending once the count reaches two, and a late call would break the exact count anyway.
- R8-E7 (false): same as the R8-B8 return part.
- R8-E8 (low): carried R6-B1/E1/E2 and R7-B6.
- R8-E10 (false): the validator writes one `console.error` line, and the nested-shape regex fails on an inline duplicate prefix.

#### Heading-reflow fix review (2026-11-14)

Scope: the code delta left unreviewed since the 2026-11-04 native-findings review. It is `git diff 44d802b9^ 5905ab89` over `fc-keyboard.js`, `responsive-accessibility.spec.ts`, `FrontComposerTypeSpecimen.razor` and `destructive-command-confirmation.spec.ts`, plus the `5905ab89` hunk of `baseline-change-rationale.md`: 413 diff lines. The 24 PNG baselines are binary and excluded. Blind Hunter, Edge Case Hunter, Verification Gap and Acceptance Auditor returned 40 raw findings: `HBH01–20`, `HEC01–10`, `HVG01–02` with two other findings `HVG-O1/O2`, and `HAA01–06`. Every finding was verified before grouping. Any patch to `fc-keyboard.js` changes the build named by the Owner's 2026-11-14 acceptance (`c24a7a27` only).

- [x] [Review][Decision→Patch, chosen 2026-11-14: option (d)] Non-input scrolling never releases the heading resize watch — While a route heading keeps focus, the ResizeObserver watches every owning box up to the shell root. Only keydown, wheel and pointerdown release it. Screen-reader browse-mode scrolling, find-in-page and app-driven `scrollIntoView` leave it armed. A later ancestor size change, such as projection rows or Home cards loading into `#fc-main-content`, then scrolls back to the heading (HBH02, HEC04, HAA02). The options were: (a) release on any shell scroll the reveal did not cause; (b) arm only from a window resize and release after the tier reflow settles; (c) defer; (d) reveal only a heading that is still on screen. The user chose (d) after a pros/cons comparison. (a) needs timing and self-scroll bookkeeping, because zoom, reflow and focus also fire `scroll`; that risks the accepted zoom reveal and WebKit's ring protection. (b) relies on a timeout and leaves the window-resize re-arm in place. (d) needs no timers and also covers the re-arm and macOS-chord items.
- [x] [Review][Patch] Reveal only a focused route heading that is still on screen. Keep an `IntersectionObserver` (default threshold, implicit root) on the focused route heading from `focusin` until focus leaves or the filter is disposed. The ResizeObserver callback and `showResizedFocus` schedule a reveal only if the heading was intersecting before the change. A heading first seen through `showResizedFocus` (focused before registration) counts as visible until the observer reports. Keep the existing key, wheel and pointer releases. Add rows where a heading moved fully out of view by a programmatic scroll, and by PageDown followed by a window resize, gets zero `scrollIntoView` calls, while the existing heading-reflow rows still reveal (decision above; covers HBH01, HEC05, HEC10, HVG-O1, HAA01 and HBH03, HEC01, HVG-O2) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:284]
- [x] [Review][Patch] Pointer input leaves an already scheduled reveal running. `recordPointer` calls `stopFocusResizeWatch()` but not `cancelAnimationFrame(element.__fcShellFocusFrame)`, unlike the wheel and key releases. The remaining part of the window-resize re-arm item; its re-arm part is covered by the visible-heading gate (HAA02 sub-claim) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:257]
- [x] [Review][Patch→Merged into the visible-heading gate, 2026-11-14] macOS scroll chords do not release the watch. The predicate rejects `metaKey` and `altKey`, so Cmd+↑/↓ and Option+↑/↓ on a focused route heading leave it armed. Under the gate, a heading those chords move off screen is never revealed again, so no separate predicate change is needed (HBH03, HEC01, HVG-O2) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:340]
- [x] [Review][Patch] Ctrl+wheel zoom is treated as scrolling. `cancelResizedFocus` releases on every wheel event, including Ctrl+wheel browser zoom. A trailing tick with no zoom step cancels the watch before the async Fluent tier reflow, leaving the heading hidden. Ignore `ctrlKey` wheel events (HBH04, HEC06) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:328]
- [x] [Review][Patch] The window `resize` path has no test. Deleting `window.addEventListener('resize', showResizedFocus)` fails nothing, yet it is the only arming path for a heading focused before registration or after a release. Add a positive row (heading focused before registration, window resize reveals it) and a window-resize step after each input in the yield loop. The step asserts the visible-heading gate: zero calls once the input moved the heading fully off screen, and a reveal where it stays visible, as in the Linux WebKit Ctrl+Home/End rows (HVG01, HAA03) [tests/e2e/specs/responsive-accessibility.spec.ts:316]
- [x] [Review][Patch] The pointer release has no test. Removing `stopFocusResizeWatch()` from `recordPointer` fails nothing. Add a `pointer` row to the yield loop (HVG02, HBH15) [tests/e2e/specs/responsive-accessibility.spec.ts:316]
- [x] [Review][Patch] The new rationale entry gives a stale runtime reason. "Because the ordinary .NET 10/AppHost composition remains blocked" held at capture root `1a68cf55`, but `5905ab89` follows the .NET 11 migration (`a7971438`), and the ordinary-runtime comparisons at `4c9b5778` pass unchanged. Append a dated correction (HAA06) [docs/accessibility-verification/baseline-change-rationale.md:413]
- [x] [Review][Patch] The baseline table does not say that Light and Dark share heights: its header names six variants, but each row gives three heights. Append a clarification (HBH18) [docs/accessibility-verification/baseline-change-rationale.md:404]

##### Rejected (heading-reflow fix review)

- HBH05/HEC03 (low): Blazor applies `preventDefault` after this bubble listener runs. The only in-repo `@onkeydown:preventDefault` is the modal palette (`FcCommandPalette.razor:16`), which `isRouteHeading` excludes, and a microtask deferral adds machinery.
- HBH06/HEC07 (false): `JSDisconnectedException` means the renderer is gone, so Blazor never detaches the shell. While the circuit lives, the unregister interop at `FrontComposerShell.razor.cs:742` runs.
- HBH07/HEC08 (low): an observed detached heading is inert, because `scheduleFocusVisibility` requires `isConnected`, and the next focus or input releases the watch. A `focusout` handler adds lifecycle code.
- HBH08 (low): the observers on about a dozen ancestors are rebuilt per resize event only while a route heading is focused. Throttling adds state.
- HBH09 (false): HZ1 scopes the reveal to the focused route heading and keeps one-shot scrolling for ordinary controls, as the result records.
- HBH10 (false): the Home rows fail 6/6 (two per engine) against the original keyboard module, per the result's heading-reflow attempt table. The rows assert the required visibility, and their names say viewport reflow, not actual zoom.
- HBH11 (maybe-false, low): the fixture puts the focused start near 252–330 px, below 400. If an engine aligned the heading to the start, only the scroll assertion would weaken; the `__aeResizeScrollCalls` counter still proves cancellation.
- HBH12 (low): the first half of the same test proves arming, and dropping either disposal call makes the post-unregister counter non-zero.
- HBH13 (low): during IME composition Chromium and Firefox report `key` as `Process`, which the key list ignores. A separate `keyCode` 229 row would guard against an unlikely regression.
- HBH14 (low): both releases sit in one branch of the shared predicate, which the held-frame rows already exercise.
- HBH16 (false): every WebKit lane (CI `quality.yml` and the local WSL host) runs on Linux, so the note is never attached to a non-Linux run.
- HBH17 (low): the 2026-10-23 evidence policy keeps raw artifacts local, and the approved hunk is in `5905ab89` itself, matching the proposal patch (verified by the Acceptance Auditor).
- HBH19 (false): a concise landmark name is preferred, the description is the next paragraph, and HZ4 requires the exact approved two-line patch.
- HBH20 (false): the loop-style note names no harm.
- HEC02 (low): it needs Ctrl+Home/End or Space on a non-heading within the single frame after that element gains focus. New predicates add complexity.
- HEC09 (maybe-false, low): it needs an ancestor resize between focus and PageDown on `/counter`. Asserting that the frame is still held before release would settle it. The `PageDown` yield row pins the same predicate with a call counter.
- HAA04 (low): clicking a non-interactive heading is rare, and until the next input the watch only re-reveals a heading that is already visible. An extra branch adds complexity.
- HAA05 (maybe-false, low): it depends on the Counter H1 offset relative to the 16 px scroll margin plus padding; a red control would settle it. The `PageDown` yield row already pins the cancellation.

#### H3 patch-delta review (2026-11-15)

Scope: the H3-P1–P5 fix delta, which the 2026-11-14 iteration-3 review did not cover.
- **`fc-keyboard.js`, `a11y-state-evidence.test.mjs`, `responsive-accessibility.spec.ts`:** compared against the iteration-3 reviewed source. That source is `b76cfb91` plus the `src`/`tests` sections of the retained `review-story13-6-20261114-1794660361406/iteration-3/current-heading-reflow.diff`, applied to LF blobs, and compared with `13b382bc`.
- **The five files HR8–HR12 did not touch:** `git diff 40506a19 13b382bc`.
- **Unchanged:** `a11y-state-evidence.mjs` is byte-identical to the reviewed state. No reviewed file changed between `13b382bc` and HEAD `eee90d53`.
- **Total:** 8 files, +125/−12, 274 diff lines.
- **Excluded:** spec, result and ledger narrative, and the upstream `fc-focus.js` changes carried in by the rebase.

Four layers returned 30 raw findings (`H4-BH/EC/VG/AA#`): Blind Hunter 12, Edge Case Hunter 10, Verification Gap 2 (one pre-verified gap and one other finding), Acceptance Auditor 6. Splitting BH02 and AA03 into a delta claim and a pre-existing claim gives 32. No layer failed. The Acceptance Auditor reproduced H4-AA01 against the real module in Chromium, Firefox and WebKit.

Disposition (2026-11-15): the Owner chose to leave the three patches below as action items. The primary spec and its sprint entry move back to `in-progress`. The patches change the source, so the result needs a new Owner extension of the native-evidence/zoom/WebKit acceptance, which is currently bound to `bca9dff2`.

- [x] [Review][Patch] The H3-P5 execution-time heading recheck also blocks the focusin reveal.
  - **Cause:** `scheduleFocusVisibility` serves focusin, window resize and the ancestor ResizeObserver.
  - **Failure path:** `preserveRouteFocusAfterOverlay` (`fc-focus.js:1022`, `:1042`) focuses a route heading with `preventScroll` inside an animation frame. The reveal frame then runs after the newly observed heading's first offscreen IntersectionObserver delivery, so `headingVisibleBeforeResize()` is false and the focused heading stays offscreen. In the auditor's probe the patch drops the reveal from 1 to 0 in all three engines. Task-scheduled focus is unaffected.
  - **Fix:** apply the recheck only to frames queued by `showResizedFocus` and the ResizeObserver callback (H3-EC01 scope); focusin reveals keep their pre-H3-P5 behavior.
  - **Regressions:** a three-engine test that frame-scheduled focus of an offscreen heading reveals it once, and a held-frame test queued through the ResizeObserver path, which must pass the same flag (H4-AA01). [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:359]
- [x] [Review][Patch] The H3-P3 family-change condition is untested, and the tests model filter-hidden differently from production.
  - **Gap:** `!string.Equals(formerFamily, family, …)` (`FcExpandedRowHiddenBanner.razor.cs:174`) runs only when a settled missing claim changes directly to settled filter-hidden. The new theory toggles only `IsMissing`, so deleting the condition fails nothing.
  - **Production inputs:** generated grids pass `IsMissing=true` whenever `IsHiddenByFilter=true` (`ProjectionRoleBodyEmitter.cs:151-152`, `:504-505`).
  - **Fix:** add a single and co-mounted theory with production inputs: missing("same") → hidden (`IsMissing=true`, `IsHiddenByFilter=true`, "other") → present → missing("same"). Assert the missing message twice, and confirm the test fails without the condition (H4-VG01, H4-BH02a, H4-AA03a). [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs:203]
- [x] [Review][Patch] The Node CLI suite no longer exercises the default JUnit destination.
  - **Gap:** `runValidator` always sets `FC_E2E_JUNIT_PATH`. The `join(FC_E2E_OUTPUT_DIR, 'junit.xml')` fallback that CI uses is now reached only by the `quality.yml` validate step.
  - **Fix:** set the variable only when a test passes a custom path, so the existing cases cover the default again (H4-BH10, H4-EC07, H4-AA04). [tests/e2e/scripts/a11y-state-evidence.test.mjs:36]

##### Rejected (H3 patch-delta review)

- H4-BH01/H4-EC04/H4-VG-O01/H4-AA02 (low): the settled-missing claim (`FcExpandedRowHiddenBanner.razor.cs:129`) releases a filter claim without ending its family; this is traced and real.
  - **Why not fixed:** a lost cue needs filter(X) → missing → … → filter(X) with an identical result identity. That identity includes the page/request identity, which changes when the item leaves the unfiltered data. It also needs a fallback already delivered in the first filter episode, because focus ownership resets on release. Ending the family here adds a guarded call on another release path.
  - The rebind/Dispose part of BH01 is covered under H4-EC05.
- H4-EC05/H4-AA05 (false): unmount and rebind deliberately do not end an episode. `EndTransitionEpisode` ends one "only after its final mounted claimant hides it", and the canonical UX rules suppress restored announcements. A ViewKey change binds a new surface and a scope change a new key. `EqualInputSurfaceRebindStartsWithFocusOnlyAndWithdrawsOriginal` pins focus-only rebinding.
- H4-EC10 (low): the "end the actually claimed family" narrative overstates coverage of the H4-BH01 path; correcting it edits the spec under review.
- H4-BH02b/H4-AA03b (low, pre-existing): `_wasMissing` stays true while filter-hidden, because `IsMissing` is true then, so missing → hidden → missing makes no new missing claim. This is outside the delta. Reaching it needs the expanded key or the data to switch twice between rows that are not rendered, and resetting the flag changes the banner state machine beyond a direct correction.
- H4-BH03 (false): H3-P3 restores the fallback speech cue, and the speech count is the behavior under test. The H4-VG-O01 trace shows focus ownership resets on release, so the defect never affected `focusReplacementHeading`.
- H4-BH04/H4-EC08 (low): the fixture registers its filter after page load, so its frame request is the last one during resize dispatch and the one the stub keeps. The 2026-11-14 pre-fix control failed this test, which proves it exercises the recheck. Tracking several callbacks only guards against a hypothetical later listener.
- H4-BH05/H4-EC01 (low): it needs a resize and a programmatic scroll within the first frame after focus or registration. HR9 keeps the initial true default until first observation, and a baseline snapshot adds state.
- H4-BH06/H4-EC02 (low): no contained dialog content uses `visibility:collapse`, `inert` or `content-visibility`, or hides a shadow control behind a visible host. Covering these states adds branches.
- H4-BH07 (low, pre-existing): the delta does not change `isRendered`, and no generated form hides an invalid editor with `visibility:hidden`; collapsed content has no client rects.
- H4-BH08/H4-EC03/H4-AA06 (low): generated views key row metrics by a per-instance GUID that has a single generation, so no newer owner shares a key. A generation owned by the metrics state would need a new interop parameter.
- H4-BH09 (low): a regression to "override or default" is hypothetical, since the required list is a plain array.
- H4-BH11 (low, pre-existing): the validator only checked that JUnit exists before the delta too. The run-bound JSON report remains the authority for outcomes, and parsing JUnit adds machinery.
- H4-BH12 (low): `npm run` executes both Playwright and the validator from `tests/e2e`, so relative paths resolve the same way. The other `FC_E2E_*` overrides are undocumented already.
- H4-EC06 (low): an empty or directory `FC_E2E_JUNIT_PATH` is unlikely. The `??` mirrors `playwright.config.ts:14` and `FC_E2E_JSON_PATH`, and stat checks add branches.
- H4-EC09 (maybe-false, low): an acknowledged height never redelivers (`deliver`), so only a two-step height change between the sample and the disposal could make the test flaky. Calling `settlePaint` before sampling would settle it.

#### H4-correction delta review (2026-11-15)

Scope: the fix delta `git diff 0d065fce b22be84b -- src tests`. It contains the three reopened H3 patch-delta action items plus Build's H5-P1 pending-initial-focus marker (4 files, +116/−8, 212 diff lines). Its binary diff is the Owner-accepted candidate `0d065fce + ca8ee810`. Spec, result, ledger and sprint narrative are excluded.

Four layers returned 20 raw findings (`H6-BH/EC/VG/AA#`): Blind Hunter 10, Edge Case Hunter 5, Verification Gap 1 (pre-verified gap) and Acceptance Auditor 4. Splitting BH07, BH09 and AA03 gives 23. No layer failed. The Acceptance Auditor found no acceptance-criterion violation; it confirmed every reopened item and H5-P1 against the spec and confirmed the reviewed diff hash. Both patches change tests only, but an applied patch changes the `src`/`tests` hash bound to the Owner acceptance and would need a new Owner extension.

Disposition (2026-11-15): the Owner chose to apply both patches. Both change test files only and are verified below (see [H6 review patches and bounded verification](#h6-review-patches-and-bounded-verification--2026-11-15)). The candidate is now `b22be84b` plus `src`/`tests` patch SHA-256 `31b7fe31ff295d858b8da204f17f81eb9b8d3d09790bbb735f88db64faaab7f5`, so the existing Owner acceptance of `0d065fce + ca8ee810` does not cover it.

- [x] [Review][Patch] No test pins the new marker resets on input cancellation.
  - **Gap:** `recordPointer` (`:259`), non-Ctrl `cancelResizedFocus` (`:432`) and the navigation-key branch (`:453`) clear `pendingInitialFocus` when they cancel a pending initial frame. Deleting any one of these clears fails no test:
    - the held-frame PageDown and pointer tests (`responsive-accessibility.spec.ts:1170`, `:1236`) never resize afterwards;
    - the `resize focus visibility yields to ${input}` loop (`:623`) sends its input only after the initial frame has run.

    The disposal clear (`:355`) is unobservable (H6-BH06).
  - **Consequence if regressed:** input in the one-frame gap after overlay route recovery would leave the marker on the still-focused heading. The guard at `:363` would then silently drop every later window-resize recovery for that heading until focus moves, and the `:699` re-arm contract would break unnoticed.
  - **Fix:** add a looped e2e test over `pointer`, plain `wheel` and `PageDown` on `headingOrderingFixture`:
    1. Hold the heading's initial focus frame and send the input.
    2. Restore `requestAnimationFrame`, then dispatch a window `resize` while the heading remains on screen. Use a window resize because input cancellation also stops the ancestor watch.
    3. Assert `__aeOrderingCalls > 0`.

    Confirm each row fails with its clear deleted (H6-VG01, H6-BH05, H6-AA01). [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:363]
- [x] [Review][Patch] The co-mounted row of the new banner theory cannot detect a premature family end.
  - **Gap:** the test name and summary claim the missing family ends "after its final claimant leaves", but `first` and `second` change family one right after the other. If the family-change `EndTransitionEpisode` ended the episode at the first, non-final claimant, both rows would still record exactly two missing cues.
  - **Fix:** mirror the sibling theory's `if (second is not null)` block (`:216-222`):
    1. While `second` stays missing("same"), move `first` through filter-hidden (`IsMissing=true`, `IsHiddenByFilter=true`, "other") → present → missing("same").
    2. Assert the missing cue count is still 1.
    3. Continue the existing sequence for both banners.

    Confirm the co-mounted row fails when the episode ends on any claimant's exit (H6-BH01, H6-EC05, H6-AA03a). [tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcExpandedRowHiddenBannerTests.cs:249]

##### Rejected (H4-correction delta review)

- **H6-BH02/H6-AA03b (low):** the theory counts only the missing cue, so filter-hidden speech and focus in the missing → filter step are unasserted.
  - **Why not fixed:** existing tests already pin these rules:
    - first-hidden focus-only: `DirectHiddenNoticeKeepsOnePoliteNodeAndFirstResultUsesFocusAlone`;
    - co-mounted single focus: `CoMountedFirstHiddenResultFocusesOnlyOnce`;
    - shared speech: `CoMountedHiddenNoticesRetainSharedSpeechUntilLastOwnerLeaves`.

    The missing entry reaches the same branches after the family release. Asserting the full sequence would need focus-interop setup in this theory.
- **H6-BH03/H6-EC03 (low, carried H4-BH02b/H4-AA03b/H5-BH01):** `_wasMissing` stays true during production filter-hidden inputs, so filter-hidden → missing makes no new missing claim.
  - **New detail:** the trace also confirms that the early `settledMissing` return keeps the filter claim until the next present render.
  - **Why not fixed:** this is the pre-existing state-machine defect already rejected twice, and the test-only delta does not change it.
- **H6-BH04/H6-AA02 (low):** the frame-focus merge has no window-resize variant.
  - **Why not fixed:** the guard sits in the shared scheduler, which the ancestor variant pins. A real `resize` event fires before the frame's animation callbacks. Once the offscreen heading's first IntersectionObserver result has arrived, `showResizedFocus` returns before reaching the guard. Only a hypothetical refactor that moved the guard would expose the window caller.
- **H6-BH06 (false):** the hook's only caller, `unregisterShellKeyFilter`, removes the resize listener and disconnects the ResizeObserver before calling it, then cancels the frame. Nothing can schedule a recovery after the clear, and no non-teardown caller exists.
- **H6-BH07a/H6-EC02 (low):** the ancestor-held test's stub holds unrelated animation-frame callbacks for one rendering update and never replays them.
  - **Why not fixed:** each Playwright test has its own page, and the `/home` fixture has already settled (IntersectionObserver result plus two frames). The recorded 168-case run has no flaky or retried case. Replaying held callbacks would add machinery to the test.
- **H6-BH07b (false):** a recovery that always skipped the reveal would fail the existing positive controls: `heading visibility retains layout-only recovery…` (`responsive-accessibility.spec.ts:485`) and the window re-arm assertion (`:699`).
- **H6-BH08 (false):** the same-frame ancestor variant failed in all three engines before H5-P1, with zero reveals. That red control shows the module's ResizeObserver delivery merges before the reveal frame.
- **H6-BH09a (low, pre-existing, H4-BH11 lineage):** no CLI case omits JUnit to prove the validator requires it. The `required` check (`validate-a11y-artifacts.mjs:6-21`) is unchanged, and it had no such negative case before the delta either.
- **H6-BH09b/H6-EC04 (false):** every `runValidator` caller either omits `junitPath` or passes a string (`:438`), so `null` never reaches the helper.
- **H6-BH10 (low, carried H4-EC06):** an empty or directory `FC_E2E_JUNIT_PATH` is unlikely, `??` mirrors `playwright.config.ts`, and the validator is unchanged.
- **H6-EC01 (low, traced, not probed):** after a forced reveal of an offscreen heading, `headingIntersecting` stays false until the next IntersectionObserver delivery. A ResizeObserver change in that same frame therefore skips recovery.
  - **Why not fixed:** the triggering change has to come from a later animation-frame callback in the reveal frame. Layout that flushed before `scrollIntoView` is already covered by the reveal, and the next IntersectionObserver result restores true. The fix would update the flag after an accepted `rememberHeadingLayout(true)`, adding another branch to the heading-visibility state machine.
- **H6-AA04 (low, carried H5-BH02):** H5-P1 keeps the unconditional initial reveal when a same-target resize also arrives before the first frame. A same-task application scroll in that frame is therefore overwritten. This is the initial-focus versus application-scroll trade-off already rejected as H5-BH02.

## Implementation Notes

### Completion follow-up, 2026-10-16

The current completion candidate `sha256:f8d9a2b2a0608d5ed0bc461f433734e153b2836fa1237658539cc638bb2c03cf` executes real generated zero-field outcomes, real generated-detail removal and 116 themed state rows per engine. The final three-spec nonvisual run is 361 passed / 0 failed / 2 skipped; sixteen Build-review findings are patched. Latest configured Shell remains failed at3680 passed / 1 failed on its separately attributed source; the preceding `16abc` run retains 12 visual failures and8 existing skips. Unsupported WebKit actual palette paint, Windows and all manual/owner gates remain open. [Current result and human checklist](../../../archive-v6/build-records/13-6-accessibility-result.md) gives candidate-bound proof; no completion or release approval is inferred. Frozen decisions are unchanged.

### Historical implementation record, 2026-10-15

The user requested both recommendations be applied and asked for a human checklist with manual checks open. Implementation and executed focused lanes pass; Story 13.6 remains incomplete. Automated matrix expansion and the candidate/checklist are available, with full remaining surface/state/theme coverage, missing browser integrations, manual observations and owner gates explicitly open in `../../../archive-v6/build-records/13-6-accessibility-result.md`. The unchecked tasks retain those limitations. No completion or release approval is inferred.

Evidence inspected: 201 focused Shell/integration tests, 1,313 serialized SourceTools tests, 28 new/helper Chromium cases and 22 existing specimen cases (six ordinary visual comparisons included). Earlier broad Shell ran 3,678 tests with three subsequently corrected pins and one environment skip; no settled full-suite pass is claimed. Candidate implementation hashes were checked independently and match. Isolated generator p95 is 333.403ms. Final real-grid spacing/ItemSize is 32→47; enlarged-user-text stress reaches 113, then Roomy plus override removal restores 56→Compact 32. The final 42 route/toolbar/announcement journeys and the real-banner fixture case also pass.

The review resolved 18 patch groups, including the Settings accordion boundary and final fixture isolation. BH12 was rejected as a low-severity unused exception path; no deferred-work entry was created. Spec and sprint remain in review, with manual checks and remaining matrix coverage open as requested.

## Spec Change Log

### Resumed review correction — 2026-10-17

Fourteen individual findings were classified after all three independent review layers returned. The frozen intent is sufficient; the implementation tasks did not specify composed-tree clipping, actual painted contrast/target envelopes, Windows fixture paths or query navigation identity. Re-derive those non-frozen tasks below. No code from this run exists to revert; preserve all previously committed work. KEEP: the current production rendering, contrast thresholds, Fluent ownership, all 24 approved image bytes, typography/density contracts, final-attempt evidence authority, single logical speech owner, and prior passing positive/negative regressions. No dependency/policy/submodule update, snapshot regeneration, staging, commit or push.

### Heading-visibility ordering refinement — 2026-11-14

H2-BH01/H2-EC01 and H2-BH02 show that cached default-threshold IO alone does not implement the approved visible-heading rule: same-task scroll/layout changes use stale state, and edge-adjacent zero-area headings count as intersecting. Refine the non-frozen implementation tasks below to cover both demonstrated states. KEEP the accepted option (d), existing observer/focus ownership and real layout-only heading reveal; all key/wheel/pointer releases, Ctrl+wheel retention, no additional focus events, multi-shell/disposal boundaries, default/spacing Home/type geometry, original helpers/thresholds, snapshots, frozen intent/baseline and committed 504778cd. Do not replace the fix with unconditional scroll cancellation or a current-geometry-only gate that disables the accepted reflow reveal. No new public API, timer heuristic, breakpoint, dependency or theme change.

## Review Triage Log

| Finding | Verdict | Evidence | Route |
|---|---|---|---|
| BH01 | medium | The detail cancellation handler uses the first composed-path HTMLElement and closest(), which cannot cross a Fluent shadow boundary; the reviewer reproduced cancellation on an in-detail activation. | patch G01 |
| BH02 | medium | observeRowMetrics initializes height to the density floor, suppressing its first floor-valued callback. Returning from a different density can leave the generated cached ItemSize above the actual CSS row height. | patch G02 |
| BH03 | medium | The cell measurement takes the largest immediate child, not the complete vertical extent. Two stacked 30px blocks reproduce a 60px content extent reported as 32px. | patch G03 |
| BH04 | medium | ShowValidationSummaryAsync forwards only form-level errors for hidden forms; allowlisted field-only validation lives in EditContext and is omitted from the visible outcome. | patch G04 |
| BH05 | medium | The normal returned Rejected branch dispatches RejectedAction but never forwards its safe copy, while the hidden lifecycle card remains invisible. The exception path does forward. | patch G05 |
| BH06 | medium | The warning callback uses a null-coalescing chain without a nonblank fallback; NotFound/RateLimited with empty or whitespace problem text can clear feedback and speech. | patch G06 |
| BH07 | medium | Fluent 5.0.0 AllowDismiss defaults to true (verified with package API documentation and dotnet-inspect). The new bar omits the parameter, permitting feedback to disappear before the agreed next-attempt lifetime. | patch G07 |
| BH08 | medium | applyTextSpacing visits only roots present at invocation. A subsequently rendered open shadow root receives none of the four overrides, invalidating spacing evidence after remount. | patch G08 |
| BH09 | medium | focusGeometry accepts a focused target with zero outline and no box shadow; no assertion requires any visible focus indication. The negative fixture reproduced an empty failures array. | patch G09 |
| BH10 | medium | focusGeometry excludes pointer-events:none boxes and relies on hit testing. An opaque visually covering overlay with that property is ignored, although it obscures the target. | patch G10 |
| BH11 | medium | verifyKeyboardCycle succeeds on the first repeated active element after any one stop; it does not prove the expected controls were reached or forward/reverse modal boundaries. | patch G11 |
| BH12 | low | The User Agent Control exception validates native tags but not CSS ownership; an authored 8px native input can therefore be accepted if a caller supplies that exception. Current real inventories use only Spacing, with no User Agent Control claims. Establishing CSS-origin provenance adds machinery for an unused path. | reject: unlikely current use; nontrivial provenance checks |
| EC01 | medium | Independently confirmed the blank NotFound/RateLimited outcome described in BH06; the null/whitespace chain leaves no local recovery message. | patch G06 |
| EC02 | medium | The hidden warning callback omits RetryAfter, although the existing ordinary warning presents it; a rate-limited zero-field action loses its recovery guidance. | patch G12 |
| EC03 | medium | The generated grid key includes measured row height, so spacing changes remove the focused grid subtree. The observer has no capture/recovery for that demonstrated remount. | patch G13 |
| EC04 | medium | The same no-indicator helper defect as BH09 was independently reproduced with outline:none and box-shadow:none. | patch G09 |
| VG01 | medium | Pre-verified gap: component tests mock replacement focus and the browser fixture invokes tracking manually. Removing the real banner trackDetailFocus registration is not detected by those tests. | patch G14 |
| VG02 | medium | Pre-verified gap: the viewport failure/retry test uses the 44px floor and never accepts measured metrics. Reverting the measured-height divisor is undetected; an 88px row changes the required failure/retry page. | patch G15 |
| VG03 | medium | Pre-verified gap: modal keyboard coverage can pass after a short repeated cycle without the expected settings controls or reverse boundary. Existing body-escape checks do not establish those claims. | patch G11 |
| VG04 | medium | Verified Other finding: the measured-height grid key remounts focused descendants, with no existing focus preservation around the row-metric update. | patch G13 |
| P01 | medium | PresentHiddenOutcomeAsync awaits an external callback then can claim speech after disposal; SubmitAsync also continues after the awaited clear callback. A callback can synchronously dispose its component before returning, so both continuations need the existing disposed guard. | patch G16 |
| P02 | high | The stronger Settings cycle reproduced a premature wrap at Theme: containDialogFocus omitted fluent-accordion-item, so an internal heading was treated as an unknown boundary and Preview, Reset and Done were skipped. Adding that existing host to the selector is the direct correction; forward/reverse inventory detects its removal. | patch G17 |
| P03 | medium | The settled reused-journey run failed because the new missing-detail fixture was nested inside the old announcement fixture, exposing two fc-surface-status nodes to its uniquely scoped assertion. Move the new fixture beside the old section within the existing query gate; each then owns its existing status boundary. | patch G18 |

All findings were classified individually before grouping. G01–G18 are direct corrections in existing implementation/test seams, add no production public surface, and cover the demonstrated states above. No intent change or spec amendment is needed. BH12 is rejected under the low-severity rule; no current result claims that unused exception.

### Review continuation — 2026-10-17

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| R-BH01 | false | A new result identity while the same detail stays missing is a repeated refresh; the approved decision requires silence. `MissingWithoutFilterEvidenceShowsNeutralReasonAndAnnouncesItOnce` covers the identity change. | reject |
| R-BH02 | medium | JavaScript acknowledges a measured height above 4096 after the generated C# handler returns without applying it, leaving virtualizer spacing below the rendered row height. | patch R-G01 |
| R-BH03 | maybe-false | `observeContent` traverses the document on scheduled measurements; user-visible cost has not been measured on a multi-grid page. A representative profile would settle this. | defer |
| R-BH04 | medium | `CancelMissingFocusAsync` skips module disposal when `cancelReplacementFocus` throws a handled interop exception. | patch R-G02 |
| R-BH05 | false | AE-09 requires zero critical findings; the established scanner intentionally blocks serious and critical while recording minor and moderate findings. | reject |
| R-BH06 | medium | The hardcoded `bmad-loop` executable path is not portable, but it is an agent-context hook unrelated to this story; the baseline already contained absolute hook paths. | defer |
| R-BH07 | false | The pre-existing 50 MiB raw-artifact cap correctly fails the retained oversized run. The result explicitly records this open gate, and splitting or weakening the root check would not make the visual failures pass. | reject |
| R-BH08 | false | CI supplies `FC_A11Y_EVIDENCE_RUN_ID` to both run and validator. Omitting it is an intentional local replay mode for an existing packet, not a current-run claim. | reject |
| R-BH09 | false | Eighteen visual failures are explicitly recorded as open; regenerating approved baselines without human visual approval violates the frozen constraints. | reject |
| R-BH10 | false | Windows, WebKit paint, real zoom/devices and human AT observations are already marked unperformed, and the story remains in-review. | reject |
| R-EC01 | medium | Any `dialog[open]`, including a nonmodal dialog, currently excludes visible outside controls from target evidence. | patch R-G03 |
| R-EC02 | medium | The text-clipping check inspects host/ancestor overflow but not the generated pseudo's own hidden overflow, so its clipped label can pass. | patch R-G04 |
| R-EC03 | medium | Independent confirmation of R-BH02's generated handler ceiling versus JavaScript acknowledgement. | patch R-G01 |
| R-VG01 | medium | StatusOverview uses the measured grid height but has only generated-source assertions; no rendered test updates its virtualizer after a measurement. | patch R-G05 |

All fourteen findings were classified individually before grouping. R-G01 joins R-BH02/R-EC03; the other patch groups each have one root. R-BH03 and R-BH06 are deferred under the review rules; no frozen intent change is needed.

### Current Build review — 2026-10-17

The blind, edge-case and verification-gap layers reviewed the baseline-to-current textual diff before any classification. The 453 MB diff includes retained evidence; the source/test findings were verified against current callers, guards and earlier triage. The route below records every finding individually before grouping.

| Finding | Verdict | Verified evidence | Route |
| --- | --- | --- | --- |
| BH01 | medium | `../../../archive-v6/build-records/13-6-accessibility-result.md` describes the prior committed `12e8b8e1` review patch as currently uncommitted at `0618c110`. Candidate identity is stale. | patch D1 |
| BH02 | false | `FrontComposerShell.razor` keys the renderer subtree by `ScopeBoundary.Generation`; `ShellScopeRemountClearsFeedbackAndCancelsHeldPriorScopeDispatch` proves tenant and user remount, feedback removal and cancellation. | reject |
| BH03 | maybe-false | The row observer measures materialized rows and remeasures as rows enter view. A mixed-height virtualized scroll trace is needed to establish a user-visible spacer error for unseen rows. | defer |
| BH04 | maybe-false | Carried R-BH03: document traversal cost has no representative multi-grid profile, and the observer still traverses on measurement. | carried defer; no new ledger entry |
| BH05 | low | Carried C2-BH10: a bare `addEventListener` target is not discoverable from DOM semantics, and no current changed consumer uses one. A general listener registry is disproportionate. | carried reject |
| BH06 | medium | `expectNoPageOverflow` resolved `aria-labelledby` against `ownerDocument`, which cannot find an ID in the same open shadow root. The three-engine fixture reproduces the missed valid grid label. | patch D2 |
| BH07 | medium | Existing cycle journeys cover palette and Settings, while destructive confirmation, abandonment, filter and view overlays lack the same full forward/reverse keyboard inventory. No new modal behavior is introduced by this review patch. | defer |
| BH08 | medium | The previous `motion.every` could pass on an empty list. The new three-engine fixture asserts all three CSS cue classes have reduced-motion paint; a live reconciliation-marker transition remains unproved here. | defer live transition; scoped CSS assertion added |
| BH09 | false | Actual 400% zoom is explicitly `not performed` in the result and blocks completion; neither the spec nor current result claims AE-02 closure. | reject |
| BH10 | false | NVDA, JAWS, VoiceOver and heard speech are explicitly unperformed and blocking, with the human checklist retained. | reject |
| BH11 | false | Physical devices, Windows execution and WebKit actual palette paint are explicitly open gates; no platform completion is claimed. | reject |
| BH12 | false | The result reports all 18 visual failures and the .NET failures as open; no passing broad-gate or story-completion claim is made. | reject |
| EC01 | medium | An offscreen nonfixed 30px button under a clipped root retained its full target size without a reachability probe. The three-engine fixture now rejects it. | patch D3 |
| EC02 | medium | Pointer partitioning used an overlapping element's uncut bounds, so a clipped 7px cover left a 23px reachable target certified as 30px. The three-engine fixture now measures the painted edge. | patch D4 |
| EC03 | medium | Fixed pseudo obstruction geometry assumed viewport coordinates even when its host establishes a transformed containing block. The three-engine painted-text fixture now requires pixel evidence. | patch D5 |
| EC04 | medium | Same offscreen reachability defect as EC01, independently reported from the B3 claim. | patch D3 |
| EC05 | medium | Same transformed fixed-pseudo geometry defect as EC03, independently reported from the B2 claim. | patch D5 |
| VG01 | medium | Pre-verified: no browser assertion checked the forced-colors paint of disabled informational palette shortcuts; generic contrast skips `aria-disabled` rows. The current state journey now does so in Chromium and Firefox. | patch D6 |
| VG-Other | medium | The hint's explicit color overrode the disabled row's `GrayText`; the CSS now assigns `GrayText` to disabled hints and context text, and the browser assertion checks the hint. | patch D6 |

D1–D6 are direct corrections in existing documentation, CSS and test helpers. No frozen intent, public API, threshold, dependency or approved screenshot changes. The previous full-candidate evidence remains historical; current checks and unresolved gates are recorded below and in the accessibility result.

### Resumed three-layer Build review — 2026-10-18

All three context-free layers returned before classification: ten Blind Hunter findings, two Edge Case Hunter findings and no Verification Gap findings. The full canonical baseline `3c8679628ebdb8995afc09f712a04fcde623695c` to candidate `1d2cc12eb467db048c41d1aee9c056f1e29e5fc1` diff was written to a system temporary file (940,978,821 bytes); nothing was staged in Git. Each finding is dispositioned separately below.

| Finding | Verdict | Verified evidence | Route |
| --- | --- | --- | --- |
| BR-BH01 native sizing exception | low | Carried BH12: User Agent Control validates appearance/inline styling rather than stylesheet provenance. Current real inventories use Spacing and make no User Agent Control claim; proving stylesheet origin adds machinery to the unused exception path. | carried reject; no new patch or deferral |
| BR-BH02 simple contrast opacity | medium | The simple helper used by real type/palette journeys ignores group opacity and stops at shadow boundaries. The new composed-ancestor regression fails on all three engines before correction. | patch P1 |
| BR-BH03 selected-option width | low | A closed 30px native select truncates its long selection. The current generated UI uses Fluent dropdown buttons, not this native-select value path; the existing native fixture deliberately permits native scrolling. Probing the native option popup or adding label-width policy is a nontrivial extension without a demonstrated changed operator consumer. | reject: unlikely current use, nontrivial fix |
| BR-BH04 missing recovery freshness | medium | Two awaited real component regressions fail against unchanged production source: a completion announces while ResultSettled is false, and an old episode consumes a replacement episode. Scope/surface checks alone do not guard result/group ownership. | patch P4 |
| BR-BH05 removed resize observations | maybe-false | observeContent registers successive materialized descendants without explicit unobserve; whether detached targets stay retained and create material memory or delivery cost is unmeasured. A pinned-engine detached-node/heap trace across repeated virtual windows would settle the outcome. | defer unverified medium |
| BR-BH06 mixed virtual windows | maybe-false | Carried current-review BH03: real tests cover materialized/later-row measurement, but a mixed-height virtual-scroll trace is still needed to establish an unseen-row spacer defect. | carried defer; no new ledger entry |
| BR-BH07 artifact size | false | Carried R-BH07/current-review BH12: the unchanged root byte gate correctly rejects retained oversized packets, and the result explicitly preserves failure rather than claiming a complete packet pass. | carried reject |
| BR-BH08 visual comparisons | false | Carried R-BH09/current-review BH12: all eighteen visual failures and the required owner decisions are recorded as open. Approved baselines cannot be regenerated as a substitute for approval. | carried reject |
| BR-BH09 human acceptance | false | Carried R-BH10/current-review BH10: all manual AT/heard-speech/actual zoom/device gates remain unperformed and block completion. No human observation or approval is inferred. | carried reject |
| BR-BH10 integrated .NET | false | Carried current-review BH12: prior broad .NET failures and later focused limitations are explicitly attributed; no full-suite pass is asserted. Current validation remains separate from those failed prior candidates. | carried reject |
| BR-EC01 fixed pseudo on transformed target | medium | pseudoBox checks ancestors starting at the target's parent. An identity-transformed target itself establishes a fixed containing block, while its clipped pseudo is incorrectly measured against the viewport. The new fixture fails on all three engines before correction. | patch P2 |
| BR-EC02 overlapping sibling glyphs | medium | Transparent-background sibling glyphs bypass the unrelated paint inventory and can erase a warning while nominal contrast certifies 21:1. The new fixture fails on all three engines before correction. | patch P3 |

P1–P4 are direct private implementation corrections under the existing opacity/paint/focus/stale-recovery requirements. No frozen intent change, public API, threshold reduction, baseline regeneration or dependency update is needed. The three helper regressions retain valid positive cases. Component regressions await the actual lifecycle task before asserting stale-completion effects. Prior evidence remains historical; manual/platform/visual/catalog/raw-size/owner/live-backend gates remain open.

### Code review pass 4 — 2026-10-23

All four layers returned before classification: Blind Hunter 16, Edge Case Hunter 17, Verification Gap 1 (pre-verified) and Acceptance Auditor 7. Synthetic Chromium probes against the HEAD helper reproduced R4-E1, R4-E3, R4-E4 and R4-E8. Each row is an individual verdict before grouping.

| Finding | Verdict | Verified evidence | Route |
| --- | --- | --- | --- |
| R4-A1 blocked attempt keeps prior outcome | medium | `9265b09f` moved the null clear after both denials; `PresentBlockedSubmissionAsync` never clears `_hiddenOutcome`; a test pins it | decision |
| R4-A2 fallback title and body | medium | Emitter `:2045`/`:2050` both fall back to `CommandWarningFallback`; the new theory pins both | patch G2 |
| R4-A3 revealed skip link | low | Page cycle runs `expectFocusVisible` on the revealed link; size/contrast are token/padding-bound | reject |
| R4-A4 reduced-motion fixture | medium | No `no-preference` positive control; outline never asserted | patch G3 |
| R4-A5 30s notice provenance | medium | AppHost `:167-178` lacks the variable; `fixtureOptions` comes from config. The 3,000ms sub-claim is false (bUnit coverage) | patch G4 |
| R4-A6 scope-change test | false | The remount assertion proves fresh per-instance `_hiddenOutcome` | reject |
| R4-A7 aria-hidden scroller | low | No such surface; the exclusion's purpose is unreviewed | reject |
| R4-V1 lease on dispose exit | medium | Pre-verified: no settlement probe on the `disposeOnClear` exit | patch G6 |
| R4-B1 multi-project ids | low | Probe: merging occurs only when the working directory is `tests/e2e/specs`; documented runs keep per-project spec ids; fails closed | reject (reclassified) |
| R4-B2 AppHost timings | medium | Same as R4-A5 | patch G4 |
| R4-B3 CLI parse guards | low | Unguarded `JSON.parse` at `:61-78`; fails closed with a poor diagnostic | patch G9 |
| R4-B4 PNG plausibility | false | Byte-bound to the final attempt's own attachment; dimensions out of scope by decision | reject |
| R4-B5 internal Playwright import | low | Recorded decision; exported subpath; fails loudly | reject |
| R4-B6 normal-focus fields | low | In-test assertions plus passed-attempt authority | reject |
| R4-B7 reduced motion | medium | Same as R4-A4 | patch G3 |
| R4-B8 unasserted focus move | low | Works today via route-focus `tabindex=-1`; direct assertion | patch G11 |
| R4-B9 overwritten reasons | low | `:259-260` replace earlier reasons; direct fix | patch G12 |
| R4-B10 per-element stale | low | Fails closed; current records match one element | reject |
| R4-B11 duplicate fallback | medium | Same as R4-A2 | patch G2 |
| R4-B12 row-metric guards | low | Cap omitted deliberately (R-G01); guards snapshot-pinned | reject |
| R4-B13 reflection | low | Established pattern; loud failure | reject |
| R4-B14 merged focus counter | low | `FocusCalls` counts two identifiers; direct fix | patch G13 |
| R4-B15 seam override proof | low | Registration order correct; the e2e lane exercises the seams | reject |
| R4-B16 Canvas probes | false | No html/body `color-scheme`; identical Canvas | reject |
| R4-E1 unrelated text-shadow | low | Probe throws "Text shadow composition needs pixel evidence"; direct reorder | patch G10 |
| R4-E2 unrelated flow pseudo | low | Fails closed; prefilter needs envelope geometry | reject |
| R4-E3 hidden ancestor | medium | Probe omitted a visible 10px button | patch G7 |
| R4-E4 escaped out-of-flow text | medium | Probe skipped a visible 1.2:1 label | patch G8 |
| R4-E5 later elevation layers | low | Real stroke margins exceed 10:1 | reject |
| R4-E6 stacked modals | low | Single modal reservation | reject |
| R4-E7 shared stale selector | low | Same as R4-B10 | reject |
| R4-E8 inline generated glyph | low | Probe false failure; fails closed; no current surface | reject |
| R4-E9 below-fold boundaries | low | Painted-state evidence by design | reject |
| R4-E10 missing text spacing | false | `ready()` applies it | reject |
| R4-E11 multi-stop shadow host | low | Fails closed; no current surface | reject |
| R4-E12 multi-project ids | low | Same as R4-B1 | reject (reclassified) |
| R4-E13 CLI parse guards | low | Same as R4-B3 | patch G9 |
| R4-E14 AppHost timings | medium | Same as R4-A5 | patch G4 |
| R4-E15 reduced motion | medium | Same as R4-A4 | patch G3 |
| R4-E16 hidden warning helper | false | Helper sees only Shell-built warnings | reject |
| R4-E17 same-identity episode | maybe-false | Reachability of a repeated `ResultIdentity` is unproven | carried defer; no new ledger entry |

### Code review pass 5 — 2026-10-23

All four layers returned before classification over the pass 4 fix delta: Blind Hunter 16, Edge Case Hunter 14, Verification Gap 6 (five pre-verified gaps plus one probe-confirmed other finding) and Acceptance Auditor 4. Two layers independently reproduced the hidden-ancestor background and nested-fixed false passes with Chromium probes.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| R5-V1 blocked disposal gap | medium | Pre-verified: no blocked-path disposal case | patch |
| R5-V2 non-blank title gap | medium | Pre-verified: only blank-title runtime cases | patch |
| R5-V3 hidden ancestor background | medium | Probe 13.08:1 vs white pixels | patch |
| R5-V4 visibility fixtures | medium | Pre-verified: no focus/clipping fixture | patch |
| R5-V5 AppHost runtime binding | medium | Pre-verified; no AppHost harness | carried defer (R-VG02) |
| R5-V6 nested fixed escape | medium | Probe: sample dropped under absolute wrapper | patch |
| R5-A1 hidden ancestor background | medium | Same as R5-V3 (probe 21:1) | patch |
| R5-A2 nested fixed escape | medium | Same as R5-V6 | patch |
| R5-A3 zero capability | low | Spec entry named zero and multiple; only multiple/unreadable reported | patch |
| R5-A4 renderer-level A1 proof | medium | Tests assert callbacks only | patch |
| R5-E1 newer attempt race | low | Narrow pre-existing interleaving | reject |
| R5-E2 Detail equals Title | low | Direct dedupe on the same bar | patch |
| R5-E3 hidden host pseudo | low | Pre-existing exclusion; restructure needed | reject |
| R5-E4 hidden ancestor background | medium | Same as R5-V3 | patch |
| R5-E5 escaped intermediate backgrounds | medium | `background()` walks every ancestor; new exposure from R4-E4 | patch |
| R5-E6 nested fixed escape | medium | Same as R5-V6 | patch |
| R5-E7 containing-block cases | low | Direct predicate additions | patch |
| R5-E8 propagated overflow | low | Conservative extra samples only | reject |
| R5-E9 visibility collapse | low | Existing pattern; no surface | reject |
| R5-E10 null report | low | `report.suites` TypeError; direct guard | patch |
| R5-E11 null state evidence | low | `evidence.engine` TypeError; direct guard | patch |
| R5-E12 null capability | low | Silently absent; direct guard | patch |
| R5-E13 confirm-delay override | low | Explicit developer override | reject |
| R5-E14 clipping traversal | medium | `visit` returns at the hidden element (`:990`) | patch |
| R5-B1 shadow-only overlap | medium | Glyph boxes exclude shadow/stroke extent | patch |
| R5-B2 hidden host pseudo | low | Same as R5-E3 | reject |
| R5-B3 visibility coverage | medium | Same as R5-V4 | patch |
| R5-B4 helper containing blocks | low | Pre-existing, fails closed | reject |
| R5-B5 containing-block cases | low | Same as R5-E7; `contain: paint` clipping pre-existing | patch (direct part) |
| R5-B6 validator guards | low | Same as R5-A3/E10-E12 | patch |
| R5-B7 visible-form blocked attempt | false | Decision 2 is zero-field only | reject |
| R5-B8 newer attempt race | low | Same as R5-E1 | reject |
| R5-B9 blocked-path proofs | medium | Same as R5-V1/R5-A4 | patch |
| R5-B10 lease negative control | low | Direct in-callback assertion | patch |
| R5-B11 merged focus counters | low | Direct per-identifier assertions | patch |
| R5-B12 AppHost pin provenance | medium | Same as R5-V5 | carried defer |
| R5-B13 undersized reason | low | Reachable area is undersized | reject |
| R5-B14 rendered fallback | medium | Same as R5-V2; chain sub-claim carried false | patch |
| R5-B15 outline color | low | Forced colors mask authored color | patch |
| R5-B16 dead parameter | low | Single caller passes `false` | patch |

### Code review pass 6 — 2026-10-23

All four layers returned before classification: Acceptance Auditor 11, Blind Hunter 16, Edge Case Hunter 16, Verification Gap 7 (six mutation-verified gaps plus one probe-confirmed other finding). Duplicates are grouped by root cause in the Pass 6 checklist; every finding keeps the verdict below.

| Findings | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| R6-A2, R6-B15, R6-E16 | medium | Reduced-motion rule paints 35% brand outline (~1.6:1) | decision → patch (supplementary cue) |
| R6-V1–V4, R6-A4, R6-A5, R6-B16 | medium | Mutants pass all 146 synthetic fixtures; only scratch probes fail | patch |
| R6-E12 | low | `\bcontain\b` matches `contain-intrinsic-size` | patch |
| R6-A7, R6-B11, R6-E6 | low | Outside samples start at the parent | patch |
| R6-E8 | low | Zero-area fill can be neither inside nor disjoint | patch |
| R6-A8, R6-B13 | low | Separate `expectTextContrast` walk unchanged | patch |
| R6-A1, R6-B7 | medium | Claimed speech/focus assertions absent | patch |
| R6-A9, R6-B4, R6-E15 | low | No blocked-path precondition (red run currently proves it) | patch |
| R6-B5, R6-E5 | low | Scope branch focuses after a disposing callback | patch |
| R6-E4 | low | Any denial satisfies the control | patch |
| R6-B3, R6-E3, R6-V5 | low | Trim and EntityLabel branches unexercised | patch |
| R6-A3, R6-B6, R6-E14 | low | Merged/one-sided counters remain | patch |
| R6-A10, R6-B8, R6-B9, R6-E13, R6-V6 | low | Probed `suites:[null]`, `results:{}`; `{"suites":{}}` untested | patch |
| R6-B10 | low | Literal in three files | patch |
| R6-A6 | low | Missing valid counterpart | patch |
| R6-B12, R6-E7 | medium | Pre-existing containing-block fill assumption | defer |
| R6-A11 | medium | No candidate digest; result predates changes | defer (Evidence task) |
| R6-B1, R6-E1, R6-E2 | low | Heuristic normalization | reject |
| R6-B2 | low | One-sentence hidden outcome by design | reject |
| R6-B14, R6-E11, R6-V-Other | low | Synthetic only; carried R5-E3 | reject |
| R6-E9 | low | Approximation, no surface | reject |
| R6-E10 | low | Carried R5-E9 | reject |

### Code review pass 7 — 2026-10-23

All four layers returned before classification over the pass 6 fix delta: Blind Hunter 18, Edge Case Hunter 9, Verification Gap 2 (one pre-verified gap plus one probe-confirmed other finding) and Acceptance Auditor 4. Each row is an individual verdict before grouping.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| R7-A1 sweep premise | medium | Coordinator `:228` dispatches the sweep for any changed lane; `succeeded:false` → `Idle` → no Reconnected notice | decision → patch (supplementary, corrected rationale) |
| R7-A2 result omits sweep disposition | low | No "sweep" in the result | defer (Evidence task) |
| R7-A3 in-flow zero-height fill | medium | Probe: 15.46:1 false pass; pre-existing | defer |
| R7-A4 unconstrained toThrow | low | Same as R7-B14 | patch |
| R7-V1 non-disposed scope focus | medium | Pre-verified: no runtime `focusAttemptedControl` assertion | patch |
| R7-V2 will-change regression | medium | Probe: backdrop-filter/transform-style/offset-path create containing blocks in 3 engines | patch |
| R7-B1 continuation after dispose | false | Disposed render is a renderer no-op; only logging follows | reject |
| R7-B2 post-admission scope exits | low | Immediate return; `finally` releases; unchanged | reject |
| R7-B3 vacuous focus rows | low | Positive-control half same as R7-V1 | patch (with R7-V1) |
| R7-B4 stale scope-row test text | low | Comment/flag say "clear"; restore outside `finally` | patch |
| R7-B5 distinct-Detail row | low | No distinct Detail; fallback absence unasserted | patch |
| R7-B6 case-variant title | low | Carried R6-B1/E1/E2 | reject |
| R7-B7 focus windows | false | Whole-test checks are stricter; overlay restore path unreachable | reject |
| R7-B8 IndexOf −1 | low | Throws instead of a named assertion | patch |
| R7-B9 visibility collapse | low | Carried R5-E9 | reject |
| R7-B10 containing-block fill | medium | Same root as R6-B12/R7-A3 | defer |
| R7-B11 positioned pseudo | low | Pre-existing; no surface; threading needed | reject |
| R7-B12 backdrop-filter | medium | Same as R7-V2 | patch |
| R7-B13 content-visibility hidden | low | Conservative extra sample; no surface | reject |
| R7-B14 unconstrained toThrow | low | Any error satisfies the negative | patch |
| R7-B15 CLI prefix | low | Duplicated prefix; stale message | patch |
| R7-B16 d.mts coverage | false | No TS consumer; loud typecheck failure | reject |
| R7-B17 unpinned status | false | Single source by R6-B10; loud on change | reject |
| R7-B18 sweep comment | medium | Same as R7-A1 | decision → patch |
| R7-E1 scope StateHasChanged | false | Same as R7-B1 | reject |
| R7-E2 focus after import | false | Instance-unique id; disconnected control | reject |
| R7-E3 IndexOf −1 | low | Same as R7-B8 | patch |
| R7-E4 dedupe rows | low | Distinct-Detail part with R7-B5; case part carried | patch / reject |
| R7-E5 visibility collapse | low | Carried | reject |
| R7-E6 hidden target | low | Pre-existing; guard needed | reject |
| R7-E7 positioned pseudo | low | Same as R7-B11 | reject |
| R7-E8 seeded block outside fill | medium | Known R6-B12 | defer |
| R7-E9 will-change/offset-path | medium | Same as R7-V2; bare `offset-path` undemonstrated | patch |

### Code review pass 8 — 2026-10-24

All four layers returned before classification over the pass 7 fix delta: Blind Hunter 12, Edge Case Hunter 11, Verification Gap 2 (no gaps; two other findings) and Acceptance Auditor 5. Each row is an individual verdict before grouping.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| R8-B1 hidden attempted control | medium | Scope branch focuses `_formDomId-submit` inside `display:none`; other blocked reasons use the trigger | decision → defer (pre-existing 13.3) + patch (assertion wording) |
| R8-B2 computed offset-path | medium | Probe: `ray(0deg)` contains; Chromium/Firefox keep `transform:none` | patch |
| R8-B3 prefixed will-change aliases | low | Probe-real; no surface; needs a per-engine table | reject |
| R8-B4 unobservable backdrop clause | low | Filtered-paint throw precedes containment; deletion still passes | patch |
| R8-B5 unpinned prefixed oracle | low | Prefixed rows accept either result | patch (with R8-A3) |
| R8-B6 `\S+` report path | low | A spaced temp path fails | patch |
| R8-B7 duplicated prefix literal | low | Drift fails loudly | reject |
| R8-B8 return pin / comment | false / low | Runtime scope test fails on fall-through; comment imprecise | reject / patch (with R8-E6) |
| R8-B9 vacuous focus rows | low | No form focus by design; valid negative guard | reject |
| R8-B10 hand-kept candidates | low | No new branch; case part carried | reject |
| R8-B11 sweep wording / contrast | low / decided | Grid-host class; contrast decided by R7-A1 | patch / reject |
| R8-B12 matcher-name throw | false | The ratio is the only possible failure | reject |
| R8-A1 negative-control count | low | 10 fail, not 7 (Firefox omitted) | reject (spec edit; recorded here) |
| R8-A2 unobservable backdrop clause | low | Same as R8-B4 | patch |
| R8-A3 "every engine" comment | low | Chromium/Firefox take the escaped branch | patch |
| R8-A4 `\S+` report path | low | Same as R8-B6 | patch |
| R8-A5 sweep result record | low | Carried R7-A2 | reject (carried) |
| R8-E1 will-change case | low | Probe: `TRANSFORM` kept, contained in 3 engines | patch |
| R8-E2 prefixed aliases | low | Same as R8-B3 | reject |
| R8-E3 computed offset-path | medium | Same as R8-B2 | patch |
| R8-E4 untested backdrop branch | low | Same as R8-B4 | patch |
| R8-E5 invocation race | maybe-false | No pending interop; exact count | reject |
| R8-E6 unguarded method anchors | low | `IndexOf(…, -1)` throws | patch |
| R8-E7 return pin | false | Same as R8-B8 | reject |
| R8-E8 case-variant title | low | Carried | reject |
| R8-E9 `\S+` report path | low | Same as R8-B6 | patch |
| R8-E10 separate-line prefix | false | One `console.error`; inline duplicate fails | reject |
| R8-E11 sweep "rows" | low | Same as R8-B11 wording | patch |
| R8-V1 unobservable backdrop clause | low | Same as R8-B4 | patch |
| R8-V2 hidden attempted control | medium | Same as R8-B1 | decision → defer + patch |

### Native findings correction review — 2026-11-04

Scope: the uncommitted `src`/`tests` delta on HEAD `85d223d6`; the full baseline diff covers 1,942 files. The blind, edge-case and verification-gap layers all ran; the spec was the edge-case claims file. Every finding was verified individually before grouping, and none matched an earlier logged row. There was no intent_gap or bad_spec entry, so no loopback ran and `review_loop_iteration` is unchanged.

| Finding | Verdict | Evidence | Route |
|---|---|---|---|
| NBH01 | low | `FcCommandPalette.razor.css:3-4` still calls `.fc-palette-root` the role="dialog" landmark; D3 removed that role from the root. | patch NG02 |
| NBH02 | medium | Fluent maps `options.Modal = true` (`FrontComposerShortcutRegistrar.cs:171`) to a type whose `dialogRole` is `alertdialog`. The subagent's pre-fix trace already showed an unnamed host `alertdialog` above the nested `dialog`. D3 made that pre-existing host role the only one, and NVDA speaks it as "dialog". The semantic misuse predates this change, and correcting it changes Fluent modality. | defer ND01 |
| NBH03 | low | The `autofocus` comment in `FcCommandPalette.razor` says it replaces the interop round trip. `OnAfterRenderAsync` still awaits `FocusSearchAsync()` after `containDialogFocus`, so it is a fallback, not a replacement. Losing focus during that millisecond window was not demonstrated. | patch NG03 |
| NBH04 | low | The hydration guard does silence a selection made while hydration is not `Hydrated`. Every path that stays non-hydrated is transient or terminal: the prerender deferral is re-run by `StorageReadyAction`, `ScopeChangedAction` resets `StorageReady` and `ScopeReadinessGate`, which re-hydrates, cancellation ends the circuit, and an unresolved scope renders `fc-scope-blocked`. The window is unlikely, and the fix would add action subscriptions. | rejected |
| NBH05 | false | The three preconditions hold. Fluxor notifies `IActionSubscriber` before effects; `FirstMeasuredViewportTierRecomputeIsSilent` would fail otherwise. The announcer is subscribed before the watcher's JS callback, as render-order siblings in `FrontComposerShell.razor`. A second tier report is a genuine change. No failing order was named. | rejected |
| NBH06 | low | `LaterViewportForcedChangeIsAnnouncedOnce` asserts the text only and never counts announcements; the name over-claims. | patch NG04 |
| NBH07 | low | Each grid `focusin` rewrites the cell's inline `scroll-margin-block-start` even when unchanged. The resulting style mutation schedules one extra row-metric probe per focus. The Fluent claim is true: `FluentDataGrid.razor.js:100` sets the sticky-header `offsetHeight` margin for arrow navigation. | patch NG05 |
| NBH08 | false | A three-engine experiment on a 12-column nowrap fixed table in a 1000 px region shows the rule changes nothing in Chromium or WebKit: table 1000 / scroll 1173 and 1000 / 1215, identical before and after. Only Firefox changed, from 17,895,690 to 1000. The desktop nowrap overflow therefore predates D1. | rejected |
| NBH09 | medium | The shell `main` is `div role="main"`, so any bare `<header>` that adopter content renders inside it can become an extra banner in Firefox. The in-repo surfaces use the presentation pattern (`FcPageHeader`, `FcHomeDirectory`). The issue predates this change. | defer ND03 |
| NBH10 | low | The two document observers last for the page and do bounded work per insertion. A stale label would need an in-place culture or label change without reinsertion, which was not demonstrated. The fix adds lifecycle code. | rejected |
| NBH11 | low | The removal entry is lost only if one `fluent-dialog` element is detached and re-attached. Blazor creates a new host per opening, and the `toggle` path stays registered. Unlikely, and the fix needs a host-to-mark map. | rejected |
| NBH12 | low | Needs an Escape consumed inside the dialog followed by a close with no user input (server push or scope change); returnFromEscapeDismissal also yields when focus has moved elsewhere. Unlikely, and the fix adds guards. | rejected |
| NBH13 | false | FX6 explicitly requires a WCAG 2.4.11 disposition, and 2.4.11 decides whether a focused component is entirely hidden. The link's canonical `focusGeometry` check, which includes occlusion, covers header coverage of the actionable control. | rejected |
| NBH14 | medium | The O1 browser test clears storage before every load, so no test loads with a stored preference (the same gap as NVG01). The fixed 1500 ms wait is a weaker concern, and the bUnit pin closes the guard gap. | patch NG01 |
| NBH15 | low | The O5 test never asserts that the heading holds focus before PageDown, so a scroll from another in-scrollport control could satisfy it. | patch NG06 |
| NBH16 | false | No caller diverges. bUnit pins `data-fc-dialog-label` on both sources, and the D3/O4 browser tests pin both resulting names, including the Fluent `{id}-drawer` link. | rejected |
| NEC01 | low | Same claim and evidence as NBH04. | rejected |
| NEC02 | low | Needs a non-Escape key or pointer inside the palette within the Blazor close round trip; the existing guarded return still restores the origin a frame later. Unlikely, and the fix adds state. | rejected |
| NEC03 | low | With a null origin, the existing `restoreOverlayOrigin` fallback runs unchanged, so this is pre-existing behaviour and not a regression. The suggested heading fallback is new behaviour. | rejected |
| NEC04 | low | Needs history navigation while the inert modal Settings dialog is open, followed by Escape. Unlikely, and the fix adds route state. | rejected |
| NEC05 | low | A click inside the content maps to `#fc-main-content` (tabindex -1, as before). Only the 12 px `Padding.All3` gutter now focuses the scrollport in Chromium/WebKit, and Firefox already did so before. Unlikely, and the fix adds a guard. | rejected |
| NEC06 | medium | Confirmed natively. In both the 2026-11-03 canonical run and `fx8-nat`, stop 2 of `traversal-home-400` is the global-scrollbar layout DIV, read as one record: banner, main, footer. The issue predates O5, which addressed only the desktop `.fc-shell-content`. A `tabindex` on the layout root changes click focus for the whole page. | defer ND02 |
| NEC07 | false | Same experiment as NBH08: Chromium and WebKit are unchanged and only Firefox's runaway width is corrected. | rejected |
| NEC08 | medium | `LoadTimeHydrationChangeIsSilent` hydrates `UserPreference` null with zero viewport reports, so the viewport guard alone keeps it silent. | patch NG01 |
| NEC09 | low | If `fc-keyboard.js` failed to import, the palette key filter and combobox registration would fail too, so the palette would be unusable regardless of its name. | rejected |
| NVG01 | medium | Pre-verified gap. No test hydrates a non-null stored preference through `FcDensityAnnouncer`. Removing the hydration guard would announce a stored Roomy on load while every current test stays green. | patch NG01 |

Groups:
- **NG01** (NVG01, NEC08, NBH14): add a bUnit regression that hydrates a stored preference, after two tier reports, and stays silent.
- **NG02:** CSS comment.
- **NG03:** autofocus comment.
- **NG04:** test name.
- **NG05:** skip the unchanged margin write.
- **NG06:** O5 heading-focus assertion.
- **Deferred:** ND01–ND03 are recorded in `../../../deferred-work.md`.

**Patch verification (2026-11-04).**

- **Patches.** The implementation subagent applied NG01–NG06. Its red check for NG01 removed the hydration guard and saw only `HydrationWithStoredPreferenceIsSilent` fail (6 run, 1 failed). It then restored the guard byte-for-byte (`6d06f0a3…`).
- **Parent re-verification**, from `src`/`tests` patch SHA-256 `b6a0c10b724913409d0d0dcce3691f71c914d6ffae9059607801d6d35ff5677d` on HEAD `85d223d6`:
  - Debug Counter and Shell.Tests builds exit 0.
  - The touched-component bUnit set plus `FluentConformanceTests` and `DensityNoPerComponentLogicLintTest` pass **105/105**.
  - TypeScript exits 0.
  - The complete `specimen-accessibility`, `responsive-accessibility` and `accessibility-state-matrix` specs plus `palette-native-accessibility` ran with two workers and no retries: Chromium **389 passed**, Firefox **387 passed / 2 named skips**, WebKit **387 passed / 2 named skips**. Every artifact validator passed, and no approved PNG changed.
  - Report JSON SHA-256: Chromium `5bda42fa…`, Firefox `f576096a…`, WebKit `ccf8beb2…`.
- **First attempt.** The identical test run had already passed, but the parent had overridden the reporters with `--reporter=line`. The validators therefore found no HTML/JUnit/JSON artifacts and exited 1. That was a parent invocation error, not a product result, and the rerun above used the configured reporters.
- **Cleanup.** The host is stopped and port 5070 is closed.

**Completion status (2026-11-04).** Build step 5 would set this spec to `done` and the sprint entry to `review`. Neither change is applied. The frozen intent says "Missing human evidence leaves this story incomplete", and the eighteen human checklist boxes, the owner decisions and the WebKit capability acceptance remain open. The spec therefore returns to `in-progress`, and `../../../archive-v6/sprint-status.yaml` stays `in-progress`.

### Owner-acceptance review — 2026-11-14

**Scope.** Blind Hunter, Edge Case Hunter and Verification Gap reviewed this continuation's delta against HEAD `c24a7a27`: 23,608 bytes across the result, the spec and `../../../deferred-work.md`. The literal `baseline_commit` range is 16.4 MB across 2,125 files, mostly unrelated main-line work. That range is beyond review, and earlier continuations' deltas carry their own triage rows. The AE-02 entry needed the human, so this counts as review loop 2. The decision was obtained in place ("Accept current evidence"), and only documentation was patched.

| Finding | Verdict | Evidence | Route |
|---|---|---|---|
| OAVG01 | low | The ticked Evidence task names `evidence/…/review-current-2026-10-17/`, which the 2026-10-23 policy removed. The story-mode validator adds one `checked task lacks evidence` instance; eleven same-class instances exist at HEAD, and the global validator exits 0. | patch OAP12 |
| OAVG02 | medium | The record said the frozen intent was unchanged while relying on an Owner override of its Never clause and Manual row. | patch OAP1 |
| OABH01 | medium | Same contradiction; the record did not quote the question that cited the frozen rule. | patch OAP1 |
| OABH02 | medium | `completed` rows without a human tester contradict the template; the record claimed the template was untouched. | patch OAP2 |
| OABH03 | medium | The `completed` rows lacked template fields; "Pass with failures" was neither Pass nor Fail; a system path appeared. | patch OAP2 |
| OABH04 | low | Post-v1 rows copied JAWS-specific release impact onto VoiceOver, tablet and phone. | patch OAP2 |
| OABH05 | low | The ledger said "before v1 sign-off" against `post-v1`, and the real-device basis was unstated. Its no-DW-id claim is false: the prescribed ledger format has no id. | patch OAP14 |
| OABH06 | low | The result had no status statement and no recorded validator, diff or preservation checks. The sprint part is false: step 5 syncs sprint status. | patch OAP13 |
| OABH07 | medium | No current-build CI link. With the Owner's read-only consent, CI success and the cancelled Quality run are now recorded. | patch OAP11 |
| OABH08 | low | The run could not be reproduced: invocation, runner-file hashes, console and host logs, and the artifacts path were missing, and "preceding" should have been "following". | patch OAP4 |
| OABH09 | low | "None of its checks are altered" overstated the change. The start guard and cleanup changed; check bodies did not. | patch OAP6 |
| OABH10 | medium | NVDA kept writing the evidence log after the run, with 35 post-run `Speaking` records, so the hash went stale and private activity was captured. | patch OAP3 |
| OABH11 | false | The liveness concern does not hold for this run: the last in-run speech is at 10:45:36.644, after both idle windows. Ledger and walkthrough updates for external tooling are rejected; human walkthroughs start NVDA normally. | rejected |
| OABH12 | low | Matching statuses alone did not show identical failures. The details are verified byte-identical, the D2/FX6 naming is aligned, and O2 stays deferred. | patch OAP7 |
| OABH13 | low | Only two modules were fetched over HTTP, and hashes were truncated. Full hashes are now recorded; `fc-datagrid.js` identity comes from the pathspec. | patch OAP8 |
| OABH14 | medium | The AE-02 High was closed without the operation map. Resolved by the Owner ("Accept current evidence"), with the operating journeys attributed to the 2026-11-02 map. | patch OAP9 |
| OABH15 | low | The AE-07 extension cited no test. The forced-colors `reconciliation outline retains contrast and keyboard focus` test passed in the reused run. | patch OAP10 |
| OABH16 | low | The identity pathspec omitted `deps.*.props`, `.gitmodules` and `.github`. The extended command exits 0, and a successor rule is added. | patch OAP5 |
| OAEC01 | false | Spec `in-review` with sprint `in-progress` is the expected state mid-review; step 5 syncs sprint status. | rejected |
| OAEC02 | medium | The log hash went stale as NVDA appended. | patch OAP3 |
| OAEC03 | medium | Later Owner speech reached the evidence log. | patch OAP3 |
| OAEC04 | low | No idle gate was used. The foreground stayed with Firefox: the key server refuses keys otherwise, and every keyed check ran. Owner input inside Firefox is disclosed as unexcludable. | patch OAP6 |
| OAEC05 | false | The log header shows the runner `nvda-config`, and the log exists only because of the `-f` launch. | rejected |
| OAEC06 | false | NVDA was alive throughout; see OABH11. | rejected |
| OAEC07 | false | NAT1a starts with `openPage(scenarioPath)`, which resets the state after the probe Tab. | rejected |
| OAEC08 | low | The artifacts path, DLL hashes and `fc-datagrid.js` identity were missing. | patch OAP4 |
| OAEC09 | low | The host environment was cited as "preceding"; it is now cited by anchor with this run's artifacts path. | patch OAP4 |
| OAEC10 | low | The pathspec omissions; see OABH16. | patch OAP5 |
| OAEC11 | medium | Template fields missing; see OABH03. | patch OAP2 |
| OAEC12 | medium | Result is now recorded as Fail on 4/31, with issue references. | patch OAP2 |
| OAEC13 | medium | MAN-136-ZOOM lacked an explicit decision; decision 4 now provides it. ZERO-FIELD is an AT journey covered by decision 2. | patch OAP9 |
| OAEC14 | low | The UX-136-REVIEW row still read "three High open"; it is superseded by the leading section. | patch OAP13 |
| OAEC15 | low | The bounded-check sentence still said manual observations stay open; it is superseded by the amendment. | patch OAP13 |
| OAEC16 | medium | CI link missing; see OABH07. | patch OAP11 |
| OAEC17 | low | The new ledger entry sat under the 2026-11-04 code-review heading. | patch OAP14 |
| OAEC18 | medium | The record's account of AC2 contradicted the Owner override; see OAVG02. | patch OAP1 |
| OAEC19 | medium | The matrix task closure rests on the D2/FX6 and D3 Owner dispositions; AE-05 and AE-09 are not met by behavior. | patch OAP15 |
| OAEC20 | medium | AE-02 operation mapping; see OABH14. | patch OAP9 |
| OAEC21 | low | The native invocation was missing and the build used a placeholder. | patch OAP4 |

Groups, all documentation patches applied by the parent, since there was no implementation subagent:

- **OAP1:** an explicit renegotiation statement quoting the question.
- **OAP2:** full template fields, Fail 4/31 with issue references, and per-row post-v1 fields.
- **OAP3:** NVDA log frozen at the run end (`d7c4128a…`), with the post-run tail removed.
- **OAP4:** commands, file hashes and anchors.
- **OAP5:** extended pathspec and successor rule.
- **OAP6:** guard changes, liveness and foreground evidence.
- **OAP7:** failure identity and naming.
- **OAP8:** module hashes.
- **OAP9:** the AE-02/ZOOM decision.
- **OAP10:** AE-07 test citation.
- **OAP11:** hosted results.
- **OAP12:** Evidence-lane supersession.
- **OAP13:** status, checks and supersession sentences.
- **OAP14:** ledger wording and heading.
- **OAP15:** the AE-05/AE-09 disposition basis.

No defer and no code change.

### Committed heading-reflow continuation review — 2026-11-14

All three independent layers returned before triage: ten Blind Hunter findings, one Edge Case Hunter finding and one Verification Gap Other finding. The full original-baseline diff has 2,126 files / 16,468,823 bytes, SHA-256 1de8f6c7d777e4814a1672c95a7492235e50e9211e38c67f93950683a763a979. Reviewer coverage is selective: current keyboard/observer tests plus accessibility runtime/evidence/reusable-testing seams; no exhaustive audit of unrelated repository history is claimed. No Git staging occurred. Raw scope and parent probes are retained externally at /home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406.

| Finding | Verdict | Individual verified evidence | Route |
| --- | --- | --- | --- |
| H2-BH01 cached intersection before recovery | medium | Parent actual-module browser probe scrolls to 900 and changes the ancestor width in the same task; the native ResizeObserver returns scrollTop to 400 in Chromium, Firefox and WebKit. Waiting for IO before resize in the existing regression hides this order. | bad_spec H2-G1 |
| H2-BH02 zero-area edge intersection | medium | Parent scrolls the 40px heading exactly above the scrollport, waits for IO, then resizes: all three engines return scrollTop 440 to 400. Default-threshold isIntersecting includes edge adjacency although no heading area is visible. | bad_spec H2-G2 |
| H2-BH03 removed resize subscriptions | maybe-false | Carried BR-BH05: unchanged observeContent registers successive descendants without unobserve. The earlier unverified-medium route already requests a representative detached-node/heap trace; a small observer-count probe still does not establish material user cost. | carried defer; no duplicate ledger entry |
| H2-BH04 in-place dialog-label change | low | Carried NBH10: the unchanged document observer handles insertions, while an in-place label change needs additional attribute/lifecycle handling. Existing source labels and named-dialog tests retain the prior rejected verdict. | carried reject |
| H2-BH05 rewritten proxy description relationship | low | observeFieldAccessibility captures explicit description IDs and does not watch aria-describedby. The actual typed-name caller uses stable description IDs and invokes the bridge in OnAfterRenderAsync; generated-field descriptions are also stable. Rewiring that relationship synthetically reproduces stale text, but no current caller changes IDs. Supporting dynamic references needs subscription bookkeeping. | reject: uncommon current use; nontrivial fix |
| H2-BH06 reversed/empty focus bounds | low | validateStateEvidence checks finite systemFocus edges but never requires right > left or bottom > top. The reviewer supplied an accepted reversed box; native producers return valid DOMRects, so present operational impact is small. Two direct comparisons reject malformed retained evidence. | patch H2-P1 |
| H2-BH07 ignored normal-focus/phase fields | low | Carried R4-B6: unchanged in-test normal-mode geometry, active-element retention and final-passed-attempt ownership already fail the live journey. Validating optional recorded normalFocus/phase fields again would add the previously rejected schema machinery. | carried reject |
| H2-BH08 invalid RGB channel values | low | The theme reducer accepts invalid light-state channel strings because NaN < 384 is false. The current canvas producer returns Uint8Clamped channels; direct finite-number/range checks close the malformed-packet gap without expanding the schema. | patch H2-P2 |
| H2-BH09 reusable Equivalent overlap | medium | UxAccessibilityAssertions validates dimensions/ordinals without overlap rejection. Git history attributes this public adopter helper to separate Story 13.7 commits beginning 7f57da411c3abf8e1d459d0611c49632c07393a7; it predates the current continuation and is not this story's browser validator. | defer H2-D1 |
| H2-BH10 reusable audit count validity | medium | TestAccessibilityEvidenceRecorder only requires AE09 counts to be present and checks CriticalFindingCount > 0 for Passed; negative counts evade it. This separate Story 13.7 helper predates the current continuation. | defer H2-D2 |
| H2-EC01 scroll plus ancestor resize before IO | medium | Independently reproduced by the reviewer and parent with actual native ResizeObserver delivery, without a synthetic resize event; all three parent engines snap 900 to 400. | bad_spec H2-G1 |
| H2-VG-O01 focus before registration | medium | Parent pre-focuses the heading, registers, scrolls to 900, waits, then resizes. Every engine returns to 400 because no observer is attached until that resize. Initial observation can begin at registration while retaining the agreed true default until IO delivers. | patch H2-P3 |

Individual verdicts precede grouping. H2-G1 and H2-G2 are separate visibility-order/positive-area defects; H2-P1/P2/P3 are direct existing-seam corrections. The bad-spec entries trigger non-frozen re-derivation at review iteration 3. No product code was created in this resumed run to revert: preserve the user's committed 504778cd and all previously committed work. Lower patch/defer actions are retained for completion after re-derivation; no prior deferred entry is repeated.

### Refinement verification and independent review — 2026-11-14

All layers completed before classification: Blind Hunter ten findings, Edge Case Hunter one finding, Verification Gap no findings. The original-baseline diff is preserved (2,126 files / 16,508,589 bytes; SHA-256 070f6e947038bec2216eb9bb10fb36214f48e8db7fb935708c3561c138501cf0). Detailed review is selective over the current refinement and directly referenced runtime/tests; no exhaustive historical audit is claimed. Independent parent controls now preserve scroll/focus in all nine prior cases across three engines. A separate queued-frame parent probe still reproduces 900 to 400 in every engine. Raw inputs/probes and exact source/report checks are retained externally at /home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406/iteration-3.

| Finding | Verdict | Individual evidence | Route |
| --- | --- | --- | --- |
| H3-BH01 stale generation disposes metrics | medium | disposeViewKey disposes/deletes rowMetrics before the existing perInstance generation guard. The reviewer's actual-module probe retains only the initial 42px height after stale-generation disposal and an 80px content change. The existing guard can precede both kinds of cleanup. | patch H3-P1 |
| H3-BH02 hidden Fluent editor absorbs wrapping Tab | medium | The actual candidate filter checks client rectangles/shadow input but no computed visibility. A visibility:hidden host keeps rectangles, becomes the first candidate, then cannot accept focus after preventDefault. The reviewer reproduced focus remaining on the last button. Filter that demonstrated hidden state in the existing predicate. | patch H3-P2 |
| H3-BH03 mounted dialog label mutation | low | Carried H2-BH04/NBH10: unchanged insertion-only observer and in-place label-change claim; preserve the existing rejected verdict and route. | carried reject |
| H3-BH04 missing episode ends the filter family | medium | The component claims family missing:ViewKey, but the exit uses filter:ViewKey. ClaimTransitionEpisode retains an unended same-key group; Release cancels without ending it, and the coordinator rejects its closed/delivered message. Missing to present to the same missing identity can therefore lose the new fallback cue. Correct the claimed family and retain co-mounted final-claim ownership. | patch H3-P3 |
| H3-BH05 token-store loss after restart/rerouting | medium | The session-bound provider and process-local dictionary return no token after cache loss. This is deliberately fail-closed session isolation from separate auth work (f577f958ed1c043eec7feabc4885f59d48428818); reauthentication or a shared credential-store decision belongs to that independent backend capability, not this UI verification intent. Never restore ambient-cookie token fallback. | defer H3-D1 |
| H3-BH06 optional typed-name help association | low | ConfirmationHelp is displayed following the field, while aria-describedby names the body only. No in-repo caller sets this optional Story 2.14 parameter. Supporting the unused association needs a conditional referenced ID/native-description path; retain ordinary visible reading order without expanding that path here. | reject: uncommon current use; extra relationship branch |
| H3-BH07 Cancel during pending confirmation | medium | Both callbacks can execute: InvokeCancelAsync only checks _cancelled. The original-baseline method also had no in-flight/completion guard, so the dual-callback behavior predates this story; later typed-name guards do not create it. Defining Cancel after dispatch is a separate destructive-interaction contract decision. | defer H3-D2 |
| H3-BH08 invalid reusable evidence counts | medium | Carried H2-BH10: unchanged Story 13.7 recorder and negative/inconsistent count claim. Its follow-up was already appended after the prior re-derivation. | carried defer; no duplicate ledger entry |
| H3-BH09 ignored JUnit path override | low | playwright.config.ts uses FC_E2E_JUNIT_PATH while the artifact validator hard-codes OUTPUT_DIR/junit.xml. A configured custom destination is wrongly refused. Read the existing override before the same default and prove it through the CLI fixture. | patch H3-P4 |
| H3-BH10 Debug-only CI diagnostic lane | medium | Existing quality.yml debug-gated-tests builds/runs Debug, while the shared Hexalith baseline requires Release-only CI. This pre-existing workspace CI/diagnostic policy needs its owning compliant seam or explicit baseline exception; current UI verification does not authorize changing that independently shipped pipeline. | defer H3-D3 |
| H3-EC01 queued reveal overrides a later scroll | medium | Parent actual-module probe: window resize queues a frame, scrollTop becomes 900, another resize rejects eligibility, but the earlier frame still reveals at 400 in Chromium/Firefox/WebKit. The queued callback has no current heading-visibility check. Reuse the existing visibility predicate at execution time, preserving non-heading behavior. | patch H3-P5 |

Every finding is classified before grouping. Five independent direct-correction entries survive; none adds a public API, changes accepted intent, or guards an unproven state. Re-engage the same implementation subagent for H3-P1–P5, then run only the affected verification lanes on the parent side. H3-D1–D3 are separate pre-existing capabilities; carried entries are neither patched nor appended again. No new loopback or native-evidence acceptance is inferred.

### Final H3 patch disposition — 2026-11-14

| Entry | Final disposition | Parent evidence |
| --- | --- | --- |
| H3-P1 stale grid-generation cleanup | applied | Three-engine generation/metrics regression and existing C2 row-metric positives in the 90-case pass |
| H3-P2 hidden dialog candidate | applied | Three-engine hidden/visible shadow-editor Tab and Shift+Tab positive/negative regression in the 90-case pass |
| H3-P3 missing transition family | applied | All 41 real component/announcement-coordinator tests pass, including both new single/co-mounted repeated-identity cases |
| H3-P4 JUnit override | applied | All 32 Node evidence/CLI cases pass, including custom-destination control; pre-fix control fails |
| H3-P5 queued heading visibility | applied | Three-engine held-frame regression in the 90-case pass and independent native-frame parent probes preserve scroll/focus |

No surviving in-scope Critical/High finding remains undispositioned; separate pre-existing follow-ups retain their recorded owners and limits. Candidate-bound native-evidence acceptance remains the final completion gate.

### H4 corrections: independent Build review — 2026-11-15

All three review layers completed before triage. The 46,656,026-byte original-baseline diff and 28,174-byte resumed delta were retained locally. Detailed coverage is selective over the resumed changes/direct callers and relevant baseline hunks; this is not an exhaustive audit of all 2,191 historical changed files. Blind Hunter returned ten findings, Edge Case Hunter one, and Verification Gap none. Each finding is dispositioned separately below.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| H5-BH01 direct missing/filter/missing | low | Carried H4-BH02b/H4-AA03b: `_wasMissing` remains true during production filter-hidden inputs. The earlier rejected state-machine follow-up is unchanged; the requested new theory deliberately includes present. | carried reject; no new patch |
| H5-BH02 initial-focus application scroll | low | Initial focus deliberately reveals its focused target; a same-task application scroll before that first frame can be overwritten, as the probe demonstrates. No operator input is involved (input cancels the frame). This rare initial-focus/application-scroll arbitration would add tracking and change the explicitly retained unconditional focusin behavior. | reject under low-impact complexity rule |
| H5-BH03 dynamic dialog-label attribute | low | Observer handles insertions, not attribute updates. Current callers provide the localized palette/navigation label for their mounted document; the probe imperatively changes a source attribute. Supporting live label replacement needs an additional observer branch and no present caller demonstrates that path. | reject under low-impact complexity rule |
| H5-BH04 negative-tabindex shadow input | low | The enabled-shadow-input fallback does not exclude a native `tabindex=-1`, so the synthetic probe reaches it. Current dialog callers use their ordinary Fluent sequential controls; adding a native-control focusability predicate addresses an uncommon custom-control variant. | reject under low-impact complexity rule |
| H5-BH05 changed description IDREF | low | `observeFieldAccessibility` snapshots explicit descriptions and observes only `data-fc-invalid` attributes, while generated description IDs are stable. The probe replaces IDREFs imperatively. Supporting dynamic IDREF replacement adds dependency/subscription state to an uncommon path; existing external-description follow-up remains unchanged. | reject under low-impact complexity rule |
| H5-BH06 aria-hidden horizontal region | low | Carried R4-A7: the overflow helper excludes aria-hidden owners, but no changed operator surface supplies the synthetic aria-hidden horizontal scrollport. Removing the exclusion requires composed-tree/hidden-state handling. | carried reject |
| H5-BH07 non-sRGB simple contrast | low | The simple parser treats oklch channels as sRGB, confirming the synthetic false pass. Current Fluent/sample contrast callers use computed RGB colors; supporting/rejecting another color syntax adds parsing branches beyond the current unchanged palettes. | reject under low-impact complexity rule |
| H5-BH08 negative AE09 counts | medium | Carried H2-BH10/H3-BH08: the unchanged Story 13.7 recorder only requires counts and permits negative totals. Its separate follow-up already exists. | carried defer; no duplicate ledger entry |
| H5-BH09 repeated target ordinal | medium | AE04 recorder iterates individual targets without cross-inventory ordinal uniqueness. Two targets can both identify themselves as number 1, making adopter evidence references ambiguous. This separate Story 13.7 capability predates the current continuation. | defer H5-D1 |
| H5-BH10 omitted spacing neighbor | medium | `UxAccessibilityAssertions` checks the supplied Neighbors list, while the recorder does not compare it with the complete inventory. Omitted overlapping neighbors can therefore certify invalid spacing in adopter evidence. This separate Story 13.7 capability predates the current continuation. | defer H5-D2 |
| H5-EC01 same-frame resize replaces initial reveal | medium | Native three-engine probes confirm that ancestor resize after frame-scheduled offscreen focus cancels its unconditional reveal and queues resize-only work, leaving zero reveals and the heading focused offscreen. This defeats the current focusin correction. | patch H5-P1 |

H5-P1 is a direct internal scheduling correction: keep pending initial-reveal intent when resize callbacks merge into its frame; preserve existing operator-input cancellation and disposal. No public surface or new product decision is required. H5-D1/D2 are separate reusable-adopter assertions and are appended to the existing ledger; all carried dispositions retain their prior meanings. Independent review is complete; the patch and parent final verification follow before asking for current-candidate acceptance.

## Verification

### Resumed Build verification — 2026-10-18

Root `1d2cc12eb467db048c41d1aee9c056f1e29e5fc1` plus source/test patch `sha256:3aa1747eb36b3f774c4bf71a81864f877ed9eb4addd77d7614edb600a262d837` binds P1–P4 and all final code/test inputs. The three helper counterexamples fail in all three engines before correction (9 failed), then pass with their valid positives (9 passed). Two original lifecycle regressions both fail on baseline production source. The final banner class passes 39 tests, including four delayed completion/exception cases. Debug Shell.Tests and its Counter.Web project reference build pass with 0 warnings/errors; TypeScript passes.

The complete current browser gate runs 759 cases with no retries: 736 passed / 20 failed / 3 skipped / 0 flaky. All 468 responsive/helper cases pass. The state matrix has 222 passed / 2 failed / 1 skip; the specimen suite has 46 passed / 18 visual failed / 2 skips. Chromium light palette-to-settings Tab focus fails canonically then passes in isolation. Firefox light theme-menu focus contrast fails on competing card border/shadow paint, including an isolated current repeat; an import-relocated HEAD-helper diagnostic passes, leaving attribution unresolved. Neither diagnostic replaces the failed gate. The configured Shell lane runs 3703 tests: 3699 passed / 4 existing snapshot/catalog failures / 0 skipped. The unchanged artifact cap rejects raw results (120809278 bytes) and HTML (102705183 bytes). No baseline/policy/catalog weakening is applied.

[Exact commands, source identities and bounded reports](evidence/story-13-6/2026-10-18-build-resume/verification.json) and the [current accessibility result](../../../archive-v6/build-records/13-6-accessibility-result.md) retain all failures separately from passing focused evidence. Raw browser attachments remain local in `/tmp/story-13-6-resume-full/`; copied reports are not a portable complete state packet. All 26 protected PNG/text approvals and eight root submodules match prior recorded bytes/identities. Aspire starts successfully with explicit Test selection, Counter is healthy, and the owned topology is stopped after validation. Security/backend readiness and live EventStore proof remain open. SourceTools is not rerun for this private component/helper change; its prior approval failure remains historical.

Story status stays in-review and sprint stays review. Required manual AT/heard speech, actual zoom/devices, Windows, WebKit actual palette, visual/catalog/raw-size and owner/live-backend gates remain open. No completion, staging, commit or push is asserted.


### Current Build review verification — 2026-10-17

Base `0618c1102d7858c14e3d5f5af13b88b06497ab37`; the current tracked code/test patch is `sha256:65b5464381deda2e0786e3f8aa3c83ebb7b5fa00c0125aad8e8a47091626b51f`. Against the gated direct Debug Test host, `responsive-accessibility.spec.ts` passed 453/453 and `accessibility-state-matrix.spec.ts` passed 224 with one WebKit capability skip, across Chromium, Firefox and WebKit. The added geometry fixtures passed 12/12, forced-colors palette journey 6/6 and reduced-motion CSS fixture 6/6. TypeScript typecheck, serialized AppHost/Shell.Tests/SourceTools.Tests Debug builds and `git diff --check` passed. [Current review verification](evidence/story-13-6/2026-10-17-review-continuation/review-2026-10-17-verification.json) records the commands and report digest; the [result and human checklist](../../../archive-v6/build-records/13-6-accessibility-result.md) separates these checks from the prior broad failures. The combined visual and full .NET gates were not rerun on this patch. Manual AT/heard speech, actual zoom and devices, Windows and owner approvals remain open; status stays in-review.

- `npm --prefix tests/e2e run typecheck`; focused Playwright specs against the running Debug host; retain existing accessibility/visual evidence.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug`; run affected classes through its DLL with xUnit v3 `-class`. Run SourceTools.Tests separately and required broader gates.
- `git diff --check`; manual matrix follows the existing log template and remains incomplete until human evidence exists.


### 2026-10-16 gate-reconciliation continuation

Final candidate `sha256:c14be5f5413337c1e5a55b7e49075804761c57015e810113b0f94accb9190732` retains both frozen intent blocks and the preceding forty source inputs. The scheduler test now observes both callback starts under its existing shared deadline. Accepted cleanup offloads only potentially blocking linked CTS disposal; immediate cancellation and all bounds remain intact. The subscription test retains its own close/restart task across rejoin. Final configured Debug Shell:3681 passed/0 failed/0 skipped. Focused scheduler88, EventStore68 and subscription41 all pass.

The rebuilt three-engine run executes381 cases:366 passed/13 failed/2 existing skips. Twelve failures are unchanged Firefox/WebKit image comparisons, causally traced to system-font resolution plus later approved layout changes; one additional Chromium dark Settings return failure remains unattributed. Six focused instrumented repetitions do not replace that canonical failure. All116 state rows per engine are retained, subject to WebKit's116 actual-palette omissions and the additional measurement-review limits. Every existing42 browser-run candidate input matches final bytes; final manifest adds only the subscription-test file.

[Current result](../../../archive-v6/build-records/13-6-accessibility-result.md), [verification](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/verification.json), [input reuse](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/input-reuse.json) and [visual diagnosis](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/visual-diagnosis.md) retain exact outcomes. Windows, manual AT/zoom/devices, owner approvals and live-backend acceptance remain open. Status stays in-review; no completion, staging, commit or push is asserted.


### Current continuation — 2026-10-17

The [single current result and human checklist](../../../archive-v6/build-records/13-6-accessibility-result.md) now binds source `sha256:d9728b3ffb86041c9e49906a72b374f1c65f478847abc48cf6df6a142ad2677b` and supersedes prior whole-candidate attribution. Measurement/warning review patches and focused checks pass, but complete browser/Shell verification still has failures. Existing restore assets differ from current catalog policy; no clean-restore, manual/device/platform or owner approval is inferred. This story remains in-review and incomplete.

### Resumed Build review — 2026-10-17

Baseline `008736825376e6e2b419cb8d3b81067a8f9cc3b1`. Full story diff is staged only in a system temporary file; nothing is staged in Git. Parent reruns retain the actual counterexamples under `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/`. Each row is an individual verdict before grouping.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| C-BH01 native value clipping | medium | A 64px input value inside a 32px control passes because TreeWalker sees no native value text. Parent reproducer confirms. | bad_spec B1 |
| C-BH02 composed clipping | medium | Shadow-root label extends beyond a 20px light-DOM clip but the separate TreeWalkers never connect the text to its clipping ancestor. | bad_spec B1 |
| C-BH03 explicit text clip | medium | inset(0 95% 0 0) text is skipped by the explicit clipPath guard and returns a pass. | bad_spec B1 |
| C-BH04 replaced paint | medium | A decoded black image covers the label; the candidate scan skips its transparent CSS background and certifies 21:1. | bad_spec B2 |
| C-BH05 pseudo overpaint | medium | A positioned opaque ::after covers direct text but supplies no Element candidate; the contrast result is 21:1. | bad_spec B2 |
| C-BH06 clipped target | medium | Only 10x10px of a 100x40px button is reachable, but unclipped bounds certify the 24px floor. | bad_spec B3 |
| C-BH07 missing role | medium | A 5px click-active menuitemcheckbox is omitted while a different passing button makes the inventory nonempty. | bad_spec B3 |
| C-BH08 aria-hidden target | medium | A visible 5px button under aria-hidden remains pointer active but is excluded from the inventory. | bad_spec B3 |
| C-BH09 scaled indicator | medium | scale(3) expands a 2px outline beyond the viewport at left:3px, while the computed ring stays 2px and geometry passes. | bad_spec B4 |
| C-BH10 query navigation | medium | Same-path query navigation leaves the old pathname identity current; after removing old detail, recovery focuses the new query's explanation. | bad_spec B5 |
| C-EC01 composed clipping | medium | Independent 199px shadow label clipped by its 60px host passes; same root cause as C-BH02. | bad_spec B1 |
| C-EC02 focus adjacency | medium | A black outline over unrelated black sibling paint reports white ancestor background and 21:1 because focus sampling ignores ring-area overlaps. | bad_spec B2 |
| C-EC03 duplicate projections | medium (confirmed) | The actual two-banner specimen and unchanged C# group arbitration reproduce the error on all three engines: old JavaScript focuses instance 0 after instance 1 loses detail. The corrected module focuses instance 1 exactly once, with zero DOM speech mutations. See the candidate-bound old/current component comparison below. | patch B5 applied |
| C-VG01 Windows fixture paths | medium | Other finding verified: split('/') retains a Windows drive path and URL.pathname becomes /D:/... when passed to Node. Quality executes these tests on windows-latest. Linux's 12 passing tests cannot certify Windows execution. | patch B6 |

Grouping follows the rows: B1 text clipping, B2 actual contrast adjacency/overpaint, B3 reachable target inventory, B4 transformed focus geometry, B5 navigation/recovery ownership, B6 portable fixture paths. The B1–B5 bad-spec entries trigger one non-frozen implementation correction; the B6 patch survives that loopback.


### Resumed implementation correction — 2026-10-17

B1–B6 are implemented. Frozen intent, production rendering, Fluent ownership, typography/density defaults, contrast thresholds and approved snapshot bytes are unchanged. The overall story stays incomplete pending the complete current verification record and its manual/platform/catalog/visual/owner gates.

| Group | Individual findings | Implementation and regression disposition |
| --- | --- | --- |
| B1 | C-BH01, C-BH02, C-BH03, C-EC01 | Text ranges now follow composed parents and assigned slots across open shadow roots. Explicit inset clips are measured; unknown masks/clips require pixel evidence. Native input glyph metrics detect the demonstrated vertical value clip. Each reproduced failure has a valid positive; nested scrollport and native top-layer behavior remain covered. |
| B2 | C-BH04, C-BH05, C-EC02 | Replaced content and positioned opaque pseudo fills cannot certify ancestor-only text contrast. Exterior outline/shadow/pseudo-border samples use their painted ring/edge regions and reject unrelated overlapping paint pending pixel evidence. SVG transparent viewport gutters are excluded by measuring actual filled/stroked shapes. Existing transparent slot/caret ownership and clipped-paint/SVG/shadow regressions remain covered. Two pre-existing synthetic contrast fixtures receive only separating margins, preserving their original negative assertions without accidental ring overlap. |
| B3 | C-BH06, C-BH07, C-BH08 | Target inventories include pointer-active menu checkbox/radio roles and aria-hidden controls. Minimums, spacing and equivalent evidence use reachable clipped bounds. Unrecoverable clips, including fully clipped essential controls, remain explicit failures. Normal page/scrollport reachability and the unfocused shell skip-link treatment have positive regressions; the initial viewport-clamping run is superseded because it falsely treated those controls as zero-size. |
| B4 | C-BH09 | Nontranslation transforms on focused paint/ancestry fail explicitly for actual indicator-envelope evidence. Ordinary translated controls and the existing pseudo-focus clipping positives remain supported. |
| B5 | C-BH10, C-EC03 | The capture identity includes query parameters. A same-path query regression explicitly verifies that the pathname stays equal. Real co-mounted `FcExpandedRowHiddenBanner` instances reproduce the physical-instance error through the existing C# group owner: the old module focuses instance 0 after instance 1 loses its detail, while the corrected module focuses instance 1 exactly once. Recovery uses the captured grid and existing non-live banner DOM seam; no public C# API is added. |
| B6 | C-VG01 | Fixture filenames use `node:path.basename`; the validator process receives `node:url.fileURLToPath`. All twelve existing retry/CLI/evidence tests pass on Linux. Windows execution is not inferred. |

The [three-engine old/current component comparison](evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/b5-component-comparison.json) binds pre-correction module `sha256:6817503d7cfadd3ddfe0c5b5c06002b28abc9735486fb3824fd94cf454871117` and corrected module `sha256:6b47d8da48d808e20ac72bb337b2426306e54afd664447607e23b35208b98b8a`. All three engines reproduce both old-module failures: wrong physical projection and stale same-path query recovery. All three reject stale recovery and select the affected physical instance with the corrected module. Exactly one explanation focus and zero DOM speech mutations are observed; heard speech remains **not observed**.

Focused implementation checks: `npm --prefix tests/e2e run typecheck`; `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs` (12 passed); a three-engine measurement regression selection (237 passed before the subsequent scroll/gutter positive refinements); the corrected B5 browser selection (6 passed); a Chromium representative selection covering both themes' generated projection and Home plus B1–B5 and the two existing contrast negatives (23 passed); and the final bounded three-engine selection of every B1–B5 regression plus those existing contrast negatives (60 passed, including the final scrollport/SVG-gutter positives). The current full candidate and final all-engine rerun outcomes are recorded in the single current result/evidence packet; these focused checks do not replace those gates. Historical packets, manual AT/actual zoom/device gaps, forced-color capability limits, pending owner decisions and catalog/visual failures remain retained.


### Wrapped zero-field feedback correction — 2026-10-17

- [x] R1 — Add `VerticalGap="var(--spacingVerticalS)"` to the zero-field horizontal wrapping FluentStack, update only its generated C# text approval and prove the wrapped feedback clears the trigger's exterior ring. Keep the existing feedback and speech owners, focus retention, beside/below behavior, contrast thresholds and ordinary image snapshots.

The corrected full-browser inspection demonstrated a production overlap: at 320 CSS pixels with text spacing, zero-field feedback began at the trigger's bottom edge and covered its 2px exterior focus ring. The new direct regression reproduces that failure in both themes before rebuilding (`feedback.top=848.078125`, `ring.bottom=850.078125`). The existing Fluent vertical spacing parameter and established `--spacingVerticalS` token correct the layout with one emitter attribute. No ordinary image baseline was changed or regenerated.

After the exact AppHost rebuild, the direct wrapped-layout regression passes in light and dark on Chromium, Firefox and WebKit (6 passed). Every measured case retains trigger focus, reports a 16px feedback gap and 14px clearance beyond the 2px exterior ring, and has no focus-geometry failures. The regression uses the surrounding journeys' real Shift+Tab/Tab setup to establish keyboard focus visibility on all engines; an initial test-only omission of that setup is retained as a superseded run. Heard speech is not observed or inferred.

Only the affected generator methods were run: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll -method '*Renderer_ZeroFields_InlineSnapshot' -method '*RunGenerators_ZeroFieldCommand_EmitsInlineRendererWithoutPage' -parallel none` — 2 passed, including the updated text approval and generated compilation. Browser command: `BASE_URL=https://localhost:7201 PLAYWRIGHT_SKIP_WEBSERVER=1 FC_E2E_OUTPUT_DIR=/tmp/fc-zero-field-wrap-final FC_E2E_HTML_REPORT_DIR=/tmp/fc-zero-field-wrap-final-report npx --prefix tests/e2e playwright test -c tests/e2e/playwright.config.ts specs/accessibility-state-matrix.spec.ts --grep 'generated zero-field wrapped feedback clears' --workers=2` — 6 passed. Typecheck and `git diff --check` pass.

[Source-bound focused proof](evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/zero-field-wrap-proof.json) and the retained `zero-field-wrap-{before,after,final,generator}.log` files distinguish the original red result, superseded keyboard-setup run and final green result. Full candidate verification remains separately authoritative; this focused correction does not close the story's manual, platform, visual, catalog or owner gates.

### Corrected implementation review — 2026-10-17

All three independent layers returned before classification. Parent replays confirm the reported concrete helper/observer failures. The raw repro scripts are retained in the dated evidence directory. The lifecycle focus-only heading exclusion is a separate parent verification correction: its documented resting state is intentionally visually hidden; nine focused three-engine checks passed, including revealed-heading clipping negatives. No general clip exemption was introduced.

| Finding | Verdict | Evidence | Route |
| --- | --- | --- | --- |
| C2-BH01 shadow metrics | medium | A shadow-root font/style change produces an actual 93px natural row while CSS and the last .NET callback remain 32px; current observer sees only document mutations/container size. | patch G1 |
| C2-BH02 failed metrics callback | medium | CSS becomes 62px, but one rejected callback leaves the cached height acknowledged; re-registration and another document mutation never retry that height. | patch G2 |
| C2-BH03 aria-hidden clipping | medium | Parent replay passes visible clipped aria-hidden text, then rejects identical paint after only the ARIA attribute changes. | patch G3 |
| C2-BH04 generated text clipping | medium | An entire generated label clipped to a 10x8px owner passes because it has no DOM Text node. | patch G4 |
| C2-BH05 native value clipping | medium | Textarea value and selected native option at 32px font inside 10px height pass; textarea scrollHeight is 38px while clientHeight is 10px. | patch G3 |
| C2-BH06 pseudo obstruction | medium | A fixed opaque pseudo box covers the focused target while its 1px host is elsewhere; focusGeometry has no failures. | patch G5 |
| C2-BH07 shadow overpaint | medium | An opaque sibling box shadow covers black text on white, but computed contrast still certifies 21:1. Border/shadow-only focus covers are likewise absent from paint geometry. | patch G5 |
| C2-BH08 dark canvas | medium | The document canvas resolves to rgb(18,18,18), but transparent-background black text is composited against hard-coded white and certified 21:1. | patch G6 |
| C2-BH09 obstructed pointer target | medium | A pointer-active overlay covers 29px of a 30px target; inventory still reports a conforming unobstructed 30x30 area. | patch G7 |
| C2-BH10 undeclared listener target | low | The synthetic bare div listener is omitted. Current changed Home cards use native button/tabindex, palette rows use role=option, and generated/Fluent controls expose semantics or tab stops. General listener discovery needs nonportable browser hooks or a new author-maintained target registry. No current bare-div consumer is demonstrated. | reject: unlikely current helper use; nontrivial discovery complexity |
| C2-EC01 reciprocal observers | medium | One grid settles after two probes; two unchanged grids execute 18 more probes per 300ms with zero .NET callbacks. Each observer sees the other synchronous temporary style probe. | patch G8 |
| C2-EC02 aria-hidden clipping | medium | Independent parent replay confirms the same painted-label omission as C2-BH03. | patch G3 |
| C2-EC03 fallback ownership | medium | In real co-mounted components, a failed import emits one fallback; Complete ignores the unelected caller, and the second owner subsequently focuses the explanation (spoken=1, second focus calls=1). | patch G9 |
| C2-VG01 later-row coverage | medium | Pre-verified gap: both observer and real ItemSize regressions contain one row. Measuring only the first row would pass; the two-row journey never grows a later row or compares its measurement. | patch G10 |

Additional parent verification: the expanded exterior-paint check rejects the real active-tab focus cue as overlapping pseudo paint (both themes). Correct the owned-paint geometry/compositing within G5 and prove the real active-tab journey; do not suppress the overlap guard for unrelated pseudo content.

#### Review patch tasks

- [x] G1/G2/G8 — `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-datagrid.js`, responsive spec: observe relevant open-shadow content changes; separately track acknowledged metrics and retry a demonstrated transient interop failure without disposal/retry loops; prevent cross-grid temporary-probe mutation feedback while retaining real external changes. Prove each original repro, quiescent multiple grids, real later changes and disposal.
- [x] G3/G4 — responsive helper/spec: retain visible aria-hidden text in clipping checks; cover textarea/native select values and generated text or explicitly require additional evidence when generated clipping cannot be measured. Preserve intentional focus-only/screen-reader states and native scrolling positives.
- [x] G5/G6 — responsive helper/spec: include actual generated/border/shadow obstruction paint and competing shadow paint; resolve the actual browser canvas for transparent backgrounds. Preserve real Fluent-owned active-tab paint, transparent SVG gutters, outlines, clips and all retained negatives.
- [x] G7 — responsive helper/spec: do not certify an undersized remaining pointer area beneath a pointer-active overlay. Retain valid partly covered targets when their remaining area meets the minimum; distinguish inactive background/owned shadow content and scroll reachability without broad exceptions.
- [x] G9 — `FcExpandedRowHiddenBanner.razor.cs`, existing banner tests: acquire/check the shared focus claim before the JS-failure fallback completes/announces. Prove failed-import plus healthy co-mounted owner emits one cue, and preserve disposal/handoff semantics.
- [x] G10 — existing real generated compact-row regression: use two rows and grow only the second, then assert the shared measured height, every physical row and generated ItemSize follow that larger extent and restore correctly. Keep the existing default/density/spacing/focus proofs.

These are corrections of demonstrated existing paths, with no new public product API, threshold change, workflow or dependency/image/policy update. Keep all positive B1–B6/R1 and parent focus-only heading behavior.


### C2 implementation corrections — 2026-10-17

G1–G10 are implemented; the complete current matrix and remaining manual/platform/catalog/visual/owner gates retain separate authority.

- **G1/G2/G8:** Row metrics observe relevant composed/shadow content, text/style changes and materialized content resize. Desired height and successful .NET acknowledgment are separate; transient delivery retries the same value, with at most three attempts per measured value or explicit re-registration. Disposal cancels scheduled measurement/retry/recovery work. Every connected grid observer drains only synchronous probe-owned row/cell style mutations while retaining external changes, so multiple unchanged grids become quiescent.
- **G3/G4:** Painted aria-hidden labels stay in clipping proof. Input, textarea and selected native option glyphs must fit vertically while legitimate native scrolling remains allowed. Generated text behind an unresolved clip explicitly requires pixel evidence. The parent's `.fc-lifecycle-heading:not(:focus-within)` treatment and its revealed-heading regression remain intact.
- **G5/G6:** Actual pseudo, border and shadow envelopes contribute obstruction/competing-paint evidence, with unsupported composition reported explicitly. Transparent backgrounds resolve the real browser Canvas. Native planes and stacking order exclude paint that is actually below the focused surface. The owned selected-tab underline is constrained only to its proven selected-control edge where computed-style serialization exceeds DOMRect by 0.000375px. Native popover elevation ownership requires the actual adopted `var(--shadow16)` rule, matching token/signature, exact catalog layer envelope and light/dark alpha pairs; authored near-opaque or enlarged shadows remain failures. No unrelated-overlay exemption or contrast-threshold change is introduced.
- **G7:** Onscreen pointer evidence partitions real hit geometry and uses the largest remaining reachable rectangle. The demonstrated 29px cover leaves a failing 1×30px area; conforming partial coverage, scroll reachability, active modal/owned-shadow content and pointer-transparent overlays retain positive proof. Fully covered background controls beneath an active native popover leave that temporary pointer surface; identified essential controls retain explicit failure evidence. No general listener registry is added; C2-BH10 remains rejected.
- **G9:** Missing-detail import failure must acquire/check the existing shared focus claim before it completes and announces. The real component pair proves one cue in both import orderings; the parent's affected class run passes 34 tests.
- **G10:** Both adaptive and real generated-grid regressions use two rows and grow only the second. The real journey verifies a distinct settled second-row font, maximum physical row height/ItemSize equality, both physical rows, retained focus, 32px Compact and 56px Roomy floors, spacing and restoration. The settled font observation polls the intermediate remount rather than retrying the journey.

[Focused implementation record](evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/c2-focused-implementation.json) binds the final changed inputs and distinguishes the checks: initial C2 synthetic selection 39 passed; retained helper/C2 selection 297 passed before final native-ownership tightening; final native-owned/near-opaque negative plus actual active-toolbar/tabs/palette/settings selection 9 passed across both themes and all three engines; final two-row observer/real ItemSize selection 6 passed across all engines. Typecheck and `git diff --check` pass. Retained causal Firefox/WebKit logs identify the underlying border and owned elevation cases. Ordinary image snapshots, dependencies, policy and public product APIs are unchanged. Manual heard speech remains not observed and story completion is not inferred.


### Current matrix follow-up corrections — 2026-10-17

The fixed-source review3 run remains retained with its failures. Its three newly reached paths led to these corrections; the subsequent intermediate75/3 focused result exposed the existing native circular target defect and retains separate source attribution.

- Narrow lifecycle message bars use Fluent's multiline grid areas at 480px and below. Body text retains a flexible column, actions move below, and the real Dismiss target stays inside native paint containment. Direct browser checks prove its 24px geometry and actual click.
- Black blurred text-overpaint bounds aggregate participating layers per text fragment and retain the worst fragment, rather than multiplying shadows on disjoint lines. CSS Backgrounds3 §6.1.2's Gaussian approximation allowance supports a conservative .55 source-alpha exterior cap plus outward 8-bit quantization; each fragment expands by one CSS pixel before exteriority is accepted. Unsupported composition/transforms, sharp/colored shadows and failing contrast remain explicit pixel-proof failures. A disjoint-fragment regression and overlapping-layer/candidate negatives protect the model.
- The theme menu keeps its 48px minimum while taking natural content width, so its label and native caret stay inside the complete changed-focus ring. No owned-SVG exemption or unchanged-glyph focus credit is added; 72/48px navigation rail contracts remain unchanged.
- Both account-avatar principal branches use the existing native AvatarSize.Size40 option. The native circular 32px target could not enclose the required 24px square; no target exception or helper relaxation is used. The direct header test checks all four square corners and intermediate hit points, then opens the real account menu.

[Focused implementation, exact frozen inputs and all diagnostic/raw/report/log roots](evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/review5-focused-implementation.json) records 78 passed, 0 failed, 0 skipped across all three engines and both themes with zero retries. Typecheck and diff-check pass. Approved image bytes are untouched. This scoped result does not replace the parent's complete current verification or close manual/platform/catalog/visual/owner gates; story status remains in-review.


### Final parent verification of resumed Build — 2026-10-17

Prior complete-candidate source `sha256:0bfddb4016c3bfe00e84ae88ca698b3a63c373b1ac2be5048577cdae0ee6b77a` binds the earlier 726-case three-engine run with zero retries: 705 passed / 18 failed / 3 skipped / 0 flaky; 0 nonvisual failures. That candidate's configured Debug Shell: 3695 passed / 2 existing catalog-policy failures / 3697. The final focused type/header/fresh-row selection passed 18/18 across all three engines. The complete lane also covers real lifecycle Dismiss, theme glyph/caret containment, the native account 24px square, and retained shadow/unsupported-paint negatives. Parent verification additionally corrected lifecycle narrow-grid containment, natural theme-button width and native 36px avatar hit area; no helper exemption or contrast/target threshold was reduced.

[Prior complete-candidate evidence and exact commands](evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/report.md) and [updated result/checklist](../../../archive-v6/build-records/13-6-accessibility-result.md) retain that candidate while separating the later review patch and every failed/interrupted attempt. All 24 approved PNG bytes, four frozen intent blocks, original 3c8679628ebdb8995afc09f712a04fcde623695c baseline and eight root submodules are unchanged. Actual WebKit palette, Windows, manual AT/zoom/devices, heard speech, visual/catalog/raw-size and owner/live-backend gates remain open. Status stays in-review, sprint stays review; no completion, staging, commit or push is asserted.


### Review continuation verification — 2026-10-17

The fourteen `R-*` review findings above produced five focused patch groups. The generated row handler now accepts every positive finite measured height acknowledged by JavaScript; the hidden-detail focus module disposes after a handled cancellation failure; target inventory distinguishes active modal dialogs from nonmodal dialogs; generated pseudo text checks its own clipping overflow; and rendered StatusOverview tests prove virtualizer remount at measured heights. R-BH03 and R-BH06 are recorded in `../../../deferred-work.md`.

Parent verification additionally found that Fluent 5.0.1 replaces a described editor's message template with its validation error, removing the description from the DOM. The generated form now renders the stable description beside the editor, while Fluent retains its single validation message. The existing `fc-focus.js` ID lookup links both texts to the focusable control. The generator, bUnit and three-engine generated-form validation checks cover the correction; no threshold, public API or dependency declaration changed.

The current uncommitted code/test patch is based on `12e8b8e1f2a683f9b2c29ca296f2960b47e6602c` and has digest `sha256:391aa1f3684926a4201561809509038657c440eb319570546dac1d5a3b8dd28e` from `git diff --binary HEAD -- src tests | sha256sum`. Shell.Tests and SourceTools.Tests Debug builds both pass with zero warnings/errors after local restores. Focused checks pass: `CommandRendererWrapperIntegrationTests` 70/70; `CommandFormEmitterTests` 68/68; affected hidden-banner 35/35, StatusOverview 9/9 and source virtualization 18/18; responsive synthetic browser fixtures 6/6 across three engines; real destructive generated-form validation 3/3; TypeScript typecheck and `git diff --check`.

Final broad .NET gates were rerun on this patch: Shell.Tests **3709 total / 7 failed / 1 skipped**; SourceTools.Tests **1313 total / 1 failed**. Shell failures include catalog/governance and Fluent snapshot drift; SourceTools' sole packaged-analyzer test expects Fluent 5.0.0 while the declared catalog resolves 5.0.1. From `tests/e2e`, the complete Story 13.6 selection (`npx playwright test specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts specs/accessibility-state-matrix.spec.ts --workers=4 --retries=0`) ran **732 cases: 711 passed / 18 visual failed / 3 skipped / 0 flaky**, with **zero nonvisual failures**. The earlier 726-case packet remains historical. An exploratory 1203-case root-launched sweep used the wrong working directory for several legacy tests; its 37 failures are not a replacement for the correctly launched story gate. Its isolated WebKit abandonment-focus failure passed on a one-worker rerun from `tests/e2e`.

The [current verification summary](evidence/story-13-6/2026-10-17-review-continuation/verification.json) and [result and human checklist](../../../archive-v6/build-records/13-6-accessibility-result.md) distinguish this review patch from historical whole-candidate evidence. Manual AT/heard speech, real zoom/devices, Windows/WebKit forced-palette coverage, visual/catalog/raw-size, live EventStore and owner approvals remain open. Status stays `in-review`, sprint status stays `review`; no completion, staging, commit or push is asserted.

### Retrospective tracking reconciliation — 2026-10-22

The approved [Epic 13 follow-through decision](../../../../implementation-artifacts/spec-epic-13-retrospective-follow-through.md#decisions--2026-10-22)
supersedes the 2026-10-21 storage amendment's status preservation only for this reconciliation. Earlier
delivery and verification entries remain historical evidence. Story 13.6's primary status stays
`in-review`; its sprint acceptance row changes from `done` to `review` because mandatory human
observations remain absent. The [reviewed accessibility result](../../../archive-v6/build-records/13-6-accessibility-result.md) still
records 752 passes, 18 visual failures and four capability skips. Structural replay does not approve
those failures, the dependency identity, or accessibility completion.

| Alias | Reconciled implementation status | Owning evidence and remaining boundary |
| --- | --- | --- |
| UX-A / 13.2 | `done` | [Navigation/focus verification](story-i-ux-a-make-shell-navigation-and-route-focus-deterministic-plan.md#verification); historical delivery retained, with the newly repaired disposal boundary verified separately by the follow-through tests. Baseline catalog provenance is RC; executing identity remains unverified. |
| UX-B / 13.3 | `done` | [Command safety verification](story-i-ux-b-preserve-focus-and-input-through-command-safety-outco-plan.md#verification); historical RC/5.0.0 mismatch and failed checks remain disclosed. |
| UX-C / 13.4 | `done` | [Announcement verification](story-i-ux-c-announce-projection-and-command-state-without-noise-plan.md#verification); historical 5.0.0 focused evidence supplies no current all-engine or human speech approval. |
| UX-D / 13.5 | `done` | [Fresh-row verification](story-i-ux-d-preserve-fresh-row-meaning-across-visual-and-data-cha-plan.md#verification); baseline-selected 5.0.0 provenance and historical failures/skips retained; executing identity remains unverified. |
| UX-E / 13.6 | `review` | [Reviewed packet/result and MAN-136 checklist](../../../archive-v6/build-records/13-6-accessibility-result.md); final 5.0.1 assembly-bound evidence remains blocked, with mandatory human observations still not performed. |
| UX-F / 13.7 | `done` | [Reusable assertion verification](story-i-ux-f-provide-reusable-ux-assertions-for-adopters-plan.md#verification); 5.0.1 .NET/docs delivery does not revalidate UX-A–E browser behavior. |

These alias corrections describe reviewed implementation delivery. They do not establish one green
Fluent identity. E13R-AI-3 and DW-1987 are satisfied by this evidence-linked reconciliation; OI-16,
FLUENT-APP-1, OI-4, D-13 and G-4 stay open, and Story 13.9's negative owner decision is unchanged.
The [follow-through result and manual handoff](../../../archive-v6/build-records/13-6-accessibility-result.md#retrospective-follow-through--2026-10-22)
retain current commands, blockers and the supported historical-runtime replay.


### Resumed Build baseline — 2026-10-23

Resumed from root `4a4051c2511e5c4b7c0285fbc129c72146c1c275` on initially clean `main`; preserve the original frontmatter baseline and frozen intent. Continue the fifteen unchecked Pass 6 patch entries. Epic context was regenerated from current planning artifacts before implementation. Existing manual observations, visual/catalog/platform limitations and named owner decisions remain open. No staging, commit, push, dependency or gitlink change is authorized by this continuation.

Pre-edit runtime command: `aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json` exited 2. AppHost build failed with three MSB3030 errors for missing `Hexalith.Commons.UniqueIds.dll/.pdb/.xml` beneath EventStore.Contracts output, plus two MSB3026 copy warnings. No healthy runtime baseline was established. Exact-target describe reported no running AppHost; exact-target stop was issued before implementation. Startup log: `/home/administrator/.aspire/logs/cli_20261023T181127_e2fa9c1e.log`.


### Pass 6 implementation and parent verification — 2026-10-23

All fifteen pending Pass 6 patches are implemented. This local candidate is root `4a4051c2511e5c4b7c0285fbc129c72146c1c275` plus unstaged source/test patch `sha256:e78f81ed6d708f39aa123a4860ae07b0e77164247a8e2ed9ba4404520666183f`; the fourteen raw input hashes include the new TypeScript declaration. The [bounded verification receipt](../../../legacy-evidence/tests/story-13-6-pass6-2026-10-23.json) records exact commands, outcomes, source/assembly/report hashes and external scratch paths. No durable immutable accepted-proof packet is claimed.

| Verification | Current result |
| --- | --- |
| Focused browser regressions | 57/57 across Chromium, Firefox and WebKit |
| Helper negative controls | All twelve deliberate mutations detected; 60 expected failures, zero surviving mutants |
| Scope-disposal / validator controls | Removing the production guard and using the baseline nested-report validator both fail their regressions |
| Affected Shell / generator / Node | 136/136; 103/103; 29/29; TypeScript passes |
| Configured SourceTools lane | 1,415 passed; zero failed/skipped/errors |
| Configured Shell lane | 3,760 passed / 9 failed / 0 skipped; Fluent chrome and analyzer seal pass |
| Complete per-engine browser selection | 941 passed / 12 failed / 4 skipped / 0 flaky; no retries |
| Required state files | Chromium 116, Firefox 116, WebKit 116 of 116 each; validation details in receipt |
| Artifact-size policy | All six roots below 52,428,800 bytes |
| Full artifact validator exits | Chromium 0; Firefox 1; WebKit 1 |

The Shell failures are six MCP 2.3.0 assembly-load cases and three governance checks: the approved AppHost SDK expectation, centralized catalog policy and story-validator workflow wiring. Their source/configuration is unchanged by this patch. The Debug Shell build also records three MSB3277 dependency-conflict warnings; the SourceTools build has zero warnings/errors. Broad failures are retained separately from passing focused checks.

The first combined browser command exceeded its 600-second wrapper budget after 940 passing, ten failing and four skipped log entries, leaving three cases unreported and no final outcome report. Its owned leftover Test host was stopped. The subsequent three complete per-engine runs provide final reports and separate raw/HTML roots; the interrupted attempt remains failed history. The Debug Test host is configured with the existing Test-only timings and Fluent Components/Icons 5.0.1. This supplies no live-backend acceptance.

All twenty-four approved PNGs, frozen intent, dependency configuration, root gitlinks and historical packets remain unchanged. Only two generator text approvals changed, each by the disposed guard. All eighteen manual boxes remain open. Actual AT/heard speech, browser zoom, physical devices, Windows, WebKit system-palette coverage and named owner approvals are unperformed or unresolved. Story and sprint status remain **in-progress**; Build does not claim acceptance or completion. Nothing is staged, committed or pushed. Earlier dated sections remain historical evidence.

Final repository checks: `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. Recorded log hashes, source and frozen intent match; all eighteen manual boxes remain unchecked. Exact-target Aspire describe reports no running AppHost, and the owned Test-host port is closed.


### Committed-source reconciliation — 2026-10-23

Final observed root `637ecb8ba7cf9e21831ee3f3bb32eb2cceaf9990` retains the frontend source from initial root `6f6eb8982ca1e97e28586de1d4ffc540467058af`; the original frontmatter baseline and frozen intent are preserved. The [new reconciliation receipt](../../../legacy-evidence/tests/story-13-6-committed-reconciliation-2026-10-23.json) verifies the prior Pass 6 receipt's fourteen source inputs, twenty-four PNGs, five assemblies, twenty-seven focused artifacts, eleven broad logs and three browser reports. The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-reconciliation--2026-10-23) separates these reused local outcomes from newly executed Node evidence (29/29), TypeScript and repository checks. No broad rerun, current-runtime acceptance or durable immutable accepted-proof retrieval is inferred.

External concurrent checkout drift first affected EventStore and Memories. An independent `/pushall` then committed updated EventStore, Memories and Parties gitlinks at the final root; all final checked-out revisions match those tracked gitlinks. The receipt records each before/after identity. No dependency or gitlink mutation was made by this task, and historical browser/.NET results do not cover that changed whole-runtime checkout.

The fifteen Pass 6 patches remain implemented. The original matrix/result tasks and resumed Evidence task stay unchecked because mandatory human observations, visual/catalog/platform/owner gates and accepted-proof retrieval remain incomplete. All eighteen manual boxes are still open and no human logs were supplied. Story/sprint remain `in-progress`; Build stops at Tasks & Acceptance. Nothing is staged, committed or pushed by this continuation.

### Code review pass 7 patches — 2026-10-24

All eight pass 7 patches are applied; decision R7-A1 was resolved as "keep supplementary on a corrected rationale". The `/pushall` auto-commit `482206ca` captured the first application, including a CA1861 build break in `CommandRendererWrapperIntegrationTests` (constant array argument); the follow-up moves that array to a static field. A three-engine probe showed that WebKit reports `-webkit-backdrop-filter` through `getPropertyValue('backdrop-filter')`, so the existing filter guard already fails closed for both spellings; the new R7 rows pin that, and only the prefixed `will-change` hint is engine-gated (`CSS.supports`).

- `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs`: 29 passed.
- `npm --prefix tests/e2e run typecheck`: clean.
- Three-engine fixture selection (`PLAYWRIGHT_SKIP_WEBSERVER=1`, `--grep` over the R5/R6/R7 containing-block, escaped-background, exterior and simple-contrast fixtures): 66 passed. Negative control: with the pre-patch `will-change` hint list, 7 rows fail (Chromium: `backdrop-filter`, `transform-style`, `offset-path`; WebKit: those three plus the prefixed hint).
- Shell `ZeroFieldFailureAccessibilityTests` and `CommandRendererWrapperIntegrationTests` (Release, direct xUnit runner): 98 passed.
- SourceTools `CommandFormEmitterTests` (Release): 68 passed.

Not run: the full Shell and SourceTools suites, the full browser gate and the Counter-host specs. The new `focusAttemptedControl` positive control was not mutation-tested, because a temporary generator edit could be auto-committed; the assertion fails whenever the call is skipped. The result file, the Evidence task, the manual boxes and the owner gates remain open, so the status stays `in-progress`.


### Pass 8 implementation and focused verification — 2026-10-25

All eight pending Pass 8 patches are applied. The local candidate is root `c7f1666508e6582cfe168b12efb4a71638abc328` plus source/test patch `sha256:7f76211b44721767233f37fb0dadc869cd8aa88d14642b35f7f090f558de2871`, obtained with `git diff --binary c7f1666508e6582cfe168b12efb4a71638abc328 -- src tests | sha256sum`. The original frontmatter baseline and frozen intent remain unchanged.

- R8-B1/V2: the positive-control comment now names the hidden-form submit target and its deferred visible-trigger limitation; the once-per-attempt assertions remain.
- R8-B2/E3 and R8-E1: contrast containment handles computed non-`none` `offset-path` and case-normalized `will-change` tokens. The two added R6 rows retain contained and escaped controls.
- R8-B4/A2/E4/V1 and R8-B5/A3: remove the unobservable computed backdrop-filter containment clause; name R7 as the filtered-paint guard, and assert the prefixed containing-block result is WebKit-only in both loops.
- R8-B6/A4/E9: match the escaped exact report path; every Node matrix fixture now uses a temporary directory containing spaces.
- R8-E6/B8: assert both method anchors before searching or slicing and describe all ordering anchors accurately.
- R8-B11/E11: the sweep comment describes a refreshed grid. The retained R7-A1 supplementary-cue disposition is recorded in the result; no UX approval is inferred.

Verification from this candidate:

| Lane | Result |
| --- | --- |
| Two new browser cases against unchanged helper, three engines | 5 failed / 1 passed: offset-path fails in Chromium/Firefox; mixed-case will-change fails in all three; WebKit already catches offset-path through its computed transform |
| Related R5/R6/R7 browser regressions, three engines | 72 passed / 0 failed / 0 skipped; no retries |
| Spaced-path Node red control, original regexes | 27 passed / 2 failed, both targeted CLI assertions |
| Final Node / TypeScript | 29 passed / clean |
| SourceTools.Tests and Shell.Tests Debug builds | Both pass, zero warnings/errors |
| CommandFormEmitterTests / ZeroFieldFailureAccessibilityTests | 68 passed / 21 passed |

The initial browser attempt failed all nine selected cases before assertions because the pinned browser executables were absent. `npx playwright install chromium firefox webkit` populated the normal browser cache for the already-selected Playwright 1.63.0; package/dependency files did not change. The subsequent red/green runs above are separate observations. Raw output stays outside the checkout at `/tmp/fc-story13-6-pass8-kiS6zN/`; the [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#pass-8-focused-verification--2026-10-25) records exact commands. No new accepted-proof packet or hosted CI result is claimed.

The required pre-edit command `aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json` exited 2 before startup: two NETSDK1004 missing `Hexalith.Commons.UniqueIds/obj/project.assets.json` errors, Parties CS1061 for unavailable `IReadModelPendingBatchRecoveryStore.RecoverNonExpiringPendingAsync`, and two MSB3026 copy warnings. Exact-target describe reported no running AppHost, and exact-target stop was issued. This is separate from the successful focused Debug builds. Full runtime/browser, configured .NET, visual and artifact gates were not rerun; their historical failures are retained without current pass attribution.

Final `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. Exact-target Aspire describe confirms no running AppHost.

All eighteen manual boxes remain unchecked. AT/heard speech, actual 400% zoom, physical devices, Windows, WebKit forced-palette coverage, visual/catalog/live-backend/owner gates and the deferred R8-B1 WebKit pointer-activation fixture remain open. Story and sprint remain `in-progress`; the original matrix/result and Evidence tasks remain unchecked. No dependencies, gitlinks, approved image bytes, public product APIs, frozen requirements, staging, commit or push changed in this continuation.


### Current committed-source verification — 2026-10-25

The full spec and both frontmatter context files were loaded before work. Every implementation patch through Pass 8 is already committed; no new production correction is specified. This continuation updates only this spec and the [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-verification--2026-10-25), retaining the original baseline, frozen intent, task checkboxes and eighteen open human boxes.

The starting root was `08a9a73f2fc8f8c4d5ae716d9a435760e5849a13`. An independent concurrent `/pushall` advanced it to `26d77f82bb3d721bc2b5165d1d77e6b3d6885ca8`, committing the prepared epic context and EventStore pointer. The frontend `src`/`tests`/`samples`/`.github` trees have no delta between those roots, and all five Pass 8 raw source hashes match. The focused browser results apply to that unchanged source, without asserting whole-runtime equivalence.

Fresh focused checks pass: R5/R6/R7 responsive fixtures **90/90** and WCAG scanner/impact helper **9/9** across Chromium, Firefox and WebKit with zero retries; Node evidence **29/29** on Linux; TypeScript; both Debug test-project builds with zero warnings/errors; `CommandFormEmitterTests` **68/68**; `ZeroFieldFailureAccessibilityTests` plus `CommandRendererWrapperIntegrationTests` **98/98**. The result records exact commands and external scratch paths. `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. No new committed evidence packet, manifest or runtime-identity record is created; the context's 2026-10-23 owner evidence policy governs the earlier task's storage wording. CI run link is unavailable; no hosted run was initiated.

The baseline `aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json` exited **2** before startup: two Commons.UniqueIds NETSDK1004 errors, Parties CS1061 for unavailable `RecoverNonExpiringPendingAsync`, and one Shell MSB3026 warning. Exact-target stop/describe confirm no running AppHost. Focused builds do not establish a healthy topology. Full Counter-host/browser, configured .NET, visual and artifact gates were not rerun; historical failures remain unresolved and source-attributed.

The original matrix/result and resumed Evidence tasks remain unchecked. Manual AT/heard speech, actual 400% browser zoom, physical devices, Windows, WebKit actual forced-palette coverage, visual/catalog/live-backend and named owner gates remain open. Retain R8-B1's deferred pointer-activation fixture and the recorded R7-A1 supplementary-cue disposition. Story and sprint remain **in-progress**; missing human evidence prevents acceptance. No dependency, gitlink, baseline, frozen intent, staging, commit or push change was made by this continuation.

### Native zoom correction and current verification — 2026-10-25

The amended spec and both context files were loaded before this bounded correction. Candidate: root `80782afc7fc2fd33ee365d4601cb6b5e91d215fa` plus `git diff --binary HEAD -- src tests` SHA-256 `59987573c5037c6dd6f0aff57f5fbadb26f62b536de89d22348c84b463b250e2`. The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#native-zoom-correction-and-verification--2026-10-25) records exact commands, current versus reused source attribution, separate red/green scratch roots and every remaining gate. Earlier dated verification remains historical.

- Z1: Fluent's existing `GlobalScrollbar` mode is selected only for Phone/Tablet. Intrinsic layout rows remove the demonstrated 32px/24px content trap and let chrome scroll with the focused control. The keyboard-focusable global scrollport uses the existing inset Fluent stroke. The existing labelled data-grid owner is capped by viewport height minus the existing scroll insets, preserving truthful row sizing/virtualization and normal Desktop/CompactDesktop mode. Four tier cases pin the native layout parameter.
- Z2: the verified native accordion heading/button owns focus geometry, while all real indicator paint and shadow/composed clipping remain checked. Its clipped/opaque-covered negatives and restoration positives explicitly retain/refocus the same native heading. Offscreen targets within fixed modal scrollports are probed before comparison in a common coordinate frame. An already evidenced circular native-radio Spacing exception verifies circular hit coverage, including competing-paint partitions; the 24px square threshold and all exception/spacing rules remain intact. A half-cover still fails. Actual Settings labels also revealed a product reflow failure; existing Fluent vertical orientation on Phone/Tablet keeps Compact/Comfortable/Roomy readable, preserving horizontal Desktop/CompactDesktop. Four tier component cases and spaced browser/native label assertions pin that behavior.
- The auxiliary obstruction check models a pseudo-element's own stacking layer. It suppresses only definitely lower paint, retains a high pseudo escaping a non-stacking owner, and preserves real owner containment. Exact case-normalized hints retain standard backdrop-filter and supported prefixed behavior. Unrecognized hints make pseudo order unknown, retaining its paint. Three-engine native hit oracles cover mixed-case transform, invented `mytransform`, backdrop-filter, WebKit-only prefixed behavior, unlisted real `transform-style` and neutral hints. Existing affected clipping/occlusion controls were rerun after the final guard.
- Z3: repeatable 320×225 CSS-pixel cases are explicitly named viewport reflow, not native zoom. Unchanged production failed six short-Home and six Settings controls; the unreadable-label control failed on all three engines before orientation correction. The final actual browser-zoom rerun uses headed Chromium with viewport emulation disabled, a temporary extension and `tabs.setZoom(4)`/`getZoom`. Every case verifies 1280×900/DPR1 → 320×225/DPR4, unchanged outer width, CSS zoom1 and visual scale1. Complete 1280×900 CDP viewport captures and default/spaced one-line Settings labels are retained. Original failed native results/diagnostics and the intermediate geometry-green/readability-failing Settings capture remain separate.

| Verification | Result and attribution |
| --- | --- |
| Final Debug Shell.Tests build, including Counter.Web | 0 warnings / 0 errors |
| Final shell/settings layout classes | 68 passed / 0 failed / 0 skipped/errors |
| Final affected R5/R6/R7 and new hint/modal/Settings selection, all engines | 138 passed / 0 failed / 0 skipped / 0 flaky; zero retries |
| Final actual native Chromium 400% zoom | 14 passed / 0 failed; five surfaces plus palette/settings, each default/spaced; automated evidence |
| Full responsive spec before later hint-boundary and orientation edits | Patch `769fab6408e7445c1d4045add11cff367d16b31028ac43d491722596d8b98cc0`: 638 passed / 0 failed / 1 Firefox capability skip / 0 flaky; zero retries |
| Six ordinary Chromium specimen visual baselines after shell/grid change | 6 passed, without updating images; before Settings-only orientation/final conservative hint guard |
| Initial complete three-spec gate on base `80782afc…` | 981 total: 964 passed / 13 failed / 4 skipped / 0 flaky; zero retries |
| Initial configured Shell / SourceTools on that base | 3,775 passed / 2 failed; 1,408 passed / 3 failed; no skips/errors |
| Initial scanner / Linux Node | 9/9 across three engines; 29/29 |
| Final TypeScript, story-artifact validator, diff check | Passed |
| Owned Test runtime cleanup | Exact-target stop succeeded; describe reports no running AppHost |

The initial full browser gate retains twelve Firefox/WebKit visual failures and Firefox's spaced module-navigation/tab focus-geometry failure. Unchanged isolated/instrumented Firefox repeats each passed 3/3; they do not attribute or replace the failed complete gate. Each engine produced 116 state files, all six raw/HTML roots stayed below 52,428,800 bytes, and artifact validation passed Chromium but rejected Firefox/WebKit failed outcomes. The initial configured Shell lane retains AppHost SDK/catalog governance failures; SourceTools retains two missing Release/netstandard2.0 Contracts prerequisites and a missing Release/net10.0 pack prerequisite. Only the affected layout classes were rerun after the bounded product correction. No final complete browser/configured-.NET pass is claimed.

The first normal startup failed with MSB4018 for an in-use Shell `obj` assembly; exact-target stop and serialized Debug AppHost build passed, then explicit Test startup and Counter readiness passed. Rebuilt Test runs supply automated specimen evidence, not live-backend acceptance. Existing exact-base hosted [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179812149) and [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179811928) both completed failure; neither validates this uncommitted patch and no hosted run was triggered.

Z1–Z4 are implemented and verified. Raw reports remain external scratch under `/tmp/fc-story13-6-current-mmlpok_m/`; final native results/captures are under `/tmp/fc-story13-6-native-final-ot40ny28/`. The result preserves original red/diagnostic and intermediate readable/unreadable roots; the tests, recorded commands/counts/source and CI links follow the 2026-10-23 evidence policy. Raw scratch does not establish owner approval. No new committed packet, manifest or runtime-identity record was added.

All eighteen human boxes and seven MAN-136 rows remain unperformed. The canonical zoom row now distinguishes performed automated native zoom from the missing dated human observation. The original matrix/result and resumed Evidence tasks remain unchecked; Story 13.6 and sprint remain **in-progress**. Human AT/heard speech/zoom/device evidence, Windows, actual WebKit system-palette paint, visual/catalog/prerequisite/full-gate Firefox/live-backend/final-candidate CI gates and OI-16/G-4/FLUENT-APP-1/UX/Product/Architect approvals remain open. Approved PNG/Verify bytes, frozen requirements, dependency declarations, gitlinks and public product APIs are unchanged. Nothing was staged, committed or pushed.

### Remaining automated verification continuation — 2026-10-25

The user explicitly authorizes continuing the existing working-tree changes and requests closing all available automated gaps before stopping for external evidence. Preserve every existing accessibility correction. The owning story and sprint remain in-progress until all original acceptance criteria are met. This continuation supplements Z1–Z4; it does not replace frozen intent or historical evidence.

- [x] A1 — Investigate and resolve the twelve remaining Firefox/WebKit specimen visual comparisons. Preserve all approved PNG/Verify bytes and comparison thresholds; do not regenerate images or infer owner approval. Establish the causal source or environment correction and retain the original failed attempts separately.
- [x] A2 — Investigate and resolve Firefox's complete-run spaced module-navigation/tab focus failure (theme-button envelope at left −2px). Preserve focus geometry thresholds, negative controls and accessibility fixes; isolated repeat passes alone do not resolve the canonical failure.
- [x] A3 — Resolve the two configured Shell governance failures (`ToolchainPins_MatchApprovedDotnetAndAspireVersions` and `CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds`) within tracked dependency/approval policy. Inspect the effective declarations and approved records before making any policy/dependency change; do not silently align expected values or bypass a gate.
- [x] A4 — Build the exact Release packaging prerequisites required by SourceTools' two `QueryRequestDeprecationTests.NetStandardConsumer_*` cases and `PackagedAnalyzer_ContractsOnlyPayload_GeneratedShellConsumerCompiles`. The user's explicit Release-prerequisite authorization applies despite the normal local Debug convention. Keep ordinary local testing Debug and dependency modes as tracked; do not update dependencies/submodules without applicable authorization.
- [x] A5 — Rerun the complete accessibility selection (`specimen-accessibility.spec.ts`, `responsive-accessibility.spec.ts`, `accessibility-state-matrix.spec.ts`) on Chromium, Firefox and WebKit with zero retries and unchanged governance/artifact checks. Build and run affected .NET projects individually, including configured lanes and relevant packaging tests. Retain every failed/interrupted attempt in a distinct external directory and rerun affected checks after code changes. Use the Aspire skills for exact-target Test runtime lifecycle and inspect readiness before code changes.
- [x] A6 — Update this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` with exact commands, pass/fail/skip/flaky counts, full canonical base commit and tested working-tree source identity, existing CI links and their limits, and unresolved external gates. Raw artifacts belong outside the checkout; do not add committed evidence packets. Preserve all eighteen unchecked human observations and unperformed named owner approvals. No staging, commit, push or dependency update is requested.

Given the current approved images and strict measurements, when the automated selection and configured projects finish, then every attempted outcome is attributed to its actual source and all available automated corrections are completed. Any genuinely approval-bound change remains explicit and unperformed; it cannot be reported as a passing gate. Human AT/device/zoom/heard-speech observations, Windows and WebKit system-palette observations, live-backend acceptance and OI-16/G-4/FLUENT-APP-1/UX/Product/Architect approvals remain open until supplied. Story 13.6 cannot advance to done or in-review on this continuation's automated evidence alone.


### Remaining automated verification results — 2026-10-25

The full spec, both frontmatter context files and the complete result/checklist were loaded. All earlier accessibility corrections are preserved. The canonical story baseline remains `3c8679628ebdb8995afc09f712a04fcde623695c`; current tested root is `80782afc7fc2fd33ee365d4601cb6b5e91d215fa` plus tracked `src tests eng` patch SHA-256 `d9fd9618b5c42775320a7f42d673eca3a1f7e50230c392c45411871137cf7ef4`. The new untracked `tests/e2e/fonts/linux-fontconfig.conf` has raw SHA-256 `c9a0ab0b3d8a3cad57e1c86a408f9e76aceddb0464956b62cea4c3a79530f89b`; it is separately included in attribution because Git diff omits it. The [current accessibility result](../../../archive-v6/build-records/13-6-accessibility-result.md#automated-gap-closure--2026-10-25) records exact commands, results, source attribution and remaining gates.

- **A1:** The twelve visual failures are resolved through a source-owned Linux Firefox/WebKit Fontconfig default matching the approved captures. Chromium and other platforms retain their prior environment; an explicit `FONTCONFIG_FILE` still wins. The fonts are documented prerequisites. All eighteen Linux visual comparisons pass with unchanged images and thresholds. The restored fonts also exposed a real generated-grid defect: Fluent's inline fixed table layout squeezed columns into 62px cells, and overflowing glyphs intercepted WebKit pointer hits, leaving 14.5px/16px reachable strips. Natural table sizing is now confined to generated tables in the existing Phone/Tablet global-scrollbar layout. The existing labelled grid owns horizontal scrolling, and Desktop remains fixed. Six new themed regressions fail before correction, then pass across all engines; no helper or target exception was weakened.
- **A2:** The final complete Firefox selection passes the historically failing spaced module-navigation journey. The retained original trace's late `pa-0` header class reproduces the exact −2px focus envelope and four failures, with zero document/ancestor horizontal scrolling; removing that class restores a 10px envelope and no failures. The historical class-assignment origin remains unconfirmed. No speculative header edit or isolated-repeat gate substitution was made.
- **A3, partial:** The user explicitly approved exactly three expectation changes on 2026-10-25: FsCheck.Xunit.v3 3.5.0→3.6.0, ModelContextProtocol.AspNetCore 2.2.0→2.3.0, and expected Aspire hosting/AppHost SDK 13.6.1→13.6.3. These are applied. The toolchain test now passes; the independent CLI 13.6.0 pin and selected dependency versions are unchanged. The central test still evaluates committed HEAD policy and fails FsCheck 3.5.0 versus 3.6.0. FC-DEP-1 permits activation only from a later base. An explicit approved-worktree-policy diagnostic independently fails the prohibited historical probe `PackageVersion` in Parties `1ef274ea0471643d83f924147e85ac8326cf6a47`. Both exact commands exit 1; no bypass, exemption, commit or dependency update is supplied. That owner correction and later activation remain open, so A3 stays unchecked.
- **A4:** Explicitly authorized Release prerequisites now exist for Contracts net10.0/netstandard2.0, Contracts.UI, Shell and SourceTools. All prerequisite builds and both Debug test-project builds pass with zero warnings/errors. Five real packaging/deprecation consumers pass, including the three previously prerequisite-blocked tests; ordinary local testing remains Debug.
- **A5/A6:** Final complete browser and configured individual .NET lanes are rerun after the bounded production correction and approved expectations. The current result keeps every failed/intermediate attempt separate and records all outcomes, exact commands, raw scratch locations, CI links and remaining boundaries.

| Final lane | Result |
| --- | --- |
| Complete Chromium / Firefox / WebKit | 355 / 353 / 353 passed; 0 / 2 / 2 capability skips; zero failures/flaky cases, zero retries |
| Complete browser aggregate | **1,061 passed / 0 failed / 4 skipped / 0 flaky**, 1,065 total |
| Linux specimen visual comparisons, included above | 18 passed; approved PNG bytes unchanged |
| Required states / full artifact validators | 116 states per engine; all three validators exit 0 |
| Results / HTML bytes | Chromium 14,295,865 / 7,991,243; Firefox 15,498,734 / 8,444,873; WebKit 12,705,913 / 7,009,313; all below unchanged 52,428,800-byte cap |
| Affected responsive selection / native actual Chromium zoom | 30 passed / 14 passed, zero failed or skipped |
| Native mobile row-metric probe | 21 stages across all engines; every row equals ItemSize, Compact 32→combined spacing 47→Roomy 56→Compact restored 32; Desktop restores fixed layout |
| Final configured Debug SourceTools | 1,411 passed / 0 failed / 0 skipped/errors |
| Final configured Debug Shell | 3,784 passed / 1 committed-policy failure / 0 skipped/errors; toolchain check passes |
| Focused packaging / Node / dependency graph / handoff | 5 / 29 / 102 / 11 passed respectively |
| TypeScript / visual governance / story-artifact validator / diff check | Passed |
| Owned runtime cleanup | Exact-target stop completed; describe reports no running AppHost |

The complete browser command, invoked once for each of `chromium`, `firefox`, `webkit` from `tests/e2e`, is `npx playwright test specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts specs/accessibility-state-matrix.spec.ts --project=<engine> --workers=2 --retries=0`. Each runs with the exact discovered Test endpoint, separate raw/HTML roots, explicit engine and distinct run ID, and is followed by `node scripts/validate-a11y-artifacts.mjs` in that same environment. The configured DLL runs retain all five existing category exclusions and `-longRunning 30`; their full argv, build, focused, policy and native commands are in the current result. Parent independently ran `python3 -m unittest discover -s tests/eng -p test_dependency_graph.py -v` (102 passed) and `python3 -m unittest discover -s tests/eng -p test_dependency_handoff.py -v` (11 passed). The native probe again uses a temporary extension with viewport emulation disabled and verifies 1280×900/DPR1→320×225/DPR4, CSS zoom1, visual scale1 and the native zoom API. It ran after the mobile CSS correction and before the three governance edits; product/helper/native inputs are unchanged since. This is scoped reused automated Chromium evidence, not execution of the entire later source fingerprint, and supplies no human observation. The final complete browser and configured .NET gates ran on the final fingerprint.

The initial exact-target AppHost start and subsequent explicit Test starts succeed; Counter readiness and all existing Test-only timings were inspected. Rebuilds followed exact-target stops. The final topology is stopped. Existing exact-base hosted [CI 40179812149](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179812149) and [Quality 40179811928](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179811928) were rechecked read-only: both completed failure at the base above, neither validates the working-tree patch, and no run was triggered.

Raw outputs are external scratch under `/tmp/fc-story13-6-automated-84ymyif2/`, final reports under `final/`; the parent policy suite/diagnostics are under `/tmp/fc-story13-6-parent-y_1aws1j/`. Original visual and six grid red controls remain separate. The complete pre-cell-correction run belongs to tracked patch SHA-256 `f9907216d6754d77cdd6d70c4ee98a1f235476513cd0aaccfa3ef97f9c56a6aa` plus the same new Fontconfig hash on the same root, supplies no current-pass attribution, and remains 991 passed / 64 failed / 4 skipped / 0 flaky; its WebKit result is 287 passed / 64 failed / 2 skipped and fails the unchanged artifact cap at 138,348,523 / 137,829,724 bytes. It is not substituted for the final passing run or erased. No committed packet, manifest or replay lane was added.

The parent audit verifies all 69 tracked PNG/Verify files, frozen intent and eight root gitlinks are unchanged; every original accessibility correction survives. Selected dependencies and public product APIs are unchanged. All eighteen human boxes and seven MAN-136 rows remain unperformed. Human AT/heard speech/zoom/device observations, Windows, actual WebKit system-palette paint, live-backend acceptance, final-candidate hosted CI and OI-16/G-4/FLUENT-APP-1/UX/Product/Architect approval remain open. The limited three-value governance approval does not approve Fluent Components/Icons 5.0.1. Original matrix/result/Evidence tasks remain unchecked; story and sprint stay **in-progress**. Nothing was staged, committed or pushed.

### Approved A3 completion — 2026-10-25

The user's subsequent “I approve” authorizes addressing the remaining Parties probe override and later-base activation described in the current result. Complete this bounded technical work; it does not supply human accessibility observations or any other owner acceptance. Committed-graph validation requires immutable local revisions. Limit staging/commits to the Parties historical-probe correction, the approved policy, its root Parties gitlink and the already approved toolchain expectation. Preserve all other current accessibility source/test/configuration changes unstaged; leave the evolving spec/result unstaged. No push or publication is authorized. Inspect and validate each exact full commit candidate using the owning pinned commitlint before using it; preserve successful logs outside the checkout.

- [x] A3.1 — In root-declared `references/Hexalith.Parties`, read its ordinary AGENTS/baseline/build/commit guidance (never its skills). Preserve the exact four files under `_bmad-output/implementation-artifacts/tests/five-owner-config-and-recovery-deferred-items-2026-10-23/eventstore-3.127.0-probe/` outside the checkout. Remove the three historical executable probe files (`Program.cs`, `Probe.csproj`, `Directory.Packages.props`) from the current tree, leaving/updating its README to cite exact original Parties revision `1ef274ea0471643d83f924147e85ac8326cf6a47` for historical retrieval. This is archived negative evidence, not current production source. Do not rewrite production package declarations or add an exemption, rename the overriding catalog to evade scanning, or rewrite the historical outcome. Commit only these four paths in Parties, after focused checks and pinned commitlint validation.
- [x] A3.2 — Record the corrected Parties root gitlink in its own bounded parent commit. Commit only the two already approved semantic policy values in a subsequent policy-only commit. Then commit only the already approved `expectedAspireHosting` 13.6.3 expectation in a later activation revision. This ordering ensures the final activation uses a base that already contains both the corrected dependency graph and approved policy; earlier transition revisions are not claimed as green CI. Keep all other root gitlinks unchanged. Do not stage or commit the unrelated accessibility working-tree changes.
- [x] A3.3 — Validate the final exact committed graph and its final activation transition with existing `eng/dependency_graph.py` using committed base policy, without `--policy` substitutions. Run the supported Parties standalone restore/build contract from its owning repository as required for the changed root gitlink (`module_build_registry` in `eng/dependency-graph-policy.json`); retain any existing blocker and follow the standard focused/serialized fallback ladder without initializing nested submodules. Run the affected dependency-graph/handoff engineering suites. Build Shell.Tests Debug, run the focused governance classes and the existing configured individual Shell lane. No UI/helper/font/threshold/image source change is needed; reuse the already complete 1061/4 browser, 1411 SourceTools and native proof with their exact original source identity and explicit unchanged-source limits.
- [x] A3.4 — Update this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` with every full new commit identity, exact commands/counts, active-policy base and current source identity. Preserve all earlier failed attempts and all raw outputs outside the checkout. Current local commits have no hosted CI link until separately published; existing base-commit links remain historical. Keep all eighteen human boxes, other owner gates and Story/sprint in-progress. Mark A3 complete only if its remaining configured governance failure actually passes; keep any independent standalone/CI blocker explicit.


### Approved A3 completion results — 2026-10-25

All four newly approved A3 sub-tasks are complete. The user authorized only the historical Parties probe correction and bounded local commits; every other accessibility source/test/configuration change and this evolving spec/result remain unstaged. No push or publication occurred. The [latest result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-a3-technical-completion--2026-10-25) records current versus reused evidence, exact commands, hashes, commitlint logs and remaining acceptance boundaries.

| Revision | Exact committed scope |
| --- | --- |
| Parties `d915a5893715328ef5bdf6a740888b6d212257ca` | Only the three removed executable probe files and updated historical README |
| Root `db4fdc50e17292305812e8192aa872f13abaf401` | Only the corrected Parties gitlink |
| Root `50d9a8b908a5cb5318e58c5bdef9b81d533c229a` | Only the two approved semantic policy expectations |
| Root `29a5ac9401c95a68ebe679989b6bd9d343e10351` | Only the approved Aspire hosting expectation; final local activation |

The current source identity is root `29a5ac9401c95a68ebe679989b6bd9d343e10351` plus remaining tracked `src tests eng` patch SHA-256 `7ab2ca566909d6ecd0f86ac214f429f91684c5cc1b8588db31de23c2e6a3dd9c` and new untracked Fontconfig raw SHA-256 `c9a0ab0b3d8a3cad57e1c86a408f9e76aceddb0464956b62cea4c3a79530f89b`. The original frontmatter baseline/frozen intent remain unchanged. The root index is empty; only the authorized Parties gitlink changed and the other seven remain unchanged.

A3.1 preserves all four original files byte-for-byte in external scratch; their hashes equal the exact original Parties Git blobs. The current tree no longer contains the three executable probe files or their private catalog override. The retained README retrieves original revision `1ef274ea0471643d83f924147e85ac8326cf6a47` outside the checkout and preserves the historical negative recovery outcome. No production declarations, renamed catalog or policy exemption was introduced. Focused archive/catalog/path checks pass, as does the CRLF-aware diff check retaining normal whitespace rules.

A3.2 follows the approved order above. All four exact full commit candidates passed owning commitlint 21.2.2 before use, matching both owner lockfiles; successful validation logs are outside the checkout. Root Husky hooks remained active. The earlier gitlink/policy transitions are not claimed as green CI. The final activation is a local committed model of base `50d9a8b908a5cb5318e58c5bdef9b81d533c229a` to candidate `29a5ac9401c95a68ebe679989b6bd9d343e10351`, consuming committed base-policy Git-blob SHA-256 `0c5cf75b88a16f0cb9fec0a5bff4501f2808f1ea1dd72656ac4edd3313106d71` without any `--policy` substitution.

| Fresh A3 gate | Result |
| --- | --- |
| Final exact committed graph | Exit 0; 51 edges and seven semantic selectors; digest `8b00fe9475a5c0a452dd6f99c7256afa6beee89e1492dab2b64b8921d46f4bfc` |
| Final local active-base transition | Exit 0; seven selectors on both sides; no graph changes in the activation revision |
| Parties exact standalone Release/NuGet restore/build | Both exit 0; build zero warnings/errors |
| Shell.Tests Debug build | Zero warnings/errors |
| Focused governance classes | 106 passed / zero failed/skipped/errors |
| Configured individual Shell lane | **3,785 passed / zero failed/skipped/errors**; both originally failing methods pass |
| Dependency graph / handoff suites | 102 / 11 passed |
| Story-artifact validator / diff check | Passed |

The Parties standalone contract ran from an isolated exact `d915a589…` checkout using the existing materialization helpers. Its own exact Builds edge `857558036530a389ccb4ba16fa9777416af9b12e` was materialized as bounded ordinary files, not replaced by the root's different `1783c0a3…` checkout. It contains 2,035 files/35,584,442 bytes and catalog SHA-256 `553796eef36f2789f60bb47bc8902b5fb9f1df5b3a942cde7f0523768bf1d2a1`. No nested submodule was initialized. The closed registry commands were `dotnet restore Hexalith.Parties.Standalone.slnx -p:Configuration=Release -p:UseNuGetDeps=true` and `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release --no-restore -p:UseNuGetDeps=true`; both pass, so no fallback or independent standalone blocker remains. This is build proof, not a claim that all Parties test suites or live-backend acceptance ran.

Exact graph commands were `python3 eng/dependency_graph.py --root . validate --commit 29a5ac9401c95a68ebe679989b6bd9d343e10351` and `python3 eng/dependency_graph.py --root . diff --event push --event-base 50d9a8b908a5cb5318e58c5bdef9b81d533c229a --candidate 29a5ac9401c95a68ebe679989b6bd9d343e10351`. The two engineering suite commands are unchanged from the preceding record. Shell was rebuilt with `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug -m:1`; focused direct-runner filters name `*CiGovernanceTests` and `*InfrastructureGovernanceTests`, followed by the unchanged configured lane's five exclusions and `-longRunning 30`. Full argv and XML results are in the latest result/raw scratch.

Earlier 1,061 browser passes/four capability skips, eighteen Linux visual comparisons, 1,411 SourceTools passes, fourteen automated native zoom cases and twenty-one mobile row-metric stages retain their exact earlier root/patch attribution above. They were not rerun at the new root. Parent raw-byte audits confirm UI/helper/font/threshold/image inputs are unchanged, but the graph has new provenance; no whole-runtime equivalence is inferred. All 69 tracked PNG/Verify baselines remain unchanged. The scoped governance approval supplies no Fluent Components/Icons 5.0.1 acceptance.

Raw archives, exact commitlint/commit logs, materialization, graph/transition and .NET/engineering results remain under `/tmp/fc-story13-6-approved-a3-vra4y_n8/`, with independent parent checks under `/tmp/fc-story13-6-approved-a3-parent-gi5e_796/`. No committed packet, manifest, replay lane or runtime-identity record was added. The owned topology remains stopped and exact-target describe confirms no running AppHost.

These are local committed activation/model checks only. `origin/main` remains `80782afc7fc2fd33ee365d4601cb6b5e91d215fa`; the successful local `50d9…`→`29a5…` transition does not qualify a single batch push from that unchanged origin base. The transition's `release_eligible` field is a narrow model result, not release approval. No hosted run was triggered, and no push/publication is authorized. Existing [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179812149) and [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40179811928) remain failed historical base-commit links; no hosted CI exists for these local commits.

A3 is now complete because its remaining configured governance failure actually passes through committed policy. All A1–A6 technical continuation tasks are checked; original matrix/result/Evidence acceptance tasks remain unchecked. All eighteen human boxes and seven MAN-136 rows remain unperformed. Human AT/heard speech/zoom/device observations, Windows, actual WebKit system-palette paint, live-backend acceptance, hosted publication/CI and OI-16/G-4/FLUENT-APP-1/UX/Product/Architect approvals stay open. Story and sprint remain **in-progress**.

### Named Owner approval — 2026-10-25

Jérôme Piquot identified himself as **Owner** and explicitly approved the reported work in this conversation: “I Jérôme Piquot, Owner, approve”. The named Owner approval is supplied for Story 13.6's implementation and reported automated verification. Its reported candidate is root `29a5ac9401c95a68ebe679989b6bd9d343e10351` plus the unchanged source/Fontconfig identities in the [named Owner approval entry](../../../archive-v6/build-records/13-6-accessibility-result.md#named-owner-approval--2026-10-25). During recording, the checkout advanced to published commit `76e063b56a9ef2a0d976926d3e8aac89b08364c2`; raw-file and original-patch comparisons confirm the same reported implementation inputs. Earlier automated outcomes retain their exact original source attribution and reuse limits.

This updates the named Owner approval record. All eighteen human boxes and seven MAN-136 rows remain unperformed; human observations, per-run sign-offs, platform/live-backend evidence, hosted-CI qualification and gate-specific OI-16/G-4/FLUENT-APP-1/Product/Architect decisions retain their existing requirements. The frozen acceptance criteria and original matrix/result/Evidence tasks are unchanged. Story and sprint remain **in-progress** until every acceptance criterion is met. Only this spec and the result are edited to record this approval.

### Human-reported manual verification records — 2026-10-25

Jérôme Piquot, already identified as Owner, requested all records and reported: “create all the records, everything is ok”. Seven stable MAN-136 records now exist in the [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#human-reported-verification-records--2026-10-25): NVDA/Firefox, JAWS/Chrome, VoiceOver/Safari, actual zoom, tablet, phone and zero-field speech/focus. The exact statement is retained as a human-reported overall Pass, with his named Owner approval linked. It is not expanded into invented per-pairing observations, software versions, device models, zoom measurements or heard-speech counts.

The records share target candidate `76e063b56a9ef2a0d976926d3e8aac89b08364c2` and report-receipt date 2026-10-25. Actual execution date/build/tester, OS/browser/AT versions, physical-device details and per-journey coverage were not supplied. A consolidated factual request is pending. The canonical seven MAN-136 rows therefore change from `not performed` to `blocked` pending execution details, rather than asserting completed runs. Every required field is either populated from supplied facts or explicitly identified as missing. The original eighteen detailed boxes remain unchecked until coverage is confirmed; prior automated outcomes, frozen intent and other gate-specific requirements are unchanged. Story and sprint remain **in-progress**. Only the spec and result are edited; no test execution or completion is fabricated.

### Owner confirmation of all seven manual results — 2026-10-25

The Owner explicitly confirmed: “add all seven manual records, all is OK”. Each of the seven existing [MAN-136 records](../../../archive-v6/build-records/13-6-accessibility-result.md#human-reported-verification-records--2026-10-25) now records **Pass — Owner-reported**, covering NVDA/Firefox, JAWS/Chrome, VoiceOver/Safari, actual 400% browser zoom, physical tablet, physical phone and zero-field feedback. The canonical summary includes a separate reported-result column. This supersedes the earlier ambiguity about whether the overall Pass applied to all seven records.

The report was recorded on 2026-10-25 at checkout `39cab9cb19f15e6d743db63708a1a137df348233`; this is a preparation reference, not an assertion of the tested runtime. Actual execution date/build/tester, exact software versions/device models and itemized supporting observations were not supplied and remain explicit gaps. Canonical qualification remains `blocked` under the existing manual log template. The eighteen detailed evidence boxes, frozen acceptance criteria, independent gates and in-progress story/sprint status are unchanged. No automated or manual test execution is claimed by this documentation update.

### Authorized dependency publication and hosted reruns — 2026-10-25

The approved follow-up spec authorizes publishing existing Parties `d915a5893715328ef5bdf6a740888b6d212257ca` to its existing origin's `refs/heads/fix/story-13-6-probe-archive`, plus failed-job reruns for FrontComposer `cfa9febc2942666265f23f87b26112c846f625ad`. Publication succeeded after a fresh absent-ref check and pinned commitlint validation. Post-publication remote-ref lookup and a fresh isolated object fetch return the exact selected commit. No main branch, dependency selection or root gitlink changed. All prior local test outcomes retain their original attribution.

[CI attempt 2](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40210145439/attempts/2) succeeds on that exact root: 157 Cli.Tests passed / 0 failed / 0 skipped, with successful dependency governance (zero graph changes/affected modules); optional performance/Aspire jobs are skipped. [Quality attempt 2](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40210145120/attempts/2) passes submodule initialization but has independent failures: Gate 2b's Fluent documentation-publication regression (537 passed / 1 failed), Chromium's migration wording assertion (525 passed / 1 failed / 1 skipped), and the Epic 9 job's four invalid-bearer probes returning curl status 000 after its main live proof passes (one browser test and 138 tooling tests). Firefox succeeds with 505 passed / 0 failed / 22 skipped / 0 flaky and passing artifact validation. Quality completes failure. The shared CI log/artifact supplies only Cli.Tests execution; its three other configured project runs are not evidenced. The [current hosted result](../../../archive-v6/build-records/13-6-accessibility-result.md#hosted-dependency-publication-and-verification--2026-10-25) owns exact job links, commands, counts, preserved attempt-1 successes and failures, and bounded diagnoses. Later Quality sequential gates, including Gate 3a, remain skipped; no overall hosted qualification is claimed. `python3 eng/validate-story-artifacts.py` and `git diff --check` pass for this documentation reconciliation.

All seven MAN-136 records retain Owner-reported Pass and blocked formal qualification because no additional execution facts were supplied. The eighteen detailed observation boxes, original matrix/result/Evidence acceptance tasks, R8-B1 deferral and remaining platform/live-backend/owner gates remain open. Windows automated Chromium/Node execution is now evidenced by the successful original hosted job; it does not establish manual AT or other platform combinations. Story and sprint remain **in-progress**.


### Authorized hosted-verification repair — 2026-10-26

The [repair result](../../../archive-v6/build-records/13-6-accessibility-result.md#hosted-verification-repair--local-implementation-2026-10-26) records the authorized local implementation and its exact commands/counts/revision limits. Quality restores pinned tools before governance; DocFX exclusion failures distinguish missing prerequisites without leaking paths; migration assertions preserve executable/manual classification and the existing ownership/API/version guards. The separate invalid-bearer helper requires completed HTTP 401/403, permits only transport fallback, and verifies owned cleanup. The two approved Builds files isolate child stdin and require fresh nonzero valid TRX reports for every configured invocation. No dependency, authentication, publication policy, workflow pin or root gitlink changed.

Focused results are 64 documentation tests, 86 governance tests, three migration tests, 161 Epic 9 tooling tests (including 23 new rejection checks), and 287 Builds assertions, all passing. Both focused Debug project builds and the complete source-graph AppHost Debug build pass with zero warnings/errors. The live helper exits 1: all four paths receive only curl exit 28 / HTTP 000 from both advertised endpoints, with no 401/403. EventStore finishes after startup validation rejects missing workload-issuer credentials; current FrontComposer host wiring and realm do not supply a workload service account. The same failure after source rebuild rules out stale local binaries. The historical hosted transport cause remains unproven. The helper cleans its owned AppHost; subsequent `aspire ps` returns `[]`. Fixing this prerequisite needs separate authentication-scope review under the repair spec's explicit prohibition. The live task remains incomplete.

Work began at `0f40ab06304e22c30c467ffb2279333897a79572`; external approval/documentation commits advanced root through `2c8e204c9f1ca5c2c44d70005d481dd70f89f3fb` to `2f1dd0e128273706634374d7d66a0878662bd62f` during local checks. The repair remains uncommitted; Builds is `1783c0a377615063f3222c1d28f3ab513af4e72f` plus its two-file patch. These are working-tree results across that interval, not a clean hosted candidate. Shared CI still consumes `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`; the result prepares a separate exact-source publication and active-base-policy/pin-adoption review, accounting for the existing changes between that consumed revision and Builds HEAD. No commit/push or rerun was performed for this repair. Raw reports stay under `/tmp/story13-6-*`.

The previously linked [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40231562358) is now successful and [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40231562097) cancelled with build-and-test failed; both concern `9c4166e4b7cb45e2512e2b6db887a071f35ce244`, not the repair. Hosted completeness, full Quality, successful live rejection, manual qualification and independent approval remain open. All seven Owner-reported manual Pass records and their qualification gaps are preserved. Story and sprint remain **in-progress**; the frozen parent intent, original baseline and acceptance tasks are unchanged.

### Approved local workload amendment outcome — 2026-10-26

The [latest amendment result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-local-workload-identity--2026-10-26) supersedes the earlier missing-workload-credential blocker with exact source and evidence attribution. A private generated local realm and secret parameter use the existing EventStore workload API; existing user clients and checked-in realm remain unchanged. The final host suite passes 22 tests, source build has zero warnings/errors, four invalid-bearer routes return 401, and the unchanged Epic 9 proof passes one Chromium test plus artifact validation/integrity on `5b8a860744667fd09848d6a21bf592df2f592322` with its two-file scope-preservation patch in development mode. The earlier passing proof on dirty `a545702318164b45985c45c8dc00ce61e0c3b79a` and subsequent external commit are distinct. Fresh workload/user token exchanges and invalid-secret rejection pass; owned shutdown removes the generated realm files.

Full EventStore health remains unqualified: its direct `/health` response is 503 for Dapr sidecar/actor-placement readiness and an inactive projection-delivery writer-v2 marker, despite Aspire's Running/Healthy resource label. The repair's host task remains open; the invalid-bearer task is complete. The result preserves the bounded component report and a read-only platform cutover/rehearsal map. No shared-state activation, dependency/auth-enforcement relaxation, publication or workflow-pin adoption occurred. Selected Builds `09af6ef818beb27490c87c00ed83dd581a7e6d8d` contains the prior repair, but the consumed shared workflow remains `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`. Hosted acceptance, original parent acceptance tasks and independent/manual qualification remain open. All seven Owner-reported Pass records and their gaps are unchanged; story/sprint stay **in-progress**.

### Approved isolated-readiness outcome — 2026-10-26

The [isolated result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-isolated-readiness--2026-10-26) completes the approved local host/readiness tasks. An owned disposable gateway-plus-Counter topology uses the selected platform's existing component-path/endpoint APIs; a verified native backup and maintenance quiescence precede authenticated writer-v2 activation and exact persisted marker readback. After ordinary workers are restored, direct application health/readiness are 200/Healthy with all nine components Healthy, four invalid-bearer routes return 401, and the unchanged Epic 9 proof passes its one Chromium test plus integrity/artifact validation. The successful local candidate is `5b8a860744667fd09848d6a21bf592df2f592322` plus the recorded frozen implementation inputs in development mode. The result supplies exact commands, provider/source identities and raw paths; this does not certify the unchanged full Tenants/Parties/Admin topology, a production cutover or hosted acceptance.

Host tests pass 25/25, tooling passes 163 Node plus 19 Python checks, and final source builds have zero warnings/errors. Owned infrastructure/private configuration/generated realms are removed, unrelated AppHosts and shared stores are preserved, and all previous failed attempts retain their attribution. No dependency/pin change, publication, hosted rerun or manual fact is added. Independent Build review follows local completion. All seven Owner-reported manual Pass records and their qualification gaps remain intact; original parent acceptance tasks, hosted/independent gates and story/sprint in-progress status remain unchanged.


### Reviewed verification repair complete — 2026-10-26

The [reviewed result](../../../archive-v6/build-records/13-6-accessibility-result.md#independent-review-and-patched-local-completion--2026-10-26) records all three independent reviews, individual triage, corrected lifecycle/cleanup/health/TRX behavior and passing final evidence. The repair spec is done with no new deferrals. Parent reruns pass 31 host tests, 163 Node plus 31 Python tests and 335 Builds assertions. The final isolated rehearsal repeats the real backup and authenticated writer-v2 activation/readback, healthy application endpoints, four first-attempt 401 responses, unchanged Epic 9 browser proof, candidate/artifact validation and verified owned cleanup. Source builds have zero warnings/errors.

The final candidate remains root `5b8a860744667fd09848d6a21bf592df2f592322` plus the reviewed patch in explicit development mode; the result supplies the fourteen input hashes and exact selected platform/provider identities. Ordinary persistent Keycloak keeps its pre-existing credential path, while disposable verification continues to require a fresh realm. No commit/push, dependency/pin adoption or hosted rerun occurred. This completes only the authorized verification repair; the reduced topology does not certify the full ordinary topology or hosted acceptance. The frozen parent criteria, original unfinished acceptance tasks, seven Owner-reported Pass records with their qualification gaps, eighteen detailed human boxes and independent gates remain unchanged. Parent story and sprint stay **in-progress**.


### Owner manual-qualification amendment and current checks — 2026-10-27

The full spec and both frontmatter context files were loaded before this continuation. All specified implementation tasks through the reviewed verification repair are already present at clean root `d1574a8f65f0927ee00b2a06ca1ad21d35f811ed`; no further production correction is specified. The original baseline and technical behavior remain unchanged.

Jérôme Piquot, the previously identified Owner, replied to the supporting manual-details request: **“No need to complete. All Ok today”** on 2026-10-27. This is a narrow human amendment to Story 13.6's manual acceptance: it renews the all-seven Owner-reported Pass and waives completing the requested supporting execution metadata for the seven existing MAN-136 records. Their current canonical story qualification is **`completed` — Owner-reported Pass; supporting details waived by the Owner**. The earlier missing-details blocker and conflicting supporting-field requirement are superseded for those reports; no further completion of those details is requested. The waiver is specific to these existing reports and does not amend the shared template or future runs.

The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#owner-amendment-and-current-source-verification--2026-10-27) reconciles all seven records and their canonical summary. Actual execution date/build/tester, software versions, physical-device models, measurements and itemized speech/geometry observations remain not supplied. The confirmation date is not invented as an execution date. The eighteen detailed observation boxes remain unchecked as an inventory of unreported itemized evidence; they do not reinstate the waived metadata blocker. Earlier dated blocked/unperformed statements remain historical and are explicitly superseded for the seven reports. No automated observation is relabelled as human evidence.

Fresh Linux checks on the committed source pass: `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs` **29/29**; `npm --prefix tests/e2e run typecheck` exit **0**; the exact current-result Playwright selection over `a11y-helper.spec.ts` and R4–R7 responsive fixtures **108/108**, 36 each Chromium/Firefox/WebKit, zero failed/skipped/flaky and zero retries. Raw logs and reports remain external scratch at `/tmp/fc-story13-6-current-20261027-fx4huj/`. No application runtime was started for these synthetic checks, and no new packet, manifest or runtime-identity record was added. Complete surface/visual/native-zoom/.NET/live-readiness outcomes keep their earlier candidate attribution and were not rerun here.

Selected Builds is now committed `cad925260713718895282c69bcbdb8bc72e7b6a2`; the consumed shared workflow remains `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`. Parent checks pass: `python3 eng/dependency_graph.py --root . validate --commit d1574a8f65f0927ee00b2a06ca1ad21d35f811ed` exits **0** with `ok: true`; from selected Builds, `pwsh -NoProfile -File Tools/test-domain-workflow-test-platforms.ps1` exits **0** with **371 assertions passed**. Raw output stays in `/tmp/story13-6-ci-adoption-proposal-r15xkm2x/`. These local results do not qualify the consumed workflow. Publication/source-closure and active-base policy/pin-adoption review, then hosted checks on the exact resulting candidate, remain separate prerequisites; the prepared caller-pin-only scratch patch is unapplied and supplies no approval or complete source-closure proof. No remote operation, publication, hosted rerun, dependency/pin change, staging or commit occurred. Historical CI links in the result concern their stated earlier roots. This amendment supplies no separate OI-16/G-4/FLUENT-APP-1/UX/Product/Architect decision, new WebKit system-palette observation, hosted qualification or ordinary full-topology acceptance. Original matrix/result/Evidence acceptance tasks and existing deferrals remain open for their independent requirements. Story and sprint remain **in-progress**; missing waived manual details alone no longer prevent their progress.

Repository validation after reconciliation: `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. The original frozen intent, baseline, task checkboxes, eighteen detailed observation boxes and in-progress sprint entry are preserved. Only this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` are changed.

### Current tracking reconciliation — 2026-10-27

At root `7ce37d1cfd62a7b0efc80ea7f7304a61d1308c8f`, only this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` differ from `d1574a8f65f0927ee00b2a06ca1ad21d35f811ed`. Implementation, test/configuration trees and root gitlinks are unchanged. Reuse the earlier 108 browser/helper passes, 29 Node passes and successful TypeScript check with their exact original source attribution; no redundant test execution or new runtime/hosted qualification is claimed.

The sprint's current manual-qualification comment is corrected to match the Owner's dated amendment: all seven MAN-136 records are completed with Owner-reported Pass and waived supporting details. Story/sprint remain in-progress; eighteen itemized observation boxes, original matrix/result/Evidence tasks, existing deferrals and independent hosted/platform/owner gates retain their documented boundaries. The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-tracking-reconciliation--2026-10-27) records this bounded reconciliation. No production correction is specified or made.

`python3 eng/validate-story-artifacts.py` and `git diff --check` pass; raw output remains external scratch at `/tmp/fc-story13-6-tracking-20261027-jzkl4y_a`. Only the sprint comment, this spec and the result change. The original frozen intent, baseline, task checkboxes and dependency selections are preserved.

The [prepared CI adoption handoff](../../../archive-v6/build-records/13-6-accessibility-result.md#prepared-ci-adoption-handoff) now includes the exact later caller patch, consumed-to-proposed execution-source differences and a partial local source inventory. Current policy authorizes the existing caller once and the proposed caller zero times. The collector stops on unavailable external action metadata in the supplied trusted store map; complete source-closure/publication proof and authorization are not claimed. Separately approved exact-source acquisition/review, policy-first activation, later pin adoption and hosted verification remain necessary. Proposal files stay outside the checkout; no workflow, policy or dependency selection changed.

### Approved CI workflow adoption — 2026-10-27

The user approved the prepared source review, policy-first adoption, commits/pushes and hosted verification. The bounded [adoption spec](../../../archive-v6/build-records/spec-13-6-adopt-reviewed-ci-workflow.md) records scope, tests and all eleven independent review dispositions. Exact sources were acquired in isolated stores; the current and proposed/actual closures contain 14 and 15 sources respectively. Existing closure/handoff/graph suites pass 11/11, 11/11 and 102/102; selected Builds passes 371 assertions. The actual MTP exit-2/failed-TRX probe executes every configured project and the final gate rejects the failure.

Policy-only root `d11d85a3c61f651cc3645782f99eca0e7fd3a189` was confirmed on origin before caller-only root `cdb83ad634168a418c04b7d0c2326bf8fada68f1` adopted published Builds `cad925260713718895282c69bcbdb8bc72e7b6a2`. The actual caller matches exactly one complete source authorization in that earlier policy, digest `c9a3729f8b3aeccf8bc56f64792387b4686c11ea62209e33418fc51e5be3e259`. Existing policy authorizations, gitlinks, package selections, release pins, approved baselines and authentication enforcement are unchanged. Graph diff, draft-evaluator and local create-ci contract validation pass on that actual candidate/base; local handoff validation is not a hosted result.

The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#ci-execution-repair-and-current-hosted-verification--2026-10-27) owns exact CI/Quality links, source hashes, raw paths and hosted outcomes as available. Three verified existing upstream limitations are deferred with candidate qualification safeguards: option-like optional hook filenames, duplicate TRX summaries and nonterminal counters. Parent story/sprint and original matrix/result/Evidence tasks remain in-progress/open for their independent acceptance requirements. All seven MAN-136 records retain completed Owner-reported Pass under the supporting-details waiver. No other owner or platform acceptance is inferred.

### Published CI execution repair and hosted revalidation — 2026-10-27

The user's “yes I approve” authorized the concrete source review, policy-first workflow adoption, commits/pushes and hosted verification. The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#ci-execution-repair-and-current-hosted-verification--2026-10-27) and [bounded adoption spec](../../../archive-v6/build-records/spec-13-6-adopt-reviewed-ci-workflow.md) supersede the earlier unapplied-pin and no-publication statements for this continuation. The original frozen intent and baseline are preserved.

Initial CAD adoption was published through policy-only `d11d85a3` then caller-only `cdb83ad6`. Observed 15-minute checkout overruns required 45-minute outer budgets; real sequential-live evidence exposed inherited lifecycle locks, corrected by explicit owned unlock after cleanup. Real lock probes and six early-unlock mutation controls verify ordering. A later whole-solution default restore failure exposed the shared workflow's Debug-restore/Release-build mismatch. Published derived Builds `6952b59c` restores explicitly in Release, with a real executable configuration fixture; caller-only `3211b8f9` follows the matching already-active authorization in external `a54b5c8d`. The final 15-source closure and active-base match are recorded in the result. All four configured projects, test/authentication thresholds and approved baselines are preserved.

External publications advanced dependency selections and merged unrelated UI fixes; those changes are preserved without attributing them to this repair. The0fc5f4ef runs were canceled by later external publications. Preceding dd84589d completes CI with585 fresh passing results; Quality main stops only on two missing API summaries while all other required jobs succeed. Source-documentation-only4164ad04 corrects those summaries after full Docs validation (eight snippet builds and DocFX, zero blocking failures); its fresh [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582196522) and [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582194859) are pending. Earlier failed/canceled attempts retain their exact attribution. Final full helper verification passes186 Node +31 Python; the derived Builds test-only follow-up passes383 assertions. Five review rounds triage46 findings individually, leaving seventeen follow-up groups including thirteen independently introduced feature issues/gaps. No passing gate qualifies those untested contracts. No nested submodule was initialized or updated.

All seven manual reports remain completed with Owner-reported Pass and supporting details waived. The eighteen detailed boxes remain unreported itemized evidence, not a renewed metadata blocker. Actual WebKit system-palette, ordinary full-topology and separate OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates remain independent and open. Original parent acceptance tasks and story/sprint **in-progress** status remain unchanged; this CI repair supplies no inferred owner or platform approval.

### External feedback reconciliation and final hosted candidate — 2026-10-27

Current root `c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4` preserves the CI repair and complete-live-artifact upload flag, and adds independent external feedback lifetime fixes. The earlier610 CI test job passes but complete CI/Quality qualification is canceled by that external publication. The [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#ci-execution-repair-and-current-hosted-verification--2026-10-27) owns latest [CI40586087034](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40586087034) and [Quality40586086551](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40586086551), both now successful on exact c2/attempt1. Caller closure, exact earlier610 policy authorization and graph diff pass. Independent qualification verifies CI585 and default6,283 passing results with zero failures/skips, eight default coverage files and the complete39-file live bundle with all manifest digests and unchanged final-mode replay. All four invalid-bearer routes return completed401 on endpoint1.

Three independent read-only reconciliations find three prior external feature groups resolved, two partial, and one additional source-inspected fallback test gap. Fifteen follow-up groups remain outstanding across eighteen historical/current groups; earlier defect records retain their dated attribution. Focused Release Shell build passes with zero warnings/errors, and44 relevant component/service tests pass without failures/skips on c2. This is bounded regression evidence, not inferred qualification of the still-untested contracts.

All seven manual reports remain completed with Owner-reported Pass and waived supporting details. Original baselines/frozen text and detailed observation inventory are preserved. Parent story/sprint remain **in-progress** for actual WebKit system-palette paint, ordinary full topology and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect acceptance.

Final current Quality completes every required job. Accessibility355, Debug103, Chromium530 passed/one capability skip and Firefox509 passed/22 skips succeed. WebKit has508 passed/22 skips/one recovered flaky dialog Tab-flow case; existing retries remain unchanged, so no zero-flake or actual system-palette acceptance is inferred. Full Docs, provider69, governance543, package compatibility and internal packaged-adopter smoke gates pass. Advisory performance27 passed/one skipped and empty quarantine retain their existing scope. The bounded adoption spec is done; this primary story and sprint remain in-progress. The final separate publication changes only five story records, with original baselines/frozen text and manual facts preserved; runtime/hosted results remain attributed to c2.


### Disposable full-topology candidate and unapplied amendment — 2026-10-28

Root candidate is `5688c3eba98567133285b0f51843d9daa8f24f0b` plus the uncommitted bounded implementation; selected EventStore is `b62a5f4b376fbd5994ef811f80d652e7c6e53f54`. The [full result](../../../archive-v6/build-records/13-6-accessibility-result.md#full-topology-readiness-candidate-and-scope-blocker--2026-10-28) records exact commands/counts, raw external paths and all failed/canceled attempts. Frozen parent intent and historical records are unchanged.

The actual disposable run verifies native backup/pristine state, authenticated writer activation and persisted revision-bound readback; all nine ordinary applications and six sidecar inventories pass, with direct application health contracts Healthy. Its explicitly scoped Parties configuration keeps indexing disabled and removes the dormant shared Memories route on verified fresh state, preserving all local mapping/inventory probes. The selected sample's real `/health`+`/alive` contract is used. Authenticated navigation then fails **3/3**: both signed-in shells show denied query data and Admin shows Tenants unavailable alongside an empty heading. Owned cleanup succeeds; unchanged rejection/Epic 9 helpers are not reached in that full attempt.

Final focused checks pass **48 Python**, **186 Node + 48 Python** helper evidence, **51 host tests**, TypeScript exit 0, and zero-warning/error Debug builds. A real initial SIGTERM fixture failure remains recorded; deterministic reproduction proves the Popen-startup ownership gap, and the corrected guard runs the child EXIT trap before cancellation returns. Network deletion and an unidentified Keycloak kill remain separate historical failed attempts. No later pass erases them.

The [unapplied amendment](../../../archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md#unapplied-amendment-proposal) names the missing `tenants-api` application, two BFF sidecars, Debug/source build edge and required narrow GET-only Dapr caller-policy additions. Counts would change **9→10 applications / 6→9 ordinary sidecars**. Admin's independent bearer-forwarding EventStore query path and possible real bootstrap/membership handoff require their own diagnosis. No API host, new caller policy or bootstrap was added. The current candidate now fails closed before credential reads/navigation if that composition or an exact owned SDK listener is missing; focused tests prove refusal of fallback/default endpoints.

All seven MAN-136 records retain completed Owner-reported Pass with supporting details waived. The eighteen itemized observation boxes, actual WebKit system-palette requirement and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect decisions are preserved. Original incomplete acceptance tasks remain open and parent/sprint remain **in-progress**. Existing CI/Quality links in the result retain their historical candidate attribution; no hosted rerun, commit, push or publication occurred.


## Approved API and BFF continuation evidence — 2026-10-28

The approved successor now composes 10 applications and 9 ordinary sidecars, including the selected Tenants API and two invocation-only BFFs. Deny-by-default six-GET caller policies, private paths/scopes, owned SDK endpoint checks, Debug/source build edges, revision/patch guards and bounded live probes are implemented. Existing OIDC/JWT/domain enforcement and the original human bearer relay remain in place.

Qualification remains **in-progress**. Stable detached verification at canonical root `5f665c4d38afb2255a7dde4620330e09824a40a1` plus the story patch produced clean AppHost/Shell Debug builds, **55/55** host tests, **186 Node + 54 Python** helper checks and TypeScript exit **0**. Two stable rehearsals lost their uniquely owned identity container in maintenance; exact cleanup completed. PID/watch/kernel/cgroup inspection does not establish the monitor-loss cause, and no current full runtime pass is claimed.

A separate owned stateless transport probe confirms that the actual strict API policy returns **403 even for both approved GET callers** on the plaintext Dapr plane; Dapr records missing SPIFFE identity and applies global deny. Consuming the selected canonical Platform mTLS helper requires a new permitted source/dependency surface plus Builds compatibility assessment, beyond the current prohibition on dependency/pin changes. No helper was copied, nested source initialized or policy weakened. Current full navigation, Admin/status/membership/bootstrap diagnosis and final rejection/Epic 9 live acceptance remain incomplete. The [owning result](../../../archive-v6/build-records/13-6-accessibility-result.md) contains exact inputs, all retained attempts, commands/counts, transport report and concrete amendment proposal.

The original baseline `5688c3eba98567133285b0f51843d9daa8f24f0b`, historical CI links/results, seven completed Owner-reported manual Pass records and waiver remain unchanged. Story/Epic and independent decision gates remain in-progress/open as previously recorded.


## Canonical mTLS full topology proof — 2026-10-28

Root `c49412ed567ac47e10a1cceec100d2c41505cf45` plus the guarded story patch passed the observed disposable full rehearsal: 10 Healthy applications / 9 native sidecars; real canonical mTLS positive/negative boundaries; pristine maintenance activation/readback; actual delegated-human bootstrap 202→Completed with fresh version-consistent membership; authenticated combined UI/Tenants/Admin navigation **3/3**; four unchanged rejection routes **401**; unchanged Epic 9 live proof **1/1** and its artifact validation. Exact owned containers/native consumers/private credentials were cleaned. Epic 9 remains explicitly dirty-candidate development evidence, not final release acceptance.

The [owning result](../../../archive-v6/build-records/13-6-accessibility-result.md) and [full-topology spec](../../../archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md) record exact source manifests, retained failed attempts, commands/counts and bootstrap handles. Evidence is `/tmp/story13-6-isolated-readiness-c2tg0uhi/`; focused logs/manifests are `/tmp/fc-mtls-final-gad9h52g/`. AppHost/Shell builds are warning/error free; 56 host, 186 Node + 71 Python, 109 dependency and 4 mode checks pass, with TypeScript exit 0 and reconciled governance contract 1/1.

Status remains **in-progress**. Strict source provenance still refuses seven unknown identities in canonical Platform's raw 17 nested mappings. The [unapplied consumer/projection contract proposal](../../../archive-v6/build-records/13-6-canonical-platform-provenance-amendment.md) keeps all raw edges, global refusal/delayed policy and no nested/source acquisition/execution; no broad trust or projection authorization was added. Selected81ab Localization/Collections.Immutable10.0.14 versus policy 10.0.13 remains separate and unchanged. The suppression census 46→47 reconciliation is post-proof metadata only, with existing external 5af source/approvals preserved.

Original baseline5688, seven Owner-reported manual Pass records/waiver and all historical/frozen evidence and independent WebKit/OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates remain untouched. No independent Build review, parent/sprint completion or publication is claimed.


The prepared [combined bounded governance proposal](../../../archive-v6/build-records/13-6-canonical-platform-provenance-amendment.md) also explicitly proposes, without applying, only the FrontComposer semantic expectations for `Microsoft.Extensions.Localization` and `System.Collections.Immutable` at `profiles.frontcomposer-catalog-v1.selected_catalog_required_packages`: **10.0.13→10.0.14**, matching already-selected Builds 81ab. This is separate from source-projection evidence, changes no actual package/catalog/SDK/Gitlink or other baseline, and remains subject to AD-12 delayed activation and agreement among collection/consumer validation/policy activation. Both current expectations remain 10.0.13; no gate is silently bypassed.


## Approved provenance implementation verified — 2026-10-28

The exact user-approved source-consumer/GOV-1 amendment and two policy expectations are implemented; see the [owning full-topology spec](../../../archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md), [result](../../../archive-v6/build-records/13-6-accessibility-result.md) and [approved amendment](../../../archive-v6/build-records/13-6-canonical-platform-provenance-amendment.md). Dependency engine 126/126, handoff 11/11 and release-evidence 15/15 checks pass, including automatic `.user`/`.rsp` consumption refusal. Real committed Platform seals, all 69 raw edges/all 17 Platform mappings, retained nested Builds catalog evidence, root 81ab source and the current working configuration/14 expectations are verified separately from active-policy acceptance. Strict c494 committed/active-base refusals remain expected delayed-activation diagnostics; no dirty candidate self-authorizes and no actual-root commit/release is created.

The successful c2tg0uhi full runtime is unchanged and was not repeated. Its nine dependency revisions and 33/34 listed files byte-match main; `HexalithTenantsSample.cs` has pre-existing main CRLF versus committed/stable LF bytes with equal normalized content and clean Git diff; main bytes remain preserved. Original baseline 5688, external work, historical failures/manual/waiver records and independent acceptance gates remain intact. Parent-managed task/matrix/diff audit and independent Build review remain pending; status remains in-progress.


## Verification guard refinement after parent audit — 2026-10-28

The parent found a concrete identity gap after the successful runtime: the old runner hashed tracked diffs and explicit host/helper inputs but missed other nonignored untracked root source/configuration and ignored automatic MSBuild inputs. A real-Git fixture retained six pre-fix failures for an added Shell `.cs`/configuration and ignored `.csproj.user`/`.rsp`. The minimal guard now hashes relevant nonignored untracked root inputs, tracks automatic `.user`/`.rsp` diffs and refuses ignored automatic project/response configuration in the root and selected source repositories. Git bounds input enumeration and excludes generated/cache trees and nested reference checkouts. Refusal occurs before configuration and AppHost startup; a fresh identity recheck also runs immediately before the first owned start. Default gateway behavior is preserved.

The refined Python suite passes **73/73**, covering untracked add/edit/remove drift, ignored automatic inputs in root/selected source, startup ordering and ignored build/scratch exclusions. Evidence: `/tmp/fc-mtls-final-gad9h52g/runner-untracked-inputs-before-fix.log`, `runner-untracked-inputs-after-fix.log` and `python-tests-refined-input-guard.log`. Read-only `source_inputs` plus stability recheck accepts the actual stable candidate: `refined-runner-source-inputs.json`, `refined-runner-input-attribution.json` and reproducible `verify-refined-runner-inputs.py` under that same evidence root. No current-runner full runtime pass is claimed.

The original c2tg0uhi manifest and its full success remain tied to runner SHA-256 `12d57e83bb7cf59e7dfa37cfd8fed2193f719cc83ec27227967d35fcf34a40ad`; the refined runner is `9802261acdc6f89d8f57ba1d467d033fad4aa4f5cd7a69172351b99213f5b1bb`. All nine source revisions, native daprd and **27 listed product inputs** are unchanged; **33/34 listed files match the stable proof**, with only the runner changed. In main, **32/34** are byte-identical because the pre-existing Sample CRLF/LF exception also remains preserved and normalized-equal. The refined untracked map contains three existing source/configuration entries, each already explicitly hashed in the old manifest. Approved governance/guard/test changes alter the working-patch digest; they do not change AppHost/service code or binaries. The parent explicitly accepted focused/read-only verification for this identity/refusal-only correction and directed no new full rehearsal. Historical helper/runtime results retain their original attribution; the new guard has separate evidence. Parent audit/task/matrix and independent Build review remain pending.


## Root evidence authentication refinement after parent audit — 2026-10-28

The parent identified a concrete new-primitive boundary: rehashed supplied depth-one rows could omit the Platform selection or disagree with actual root gitlinks/mappings, and root Builds catalog evidence was not independently authenticated. Validation now recomputes supplied root direct rows from actual committed root `.gitmodules`/gitlinks **before any selected-owner/skip path**, and verifies raw root Builds catalog bytes/digest/null marker alongside the existing nested metadata checks. A legitimate authenticated older root without Platform still receives no projection authority. These changes affect governance inspection only; AppHost/service/runtime code and binaries remain unchanged.

The final engine suite passes **128/128**, including structurally valid rehashed omitted-owner, actual-root-target/mapping and root-catalog forgeries through affected-build validation with no materialization/execution, plus a legitimate older-root case. Final consumer reruns pass handoff **11/11** and release-evidence **15/15**. Logs: `/tmp/fc-mtls-final-gad9h52g/governance-full-tests-root-evidence.log`, `governance-handoff-consumers-root-evidence.log`, `governance-release-consumers-root-evidence.log`. The pre-fix attempts/fixture failures remain retained, without relabelling retries as an original clean pass. Real-object component diagnostics are refreshed in `governance-actual-object-diagnostics.json` and `governance-actual-object-diagnostics-root-evidence.log`: full raw 69/all 17 and both root 81ab/nested 51 catalog evidence remain intact; current working seals/14 expectations pass their diagnostic components. Strict committed c494/old-active-base refusals retain their previously documented expected AD-12 limitations; no actual-root commit or candidate self-authorization is created.

The refined identity/refusal guard separately retains Python **73/73** and read-only actual-candidate acceptance. c2tg0uhi remains the earlier runner's successful development runtime proof, not a new-runner full-pass claim. No full runtime was repeated. Guarded copyback, exact hashes and refreshed review patches are external evidence under `/tmp/fc-mtls-final-gad9h52g/`; parent task/matrix audit, independent Build review and independent release/manual gates remain the parent's responsibility.


## Bounded full-topology Build review completed — 2026-10-28

The [bounded implementation spec](../../../archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md#independent-build-review-and-final-parent-verification--2026-10-28) now records completed parent audit, all three independent review layers, all 16 verdicts, seven resolved patch entries, three pre-existing deferred follow-ups and passing final parent checks. The [owning result](../../../archive-v6/build-records/13-6-accessibility-result.md#independent-build-review-and-final-parent-verification--2026-10-28) preserves the exact original full runtime attribution and the expanded working-consumer seal/AD-12 activation limits. No parent acceptance/task/status transition is made here: Story 13.6/Epic 13/sprint remain in-progress; seven Owner-reported manual Pass records/waiver and WebKit/OI-16/G-4/FLUENT-APP-1/UX/Product/Architect decisions retain their independent status. No commit, push, publication or current hosted CI result is claimed.


## Current committed-source acceptance audit — 2026-10-28

The full spec and both frontmatter context files were loaded. All specified production/test amendments are already present at initially clean root `29f865e9a663d05179e0f23cb5f87f0feec858b3`. This continuation changes only this spec and the [current accessibility result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-acceptance-audit--2026-10-28), which now leads with exact current checks, an AE-01–AE-09/surface inventory, inherited evidence limits and the concrete first current dependency blocker. Original baseline/frozen text, unfinished acceptance checkboxes, seven completed Owner-reported Pass records/waiver and eighteen unreported itemized observation boxes are preserved.

Fresh Linux verification passes **108/108** three-engine scanner/measurement cases, **29/29** Node evidence cases and TypeScript (exit **0**); zero failed/skipped/flaky browser cases and zero retries. These synthetic checks start no application runtime and do not replace complete operator/visual/native-zoom/.NET/full-topology/hosted gates. Exact commands and external raw logs/reports are in the result and `/tmp/fc-story13-6-current-20261028-MkfxR8/`. No new evidence packet, manifest or runtime-identity record is committed. `python3 eng/validate-story-artifacts.py` and `git diff --check` pass after reconciliation; original checkbox lines/frozen text and CRLF are unchanged.

Actual committed-object validation of `29f865e9` exits **1** on Parties `9239c531f3b0cbb4a998c419e537463b597ff14b:Directory.Packages.props:19`: its local Contracts.UI `PackageVersion` violates catalog inheritance. Parties-selected Builds `abc0e1be8069d1c7a567515a13bb015adc407536` sets the family to 4.7.1 but omits that package; root 81ab omits it too. The smallest read-only proposal adds the entry to the owning catalog, then removes the Parties shim through an immutable successor before root graph/standalone revalidation. Deleting only the shim would leave NuGet consumers without a central version. This dependency amendment is unapplied and unapproved; revisions/policy remain unchanged, and no all-errors-exhausted claim is made. Separately, c494→29f push-transition validation exits **1** because its earlier base policy refuses the Agents identity. Candidate-policy object validation and previous-base activation remain distinct; neither is reported green.

Earlier full browser/native/hosted/runtime outcomes retain their exact original source attribution, including the original-runner c2tg0uhi development proof. Actual WebKit system-palette paint, current strict dependency qualification and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect decisions remain open. Story/sprint remain **in-progress** and all original unfinished acceptance tasks remain unchecked. No new production correction, dependency selection, policy change, baseline update, commit, push or publication occurred.

## Parties catalog inheritance correction — 2026-10-28

The approved bounded correction is implemented locally: Builds `94d38129932f750a46adb7a0f6bb0b25b3415b23` descends directly from Parties-selected `abc0e1be8069d1c7a567515a13bb015adc407536` and adds only the Contracts.UI family row. Parties `c4fae6120af10b9f139b2e0a564988ff331aebd4` removes the exact shim and advances its nested Builds selector as committed metadata. Root `c3f217ee7216f998875b23a4d6b8175280e8a86a` changes only Parties selection and its necessary root selector seal. Root Builds stays `81ab049208678bd6616828824729c0ddac02f7d1`; every pre-existing catalog version, SDK, other root selection, product source and Platform inventory/trust boundary is preserved.

Fresh verification passes: exact isolated Parties standalone Release/NuGet restore/build (zero warnings/errors), all three Contracts.UI consumers at unchanged 4.7.1, current committed graph (eight selectors / 69 raw edges / all 17 Platform edges), engine **130/130**, handoff **11/11**, release consumers **15/15**, dependency modes **13/13**, final Debug AppHost/Shell builds (zero warnings/errors), AppHost tests **56/56** and infrastructure governance **20/20**, with no test skips. The first missing-Tooling-assets build, subsequent file-sharing failure, initial Shell assembly-version warnings and old-base selector-seal refusal are retained with exact argv/cwd/exits in `/tmp/fc-story13-6-catalog-implementation-ipz1i_kv/results.jsonl` and its logs. Focused restores and serialized builds resolved the environmental checks without changing source, configuration or versions.

The [bounded catalog spec](../../../archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md) holds full revisions, commands, seals and limits. The parent still owns independent audit/review and the later activation record/committed-base transition; candidate policy has not been substituted for old event-base authority. No new full topology or hosted proof was run, and historical runtime evidence remains tied to its original inputs. Existing frozen acceptance/baseline, Owner-reported manual Pass records/waiver, historical failures and unperformed accessibility/platform/owner/release gates remain intact. Parent Story 13.6 remains **in-progress**.

Additional owning integration check: the Builds central catalog (308 entries), authoritative catalog (50 identities/three shared versions), consumer authority (22 projects) and exception alignment (16 exceptions) pass. The deterministic package audit **fails with two preserved errors**: catalogSha256 mismatch and missing Contracts.UI audit evidence. Its normal revision-bound family audit refresh remains a required separately reviewed correction; no audit generation/feed discovery or extra metadata successor was applied. The functional results above stand, while current owner integration readiness, final activation and bounded acceptance remain open. Exact output: `/tmp/fc-story13-6-catalog-implementation-ipz1i_kv/builds-version-audit.log`.

## Derived audit metadata closure — 2026-10-28

The initial stale-audit checkpoint above is resolved through the documented FrontComposer-only incremental refresh: **307 existing selected versions, 302 unrelated package rows and 150 unrelated family decisions remain identical**. Final local selections are Builds `326af3d248974b5f3849ff667e97a5d61e3e3f30`, Parties `492a8cc1417c625cdfb7fd4c946686ef88adab9d`, and root `6a41a075e1f0512b8acaa80368974b92c4bbe1c3`. The derived commits contain audit metadata, the dependent nested/root selectors and necessary selector seal only; root Builds 81ab, raw catalog bytes, all actual versions/SDKs/product source and Platform source/inventory/trust stay unchanged. All full messages passed owning pinned commitlint before use.

All final real Builds owner validators pass (catalog 308; authoritative 50 identities/three family versions; Builds-self consumers 22; exceptions 16; audit 308 packages/151 families/one source). The documented audit generator/validator fixtures pass **115/115** and **103/103**; none remain pending. Final exact-root graph validation passes **eight selectors / 69 raw edges / 17 unchanged Platform edges**. Final exact Parties standalone Release/NuGet restore/build passes with zero warnings/errors, and all three UI consumers resolve unchanged Contracts.UI **4.7.1**. Infrastructure governance passes **20/20** against the final committed root. The earlier engine/source-mode/AppHost/Debug results remain attributed to their earlier functional selection; unchanged source/effective versions justify reuse without claiming a new full runtime or hosted execution.

The separately requested generic **Parties** authority check retains a pre-existing limit: its tracked wrapper overrides `HexalithEventStoreVersion` at the unchanged user-selected 3.128.3. The first external-catalog import-path refusal and the corrected single-override refusal are both retained. No extra source edit, policy relaxation, full Parties authority/CI acceptance, new topology, push or publication is claimed. The root amendment still correctly refuses an intermediate old-base transition; the parent owns the later activation record and committed-base transition before formal review. Full exact argv/revisions/limits are in the [bounded catalog spec](../../../archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md) and external scratch `/tmp/fc-story13-6-catalog-implementation-ipz1i_kv`. Parent Story 13.6 remains **in-progress**, preserving original acceptance, manual waiver, historical failures and independent accessibility/platform/owner/release gates.


## Local catalog activation verified — 2026-10-28

The parent independently audited the full catalog/audit/Parties/root diff and verified the approved scope. Exact activation `71c5ac33d3e75e2bfa688d22149dafb34db85497` descends from amended base `6a41a075e1f0512b8acaa80368974b92c4bbe1c3`. Current-object graph validation and the actual committed-base push model both pass with **69 edges / eight selectors**, zero selector changes and no candidate-policy substitution. Fresh parent projection tests **20/20** and AppHost/infrastructure tests **76/76** pass without skips. The final selected Parties standalone and Builds owner checks retain their exact previously recorded inputs; no full runtime or hosted proof was repeated.

Independent formal review is next for the [bounded correction](../../../archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md). The separate pre-existing Parties EventStore override refusal, WebKit system paint and independent owner/UX/release gates remain open. Primary Story 13.6/sprint remain **in-progress**; original frozen acceptance, baseline, manual reports/waiver and historical failures are preserved. Local tracking origin/main was observed at c3f217ee during audit; this workflow did not push or query hosted CI.


## Independent catalog review: fallback amendment pending — 2026-10-28

All three independent review layers completed. The package fallback with uninitialized nested Builds still reads sibling root Builds 81ab and reproduces NU1010 for UI/AdminPortal/ConsumerPortal; the isolated selected-catalog proof does not cover that path. The [bounded correction](../../../archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md) remains in-review, with every finding dispositioned and an unapplied root-catalog extension prepared. The owner question is pending because the captured frozen scope keeps root Builds 81ab. Existing passing proofs retain their exact inputs; the regression is not deferred or reported as fixed. Primary Story 13.6/sprint remain in-progress, preserving original acceptance, manual waiver and independent platform/owner gates.


## Current source verification and pending fallback amendment — 2026-10-29

The full 1,291-line primary spec and both frontmatter context files were loaded before work. All specified accessibility production/test corrections are present at root `cde40df71ebcef6c6c74c25a5a5644bebef3fc17`; this continuation changes only this spec and the [leading current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-source-verification-and-pending-catalog-amendment--2026-10-29), alongside independently regenerated epic context. No new product correction is specified or applied. Original baseline/frozen intent, acceptance checkboxes, historical evidence and manual waiver are preserved.

Fresh Linux verification passes **108/108** scanner/measurement cases across Chromium/Firefox/WebKit, **29/29** Node evidence tests and TypeScript exit **0**; browser failed/skipped/flaky counts and retries are all zero. Exact current-object validation passes **69 raw edges / eight selectors / all 17 Platform mappings**, and the actual committed-base push model `0b469e03c5ae81cf6756f7cd8f2f78df7074514c` → `cde40df71ebcef6c6c74c25a5a5644bebef3fc17` passes with zero graph changes and no candidate-policy substitution. Exact commands, cwd/exits and external logs are in the current result and `/tmp/fc-story13-6-current-20261029-95mkw08q/results.jsonl`. These bounded checks start no application runtime and supply no new complete operator/visual/native-zoom/.NET/full-topology/hosted result.

E1 is reproduced on the actual current Parties sibling fallback: standalone Release/NuGet restore exits **1** with **three NU1010 errors** for UI/AdminPortal/ConsumerPortal. Substituting only the existing catalog import property with a proposed scratch catalog makes the same restore exit **0** in separate external artifacts. A replacement reviewable proposal at `/tmp/fc-story13-6-current-20261029-95mkw08q/root-catalog-proposal/{builds-root-catalog.patch,README.txt}` adds exactly one Contracts.UI row at unchanged family **4.7.1** and three owner-contract lines. Existing catalog bytes/versions/BOM/CRLF are preserved. The proposed authoritative-package guard passes **51 identities / four shared versions** and both missing-UI and wrong-family controls fail as expected. The prior scratch path was unavailable; original historical evidence remains unchanged.

The parent has requested the required Owner amendment of the bounded spec's frozen keep-root-Builds-81ab constraint. The concrete catalog/guard, normal FrontComposer-only audit refresh, necessary local selector/projection/seal/activation changes remain **unapplied pending that decision**; the proposed restore pass does not qualify the current fallback. No dependency/policy edit, commit, push or publication is made here.

All seven MAN-136 reports retain completed Owner-reported Pass with supporting details waived; eighteen detailed boxes remain unreported itemized observations. Actual WebKit system-palette paint and opt-in UX review or authorized skip remain unresolved. OI-16/G-4/FLUENT-APP-1/Product/Architect decisions keep their independent status and no approval is inferred. The original matrix/result/Evidence tasks and Story/sprint **in-progress** status remain unchanged. Historical browser/native/hosted/full-topology outcomes retain their exact earlier candidates. No committed packet, manifest, replay lane or runtime-identity record is added.

Final `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. Byte/checkbox checks preserve the full original spec prefix, frozen intent, every original task/observation line, all historical result bytes and CRLF; tracked implementation/test/dependency/policy inputs have no delta from the current root.


## Approved root catalog repair and local activation - 2026-10-29

The Owner approved the exact root-catalog/guard, normal audit, local pin/seal and activation amendment. [The bounded implementation](../../../archive-v6/build-records/spec-13-6-repair-root-catalog-fallback.md) now selects Builds `81225bcb` through root `f54ce542db8675d685c50408b390158152283106`; actual local record `e04652d7f3fef2d3c2c6a77504a73b0c2f363a6e` validates against committed base `f54ce542`. Both isolated standalone Release/NuGet restore/build paths pass with zero warnings/errors and all three direct Contracts.UI consumers at unchanged 4.7.1. Owner validators / 297 fixtures, 169 Python checks, 76 host/governance tests and clean Debug Shell/serialized AppHost builds pass. Parent independently audited exact owning/root scope, preserved versions/family evidence, raw inventory/trust and actual selector/configuration seals. All three independent review layers completed; documentation patches and nonblocking follow-up dispositions are recorded; the earlier old-base refusal is retained and no new hosted/runtime/release qualification is inferred.

The [leading current result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-root-catalog-repair-and-local-activation---2026-10-29) supersedes earlier pending-amendment diagnoses. A fresh 3-engine capability probe confirms that Linux WebKit still does not replace authored colors despite reporting forced-colors active; actual system-palette proof and opt-in UX review/authorized skip remain unresolved. Seven completed Owner-reported manual Pass records/waiver, all eighteen itemized observation boxes, frozen intent/baseline and original acceptance checkboxes are preserved. Primary Story 13.6 and sprint remain in-progress, with independent owner decisions unchanged. No push or publication occurred.


## Bounded catalog review closure - 2026-10-29

The [bounded repair](../../../archive-v6/build-records/spec-13-6-repair-root-catalog-fallback.md#final-independent-review-and-disposition---2026-10-29) and earlier supporting correction are done after independent review and documented low-finding dispositions. The dependency fallback and guard are resolved; two agent-context improvements and two pre-existing supporting-review follow-ups are recorded without broadening this repair. Primary Story13.6/sprint remain in-progress for remaining accessibility evidence and the opt-in UX gate/authorized skip. All original acceptance checkboxes, frozen baseline/intent and manual Pass/waiver records remain preserved. Local implementation and actual later-base activation evidence do not imply hosted, publication or independent owner acceptance.


## Current committed-source focused verification — 2026-11-02

The full spec and both frontmatter context files were loaded before this continuation. At clean root `9cb085b926f45b5d494c67e3f57be48aa2644bcc`, the existing production/test implementation requires no new correction from the focused checks. `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs` passes **29/29** and `npm --prefix tests/e2e run typecheck` exits **0**. The exact three-engine synthetic scanner/measurement command and output paths are in the [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-focused-verification--2026-11-02); it passes **108/108**, 36 per engine, with zero failures/skips/flaky cases and zero retries. The first attempt remains recorded separately: **74 passed / 34 launch failures** from a missing Chromium headless-shell revision in the local cache. Installing the existing Playwright package's browser binaries succeeds without changing repository dependencies, and the passing rerun follows.

These tests start no application runtime and do not renew the earlier complete operator, visual, native-zoom, .NET, topology or hosted evidence. Seven MAN-136 reports retain completed Owner-reported Pass with supporting details waived; eighteen itemized observation boxes remain unreported. Actual WebKit system-palette paint, opt-in UX review or authorized skip, and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. Original frozen intent, baseline, acceptance checkboxes and Story/sprint **in-progress** status are preserved. No production/test/dependency/policy change, commit, push or publication is made here.

The owned Release Counter Test host rebuild passes with zero warnings/errors. A bounded full Chromium story selection then runs **129 passed / 2 interrupted / 224 not run** before deliberate interruption (exit **130**); no complete-run or validator pass is inferred. The configured output and exact argv are retained in the [current result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-focused-verification--2026-11-02). Playwright stops its owned Test host and port 5070 is closed. Earlier full browser and hosted evidence remains tied to its original candidate.

## Complete current-source browser continuation — 2026-11-02

The complete configured selection now passes at root `9cb085b926f45b5d494c67e3f57be48aa2644bcc` with the tracked `tests/e2e/package-lock.json` Playwright **1.64.1** toolchain: **1,061 passed / 0 failed / 4 named skips / 0 flaky**, zero retries, over Chromium, Firefox and WebKit. Each engine has 116 state files and a passing artifact validator; all 18 Linux visual comparisons pass with approved image bytes and thresholds unchanged. The [owning result](../../../archive-v6/build-records/13-6-accessibility-result.md#complete-current-source-browser-verification--2026-11-02) records exact command inputs, per-engine counts, run IDs, external reports and sizes, the clean Release Counter host build, Node **29/29**, TypeScript exit **0** and closed Test-host port.

An initial complete run used stale local Playwright **1.63.0** despite the tracked lockfile's **1.64.1** selection. Its WebKit six visual mismatches (40/49 pixels each) and validator refusal are retained as diagnostic history; `npm ci` and the corresponding browser installation restore the configured runner, and those failures do not reproduce. The earlier interrupted Chromium attempt remains separate. No source, dependency declaration, policy or snapshot was changed. Actual WebKit system-palette paint stays open independently of the two unrelated WebKit skips. At the time of this browser continuation, the user kept the optional UX review **pending**; the later approved gate below supersedes that pending state. Seven Owner-reported MAN-136 Pass records and waiver, eighteen unreported itemized boxes, original frozen text/acceptance checkboxes and Story/sprint **in-progress** status remain unchanged. Full-topology, hosted and independent owner gates retain their own attribution.

## Approved opt-in UX reviewer gate — 2026-11-02

The user approved running the Story 13.6 opt-in UX review and selected the requirements rubric, accessibility, and Fluent UI/visual lenses. At clean root `99740e0fd88b4b96e02467a5fd981480ed821f0b`, product/test inputs are unchanged from the complete browser source `9cb085b926f45b5d494c67e3f57be48aa2644bcc`. The three current Playwright JSON reports corroborate **1,061 passed / zero failed / four named skips / zero flaky**; the four skips are unrelated to WebKit's executed, media-only forced-color checks.

The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-opt-in-ux-reviewer-gate--2026-11-02) records the three reviewer counts, eight deduplicated findings and individual dispositions. No Critical finding or new product failure was demonstrated. Three High findings remain open: actual WebKit system-palette paint, complete actual-zoom journey mapping on the current candidate, and the mismatch between the unchanged manual acceptance row and the Owner's supporting-details waiver. The seven completed Owner-reported manual Pass records and waiver are preserved; no itemized observations are fabricated or requested again. The reconciliation-outline meaning, current-candidate CI link and previously deferred zero-field WebKit pointer path retain Medium dispositions. The WebKit skip-attribution error in the current result is corrected without changing counts or tests.

This review satisfies the **run** side of the opt-in reviewer-gate requirement and records every Critical/High disposition; open dispositions do not establish AE-01–AE-09 acceptance. The original unchecked matrix/result/Evidence tasks and frozen intent remain unchanged. The paired UX spine remains `draft`; independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions and Story/sprint **in-progress** status remain open. No source, test, dependency, policy, snapshot or gitlink changed; no commit, push, publication or hosted run was made.

## Zero-field pointer-focus correction — 2026-11-02

The full primary spec and both frontmatter context files were loaded. On committed base `bdb4d0cea24cc58b44f1a61f384620def007f986`, the deferred R8-B1 branch was reproduced with a real WebKit pointer click whose default mousedown focus move was suppressed: feedback appeared, but both light and dark cases retained focus away from the visible trigger (**2/2 failed**). An ordinary WebKit click passed **2/2** because that environment moved focus before the click handler. The new regression verifies its nonfocusing-click precondition and does not claim physical Safari testing.

The generated form now takes an optional visible attempted-control ID; the zero-field renderer passes its trigger. The scope-unavailable branch focuses that trigger once, while ordinary forms retain the submit fallback and existing in-form focus behavior. Three generator text approvals, the emitter ordering assertion, the bUnit focus assertion and the browser regression were updated. Current source identity is base `bdb4d0cea24cc58b44f1a61f384620def007f986` plus tracked `src tests` patch SHA-256 `375a6150e13c92540603297268074747f2d3e6bf462fde30974962de0cea63a2`. No frozen intent, original checkbox, approved PNG, dependency, policy or manual record changed.

Final checks: SourceTools and Shell Debug builds and Counter Test-host Release build pass with zero warnings/errors; emitter classes **103/103**, zero-field bUnit **21/21**, TypeScript exit **0**, focused three-engine pointer/keyboard **12/12**, and all generated zero-field browser cases **78/78**, with zero failures/skips/flaky cases or retries. The WebKit red **0/2** and an intermediate stale emitter assertion **102/103** remain separate historical attempts. Exact commands and external report roots are in the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#zero-field-pointer-focus-correction--2026-11-02). The Test host stopped and port 5070 is closed.

The 2026-11-02 complete **1,061-pass / four-skip** browser result is tied to earlier source and was not repeated on this patch. Actual WebKit system-palette paint, full current-candidate native-zoom operation mapping, the unchanged manual criterion versus Owner waiver, current-candidate hosted qualification and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. The seven Owner-reported MAN-136 Pass records and supporting-details waiver remain completed; eighteen itemized boxes remain unreported. Original matrix/result/Evidence tasks and Story/sprint remain **in-progress**.

## Current-patch complete browser verification — 2026-11-02

Against committed root `bdb4d0cea24cc58b44f1a61f384620def007f986` plus `src tests` patch SHA-256 `375a6150e13c92540603297268074747f2d3e6bf462fde30974962de0cea63a2`, the complete three-file Story 13.6 accessibility browser selection passed with the configured artifact reporters: Chromium **357/357**, Firefox **355 passed / two named skips**, WebKit **355 passed / two named skips**. Each engine's `node scripts/validate-a11y-artifacts.mjs` exited **0**; all JSON reports record zero unexpected/flaky outcomes and the command used `--retries=0`. Aggregate **1,067 passed / four named skips / zero failures**, 1,071 total. The exact commands, run IDs, skip names and local report roots are in the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-patch-complete-browser-verification--2026-11-02). A preceding Chromium-only diagnostic passed 357 cases but its validator failed because an explicit dot reporter suppressed the required artifacts; it is kept separate from the passing evidence run. The owned Test host stopped and port 5070 is closed.

This updates current-candidate automated browser/visual attribution after the zero-field focus patch. The original matrix/result/Evidence tasks remain unchecked because complete native zoom operation coverage, actual WebKit system-palette paint and the frozen manual-criterion interpretation remain unresolved. Seven Owner-reported manual Pass records and the supporting-details waiver remain recorded; eighteen itemized boxes remain unreported. Current-candidate hosted qualification and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. Story and sprint status remain **in-progress**.

## Full current-source native zoom map and semantic corrections — 2026-11-02

The full primary spec and both frontmatter context files were loaded before implementation. Current source is committed root `712929978917bd00f644d8a7e20c93c0ff75cb3b` plus tracked `src tests` patch SHA-256 `3ff6fd26e5922ddde7f8e55de1a0596e7b4fc6e971473925a50058213df86dd7`; the browser-affecting `src tests/e2e` patch is `42fbb52cb5e49907f31cae161f7c62e7b6e9fe630e2449c3f6741c4a0f69d6d5`. The [leading accessibility result](../../../archive-v6/build-records/13-6-accessibility-result.md) gives the exact commands, raw local paths, script/result digests, grouping of all 28 native operations and every remaining gate.

The headed Chromium extension probe proves actual 400% browser zoom on the rebuilt Test host: 1280×900 CSS pixels/DPR 1 became 320×225 CSS pixels/DPR 4 with outer width 1280, visual scale 1 and computed CSS zoom 1. All **28/28** current-candidate operation cases pass with and without combined WCAG text spacing. The initial **10/14** current-source native scan exposed unnamed/invalid command-palette listbox markup and unsupported density-radio ARIA attributes. The expanded **25/28** run exposed unsupported `aria-expanded` on Fluent's drawer wrapper and a global target-helper limitation for vertically scrolled background controls while a menu is open. The final implementation names the palette listbox in English/French, keeps its category labels as named groups, provides checked radio semantics, and gives the drawer wrapper a supported group role without adding another button. Active view/theme/account menu targets are measured directly at 24×24 CSS pixels or larger while clipping, overflow and axe checks still run; the base and other active states retain the full target inventory. The final probe is **28/28**, not a human zoom, AT or device observation.

The new 320×225 palette/Settings regression failed **12/12** before correction. With the open-drawer cases added, it passes **18/18** across Chromium, Firefox and WebKit in both spacing modes. Focused Shell bUnit tests pass **33/33** after updating the old roleless-wrapper assertion; the prior **30/33** run remains a diagnostic. Debug Shell and Release Counter builds pass with zero warnings/errors, TypeScript typecheck exits 0, and the story artifact validator and `git diff --check` pass. The complete three-engine configured browser/visual gate passes **1,085 / 1,089**, with four named skips, zero failures/flaky cases/retries; each engine's accessibility artifact validator passes. Existing approved PNGs and thresholds are unchanged.

Actual WebKit system-palette paint, the frozen manual criterion versus the Owner's supporting-details waiver, current-candidate hosted qualification and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. All seven Owner-reported MAN-136 Pass records and the waiver remain completed; eighteen itemized observations remain unreported. Original matrix/result/Evidence acceptance tasks and Story/sprint **in-progress** status remain unchanged. No commit, staging, push or publication is asserted.

## Windows WebKit capability and frozen manual criterion — 2026-11-02

The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#windows-webkit-capability-check-and-manual-criterion-reconciliation) records a native Windows 11 WebKit 27.2 check: Playwright forced-color emulation reported active media without system paint, and actual Windows high-contrast activation also left headed/headless WebKit on authored paint while media stayed false. The Windows OS flags were restored. This is negative capability evidence; actual WebKit system-palette paint remains unproved and AE-07 remains open.

The seven Owner-reported MAN-136 Pass records retain their completed status and 2026-10-27 supporting-details waiver. The frozen criterion separately requires dated observations bound to candidate and versions. Those facts were never supplied for the original checkout, and this continuation changes accessibility semantics after the report's own material-change revalidation trigger. The current-candidate manual criterion therefore remains open pending new human candidate-specific evidence or an explicit Owner amendment to the frozen criterion/revalidation scope. On 2026-11-02 the user explicitly chose to keep this criterion open for new observations rather than approve a narrow amendment for commit `d1236f9e5f21c0a000e1081846a2ea6308a35fd3`. No observation, approval or renewed Pass is inferred; eighteen itemized boxes and the original acceptance checkboxes remain unchanged. Story/sprint remain **in-progress**.

## Exact-candidate hosted CI results — 2026-11-02

The source/test candidate `d1236f9e5f21c0a000e1081846a2ea6308a35fd3` was pushed and its [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41472862527), [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41472861714), [Commitlint](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41472862205), [CodeQL](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41472862153) and [Flaky Test Governance](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41475911648) workflows all completed successfully on that exact head SHA. Quality's eight jobs all succeeded, including Windows accessibility/visual and Linux Chromium/Firefox/WebKit browser regressions with their configured validators. CI's shared build/test and dependency-governance jobs succeeded; two optional jobs were skipped by configuration. Exact run IDs, job conclusions, commands and local JSON hashes are in the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#exact-candidate-hosted-ci-results--2026-11-02).

Hosted success closes the current-source CI evidence gap only. It does not establish actual WebKit system-palette paint, new candidate-specific human observations or independent owner decisions. The user chose to keep the frozen manual criterion open. Original acceptance checkboxes and Story/sprint **in-progress** status remain unchanged. The detailed result/spec additions after `d1236f9e` are documentation-only evidence updates; the hosted product/test bytes are unchanged.

## Accepted WebKit limitation and guided human verification — 2026-11-02

The user explicitly selected the recommended WebKit capability disposition (“1 do recommended”) for candidate `d1236f9e5f21c0a000e1081846a2ea6308a35fd3`. Actual WebKit palette replacement on the recorded unsupported environments is now dispositioned as an accepted capability limitation, not a paint Pass. Actual palette proof on capable Chromium/Firefox environments and all existing WebKit checks remain required. Revalidate on a replacement-capability/platform change or changed forced-color cue. No broader release or independent gate approval is inferred.

The user requested help with the new human observations (“2 I dont know how to do this”) and selected Windows/Firefox/NVDA. The [owning result](../../../archive-v6/build-records/13-6-accessibility-result.md#accepted-webkit-capability-disposition-and-guided-manual-session--2026-11-02) records the decision, Debug Test-host preparation and pending human criterion. A [guided walkthrough](../../../../../docs/accessibility-verification/story-13-6-manual-walkthrough.md) explains the first zero-field listening/focus check, evidence intake and the remaining matrix. No observation was supplied by the setup choice. Historical reports/waiver, primary frozen criteria, incomplete acceptance tasks and Story/sprint **in-progress** status are preserved. The local sample remains running for the guided session.

## Native NVDA palette correction and automated verification — 2026-11-02

The user asked the assistant to execute the NVDA/Firefox session. Native Windows checks exposed missing selected-option speech across FluentTextInput's shadow boundary. The focused correction is implemented and independently reviewed in [its supporting record](../../../archive-v6/build-records/spec-13-6-fix-native-palette-option-announcements.md). The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#agent-run-native-nvda-checks-and-palette-correction--2026-11-02) binds exact source digests, versions, commands, diagnostic failures and reuse limits.

Final corrected-build results: zero-warning Debug builds; 72 focused Shell tests; 21 three-engine browser checks; and one real native NVDA/Firefox palette check producing the selected option exactly once with return focus. The existing live-region owner and visual design are preserved. Source/test review findings are addressed, including delayed/replaced shadow input observation and disposal. Native compatibility fallback is tested separately and does not claim corrected speech on older engines.

These are automated AT observations. Historical Owner reports/waiver, primary frozen criteria and original incomplete acceptance tasks remain unchanged. Human observations and current-patch hosted qualification remain outstanding; primary Story/sprint remain in-progress. Supporting-fix completion does not advance the primary sprint entry.

## User acceptance of the native palette correction — 2026-11-02

The user accepted the tested implementation with **“I accept”**, following the report for commit `9b386d4f0b305c06f2a7b00e949506970fda4ba2`. The [dated acceptance receipt](../../../archive-v6/build-records/13-6-accessibility-result.md#user-acceptance-of-the-native-palette-correction--2026-11-02) binds that statement to the reported automated verification. This supplies user acceptance of the correction. Candidate-specific human observations and hosted CI remain pending; the original frozen criteria, historical manual records/waiver and primary Story/sprint **in-progress** status are retained.

## Failed current-candidate hosted qualification and pending human acceptance — 2026-11-02

The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#failed-current-candidate-hosted-qualification-and-pending-human-acceptance--2026-11-02) binds candidate `9b386d4f0b305c06f2a7b00e949506970fda4ba2` to the recorded corrected-source and regression hashes. It records the final hosted runs on that commit and on HEAD `b547cd80df1dbdb73f6e3538812db38e156f304e`, whose product/test bytes are identical. CI, CodeQL, Commitlint and Flaky Test Governance succeeded on both commits. The candidate's Quality run 41500719150 was cancelled, and HEAD Quality 41502327525 **failed**: its Linux Chromium/Firefox/WebKit browser-regression jobs each fail six palette tests whose `getByRole('searchbox')` locators no longer resolve: `fc-keyboard.js` `sync()` assigns `role="combobox"` when the palette registers, regardless of focus, on the native input where ARIA element reflection exists and otherwise on the `fluent-text-input` host. `page-toolbar.spec.ts:83`'s zero-searchbox assertion now passes vacuously. Neither Quality run qualifies the candidate. The locator correction is a new blocker for a separate follow-up whose commit becomes the next qualification candidate; no test changed here.

The accepted WebKit capability limitation keeps its scope. That its revalidation trigger has not fired, because the correction changes no forced-color cue, is the agent's assessment under the user's recorded trigger, not a new user decision. Per the user's **close as pending** choice, the current-candidate human criterion is recorded **pending** with no new observation. Historical MAN-136 reports, their waiver, the eighteen itemized boxes, the frozen criteria and the original unchecked acceptance tasks are unchanged. The standalone Test host is stopped and starts on request. Remaining: human observations recorded against the commit actually built and served, successful hosted Quality on the locator follow-up commit, the UX-owned reconciliation-outline Medium decision, and the independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions. Story/sprint remain **in-progress**.

## Locator follow-up hosted qualification — 2026-11-03

The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#locator-follow-up-hosted-qualification--2026-11-03) records `25139b7f59e5ae5465d1665825e24c638928ccb2` as the first commit carrying the locator follow-up, and therefore the current qualification candidate. It changes only six palette test locators; product code, samples, root build inputs and gitlinks equal `9b386d4f`. Its Quality run 41526310096 succeeded on all eight jobs on attempt 1, with CI, CodeQL, Commitlint and Flaky Test Governance also successful, which closes current-candidate hosted qualification. WebKit recorded one flaky case outside the palette path (`route-skip-links.spec.ts:196`, passed on retry #2). The documentation-only `bd54321b716f5cd553e930b78f88578367cbeff4` Quality run 41533833435 passed on identical bytes with no flaky case.

This is automated evidence only. `page-toolbar.spec.ts:83` still passes vacuously; its repair and the palette-fix record annotation remain in the deferred-work ledger. Remaining: human observations recorded against the commit actually built and served, the UX-owned reconciliation-outline Medium decision, and the independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions. Historical MAN-136 reports, their waiver, the frozen criteria and the original unchecked acceptance tasks are unchanged. Story/sprint remain **in-progress**.

## Palette absence verification repair — 2026-11-03

The [bounded follow-up](../../../archive-v6/build-records/spec-13-6-repair-palette-absence-verification.md) corrects the deferred toolbar assertion using the stable palette test ID and a real open/close control, and annotates the original palette-fix record with its hosted regression and recovery. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#palette-absence-verification-repair--2026-11-03) binds the exact local test patch and commands: toolbar **21/21**, open-palette assertion control **3/3 engines**, TypeScript exit 0. No product behavior changed. This local test revision needs its own hosted qualification after publication; older green runs retain their original bytes. Human observations, the UX outline decision and independent owner gates remain open; frozen criteria, historical manual reports/waiver, original unchecked tasks and Story/sprint **in-progress** are preserved.

## Current committed-source checks and hosted reconciliation — 2026-11-03

The full primary spec and both frontmatter context files were loaded. All specified production/test corrections are already committed at initially clean root `f842711d67004200e3248b3c42b7d9bcb2146907`, including the palette-absence repair and the independent eager-form route-focus correction/approvals. No additional product correction was demonstrated. Fresh local checks pass: Node evidence **29/29**, TypeScript exit **0**, and the three-engine scanner/measurement selection **108/108**, zero failed/skipped/flaky and zero retries. No application runtime was started. Exact commands, report digest and external raw paths are in the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-checks-and-hosted-reconciliation--2026-11-03).

A read-only inspection of existing hosted runs confirms completed successful [Quality 41559059800](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41559059800), [CI 41559060371](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41559060371), [CodeQL 41559060437](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41559060437), [Commitlint 41559060480](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41559060480) and [Flaky Test Governance 41559854973](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41559854973) on that exact SHA. Quality attempt 1 has all eight jobs successful, including each accessibility/artifact/visual validator. The Linux summaries are Chromium **541 passed / four skipped**, Firefox **520 / 25**, WebKit **520 / 25**. The leading result preserves successful query argv/JSON hashes and the initial unsupported-field query error. No new run, rerun, publication or remote mutation was initiated.

Current-candidate hosted qualification is closed; prior native-zoom, native NVDA, full-topology and manual evidence retain their original source attribution. Current-candidate human observations, the UX reconciliation-outline decision and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. The accepted WebKit limitation keeps its recorded scope/revalidation terms without a paint Pass. Historical MAN-136 Pass records/waiver, eighteen unreported itemized boxes, frozen criteria, original unchecked acceptance tasks and Story/sprint **in-progress** are unchanged. Only this spec and the accessibility result change in this continuation; no production/test/dependency/policy/baseline/gitlink edit, staging, commit or push occurred.

## Delegated native AT and actual-zoom verification — 2026-11-03

The user delegated the available checks to the assistant. Product/test source remains `f842711d67004200e3248b3c42b7d9bcb2146907`; the rebuilt Debug Counter sample has zero warnings/errors. Native Firefox 155.0.1/NVDA 2026.2 checks produced eleven passes/two setup failures, followed by two focused passes after fixture/focus synchronization corrections: thirteen distinct behaviors have passing executions. They cover eleven zero-field failure outcomes, Settings radios and palette option speech/return focus, as automated AT evidence.

Actual 400% zoom measured 1280×900/DPR 1 becoming 320×225/DPR 4, visual scale/CSS zoom 1. The initial complete run was 27/28 due to Activity-tab focus in the spaced toolbar case. Two focused runs passed 1/1 each; the complete confirmation passed 28/28 with focus diagnostics only. The unexplained initial failure and host specimen/disposal diagnostics remain recorded. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#delegated-native-at-and-actual-zoom-verification--2026-11-03) contains exact commands, raw paths, digests and qualification limits. Owned native sessions and the host stopped; port 5070 is closed.

The requested outline comparison recommends a small measured Fluent-stroke contrast correction over declaring the cue decorative; no option was selected and no product change or UX approval occurred. No JAWS/Safari/physical-device or human observation is inferred. Historical reports/waiver, original task boxes, frozen criteria, independent owner gates and Story/sprint **in-progress** are unchanged.

## Informative reconciliation outline correction — 2026-11-03

The user selected “apply recommended”: preserve the reconciliation contour as an informative cue and correct its contrast. The [supporting implementation](../../../archive-v6/build-records/spec-13-6-make-reconciliation-outline-perceptible.md) uses an opaque accessible Fluent stroke and supported system colors, preserving 700ms/static reduced-motion behavior and the stronger keyboard outline. Base is `f842711d67004200e3248b3c42b7d9bcb2146907` plus source/test patch SHA-256 `0536a29c4130ae950f3468ceaed596a0f614bb67910d011f7bff0573ee1d0737`. Corrected old-source probes fail 1.7875:1 light / 1.4269:1 dark. Fixed three-engine browser verification passes 12/12 with authored minima 4.5437:1 light / 7.0463:1 dark and 21:1 supported system paint. Debug build and TypeScript pass. Commands, raw output, review and the changed-cue WebKit capability-revalidation limits are recorded in the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#informative-reconciliation-outline-correction--2026-11-03).

The outline decision and bounded contrast correction do not supply new human or independent approvals. Prior hosted qualification applies to its original source; this patch needs its own hosted qualification. Frozen intent, original incomplete tasks, historical manual reports/waiver and Story/sprint **in-progress** are preserved.


## Remaining owned-border focus geometry — 2026-11-03

The resumed implementation audit identifies an implementable gap in the original unchecked AE-05 task. The completed informative-outline correction explicitly deferred a conservative `focusGeometry` failure: an internal sticky TH border intersects the focused grid's full bounding rectangle but does not intersect its 2px inset focus ring. The previous old/new screenshots establish no new product regression; the outline regression establishes contrast and priority, not generic geometry. Closing this measurement gap is within the original full-focus/occlusion requirement. The later Firefox finding below expands this derived work to GEO4's bounded focus styling correction; frozen intent, thresholds, approved images and human/owner criteria stay unchanged.

Code map: `tests/e2e/helpers/responsive-accessibility.ts`, `focusGeometry` (indicator inventory and competing pseudo/border/shadow paint loop); `tests/e2e/specs/responsive-accessibility.spec.ts`, real-grid reconciliation regression and synthetic focus-paint regressions. Existing full-target obstruction, clipping, transform, shadow and pseudo-paint negatives remain authoritative. Derive a narrow proof for owned interior border paint against the actual focus indicator; unrelated paint must retain the full-target check. Unsupported geometry must continue to require pixel evidence. Do not ignore descendants or sticky elements wholesale.

### Tasks & Acceptance — owned-border proof

- [x] GEO1 — `tests/e2e/helpers/responsive-accessibility.ts`: distinguish a proven contained owned border that misses the actual indicator from paint that can obscure the target or indicator. Preserve all existing failure paths outside the supported proof and avoid new exported/public APIs.
- [x] GEO2 — `tests/e2e/specs/responsive-accessibility.spec.ts`: reproduce the owned sticky-border false positive before correction; add a corresponding valid case and genuine overlapping-ring/unrelated-paint negatives. Restore real-grid geometry verification alongside its existing contrast/priority assertions across both themes and forced-color/reduced-motion combinations where supported.
- [x] GEO3 — run the new regressions and relevant existing focus/occlusion helper and real-surface checks across Chromium, Firefox and WebKit, plus TypeScript and story/whitespace checks. Record exact commands, counts, tested commit plus patch attribution, historical failures and any remaining limitation here and in `../../../archive-v6/build-records/13-6-accessibility-result.md`. Source-owned baselines remain unchanged; raw reports stay external scratch.

Given an owned sticky-header border strictly inside the grid and disjoint from its complete proven focus indicator, when geometry is measured, then it does not falsely certify an obstruction. Given paint intersecting that indicator, unrelated covering paint, unsupported geometry or real clipping, when measured, then the helper continues to reject the invalid proof. Passing focused checks does not supply human observations or independent acceptance and does not retroactively qualify a pre-correction full browser run.

### Firefox ring obstruction discovered during GEO verification

The restored real-grid check demonstrates an actual missing right-hand focus stroke beside the sticky header in Firefox. The screenshot and geometry both show the header reaching the grid edge. The native overlay scrollbar reserves no client gutter in that case, so it supplies no exclusion proof. Preserve the failed attempt and the existing helper rejection. The original AE-05 requirement authorizes correcting this demonstrated production focus defect; the frozen intent is unchanged.

#### Tasks & Acceptance — Firefox focus correction

- [x] GEO4 — `src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css`: correct the generated grid's focus contour so sticky content cannot obscure it, using the existing Fluent focus token and 2px ring. Keep tight row-link focus behavior, 1px informative cue, duration, reduced motion, layout, scrolling, and density contracts. Where required, extend only the supported solid rectangular-outline proof in the existing helper; retain rejection of actual ring overlap and unrelated paint. Rebuild the Debug sample and verify restored real-grid geometry/contrast in both themes and supported media combinations across all three engines, plus affected 320px/short-viewport/text-spacing focus journeys. Do not change approved PNGs or weaken comparison thresholds.


## Owned-border geometry implementation and verification — 2026-11-03

GEO1–GEO4 are implemented on root `fbe01c913cb863abb0fd4a317d370d36fff593b3` plus source/test patch SHA-256 `4e50ecd68e8b45f4f4db9feec43bc62a0331eafd474897d20f6e1efd5db46f0e`. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#owned-border-geometry-and-unobscured-grid-focus--2026-11-03) records exact commands, expanded environments/report hashes, every failed/interrupted attempt and reuse limits. The bounded proof distinguishes a labelled grid's owned interior sticky-header border from actual ring overlap and unrelated paint; unsupported geometry remains fail-closed. Real Firefox ring occlusion required a production correction: retain the 2px Fluent stroke outside the scrollport at zero offset, with stable 2px token clearance funded from existing top padding. Content/normal flow, row density, scroll-padding, informative cue and tight row-link focus remain intact.

Final current-source responsive/specimen results are **807 passed / three named skips**, zero failed/flaky/retries/errors, across Chromium **270**, Firefox **268/two skips** and WebKit **269/one skip**. All **18** approved visual comparisons pass unchanged. The included GEO/real-grid/shared-asset subset passes **42/42**; all 24 theme/media focus records have zero geometry failures, at least **14.5801:1** contrast and no focus-induced layout change. Debug Counter builds are warning/error free, final Fluent conformance passes **39/39**, and TypeScript exits **0**.

Automated actual Chromium zoom passes **32/32** on the same candidate: original 28 operations plus four explicit grid-focus theme/spacing cases. Live reference **1280×900 / DPR1** becomes **320×225 / DPR4**, outer width 1280, visual scale/CSS zoom 1. The first 30/32 attempt retains its two added-case fixture/theme setup failures; current-helper direct imports and the synchronized fixture/shell preconditions are recorded separately. No human observation or renewed native-AT result is inferred.

The pre-correction full Chromium **365/365** plus artifact-validator pass and stopped Firefox **85/two interrupted/278 not run** remain historical, as do all intermediate geometry, stale-pin, TypeScript and visual failures. Final two-file browser verification does not claim a new complete state-artifact-validator/full-.NET/hosted gate. Owned AppHost/Test/native sessions are stopped. Current-candidate human evidence, independent owner decisions and applicable WebKit capability acceptance remain open; historical manual reports/waiver, eighteen itemized boxes, original frozen text/acceptance tasks and Story/sprint **in-progress** are preserved.

Global `python3 eng/validate-story-artifacts.py`, TypeScript and `git diff --check` pass. The additional scoped command `python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-e-verify-responsive-and-assistive-accessibility-plan.md --base fbe01c913cb863abb0fd4a317d370d36fff593b3` exits **1** on historical completed-task headings and paths outside this continuation's delta. The legacy history is preserved; no validator rule is bypassed or weakened. The six current changed paths are listed below; the new GEO tasks use recognized task headings. Exact output remains in `/tmp/fc-story13-6-fbe01c91-mqk1oksn/story-current.log`.

## File List

- `src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css`
- `tests/e2e/helpers/responsive-accessibility.ts`
- `tests/e2e/specs/responsive-accessibility.spec.ts`
- `_bmad-output/initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-e-verify-responsive-and-assistive-accessibility-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/build-records/13-6-accessibility-result.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`


## Current committed-source local browser and native verification — 2026-11-03

The full primary spec and both frontmatter context files were loaded. All specified product/test corrections through GEO1–GEO4 are committed at initially clean root `b105c846c31844441f1cff84b5c187da0eff3546`; no additional product correction was demonstrated. The `src tests` diff from `fbe01c913cb863abb0fd4a317d370d36fff593b3` hashes to final GEO patch `4e50ecd68e8b45f4f4db9feec43bc62a0331eafd474897d20f6e1efd5db46f0e`. Six dependency selections have advanced since that earlier proof. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-local-browser-and-native-verification--2026-11-03) records fresh current-runtime evidence and exact commands/digests/limitations.

The complete local three-spec browser selection passes **1,121 checks / four named skips**, zero failed/flaky/retries/runner errors: Chromium **375**, Firefox **373/two skips**, WebKit **373/two skips**. Every engine has **116 state records** and artifact-validator exit **0**. All **18** visual comparisons pass; all **69** tracked PNG/Verify baselines remain unchanged. The configured individual Debug Shell suite passes **3,899/3,899**, zero failed/skipped/errors/not-run. Its build, including Counter, has zero warnings/errors; Node evidence passes **29/29** and TypeScript exits **0**.

The user requested that the assistant perform available checks. Fresh automated native Chromium zoom passes **32/32**, verifying **1280×900/DPR1 → 320×225/DPR4**, outer width 1280, visual scale/CSS zoom 1, including four direct grid-focus theme/spacing cases. The inspected runner changes only its result path. Native Windows **10.0.26300.0 / Firefox 155.0.1 / NVDA 2026.2** passes **13/13** in one run: eleven outcomes with one generated speech record, retained trigger focus and measured 1.5s idle silence; Settings radio state/return focus; palette selected-option speech exactly once/return focus. Only the prior focused-runner startup/fixture/focus setup corrections are applied to the external runner.

Owned Test/native/FrontComposer AppHost sessions are stopped, port 5070 is closed, and the unrelated Folders AppHost is preserved. The baseline confirms Counter readiness while security is Unhealthy and dependent applications wait. The host retains specimen diagnostics and one startup JS-interop `TaskCanceledException`, without a correlated failed check or clean-log/full-topology claim.

This supplies the missing local post-GEO complete browser/state-artifact and configured individual Shell evidence plus fresh automated native results. Full-solution .NET/SourceTools, hosted Quality and full-topology results retain their prior candidates. Current-candidate human evidence, applicable changed-cue WebKit capability acceptance and independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions remain open. Delegating checks supplies no human observation or waiver. Historical MAN-136 reports/waiver, eighteen itemized boxes, frozen intent/baseline, original unchecked tasks and Story/sprint **in-progress** remain unchanged.

Only this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` change. Final `python3 eng/validate-story-artifacts.py` and `git diff --check` pass. No evidence packet, manifest, runtime-identity record, source/test/dependency/policy/baseline/gitlink edit, staging, commit, push or remote operation is added.

## Agent-generated native NVDA evidence for remaining checklist items — 2026-11-03

Asked which Story 13.6 spec to resume, the user answered "create evidence yourself". This continuation therefore has the assistant generate every remaining observation this workstation can execute, each labelled **automated**. It supplies no human observation, does not amend the frozen intent or the human-evidence acceptance criterion, and checks none of the eighteen itemized boxes. Independent OI-16/G-4/FLUENT-APP-1/Product/Architect decisions and the changed-cue WebKit capability acceptance are decisions, not evidence; they stay open.

Capability inventory: Windows **10.0.26300.0**, NVDA **2026.2** (`C:\Program Files\NVDA`), stock Firefox **155.0.1**, `node.exe` and PowerShell reachable from WSL. The standard JAWS directory is absent; no macOS/VoiceOver or physical tablet/phone is connected. Those pairings cannot be exercised here.

Code map:

- Base runner: `C:\Users\JeromePiquot\AppData\Local\Temp\fc-story13-6-b105-nvda-yq_55n78\native-current.cjs` (SHA-256 `3a9c73dccc83f25f8b8c3ca05be20c9f38fc160df71f356f9376843ddaf8822c`, `geckodriver.exe` beside it). Reuse its pre-existing-NVDA refusal, geckodriver on port 9516, NVDA launch `-c <dir> -f <log> -l 12 --disable-addons`, foreground-checked `keybd_event` keys, `Speaking` record extraction, per-check summary and cleanup. Copy it into a new Windows temp directory; leave earlier directories untouched.
- Host: the exact standalone Counter.Web Test command and environment in the result's [2026-11-03 committed-source section](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-local-browser-and-native-verification--2026-11-03), rebuilt Debug from the current HEAD on port 5070.
- Fixtures: `samples/Counter/Counter.Specimens/AccessibilityScenarioControls.razor` (`fc-ae-rows-two|missing|repeat|delayed`, `fc-ae-scope-tenant|user`, `fc-ae-select-<outcome>`); `FrontComposerTypeSpecimen.razor` with `?announcementFocus=true` (`fc-focus-hide-detail|repeat-result|pending-result|settle-result|show-detail|block-scope`); the `/counter` Batch Increment form with `StubCommandService__ConfirmDelayMs=6500`.
- Expected behavior references: `tests/e2e/specs/accessibility-state-matrix.spec.ts` (zero-field next attempt, missing-item external/lost focus, filter-hidden detail, recovery cancellation after focus/navigation/scope) and `tests/e2e/specs/projection-command-announcements.spec.ts` (single polite lifecycle owner, focus fixture, blocked scope heading).

### Tasks & Acceptance — native evidence

- [x] NAT1 — missing-item sequence: (a) focus a detail control with native keys, complete the missing result: the focused non-live explanation is generated once, with no shared polite duplicate, Clear Filter or AM-22 copy; (b) with focus on a surviving external control: focus is kept and one shared polite explanation is generated; three `fc-ae-rows-repeat` refreshes generate no repeat and keep focus; (c) start `fc-ae-rows-delayed`, then within 500ms move focus with native Tab, and separately change tenant/user scope or navigate to `/home`: after 2s no stale focus move or "not in the current results" speech; the filter-hidden `fc-badge-grid` item focuses Clear filter and generates its hidden description.
- [x] NAT2 — zero-field persistence and accepted command: after one outcome, a 3s idle window plus a scripted unrelated re-render keeps the feedback, generates no repeat and opens no dialog; a new attempt clears the prior feedback; navigating away and back removes it. On `/counter`, native-key Batch Increment submission uses the pending summary and one polite lifecycle owner; "Command confirmed." is generated exactly once with no assertive record.
- [x] NAT3 — direct speech and silent restore: native Enter on navigation links generates the focused route h1 once per navigation; `fc-focus-block-scope` generates the blocked heading; navigating away/back and reloading already-delivered state does not regenerate the earlier outcome/lifecycle text; a distinct new event is then generated once; 10s idle windows on `/counter` and the specimen grid generate no status speech. The live-only EventStore fresh-row lane is cited, not closed.
- [x] NAT4 — common journey and actual Firefox 400% zoom: native Tab traversal (until wrap, at most 120 stops) on `/home`, `/counter` and the scenario specimen. Each stop generates at least one non-empty speech record with no identical duplicate; the focused element's rectangle lies inside the viewport and `elementsFromPoint` at its corners returns it or a descendant; the page has no horizontal overflow. Repeat at actual browser zoom reached with native Ctrl+= presses from a verified 1280 CSS-pixel inner width (require 320±1 inner width, 4× the reference devicePixelRatio and CSS zoom 1), with and without the four spacing overrides, including native-key open/close of palette, settings and drawer. Label these simplified geometry checks; they do not replace the canonical helper.
- [x] NAT5 — record a new leading section in `13-6-accessibility-result.md` and a summary here: tested HEAD, runner path/SHA-256, versions, exact commands, every check result with first failures retained, summary hash and cleanup proof. Add a table mapping each of the eighteen boxes to automated-native, automated-browser-only (cite the existing lane) or not performable here (JAWS, VoiceOver/Safari, physical devices). Boxes stay unchecked; Story/sprint stay **in-progress**.

Rules: a failing native check is evidence. Retain it, run one focused rerun to separate runner from product causes, and record both. Change no product, test, sample, dependency, baseline or CI file; report a reproduced product defect for human direction. NVDA `Speaking` records are "generated speech", never "heard". Stop NVDA, Firefox, geckodriver and the host afterwards; raw logs stay external. Only this spec and the result change; `python3 eng/validate-story-artifacts.py` and `git diff --check` must pass.

Given the delegated run, when NAT1–NAT4 execute on the current HEAD, then every check has a recorded native result with exact attribution, and the box map separates automated-native, browser-only and not-performable coverage. Given any outcome, the eighteen boxes, frozen criteria, owner decisions and Story/sprint **in-progress** stay unchanged, and no human observation is inferred.

### Native evidence results — 2026-11-03

NAT1–NAT3 and NAT5 are complete. NAT4 executed with every result recorded, but it stays unchecked because its stated stop conditions failed on the scenario grids and on palette open; those reproduced findings await human direction. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#agent-generated-native-nvda-evidence--2026-11-03) has exact commands, hashes, per-check observations, diagnostics, cleanup and the eighteen-box map. Tested root `37181beae5f52d8cd98091664355871f4eb64f22`: its `src tests samples` bytes equal `b105c846c31844441f1cff84b5c187da0eff3546`, the Debug Counter rebuild had zero warnings/errors, and the standalone Test host ran on port 5070. Inventory: Windows 10.0.26300.0, NVDA 2026.2, Firefox 155.0.1; JAWS absent; no VoiceOver or physical device.

The runner is `C:\Users\JeromePiquot\AppData\Local\Temp\fc-story13-6-nat-ybWKjtDb\runner-canonical\native-nat.cjs` (SHA-256 `4d040174775d135e697307dafc892691ee88c86e92e3ac658803129c51bb5c8e`), derived from base `3a9c73dc…`. The canonical run passed **26 of 31** checks: NAT1 7/7, NAT2 4/4, NAT3 7/7 and NAT4 8/13. Summary SHA-256: `9d330accdbeba22e90d7ed915b88052e4de7ac7403d29da72ebd80570d408e5e`. Actual Firefox 400% zoom was reached with 16 native Ctrl+= presses: 1280×900 at DPR 1.5 became 320×225 at DPR 6.0, with CSS zoom 1 and visual scale 1. The one focused rerun reproduced all five failures with identical failing stops (2 passed / 5 failed; summary `e2235a53…`). Two runner-development attempts and two setup probes are retained.

Reproduced findings, with no product change made:

- D1: in Firefox at 1280 pixels, both generated grids lay out at Gecko's maximum width (17,895,614 px); only the Id column is visible, and expand-button focus scrolls to empty rows. Chromium lays out the same table at 1160 px. The `th` cells inherit `min-width:max-content; max-width:100%` from `fc-projection.css:186`; that rule is the likely trigger, not a proven cause.
- D2: at actual 400% zoom, and at a 320×225 reflow viewport in Linux Firefox and Chromium, Tab leaves focused badge-grid cells in rows 5–7 clipped or outside the viewport.
- D3: palette open generates its dialog/list/grouping context twice.

Observations: every full load generates "Density set to Compact."; overlay close passes through "Skip to content" before reaching the trigger; Firefox exposes the Home header as a second banner landmark; the drawer dialog has no name; and an unnamed scroll container is a Tab stop at desktop width. Raw output stays in the Windows directory and the session scratchpad.

No human observation is inferred. The eighteen boxes, frozen criteria, owner decisions, historical MAN-136 reports/waiver and original unchecked acceptance tasks are unchanged, and Story/sprint remain **in-progress**. Only this spec and the result changed: no product, test, sample, dependency, baseline, CI or gitlink file was touched, and nothing was staged, committed or pushed.

## Firefox generated-grid layout correction (D1) — 2026-11-04

**User decision (2026-11-04):** correct D1 now and defer the rest. D2, D3 and O1 have separate entries in `../../../deferred-work.md`, and O2–O5 have one entry there for triage. This narrows NAT4's acceptance (not the frozen intent). NAT4 is complete when its D1-attributed failures are corrected and pass natively, and every remaining NAT4 failure is attributed to a deferred finding.

**Evidence.** On HEAD `37181beae5f52d8cd98091664355871f4eb64f22`, Linux Playwright Firefox at 1280×900 measures both generated `table.fc-projection-grid` elements on the scenario specimen at **17,895,614 px** wide; Chromium measures **1,160 px**. The Firefox capture shows only the Id column. The production generator emits the class on every generated grid: on the host (`RazorEmitter.cs` `GridHostClass`, `fc-datagrid-host fc-projection-grid`) and on the FluentDataGrid `Class` (`ProjectionRoleBodyEmitter.cs:165` and `:528`). The likely trigger is `fc-projection.css:186`, `.fc-projection-grid { max-inline-size: 100%; min-inline-size: max-content; }`. Commit `b9e13697` added `min-inline-size: max-content` on 2026-10-16 for bounded grid scrolling. It now sits inside Fluent's `table-layout: fixed; width: 100%`. The phone-tier override at `:190` sets `table-layout: auto` only under `.fluent-layout[global-scrollbar]`. The cause is likely, not proven.

Code map: `src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css` (grid sizing rules near lines 186–202); `tests/e2e/specs/responsive-accessibility.spec.ts` (existing labelled grid scrolling, 320px, text-spacing and GEO grid-focus cases); scenario specimen `/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true&density=compact&theme=light`; native runner `C:\Users\JeromePiquot\AppData\Local\Temp\fc-story13-6-nat-ybWKjtDb\runner-canonical\native-nat.cjs`.

### Tasks & Acceptance — D1 correction

- [x] FX1 — `fc-projection.css`: identify which element's `min-inline-size: max-content` produces Firefox's runaway table width, and correct the sizing rule so generated grids lay out within their labelled region at desktop width in every engine. Preserve:
  - bounded labelled horizontal scrolling at 320px, at actual 400% zoom and under text spacing
  - phone-tier `table-layout: auto`, 32px compact rows and truthful virtualization
  - the sticky header, the GEO4 focus contour and Fluent token ownership

  CSS only. If CSS cannot express the fix without an emitter or public API change, stop and report.
- [x] FX2 — `responsive-accessibility.spec.ts`: add a regression at 1280×900 on the scenario specimen. For both generated grids, the table width must not exceed its labelled region's client width by more than 1px, and every header cell must intersect the region's scrollport, in Chromium, Firefox and WebKit. Demonstrate the new case failing in Firefox on the pre-fix CSS and passing after the fix. Existing narrow, zoom and spacing grid assertions must stay unchanged and passing.
- [x] FX3 — verify and record:
  - Rebuild the Debug Counter sample. On all three engines (two workers, no retries), run the complete `specimen-accessibility`, `responsive-accessibility` and `accessibility-state-matrix` specs with their artifact validators, plus TypeScript and any Shell tests that read `fc-projection.css`.
  - All 18 approved visual comparisons must pass unchanged. If a correct fix changes an approved image, stop and report the diff for human approval; never update baselines or thresholds.
  - Rerun the native NAT4 checks with the canonical runner, changing only its output directory. `nat4:traverse-scenario-100` must pass, and any remaining failure must be attributable to D2 or D3.
  - Record exact commands, counts, hashes and every failed attempt in `../../../archive-v6/build-records/13-6-accessibility-result.md` and here. Then mark NAT4 under the narrowed acceptance.

Rules: change only `fc-projection.css`, `responsive-accessibility.spec.ts`, this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md`. No dependency, baseline, threshold, emitter, sample or CI change. Stop every owned host, browser, NVDA and driver process afterwards. The eighteen boxes, owner decisions, frozen criteria and Story/sprint **in-progress** stay unchanged.

Given Firefox, Chromium or WebKit at 1280×900, when the scenario specimen renders its generated grids, then each table fits its labelled region and every column header is reachable within the scrollport. Given 320px, actual 400% zoom or text spacing, when the grids render, then the existing bounded labelled scrolling, row-sizing and focus assertions still pass. Given the native rerun, when NAT4 executes, then the desktop scenario traversal passes and only deferred D2/D3 failures remain.

### D1 correction results — 2026-11-04

FX1 and FX2 are complete. FX3's browser, .NET, TypeScript and visual lanes pass, but its required native NAT4 rerun is blocked by a locked Windows session. FX3 and NAT4 therefore stay unchecked. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#firefox-generated-grid-layout-correction-d1--2026-11-04) has exact commands, hashes and every attempt.

- **Cause and fix (FX1).** An injected-style probe isolated the trigger as the **table's** `min-inline-size: max-content` inside Fluent's inline `table-layout: fixed; width: 100%`. Removing it from the `th`/`td` cells or the region host left Firefox at 17,895,614 px. `fc-projection.css` now sets `table.fc-projection-grid { min-inline-size: auto; }` and restores `max-content` only on the existing `.fluent-layout[global-scrollbar]` table rule. Chromium and WebKit measurements are unchanged at 1440/1280/1024/1023/768/320 CSS pixels with and without text spacing. Firefox is unchanged at the global-scrollbar widths and now matches WebKit at desktop widths. CSS only; no emitter or public API change.
- **Regression (FX2).** `D1 desktop generated grids keep their tables and column headers within the labelled scrollport` failed in Firefox on the pre-fix CSS (17,895,614 against `<= 1177`; Chromium and WebKit passed) and passes on all three engines after the fix. No existing grid assertion changed.
- **Verification (FX3).** Root `85d223d6cf799b530e7ef68b3e77663c5a5ef84a` plus `src tests` patch SHA-256 `bbc4aa3baa7d1d29c7d2edf4ca6c9aafaeefe9efb6dc217d63f5e614d3ec970b`.
  - Builds: Debug Counter and Shell.Tests both build with zero warnings/errors.
  - .NET: `FluentConformanceTests` + `DensityNoPerComponentLogicLintTest` **40/40**.
  - TypeScript: exit 0.
  - Complete three-spec gate, two workers, no retries: Chromium **376**, Firefox **374 / 2 named skips**, WebKit **374 / 2 named skips**, for **1,124 passed / 4 skips**, zero failed or flaky.
  - Artifacts: every validator exits 0, with 116 state files per engine, **18/18** visual comparisons and unchanged approved PNGs.
- **Native rerun (blocked).** The canonical runner, with only output directory `fx-nat4` and the NAT4 filter, failed all four executed checks with "Foreground is not the owned Firefox; no keys sent". The workstation is locked (foreground handle 0, `LogonUI` running) and its display configuration had changed (reference DPR 2.5). A 10-minute unlock poll (20 samples, 05:00:41Z–05:10:21Z) found it still locked. This is an environment blocker, not a product result. Rerun the same command on an unlocked session with the 150% secondary display active, then mark NAT4 under the narrowed acceptance if `nat4:traverse-scenario-100` passes and only D2/D3 failures remain.

Only `fc-projection.css`, `responsive-accessibility.spec.ts`, this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md` changed. Owned hosts, browsers, NVDA and driver processes are stopped. The eighteen boxes, owner decisions, frozen criteria and Story/sprint **in-progress** stay unchanged, and nothing was staged, committed or pushed.

## Remaining native findings correction — 2026-11-04

**User direction (2026-11-04):** after the D1 decision, the user replied "fix". The assistant reads this as authorizing corrections, in this story, for the findings deferred on 2026-11-04 (D2, D3, O1) and for O2–O5 where a defect is demonstrated. This is the assistant's interpretation, and the user may narrow it. The `../../../deferred-work.md` entries stay as written; each gains an appended resolution note when it is resolved. The frozen intent, the eighteen boxes, owner decisions and Story/sprint **in-progress** stay unchanged. The NAT4 native rerun from FX3 was blocked by a locked Windows session. It moves into FX8 and needs an unlocked session.

Investigation (read-only, 2026-11-04):

- **O1:** `FcDensityAnnouncer.razor.cs` captures `_previousDensity` in `OnInitialized` from the feature default (`EffectiveDensity: Comfortable`, `HydrationState: Idle` in `FrontComposerDensityFeature.cs`). `DensityEffects` hydration then dispatches `DensityHydratedAction` with the resolved value, then `DensityHydratedCompletedAction`. The announcer treats that load-time resolution as an operator change.
- **D3:** `FcCommandPalette.razor` nests `div.fc-palette-root role="dialog" aria-label="Command palette"` inside Fluent's dialog. `OnAfterRenderAsync(firstRender)` runs `containDialogFocus` and then `FocusSearchAsync`. A Linux Firefox trace shows focus entering the native dialog, then the search input 11 ms later.
- **O3:** `FcHomeDirectory.razor:66` renders `<header class="fc-home-header">` inside the shell's `div role="main"`. `FcPageHeader.razor.cs:94` already uses `role="presentation"` for exactly this case.
- **O4:** the drawer is Fluent's `FluentLayoutHamburger` panel in `FcHamburgerToggle.razor:36`. Fluent's `PanelHeader` parameter supplies the panel header.
- **O5:** the scrollable `FluentLayoutItem Class="fc-shell-content"` in `FrontComposerShell.razor:126` becomes a Firefox keyboard-focusable scroller with no role or name.
- **O2:** the overlay close paths (`FcCommandPalette.razor.cs` `RestoreOriginFocusAsync`, `FcSettingsDialog`, the hamburger panel) briefly let focus reach "Skip to content" before returning to the trigger.
- **D2:** in the badge grid at 320×225 (reflow and actual 400% zoom), Tab onto rows 5–7 leaves the grid region at `scrollTop` 29 of 137. The counter Metadata cell (800–996 px) is wider than a 320-pixel viewport.

### Tasks & Acceptance — remaining native findings

- [x] FX4 — O1, `FcDensityAnnouncer.razor{,.cs}`: make load-time hydration and bootstrap-tier resolution silent, without an operator change. Keep announcing post-hydration user selections and post-hydration viewport-forced changes, using the existing density state and no new public API. Add bUnit regressions for the silent hydration and the two announced paths. In the browser, full loads of `/counter` and `/home` must leave the density region empty.
- [x] FX5 — D3, `FcCommandPalette.razor{,.cs}` and `wwwroot/js/fc-focus.js` or `fc-keyboard.js` as needed: opening the palette must place a single focus on the combobox input and expose one dialog name. Preserve combobox/listbox/option semantics, focus containment, Escape return focus, the trigger guard and the native selected-option-once behavior. Extend the existing palette regressions, for example by asserting that no focus event lands on a dialog element before the input.
- [x] FX6 — D2, `wwwroot/css/fc-projection.css` and existing grid focus code only if needed: at a 320×225 reflow viewport and at actual 400% zoom, Tab onto any badge-grid cell must bring it fully inside the labelled grid scrollport and the viewport, clear of the sticky header. A wider-than-viewport cell such as Metadata gets a disposition under WCAG 2.4.11 using the canonical `focusGeometry` helper; thresholds are never weakened. Add a regression in `responsive-accessibility.spec.ts` with a red control.
- [x] FX7 — O2–O5:
  - **O2:** palette, Settings and drawer close return focus directly to their trigger, with no intermediate focus on another element.
  - **O3:** `FcHomeDirectory.razor` follows the `FcPageHeader` presentation-role pattern, so there is no second banner.
  - **O4:** `FcHamburgerToggle.razor` names the drawer dialog through `PanelHeader`, using a localized resource in every shipped culture.
  - **O5:** give the `.fc-shell-content` stop an evidence-based disposition. Either name it as a region or remove the redundant stop, but remove it only if keyboard scrolling stays available.

  Add focused bUnit or browser regressions for each correction. Record any finding reclassified as accepted behavior with its rationale.
- [x] FX8 — verify and record:
  - Run the Shell tests for the touched components, Fluent conformance and Shell governance tests, and TypeScript.
  - On all three engines (two workers, no retries), run the complete `specimen-accessibility`, `responsive-accessibility` and `accessibility-state-matrix` specs with their artifact validators, plus `palette-native-accessibility`, `route-skip-links`, `settings-persistence` and `sidebar-responsive`.
  - All 18 approved visuals must pass unchanged. On a changed image, stop and report it for human approval.
  - In an unlocked Windows session, rerun the complete native NAT suite with the canonical runner (new output directory only), expecting all checks to pass or each failure to be attributed. If the session stays locked, record the blocker and leave FX8 and NAT4 unchecked.
  - Append resolution notes to the matching `../../../deferred-work.md` entries, and record exact commands, counts, hashes and failed attempts in `../../../archive-v6/build-records/13-6-accessibility-result.md` and here.

Rules: change only the files named above, their existing test files, the shipped resource files for O4, this spec, `../../../archive-v6/build-records/13-6-accessibility-result.md` and `../../../deferred-work.md` resolution notes. No dependency, baseline, threshold, emitter, CI or public API change. Stop every owned process afterwards. Never record a user confirmation the user did not give.

Given a full page load with no operator change, when the shell hydrates density, then nothing is announced; given a later density change, then it is announced once. Given palette open, when NVDA follows focus, then the dialog context is generated once and focus lands on the combobox. Given 320×225 or actual 400% zoom, when Tab reaches any badge-grid cell, then it is fully visible or carries a canonical-helper disposition. Given overlay close, Home, drawer and desktop content, when traversed, then return focus is direct, there is one banner, the drawer is named, and the scroller has a recorded disposition.

### Remaining native findings results — 2026-11-04

FX4, FX6 and FX7 are complete. FX5 is implemented but stays unchecked: Fluent's native `showModal` step still focuses its own entry point before the search input, and NVDA has not confirmed one dialog context. FX8, FX3 and NAT4 stay unchecked because the native rerun is blocked. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#remaining-native-findings-correction-fx4fx8--2026-11-04) holds exact commands, hashes and every attempt.

- **O1 (FX4).** `FcDensityAnnouncer` stays silent while density hydration is idle or in progress, and for the recompute caused by the first measured viewport tier. Post-hydration selections and later viewport-forced changes are announced. Fluxor's existing `IActionSubscriber` counts tier reports; no public API was added. Four bUnit regressions and the O1 browser test pass, with no density text on full loads of `/counter` and `/home` and exactly one announcement after a Settings change.
- **D3 (FX5).** The palette root no longer nests a second `role="dialog"`. `data-fc-dialog-label` is forwarded to Fluent's dialog host, so one `alertdialog` "Command palette" remains, and `autofocus` makes Fluent focus the combobox in the opening task. Combobox/listbox/option semantics, containment, the trigger guard and Escape return are preserved by the palette, route and overlay specs.
- **D2 (FX6).** In `fc-datagrid.js`, the row-metric probe now restores the scroll offsets its forced layout clamped (region `scrollTop` 29 of 137), and focused body cells clear the sticky header. The regression checks every Tab stop forward and backward at 320×225 and fails in all three engines against the HEAD module. Disposition for the wider-than-viewport Metadata cell: it is partly visible under WCAG 2.4.11 (AA); its canonical `focusGeometry` result is attached unchanged; its diagnostic link passes in full.
- **O2–O5 (FX7).**
  - O2: palette and Settings Escape now return focus to the captured origin in the same task. No frame rests on `<body>`; the palette previously lost one frame.
  - O3: the Home header is `role="presentation"`.
  - O4: `PanelHeader` plus the same localized `NavMenuAriaLabel` forwarded through `data-fc-dialog-label` name the drawer "Primary navigation" / "Navigation principale".
  - O5: the content scrollport is `tabindex="-1"`. It was a redundant Firefox-only stop; keyboard scrolling stays available, with PageDown from the route heading scrolling 445 px. No finding was reclassified as accepted behavior.
- **Verification.**
  - Builds: Debug Counter and Shell.Tests, zero warnings/errors.
  - .NET: touched components and conformance **287/287**. Governance first ran **199/2** (NETSDK1064, a stale Release restore), then **201/201** after `dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release`.
  - TypeScript: exit 0.
  - New browser regressions: **30/30**. Red control against the HEAD JS modules: **15 failed / 3 passed**.
  - Complete three-spec gate, first attempt: Chromium **384/1 failed** (intermittent `held generated recovery cancels after tenant scope change in dark`, so its validator exited 1); Firefox **383/2 skips**; WebKit **383/2 skips**, both validators passing. The failed test then passed **20/20** in isolation, and a second complete Chromium attempt passed **385/385** with its validator.
  - Required extra specs: **41** per engine. Related palette/settings/route specs: **150/150**.
  - Visuals: **18/18**, approved PNGs unchanged.
- **Native rerun (blocked).** The canonical runner, with only output directory `fx48-nat`, passed **2 / 20 failed**. Only the key-free idle checks passed. Every keyed check refused to send keys because Windows did not give the owned Firefox the foreground while another application held it; the display configuration had also changed to one 3840×2400 panel. Cleanup verified NVDA, Firefox and the driver stopped and port 9516 free. Rerun on an unlocked, idle session to confirm D3, O2 and the full NAT suite.

`../../../deferred-work.md` gains a resolution note under each 2026-11-04 entry; the entries themselves are unchanged. Only the files named by FX4–FX8, their existing tests, this spec, the result and those notes changed. No resource file changed: O4 reuses an existing key present in both shipped cultures. Owned processes are stopped. The eighteen boxes, owner decisions, frozen criteria and Story/sprint **in-progress** are unchanged. Nothing was staged, committed or pushed.

**Parent verification (2026-11-04).** The parent session read `git diff HEAD` against FX4–FX8 instead of relying on the report. It confirmed the changed files stay within the FX rules, `../../../deferred-work.md` gained only resolution notes, the cultures are en and fr only, and no visual baseline changed. It normalized `FcHomeDirectory.razor` back to CRLF (no content change). **FX6 is returned to unchecked:** its regression covers the 320×225 reflow viewport, but the clause for actual 400% zoom has no native evidence. Viewport resizing is not browser zoom, so FX6 closes with the FX8 native rerun. At 2026-11-04 the session was still locked (`LogonUI` running, one display), so FX5, FX6, FX8, FX3 and NAT4 stay open. They wait on an unlocked, idle Windows session.

**FX8 native rerun results (2026-11-04).** The user unlocked Windows and replied "continue". An idle gate opened at 08:01:35Z with 222,578 ms since the last input (gate log SHA-256 `5091b8cd1b8cc33a822f7374809dcfcbb8a71472271e637f460d0fadcd4aa3e9`). The unchanged canonical runner (`4d040174…`) then ran the complete suite with only `FC_NAT_OUT=fx8-nat` and passed **27/31** (summary SHA-256 `a53468d2c089e97fa380251bcd15bbf3a02ceaa3bb75c9ed1ac24c797ee27c9c`). Reference 1280×900 at DPR 1.5; 16 native Ctrl+= presses reached 320×225 at DPR 6.0 with CSS zoom 1.

- **Passing groups.** NAT1 7/7, NAT2 4/4 and NAT3 7/7 pass. NAT4 passes all 100% traversals (scenario 120 stops, zero failures, so D1 is confirmed natively), the zoom and reset checks, and the 400% `/home` and `/counter` traversals with and without spacing.
- **Scenario at 400%.** Both traversals fail only on the counter-grid Metadata cell, the recorded D2 disposition. All 24 badge-grid stops pass, so D2 is confirmed natively.
- **Overlays at 400%.** Both checks fail on the palette's duplicate context, attributed to D3. No foreground loss occurred, so no second run was needed.
- **Also confirmed natively.** O1: only two zoom-forced density announcements and none on load. O3: no banner prefix on the Home heading. O4: "Primary navigation dialog". O5: no content-scrollport stop. O2 for the drawer: direct return.
- **Remaining, reported for human direction and not fixed.** D3: the palette context is still generated twice, likely from Fluent's native entry focus plus NVDA (not proven). O2: palette and Settings closes still generate "Skip to content" before the trigger, although DOM focus returns directly in the same task.
- **Checkboxes.** FX6, FX3 and FX8 are checked on this evidence. FX7 returns to unchecked for the native O2 symptom, and FX5 and NAT4 stay open on D3. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#fx8-native-nat-rerun-on-an-idle-unlocked-session--2026-11-04) has the full record.

No product, test, sample or baseline file changed in this pass. Owned processes are stopped and ports 5070 and 9516 are closed. The eighteen boxes, owner decisions, frozen criteria and Story/sprint **in-progress** are unchanged. Nothing was staged, committed or pushed.


## Residual native findings decision — 2026-11-04

**User decision (2026-11-04):** two residuals remained after the FX8 native rerun. Asked how to handle them, the user chose "Defer both, then review". Both appear only in native NVDA 2026.2 with Firefox 155. Browser traces show no wrong DOM focus step for either.

- **D3 residual.** Opening the palette still generates its dialog context twice.
- **O2 residual.** Escape from the palette or Settings still generates "Skip to content" before the trigger.

Both are recorded in `../../../deferred-work.md` as residual NVDA/Fluent-modal findings, with their native evidence. AE-09's failure handling ("retain scoped findings and dispositions") keeps the duplicate speech on record rather than hiding it.

Acceptance is narrowed under this decision; the frozen intent is unchanged:

- **FX5** closes on one exposed dialog name and the combobox focused in the opening frame, with the extended palette regression passing on three engines. Fluent's native `showModal` entry focus and NVDA's duplicate context are excluded and deferred.
- **FX7** closes on these results:
  - DOM focus returns directly to the trigger, with no intermediate focus event or `<body>` frame, in the three-engine O2 regressions.
  - The drawer's direct return is confirmed natively.
  - O3, O4 and O5 are confirmed natively.

  NVDA's "Skip to content" speech after the palette and Settings close is excluded and deferred.
- **NAT4** closes because every remaining native failure in `fx8-nat` is attributed:
  - The counter-grid Metadata cell is covered by the FX6 disposition (WCAG 2.4.11, a cell wider than the 320-pixel viewport).
  - The palette overlay duplicate is the deferred D3 residual.

  Every other NAT4 check passed natively, including D1 at 100% and the 24 badge-grid stops at actual 400% zoom.

The eighteen boxes, owner decisions, frozen criteria and Story/sprint **in-progress** stay unchanged; missing human evidence still leaves the story incomplete.

## Current committed-source keyboard verification — 2026-11-07

The full primary spec and both frontmatter context files were loaded. All approved product/test corrections are already present at clean root `e972d0f06a8eec3446db0b2270fdb14eef4c1186`; no new product correction was demonstrated. The `85d223d6` → `b70627f649826b1a2338ccc13295ba02b71f7424` `src tests` patch exactly matches the preceding passing review's SHA-256 `b6a0c10b724913409d0d0dcce3691f71c914d6ffae9059607801d6d35ff5677d`. Later accessibility source change `44d802b995da97c6e921b5e1eba6a1eabfd1431d` adds native-key cancellation of a superseded visibility frame in `fc-keyboard.js`, plus four focused regressions. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-source-keyboard-verification--2026-11-07) records exact commands, source/report hashes, local logs and unchanged-source reuse limits. Other current runtime/dependency changes receive no inferred whole-runtime qualification.

Fresh Debug Counter build: **zero warnings/errors**. TypeScript: exit **0**. The affected browser command, from `tests/e2e` with the recorded standalone Test host, is `BASE_URL=http://127.0.0.1:5070 PLAYWRIGHT_SKIP_WEBSERVER=1 FC_E2E_OUTPUT_DIR=/tmp/fc-story13-6-current-20261107-274wjetg/browser/out FC_E2E_HTML_REPORT_DIR=/tmp/fc-story13-6-current-20261107-274wjetg/browser/html npx --no -- playwright test specs/responsive-accessibility.spec.ts --grep 'held shell focus visibility frame|O5 the desktop content scrollport' --workers=2 --retries=0`: **15/15 passed**, five per engine, zero failed/skipped/flaky/runner errors or retries. The stale installed Playwright 1.65.0 was restored to locked 1.64.1 with `npm ci` and matching browser installation before execution; tracked dependency files are unchanged. The served keyboard module byte-matches source. The owned host is stopped and port 5070 is closed.

The final 2026-11-04 residual decision still governs FX5, FX7 and NAT4; D3/O2 remain explicitly deferred. Prior complete browser/visual/bUnit/native results keep their original attribution and are not repeated or relabelled as current full-gate passes. Current-candidate human observations, applicable changed-cue WebKit capability acceptance and independent owner decisions remain open. Historical MAN-136 Pass/waiver records, eighteen itemized boxes, original incomplete matrix/result/Evidence tasks, frozen intent/baseline and Story/sprint **in-progress** remain unchanged. Only this spec and the result change; no source/test/dependency/policy/baseline/gitlink edit, staging, commit, push, publication or hosted run is made.

Final `git diff --check` and original-byte/checkbox/frozen-block/CRLF preservation checks pass. `python3 eng/validate-story-artifacts.py` exits **1** on unrelated unchanged Epic 11 tracking: `E11R-AI-1 has unsupported status 'in-progress'` and `E11R-AI-1 must remain open while the active Story 11.25 successor evidence is superseded`. The exact command/output is retained in the leading result and external `story-validator.log`; no validation rule or Epic 11 record is altered.

## Agent-performed observations and focused-heading finding — 2026-11-07

The user requested "do observations yourself" and confirmed Windows unlocked/idle. The agent performed the available checks on root `e972d0f06a8eec3446db0b2270fdb14eef4c1186`: **99/99** three-engine responsive cases, **14/14** actual headed Chromium 400% zoom journeys and **4/4** emulated tablet/phone touch/rotation journeys pass. The [leading observation record](../../../archive-v6/build-records/13-6-accessibility-result.md#agent-performed-accessibility-observations--2026-11-07) binds exact commands, report/script/source hashes, captures, native attempts and retained harness failures.

A separate canonical `focusGeometry` observation **fails 4/4** after actual zoom: Home H1 spans y=184–270 (default) / 196–288 (spacing), and type H1 spans y=170–444 / 215–649, in a 320×225 CSS-pixel viewport at DPR 4. The passing Tab cycles skip this already-focused H1 check. This is an observed focused-heading-after-zoom concern, with no new product correction or accepted exception; AE-05 stays open. It does not claim that every fresh route-entry path was reproduced.

Canonical native NVDA/Firefox attempts retain **3 passed / 19 failed** and **2 passed / 20 failed**. The active session is unlocked; the original global LogonUI probe counted another session. Even after a corrected 235,906ms idle gate, the unchanged key server refuses owned-Firefox foreground and sends no keys. The first attempt confirms one generated neutral explanation; both attempts confirm two silent idle windows. Native 400% sequences were not reached. Windows foreground refusal, unavailable JAWS/macOS/physical devices and required human/owner gates remain distinct from the passing browser evidence. Approved D3/O2 deferrals are preserved.

Only this spec and the result change; all previous bytes/checklists/frozen text remain intact. The Test host and all owned browsers/NVDA/drivers are stopped; ports 5070/9516 are closed. No source, test, dependency, baseline, policy or gitlink is edited; Story/sprint stay **in-progress**.


## Focused heading reflow correction — 2026-11-14

The full primary spec and both frontmatter context files were loaded. The original approach authorizes correcting the demonstrated focused-Home-heading failure. Candidate root is 1a68cf5540b6e01848cb6fdb2e37c6d3cd4dd947 plus src/tests patch SHA-256 0b38ecbfb0678f599375398ce182fffdb8fd88016820524888c2019c4e222fa8. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#focused-heading-reflow-correction-and-runtime-limits--2026-11-14) records exact commands, hashes, retained attempts, normal-runtime blockers and the concrete unapplied specimen proposal.

### Tasks & Acceptance — heading reflow

- [x] HZ1 — fc-keyboard.js: reveal the existing programmatically focused route heading when viewport/zoom and Fluent tier layout change, without another focus event. Keep ordinary control focus handling and release pending resize work on operator scrolling/disposal.
- [x] HZ2 — responsive-accessibility.spec.ts: reproduce Home's missing visibility on all engines, prove zero additional focus events, native scroll precedence and disposal, and retain neutral/consumed/IME behavior. Record actual browser zoom, approved visuals, broader attempted outcomes and runtime attribution without weakening geometry.
- [x] HZ3 — the user supplied the explicit visual decision in the [approved continuation](#approved-specimen-heading-and-visual-baseline-update--2026-11-14). HZ4–HZ7 apply and verify that exact title/description and the affected platform baselines; the original acceptance criteria and independent gates remain unchanged.

Home's original two zoom failures pass after the correction: canonical envelopes are y=124–210 default and y=118–210 with spacing. Native reference 1280×900/DPR1 becomes 320×225/DPR4, with outer width 1280, CSS zoom1 and visual scale1. The original type H1 remains 260px/420px tall, exceeding the viewport before its indicator. Complete CDP captures and unchanged canonical failures remain recorded. The DOM-only shorter-title proposal passes with 104px/120px target heights; its full-viewport previews and exact patch remain external and unapplied.

Final affected browser regression lane passes 39/39 across all three engines, two workers, zero retries/failures/skips/flaky cases. Ctrl+Home/End are real native scroll checks in Chromium/Firefox; Linux WebKit explicitly records that those chords do not scroll its fixture and tests cancellation only. Wheel, Space and PageDown exercise native scrolling on every engine. The fresh scanner/measurement lane is 108/108, Node is 29/29 and TypeScript exits0. All18 approved visuals remain unchanged; the final visual confirmation is in the leading result.

The broader diagnostic operator lane runs 93 passed / six failed. Those six mobile-grid failures reproduce with the original keyboard module on every engine/theme, so no final broad pass or causal repair is claimed. The first broad observer attempt's 119/7, the narrowed 30/6 lane, all red controls and harness/capability failures remain separate. Final Ctrl-boundary handling is verified by the 39-case lane; broader outcomes retain preceding-source attribution.

Ordinary Aspire startup exits2 on seven net10/net11 NU1201 incompatibilities. The focused Debug Counter build passes with zero warnings/errors, but ordinary net10 hosting fails Blazor MessagePack binding with MissingMethodException. Browser/visual/native observations use an explicitly diagnostic DOTNET_ROLL_FORWARD=LatestMajor ASP.NET Core11 host; no target framework/dependency/runtimeconfig was edited. This is no ordinary-runtime or full-topology qualification.

Only fc-keyboard.js, the existing responsive browser spec, this spec and the accessibility result change. The prepared sample proposal, approved images, dependency/policy files and existing submodule work are preserved. All historical manual reports/waiver, eighteen itemized boxes, original unfinished acceptance tasks, D3/O2 deferrals, frozen intent/baseline and independent gates remain intact. Story/sprint stay in-progress; no current human observations or owner approval are inferred. No staging, commit, push or hosted run occurs.

Final global story-artifact validation and git diff --check exit 0. Original spec/result historical bytes, frozen text, original checklists and CRLF are preserved; all 24 tracked specimen PNGs match HEAD. The owned Test host and native Chromium/Xvfb sessions are stopped; port 5070 is closed and exact-target Aspire reports no running AppHost. Disposable task profiles are removed while raw reports/previews/proposals remain retained. The external 5c54d54e to 1a68cf55 root update is preserved and was not created by this task; the leading result records that boundary.


## Approved specimen heading and visual baseline update — 2026-11-14

The user replied **"approve"** to the concrete question approving the prepared **"Type specimen"** heading, moving the full description below it, and updating its affected visual baselines. This authorizes the exact two-line proposal SHA-256 `bc61d50661e75ad3a3c2b553c6ad198ac34ba762f41fca3ace8af22a20923d35` prepared in the preceding continuation. The full native-zoom preview was presented before approval. HZ3's earlier pending-decision statement is superseded by this approval; the original acceptance criteria, human/owner gates and runtime limits retain their meanings.

### Tasks & Acceptance — approved specimen heading

- [x] HZ4 — `samples/Counter/Counter.Specimens/FrontComposerTypeSpecimen.razor`: apply the exact approved H1/paragraph replacement. Preserve all typography, styling, tokens, breakpoints, semantics and existing Home correction.
- [x] HZ5 — `tests/e2e/specs/responsive-accessibility.spec.ts`: extend the existing focused-heading regression to cover the type-specimen H1 with and without combined text spacing at 320×225. Use the unchanged canonical geometry helper and verify that reflow produces no additional focus event.
- [x] HZ6 — `tests/e2e/specs/specimen-accessibility.spec.ts-snapshots/` and `docs/accessibility-verification/baseline-change-rationale.md`: regenerate the affected approved baseline images using their actual supported platform/engine and append the approval plus before/after evidence to the existing rationale. Preserve all tolerances, fonts, helpers, unrelated baselines and existing rationale. Linux has eighteen comparisons; six existing Chromium Windows baselines also need an actual Windows capability assessment. Never manufacture a platform baseline; retain any unavailable-platform blocker explicitly.
- [x] HZ7 — build the changed Counter specimen in Debug; run TypeScript, focused heading/scroll regressions, the affected specimen checks and visual comparisons without snapshot-update after regeneration. Repeat the actual native Chromium 400% Home/type default/spacing observations against the compiled approved source, requiring all four canonical geometries to pass. Run visual governance, story validation and diff checks. Record exact commands/counts/hashes, platform capability, preserved earlier failures and diagnostic-runtime attribution in this spec and `../../../archive-v6/build-records/13-6-accessibility-result.md`; stop all owned processes.

Given the approved wording, when the compiled type specimen is focused after actual 400% zoom with and without combined spacing, then its complete target/indicator passes the unchanged canonical helper. Given the supported platform baseline lane, when screenshots are regenerated and then compared without update, then the approved wording passes at the existing thresholds. A missing platform run, normal-runtime blocker or missing human evidence remains explicit and never becomes an inferred pass. Story/sprint stay in-progress until their independent acceptance gates are actually satisfied. No dependency, policy, public API, gitlink, staging, commit, push or hosted run is authorized by this approval.


## Approved specimen heading results — 2026-11-14

HZ4–HZ7 are complete. The approved two-line H1/paragraph patch is applied verbatim; its new label is “Type specimen”. The existing focused-heading regression covers Home and type specimen with and without combined spacing, and the one destructive-confirmation locator that named the old H1 now names the approved heading. No helper, threshold, typography, styling, token, breakpoint, public API or dependency declaration changed. HZ3's historical pending-decision state is superseded by the explicit approval above, not a new inferred acceptance.

Candidate root is 1a68cf5540b6e01848cb6fdb2e37c6d3cd4dd947 plus src/tests/samples patch SHA-256 79a33432312b19a1a65ef47a11dd2ca400b141ca4cc66dbaed97e947bd218928. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#approved-specimen-heading-and-platform-baselines--2026-11-14) binds exact commands, source/binary/script/report hashes, real Windows capability, all failed attempts and current versus historical evidence. The original frozen block and baseline remain unchanged.

Debug Counter rebuild passes with zero warnings/errors; TypeScript exits 0. Focused heading/scroll/disposal checks pass 45/45 across all three engines. Affected specimen checks pass 60/60, including all eighteen Linux visual comparisons with snapshot updates disabled. The updated destructive-invoker heading-return journey passes 3/3. All six Windows Chromium images were regenerated and then pass 6/6 no-update comparisons on actual Windows Node 26.1.0, Windows 10.0.26300 and pinned Playwright 1.64.1 / Chromium revision 1248. The Windows browser cache prerequisite was installed without repository dependency changes. All 24 images retain their prior dimensions; the approved rationale is appended to its existing file and all before images remain in local scratch/Git history.

The compiled-source actual headed Chromium zoom probe passes all four canonical geometries: Home default/spaced envelopes y=124–210 / 118–210, type default/spaced y=42–160 / 23–157. Each verifies native 1280×900 CSS pixels/DPR 1 → 320×225/DPR 4, outer width 1280, CSS zoom 1 and visual scale 1. The final probe uses compiled approved content, with complete 1280×900 CDP captures and no DOM title replacement. It establishes no new native speech or human observation.

The six previously failing mobile-grid combined-spacing cases were explicitly rerun after the new source compiled: all six still fail on the same absent badge table after the existing probes. That run is 45 passed / six failed, retained separately from the clean 45-case lane. No unrelated implementation correction is added. The broader preceding-source 93/6 and all historical failed attempts retain their original attribution.

The exact-target Aspire baseline again exits 2 on seven net10/net11 NU1201 incompatibilities; the preceding ordinary net10 MessagePack binding failure remains unqualified. All runtime browser/visual/zoom results use the explicit DOTNET_ROLL_FORWARD=LatestMajor diagnostic Test host; loaded coreclr is 11.0.0. This supplies no normal-runtime, complete state-artifact, full-topology, hosted-CI or human/owner gate pass. Story/sprint, original unfinished matrix/result/Evidence tasks, historical manual reports/waiver and independent decisions remain in-progress/open as previously recorded. HZ3 is resolved by the explicit decision; only the scoped HZ4–HZ7 implementation/verification tasks are closed.

Final visual governance passes for all 24 changed snapshots; global story validation and git diff --check exit 0. Exact approved sample bytes, the existing Home correction, original frozen/manual/task history, CRLF and unrelated PNG/Verify baselines pass preservation checks. The owned Test host, Chromium/Xvfb and native Windows Playwright runners are stopped; port 5070 is closed and the exact Aspire target is absent. Only disposable task profiles were removed. Nothing was staged, committed, pushed or published.


## Current Counter accessibility verification — 2026-11-14

The full primary spec and both frontmatter context files were loaded. All approved production/test corrections through HZ7 are already committed. A fresh Debug Counter build from initially clean `4c9b5778f72822656eb80d56babf3f2d1d11d3c0` passes with zero warnings/errors and runs on its ordinary net11.0/ASP.NET Core 11.0.0 Test runtime, without a roll-forward override. The external HEAD advance to `118f9f046491c2c6236bab4d477dbeb26dfbdda5` changes only the GOV-1 spec/policy/Python governance test; an exact quiet diff proves runtime/browser/build configuration/gitlink inputs unchanged. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-counter-accessibility-verification--2026-11-14) records that boundary, commands, report/source/binary hashes, every failed attempt and remaining limits. No governance or full-topology qualification is inferred from unchanged UI inputs.

Final complete three-file browser runs execute sequentially with two workers and zero retries: Chromium **398 passed**, Firefox **396 passed / two named skips**, WebKit **396 passed / two named skips**; aggregate **1,190 passed / four skips / zero failed/flaky**. All three authoritative validators pass with 116 state files per engine and all six raw/HTML roots under the unchanged size cap. All eighteen Linux visual comparisons pass without snapshot update; all 24 tracked specimen PNG bytes remain unchanged. The six previously failing mobile-grid cases pass both focused **6/6** and in the final complete selection; their old diagnostic-host failures retain their attribution. Scanner helpers pass **9/9**, Node evidence **29/29**, and TypeScript exits 0. The existing actual Chromium 400% observer passes its one test and all four Home/type default/spacing canonical geometries on this compiled normal-runtime source. These are automated checks, with no new human or native speech observation.

The initial overlapping complete attempts retain **1,187 passed / three production-smoke startup failures / four skips** and three correct validator refusals. That child defaults to Release and the standard build location; a diagnostic resolves the matching external Debug TargetPath, three sequential focused smoke checks pass, and the final full runs pass with that environment. No source, test, helper, threshold or baseline change is needed. The AppHost start was interrupted during disk exhaustion; its log records only starting/stopping, the CLI returns 0 without readiness, and an exact-target stop attempt aborted with 134. No specific build exception is inferred. All useful raw output remains external under `/dev/shm/fc-story13-6-current-20261114-cikfXKdW/`.

Owned host/runners are stopped and awaited; ports 5070/5071/9516 are closed and exact-target Aspire is absent. Scoped cleanup removes 85 proven task-owned disposable trees (457,853,032 bytes), retaining raw reports, logs, captures, scripts, hashes and ownership records; pre-existing outputs/evidence are preserved. New workspace guidance is applied to WebKit and subsequent jobs with `run-with-temp`, without overriding its private temporary directory. Only this spec and the result change. Historical manual Pass/waiver records, eighteen itemized boxes, D3/O2 deferrals, original unfinished tasks, frozen intent/baseline and Story/sprint **in-progress** remain unchanged. Current-candidate human evidence, applicable changed-cue WebKit acceptance and independent owner decisions remain open; other .NET/topology/hosted evidence keeps its original attribution. Nothing is staged, committed or pushed.


After storage was independently restored, one exact-target AppHost retry runs at `118f9f046491c2c6236bab4d477dbeb26dfbdda5` inside `run-with-temp`, with all new build output under its private TMPDIR and per-run build servers disabled. Compilation reports one OpenIdConnect MSB3277 warning and zero errors. CLI startup exits 2 / AppHost 134 on a captured missing project path under `/dev/shm/references/...`: existing `ProjectMetadataPaths` resolves its root by ascending from the redirected binary directory. This external-output metadata limitation leaves ordinary-output topology readiness unqualified. Exact-target stop/describe exit 0 with no AppHost, private scratch is removed, and raw commands/logs/exits remain external. The later AppHost attempt is separately attributed; earlier passing Counter/browser evidence retains its `4c9b5778f72822656eb80d56babf3f2d1d11d3c0` build origin.

Final global story validation, visual governance, whitespace and original-byte/checkbox/frozen-block/CRLF/report-preservation checks pass. Only the two owning documents differ; the index is empty and the original baseline and primary/sprint in-progress states remain unchanged.

## Owner acceptance of native NVDA evidence — 2026-11-14

The full primary spec and both frontmatter context files were loaded. The only items left were human gates, so no implementation subagent was dispatched. The Owner chose the recommended path ("apply recommended"), then delegated the NVDA observations ("do it yourself"). The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#owner-acceptance-of-native-nvda-evidence--2026-11-14) records:

- the Owner's exact decisions and the questions he answered;
- the commands, hashes and hosted results;
- the failed first attempt;
- every disposition.

**Candidate.** `c24a7a2736e03cd157b9ef3f81affed6e669f38e`. Its runtime, browser, build-configuration, `.github`, `.gitmodules` and `references` inputs are identical to `4c9b5778f72822656eb80d56babf3f2d1d11d3c0`, so the [current Counter verification](#current-counter-accessibility-verification--2026-11-14) is reused for the AE-01–AE-09 matrix rows. That run had 1,190 browser passes, four named skips, zero failures, eighteen visual comparisons and four actual-zoom geometries; it was not repeated. A fresh Debug Counter build for the native session reports zero warnings and zero errors. Hosted CI [43578828763](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/43578828763) succeeded. Quality 43578828427 is recorded as cancelled, not qualification: its build-and-test job was cancelled, and every browser-regression and accessibility-visual job succeeded.

**Native evidence.** NVDA 2026.2 with Firefox 155.0.1 on Windows 10.0.26300 runs the unchanged 31 NAT checks and passes **27**. The failure details are byte-identical to the 2026-11-04 `fx8-nat` reference. The four failures close only through the 2026-11-04 Owner dispositions, not through passing behavior:

- D2, the Metadata cell at 400%, with and without spacing, is covered by the FX6 disposition under WCAG 2.4.11. AE-05's stricter floor is not met for that cell.
- D3, the palette dialog context generated twice at 400% with and without spacing, is deferred even though AE-09 forbids duplicate speech.

An earlier same-day attempt launched NVDA from WSL. NVDA stopped at startup with a liblouis `core failure`, so that attempt was stopped and its results are void. The accepted run attaches to an NVDA started from the Windows desktop with the unchanged runner configuration, and waits, without forcing, until Firefox is in the foreground. Check bodies are unchanged. The NVDA log was frozen at the end of the run, and the post-run private tail was removed.

**Owner amendment.** Jérôme Piquot, Owner, selected **"Accept for this build"**, **"Extend to c24a7a27"**, **"Accept current evidence"** (AE-02 and MAN-136-ZOOM) and **"Allow read-only query"**. The first question quoted the frozen rule that missing human evidence leaves the story incomplete, and the template's human-tester requirement. For `c24a7a27` only, this is his explicit renegotiation of three things:

- the frozen Never clause against treating automation as manual evidence;
- the Manual matrix row's "dated human observations";
- the epic criterion's manual pass.

The criterion is met by Owner-accepted agent-generated native NVDA/Firefox evidence, plus actual browser zoom on the physical Windows workstation. JAWS/Chrome, VoiceOver/Safari, physical tablet and physical phone are `post-v1 roadmap`, with a dated `../../../deferred-work.md` entry. The frozen text stays verbatim as the original intent and the amendment stands beside it, as the 2026-10-27 amendment did. No other run, template rule or outside approval changes. The eighteen human checklist boxes stay unchecked as observations a human did not make. The bounded-check sentence above, "required manual observations … stay open", is superseded for this build by this amendment.

**Tasks closed.**

- The original helper/spec matrix task closes on the implemented `responsive-accessibility` helper and spec, which pass in the reused complete run. The D2 and D3 residuals keep their Owner dispositions.
- The result task closes because the result:
  - binds the candidate and the hosted results;
  - records the manual outcomes and roadmap rows;
  - lists the unresolved gates and keeps the opt-in UX review;
  - dispositions every Critical/High finding (no Critical; three High, by decisions 2–4).
- The Evidence task closes on this record. Its named local lane, `evidence/story-13-6/…/review-current-2026-10-17/`, was removed under the 2026-10-23 evidence policy, which makes `evidence/` ignored local scratch. The evidence is now this record plus the retained external raw output.

**Gates outside this story.** OI-16, G-4, FLUENT-APP-1, UX, Product and Architect decisions are outside the Story 13.6 acceptance criteria and remain unresolved with their owners. Ordinary-runtime and full-topology AppHost readiness also keep their earlier attribution.

**Cleanup.** All owned Windows processes are stopped and the Owner's NVDA has exited. Ports 5070 and 9516 are closed. Only this spec, the result and `../../../deferred-work.md` change, and nothing is staged, committed or pushed.


## Heading-reflow review patches implemented — 2026-11-14

The full 1,967-line primary spec and both frontmatter context files were loaded before work. All seven pending heading-review patches are implemented on root `b76cfb91bae1dff34bea126865c4b10a9a69a0eb` plus `git diff --binary HEAD -- src tests` SHA-256 `f866fd13770cb12848f9c962168bd7acf0d5a352252c379549ee2c28de5fd748`. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#heading-reflow-review-patches-and-bounded-verification--2026-11-14) records exact commands, report/source hashes, failed attempts and current limits.

`fc-keyboard.js` retains a default-threshold, implicit-root IntersectionObserver on the focused route heading across input releases, until focus leaves or the filter is disposed. Both resize paths require its preceding intersection state; a heading first encountered after registration remains eligible until observed. Pointer input also cancels its pending animation frame, and Ctrl+wheel preserves the resize watch. Existing key releases and ordinary-control focus handling remain intact. The browser spec adds pointer/programmatic scrolling, every input's later window-resize check, pre-registration focus and Ctrl+wheel controls. The rationale receives only the dated runtime correction and shared Light/Dark-height clarification.

The final relevant browser selection passes **60/60** (20 per engine), two workers, zero retries/failures/skips/flaky cases. The unchanged module against the final fixtures produces **20 passed / 22 expected failures**. Removing only the window-resize listener or the pointer resize-watch release produces **three expected failures each**, proving both new controls. Debug Counter builds have zero warnings/errors; TypeScript passes. Home/type default/spacing short-viewport geometry and zero extra focus events remain covered without helper or threshold changes.

Pinned Firefox's fixed-position synthetic scrollport leaves implicit-root intersections at their pre-scroll coordinates after Ctrl+Home/wheel despite offscreen DOMRects and captures. Both failed 58/2 runs, the polling failure and instrumented diagnostics remain retained. Changing only the fixture's positioning to absolute passes the two focused Firefox cases while preserving real native input, focus, offscreen geometry, native intersection delivery and zero resize reveal calls. No Firefox skip or production fallback is added. This fixed-scrollport limitation is not certified resolved; no actual-zoom, native-AT, complete browser/state-artifact, visual, broad .NET, hosted or full-topology qualification is inferred.

Exact-target Aspire compilation has one MSB3277 warning and zero errors, but startup exits **2 / AppHost 134** because redirected build output makes `ProjectMetadataPaths` resolve an absent `/tmp/references/...` project. The standalone Counter fallback runs its ordinary net11.0/ASP.NET Core 11.0.0 Test runtime, without roll-forward. All jobs use `run-with-temp`; disposable copies/build outputs stay under its private TMPDIR, with raw logs/reports external. All owned jobs and the host are stopped and awaited; private trees are removed, port 5070 is closed and exact-target Aspire is absent.

Only the keyboard module, existing responsive browser spec, rationale and two owning story records change. All 24 specimen PNGs, helpers, frozen intent/baseline, earlier manual reports/waiver, eighteen human boxes, D2/D3/O2 dispositions and independent gates remain preserved. The Owner amendment applies only to `c24a7a27`; it is not extended to this changed keyboard source. Primary/sprint remain **in-progress** pending current-candidate acceptance and review. Nothing is staged, committed, pushed or published.

Final global story validation, visual governance, TypeScript, whitespace and original-history/checkbox/CRLF/PNG/dependency/index/cleanup preservation checks pass. The initial preservation harness used a guessed sprint key and failed its assertion; the corrected harness verifies the existing `13-6-i-ux-e-verify-responsive-and-assistive-accessibility` key, with no tracking edit. Both attempts remain external.


## Owner acceptance extended to the committed heading-reflow candidate — 2026-11-14

Jérôme Piquot, Owner, answered **"yes"** to: "Do you extend your previous native-evidence, zoom, and WebKit acceptance to `504778cd`, retaining the existing exceptions and post-v1 deferrals? This would reuse the earlier native evidence." The preceding report identified the current 29 evidence-test passes, TypeScript and story-validation passes, and the recorded 60-case browser selection whose source hashes match the commit.

The accepted candidate is `504778cd316fe49f2c02f154200c63f6d09adf10`. This explicitly extends the earlier c24a7a27 native-evidence/manual-criterion amendment, AE-02/MAN-136-ZOOM evidence acceptance and WebKit system-palette capability exception to that committed candidate. Earlier native NVDA/Firefox and actual-zoom results are reused at their original executed inputs; no new native session, human observation, actual-zoom run, WebKit system-palette paint or hosted result is claimed. D2/D3/O2 dispositions and JAWS/Chrome, VoiceOver/Safari, physical tablet and physical phone post-v1 roadmap items retain their existing meanings. The eighteen detailed human boxes remain unchecked. The frozen original intent and baseline are preserved.

This decision supersedes the latest heading-reflow section's statement that the c24a7a27 amendment had not been extended. It does not resolve the separately recorded Firefox fixed-position synthetic-scrollport intersection limitation or grant independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect or full-topology approval. The existing 60-case browser result and fresh 29-test/TypeScript/story-validation checks support the heading-reflow implementation; independent Build review follows. Primary status is now `in-review`; sprint remains `in-progress` until the workflow's completion transition. No product source, tests, dependencies, snapshots, staging, commit or push is part of this acceptance record.


## Heading-visibility ordering refinement tasks — 2026-11-14

These tasks supplement the approved visible-heading decision and supersede only the insufficient cached-intersection details of its non-frozen implementation. Existing checked tasks and historical evidence remain preserved. Use run-with-temp for every disposable build/test job; keep scratch copies/outputs under its private TMPDIR, retain useful logs externally, and await owned children before cleanup.

- [x] HR8 — src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js and tests/e2e/specs/responsive-accessibility.spec.ts: prevent stale preceding IO from undoing a programmatic scroll when scroll and ancestor resizing happen in one task. Add a real-ResizeObserver regression with no synthetic window event and a corresponding immediate-window-resize regression, without waiting for fresh intersection before the triggering resize. Preserve layout-only reveal even if reflow itself moves the focused heading out of view. Reuse existing ownership/geometry where suitable; do not solve this by cancelling every scroll or checking only post-reflow geometry.
- [x] HR9 — same JS/spec: treat an edge-adjacent zero-area heading as offscreen for a later resize. Cover the exact boundary, then a genuine return into view followed by resize, so a zero-threshold delivery gap cannot permanently disarm recovery. Preserve the allowed initial true default until first observation, without adding a timing heuristic or changing canonical accessibility thresholds.
- [x] HR10 — same JS/spec: begin observing an already focused route heading during filter registration. Extend the pre-registration case with a later fully offscreen scroll before its first window resize, while retaining the existing visible pre-registration positive and disposal coverage.
- [x] HR11 — tests/e2e/scripts/a11y-state-evidence.mjs and its existing .test.mjs: require positive systemFocus box width/height and three finite numeric theme RGB channels in [0,255]. Add direct malformed/zero/reversed/channel cases to the existing evidence fixtures, preserving valid Chromium/Firefox evidence, the explicitly attributed WebKit capability path and authoritative attempt/snapshot checks. Do not expand normalFocus/phase rules already rejected in R4-B6.
- [x] HR12 — Run red controls against the current committed module, then the affected heading/focus browser selection on all three engines, the changed Node evidence suite and TypeScript. Build the Counter host in Debug with disposable artifacts under TMPDIR if needed; preserve the existing ordinary-AppHost redirected-metadata limitation rather than changing that independent infrastructure. Record exact commands/counts, source/report hashes and failures in this spec and 13-6-accessibility-result.md; stop and await owned jobs. Do not repeat unrelated broad suites or claim new native/zoom/hosted/human evidence.

Given a focused heading that a programmatic scroll removes from view, when an ancestor changes size or a window resize happens before fresh IO delivery, then there are zero reveal calls and the scroll position stays where the operator/application placed it. Given an edge-adjacent heading with zero visible area, when resizing occurs, then it remains offscreen; after it genuinely re-enters view, later reflow remains eligible. Given focus before registration, when observation has settled and later scrolling removes the heading, then the first resize does not reveal it. Given layout-only Home/type reflow with default/combined spacing, when the heading retains focus, then the unchanged full-target/ring geometry passes without another focus event. Given malformed focus/RGB facts, when retained evidence is validated, then it is rejected while valid existing packets remain accepted.

The Owner's explicit yes remains bound to committed 504778cd. This refinement creates a changed-source candidate and does not silently extend the native-evidence/zoom/WebKit amendment. D2/D3/O2, post-v1 items, eighteen human inventory boxes and independent gates remain intact; story/sprint stay in-progress through re-derivation.


## Heading-visibility ordering refinement implemented — 2026-11-14

HR8–HR12 are implemented on root `504778cd316fe49f2c02f154200c63f6d09adf10` plus `git diff --binary HEAD -- src tests` SHA-256 `56da1c9b9acc6947f4d534993c02040dcc53c9ea31de01b9cf45a0d6cd8c243d`. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#heading-visibility-ordering-refinement-and-bounded-verification--2026-11-14) records exact commands/environments, all four raw source hashes, every report hash, retained failures, runtime attribution and limits. Raw logs/scripts/reports remain local at `/home/administrator/.local/state/frontcomposer/heading-ordering-20261114-syifgkr5/`.

`fc-keyboard.js` reconciles current ancestor scroll offsets against preceding heading/clip geometry before both resize paths. Positive intersection area rejects zero-area edge adjacency; scroll-derived visibility permits a genuine return without another zero-threshold callback. Registration observes an already focused heading while preserving the initial true default. Measured layout changes preserve preceding eligibility through early offscreen IO delivery, and snapshots refresh after a fully visible reveal, preserving the accepted layout-only behavior. Input releases, Ctrl+wheel, focus ownership and disposal remain intact. The evidence validator adds only positive measured systemFocus dimensions and three finite numeric RGB channels in [0,255], with malformed/zero/reversed/channel controls and Chromium/Firefox positives; existing WebKit capability and final-attempt/snapshot authority pass unchanged.

The committed-module red control is **3 passed / 12 expected failures**, four defects per engine. Final affected heading/focus selection passes **75/75**, 25 per engine, two workers, zero retries/failures/skips/flaky cases. The final six-case type-heading confirmation passes; Node red is **29 passed / two new failures**, then final Node is **31/31**; TypeScript exits 0. Debug Counter build passes with zero warnings/errors; its source-backed served static module matches final JS. Ordinary net11.0 / ASP.NET Core 11.0.0 Test fallback needs no roll-forward.

Retained initial fixture runs fail 15/15 because three positive rings lacked horizontal clearance alongside twelve demonstrated defects. The first correction used the wrong working directory; its FileNotFoundError and unchanged repeated failures remain recorded. Corrected 8px horizontal margin preserves the exact vertical boundary. The initial unused-parameter TypeScript error and diagnostic setup mistakes are retained. Expanded implementation attempts retain **69 passed / six type-heading failures**, then **73 passed / two WebKit failures**: premature snapshots confused intermediate 32px scrollport clamping with application scrolling, and WebKit delivers offscreen IO before later RO. The final correction and 75-case pass preserve those failures rather than replacing their attribution.

Exact-target Aspire compilation has one MSB3277 warning / zero errors, but startup exits **2 / AppHost 134** on the existing redirected-metadata missing `/tmp/references/...` project path. Describe/stop confirm no running target; no infrastructure change or full-topology pass is inferred. All disposable jobs use `run-with-temp`, retain private TMPDIR/TMP/TEMP, and are stopped/awaited before cleanup; host scratch is removed and port 5070 is closed.

No new actual zoom, native AT, human, hosted, complete state-artifact/visual or broad .NET qualification is claimed. The Owner's yes remains bound to committed 504778cd; acceptance of this changed candidate remains open. D2/D3/O2, post-v1 items, eighteen human inventory boxes, independent gates, original frozen intent/baseline and historical evidence remain preserved. Only the keyboard module, existing responsive spec, evidence validator/test and two owning records change. Primary/sprint remain **in-progress**. Nothing is staged, committed, pushed or published.

Final `run-with-temp python3 eng/validate-story-artifacts.py` and `git diff --check` pass. Original-history/frozen-block/five-checkbox-only/CRLF checks, all 24 PNGs, helper/dependency preservation, empty index and primary/sprint in-progress pass. Both private TMPDIR trees are removed, the owned host PID is absent, port 5070 is closed, and exact-target `run-with-temp aspire describe --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json` confirms no running AppHost. No unrelated broad suite was repeated.


## Final review patches and parent verification — 2026-11-14

**Candidate and state.** Parent verification binds root `504778cd316fe49f2c02f154200c63f6d09adf10` plus `git diff --binary HEAD -- src tests` SHA-256 `1574521e05b1a157e8d73d3b34e62a8397fd241f3f746f343802f7f86e28c698`. All nine changed source/test raw hashes, exact argv/cwd/exits, served-module hashes and reports are retained in `/home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406/parent-final/verification-summary.json` and `/home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406/parent-final/commands.json`. The implementation and independent Build review are complete; primary is `in-review` and sprint remains `in-progress` pending the final changed-candidate evidence decision. The Owner's earlier yes is bound to committed 504778cd, not this changed source.

**Changes.** HR8–HR12 preserve prior layout visibility while reconciling actual scroll offsets, reject zero-area heading intersections, initialize observation for pre-existing focus, and validate positive focus rectangles/numeric RGB channels. The five final direct review patches recheck queued heading visibility at execution, place the existing grid-generation guard before metrics cleanup, exclude visibility:hidden dialog candidates, end the banner's actually claimed transition family, and honor the existing JUnit output override. No public API, canonical accessibility helper/threshold, theme, dependency, approved snapshot or AppHost infrastructure change is made.

**Review.** Both three-layer rounds completed before their findings were triaged individually (12 then 11 findings). All five H3 direct patches are applied and parent-verified. Existing carried verdicts are preserved. Five new independent follow-ups were appended: Story 13.7 equivalent-target geometry and audit counts, session-cache-loss authentication, destructive-confirmation Cancel policy, and the DEBUG-only CI diagnostic/baseline conflict. These are pre-existing independent capabilities; no duplicate carried ledger entry is created. The full original-baseline diffs are retained, but detailed reviewer coverage is selective over the current changes and direct callers, not an exhaustive audit of 2,126 historical files.

| Parent verification | Result |
| --- | --- |
| Shell.Tests + referenced Counter Debug build | Exit 0; zero warnings/errors |
| FcExpandedRowHiddenBannerTests via built xUnit v3 DLL | 41 passed; zero failed/skipped, including single/co-mounted same-identity episode return |
| Affected heading/input/disposal/dialog/grid browser selection | 90 passed: 30 each Chromium/Firefox/WebKit; zero retries/failures/skips/flaky/runner errors |
| Full Node evidence/CLI suite | 32 passed; zero failed/skipped |
| TypeScript | Exit 0 |
| Independent parent queued-frame reproduction after patch | All three engines preserve 900 and focus; prior probes returned 400 |

The final browser JSON SHA-256 is `b1dc7dea6bc252cfa99efb868d1b8728a24e7e83fcab0d39509bfa397e64d184`. Parent command is `run-with-temp python3 /home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406/parent-final/verify.py /home/administrator/.local/state/frontcomposer/review-story13-6-20261114-1794660361406/parent-final`, from the repository root. It builds the individual Shell test project with Debug, serialized MSBuild, private TMPDIR artifacts and disabled build servers; invokes its built DLL with `-class *FcExpandedRowHiddenBannerTests -parallel none`; runs the full Node evidence suite and TypeScript; then uses the ordinary net11.0/ASP.NET Core 11.0.0 Counter Test fallback. The three HTTP-served JS modules match source byte-for-byte. The exact focused Playwright regex/argv is in commands.json; it includes the prior 75 cases, three new review regressions per engine, and existing row-metric positives. It uses two workers, zero retries and configured reporters, with raw/HTML output retained externally.

**Controls and attribution.** The implementation follow-up at `/home/administrator/.local/state/frontcomposer/heading-review-fixes-20261114-wzjx3ivv/` retains nine pre-fix browser failures, the custom-JUnit failure, 33 focused browser passes, 41 component passes and seven CLI passes. The earlier refinement's 29/2 Node red, 12 browser defect failures/three positives, 69/6 and 73/2 intermediate preservation failures remain at their original inputs. The parent 90/41/32 results are fresh final-source evidence; earlier 60/75/browser/native/visual/hosted results are not relabelled as new runs.

**Matrix and limits.** Changed focus/scroll behavior has the executed 90-case lane; missing-item single-owner/return behavior has the executed component class; evidence guards have the full Node/CLI lane. Other unchanged AE surface/media/contrast/visual coverage retains its earlier documented candidate attribution. Actual zoom, native NVDA/Firefox, heard speech/human observations, complete state-artifact/visual selection, broad .NET, hosted CI and full topology were not repeated. D2/D3/O2, the WebKit system-palette limitation, historical Firefox fixed-scrollport limitation, post-v1 pairings and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates retain their meanings. The current native-evidence/zoom/WebKit reuse amendment still needs an explicit Owner extension to this exact changed-source candidate before terminal completion.

**Preservation and cleanup.** The frozen original intent/baseline, historical failed attempts, prior manual reports/waiver, eighteen unchecked detailed human boxes, all 24 approved specimen PNGs and unchanged helper/dependency inputs are preserved. Parent host PID 1307248 is stopped and awaited, port 5070 is closed and its private TMPDIR is removed. All review readers finished before their private diff workspaces were cleaned; useful full diffs and logs remain external. No staging, commit, push or publication was performed for this refinement. The workflow's final status/commit transition remains pending the Owner decision.


## Push integration verification — 2026-11-14

The request to push all changes authorizes publication; it does not extend the pending native-evidence acceptance. The original two local commits were rebased onto remote main `27257028f658cd6fa56f407ed60ce21cf643cfa7`; retained range-diff confirms both patches are unchanged. The tested integrated source is `13b382bc721cbe2f835bf0f724796e6f825175f0`, combining the existing accessibility fixes with upstream native-dialog readiness and route/skip-link work.

Fresh post-rebase verification passes **159 browser cases** (53 per Chromium/Firefox/WebKit, zero retries/failures/skips/flaky cases), **41 banner component tests**, **32 Node evidence/CLI tests**, TypeScript and an individual Debug Shell.Tests/Counter build with **zero warnings/errors**. The browser lane combines the prior 90 affected cases with the full route-skip-links spec. Exact commands, source/served-module hashes, logs and JSON reports are `/home/administrator/.local/state/frontcomposer/push-story13-6-20261114-1794675910261/verification/verification-summary.json` and `/home/administrator/.local/state/frontcomposer/push-story13-6-20261114-1794675910261/verification/commands.json`; browser report SHA-256 is `2c42dc92beea1a0f9b77fa45379fc0ec5263e82b334878c9fb7eab249e5c7c4c`. All jobs use run-with-temp and private TMPDIR artifacts. The owned Counter host is stopped and awaited, and scratch is removed.

Earlier candidate/Owner decisions and 90/41/32 results retain their original input attribution; they are not rewritten to the rebased history. No new native AT, actual zoom, human, full state-artifact/visual, hosted or full-topology qualification is claimed. Primary remains **in-review**, sprint **in-progress**; D2/D3/O2, WebKit capability limits, post-v1 deferrals, independent gates and the final changed-candidate Owner decision remain intact. This integration note changes documentation only; subsequent publication metadata must preserve the tested source inputs.


## Current committed-candidate verification — 2026-11-15

Resumed the completed implementation/review at clean main `bca9dff291ce42c57516598732340a80703dfb6d`. All ten source/test inputs in the previous 13b382bc verification receipt still match byte-for-byte. Later committed generator, build and dependency changes remain separately identified; previous native, full-matrix, visual and hosted results keep their original attribution. No implementation patch or new review finding is introduced.

Fresh verification passes **159 browser cases** (53 each Chromium/Firefox/WebKit; zero failures/retries/skips/flaky cases), **41 banner component tests**, **32 Node evidence/CLI tests**, **10 generated typed-field/description tests**, TypeScript and both individual Debug builds with zero warnings/errors. Exact commands, hashes, reports and cleanup are in `/home/administrator/.local/state/frontcomposer/resume-story13-6-20261115T100853Z`; the [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#current-committed-candidate-verification--2026-11-15) records the scope.

The owned Counter host is stopped and awaited, its private TMPDIR is removed and port 5070 is closed. Existing independent review dispositions are reused for the unchanged accessibility correction. The final native-evidence/zoom/WebKit reuse extension remains an explicit Owner decision for this current candidate; no new native AT, actual zoom, human observation, full state-artifact/visual, hosted or topology qualification is claimed. D2/D3/O2, post-v1 deferrals, eighteen unchecked human boxes and independent gates are preserved. Primary remains in-review and sprint in-progress. Nothing is staged, committed or pushed.


## Owner acceptance and workflow completion — 2026-11-15

The Owner answered **"yes"** to: "Do you extend your previous native-evidence, zoom, and WebKit acceptance to `bca9dff2`, retaining existing exceptions and deferrals?" The accepted candidate is `bca9dff291ce42c57516598732340a80703dfb6d`. This explicitly extends the earlier native-evidence/manual-criterion amendment, AE-02/MAN-136-ZOOM evidence reuse and WebKit system-palette capability exception to this candidate. The preceding current-candidate verification supplies 159 browser, 41 banner component, 32 evidence/CLI and 10 generated-field/description passes, passing TypeScript and zero-warning/error Debug builds.

Earlier native NVDA/Firefox, actual-zoom, full-matrix, visual and hosted results retain their original executed inputs. No new human observation, native session, actual-zoom run or unsupported WebKit paint is asserted. D2/D3/O2 dispositions, JAWS/Chrome, VoiceOver/Safari, physical tablet/phone post-v1 deferrals and eighteen unchecked human-observation boxes remain preserved. OI-16/G-4/FLUENT-APP-1/UX/Product/Architect and full-topology decisions retain their separate owners and meanings.

This decision supersedes the preceding current-candidate acceptance-pending statements. The implementation and independent Build review were already complete; primary status is now **done**, with the sprint entry moved to **review** as required by Build step 5. Epic 13 and independent gates are unchanged. This completion changes only the two owning records and sprint metadata; accepted product/build/dependency inputs are unchanged. The workflow creates a local completion commit and performs no push.


## H3 patch-delta corrections and bounded verification — 2026-11-15

The full 2,181-line primary spec and both frontmatter context files were loaded before this correction. The three reopened H3 patch-delta action items are implemented on root `0d065fceb2bfca9999307cb864a3f93392fb3400` plus `git diff --binary HEAD -- src tests` SHA-256 `f8e093908235af245288534af9f819f80fe371893d6f34a3eb6cd8da2b7c99e5`. The [leading result](../../../archive-v6/build-records/13-6-accessibility-result.md#h3-patch-delta-corrections-and-bounded-verification--2026-11-15) records exact commands, source/report hashes, red controls and runtime limits. The Owner acceptance remains bound to `bca9dff291ce42c57516598732340a80703dfb6d`; it is not extended to this changed-source candidate.

- H4-AA01: only the window-resize and ancestor-ResizeObserver callers pass the internal `resizeRecovery` flag. Their queued frames retain the execution-time visibility recheck; initial focusin reveals remain unconditional. The new frame-scheduled offscreen-heading regression fails against the unchanged module in all three engines (zero reveals instead of one), while the new held native-ResizeObserver regression passes its three preservation controls. After correction both pass, alongside the existing window-held-frame, same-task scroll, edge-return, layout-only reflow, Home/type spacing, input and disposal cases.
- H4-VG01/H4-BH02a/H4-AA03a: the single/co-mounted theory now exercises production inputs: missing("same") → filter-hidden (`IsMissing=true`, `IsHiddenByFilter=true`, "other") → present → missing("same"). Both rows assert exactly two missing messages. Removing only the family-change condition from a private compile copy causes both rows to fail; the repository's production C# is unchanged.
- H4-BH10/H4-EC07/H4-AA04: the Node fixture writes the default JUnit file without setting `FC_E2E_JUNIT_PATH`; it clears an inherited override for default cases and sets it only for the existing custom-destination case. The full suite retains that custom-path coverage.

Fresh results: **84 browser passes**, 28 per Chromium/Firefox/WebKit, zero failures/retries/skips/flaky/runner errors; **43 banner component passes**; **32 Node evidence/CLI passes**; TypeScript exit **0**. The individual Debug Shell.Tests build, including referenced Counter.Web, has zero warnings/errors; the private mutation build also has zero warnings/errors, followed by its expected two failing tests. Browser red is three expected failures/three positive controls. Browser JSON SHA-256 is `b7d7a77e6e379f4957d98df54ce8a13e58d2baf4cb8ed0af849630d59ad5e444`.

Main command, from the repository root: `run-with-temp python3 /home/administrator/.local/state/frontcomposer/h4-review-fixes-20261115T114716Z/verify.py /home/administrator/.local/state/frontcomposer/h4-review-fixes-20261115T114716Z`. The runner pauses after the unchanged-module browser red control; the scoped JS correction is then applied and the runner receives `continue`. Exact child argv/cwd/exits, served/source hashes, XML/JSON/HTML reports and logs remain in that local directory. The ordinary net11.0/ASP.NET Core 11.0.0 Counter Test runtime serves all three checked JS modules byte-for-byte from source; no roll-forward override is used. All disposable compile inputs/outputs are under run-with-temp's private TMPDIR; useful logs are retained outside it.

Pre-edit exact-target Aspire start compiles with one MSB3277 warning/zero errors, then exits **2 / AppHost 134** on the existing redirected-metadata missing `/tmp/references/...` project path. Describe/stop confirm no running target. This limitation is retained; no AppHost infrastructure correction or topology pass is inferred. The owned Counter PID 3330154 is stopped and awaited (exit 0); its private scratch tree is removed and port 5070 is closed.

Only the keyboard module, three existing test files and the two owning records change. Original frozen intent/baseline, all earlier records, accepted snapshot/helper/dependency inputs, D2/D3/O2 dispositions, post-v1 deferrals, eighteen unchecked human boxes and independent gates are preserved. No new actual zoom, native AT, human observation, full state-artifact/visual, broad .NET, hosted CI or full-topology qualification is claimed. Primary/sprint remain **in-progress** pending independent review and the changed-candidate Owner extension. Nothing is staged, committed, pushed or published.

Final `run-with-temp python3 eng/validate-story-artifacts.py` and `git diff --check` pass. Historical spec bytes are preserved except the three completed action-item checkboxes and this appended record; all prior result bytes, all 24 approved specimen PNGs, helper/dependency inputs and CRLF remain intact. `preservation-cleanup.json` records the empty index, private-tree removal, stopped/awaited host, closed port 5070 and unchanged in-progress primary/sprint states. Exact-target Aspire describe confirms no running AppHost.


## H4 corrections: independent review and final parent verification — 2026-11-15

All three reopened action items and the independent review's H5-P1 scheduling correction are implemented. Independent Build review is complete. Primary is **in-review** and sprint remains **in-progress**, pending only the changed-candidate Owner extension for this bounded build. Earlier native/zoom/WebKit acceptance remains bound to `bca9dff291ce42c57516598732340a80703dfb6d`.

**Final candidate:** root `0d065fceb2bfca9999307cb864a3f93392fb3400` plus `git diff --binary HEAD -- src tests` SHA-256 `ca8ee81090953b344c8b9f4087424d89cd129f488de7b748047dc866c5ab49e1`. The four changed source/test raw hashes and all three HTTP-served JS hashes are retained in local `parent-final/verification-summary.json`. The final pending-initial-focus marker preserves an already queued reveal when a same-target resize callback arrives; execution, pointer/key/wheel cancellation and disposal clear the marker. Both the simple frame-focus regression and same-frame ancestor-resize variant remain. The latter fails in all three engines before the correction; the narrow corrected source-import lane passes **33/33**. Earlier temporary test-config/ready-marker setup failures remain separately retained.

Fresh parent verification passes **168 browser cases** (**56 each Chromium/Firefox/WebKit**, zero failures/retries/skips/flaky/runner errors), **43 banner component cases**, **32 Node evidence/CLI cases**, and TypeScript. The individual Debug Shell.Tests build, including Counter.Web, has **zero warnings/errors**. The final browser lane covers all changed heading/resize/input/disposal paths, existing dialog/grid controls, and the complete route/skip-link spec. Browser JSON SHA-256: `cbf968f8614df5d768a4c32a8dd327bd25bec733a44c9a8227e4a8c09b802c0d`.

Exact command from the repository root: `run-with-temp python3 /home/administrator/.local/state/frontcomposer/h4-review-fixes-20261115T114716Z/parent-final/verify.py /home/administrator/.local/state/frontcomposer/h4-review-fixes-20261115T114716Z/parent-final`. Its `commands.json` records exact child argv/cwd/exits; XML/JSON/HTML reports and logs remain in that directory. Final served keyboard/focus/grid modules match the tested source byte-for-byte. The owned Counter host is stopped and awaited, port 5070 is closed, and private TMPDIR build output is removed.

All three independent layers completed before each of eleven findings received its own triage row. One direct patch (H5-P1) is applied and parent-verified; two separate Story 13.7 target-inventory follow-ups are appended to the existing ledger. Carried findings retain their prior dispositions. The original-baseline diff is preserved in full; detailed review coverage is selective over this resumed delta/direct callers, not an exhaustive audit of its 2,191 historical changed files. No new review loopback or product decision was needed.

The first parent frozen-block audit compared Git LF blob bytes with working CRLF bytes and failed that harness assertion; the corrected line-ending-normalized comparison passes, with both attempt records retained locally. Frozen intent, original baseline, historical evidence, approved images/helpers/dependencies, D2/D3/O2, post-v1 deferrals and eighteen unchecked human boxes are preserved. The pre-edit Aspire redirected-metadata startup failure remains separately recorded. No new native AT, actual zoom, human observation, complete state-artifact/visual, broad .NET, hosted or full-topology qualification is claimed. Independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates keep their meanings. No staging, local commit or publication occurs before the pending changed-candidate acceptance decision.

Pending Owner question: "For Story 13.6, do you extend your previous native-evidence, zoom and WebKit acceptance to the verified candidate `0d065fce + ca8ee810` (base commit plus source-patch SHA-256), retaining existing exceptions and post-v1 deferrals?" The full candidate identifiers are above. Build steps 3–4 and final parent checks are complete; step 5's terminal status/commit transition waits for this answer. No answer or acceptance is inferred from elapsed time.

## Owner acceptance of H4 corrections and workflow completion — 2026-11-15

The Owner answered **"yes"** to: "Do you extend prior native-evidence, zoom and WebKit acceptance to `0d065fce + ca8ee810`, retaining existing exceptions and deferrals?" This explicitly extends the existing native-evidence/manual-criterion, AE-02/MAN-136-ZOOM reuse and WebKit capability acceptance to root `0d065fceb2bfca9999307cb864a3f93392fb3400` plus source/test patch SHA-256 `ca8ee81090953b344c8b9f4087424d89cd129f488de7b748047dc866c5ab49e1`. The accepted source hashes still match the final parent verification; no product/test input changes accompany this decision.

The three reopened actions and H5-P1 are complete, and independent review and final verification pass: **168 browser / 43 banner component / 32 Node evidence tests**, TypeScript, zero-warning/error Debug Shell.Tests/Counter build, story validation and whitespace checks. Two separate Story 13.7 inventory follow-ups remain recorded. Earlier native AT, actual zoom, human, full-matrix/visual, hosted and full-topology evidence retains its executed inputs; no new such run is claimed. D2/D3/O2, existing exceptions, post-v1 deferrals, eighteen unchecked human boxes and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates retain their meanings.

This decision supersedes the preceding pending-acceptance statements for the exact candidate above. Primary status is **done**; the sprint entry moves to **review** under Build step 5. The frozen original intent and baseline, historical evidence and earlier decisions are preserved. Completion metadata does not change the accepted source inputs. The workflow creates a local completion commit and performs no push.

## H6 review patches and bounded verification — 2026-11-15

The H4-correction delta review's two patches are applied; both change test files only, and no production C# or JS changes.
- **H6-VG01/H6-BH05/H6-AA01:** `responsive-accessibility.spec.ts` adds a looped `${input} cancellation of a held initial heading frame keeps later window resize recovery` test over `pointer`, `wheel` and `PageDown`.
  - It holds only the initial frame the real focus handler issues and sends synthetic input, so the heading stays on screen without native scrolling.
  - It asserts that the held frame was cancelled and nothing was revealed. A window `resize` must then re-arm a reveal.
- **H6-BH01/H6-EC05/H6-AA03a:** the co-mounted row of `MissingFilterHiddenPresentAndSameMissingIdentityStartsFreshSpeechAfterFinalOwner` now moves the non-final owner through filter-hidden → present → missing("same") while `second` stays missing. It asserts the missing cue is still spoken only once.

**Candidate:** root `b22be84bdbb23d9263a8835496ad0c95adf1843f` plus `git diff --binary HEAD -- src tests` SHA-256 `31b7fe31ff295d858b8da204f17f81eb9b8d3d09790bbb735f88db64faaab7f5`. `fc-keyboard.js` is unchanged (SHA-256 `1b464873…`), and the Counter Test host served it, `fc-focus.js` and `fc-datagrid.js` byte-identical to source.

**Green results:**
- **Browser:** 177 cases, 59 each in Chromium, Firefox and WebKit, with zero failures, retries, skips or flaky results. The lane is the prior parent-final heading/resize/input/disposal, dialog, grid and route-skip-link lane plus the three new rows. Browser JSON SHA-256: `b287144d1bddf78fa0e324c82394c816f8cb0e64177518205ea1008e3dc2ef18`.
- **Banner component:** 43 cases pass.
- **Node evidence/CLI:** passes.
- **TypeScript:** exit 0.
- **Build:** the individual Debug Shell.Tests build, which includes Counter.Web, exits 0.

**Red controls** never mutate the checkout:
- **Ownership mutant:** a private compile override drops `!_claims.ContainsKey(...)` from `EndTransitionEpisode`, so an episode ends at any claimant's exit.
  - With the patched test, the co-mounted row fails (2 missing cues instead of 1) and the single row passes.
  - With the HEAD test, both rows pass, which confirms the pre-patch gap.
- **Keyboard mutants:** a private copy of `tests/e2e` serves the module through Playwright route interception.
  - A control run serving the unmodified module passes 9/9.
  - Deleting only the `recordPointer`, `cancelResizedFocus` or navigation-key `pendingInitialFocus = null` makes that row fail in all three engines at the re-arm assertion (3/3 each).
  - Every red row was served through the interception.

**Command:** run from the repository root, `run-with-temp python3 /home/administrator/.local/state/frontcomposer/h6-review-patches-20261115/verify.py /home/administrator/.local/state/frontcomposer/h6-review-patches-20261115`. That directory's `commands.json` and `verification-summary.json` record the exact child argv, cwd, exit codes and hashes; the reports and logs stay there.
- **First attempt:** it stopped when the HEAD-test red build hit CA1707. The scratch copy sits outside the repository's `[tests/**.cs]` CA1707 `none` glob. The retained `attempt-1/` records this; the rerun mirrors that suppression for the private build only.
- **Cleanup:** the Counter host was stopped and awaited (exit 0), port 5070 is closed, and both private TMPDIR trees are removed.

**Not claimed:** no new native AT, actual zoom, human observation, full state-artifact/visual, broad .NET, hosted CI or full-topology run. All earlier evidence, dispositions, exceptions, post-v1 deferrals, the eighteen unchecked human boxes and the independent gates keep their meanings.

The earlier Owner acceptance is bound to `0d065fce + ca8ee810` and does not cover this changed-test candidate. Nothing has been staged, committed or pushed.

## Owner acceptance of the H6 review patches and code-review completion — 2026-11-15

The Owner answered **"Yes, extend"** to: "Do you extend your previous native-evidence, zoom and WebKit acceptance to b22be84b + 31b7fe31, keeping the existing exceptions and post-v1 deferrals?"

This extends the existing native-evidence/manual-criterion, AE-02/MAN-136-ZOOM reuse and WebKit capability acceptance to root `b22be84bdbb23d9263a8835496ad0c95adf1843f` plus `src`/`tests` patch SHA-256 `31b7fe31ff295d858b8da204f17f81eb9b8d3d09790bbb735f88db64faaab7f5`. Production sources are byte-identical to the previously accepted candidate, and the change adds test assertions only.

Both H6 patches are fixed and verified. No decision-needed, deferred, or unresolved high/medium finding remains, and the 17 rejected findings keep their recorded verdicts. The primary status remains **done**, and the sprint entry moves from **review** to **done** under code-review step 6. Earlier evidence, D2/D3/O2, existing exceptions, post-v1 deferrals, the eighteen unchecked human boxes and the independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect gates keep their meanings. Nothing has been staged, committed or pushed.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md).

**Traces:** R3, R4, R7, R8. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As an operator using zoom, text spacing, keyboard navigation, forced colors, reduced motion, or assistive technology,
I want generated shell workflows to remain perceivable and operable,
So that accessibility does not depend on a preferred viewport or input mode.

**Canonical rows:** Implements/evidences AE-01 through AE-09 for every changed shell, navigation, tab, toolbar, projection, form, lifecycle, palette, and dialog surface. Preserves the compact `32px` default row metric, the `75rem` constrained measure, the nine `FcTypoToken` mappings with `TypographyMappingVersion = "3.1.0"`, and inherited Fluent component visuals (ux-design.md:49-55, :73-79, :128-132, :386-387). Authority: ux-design.md canonical rows (ux-design.md:394-395); DESIGN.md/EXPERIENCE.md supplement only and lose on conflict.

**Acceptance Criteria:**

**Given** a 320 CSS-pixel viewport (AE-01)
**When** every operation and overlay on each changed surface is exercised
**Then** there is no page-level horizontal scrolling and no content or operation loss, and only a labelled grid region and the tab strip may each own bounded, labelled horizontal scrolling
**And** reading and focus order stay logical and the selected tab and focus indicator stay visible.

**Given** browser zoom at 400% on a 1280 CSS-pixel reference viewport (AE-02)
**When** the AE-01 flows are repeated
**Then** the AE-01 outcome holds
**And** no control is clipped, no overlay is inaccessible, and no fixed-content trap exists.

**Given** WCAG 1.4.12 text-spacing overrides of line height 1.5×, paragraph spacing 2×, letter spacing 0.12×, and word spacing 0.16× the font size (AE-03)
**When** the same journeys run
**Then** there is no loss, clipping, overlap, or control truncation, and keyboard behavior stays equivalent
**And** compact grid rows are exactly `32px` only at default text settings, and expand or reflow without loss under AE-02 zoom and AE-03 spacing, so `32px` is never a clipping ceiling.

**Given** every pointer target on every changed surface, including skip, account, settings, and menu controls, Home cards and CTAs, rail, tabs, toolbar, grid and detail, forms, lifecycle and recovery actions, palette, dialogs, and the abandonment guard (AE-04)
**When** targets are inventoried and measured
**Then** each target is at least 24 by 24 CSS px or records exactly one Inline, Spacing, Equivalent, User Agent Control, or Essential exception; a Spacing exception proves that a 24 CSS-pixel-diameter circle centered on the undersized target intersects no other target or neighboring circle, and an Equivalent exception names a separate conforming control for the same function
**And** the evidence records the target, exception, measurement or equivalent control, rationale, and keyboard path.

**Given** keyboard traversal of each surface with sticky chrome, scroll regions, popovers, drawers, messages, and dialogs active (AE-05)
**When** each focus stop is reached
**Then** the entire target and its focus indicator are visible within the active viewport or scrollport
**And** focus is never behind app-owned content; this product floor is stricter than the WCAG 2.4.11 minimum and is asserted by e2e geometry.

**Given** each UX-VC-1 foreground/background pair in both active themes (AE-06)
**When** contrast is measured
**Then** normal text meets 4.5:1, large text meets 3:1, and meaningful non-text and focus boundaries meet 3:1 against adjacent colors
**And** Fluent-inherited pairs cite inheritance plus visual/conformance evidence, while every changed pair has computed-style proof.

**Given** `forced-colors: active` and `prefers-reduced-motion: reduce` emulation (AE-07, AE-08)
**When** status, lifecycle, navigation, reconnecting, and fresh-row states render
**Then** system color, text, border, icon, shape, and current-state cues survive without authored color or background images, non-essential transitions, pulse, and smooth scrolling stop, and state text/icon/shape and focus changes stay immediate
**And** expiry stays silent, and no hover-only or motion-only meaning is introduced.

**Given** the axe helper and the semantic DOM, keyboard, focus, and announcement-count assertions (AE-09)
**When** they run on each changed surface
**Then** axe runs with WCAG 2.2 AA tags (`wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`) in place of the current WCAG 2.1-only tag set, and product-specific assertions pass
**And** there are zero critical accessibility findings and no hover-only action.

**Given** the configured accent, typography mappings, rail widths, compact row height, constrained measure, and inherited Fluent component visuals
**When** light/dark, zoom, text-spacing, and contrast checks run
**Then** `--fc-color-accent`, if present, is only an alias of the active Fluent V5 accent role and never owns an independent seed or palette, the accent stays a thread rather than chrome fill, and the nine `FcTypoToken` mappings and `TypographyMappingVersion` 3.1.0 remain intact
**And** the 72px/48px rail widths and the `75rem` measure stay exact at default settings, and no legacy token, hard-coded semantic palette, custom type ramp, decorative theme, or fabricated numeric breakpoint is introduced.

**Given** behavior that automation cannot establish, such as actual screen-reader speech of focus-only and live-region paths and real-device zoom and reflow
**When** evidence is assembled for each changed surface
**Then** a manual assistive-technology and real-device pass is recorded naming the assistive technology, browser, and device combination, the surfaces and journeys covered, and each outcome
**And** automated evidence supplements but never replaces this required manual evidence, and missing manual evidence leaves this story incomplete.

**Given** existing bUnit/e2e accessibility lanes can deterministically prove a requirement
**When** evidence is assembled
**Then** those focused results are reused, and manual checks are limited to behavior that automation cannot establish
**And** one candidate-bound result references the evidence instead of duplicating it into new reports or workflows.

**Given** this story's AE-01 through AE-09 evidence exists
**When** the opt-in UX reviewer gate is reached
**Then** the gate runs on this story's evidence without waiting for results from UX-A through UX-F, or an explicit authorized skip is recorded, and every Critical/High finding receives a disposition
**And** owner decisions, including FLUENT-APP-1, Product approval, and G-4, are excluded from the reviewer disposition and stay with their named owners.

**Given** this story's implementation and evidence are complete
**When** readiness status is evaluated
**Then** OI-16, G-4, FLUENT-APP-1, and Product approval stay open and are not closed or inferred by this story
**And** each closes only through its own evidence record and owner decision (ux-design.md:356-359).

**Evidence policy (owner decision 2026-10-23; supersedes the 2026-10-21 storage amendment):** this story's results are recorded in its story/spec as commands, pass/fail counts, commit SHA and CI run link (PRD §7). Its committed evidence folders were removed and Stories 15.6/15.7 are superseded. Story 13.6’s completion record, AE-01–AE-09, manual assistive-technology/device evidence, and independent owner decisions retain their original meanings.

## Prior builds

Earlier records are indexed below with their criteria and verification; complete unchanged bodies remain in the archive to respect the repository file cap.

### 13-6-accessibility-result.md

[Unchanged archived record](../../../archive-v6/build-records/13-6-accessibility-result.md)

>
>
>
> The parent found a concrete identity gap after the successful runtime: the old runner hashed tracked diffs and explicit host/helper inputs but missed other nonignored untracked root source/configuration and ignored automatic MSBuild inputs. A real-Git fixture retained six pre-fix failures for an added Shell `.cs`/configuration and ignored `.csproj.user`/`.rsp`. The minimal guard now hashes relevant nonignored untracked root inputs, tracks automatic `.user`/`.rsp` diffs and refuses ignored automatic project/response configuration in the root and selected source repositories. Git bounds input enumeration and excludes generated/cache trees and nested reference checkouts. Refusal occurs before configuration and AppHost startup; a fresh identity recheck also runs immediately before the first owned start. Default gateway behavior is preserved.
>
> The refined Python suite passes **73/73**, covering untracked add/edit/remove drift, ignored automatic inputs in root/selected source, startup ordering and ignored build/scratch exclusions. Evidence: `/tmp/fc-mtls-final-gad9h52g/runner-untracked-inputs-before-fix.log`, `runner-untracked-inputs-after-fix.log` and `python-tests-refined-input-guard.log`. Read-only `source_inputs` plus stability recheck accepts the actual stable candidate: `refined-runner-source-inputs.json`, `refined-runner-input-attribution.json` and reproducible `verify-refined-runner-inputs.py` under that same evidence root. No current-runner full runtime pass is claimed.
>
> The original c2tg0uhi manifest and its full success remain tied to runner SHA-256 `12d57e83bb7cf59e7dfa37cfd8fed2193f719cc83ec27227967d35fcf34a40ad`; the refined runner is `9802261acdc6f89d8f57ba1d467d033fad4aa4f5cd7a69172351b99213f5b1bb`. All nine source revisions, native daprd and **27 listed product inputs** are unchanged; **33/34 listed files match the stable proof**, with only the runner changed. In main, **32/34** are byte-identical because the pre-existing Sample CRLF/LF exception also remains preserved and normalized-equal. The refined untracked map contains three existing source/configuration entries, each already explicitly hashed in the old manifest. Approved governance/guard/test changes alter the working-patch digest; they do not change AppHost/service code or binaries. The parent explicitly accepted focused/read-only verification for this identity/refusal-only correction and directed no new full rehearsal. Historical helper/runtime results retain their original attribution; the new guard has separate evidence. Parent audit/task/matrix and independent Build review remain pending.

### 13-6-canonical-platform-provenance-amendment.md

[Unchanged archived record](../../../archive-v6/build-records/13-6-canonical-platform-provenance-amendment.md)

>

### spec-13-6-adopt-reviewed-ci-workflow.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-adopt-reviewed-ci-workflow.md)

> title: 'Story 13.6: Adopt the Reviewed CI Verification Repair'
> type: 'chore'
> created: '2026-10-27'
> status: 'done'
> route: 'dispatch'
> review_loop_iteration: 0
> baseline_commit: '7ce37d1cfd62a7b0efc80ea7f7304a61d1308c8f'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/project-context.md'
>
>
> **Problem:** Shared CI consumes a Builds workflow predating the reviewed child-stdin and fresh/nonzero/passing-TRX repairs. Historical green CI does not establish execution of every configured project.
>
> **Approach:** Adopt already selected Builds `cad925260713718895282c69bcbdb8bc72e7b6a2` through existing exact-source policy and staged publication, then verify CI and Quality on the actual candidate.
>
> The user approved source review, policy-first CI adoption, commits/pushes and hosted verification on 2026-10-27: “yes I approve”. This supersedes earlier no-remote/no-commit restrictions for this bounded continuation. The proposal is summarized in the parent result's prepared CI adoption handoff.
>
>
>
>
> - Existing `tests/eng/test_workflow_source_closure.py`, `test_dependency_handoff.py`, `test_dependency_graph.py` and selected Builds `Tools/test-domain-workflow-test-platforms.ps1` pass.
> - Existing graph diff and draft-evaluator/create-ci validate the actual pin candidate against its earlier policy commit.
> - Story-artifact validation, diff/staged-file hygiene and pinned commitlint pass.
> - Hosted results record actual candidate/run/attempt, project counts, required Quality outcomes and live HTTP rejection results. Blockers never weaken acceptance.
>
> Policy-only root `d11d85a3c61f651cc3645782f99eca0e7fd3a189` was published and remotely confirmed before pin-only root `cdb83ad634168a418c04b7d0c2326bf8fada68f1`. The actual caller's collected closure equals the existing `draft-evaluator` result and projects exactly one authorization in that actual earlier policy. `python3 eng/dependency_graph.py diff --event push --event-base d11d85a3c61f651cc3645782f99eca0e7fd3a189 --candidate cdb83ad634168a418c04b7d0c2326bf8fada68f1` exits 0. Local `create-ci` also exits 0 using actual run `40551439815` / attempt `1`; it is contract validation while hosted execution is pending, not a fabricated CI pass.
>
> Hosted runs automatically started on exact pin candidate: [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40551439815), [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40551439079). Parent source/result reconciliation remains separate from those execution inputs.
>
> ### Hosted repair review
>
> | Finding | Verdict / route | Evidence and disposition |
> |---|---|---|
> | R2-B1 — No held-during-cleanup assertion | medium / patch | Existing fixtures check only final availability. Extend actual discovery/shutdown fakes with separate real-lock attempts throughout cleanup, then retain final availability. |
> | R2-B2 — No failing surviving-child proof | medium / patch | Existing failure fixtures do not leave an inherited descriptor alive. Combine the demonstrated inheritance condition with a failed execution and preserve the failing result. |
> | R2-B3 — Inherited-descriptor signal cleanup uncovered | low / patch | SIGINT/SIGTERM invoke the shared EXIT cleanup, but the inherited-descriptor case lacks direct cancellation evidence. Add deterministic owned-harness signal coverage. |
> | R2-B4 — Unlock rejection not covered | medium / patch | Both new release-failure branches deliberately fail an otherwise successful proof; exercise controlled real-wrapper rejection and the fixed diagnostic. |
> | R2-B5 — Holder readiness/teardown unbounded | low / patch | Test helpers await process events without deadlines. Bound their own readiness/teardown so a fixture failure cannot leave the test process waiting indefinitely. |
> | R2-V1 — Early-unlock mutants pass all 53 tests | medium / patch | Verification reviewer moved both actual unlocks before discovery/shutdown; all existing tests still passed. The held-through-cleanup regression must reject those mutants. Same correction group as R2-B1; retained as an individual finding. |
>
> Edge Case review returned no findings. All six filed findings are routed to the existing implementation agent for the smallest test correction; no source authorization or production-lock ordering defect was found. The correction preserves the explicit owned unlock after cleanup and all existing exact ownership/authentication guards.
>
> All six hosted-repair review findings are patched. The existing implementation agent changed only the two regression files for this review iteration. Real independent lock probes now require contention during owned cleanup discovery/shutdown/postflight; failure, SIGINT/SIGTERM and unlock-rejection cases preserve their exact results, and helper readiness/teardown are bounded. Focused suites pass 61/61. Parent copied-source controls pass all six ordering cases; moving the actual unlocks before cleanup makes all six fail. The full parent tooling command `npm run test:epic-9-evidence` passes 175 Node plus 31 Python tests, without skips or failures. Shell syntax and story/diff validation pass. Debug governance build has zero warnings/errors; the 86-test CI governance class passed with the intentional 45-minute browser-job guard.
>
> The original CI attempt 1 and attempt 2 each exceeded their actual 15-minute source-initialization budget without executing tests. Initial Quality's main job succeeds (6,241 default tests, zero failed/skipped), as do Debug (103) and Chromium (526 passed / one capability skip). Accessibility, Firefox and WebKit exceed their original outer budgets; the live proof passes one browser test and its artifact/integrity checks before the sequential invalid-bearer helper rejects lock contention. These are exact `cdb83ad634168a418c04b7d0c2326bf8fada68f1` results, preserved separately from the repair.
>
> The 45-minute caller authorization was published first at policy-only root `8a77d92458c6e9659a626ad092e4b8eade4942bd`. Local caller-only root `5d006f3a179eb417ed59147503b475be9664c70e` binds caller blob `8f8aadabbe65ee65a0b477e90a4062d7d70c7ddc78d582ce0a8129b68ed96358` and authorization digest `4d23bedb5baccb4219b8811ef935095af9408040d059a1fe7af33e13ef263fda` against that earlier active policy, preserving all previous rows. The helper/budget repair and later published candidate still need hosted qualification.
>
> ### Release restore and transport-only recovery extension
>
> The original frozen approval identifies the initial CAD adoption. Subsequent hosted evidence exposed two necessary execution repairs within the same approved verification intent. CI on external root `8d2b47bd206ffd5c5e77a5ac0461b9cfe52ea4fd` failed whole-solution default restore with NU1109 (EventStore 3.128.2 required versus centrally pinned 3.128.0), while explicit Release whole-solution restore succeeds. Direct UI-project Debug and Release restores both succeed; the failure is specific to the solution's default graph. Derived published Builds `6952b59c3486ee50d32056c3fee07a07e8120bd5` changes the blocking Restore command to `-p:Configuration=Release`, matching its existing Release build. A real executable configuration fixture with a spaced project path fails twice against the old command and passes in the complete 377-assertion suite against the corrected command. The runtime source is published on `fix/frontcomposer-13-6-release-restore`; Builds main and the root-selected gitlink were not changed by this work.
>
> The same hosted Quality run passed the Epic 9 browser proof and its artifact/integrity gates after owned-lock repair. Its first command rejection probe then exhausted two curl 28 / HTTP 000 endpoints; later three paths returned real 401. The helper now permits at most two passes, and only when every endpoint in the first pass reports a recognized nonzero transport error plus HTTP000. Any HTTP outcome, partial response, unrecognized error or curl 0 / HTTP 000 fails immediately. Actual complete401/403 remains mandatory for each of the four paths; redirects remain forbidden. Focused tests pass36/36 and parent `npm run test:epic-9-evidence` from `tests/e2e` passes 180 Node plus 31 Python, zero failures/skips. This does not convert any HTTP000 into authentication evidence.
>
> Concurrent external publication `a54b5c8dcb83f6471a0374c3bf04de856e979554` captured the prepared future authorization and helper/tests alongside its own EventStore package override and five gitlink advances. These external selections are preserved and are not attributed to this implementation. The policy was therefore already active before later caller-only root `3211b8f92f37a1ea10e2aa2b628ecba13ffd9fd4` adopted695. Caller Git-blob SHA-256 is `d31112aaddb3b5c1d8a7ecd4f63a3fc47bf4e902e5dbe3dff1f3915872499fc6`; complete 15-source authorization digest is `ea262ffb85a10749eb853dd40690b260acaaba352f8fe84f9e83c1e07aad3a0f`. Actual closure equals the draft-evaluator and matches exactly one authorization in the actual earlier active policy. Existing rows and all non-CI policy values were preserved by this work. Unlike the initial two policy adoptions, this 695 authorization was bundled by the external publication; it is not described as a separate policy-only commit.
>
> Missing exact Memories-selected Builds `7f740a8264cf8ce444b70fe486473e5f97fd26ee` was located in an already-existing local repository, independently reviewed and published unchanged on `fix/frontcomposer-13-6-memories-builds-source`. Its existing full message passed owning pinned commitlint21.2.4. Fresh canonical acquisition and graph diff for 00b→8d then pass (41 graph changes, four affected modules); that graph result alone is not affected-module build proof. No nested submodule was initialized or updated.
>
> ### Final execution review
>
> All three review lenses completed on the post-lock-review delta: five Blind Hunter findings, two Edge Case findings and no Verification Gap findings. The verifier independently reran 36 bearer tests and 377 Builds assertions successfully. Each finding is triaged separately below.
>
> | Finding | Verdict / route | Evidence and disposition |
> |---|---|---|
> | R3-B1 — Disabled Aspire/performance restore defaults differ from Release build | medium / defer | Both optional lanes retain this mismatch in the already-approved CAD source;695 changes only the active blocking lane. Both lanes are disabled by the FrontComposer caller. Record the pre-existing upstream repair separately without enabling or claiming those lanes. |
> | R3-B2 — Immediate connection failures can exhaust two passes quickly | maybe-false / reject | The helper first waits for healthy security/EventStore resources. The observed reachable cold failure was two ten-second timeouts; bounded recovery addresses that case. No healthy owned gateway with both immediately refused endpoints and a later successful readiness transition was demonstrated. Establish that actual lifecycle before adding a fixed delay, which by itself would not guarantee readiness. |
> | R3-B3 — Fixture accepts a Build mutation removing --no-restore and setting unused UseNuGetDeps | false / reject | The fixture's explicit contract is effective Release configuration in the actual Restore and Build commands, and the mutations leave that contract satisfied. It does not claim to validate every dependency-graph property. The actual whole-solution default-restore failure and explicit-Release success separately establish the reason for this production correction. |
> | R3-B4 — Temporary fixture bypasses pinned global.json | medium / patch | Real dotnet execution selects SDK from its temporary working directory. Copy the existing repository global.json there before execution so supported SDK selection is preserved. |
> | R3-B5 — Only curl 28 cold recovery is covered | low / patch | Add representative connection 7, TLS 35 and incomplete-response 56 to the existing bounded cold-start success/HTTP200 rejection cases without production changes. |
> | R3-E1 — CRLF inline command regex rejects valid workflow | medium / patch | Reproduced: the new regex anchors before an unconsumed carriage return. Accept optional CR and run the actual fixture with both LF and CRLF workflow inputs. |
> | R3-E2 — Frozen initial source claim differs from derived execution pin | false / reject | The frozen entry records the initial approved CAD adoption and remains historical human-owned intent. This dated execution extension and the current code map explicitly record derived 695, its exact change, publication, authorization and actual caller. No execution claim is promoted to the initial source. |
>
> Current hosted candidate is external merge `0fc5f4efca4b31ef700ac253f898ef051c9b17e4`. Relative to 3211 it changes only two UI behaviors and their tests; CI caller, policy, Quality workflow and all gitlinks are byte-identical. Semantic graph diff 3211→0fc passes with zero affected modules. CI 40566351567 and Quality 40566350657 are still running/queued; no final pass is claimed. Earlier 00b and 3211 runs were superseded by external main publications and retain their canceled outcomes.
>
> Final review corrections are complete. Parent reruns pass **42/42 bearer tests**, **186 Node + 31 Python tests** via `npm run test:epic-9-evidence` from `tests/e2e`, and **383 Builds assertions**, with zero failures/skips. The PowerShell fixture now accepts CRLF outside its captured shell body, executes both LF and CRLF inputs in memory and copies the unchanged pinned global.json into its temporary working directory. Test-only Builds follow-up `f00c4ef7fb0d7b08068eaeeb4b062d5e5ee4babf` is published on `fix/frontcomposer-13-6-release-restore`; its workflow Git blob is identical to execution source695, which remains the caller's immutable pin. Runtime source is unchanged; no new policy or caller pin is necessary for these test-only corrections. The branch publication and both owning pinned commitlint results are retained in external scratch. No transient baseline or node_modules file was staged.
>
> At 19:41 UTC, another external main publication advanced to `5b6b55cad59598e6bedf8690f27ef4e39d58321b` with dialog/keyboard runtime changes. Prior0fc proof cannot certify that UI revision. CI/policy/Quality/helper bytes and gitlinks remain identical; graph diff0fc→5b6 passes with zero changes/affected modules. GitHub Actions API quota is exhausted until19:56:48UTC; current run outcomes remain unreported until authenticated retrieval. This bounded spec stays in-review with hosted qualification and final publication tasks open; the parent remains in-progress.
>
> ### Real four-project execution and catalog correction
>
> During the GitHub API quota pause, the parent built the four configured projects in Release with warnings as errors and executed the **actual immutable695 unit-test body** against real dotnet in fresh external scratch. All four execute despite the CLI failure: CLI155passed/2failed, Contracts233passed, Contracts.UI10passed and Testing185passed, zero skips. Its deferred failure counter is exactly1; the loop's exit0 is expected aggregation, not a passing final gate. The two CLI publication-isolation failures identify seven undocumented current-source dialog parameters and two unclassified Feedback components. The source validator directly reads copied `.razor`/`.cs` declarations and current Markdown; no Release package/reflection mismatch participates.
>
> Extend the existing implementation plan with source-derived catalog documentation only: seven dialog parameter rows, seven Feedback parameter rows and two adopter classifications. The standalone Feedback components explicitly accept caller-owned copy/content and normalized record snapshots, supporting adopter composition rather than an invented infrastructure exemption. No validator, expectation, source API, behavior or threshold changes. Preserve all previous runtime/source/authorization fixes and all earlier failed reports. The existing implementation agent applies26 additive documentation lines across three files. `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passes with zero blocking failures; the two exact formerly failing Release publication tests pass2/2 with no failures/skips/errors/not-run. Parent full four-project rerun and independent fresh-report qualification follow; these local results do not claim hosted qualification.
>
> Parent local rerun of the actual695 unit body is green: **585/585**, comprising CLI157, Contracts233, Contracts.UI10 and Testing185, zero failures/skips. All four reports are fresh and independently qualify with exactly one summary/counter element, terminal counters, coherent counts and expected project identities. The actual step output is `failure-count=0`. Root remains5b6b55ca with the described dirty documentation correction; this is explicitly local patched-source evidence, not hosted/clean-commit proof. Raw reports, execution log, before/after root receipts and qualification JSON remain under `local-four-projects-final/` in external scratch.
>
> Authenticated retrieval resumed after the19:56:48UTC quota reset. Hosted `5b6b55cad59598e6bedf8690f27ef4e39d58321b` [CI40569513928](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40569513928) executes all four configured projects with the same155/2,233,10,185 results, then correctly fails the final blocking gate for one failed project. [Quality40569513323](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40569513323) main fails13 SourceTools documentation scenarios on the same nine catalog findings. Its accessibility/visual job passes355 tests, Debug passes103, and live acceptance succeeds: one browser test plus artifact/integrity validation and all four actual first-endpoint401 outcomes. Browser matrix jobs remain in progress at19:59UTC. Predecessor0fc CI/Quality and3211 CI/Quality are now confirmed canceled, preserving those exact candidate outcomes. These current partial successes do not override the two overall failures or qualify a later corrected candidate.
>
> ### Catalog correction review
>
> All three independent layers completed on the additive catalog correction: three Blind Hunter findings, no Edge Case findings and no Verification Gap findings.
>
> | Finding | Verdict / route | Evidence and disposition |
> |---|---|---|
> | R4-B1 — Freshness announcement ownership is absent | medium / patch | The component always renders its own polite status region. Document that actual ownership and one announcement owner for the same freshness text, avoiding nested or duplicate announcers. |
> | R4-B2 — Snapshot Status/AsOf contract is absent | low / patch | Document the source-defined input values and optional AsOf, and that this component reads Status while callers format timestamp copy. This is a direct description correction with no code/state changes. |
> | R4-B3 — Newly adopter-classified components lack usage examples/imports | low / patch | Add minimal valid caller markup and its two source namespaces, preserving existing examples; the page currently demonstrates only the skeleton. |
>
> All three patches route to the same implementation agent and change only projection-status.md. Parent targeted SourceTools documentation verification follows those edits; no source behavior or gate changes.
>
> Catalog review corrections are complete and parent verification passes: SourceTools Release build has zero warnings/errors; both existing documentation classes pass155/155, zero failed/errors/skipped/not-run, including the13 hosted failures. The actual four-project loop's585 passing reports retain the earlier local patched-source attribution; the later explanation/examples do not change runtime or parameter contracts. Existing documentation validation passes again after those explanation edits.
>
> Concurrent external `f02b490f746050186ad7fdf92bdc6877e360b22c` published the exact three reviewed catalog documentation files (47 additive lines). Our later test-only `dd84589d5fd5aa6aeca3fd8af0b551b6297d11a8` is remotely confirmed on main. No catalog commit under the separately prepared message was created by us. Its actual closure equals draft-evaluator and matches exactly one earlier active f02 authorization; semantic graph diff is green with zero changes/affected modules. Fresh [CI40575108068](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40575108068) and [Quality40575109420](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40575109420) are pending/running at20:09UTC. Story/result records remain unstaged until hosted qualification; no passing result is invented for dd.
>
> The corrected dd hosted CI build-and-test job succeeds. Authenticated run metadata binds run40575108068/attempt1, push/main, exact candidate `dd84589d5fd5aa6aeca3fd8af0b551b6297d11a8` and actual referenced reusable695. Downloaded `blocking-test-results` artifact12768196099 has verified SHA-256 `577da512a21eeca73b8cd82dd95ef833118872e7badfa4430630443f5f37448b`. Independent qualification passes all four fresh reports: CLI157, Contracts233, Contracts.UI10, Testing185; **585 passed, zero failed/skipped**. Each report has one summary/counter element, terminal/coherent counts, expected identities and start/finish times within the successful job interval. Source/handoff governance and overall CI/Quality remain pending; this test-job success is not labelled an overall pass yet.
>
> The dd Quality live job succeeds: **one browser test**, existing artifact/integrity validation and **four actual first-endpoint401 responses** for commands, command status, queries and SignalR negotiation. Debug succeeds **103/103**, zero failures/skips. Raw authenticated logs are `final-epic9.log` and `final-debug.log` in external scratch. Other jobs continue; all independent parent gates remain unchanged.
>
> ### Aggregate baseline review
>
> The final combined diff was rebuilt from the preserved7ce37d baseline, including all current tracked/uncommitted changes and the complete CAD→f00 execution/test source delta. All three context-free review layers completed: ten Blind Hunter findings, six Edge Case findings and three Verification Gap findings. This full baseline also contains independently introduced feedback/download/typed-name feature work from external813b9c70, b633c07e and5b6b55ca commits. Git history and the actual source establish that these implementations were not added or changed by the CI-adoption repair. The repair's intent is truthful execution/provenance of the configured CI and Quality gates, not implementation of those separate adopter APIs. Their defects and missing integration proofs are therefore pre-existing feature follow-ups, not grounds for attributing their implementation or qualification to this bounded repair. They remain visible in the parent ledger and no passing CI is represented as proof of those untested contracts.
>
> Each finding is triaged before grouping:
>
> | Finding | Verdict / route | Evidence and disposition |
> |---|---|---|
> | R5-B1 — Early command confirmation lost | medium / defer | Source registers Subscribe only after awaited IssueCommand and performs no initial connected re-read. A valid confirmation during that await is lost; the operation can remain pending. External reconciler feature root cause; same group as R5-E1. |
> | R5-B2 — Presentation rejection exception treated as command failure | medium / defer | Revert/Rejected execute inside the command try; a throwing Rejected enters its generic catch, repeats Revert and calls Failed with the presentation exception. External reconciler exception-boundary defect. |
> | R5-B3 — Command fault after cancellation still produces feedback | medium / defer | The normal completion branch checks cancellation, but the generic catch calls Revert/Failed unconditionally. A late non-cancellation fault contradicts silent abandonment. External feature; same group as R5-E2. |
> | R5-B4 — Fallback read cancellation argument ignored | medium / defer | TryReconcileAsync explicitly names its parameter ignored and passes only the operation token to the gate and Reconcile. A canceled per-attempt token cannot abandon that read. External feature callback contract. |
> | R5-B5 — Reconciled announcement exception leaves completion pending | medium / defer | done becomes true before Announce; a throwing callback prevents TrySetResult. Subscription discards the Task, and later confirmations return because done is true. External feature; same group as R5-E3. |
> | R5-B6 — Caller callback dispatcher affinity lost | maybe-false / defer | ConfigureAwait(false) demonstrably loses the captured context. No production consumer of this newly introduced reconciler is present to establish its dispatcher contract. Record unverified medium: a real Blazor caller using renderer-affine callbacks after asynchronous IssueCommand must establish the user-visible failure or an explicit dispatched-adapter contract. |
> | R5-B7 — Download cleanup timeout skips module disposal | medium / defer | CleanupAsync catches JSException only. TaskCanceledException escapes before the following DisposeAsync and can replace the original transfer failure. External download service; same group as R5-E4. |
> | R5-B8 — Late typed-name subtree is not observed | medium / defer | OnAfterRenderAsync returns on every later render, while RequiredName can change from null to a value and create the editor then. Its proxy observer is never registered. External typed-name addition; same group as R5-E6. |
> | R5-B9 — ConfirmationHelp not associated with input | medium / defer | Help is a paragraph without an ID; the input's aria-describedby names only Body. Caller-provided typing guidance is absent from the native input's description. External typed-name feature. |
> | R5-B10 — Parent result anchor renamed without updating link | low / patch | The parent points to absent approved-ci-adoption while the heading is now Initial approved CI adoption. Correct the current-result link to the existing current execution-repair heading. This is our record amendment, not the frozen current build spec. |
> | R5-E1 — Confirmation during command await is missed | medium / defer | Independently reproduced against exact source; registration follows acceptance and a connected operation stays pending without another signal. Same root cause as R5-B1, preserved individually. |
> | R5-E2 — Fault after caller cancellation invokes rollback/failure | medium / defer | Independently reproduced: generic fault path lacks the cancellation check present on normal completion. Same root cause as R5-B3, preserved individually. |
> | R5-E3 — Throwing Reconciled announcement suppresses future completion | medium / defer | Independently reproduced: done=true, unobserved callback exception and incomplete Task. Same root cause as R5-B5, preserved individually. |
> | R5-E4 — Cleanup interop timeout prevents disposal | medium / defer | Independently reproduced TaskCanceledException bypasses the later module disposal; same root cause as R5-B7, preserved individually. |
> | R5-E5 — Explicit/native description can remain stale | medium / defer | The field observer filters attributes to data-fc-invalid and observes text only inside its root; the document observer sees child-list changes, not character-data changes in an external Body. Changing aria-describedby or external text can leave the proxy stale until another observed mutation. External projection feature. |
> | R5-E6 — Dynamic RequiredName lacks accessibility initialization | medium / defer | Exact source firstRender guard skips observeFieldAccessibility for the later-created editor. Same root cause as R5-B8, preserved individually. |
> | R5-V1 — Optimistic presentation application unobserved by tests | medium / defer | Pre-verified gap: every fixture ApplyOptimistic callback is a no-op, so removing the call leaves all checked assertions unchanged. Independent feature verification gap; test mutable presentation state and its command-time/rollback values. |
> | R5-V2 — C# to JavaScript download operation identity unverified | medium / defer | Pre-verified gap: bUnit ignores the operation ID while browser tests call JavaScript directly with matching synthetic IDs. A real service-triggered browser download is absent; an ID mismatch would silently produce no file. Independent feature integration gap. |
> | R5-V3 — Typed-name native description proxy has no browser proof | medium / defer | Pre-verified gap: typed-name component tests mock JS; existing browser cases enter old generated-field/modal paths. Removing the new native aria-describedby assignment preserves checked assertions. Independent feature browser-verification gap. |
>
> After individual triage, eighteen deferred findings group into thirteen independent feature follow-ups; four earlier upstream follow-ups remain, for seventeen total. Five duplicate pairs retain their own rows above. The one owned patch corrects the sole stale parent Markdown link; an inverse-byte assertion proves all other parent content is unchanged, and story-artifact/scoped diff validation pass. None of these findings changes a configured gate, proof threshold, runtime implementation, manual fact or independent acceptance decision. The external feature implementations are preserved for their owning workstream.
>
> ### API-summary gate correction and stable candidate
>
> Preceding exact root `dd84589d5fd5aa6aeca3fd8af0b551b6297d11a8` completes [CI40575108068](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40575108068) successfully, including dependency governance. Its authenticated blocking artifact12768196099 has ZIP SHA-256 `577da512a21eeca73b8cd82dd95ef833118872e7badfa4430630443f5f37448b`; independent qualification verifies exactly four fresh reports with expected project identities, one summary/counter element each, coherent nonzero terminal counters and585 passes/zero failures/skips. Actual referenced workflow is immutable695. Authenticated handoff/source artifacts12768128004/12769395797 match their ZIP digests; local `verify-ci --live` and `verify-source --live` pass against exact rootdd/basef02 and the independently collected evaluator. The `--live` switch compares local Git/policy; authenticated GitHub retrieval separately establishes artifact provenance.
>
> [Quality40575109420](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40575109420) succeeds in every required job except main. Main passes compilation, governance543 and live EventStore provider69, then full Docs Gate2d rejects only missing type summaries for FcFreshnessIndicator and FcLiveRegion. Its default Gate3 lane does not execute. Debug103, accessibility355 and live acceptance (one browser test plus artifact/integrity validation and four actual401 responses on endpoint1) succeed. Chromium530 passes/1 capability skip; Firefox508 passes/22 skips/one recovered flaky route-contract case; WebKit509 passes/22 skips/zero flaky cases. Existing retries are unchanged; this does not establish zero-flake parent acceptance or actual WebKit system-palette paint.
>
> The implementation adds only XML summaries in the two components' `.razor.cs` partial declarations. No members, runtime behavior, API baselines, validators or gates change. Agent and parent both run `pwsh -NoProfile -File eng/validate-docs.ps1` without skip switches: exit0, eight of eight snippet builds pass, DocFX metadata/site succeeds and zero blocking failures. A preceding exit134/empty log occurred while the filesystem was full; it is infrastructure failure, not a gate result. Removing only three completed duplicate scratch acquisition stores restored space; their acquisition receipts/logs remain, and immutable sources remain canonically reacquirable. The manifest's deterministic generatedAt is not treated as execution freshness.
>
> Root `4164ad0461dc33a0dfa856d9f9d48f037117977b` publishes only those two source documentation files after successful pinned21.2.2 commitlint and hooks. Graph diffdd→4164 has zero changes/affected modules. Independent complete15-source closure equals draft-evaluator and is authorized exactly once in the earlier activedd policy. [CI40582196522](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582196522) and [Quality40582194859](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582194859) are the fresh candidate runs. The user answered “no more pushall”; no `/pushall` is invoked and main is held stable during hosted verification.
>
> Aggregate-review executable reproductions remain external: `dotnet run --project /tmp/fc-review-reconcile-sl70fu7_/repro.csproj --configuration Release --no-restore` exits0 and demonstrates lost early confirmation, duplicate rejection rollback, ignored canceled read token, incomplete reconciliation after callback failure and feedback after cancellation. Captured-context loss is observable, while its consumer-contract harm remains unverified. `dotnet run --project /tmp/fc-review-download-hticxexl/repro.csproj --configuration Release -p:NuGetAudit=false` exits0 and reports cleanup TaskCanceledException with zero module disposals. Other typed-name findings retain source-inspection/verification-gap attribution. These independently introduced feature follow-ups remain in the seventeen-group ledger.
>
> ### Concurrent source-documentation publication
>
> Cursor-authored `d174bd822a60ac1929e506d367e0ee927f44821e` publishes three files: two duplicate type-summary partial declarations and the existing dialog CancelLabel's missing additive API-manifest entry. It cancels the4164 candidate's CI/Quality before qualification; those canceled runs establish no pass. The external changes are preserved, not attributed to this repair. Independent complete15-source closure and draft-evaluator match, earlier active4164 authorization matches exactly once and graph diff4164→d174 passes with zero changes/affected modules. The replacement exact-candidate runs are [CI40582483259](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582483259) and [Quality40582482647](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582482647). No `/pushall` was invoked by this continuation.
>
> A local Release solution restore/build started on4164 and completed with zero warnings/errors before the external edits. Individual-project default-selection tests use the hosted trait exclusions and coverage, but read repository files while the external edits/publication occur. Their results must retain that changing-worktree attribution and cannot independently qualify exact4164 or d174. Hosted reports supply exact-candidate results.
>
> ### Exact successor CI qualification and local default selection
>
> [CI40582483259](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40582483259), attempt1 on exact `d174bd822a60ac1929e506d367e0ee927f44821e`, completes successfully including dependency governance. Authenticated run metadata records push/main, `.github/workflows/ci.yml` and referenced immutable Builds695. Blocking artifact12769959099, ZIP SHA-256 `d95d09471da9a22411152270d5c3ccbd24f6683dda73fafde6d5b2bd3f2d6abb`, independently qualifies four fresh reports: CLI157, Contracts233, Contracts.UI10 and Testing185;585 passed, zero failed/skipped. Expected project identities, exactly one summary and counter element per report, coherent nonzero terminal counters and timestamps within the successful job interval all pass. Optional disabled Aspire/performance jobs remain skipped, not executed.
>
> Authenticated handoff12769729950 has archive SHA-256 `49e37c43ba9b14a1005cc89b3bb3a5638cbd7796f0654c45eadef14241c650bf` and raw payload `303bb23259c429f68c44e8724755008cc95ce9d14251e4b073d1c7ff4e8e16e4`; source12770319002 has archive `3071fe26a96460b29b690dcb1d73643e6f8f0ad065fe59131272731698bcb896` and raw payload `eaa9e107aba00e2c5a56251671be8c9f1f9263314589093bd481e9634b096c3a`. Exact run/attempt/root/base4164 coordinates and archive digests match authenticated metadata. Handoff evaluator equals the independently collected closure. `python3 eng/dependency_handoff.py verify-ci --handoff <downloaded-handoff> --live` and corresponding `verify-source --proof <downloaded-source> --live` each return ok:true against local Git/policy. Receipts, reports, commands and results remain under external scratch `successor-summary-ci-*`.
>
> The local individual-project default selection finishes6271 passed/zero failed/skipped: CLI157, Contracts233, Contracts.UI10, MCP435, Shell.Tests.Bench1, Shell3834, SourceTools1416 and Testing185. Each command uses `dotnet test --project <project> --configuration Release --no-build`, the same five hosted trait exclusions, TRX and Cobertura coverage. The existing `ci_governance.py validate-mtp-evidence` validates eight distinct modules, eight nonempty reports and eight coverage files, exit0. Release restore/build has zero warnings/errors. This retains the changing-working-tree attribution above rather than replacing exact hosted qualification. The generated Pact handoff's only local side effect was line endings; byte-normalized equality to HEAD is asserted before restoring repository CRLF. No consumer pact content changes.
>
> ### Successor live authentication and artifact qualification
>
> Quality's exact d174 live job122465743893 succeeds: one real browser test passes in25.6 seconds; the existing artifact/integrity validator passes against the exact candidate. Raw rejection-helper log contains exactly the four expected completed401 outcomes. POST `/api/v1/commands` returns401 on endpoint2 after endpoint1's curl28 timeout; GET command status, POST queries and POST SignalR negotiate each return401 on endpoint1. That timeout is retained as transport evidence and is never counted as a rejection. No second-pass relaxation or authentication/gate change is introduced.
>
> Authenticated exact-run/root live artifact download matches uploaded archive SHA-256 `d3dab1a6e8bace388e40ba5a81099e34981511b9dbea9d1903b9ce60fd5c59b1`. The existing offline validator is rerun locally with `--candidate d174bd822a60ac1929e506d367e0ee927f44821e`; its result and artifact receipt remain external scratch under `successor-summary-epic9*`. Debug job122465744681 succeeds with103 passed/zero failed/skipped. Main and remaining browser/accessibility jobs retain pending status until actual completion.
>
> ### Downloaded live-bundle completeness repair
>
> Independent retrieval finds a packaging defect after the successful pre-upload validator: authenticated artifact12770429158 matches the logged digest, but lacks exactly `playwright-results/.last-run.json`, which checksums.sha256 lists. No unexpected or other missing files exist. The unchanged offline validator exits1: “checksums.sha256 must list every regular artifact exactly once and no unlisted artifact may exist.” This failure is retained; the downloaded bundle is not qualified and no missing evidence is synthesized.
>
> Exact pinned actions/upload-artifact source defines `include-hidden-files` with defaultfalse. Extend the non-frozen implementation plan with `include-hidden-files: true` on only the existing Epic9 artifact upload. The generated proof root already passes complete sorted-checksum and redaction/semantic validation before upload. Preserve all file contents, hidden-file checksum requirements, validators, runtime/test/authentication thresholds, dependency selections and frozen parent acceptance. Publication must be followed by authenticated complete-artifact validation on its actual new root; d174's CI and other outcomes retain d174 attribution. Three independent focused reviewers assess the one-line packaging fix before publication.
>
> ### Focused artifact-upload review
>
> All three independent review lenses complete. Blind Hunter and Edge Case return no findings. Verification Gap finds no blocking implementation defect and retains the planned hosted transport check: local validator fixtures have no dotfile and do not exercise GitHub artifact transport, so114 passing validator tests alone cannot establish this publication fix. This is a required pending verification task, not a deferred defect or a claimed pass. Exact pinned action sources parse the boolean and set excludeHiddenFiles to its inverse; the path glob remains restricted to the proof root. Independent inspection confirms39 manifest entries,38 downloaded files, exactly one missing hidden status file, no extras/symlinks and matching hashes for every present file. Credential-bearing raw logs remain outside the producer's initially empty proof root. No missing file is reconstructed for qualification.
>
> Parent `node --test tests/e2e/scripts/validate-epic9-artifacts.test.mjs` passes114/114 without failures/skips. Before final qualification, authenticated fresh artifact metadata/download must bind the new full root/run/attempt, ZIP digest must match, every path in the fresh manifest, including the hidden status file, must be present with its exact bytes, and unchanged final-mode `validate-epic9-artifacts.mjs --candidate <new-full-root>` must pass with no `--allow-dirty`. The original downloaded d174 completeness failure remains recorded.
>
> ### Published complete-artifact candidate
>
> Root `610917884f727d5d9686a5c0fb097f4ec9fac930` publishes only the one-line Epic9 upload correction. Exact full commit message passes pinned21.2.2 commitlint and hooks. CI caller bytes remain unchanged; independently collected15-source closure equals draft-evaluator and has exactly one authorization in the earlier active d174 policy. Graph diff d174→610 passes with zero changes/affected modules. Remote main is confirmed at the exact root before fresh [CI40584818881](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40584818881) and [Quality40584818259](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40584818259). The required artifact redownload/replay and remaining hosted gates are pending. The preceding d174 CI success and downloaded-live-bundle failure retain their original attribution; remaining Quality jobs are superseded/canceled by this necessary repair.
>
> The sixth review round returns no blocking implementation findings and explicitly preserves hosted transport qualification as mandatory. Existing validator114 and CiGovernance86 pass without failures/skips. Seventeen existing deferred follow-up groups remain; this owned artifact completeness repair is implemented, not deferred. Five story records stay separate for final reconciliation and publication after actual runtime/workflow qualification. No `/pushall` is invoked.
>
> ### External c2 publication and independent follow-up reconciliation
>
> Separate external commit `c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4` advances main from610 and changes eight feedback/download/dialog source/test files. CI610's build/test job passes, then dependency governance is canceled; no overall610 CI qualification is claimed. Its remaining Quality work is superseded by c2. Preserve the implemented hidden-file upload repair unchanged. A read-only fetch/inspection and fast-forward preserve all five pending story records; no external feature changes are attributed to the CI repair. Independent15-source closure equals evaluator and matches exactly once in earlier active610 policy; graph diff610→c2 has zero changes/affected modules. New exact-candidate runs are [CI40586087034](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40586087034) and [Quality40586086551](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40586086551).
>
> All three independent reconciliation lenses complete before grouping dispositions:
>
> | Finding | Current disposition | Evidence |
> |---|---|---|
> | R5-B1/E1 | open | Subscription still follows awaited command acceptance; no initial connected read. Exact-c2 reproduction loses the early signal and stays pending until cancellation. |
> | R5-B2 | resolved externally | Rejection callbacks move outside the command try. New tests and exact-source reproduction preserve original callback failure, one rollback and zero Failed callbacks. |
> | R5-B3/E2 | resolved externally | Generic command fault now checks caller cancellation. New test and reproduction show silent abandonment with only Saving. |
> | R5-B4 | open | Per-read argument remains explicitly ignored; a canceled read token still reaches Reconcile with an uncanceled operation token. |
> | R5-B5/E3 | resolved externally | Callback fault now faults completion, terminates owner and disposes subscription once. New connected/one-shot fallback tests and reproduction cover that scope. |
> | R5-B6 | unverified, open | Context loss remains, while no production consumer establishes a renderer-affine callback contract. |
> | R5-B7/E4 | partially resolved | Nested finally guarantees module disposal. Exact-c2 transfer-fault plus cleanup-timeout reproduction still observes cleanup TaskCanceledException instead of original transfer failure, with disposal once. |
> | R5-B8/E6 | open | First-render-only observer guard is unchanged for late RequiredName mounting. |
> | R5-B9 | open | ConfirmationHelp still lacks native input description association. |
> | R5-E5 | partially resolved | Registration-time external text mutations are observed. Explicit aria-describedby changes, newly referenced/replaced elements and observer refresh remain uncovered. |
> | R5-V1 | open | ApplyOptimistic fixtures still do not observe mutable presentation state. |
> | R5-V2 | open | No public C# service-triggered browser download/operation-ID bridge proof. |
> | R5-V3 | open | No native typed-name description browser proof; c2's external-description text observation is also untested in a browser. |
> | C2-V1 | medium / defer | Added callback-fault tests use a one-shot fallback ignoring its stop predicate. A realistic fallback consuming that predicate must prove termination after throwing ReadFailed/Degraded callbacks. This is source-inspected test coverage, not an executed mutant or introduced production defect. |
>
> No concrete introduced accessibility regression is established by the independent reconciliation. Exact-source isolated reproduction copies six production files byte-for-byte; source hashes, harness and output remain under `/tmp/fc-c2-feedback-reconcile-35_56cn9/`. Both compile/run and later no-build execution exit0 while reporting the resolved and surviving behaviors above. Three of seventeen prior follow-up groups resolve; two partially resolve. Adding C2-V1 leaves eighteen historical/current groups and fifteen outstanding, including those two partial groups. Earlier dated findings remain historical evidence, not a claim the three corrected defects still exist.
>
> Parent focused verification on c2: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --disable-build-servers -m:1` exits0 with zero warnings/errors. Native MTP selection of FcOptimisticReconcilerTests, FcBrowserDownloadServiceTests and FcDestructiveConfirmationDialogTests passes44/44, zero failures/skips. Commands, logs and TRX remain external `c2-focused-*`. Shared source was not modified by the reconciliation agents. Full c2 hosted qualification remains pending.
>
> ### Current c2 CI qualification
>
> [CI40586087034](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40586087034), attempt1, succeeds on exact `c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4`, including dependency governance. Actual referenced reusable workflow is immutable695. Four independently qualified fresh reports contain CLI157, Contracts233, Contracts.UI10 and Testing185:585 passed, zero failed/skipped. Unique summaries/counters, coherent terminal counts, expected identities and report times within the successful job interval all pass. Authenticated metadata binds exact run/root; ZIP digest checks and local Git/policy source/handoff validation pass against earlier active610. Handoff evaluator equals the independently collected closure. Disabled optional Aspire/performance jobs remain skipped.
>
> - blocking: artifact12772337422, archive SHA-256 `f9b9e24d2611a8ea882272e11dd97417941afcbb2ee472bad02d29f3a7383141`; authenticated identity/digest verification passes.
> - handoff: artifact12771387479, archive SHA-256 `296256a7d6456ad7be28baeaf715a6bc5bac1a0423fd8049ce16d315c931639e`, raw payload `f8009602a3423dc2a46d38dcb8e93a479d1e7230a5553b00f2f713e600046fbc`; authenticated identity/digest verification passes.
> - source: artifact12771133128, archive SHA-256 `d23b698aa3011a5a0162a66ff5233e26bbe5e8303129d85f0de59bd5bba14bae`, raw payload `51ce933a1a1199b8203b54b7749664d6faadd2afa9b9100299c83c35f5e6d2f4`; authenticated identity/digest verification passes.
>
> Receipts, run metadata, reports and validation results remain external scratch `c2-ci-*`. Complete Quality and fresh downloaded live-bundle replay remain pending.
>
> ### Qualified complete live artifact on current c2
>
> Exact c2 Quality live job122478396063, run40586086551/attempt1, succeeds. Authenticated artifact12771574151 has ZIP SHA-256 `1f3e2fb4c86e6d8efda15c57e8fa0c3525594c833a55438e0c0771a1df9dbd55` and unchanged manifest SHA-256 `55324c5d8c3d62f178c6fd8425d11b4f89c310982d74b30e6c96d412c75bad66`. The fresh download contains exactly all39 manifest-listed files, including `playwright-results/.last-run.json`; all file digests match, with no missing/unlisted paths. The unchanged validator runs in final mode against full candidate `c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4`, without `--allow-dirty`, and exits0. Manifest bytes remain identical before/after replay. This independently establishes the610 upload repair on the current external-runtime successor; no missing evidence is synthesized.
>
> One real browser test passes, existing semantic/integrity validation passes, and all four expected routes return completed401 on endpoint1. Raw logs/receipt show POST commands, GET command status, POST queries and POST hub negotiate; transport000 is never counted. Metadata/download digest and exact job/run/root/attempt bindings pass. Receipts, ZIP, unchanged extracted bundle and replay output remain external `c2-epic9*`. Remaining Quality gates retain pending status until actual completion.
>
> ### Current main Quality and default-artifact qualification
>
> Quality main job succeeds on exact c2/attempt1. Required source compilation/isolation, CLI/governance, analyzer build proofs, tooling/semantic policy suites, contract/live provider, full documentation, default unit/bUnit, package compatibility and internal packaged-adopter smoke gates all pass. Raw logs record governance543, analyzer build proofs3, consumer contract3 and live EventStore provider69, with zero failures/skips in those selections. Full Docs Gate2d passes without skip switches.
>
> Authenticated results artifact12773561137 ZIP SHA-256 `0458966e8adaa7b62a6293ea2b6e65d091e8da880e582a3d3561793707268c7b` and coverage artifact12773551061 ZIP SHA-256 `1abf902d8f3861eaa55e129b6e04739e57d8dd8bb3df5cbbafe97d90e88e93a4` bind exact Quality run40586086551/rootc2. Independent report qualification finds exactly eight distinct expected modules, unique summaries/counters, nonzero coherent terminal counts and report times within the successful main-job interval:6283 passed, zero failed/skipped. The unchanged MTP evidence validator independently accepts eight reports and eight coverage files.
>
> | Module | Passed |
> |---|---:|
> | hexalith.frontcomposer.cli.tests.dll | 157 |
> | hexalith.frontcomposer.contracts.tests.dll | 233 |
> | hexalith.frontcomposer.contracts.ui.tests.dll | 10 |
> | hexalith.frontcomposer.mcp.tests.dll | 435 |
> | hexalith.frontcomposer.shell.tests.bench.dll | 1 |
> | hexalith.frontcomposer.shell.tests.dll | 3846 |
> | hexalith.frontcomposer.sourcetools.tests.dll | 1416 |
> | hexalith.frontcomposer.testing.tests.dll | 185 |
>
> Advisory palette selection passes4; performance selection has27 passed/one skipped; quarantine selects zero tests. Their existing advisory/ignore-empty semantics are unchanged, and no performance or quarantine qualification is inferred. Required main-job success is distinct from parent acceptance. Current Chromium530 passed/one capability skip, Firefox509 passed/22 skips, accessibility355 and browserless3+1 pass; no flaky tests are reported in those completed selections. WebKit remains pending. Raw main/browser logs and artifact receipts remain external `c2-*`.
>
> ### Final bounded completion
>
> Exact root `c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4`, attempt1, completes CI40586087034 and Quality40586086551 successfully. All eight required Quality jobs succeed. Current WebKit has508 passed/22 skipped/one recovered flaky test: `specs/route-skip-links.spec.ts:196:3`, “opening a shell dialog preserves its own Tab flow”. No browser retry, skip, visual threshold, authentication rule or report validator is relaxed. Chromium has530 passed/one capability skip/no flaky; Firefox509 passed/22 skips/no flaky; accessibility355 and browserless3+1 pass. Main default6283, CI585, Debug103, governance/provider/docs/package/internal-adopter and complete-live-bundle qualifications have the exact evidence recorded above. Selections overlap and are not summed as unique tests.
>
> The final hidden-artifact transport requirement is fulfilled by authenticated fresh download, complete39-file manifest set/digests and unchanged final-mode replay, including the previously omitted status file. Source/authorization and earlier active-base checks remain valid. Seven review/reconciliation rounds preserve every individual disposition; three external groups resolve, two partially resolve, and fifteen follow-up groups remain outstanding across eighteen historical/current groups. C2-V1 is a source-inspected verification gap, not an executed mutant or introduced production defect. The existing WebKit recovered flake is reported without inferring parent zero-flake acceptance.
>
> Only the five story records are published in the final documentation descendant. Source, test code, workflows and dependency selections remain byte-identical to qualified c2; story-artifact validation and frozen/manual-content invariants cover these record changes. Runtime/binary/hosted evidence remains explicitly attributed to c2, with no claim that a future documentation commit's binaries were tested. Exact full assistant-created commit messages pass the owning pinned commitlint; scoped hooks and diff hygiene pass. No `/pushall` is invoked.
>
> This completes only the approved CI-adoption continuation. Parent Story13.6 and sprint stay **in-progress** for actual WebKit system-palette paint, ordinary full topology and independent OI-16/G-4/FLUENT-APP-1/UX/Product/Architect decisions. All seven manual records remain completed Owner-reported Pass with supporting details waived; detailed observation inventory and original frozen intent/baselines are preserved. These independent acceptance requirements are not reopened or satisfied by inference from CI.
>
> Separately observed operator-dispatched Release40588054005 targets c2. Its verify-source and plan jobs pass, prepare-candidate fails, verification handoff succeeds, and production release/publication jobs are skipped. This is outside the bounded CI-adoption qualification; no production publication success is inferred. The final record push was held while that exact-current-main release was active and resumes after its jobs finish. No release dispatch, cancellation, approval, pin change or production action is performed by this continuation.

### spec-13-6-bind-state-screenshots-to-playwright-attempts.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-bind-state-screenshots-to-playwright-attempts.md)

> title: 'Story 13.6: Bind state screenshots to successful Playwright attempts'
> type: 'bugfix'
> created: '2026-10-18'
> status: 'done'
> route: 'oneshot'
> story_id: '13.6'
> baseline_commit: 'ba59327358b5639fa4db87c8eee2711858c77007'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** The accessibility state matrix binds its JSON measurements to the final successful Playwright attempt but accepts a nonempty system screenshot without matching that attempt's attachments. A stale or substituted image can therefore supply the required screenshot evidence.
>
> **Approach:** Attach each captured system screenshot with a unique state name and image/png content type. Require exactly one matching path-backed attachment from the same authoritative successful attempt and byte equality with the state-local screenshot. Cover missing, duplicate, unreadable, substituted and failed-retry images with meaningful regressions and a genuine PNG fixture. Preserve the attributed WebKit media-only capability branch and existing JSON/engine/run/retry checks. Verify actual matrix output on the three configured engines and record exact candidate-bound results. This bounded fix adds no dependency or public API and leaves PNG decoding, the existing artifact-size failures, visual/catalog decisions, manual AT/zoom/devices and owner approvals open. Story 13.6 and its sprint entry remain in review.
>
> </frozen-after-approval>

### spec-13-6-close-automated-verification-gaps.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-close-automated-verification-gaps.md)

> title: 'Story 13.6: Close automated verification gaps'
> type: 'bugfix'
> created: '2026-10-16'
> status: 'in-review'
> route: 'dispatch'
> story_id: '13.6'
> review_loop_iteration: 0
> baseline_commit: '0129bd39095892283371f97836ade5768fef3809'
> context:
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Story 13.6 has fifteen measurement gaps, a Settings focus-return failure, missing regressions and unreliable retry artifact validation. Passing inventories cannot establish acceptance.
>
> **Approach:** Repair measurements/journeys, prove feedback/scope behavior, validate each engine without pooling attempts, and refresh candidate-bound evidence. Preserve approved story intent.
>
>
>
>
> Implementation execution evidence: [dated report](evidence/story-13-6/2026-10-16-gap-closure/report.md). Automated implementation tasks and parent Build review patches are complete; retained visual/platform/manual gates remain open. See the [final parent verification](evidence/story-13-6/2026-10-16-gap-closure/root-review/verified/report.md).
>
> - Run `npm --prefix tests/e2e run typecheck` and `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs`.
> - Start/inspect the AppHost through Aspire before code changes. Use its Debug Test specimen endpoint with isolated output/report paths and `PLAYWRIGHT_SKIP_WEBSERVER=1`.
> - Run focused browser negatives and actual modal regressions, then `npm --prefix tests/e2e test -- specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts specs/accessibility-state-matrix.spec.ts --project=chromium --project=firefox --project=webkit --workers=3`; validate each engine/run and visual governance without regenerating images.
> - Build affected Shell/SourceTools test projects in Debug; invoke focused xUnit classes directly, then the configured Shell lane with its five existing exclusions. Retain exact blockers and focused fallback evidence.
> - Check `git diff --check`, candidate hashes, preserved intent/image hashes; perform Build review. Human gates remain unperformed.
>
> ### Parent review patch verification (2026-10-16)
>
> All 19 patch groups G01–G19 are applied. Final candidate `8a2058c7769a7761d377906fb32f0990c962bd85e2bfa20125e3e6573d5cdd69`: browser **529 passed, 12 failed, 2 skipped / 543**, with all nonvisual cases passing on their final attempt; configured Debug Shell **3693/3693**, Node authority regressions **12/12**, SourceTools emitter **68/68** and CI governance **10/10** pass. Input reuse is hash-verified. The interrupted first parent attempt and all failed diagnostics remain retained. The one pre-existing PNG-integrity concern is appended to the deferred-work ledger; current PNG files in the dated views were independently decoded. Frozen intent and all 24 image baselines are unchanged.
>
> Status remains `in-review` and sprint status remains `in-progress`: the twelve preserved visual failures and manual/platform/owner acceptance cannot count as story completion. The Build verification rule halts advancement when a failed check cannot be resolved within approved scope. No image regeneration or human approval is inferred.
>
>
> ### Resumed review verification — 2026-10-17
>
> H01–H11 are applied. Real-surface follow-up fixes keep clipped grid content and transparent Fluent labels/carets owned by their controls and resolve WebKit slots to actual projected elements. The opaque flow/slotted-child negative regressions still fail safely. Thirteen new cases per engine execute; current targeted proof is 46/46 passed. All three frozen intent blocks and all 24 image baselines are unchanged.
>
> Final source `sha256:d9728b3ffb86041c9e49906a72b374f1c65f478847abc48cf6df6a142ad2677b`: complete browser **567 passed, 12 failed, 1 flaky, 2 skipped / 582**; configured direct Debug Shell **3692 passed / 3 failed / 3695**; renderer 70/70, emitter 68/68 and Node 12/12 pass. Existing no-restore Fluent 5.0.0 assets are sealed; catalog requests 5.0.1 and a different Localization version, so clean-restore compatibility is unproven. Isolated cancellation and instrumented Settings passes do not erase complete-run failures. [Current verification](evidence/story-13-6/2026-10-16-gap-closure/resume-2026-10-17/report.md) retains every browser attempt and exact attribution.
>
> Verification has unresolved failures outside this continuation's permitted dependency/image changes. The Build verification rule halts advancement. Status stays in-review, sprint stays in-progress, and all manual/platform/owner gates remain open. No commit, push, image update or dependency upgrade occurred.

### spec-13-6-complete-automated-accessibility-coverage.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-complete-automated-accessibility-coverage.md)

> title: 'Story 13.6: Complete automated accessibility coverage'
> type: 'feature'
> created: '2026-10-16'
> status: 'in-review'
> route: 'dispatch'
> review_loop_iteration: 0
> baseline_commit: 'c3708690f8e1dbebfb49682c67a8aba88fd4a092'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Story 13.6 has passing focused checks but lacks real zero-field browser failures, generated-detail removal integration, complete observable state/theme coverage and cross-browser execution.
>
> **Approach:** Complete those automated checks through existing gated Counter specimens and browser helpers, run available engines and the configured Shell lane, and refresh one candidate-bound result before human validation. Run the requested UX evidence review.
>
>
>
>
> - Serialized Debug builds of Counter.Web and affected test projects; direct xUnit v3 affected classes and configured Shell lane excluding existing GovernanceBuild/Performance/e2e-palette/NightlyProperty/Quarantined traits. Record live dependency skips separately; do not run Release-spawning governance builds locally.
> - `npm --prefix tests/e2e run typecheck`; new/affected specs on Chromium, Firefox, WebKit against rebuilt Debug Test host, existing visual comparisons and relevant journeys. Windows execution belongs to its existing hosted job.
> - Existing artifact/governance validators, `git diff --check`, independent candidate hashes; scoped headless UX Validate accessibility/Fluent lenses, with all Critical/High findings dispositioned. Human checklist stays open.
>
> ### 2026-10-16 executed result
>
> Current candidate `sha256:f8d9a2b2a0608d5ed0bc461f433734e153b2836fa1237658539cc638bb2c03cf`: three accessibility specs with visual-baseline cases run separately execute 363 cases: **361 passed, 0 failed, 2 existing skips**. All 116 state rows per engine are retained and owned by run `story-13-6-build-review-final-d74b284b59ab`. Chromium/Firefox strict state validation passes; WebKit's 116 actual forced-palette cells remain uncovered. Latest configured Shell is 3680/1 on separately attributed a42 inputs; affected 163 pass within it and the scheduler's serial 88 pass does not replace that failed gate. The current affected 163 checks pass and separate visual comparisons are 6 passed / 12 failed. The preceding `16abc` ten-spec run retains 12 visual failures and 8 project skips. Windows and all manual/owner gates remain open. [Current result](13-6-accessibility-result.md) and [verification](evidence/story-13-6/2026-10-16-completion/build-review/verification.json) record exact attribution. Story completion is not asserted.
>
>
> ### 2026-10-16 gate-reconciliation continuation
>
> Final candidate `sha256:c14be5f5413337c1e5a55b7e49075804761c57015e810113b0f94accb9190732` retains both frozen intent blocks and the preceding forty source inputs. The scheduler test now observes both callback starts under its existing shared deadline. Accepted cleanup offloads only potentially blocking linked CTS disposal; immediate cancellation and all bounds remain intact. The subscription test retains its own close/restart task across rejoin. Final configured Debug Shell:3681 passed/0 failed/0 skipped. Focused scheduler88, EventStore68 and subscription41 all pass.
>
> The rebuilt three-engine run executes381 cases:366 passed/13 failed/2 existing skips. Twelve failures are unchanged Firefox/WebKit image comparisons, causally traced to system-font resolution plus later approved layout changes; one additional Chromium dark Settings return failure remains unattributed. Six focused instrumented repetitions do not replace that canonical failure. All116 state rows per engine are retained, subject to WebKit's116 actual-palette omissions and the additional measurement-review limits. Every existing42 browser-run candidate input matches final bytes; final manifest adds only the subscription-test file.
>
> [Current result](13-6-accessibility-result.md), [verification](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/verification.json), [input reuse](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/input-reuse.json) and [visual diagnosis](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/visual-diagnosis.md) retain exact outcomes. Windows, manual AT/zoom/devices, owner approvals and live-backend acceptance remain open. Status stays in-review; no completion, staging, commit or push is asserted.
>
> ### Continuation review triage — all three layers returned
>
> Eighteen individual Medium findings / fifteen groups concern preceding unchanged helper/test implementation, outside the current two-gate diagnostic intent. Each remains explicitly open as evidence-hardening work; these dispositions do not claim broader Story13.6 acceptance. No finding targets the three new changes.
>
> | Finding | Verdict | Verified evidence | Route / group |
> |---|---|---|---|
> | BH01 | medium | `tests/e2e/specs/responsive-accessibility.spec.ts:574` — The fallback manually wraps after an unprevented Tab and unchanged boundary index; a handler that refocuses the last button without preventDefault is accepted. The retained isolated probe reproduced the trap three times. | defer / R01 |
> | BH02 | medium | `tests/e2e/helpers/responsive-accessibility.ts:631` — Pseudo opacity is checked only for zero; sample() receives no fractional pseudo alpha. The retained black border at .01/.1 opacity reports21:1. | defer / R02 |
> | BH03 | medium | `tests/e2e/helpers/responsive-accessibility.ts:602` — The selector accepts path/polygon/circle/rect only. A passing rectangle masks an unmeasured low-contrast ellipse/line/polyline/use. | defer / R03 |
> | BH04 | medium | `tests/e2e/helpers/responsive-accessibility.ts:605` — Sampling fill/stroke opacity never tests stroke-width. A fill:none, stroke:black, stroke-width:0 rectangle is reported as meaningful21:1 icon paint. | defer / R04 |
> | BH05 | medium | `tests/e2e/helpers/responsive-accessibility.ts:535` — background() rejects background images and fractional group opacity but not filters/blending. brightness(0) can make white text black-on-black while its computed color still reports21:1. | defer / R05 |
> | BH06 | medium | `tests/e2e/helpers/responsive-accessibility.ts:600` — Text nodes use textCss.color without the effective -webkit-text-fill-color. White glyph fill over white with color:black is falsely measured as21:1. | defer / R06 |
> | BH07 | medium | `tests/e2e/helpers/responsive-accessibility.ts:531` — background() composites ancestors only. An opaque black positioned sibling underneath black glyphs is absent from the reported white background. | defer / R07 |
> | BH08 | medium | `tests/e2e/helpers/responsive-accessibility.ts:285` — focusGeometry skips a visual whose own opacity is0 but does not reject opacity0 ancestry; its contour can be reported visible in an invisible group. | defer / R08 |
> | BH09 | medium | `tests/e2e/helpers/responsive-accessibility.ts:371` — related() exempts every descendant through contains(element,candidate); an opaque child extending across the target and ring is skipped by occlusion measurement. | defer / R09 |
> | BH10 | medium | `tests/e2e/helpers/responsive-accessibility.ts:592` — The text traversal samples actual text nodes/input content, not pseudo generated text. A low-contrast ::before label disappears beside a passing paragraph. | defer / R10 |
> | EC01 | medium | `tests/e2e/helpers/responsive-accessibility.ts:238` — outerShadows discards collapsed spread only at zero offset. A10px offset with -100px spread draws no pixels yet geometry/contrast pass; retained screenshots were identical resting/focused. | defer / R11 |
> | EC02 | medium | `tests/e2e/helpers/responsive-accessibility.ts:625` — audit.changed qualifies a changed complete shadow list; all layers, including a permanent black layer, are then sampled. Appending an invisible white layer can produce a false focus pass with identical pixels. | defer / R12 |
> | EC03 | medium | `tests/e2e/helpers/responsive-accessibility.ts:631` — Pseudo border samples always pass outside=true. A black border wholly inside a black control is compared against white ancestry and reported21:1 despite identical resting/focused pixels. | defer / R13 |
> | EC04 | medium | `tests/e2e/helpers/responsive-accessibility.ts:617` — Same root as BH02, independently reproduced with a black pseudo focus border at opacity.1. The pseudo alpha is never passed into sample(). | defer / R02 |
> | EC05 | medium | `tests/e2e/helpers/responsive-accessibility.ts:589` — Placeholder sampling reads the pseudo color but not its separate opacity; an opacity.1 black placeholder on white is reported21:1. | defer / R14 |
> | EC06 | medium | `tests/e2e/helpers/responsive-accessibility.ts:602` — Same selector omission as BH03; independent ellipse fixture leaves only the passing rectangle in the contrast inventory. | defer / R03 |
> | VG01 | medium | `tests/e2e/specs/responsive-accessibility.spec.ts:236` — Pre-verified regression gap: the held actual Fluent25ms callback test opens palette only. Settings coverage ends at initial origin return; removing its vendor-return suppression has no equivalent delayed-operator-movement regression. | defer / R15 |
> | VG02 | medium | `tests/e2e/helpers/responsive-accessibility.ts:617` — Independently reproduced black pseudo underline with opacity.1 passes geometry and reports21:1 rather than effective approximately1.25:1. Same root as BH02/EC04. | defer / R02 |
>
>
> Reproducers and every grouping/disposition are retained in [the continuation report](evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md) and the append-only deferred ledger.
>
> ### Review Findings
>
> Code review 2026-10-16 of `c3708690..HEAD` (code only, `_bmad-output` excluded). Layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor. Blind Hunter and Verification Gap read only about the first 1.4–1.5k of the 3,453 diff lines, so the e2e helpers, specs and evidence scripts got shallow coverage.
>
> - [x] [Review][Decision] Analyzer identifier-inventory reseal unverified — RESOLVED: ran `AnalyzerPolicy_IdentifierInventory_MatchesSeal` after the patches below; it passes, no reseal needed. Original note: — the diff adds new test identifiers (`AccessibilitySpecimenGateTests`) and a `GovernanceBuild` trait on `AnalyzerPolicy_Story1122HiddenControlNegativeProbes_RemainClean`. `AnalyzerPolicy_IdentifierInventory_MatchesSeal` counts identifiers repo-wide, so the story owns the reseal, and none appears in the diff. Run it; reseal if it fails. The trait and `quality.yml` Gate 2b `--expected-test` edit is unrelated to accessibility coverage but is consistent with `CiGovernanceTests`; confirm it is intended scope.
> - [x] [Review][Patch] No regression test for the blocked-parent-callback disposal path — `Task.Run(cancellation.Dispose)` was added without a test that holds a parent callback and asserts cleanup does not block the caller [src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs:418] — fixed: `AcceptedCleanupDisposalDoesNotBlockCallerWhileParentCallbackIsHeld` in `EventStoreClientTests.cs`; fails (timeout) with sync `Dispose()`, passes with the fix
> - [x] [Review][Patch] `HomePageTitle` has no asserting test — add a bUnit assertion (English "Home", French "Accueil") [src/Hexalith.FrontComposer.Shell/Components/Pages/FcHomeRouteView.razor:11] — fixed: `RendersLocalizedDocumentTitleInsteadOfWelcomeSentence` (en/fr) in `FcHomeRouteViewTests.cs`
> - [x] [Review][Defer] Evidence validator can report a false "Duplicate state evidence" when a CI retry passes after a first attempt wrote `ae-state-*.json` — deferred: unverified (maybe-false, medium if true); settle by checking whether Playwright keeps the failed attempt's output dir under `retries: 2` [tests/e2e/scripts/a11y-state-evidence.mjs:32]
> - [x] [Review][Defer] Firefox/WebKit are not run through `validate:a11y-artifacts` in CI (Linux job has no `FC_A11Y_EVIDENCE_RUN_ID` step); `test:a11y` is Chromium-only — deferred: already disclosed in the spec as open Windows/engine work
> - [x] [Review][Defer] WebKit forced-colors cells uncovered (probe fails; media-rule-only) — deferred: engine limitation, disclosed in spec
> - [x] [Review][Defer] Evidence-hardening Mediums R01–R15 (pseudo-element opacity, SVG shape types, `-webkit-text-fill-color`, filter/blend backgrounds) — deferred: already recorded in the spec's triage log
> - [x] [Review][Defer] 13 failing browser cases (12 Firefox/WebKit visual, 1 Chromium dark Settings focus return) and open Windows/manual evidence — deferred: spec stays `in-review` and says so
>
> #### Rejected
>
> - Edge Case Hunter / Blind Hunter "disposal still gates dispatch, so the hang only moves threads" — false: `await Task.Run` frees the dispatch thread, which is what the held-parent callback needs. Only the missing test is real (patch above).
> - `focusin` → `scrollIntoView` for every shell focus — false as a defect: it is guarded by `activeElement === target || :focus-within` and `block/inline: 'nearest'`, so already-visible targets do not scroll. Pointer focus on a partly clipped target is intended.
> - "1 seconds" / "1 secondes" in `RetryAfterSeconds` — low: the English wording is pre-existing, and plural handling adds complexity.
> - `ResolveHiddenWarningText` omits `EntityLabel` — low/unverified, no named consumer that diverges.
> - `AccessibilityScenarioControls` stuck reconciliation, unhandled `OperationCanceledException` or stale lifecycle ids — low: Test-host-only specimen, fixed scenarios.
> - `AccessibilitySpecimenPageLoader` stale held page — false: `BeginPage` replaces it and the state is test-scoped.
> - `validate-a11y-artifacts.mjs` ignores the run id when the env var is unset — low: `quality.yml` sets it in CI, and `playwright.config.ts` defaults it for local runs.
> - Seam gate checks only the `Test` environment, and the `Specimens.Accessibility` policy is `_ => true` — false: both are registered only inside the `specimensEnabled` block of `Program.cs`.
> - Hard-coded view-key and FQN strings, `10001` cap literal, duplicated lifecycle state list, broad forced-colors CSS and shallow seam tests — low: maintainability only, no named failure.
> - Renamed `...AnnouncesItOnce` test — not a defect: the body already asserted the announcement.
>
> ### Review Findings — follow-up pass (bmad-code-review, 2026-10-16)
>
> Same target (`git diff c3708690`, evidence directory excluded; 57 files) and four layers. Most reports repeat the dispositions above; only items not already triaged are listed.
>
> - [x] [Review][Decision] Forced-colors rebinding of Fluent neutral tokens on `.fc-shell-root` (`--colorNeutralForeground1..4: CanvasText`) and `fill: CanvasText !important` on message-bar icon slots [src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-shell.css:25-41] — scoped to `forced-colors: active` and system colors, but the project rule is "no Fluent theme redefinition" and the spec forbids independent palettes. Keep (document as a forced-colors-only exception), or replace with a Fluent-owned parameter or token path.
> - [x] [Review][Patch] `RendersLocalizedDocumentTitleInsteadOfWelcomeSentence` sets `CultureInfo.CurrentCulture`/`CurrentUICulture` and never restores them, so `fr` can leak into later tests on the same thread; wrap in the existing `CultureScope` [tests/Hexalith.FrontComposer.Shell.Tests/Components/Pages/FcHomeRouteViewTests.cs:72-75]
> - [x] [Review][Defer] In-form warning body renders `Detail ?? EntityLabel ?? fallback`, so a blank/whitespace `Detail` produces an empty message bar; the hidden path already uses `IsNullOrWhiteSpace` [src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:2049] — deferred: pre-existing line (this change only added the hidden-path helper); fix needs a snapshot re-verify.
> - [x] [Review][Defer] No `fr` assertion for `RetryAfterSeconds` (key parity or rendered "Réessayez dans N secondes.") — deferred: already listed in the triage log; small bUnit test.
> - [x] [Review][Defer] Firefox/WebKit not run through CI `test:a11y` and `validateStateEvidence` is pinned to `chromium` — deferred: already disclosed as open above.
>
> #### Rejected
>
> - `SetConnection` awaits a stale or cancelled `_pageCompletion` / unsynchronized `_page` — low/false: Test-host specimen, Blazor sync context, tenant is always present in the Test host.
> - `Task.Run(cancellation.Dispose)` masks a dispose fault or starves the pool — low: `CancellationTokenSource.Dispose` does not throw in practice; regression test exists per the pass above.
> - `showFocusedTarget` scrolls on every focusin — false as a defect, already rejected above (`nearest`, guarded).
> - `admission` outcome nulls the pending scope for every command in the circuit — low: specimen-only, fixed scenario, no other command is exercised while it is selected.
> - Run id unbound when `FC_A11Y_EVIDENCE_RUN_ID` is unset — low, already rejected above.
> - `closeAfterJoin!` null dereference — low: the test fails either way, just with a less clear message.
> - `role="menu"` on `FluentMenuList` — false: same pattern already used in `FcAccountMenu` and `FrontComposerNavigation`.
> - Palette selected outline `Highlight` → `CanvasText` relies on outline presence — low: outline presence is the forced-colors cue.
> - Scenario names hand-copied in C#/mjs/spec; `"no-match-ae"` and 500 ms delay literals; `.gitattributes` `-text` pinned to one dated directory — low: maintainability only, no named failure.
> - Acceptance Auditor: unchecked task boxes versus failing cases, contradictory candidate hashes, production edits outside the Code Map, unrelated Gate 2b/`.gitattributes` edits — rejected: the fix is to edit the spec, and the spec's triage log already records each.
>
> Decision resolved (apply recommended): keep the override as a forced-colors-only system-color mapping (`CanvasText`, no theme palette defined) — a recorded exception to the no-Fluent-theme-redefinition rule, scoped to `@media (forced-colors: active)`; revisit if Fluent ships a native forced-colors path, and allow-list this one selector if the Shell Governance guard flags it. Patch fixed: the test now uses `CultureScope`.

### spec-13-6-correct-parties-shared-catalog-inheritance.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md)

> title: 'Story 13.6: Correct Parties Shared Catalog Inheritance'
> type: 'bugfix'
> created: '2026-10-28'
> status: 'done'
> route: 'dispatch'
> artifact_role: 'supporting-implementation-record'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> review_loop_iteration: 1
> baseline_commit: '29f865e9a663d05179e0f23cb5f87f0feec858b3'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md'
>
>
> **Problem:** Current committed graph validation fails because Parties declares `Hexalith.FrontComposer.Contracts.UI` outside its selected Builds catalog. Removing the declaration alone breaks its three NuGet UI consumers.
>
> **Approach:** Add the missing shared entry at the existing family version, consume an immutable catalog successor in Parties, remove its local shim, and update the root selection/seals through delayed activation. The user approved the prepared correction, required local dependency commits and pin/seal updates on 2026-10-28.
>
>
>
>
> Evidence root: `/tmp/fc-story13-6-catalog-implementation-ipz1i_kv`. `results.jsonl` preserves full argv, cwd, exit code, elapsed time and log path for each recorded command. All commands below run from the root unless an owning directory is named.
>
> | Exact command | Result |
> |---|---|
> | `python3 eng/dependency_graph.py --root . validate --commit 29f865e9a663d05179e0f23cb5f87f0feec858b3` | Exit 1 retained: Parties local shim violates catalog inheritance. |
> | `python3 eng/dependency_graph.py --root . validate --commit c3f217ee7216f998875b23a4d6b8175280e8a86a` | Exit 0: eight selectors; all 69 raw edges / all 17 Platform edges preserved. Graph digest `075e81104cf0a9b06b06f0a40697a89083963ff6438ca7c57bc6164e1bbde2d2`. |
> | `python3 eng/dependency_graph.py --root . diff --event push --event-base 29f865e9a663d05179e0f23cb5f87f0feec858b3 --candidate c3f217ee7216f998875b23a4d6b8175280e8a86a` | Exit 1 retained: old-base root-selector seal refuses the amendment. No candidate-policy substitution. |
> | `dotnet restore Hexalith.Parties.Standalone.slnx -p:Configuration=Release -p:UseNuGetDeps=true` in isolated `standalone` | Exit 0 using the exact registry argv and new edge-bound catalog. |
> | `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release --no-restore -p:UseNuGetDeps=true` in isolated `standalone` | Exit 0; zero warnings/errors. |
> | `python3 tests/eng/test_dependency_graph.py` | 130/130 pass. |
> | `python3 tests/eng/test_dependency_handoff.py` | 11/11 pass. |
> | `python3 tests/eng/test_release_evidence_v2.py` | 15/15 pass; this is the existing release consumer's actual filename. |
> | `python3 tests/eng/test_apphost_dependency_modes.py` | 13/13 pass. |
> | `dotnet build src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --configuration Debug --no-restore` | First exit 1 retained: NETSDK1004 for unchanged Builds.Tooling assets (21 warnings). |
> | `dotnet restore src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj -p:Configuration=Debug` | Exit 0, including the missing Tooling prerequisite. |
> | Same AppHost build after restore | Exit 1 retained: MSB4018 file-sharing failure reading Shell output (five warnings). |
> | `dotnet build src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --configuration Debug --no-restore -m:1` | Exit 0; zero warnings/errors. |
> | `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Debug --no-restore -m:1` | Initial exit 0 with four assembly-version conflict warnings; retained separately. |
> | `dotnet restore tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -p:Configuration=Debug` then the same Shell build | Both exit 0; final build has zero warnings/errors. |
> | `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class '*FrontComposerUiAppHostTests'` | 56/56 pass; zero skipped/not run. |
> | `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class '*InfrastructureGovernanceTests'` | 20/20 pass; zero skipped/not run, including committed-object central-catalog governance. |
>
> `materialize-and-check.py` and `final-scope.py` retain executable invariant/asset checks; their successful receipts are `invariants.json` and `final-scope-and-resolution.json`. An initial scope comparison used the current seal for the historical root and refused; the corrected comparison independently loads each root's committed policy and asserts unchanged raw Platform rows, rather than treating that refusal as permission to substitute policy.
>
> The prepared LF Parties patch initially failed against its committed CRLF file; the identical five reviewed lines were removed by asserted byte replacement preserving all other bytes. An intervening empty commit attempt refused and created no commit (`parties-commit.log`). The successful Parties commit is separately recorded. No gates or warnings were suppressed and no source/configuration/package change was used to repair environmental validation failures.
>
> Matrix coverage: shared inheritance is covered by the exact standalone restore/build and three restored-asset assertions; immutable inventory/trust by current-object validation and exact scope comparisons; old-base refusal plus the engine's delayed-policy tests cover AD-12 until the parent's later activation; drift/forgery refusals by the full engine/handoff/release consumer suites. The later activation revision, committed-base transition pass, independent audit/review and final disposition remain to be recorded by the parent before bounded closure. Parent Story 13.6 stays in-progress for its independent accessibility requirements.
>
> Use existing `eng/dependency_graph.py validate/diff` on full canonical revisions; run individual affected test/build commands from their owning repositories. Preserve full argv, exit codes and logs in external scratch. Run `python3 eng/validate-story-artifacts.py` and `git diff --check` after documentation changes. No new full topology is required merely for catalog bookkeeping if product code/effective version equality is verified; report the exact scope of all reused evidence.
>
>
> ### Additional owning Builds integration checks — 2026-10-28
>
> The parent audit identified README:208's additional catalog/consumer/exception checks. On exact Builds successor `94d38129932f750a46adb7a0f6bb0b25b3415b23`, all commands below ran from its retained owning worktree with unchanged tracked bytes:
>
> | Exact command | Exit/result |
> |---|---|
> | `pwsh -NoProfile -File ./Tools/validate-central-package-versions.ps1` | 0; 308 entries. |
> | `pwsh -NoProfile -File ./Tools/test-authoritative-package-catalog.ps1` | 0; 50 protected identities / three shared versions. |
> | `pwsh -NoProfile -File ./Tools/validate-consumer-package-authority.ps1 -RepositoryRoot . -CatalogPath ./Props/Directory.Packages.props` | 0; 22 projects. This is the actual documented consumer validator filename. |
> | `pwsh -NoProfile -File ./Tools/validate-package-version-exceptions.ps1 -InventoryPath ./Tools/package-version-exceptions.json -CatalogPath ./Props/Directory.Packages.props` | 0; 16 allowlisted exceptions. |
> | `pwsh -NoProfile -File ./Tools/validate-package-version-audit.ps1` | **1**; exactly two refusals: audit catalogSha256 differs from the evaluated catalog, and Contracts.UI has no audit evidence. |
>
> The necessary correction is the documented revision-bound audit refresh of existing `hexalith-frontcomposer`, preserving the prior audit, historical observations, every selected version and all other families. It requires a separately reviewed metadata successor and propagation of that exact catalog selection through Parties/root seals; this was not silently added to the approved two-edit patch. No audit generation, feed discovery, metadata edit or additional commit was performed at this checkpoint. Functional package/source checks pass, but owning integration readiness and bounded closure remain blocked by the stale audit. Full output is retained in `builds-version-audit.log` and the other `builds-*.log` receipts.
>
> Artifact verification: `python3 eng/validate-story-artifacts.py` and `git diff --check` passed. The bounded `--story ... --base 29f865e9a663d05179e0f23cb5f87f0feec858b3` check initially refused the missing File List; it passes after recording the five root-owned paths below. No validator rule changed.
>
>
> ### Derived audit metadata closure and final implementation selections — 2026-10-28
>
> The parent's completeness correction is now implemented; the earlier catalog/audit failures above retain their original revision attribution.
>
> | Owner | Exact earlier revision | Exact final implementation revision | Delta |
> |---|---|---|---|
> | Builds | `94d38129932f750a46adb7a0f6bb0b25b3415b23` | `326af3d248974b5f3849ff667e97a5d61e3e3f30` | Derived audit metadata only; raw catalog bytes are identical. |
> | Parties | `c4fae6120af10b9f139b2e0a564988ff331aebd4` | `492a8cc1417c625cdfb7fd4c946686ef88adab9d` | Nested Builds gitlink metadata only. |
> | FrontComposer | `c3f217ee7216f998875b23a4d6b8175280e8a86a` | `6a41a075e1f0512b8acaa80368974b92c4bbe1c3` | Root Parties pointer and necessary root selector seal only. |
>
> The final selector seal is `3b3afd2ec762f34bbe70c029f19ef962bd384098618c6a40e95e72a308e3ae73`. Root Builds remains `81ab049208678bd6616828824729c0ddac02f7d1`; the committed configuration seal remains `68386ed899cdef31131e081c321424fa18af8864b8d8efcd6f59eae99a870fca`. Exact scope assertions show every other policy field/root selection, all 17 raw Platform edges and all product source/SDK bytes remain unchanged.
>
> The prior audit is preserved externally as `package-version-audit.before-refresh.json`. The only configured source was NuGet.org. From exact catalog commit `94d38129932f750a46adb7a0f6bb0b25b3415b23`, the documented command `pwsh -NoProfile -File ./Tools/audit-central-package-versions.ps1 -PriorAuditPath /tmp/fc-story13-6-catalog-implementation-ipz1i_kv/package-version-audit.before-refresh.json -ChangedFamily hexalith-frontcomposer -OutputPath ./Tools/package-version-audit.json` succeeded in incremental mode: **one refreshed / 150 preserved families**. Assertions in `audit-preservation.json` prove all **307 existing selected versions**, **302 unrelated package rows** and **150 unrelated family decisions** are identical. The only added package is Contracts.UI/4.7.1; the audit binds the unchanged raw catalog SHA-256 `367c7b8864e4bc4361e1f3f370307b0200806f1dc18eb7a065485c0347df022b` and its exact committed source revision.
>
> All five owning real validators were rerun successfully after the metadata commit: central catalog **308 entries**, authoritative catalog **50 identities / three shared versions**, Builds-self consumer authority **22 projects**, exception alignment **16 entries**, and package audit **308 packages / 151 families / one source**. Their exact argv are unchanged from the owner-check table above; final outputs are the five `final-builds-*.log` receipts. The documented generator fixtures pass **115 scenarios** and validator fixtures pass **103 scenarios**. The latter ran for 696.458 seconds, beginning before the metadata commit; its validator/catalog/consumer source bytes and refreshed audit bytes remained unchanged while the parent permitted metadata-only commit/pointer progress. Its complete result is retained, with no pending fixture or suppressed failure. All three derived commit messages passed their owning pinned CLI/config before use (`builds-audit-commitlint.log`, `parties-audited-commitlint.log`, `root-audited-commitlint.log`).
>
> Final exact-object verification commands:
>
> - `python3 eng/dependency_graph.py --root . validate --commit 6a41a075e1f0512b8acaa80368974b92c4bbe1c3` — exit 0; **eight selectors / 69 raw edges / 17 unchanged Platform edges**. Graph digest `6e003865423b143ce94ba3ec1ca72876bf93a2527344441dfb8e50aa336812ac`.
> - `python3 eng/dependency_graph.py --root . diff --event push --event-base c3f217ee7216f998875b23a4d6b8175280e8a86a --candidate 6a41a075e1f0512b8acaa80368974b92c4bbe1c3` — exit 1 retained: the intermediate old-base selector seal correctly refuses the derived pointer amendment. The parent still owns later-base activation; no candidate-policy substitution occurred.
> - From exact isolated `standalone-audited`, the same registry Release/NuGet restore/build argv above both exit 0, with zero build warnings/errors. Engine helpers materialized **2,931 regular files / 58,818,286 bytes**, without nested repository initialization.
> - `python3 /tmp/fc-story13-6-catalog-implementation-ipz1i_kv/final-audited-scope.py` — exit 0; final graph/policy scope and all three restored Contracts.UI/4.7.1 consumers pass (`audited-final-scope-and-resolution.json`).
> - `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class '*InfrastructureGovernanceTests'` — **20/20**, zero skipped/not run, consuming the final committed root.
>
> The earlier engine **130**, handoff **11**, release consumer **15**, dependency-mode **13**, AppHost **56**, and Debug build results remain attributed to the initial functional selection. The derived changes add only required audit data and immutable selectors; product source, selected versions, SDKs, validator/test code and configuration are unchanged. Those earlier checks were not relabelled as rerun on the derived revisions. No full topology or hosted/runtime proof was repeated.
>
> **Separately retained Parties authority limit:** the additional generic owner validator was invoked against the tracked Parties worktree. The first call with an external catalog path refused import-location mismatch plus the pre-existing `HexalithEventStoreVersion` override (`parties-consumer-authority.log`). After exact regular-file contract materialization, `pwsh -NoProfile -File ./references/Hexalith.Builds/Tools/validate-consumer-package-authority.ps1 -RepositoryRoot . -CatalogPath ./references/Hexalith.Builds/Props/Directory.Packages.props` refuses exactly the unchanged EventStore version override (`parties-consumer-authority-materialized.log`). The user-selected 3.128.3 declaration predates this fix and is preserved. This limit is distinct from passing Builds-self authority, FrontComposer's approved semantic profile and the final exact standalone package build. No full Parties authority/CI acceptance is claimed or policy relaxed.
>
> Implementation handoff is ready for parent audit, later activation and formal review. All initial parent-document bytes/frozen baseline/manual-waiver/status remain preserved; independent accessibility/platform/owner/release gates remain open. No push or publication occurred.

### spec-13-6-fix-native-palette-option-announcements.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-fix-native-palette-option-announcements.md)

> title: 'Story 13.6: Fix Native Palette Option Announcements'
> type: 'bugfix'
> created: '2026-11-02'
> status: 'done'
> route: 'oneshot'
> artifact_role: 'supporting-implementation-record'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> baseline_commit: '73ff2f87e430d983661c42674c0e433b4b76045f'
>
>
> **Problem:** Native NVDA/Firefox reads the palette search query instead of the selected result because combobox semantics live on the Fluent host while focus is on its shadow input.
>
> **Approach:** Under Story 13.6's existing authorization to correct demonstrated accessibility failures, preserve FluentTextInput and bridge its current palette state to the focused native input with real cross-shadow element references. Retain the palette's existing live-status ownership, focus, selection, styling and localized copy. Verify the red native sequence, three browser engines, replaced/empty results and close/reopen behavior. Preserve original human acceptance requirements and primary story in-progress status.
>
> </frozen-after-approval>

### spec-13-6-make-browser-accessibility-verification-repeatable.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-make-browser-accessibility-verification-repeatable.md)

> title: 'Story 13.6: Make browser accessibility verification repeatable'
> type: 'bugfix'
> created: '2026-10-18'
> status: 'done'
> route: 'dispatch'
> story_id: '13.6'
> story_key: '13-6-i-ux-e-verify-responsive-and-assistive-accessibility'
> review_loop_iteration: 0
> baseline_commit: '1f8c7b2b4424b6232121a7cc567f7129e46577d3'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Story 13.6 has Chromium palette-to-Settings focus and Firefox theme-menu measurement failures. Combined artifact roots exceed the size limit.
>
> **Approach:** Reproduce and correct demonstrated defects; run the existing suite per engine against one candidate. Retain complete portable evidence in the existing story result.
>
>
>
>
> - `npm --prefix tests/e2e run typecheck`; `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs`.
> - Run causal cases on all engines, then three accessibility specs per `--project --retries=0` with existing Test settings and separate roots. Start/inspect the exact AppHost through Aspire before code edits; stop owned resources afterward.
> - Run artifact validation per engine and relocation replay; retain all failures.
> - If Shell changes, Debug-build Shell.Tests and run its configured lane/five exclusions, including `FluentConformanceTests.Shell_chrome_styles_never_use_accent_as_surface_background`. Existing snapshot/catalog failures remain blockers.
> - `git diff --check`; verify all 26 protected baselines and eight root submodule identities remain unchanged.

### spec-13-6-make-reconciliation-outline-perceptible.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-make-reconciliation-outline-perceptible.md)

> title: 'Story 13.6: Make the Reconciliation Outline Perceptible'
> type: 'bugfix'
> created: '2026-11-03'
> status: 'done'
> route: 'oneshot'
> artifact_role: 'supporting-implementation-record'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> baseline_commit: 'f842711d67004200e3248b3c42b7d9bcb2146907'
> context: []
>
>
> **Problem:** The reconciliation outline conveys that a grid was refreshed, including partial reconnects without the Reconnected notice. Its translucent stroke is too faint to establish the required 3:1 non-text contrast.
>
> **Approach:** The user selected the recommended informative-outline option with “apply recommended”. Use an opaque accessible Fluent stroke, measure at least 3:1 in the existing light/dark themes and supported forced colors, preserve the 700ms lifetime, static reduced-motion rendering and stronger keyboard focus. Reuse existing CSS and browser checks without new components, settings, timers or announcements. Preserve historical evidence, frozen primary criteria and incomplete human/independent gates. This bounded fix does not complete the primary story.
>
> </frozen-after-approval>

### spec-13-6-qualify-full-topology-readiness.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md)

> title: 'Story 13.6: Verify Full-Topology Readiness with Disposable Infrastructure'
> type: 'feature'
> created: '2026-10-27'
> status: 'done'
> route: 'dispatch'
> review_loop_iteration: 0
> baseline_commit: '5688c3eba98567133285b0f51843d9daa8f24f0b'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/13-6-canonical-platform-provenance-amendment.md'
>
>
> **Problem:** Story 13.6 has successful CI/Quality evidence, but its readiness rehearsal starts only EventStore and Counter. The full module graph remains unqualified; default components target shared Redis.
>
> **Approach:** Extend the disposable rehearsal through the ordinary application composition, then verify readiness, authenticated navigation and existing live proof.
>
>
>
>
> - Existing Builds source API/canonical Platform compatibility build; exact new root dependency/source-governance checks; owned mTLS positive and negative transport admission before full authenticated acceptance. No plaintext fallback or fabricated caller identity.
>
> - `python3 tests/e2e/scripts/verify-isolated-readiness.test.py`; `npm --prefix tests/e2e run test:epic-9-evidence`; `npm --prefix tests/e2e run typecheck`.
> - Build the AppHost and Shell.Tests individually in Debug; run the built Shell test assembly with `DiffEngine_Disabled=true` and `-class '*FrontComposerUiAppHostTests'`.
> - `python3 eng/verify-isolated-readiness.py --topology full`: resource/navigation/live checks, persisted readback and cleanup pass. Report exact dependency blockers; do not bypass them through submodule edits.
> - `python3 eng/validate-story-artifacts.py`; `git diff --check`. Keep raw logs external; record commands/counts, full revision and existing CI links.
>
>
>
>
>
> The parent found a concrete identity gap after the successful runtime: the old runner hashed tracked diffs and explicit host/helper inputs but missed other nonignored untracked root source/configuration and ignored automatic MSBuild inputs. A real-Git fixture retained six pre-fix failures for an added Shell `.cs`/configuration and ignored `.csproj.user`/`.rsp`. The minimal guard now hashes relevant nonignored untracked root inputs, tracks automatic `.user`/`.rsp` diffs and refuses ignored automatic project/response configuration in the root and selected source repositories. Git bounds input enumeration and excludes generated/cache trees and nested reference checkouts. Refusal occurs before configuration and AppHost startup; a fresh identity recheck also runs immediately before the first owned start. Default gateway behavior is preserved.
>
> The refined Python suite passes **73/73**, covering untracked add/edit/remove drift, ignored automatic inputs in root/selected source, startup ordering and ignored build/scratch exclusions. Evidence: `/tmp/fc-mtls-final-gad9h52g/runner-untracked-inputs-before-fix.log`, `runner-untracked-inputs-after-fix.log` and `python-tests-refined-input-guard.log`. Read-only `source_inputs` plus stability recheck accepts the actual stable candidate: `refined-runner-source-inputs.json`, `refined-runner-input-attribution.json` and reproducible `verify-refined-runner-inputs.py` under that same evidence root. No current-runner full runtime pass is claimed.
>
> The original c2tg0uhi manifest and its full success remain tied to runner SHA-256 `12d57e83bb7cf59e7dfa37cfd8fed2193f719cc83ec27227967d35fcf34a40ad`; the refined runner is `9802261acdc6f89d8f57ba1d467d033fad4aa4f5cd7a69172351b99213f5b1bb`. All nine source revisions, native daprd and **27 listed product inputs** are unchanged; **33/34 listed files match the stable proof**, with only the runner changed. In main, **32/34** are byte-identical because the pre-existing Sample CRLF/LF exception also remains preserved and normalized-equal. The refined untracked map contains three existing source/configuration entries, each already explicitly hashed in the old manifest. Approved governance/guard/test changes alter the working-patch digest; they do not change AppHost/service code or binaries. The parent explicitly accepted focused/read-only verification for this identity/refusal-only correction and directed no new full rehearsal. Historical helper/runtime results retain their original attribution; the new guard has separate evidence. Parent audit/task/matrix and independent Build review remain pending.

### spec-13-6-repair-hosted-verification-blockers.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-repair-hosted-verification-blockers.md)

> title: 'Story 13.6: Repair hosted verification blockers'
> type: 'bugfix'
> created: '2026-10-25'
> status: 'done'
> route: 'dispatch'
> story_id: '13.6'
> story_key: '13-6-i-ux-e-verify-responsive-and-assistive-accessibility'
> review_loop_iteration: 0
> baseline_commit: '9c4166e4b7cb45e2512e2b6db887a071f35ce244'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Quality fails documentation/bearer checks; shared CI succeeds without three configured project results.
>
> **Approach:** Repair verification in each owning repository, prove failures cannot silently pass, and distinguish local from hosted results.
>
>
>
>
> - From `tests/e2e`: `npm run test:story-10-2`; `npm run test:epic-9-evidence`, extended with rejection tests.
> - Build SourceTools/Shell tests individually in Debug; run built assemblies with `-class '*DocsSiteValidationTests'` / `-class '*CiGovernanceTests'`, `DiffEngine_Disabled=true`.
> - From Builds: `pwsh -NoProfile -File Tools/test-domain-workflow-test-platforms.ps1`.
> - Run the extracted script against AppHost; require four 401/403 responses.
> - `python3 eng/validate-story-artifacts.py`; `git diff --check` in each changed repository.
> - Investigation: wording 0 passed/1 failed; matcher fails without installed tools; synthetic child executes 1/4 versus 4/4 with isolated stdin. Actual hosted consumer/transport cause remains unproven; diagnostics in `/tmp`.
> - Current-HEAD [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40231562358) and [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40231562097) were running at inspection; no rerun requested.
>
> ### Local implementation verification — 2026-10-26
>
> The [current result](13-6-accessibility-result.md#hosted-verification-repair--local-implementation-2026-10-26) owns commands, counts, local revision attribution, historical CI links and the publication/adoption handoff. Focused checks pass: DocsSiteValidationTests 64, CiGovernanceTests 86, migration tests 3, Epic 9 tooling tests 161 (23 rejection-helper checks), and Builds workflow assertions 287. Focused Debug builds and the source AppHost build have zero warnings/errors. Story artifact, shell syntax and both repository diff checks pass.
>
> The rejection helper and regressions are implemented, but its task remains unchecked because live acceptance fails: four paths, eight curl exit-28/HTTP-000 attempts, zero 401/403 responses. Freshly built EventStore exits on missing workload-issuer ClientId/ClientSecret with JWT Authority configured; the current host and local realm provide no workload service account. Owned cleanup passes. The no-authentication-change boundary prevents repairing that prerequisite under this approval. Historical hosted transport cause is not proven. No commit/push, pin adoption or hosted rerun was performed; hosted acceptance and parent story/sprint remain in-progress. The frozen intent and all seven Owner-reported manual Pass records with their qualification gaps are unchanged.
>
>
> ### Parent audit and proposed prerequisite amendment — 2026-10-26
>
> The parent inspected the complete baseline diff, including untracked files and the two Builds changes, and checked the actual verification outputs. The documentation, project-execution and migration matrix rows have passing coverage. Bearer handling has 23 passing harness tests, but the required live 401/403 observations are absent. Keep the live task unchecked and this spec in-progress; the workflow's final review follows completion of that task. Unrelated externally committed Story 15.4/15.5 changes are preserved. Parent whitespace normalization only restores required CRLF in the two JavaScript/TypeScript files; shell files retain LF.
>
> **Proposed amendment, awaiting approval:** permit the minimum local AppHost/Keycloak workload-identity wiring needed by the selected EventStore, while keeping authentication enforcement and existing user clients intact:
>
> - `src/Hexalith.FrontComposer.AppHost/Program.cs`: bind the local workload client through the existing platform `WithEventStoreWorkloadClientCredentials` API using a secret parameter.
> - `src/Hexalith.FrontComposer.AppHost/KeycloakRealms/hexalith-realm.json` and minimal host-owned credential/template support if needed: provision the matching confidential service-account client with private generated credentials, reusing the platform's established pattern. Do not copy secrets into tracked files or reset an existing user realm.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs` and relevant host fixtures: verify client/wiring consistency, secret handling and unchanged existing client contracts.
> - Validate a fresh isolated local realm, healthy EventStore, all four real 401/403 responses, and the existing Epic 9 live proof; then resume final review. Dependency changes, publication and workflow-pin adoption remain outside this amendment.
>
> No authentication amendment has been applied or approved. The existing frozen block remains verbatim.
>
>
> ### Amendment approval and resumed implementation — 2026-10-26
>
> The user approved the prerequisite amendment. The frozen block now records that exception; its other restrictions remain. The earlier proposal and missing-credential results are historical. Resume at root `3668b603bf9cd176da86a2f3e020fd8fab2b58af`; external commit `29dcbfdeff32b964c581aa96a1b18d7dab20a71b` recorded the preceding implementation, and the selected Builds checkout is now `09af6ef818beb27490c87c00ed83dd581a7e6d8d`, containing the shared repair. Preserve the original frontmatter baseline and all external changes. The consumed shared-CI pin remains `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`; a changed gitlink does not adopt that workflow.
>
> Reuse `HexalithEventStoreTrustedEffectExtensions.WithEventStoreWorkloadClientCredentials` from the selected EventStore Aspire project. Its AppHost's `KeycloakRealmTemplate` and `LocalAuthenticationCredentials` supply a reference pattern, not permission to modify the dependency. Finish the existing live task and new host task, then the remaining Build review. Do not rerun completed unchanged lanes without a new concern; rerun affected host, live and tooling checks.
>
> ### Amendment implementation and final local evidence — 2026-10-26
>
> The [amendment result](13-6-accessibility-result.md#approved-local-workload-identity--2026-10-26) records the private generated realm, secret parameter/platform wiring, unchanged user clients and final scope-preservation correction. Focused host tests pass 22/22; the source AppHost build has zero warnings/errors; unchanged tooling passes 161/161. The final bearer helper observes four real 401 responses (five attempts, including one permitted transport fallback) and cleans its owned topology. The unchanged Epic 9 proof passes its one Chromium test, candidate integrity and artifact validation on `5b8a860744667fd09848d6a21bf592df2f592322` plus the two-file scope-preservation patch in explicit development mode. Earlier proof `a545702318164b45985c45c8dc00ce61e0c3b79a` plus the then-dirty amendment and the later external commit are separately attributed. The result owns exact commands, log/artifact paths and patch identity.
>
> Fresh local token checks return 200 for the workload client with expected audience/operation, 401 for an invalid secret, and 200 for the existing user client requesting `openid profile email`. Generated private realm directories are removed after owned shutdown; unrelated AppHosts are preserved. This resolves the earlier missing-credential and user-scope failures without changing the checked-in realm or authentication enforcement.
>
> The host task and fresh-realm matrix row remain **incomplete**: Aspire labels EventStore Running/Healthy, but its direct `/health` response is 503/Unhealthy, with Dapr sidecar/actor-placement startup conditions and an inactive projection-delivery writer-v2 marker. The result records bounded component evidence and the selected platform's existing readiness/cutover file/API map. No shared-store marker activation, invented maintenance attestation, dependency change or readiness relaxation is authorized or performed. The existing disposable test-lease pattern is only a follow-up reuse option. The separate live bearer task is now complete. Publication/pin adoption, hosted qualification and manual/independent acceptance gaps remain; the repair and parent story/sprint stay in-progress. Final Build review remains pending the failed full-health matrix row.
>
> ### Parent audit and proposed isolated-readiness amendment — 2026-10-26
>
> The parent read the baseline diff, the two authorized Builds-file changes, the final source correction and the actual verification outputs. Documentation exclusions, four-project execution/report completeness, migration semantics and invalid-bearer outcomes have passing coverage. Host tests and real token exchanges prove identity/client preservation, but the fresh-realm row cannot pass while full application health is 503. The frozen acceptance, original baseline and in-progress statuses remain unchanged; no final code review or completion is claimed.
>
> **Proposed scope, awaiting approval:** complete the remaining health requirement in an explicitly owned disposable topology, without activating or altering the current shared datastore.
>
> - `src/Hexalith.FrontComposer.AppHost/Program.cs` and minimal host-owned support: add opt-in verification isolation using the selected platform's existing component-path and Dapr endpoint seams. Bind the participating services consistently to owned Redis/Dapr resources and ports; preserve ordinary development configuration and the approved identity behavior.
> - `eng/verify-apphost-invalid-bearer.sh` or a minimal companion verification runner, with focused tests beside the existing Node/host tests: establish ownership, wait for actual component health, refuse unknown/shared resources, retain the four rejection checks and verify cleanup. Do not duplicate the existing Epic 9 proof or weaken its evidence contract.
> - Reuse the selected EventStore cutover API and disposable-rehearsal design only after verifying the new store is isolated, taking and verifying its real backup, and establishing writer/retry-worker quiescence. Record the actual source identity and attestations; verify the persisted v2 marker. Do not copy test-fixture placeholder attestations or alter any existing marker.
> - Require direct application health/readiness HTTP 200 with healthy components, all four actual 401/403 responses and the unchanged Epic 9 proof on the final candidate; then finish the parent matrix audit and independent Build review. Dependency edits, shared-store maintenance, publication and pin adoption remain excluded. If the selected platform cannot provide isolation through its existing APIs, report that specific owner boundary before expanding it.
>
> This proposal extends the approved local-identity scope into disposable datastore readiness. The selected platform's [cutover runbook](../../references/Hexalith.EventStore/docs/operations/projection-delivery-v2-cutover.md) makes the maintenance and no-downgrade boundary explicit. No part of the proposed isolation/cutover work has been executed.
>
> ### Isolated-readiness approval and resumed implementation — 2026-10-26
>
> The user approved the proposal above. Its awaiting-approval statement is now historical; the frozen block records the authorized extension and preserves all other boundaries. Resume at root `5b8a860744667fd09848d6a21bf592df2f592322` with the existing five-file working changes preserved. Keep the original baseline and parent story/sprint in-progress. Complete the remaining host/readiness tasks and matrix audit, then run the independent Build review. The prior passing unchanged checks need no repeated execution unless new edits or findings affect them.
>
> ### Isolated-readiness implementation and local completion — 2026-10-26
>
> The [final isolated result](13-6-accessibility-result.md#approved-isolated-readiness--2026-10-26) records the opt-in gateway-plus-Counter topology, exact ownership/refusal/cleanup, real native backup and no-domain/control-state inventory, verified maintenance quiescence, authenticated writer-v2 activation and persisted marker readback. Ordinary gateway workers are restored before direct `/health` and `/ready` both return 200/Healthy with all nine components Healthy. Four invalid-bearer routes return 401 on their first endpoints. The unchanged Epic 9 proof passes one Chromium test, HEAD/status integrity and artifact validation on root `5b8a860744667fd09848d6a21bf592df2f592322` plus the recorded frozen implementation inputs in explicit development mode. This reduced topology does not certify the unchanged ordinary Tenants/Parties/Admin composition.
>
> Final source builds have zero warnings/errors; host tests pass 25/25, and tooling passes 163 Node plus 19 Python tests. The result owns exact commands, raw paths, source/provider identities, backup reference, prior failed attempts and successful cleanup. Generated credentials remain private and temporary; actual fresh workload exchange succeeds. Selected EventStore remains clean at `aa46e2526ab33b2f4b220478c8acc097f7ad01b0`; no existing datastore, dependency, consumed workflow pin or unrelated AppHost was changed. The two remaining local execution tasks are now checked. Independent Build review is pending; repair and parent story/sprint remain in-progress, with hosted/publication and manual/independent acceptance boundaries unchanged.
>
>
> ### Parent matrix audit — 2026-10-26
>
> The parent read the complete baseline diff, all untracked implementation files and the two authorized Builds-file changes, then reviewed the final delta and actual passing outputs. Unrelated external Story 15.4/15.5 work is preserved and is not attributed to this repair. Every local execution task is complete; review follows this audit.
>
> | Frozen matrix row | Executed evidence and result |
> | --- | --- |
> | DocFX exclusions and missing matcher | DocsSiteValidationTests: 64 passed, including unrelated, exact/recursive exclusions and empty matcher-cache diagnostics; `/tmp/story13-6-docs-tests-fixed.log`. |
> | Four projects and complete fresh TRX | Builds workflow harness: 287 assertions passed, including a stdin-consuming child across four projects and missing/stale/malformed/zero-test reports; `/tmp/story13-6-builds-checks.log`. |
> | Current migration guidance and retained guards | Migration suite: 3 passed; `/tmp/story13-6-migration-tests.log`. Governance suite: 86 passed; `/tmp/story13-6-governance-tests.log`. |
> | Fresh isolated local realm | Host suite: 25 passed, including secret/client preservation; `/tmp/story13-6-readiness-host-tests-final.log`. The final owned live run also completed workload token exchange and direct healthy EventStore checks. |
> | Owned disposable readiness | Python runner suite: 19 passed, including unknown ownership, existing state and cleanup refusals; `/tmp/story13-6-readiness-tooling-tests-final.log`. Final live evidence verifies the real backup, quiescence, activation HTTP 200, exact persisted v2 marker, ordinary workers restored and direct health/readiness HTTP 200; `/tmp/story13-6-isolated-readiness-47bq6vic/`. |
> | Four invalid-bearer outcomes | Node tooling: 163 passed, including 25 rejection-helper cases covering transport, redirects, wrong HTTP and sanitized diagnostics. Final live verifier records four first-attempt HTTP 401 responses; `/tmp/story13-6-isolated-readiness-47bq6vic/invalid-bearer.log`. |
>
> The unchanged Epic 9 live proof also passed its Chromium test, candidate integrity and artifact validation. The parent independently verified all 12 frozen implementation-input hashes, the retained backup checksum, no remaining owned FrontComposer AppHost or verification containers, and removal of private configuration/realm directories. Story artifact validation and both repository diff checks pass. This is local development evidence on the recorded dirty candidate and reduced gateway-plus-Counter topology. Parent story/sprint remain in-progress; hosted, manual, independent-owner and publication/pin-adoption gates remain open.
>
>
> ### Review resolution and completion — 2026-10-26
>
> All three independent review layers completed. Every finding is recorded in the Review Triage Log; the original implementation agent applied the twelve correction groups, the parent read the entire patch delta, and all fourteen surviving individual reports are resolved. One finding was refuted; no new work was deferred. The [reviewed completion result](13-6-accessibility-result.md#independent-review-and-patched-local-completion--2026-10-26) owns exact commands, revision/input hashes, passing counts and raw evidence.
>
> Parent reruns pass: 31 host tests, 163 Node plus 31 Python tests, and 335 Builds assertions. The complete disposable live rehearsal also passes on the reviewed frozen inputs: fresh workload identity, real verified backup/quiescence, activation HTTP 200 and persisted v2 marker, ordinary healthy application health/readiness, four first-attempt 401 responses, unchanged Epic 9 Chromium proof and artifact/integrity checks, and independently verified owned cleanup. Final source builds have zero warnings/errors. The earlier unchanged Docs 64, governance 86 and migration 3 results remain valid for their unchanged inputs.
>
> This repair spec is done. Its frozen acceptance explicitly keeps parent Story 13.6 and sprint in-progress while hosted/manual/independent acceptance is unmet, so the generic parent-to-review transition is not applied. The approved no-commit/no-push boundary also takes precedence over the workflow's generic local-commit step. No dependency or consumed workflow pin changed, no hosted run was requested, and no existing user/shared datastore was modified. All original parent acceptance gaps and manual qualification limits remain. Final artifact and both repository diff checks pass.

### spec-13-6-repair-palette-absence-verification.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-repair-palette-absence-verification.md)

> title: 'Story 13.6: Repair Palette Absence Verification'
> type: 'bugfix'
> created: '2026-11-03'
> status: 'done'
> route: 'oneshot'
> artifact_role: 'supporting-implementation-record'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> baseline_commit: '9724c7e5db5f744366f10e7ee175723cf1ae134c'
>
>
> **Problem:** The toolbar's absent-search journey still asserts zero `searchbox` elements after the palette adopted native combobox semantics. That assertion cannot detect an accidentally opened palette. The palette correction's supporting record also omits its subsequent hosted regression and recovery.
>
> **Approach:** Assert absence through the existing stable palette test ID, prove that the same locator detects an open palette, and run the affected toolbar journey across Chromium, Firefox and WebKit. Annotate the supporting correction with the already recorded failed Quality run and successful locator follow-up. Reconcile the deferred entry and owning result without changing product behavior, historical evidence, manual requirements, frozen primary criteria or Story/sprint in-progress status.
>
> </frozen-after-approval>

### spec-13-6-repair-root-catalog-fallback.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-repair-root-catalog-fallback.md)

> title: 'Story 13.6: Repair the Root Catalog Package Fallback'
> type: 'bugfix'
> created: '2026-10-29'
> status: 'done'
> route: 'dispatch'
> artifact_role: 'supporting-implementation-record'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> baseline_commit: 'cde40df71ebcef6c6c74c25a5a5644bebef3fc17'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md'
>
>
> **Problem:** Parties' corrected nested catalog contains Contracts.UI, but its normal uninitialized-nested checkout imports root Builds 81ab, which omits it. Actual standalone package restore fails with three NU1010 errors.
>
> **Approach:** Apply the prepared root-catalog entry and owner guard, refresh only the normal derived FrontComposer audit, select the immutable direct successor locally, and update exact provenance bindings through delayed activation. The Owner explicitly approved this amendment and necessary local commits on 2026-10-29.
>
>
>
>
> Run the Code Map owner validators/fixtures and Python suites, both registry standalone restore/build paths, exact-commit graph validate/diff, focused Debug builds and host/governance tests, `python3 eng/validate-story-artifacts.py` and `git diff --check`. Record exact commands/counts/limits; old runtime evidence keeps its original inputs.
>
>
> ### Implementation verification — 2026-10-29
>
> Implementation HEAD is `f54ce542db8675d685c50408b390158152283106` on `fix/story-13-6-root-catalog-fallback`. Its only committed paths are `references/Hexalith.Builds` and `eng/dependency-graph-policy.json`. Parent audit, independent review, actual later-base activation and final result reconciliation remain pending at this handoff; this supporting record and primary Story 13.6 remain in-progress.
>
> Owning Builds worktree: `/tmp/fc-root-catalog-implementation-20261029-403g00hg/builds`, started exactly at `81ab049208678bd6616828824729c0ddac02f7d1` on `fix/story13-6-root-catalog-fallback`. Source commit `11ef2cab441433c5fe25a2fb3ddcfc282e3a7f0e` adds exactly one existing-family `Hexalith.FrontComposer.Contracts.UI` row and the three approved guard lines. Audit-only successor `81225bcb6151c38ae891abd9110af17385e1b3b9` refreshes only `hexalith-frontcomposer`. All 307 existing selected versions, all 302 unrelated package rows and all 150 unrelated family decisions remain unchanged. Consumer declarations, source scope and consumer evidence hash are preserved; their owning revision advances normally to the committed source. The BOM and Git EOL normalization are preserved; candidate raw Git catalog SHA-256 is `6833662f8b6e49d6001a6b89c7ee6b9065a972554ab72c3c41fc935411f70966`.
>
> Every command, CWD, exit status, duration and log path is retained in `/tmp/fc-root-catalog-implementation-20261029-403g00hg/results.jsonl`. The prior audit is retained externally as `package-version-audit.before.json` in that directory. `catalog-preservation.json`, `audit-preservation.json`, `standalone-paths.json` and `final-invariants.json` retain machine-readable scope proofs. The three exact full messages are retained as `builds-source-message.txt`, `builds-audit-message.txt` and `root-implementation-message.txt`; owning lock-pinned commitlint 21.2.4/21.2.2 validated each before use with zero problems/warnings. No push or publication occurred.
>
> The deliberate refresh command, from the isolated owning worktree, was:
>
> ```text
> pwsh -NoProfile -File Tools/audit-central-package-versions.ps1 -PriorAuditPath /tmp/fc-root-catalog-implementation-20261029-403g00hg/package-version-audit.before.json -ChangedFamily hexalith-frontcomposer -OutputPath Tools/package-version-audit.json
> ```
>
> It passed for 308 packages: one refreshed family and 150 preserved. Owning commands below ran in the same worktree; the audit validator also passed again after the metadata commit.
>
> | Exact command | Result |
> | --- | --- |
> | `pwsh -NoProfile -File Tools/test-authoritative-package-catalog.ps1` | 51 required identities and four family bindings passed. The same new script in isolated missing-UI and wrong-family controls rejected the absent row and `4.7.0` versus `4.7.1` for the intended reasons. |
> | `pwsh -NoProfile -File Tools/validate-central-package-versions.ps1` | 308 package rows passed. |
> | `pwsh -NoProfile -File Tools/test-central-package-version-validator.ps1` | 17 scenarios passed. |
> | `pwsh -NoProfile -File Tools/validate-package-version-audit.ps1` | 308 packages, 151 families, one source passed, including committed-result validation. |
> | `pwsh -NoProfile -File Tools/test-package-version-audit-generator.ps1` | 115 scenarios passed. |
> | `pwsh -NoProfile -File Tools/test-package-version-audit-validator.ps1` | 103 scenarios passed. |
> | `pwsh -NoProfile -File Tools/validate-consumer-package-authority.ps1 -RepositoryRoot /tmp/fc-root-catalog-implementation-20261029-403g00hg/builds -CatalogPath /tmp/fc-root-catalog-implementation-20261029-403g00hg/builds/Props/Directory.Packages.props` | 22 projects passed. |
> | `pwsh -NoProfile -File Tools/test-consumer-package-authority-validator.ps1` | 32 scenarios passed. |
> | `pwsh -NoProfile -File Tools/validate-package-version-exceptions.ps1 -InventoryPath Tools/package-version-exceptions.json -CatalogPath Props/Directory.Packages.props` | 16 allowlisted exceptions passed. |
> | `pwsh -NoProfile -File Tools/test-package-version-exception-validator.ps1` | 30 scenarios passed. |
>
> First invocation corrections are retained, not catalog failures: the exception validator without mandatory `-InventoryPath`/`-CatalogPath` failed before evaluation, then the documented command above passed; graph validation with `--commit HEAD` refused its noncanonical argument, then the full exact SHA below passed. A preliminary commitlint invocation preceded creation of its temporary message file and refused the missing file; the full candidate subsequently passed before its commit. The owner suite itself reported that first missing-arguments invocation as failed; the corrected standalone result closes it without changing validation.
>
> Both isolated package paths use exact Parties `492a8cc1417c625cdfb7fd4c946686ef88adab9d` and the policy registry's literal commands:
>
> ```text
> dotnet restore Hexalith.Parties.Standalone.slnx -p:Configuration=Release -p:UseNuGetDeps=true
> dotnet build Hexalith.Parties.Standalone.slnx --configuration Release --no-restore -p:UseNuGetDeps=true
> ```
>
> CWDs are `/tmp/fc-root-catalog-implementation-20261029-403g00hg/fallback/references/Hexalith.Parties` and `/tmp/fc-root-catalog-implementation-20261029-403g00hg/selected/references/Hexalith.Parties`. The normal fallback leaves nested Builds absent/empty and imports root sibling `81225bcb6151c38ae891abd9110af17385e1b3b9`; the selected path uses its own `326af3d248974b5f3849ff667e97a5d61e3e3f30`. Existing exact-object clone/bounded contract materialization helpers produced each contract tree (2,931 regular files, under 59 MB), rehashed its catalog against the graph and created no nested repository. Both restore/build pairs passed with zero warnings/errors without environment fallback. Each path's three direct consumers (UI, AdminPortal, ConsumerPortal) restore `Hexalith.FrontComposer.Contracts.UI/4.7.1` in actual assets. The pre-amendment root-81ab normal-fallback NU1010 failure remains separately retained in `/tmp/fc-story13-6-current-20261029-95mkw08q/fallback-current.log` and its original `results.jsonl`; it is not overwritten by these green runs.
>
> Root commands/results:
>
> | Exact command | Result |
> | --- | --- |
> | `python3 eng/dependency_graph.py --root . validate --commit f54ce542db8675d685c50408b390158152283106` | Passed: 69 raw edges, eight selectors; graph digest `c1f3b2156bfcc08a1b499c0e0f781ee3c17afc04167a04945de0d47078154e47`. |
> | `python3 eng/dependency_graph.py --root . diff --event push --event-base cde40df71ebcef6c6c74c25a5a5644bebef3fc17 --candidate f54ce542db8675d685c50408b390158152283106` | Expected exit 1: `consumer projection root source selectors changed`. Old-base refusal is retained separately; no later-base activation is claimed by this implementation. |
> | `python3 -m unittest discover -s tests/eng -p test_dependency_graph.py` | 130 passed. |
> | `python3 -m unittest discover -s tests/eng -p test_dependency_handoff.py` | 11 passed. |
> | `python3 -m unittest discover -s tests/eng -p test_release_evidence_v2.py` | 15 passed. |
> | `python3 -m unittest discover -s tests/eng -p test_apphost_dependency_modes.py` | 13 passed. |
> | `dotnet build src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --configuration Debug` | Passed, with one MSB3026 XML-file copy retry warning retained in `apphost-debug-build.log`. |
> | `dotnet build src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --configuration Debug --no-restore -m:1` | Focused serialized rerun passed, zero warnings/errors. |
> | `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Debug -m:1` | Passed, zero warnings/errors. |
> | `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Integration.FrontComposerUiAppHostTests -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests` | 76 passed, zero failed/skipped/not-run. |
>
> The Platform owner/source/raw inventory and all 17 raw mappings remain identical. The only policy-field changes are `builds_commit` and canonical `root_selectors_sha256` (`ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef`); all other root selections, global trust and policy values are identical. Exact committed consumer configuration still hashes to `f5186d1b483c33e065ac542374a4b90c0da8257782ebc871d29aaf0ef3613762`. All four pre-existing modified documents (including the parent's approved Parties amendment) retain their starting bytes and remain unstaged. No engine primitive, product/runtime source, actual package version, SDK, nested checkout or hosted/runtime/manual acceptance was changed or claimed.
>
> Aspire baseline commands were `aspire start --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --isolated --non-interactive`, `aspire describe --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive --format Json`, then `aspire stop --apphost src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj --non-interactive`. All passed before implementation. Resource state included Running and Waiting entries; this snapshot is not full-topology readiness or acceptance evidence. The started AppHost was stopped before builds.
>
> Final `python3 eng/validate-story-artifacts.py`, `git diff --check`, `git diff --check cde40df71ebcef6c6c74c25a5a5644bebef3fc17 f54ce542db8675d685c50408b390158152283106`, and owning `git diff --check 81ab049208678bd6616828824729c0ddac02f7d1 81225bcb6151c38ae891abd9110af17385e1b3b9` passed. The untracked supporting spec was also checked using `git diff --no-index --check /dev/null _bmad-output/implementation-artifacts/spec-13-6-repair-root-catalog-fallback.md`: no whitespace diagnostics; its exit 1 indicates the expected new-file diff. The supporting record remains unstaged for the parent-owned final activation record.

### spec-13-6-rerun-browser-dotnet-gates.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-rerun-browser-dotnet-gates.md)

> title: 'Story 13.6: Re-run browser and .NET gates for the current candidate'
> type: 'bugfix'
> created: '2026-10-18'
> status: 'done'
> route: 'dispatch'
> story_id: '13.6'
> review_loop_iteration: 0
> baseline_commit: 'd1e54138c45950bd7b6ff74269fef06828040b00'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** The latest Story 13.6 patch has no full current browser or .NET gate. Its last broad run had 18 image comparisons and eight .NET tests failing, so readiness cannot rely on focused results.
>
> **Approach:** Rebuild the current Debug Test host and test assemblies, run the full three-spec browser gate and full Shell/SourceTools test assemblies, investigate each current failure, fix demonstrated code or test defects, and rerun affected gates. Publish exact candidate-bound results and a prepared human checklist.
>
>
>
>
> **Commands:**
> - `npx playwright test specs/specimen-accessibility.spec.ts specs/responsive-accessibility.spec.ts specs/accessibility-state-matrix.spec.ts --workers=4 --retries=0` — current source digest: 750 total; 729 passed, 18 protected visual comparisons failed, 3 skipped, 0 flaky. The prior 747-case run is historical. Full Test-host environment and raw reports are recorded in the result.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -parallel none` — current source digest: 3709 total; 7 failed, 1 skipped, 0 errors.
> - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net10.0/Hexalith.FrontComposer.SourceTools.Tests.dll` — current source digest: 1313 total; 1 failed, 0 skipped/errors.
> - `PLAYWRIGHT_SKIP_WEBSERVER=1 ... npx playwright test specs/responsive-accessibility.spec.ts specs/accessibility-state-matrix.spec.ts --grep 'owned overlay return waits through Escape dismissal|delayed overlay disposal preserves an operator Tab|owned palette return cancels|all eleven actual lifecycle wrapper states' --workers=4 --retries=0` — focused review patch: 15 passed, 0 failed, 0 skipped across Chromium, Firefox and WebKit. Exact command, host binding and raw reports are in `evidence/story-13-6/2026-10-18-gate-rerun/verification.json`.
> - `PLAYWRIGHT_SKIP_WEBSERVER=1 ... npx playwright test specs/responsive-accessibility.spec.ts --grep 'owned overlay return waits through Escape dismissal|owned overlay return releases watchers when no destination appears after dismissal' --workers=4 --retries=0` — current follow-up focus patch: 6 passed, 0 failed, 0 skipped across Chromium, Firefox and WebKit. Raw reports are in `evidence/story-13-6/2026-10-18-gate-rerun/review-fix/browser-focus-final/`; exact command and source binding are in the verification manifest.

### spec-13-6-resolve-final-accessibility-acceptance.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-resolve-final-accessibility-acceptance.md)

> title: 'Story 13.6: Resolve Final Accessibility Acceptance'
> type: 'chore'
> created: '2026-11-02'
> status: 'done'
> route: 'dispatch'
> baseline_commit: 'b547cd80df1dbdb73f6e3538812db38e156f304e'
> artifact_role: 'supporting-acceptance-plan'
> primary_story: '_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md'
> story_id: '13.6'
> story_key: '13-6-i-ux-e-verify-responsive-and-assistive-accessibility'
> review_loop_iteration: 0
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Green automated verification leaves two acceptance gaps: current-candidate human observations and the WebKit system-palette disposition.
>
> **Approach:** Record supplied observations and an explicit platform disposition against the tested candidate; retain incomplete requirements visibly open.
>
>
>
>
> **Commands:**
> - `git diff --quiet 9b386d4f0b305c06f2a7b00e949506970fda4ba2 HEAD -- src tests samples .github eng` — expected: exit 0.
> - `gh run view <id> --json headSha,status,conclusion,jobs` for each recorded run — expected: head SHA and every job conclusion match the record.
> - `python3 eng/validate-story-artifacts.py` — expected: `Story artifact validation passed.`
> - `git diff --check` — expected: exit 0.
>
> **Manual checks:**
> - Primary frozen block byte-identical; changed documents CRLF; historical records, waiver and in-progress statuses unchanged.

### spec-13-6-resolve-remaining-accessibility-acceptance-blockers.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-resolve-remaining-accessibility-acceptance-blockers.md)

> title: 'Story 13.6: Resolve remaining accessibility acceptance blockers'
> type: 'chore'
> created: '2026-10-25'
> status: 'done'
> route: 'dispatch'
> review_loop_iteration: 0
> baseline_commit: 'cfa9febc2942666265f23f87b26112c846f625ad'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Story 13.6's local automated work is implemented and all seven manual results are Owner-reported Pass. Hosted CI cannot fetch the selected Parties revision, and the manual records lack required execution details.
>
> **Approach:** Publish the already validated dependency revision with explicit authorization, rerun affected hosted verification, and reconcile human-supplied details into existing records. Preserve unresolved platform and approval gates.
>
>
>
>
> - `python3 eng/dependency_graph.py --root . validate --commit cfa9febc2942666265f23f87b26112c846f625ad` — investigation passed: 51 edges, seven semantic selectors.
> - Existing Parties commit message validated with its pinned commitlint 21.2.2: zero problems/warnings. Successful log retained at `/tmp/fc-13-6-publication-check-j754dfym/commitlint.log`; no commit created or changed.
> - `git ls-remote origin refs/heads/fix/story-13-6-probe-archive` from Parties — passes after publication: exact `d915a5893715328ef5bdf6a740888b6d212257ca`. A fresh isolated bare-store remote fetch independently retrieves that object. Neither main branch moved.
> - `gh run rerun 40210145439 --failed --repo Hexalith/Hexalith.FrontComposer` and `gh run rerun 40210145120 --failed --repo Hexalith/Hexalith.FrontComposer` — both exit 0; GitHub run/job API confirms attempt 2 on exact `cfa9febc2942666265f23f87b26112c846f625ad`, CI success and Quality failure. [CI attempt 2](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40210145439/attempts/2); [Quality attempt 2](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/40210145120/attempts/2). Exact job attribution, commands and separate failure diagnoses are in the existing result.
> - `python3 eng/validate-story-artifacts.py` and `git diff --check` — pass. The committed dependency validation also reruns successfully: 51 edges/seven selectors. Frozen intent, seven manual records, eighteen unchecked observations, 69 PNG/Verify baselines and eight root gitlinks are preserved.
>
> - Browserless migration-wording reproduction: 0 passed / 1 failed / 0 skipped / 0 flaky, zero retries, same exact error as both hosted Chromium attempts. Pinned DocFX matcher probe returns False/exit 0 when installed and exits 1 with an empty cache; the missing-prerequisite explanation remains a supported inference because hosted validation masks the underlying exception. Full commands and raw diagnostics remain in the result/scratch.

### spec-13-6-restore-generated-field-description-layout.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-restore-generated-field-description-layout.md)

> title: 'Story 13.6: Restore generated field description layout'
> type: 'bugfix'
> created: '2026-10-18'
> status: 'done'
> route: 'oneshot'
> story_id: '13.6'
> baseline_commit: '6ab8d2daac6d2ee8ef2f0ce8686cb446d0b6dd0b'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Generated field descriptions became inline siblings when moved out of Fluent's replaceable validation slot. Helpers now sit beside their editors, displacing later specimen content by 48 pixels in the retained Chromium comparisons. The latest accessibility result also incorrectly says no artifact-size threshold exists.
>
> **Approach:** Use the existing FluentText block-layout parameter while preserving persistent descriptions, stable IDs, projected accessibility relationships and single validation errors. Extend the existing generator and destructive-command browser regressions, rebuild the Debug host, and compare against unchanged approved images. Correct the result's artifact-size reporting using the existing 50 MiB per-root validator, preserving every historical packet. Restore stale build assets against the declared catalog before rerunning the existing affected analyzer checks. Attribute every result to the actual current root and submodule identities. Preserve all approved PNGs, the two generated-grid text approvals, dependency declarations, policy and submodule pointers; keep Story 13.6 and its sprint entry in review while human, platform and owner gates remain open.
>
> </frozen-after-approval>

### spec-13-6-stabilize-remaining-automated-verification.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-stabilize-remaining-automated-verification.md)

> title: 'Story 13.6: Stabilize remaining automated verification'
> type: 'bugfix'
> created: '2026-10-17'
> status: 'done'
> route: 'dispatch'
> story_id: '13.6'
> baseline_commit: '27e7605d0032cb118332f131e6b022d9cb534ac9'
> review_loop_iteration: 0
> context:
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** A retry-cleanup assertion and a Firefox dark-shell contrast flake undermine repeatable Story 13.6 evidence.
>
> **Approach:** Synchronize cancellation observation, investigate the real Firefox overlap, and refresh the existing result. Preserve prior story decisions.
>
>
>
>
> - Debug-build Shell.Tests; run `EventStoreClientTests` with xUnit `-class`, then the configured lane/five exclusions. Set `DiffEngine_Disabled=true`; record restore/asset limitations.
> - `npm --prefix tests/e2e run typecheck`; Firefox dark-shell case: `--workers=1 --retries=0 --repeat-each=5`.
> - Browser changes require the existing three accessibility specs on all three engines and existing per-run/attempt validators; preserve failures/images.
> - `node --test tests/e2e/scripts/a11y-state-evidence.test.mjs`; visual governance; `git diff --check`.
>
> Parent implementation audit: all three execution tasks and the three acceptance criteria are satisfied for this bounded stabilization. The four initial/retry × late-success/fault cleanup cases passed in the rebuilt 69-test class and configured Shell lane. Firefox causal replay fails on the original helper; the current helper passes all five zero-retry journeys and five positive/negative fixtures. The complete three-engine lane covers 320px, spacing and reduced-motion cases and retains every visual failure and skip. Artifact-authority tests pass 12/12; all 116 state rows per engine have final-attempt attribution. The refreshed result explicitly retains version/visual, platform/manual and owner gates as open. Parent source/image hash audit passed. [Verification report](evidence/story-13-6/2026-10-16-gap-closure/stabilize-2026-10-17/report.md) records 571/12/0/2 browser and 3693/2 Shell outcomes; this does not establish Story 13.6 completion.
>
> Post-review verification: P1–P10 are patched; all thirteen individual findings retain their verified verdicts above. Six new geometry negatives plus the original clipping fixture execute 20 passes and one explicit WebKit capability skip. Five evidence-tool checks pass, including optimized-Python corrupt-input and missing-root preservation cases. Parent replay confirms the five former geometry false passes now reject. The final configured browser lane is 588 passed / 12 visual failures / 0 flaky / 3 skipped / 603; the Firefox five-repeat lane is 10/10 without retries. The configured Shell lane remains 3693 passed / 2 policy failures, with all four cleanup rows passing. An omitted existing Test notice setting was corrected in the parent verification launch; its interrupted failed attempt remains retained and no production default changed. [Current verification](evidence/story-13-6/2026-10-16-gap-closure/stabilize-2026-10-17/parent-verification/configured-host/report.md) binds `sha256:e23d846e6e8f87f26f997866a8e82aa355e8ae89f1f94b67d4fa793add1db7b0`. Story 13.6 remains in-review and incomplete for retained visual/catalog/platform/manual/owner gates.
>
> The done status closes this bounded stabilization specification only. Sprint Story 13.6 remains in review and incomplete until its retained automated, platform, manual and owner gates are satisfied. The explicit no-staging/no-commit/no-push constraint remains in force.
>
> ### Review Findings
>
> Code review of `02626ead` (5 code files, +186/−14), 2026-10-18.
>
> - [x] [Review][Decision] Production source changed beyond the spec footprint — Implementation Notes limit the footprint to "existing tests/helper/result" and the Code Map says "No production fix is established", yet `FcCommandPalette.razor.cs` (entry focus now follows `containDialogFocus`, two `_disposed` returns) and `fc-focus.js` (permanent `previousActiveElement` override, native `cancel`/`close` listeners) changed. The diff is not tied to the two stated problems (retry-cleanup assertion, Firefox dark-shell contrast). Options: (1) accept as a sanctioned production fix and record it in Spec Change Log / Code Map; (2) split it into its own story or spec and revert it from this one. **Resolved 2026-10-18: option 1 — accepted; recorded in Spec Change Log.** [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:273, src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:113]
> - [x] [Review][Defer] Palette `_disposed` guards are untested — no bUnit test holds the keyboard/focus interop pending, disposes, then releases and asserts `focusElement` is not invoked. Removing both guards keeps every existing test green. [src/Hexalith.FrontComposer.Shell/Components/Layout/FcCommandPalette.razor.cs:113] — deferred: narrow harm (post-dispose focus/interop call); the ordering change itself is covered by the new e2e test.
> - [x] [Review][Defer] `host.shadowRoot?.querySelector('dialog')` read once at registration; if Fluent has not rendered the native dialog yet, `cancel`/`close` listeners are never attached and `containedDialogs.add` blocks retry [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:296] — deferred (unverified medium): already recorded in `deferred-work.md` from `spec-13-6-make-browser-accessibility-verification-repeatable.md`; settle with the actual Settings/palette component under delayed Fluent native initialization.
>
> #### Rejected
>
> - `previousActiveElement` override unscoped (Blind, Edge, Auditor) — false: it sits inside `if (testId === 'fc-palette-root' || testId === 'fc-settings-dialog')`; the destructive dialog is untouched.
> - `state.dismissed` never reset on reuse (Blind, Edge) — false: `dialogReturns.set(host, {...})` builds a fresh state on every opening, and the reuse regression test covers it.
> - `defineProperty` may throw on a non-configurable property (Edge) — false/unreached: the property is writable (`host.previousActiveElement = null` just ran) and the e2e lanes pass.
> - Cancelled Escape disarms tracking (Edge) — low, no demonstrated path where the palette or Settings cancel is prevented; the fix adds a branch.
> - `_disposed` early return suppresses palette feedback/speech (Auditor, Edge) — false: `QueueActivationFailureStatus` already stops on `_disposed` (line 494), so a disposed palette never spoke.
> - R15 test dropped its explicit `containDialogFocus` call (Blind, Auditor) — low: the test now exercises the component's own containment and fails on its focus assertions if it never attached.
> - Zoom guard only when `plane` is set / `'1.0'`, `'100%'` forms (Blind, Edge) — low: browsers serialize computed zoom as a number, and the non-plane path is not circular-radius coverage.
> - NaN / percent / elliptical radii (Blind, Edge) — false: they fail closed (`covered()` returns false), never over-certify.
> - Missing `filter`/`clip-path`/`mask`/`mix-blend-mode` check, `corner-shape` absent on engine (Edge) — pre-existing and low; engines without `corner-shape` cannot paint bevel either.
> - Untested `scale`/`rotate`/`transform`/`backgroundClip` disqualifiers and capability-skipped bevel test (Blind, Verification Gap) — low: fail-closed conditions; adding per-branch tests is disproportionate.
> - Brittle `setTimeout` stack match / `fc-keyboard.js` route rewrite / leaked `__aeReleasePaletteEntry` (Blind, Edge, Auditor, Verification Gap) — low/false: a miss fails loudly via `queued > 0`, and the page is fresh per test.
> - `.gitattributes` names directories that do not exist (Blind, Auditor) — false: both are tracked (104 and 36 files).
> - No `EventStoreClientTests` / `accessibility-state-matrix` / result hunks, unseen P6–P10 patches (Auditor) — false: those changes live in earlier commits, outside the reviewed diff.
> - Spec status `done` vs `review_loop_iteration: 0` (Auditor) — rejected: the fix would edit the spec under review.

### spec-13-6-validate-state-screenshot-pngs.md

[Unchanged archived record](../../../archive-v6/build-records/spec-13-6-validate-state-screenshot-pngs.md)

> title: 'Story 13.6: Validate state screenshot PNG integrity'
> type: 'bugfix'
> created: '2026-10-18'
> status: 'done'
> route: 'oneshot'
> story_id: '13.6'
> baseline_commit: '4ee1009c947886a0437b3b93b8cabd433920b8de'
> context:
>   - '{project-root}/AGENTS.md'
>   - '{project-root}/_bmad-output/implementation-artifacts/epic-13-context.md'
>
>
> **Problem:** Story 13.6 still accepts matching nonempty screenshot and authoritative-attachment bytes even when they are not decodable PNG images. This leaves the PNG-integrity portion of deferred BH12 unresolved.
>
> **Approach:** Require a complete, decodable PNG with positive dimensions and bounded decoding before accepting an owned system-state screenshot. Reuse the PNG decoder bundled with the pinned Playwright package without changing dependencies. Add meaningful valid-image and matching-corruption regressions, preserve existing image ownership and the attributed WebKit media-only branch, and replay the hash-bound retained three-engine matrix through the new validator. Record exact source identity, commands and results in a scoped evidence packet and the existing accessibility result; append the BH12 resolution without editing historical evidence. Preserve all approved images/text snapshots, dependencies, policies and submodules. Broad artifact-size failures, visual/catalog decisions, actual zoom/devices/manual AT, platform gaps and owner approvals remain open; parent Story 13.6 and its sprint entry remain in review.
>
> </frozen-after-approval>
