---
title: 'Deliver the complete deadline instruction once'
type: bugfix
ticket: 26
created: '2026-12-18'
status: built
baseline_revision: 'd0b4626d8ff4a5fbcf94341d2bad3562b6f3a7ee'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R5

Operators can miss the unconfirmed outcome. The [native receipt](../../../review-oi-16-story-17-24.md) counted 16 polite writes and two intact queued instructions. Isolate the transition common to all focus paths. Preserve the active announcement channel and test actual operations through late confirmation.

## Boundaries & Constraints

**Always** preserve resource strings, one polite owner, immediate terminal delivery, local closure, separate authoritative reconciliation, keyboard intent and named static fallback.

**Never** force focus for speech, replay, add a delay, change the deadline or implement 17.27–33. Preserve pending 17.25 and 17.16, open OI-16, prior evidence, plans and other edits. Stop before code review.

## I/O & Edge-Case Matrix

| ID | Input | Expected | Failure check |
|---|---|---|---|
| R5 | Poll interval/limit 1000/25, 0/25, 1000/0 | Same messages in all profiles | Either zero disables requests |
| R5 | Acknowledgement + 9,999/10,000 ms and deadline −1/at/after for 17 and 120 s | AM-12 after coalescing, AM-17 and AM-24 once each | Reject deadlines ≤10 s, suppress after prior resolution and after exhaustion |
| R5 | Start over removed, untouched submit, Shift+Tab late | Amount 2 → Note OI16 or submit → Inline + popover | No body landing or clipped ring, normal and forced colors at 1280×900 and 320×225 |
| R5 | Populated insertion/replacement, text edits, transient or identical writes | Count each in order, nested insertion once | Detect owner churn and duplicates, unchanged render silent |
| R5 | Two operation identities with same copy | Independent complete sequences | No cross-operation suppression |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor` previously added a named focusable group around both the form and FcSurfaceStatus at exhaustion. `wwwroot/js/fc-focus.js` needs a fallback only if watchRecoveryFocus cannot restore an editor.
- `tests/e2e/helpers/announcement-observers.ts` records writes on palette, grid and form surfaces, including transient values and owner changes.

## Tasks & Acceptance

- [x] First demonstrate failures in `tests/Hexalith.FrontComposer.Shell.Tests/Components/Lifecycle/FcLifecycleWrapperThresholdTests.cs`, `Options/FcShellOptionsValidationTests.cs` and `tests/e2e/specs/` observer controls. Extend existing C# methods/theories to preserve the identifier inventory. Record red results before fixing.
- [x] Strengthen shared observers, wire `palette-native-accessibility.spec.ts`, extend `projection-command-announcements.spec.ts` deadline hosts and full unfiltered sequence, next Tab and ring checks.
- [x] Keep wrapper semantics stable and localize the separate recovery target. Exercise it in `shell-key-filter-reconnect.spec.ts`. Check `Options/FcShellOptionsThresholdValidator.cs` with a 5 s prompt and enforce the fixed AM-17 boundary independently if needed.
- [x] Record focused checks and native evidence separately here. Report when red, when product is ready to build and when tests are ready for verification.

**Acceptance criteria**

- R5 When unresolved with time remaining at ten seconds, the owner shall publish “Confirmation is taking longer than expected. Review status or continue working.” once.
- R5 When time expires, the owner shall immediately publish “Confirmation was not received. Review status later or continue working.” once in the current locale.
- R5 When each eligible instruction fires, NVDA shall queue the complete text once. Observe through ≥24 s from submit with 20.5 s confirmation.
- R5 When correlating acknowledgement, identity, mutations, accessibility events, focus, cancellation and Speaking, QA shall distinguish absent, partial, duplicated, intact and unavailable evidence.

## Implementation Notes

### Attribution · 18 December 2026

The [17.24 report](../../../review-oi-16-story-17-24.md) covers source `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. All 42 retained manifest entries verified. The 16 deadline trials each wrote once and included the new grouping in NVDA context. Recounting native7–9 gives two complete records, three “Confirmation wa” fragments (including native9:579 at 21:23:45.689), two ambiguous “Co” fragments, nine absent and zero duplicates. No browser event or cancellation trace survives from that run.

**Erratum to the 17.24 count (2026-12-19).** At 400% with 1000/25 and surviving focus, `native9.log:579` at 21:23:45.689 records “Confirmation wa”. This gives three such fragments and nine absent instead of two and ten. The two ambiguous fragments, 2/16 complete and original receipt are unchanged.

Compared with the [earlier receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363), change `7219799298e150928dc82024ba284efc327080d7` made the entire wrapper a named, focusable group specifically at exhaustion. That changed the accessibility subtree around both the active control and the live owner during publication. A stable DOM element alone did not protect delivery.

**Reproduction before correction.** On Windows, the same polite DOM owner survived all four new baseline operations. In each, Firefox hid the accessible child that emitted text insertions at AM-12 and AM-17. Only one AM-24 insertion reached that same child before the hide. Only that trial queued the full instruction. The others produced a focus event and grouping context without complete speech. The difference occurred with untouched focus as well as removal. The passing baseline used disabled polling.

| Poll interval/limit · path | AM-24 write CET | Child ID | Terminal insertion / hide relative to write | NVDA complete |
|---|---|---|---|---|
| 1000/25 · submit, 100% | 22:08:43.702 | −569 | absent / +15 ms | absent |
| 0/25 · removal, 100% | 22:09:10.984 | −815 | absent / +18 ms | absent |
| 1000/0 · late move, 100% | 22:09:38.332 | −1082 | +5 / +19 ms | 22:09:38.377 |
| 1000/25 · submit, 400% | 22:11:09.106 | −447 | absent / −4 ms | absent |

The event hook recorded [Firefox WinEvents](https://learn.microsoft.com/en-us/windows/win32/winauto/event-constants) and [IAccessible2 text insertions](https://accessibility.linuxfoundation.org/a11yspecs/ia2/docs/html/_accessible_event_i_d_8idl.html). IDs are correlated by the unique child reporting inserts at both earlier writes within −15 to +320 ms. Event timestamps use Windows ticks and the DOM observer uses wall time. Small signed differences include sampling and clock jitter. There is no direct DOM-to-IA2 mapping or internal Firefox trace. The 400% baseline logged a cancellation at the next Tab, 1.365 s after the missed write. The three desktop probes lacked speech-manager debugging. The evidence supports loss at the accessibility transition, without attributing individual historical fragments to a specific NVDA cancellation.

**Correction.** Only the non-live outcome now receives the fallback role, localized name and programmatic focus target. Removal tries an editor first. The owner and form keep their ancestor semantics. The same 10 s threshold now governs scheduling and validation even with a 5 s action prompt. Resource strings, coordinator, immediate publication, polling and reconciliation are unchanged. Shared observers reconstruct each batch from child lists and previous text values to retain transient writes in order.

### Automated evidence

Before changing product code the Release Shell tests failed 4/292 cases on wrapper semantics and invalid deadlines of 9,999 and 10,000 ms. Observer controls failed 10/10 across Chromium and Firefox. A subsequent sibling-order control failed in both before correcting traversal. See `test-red.log`, `observers-red.log` and `siblings-red.log`.

SDK 11.0.100 Release builds of Counter.Web and Shell.Tests passed with zero warnings and errors. The final direct xUnit run passed **390/390**, zero skips (`localized-receipt.log`). Two distinct operations on one surface exercised both deadlines and all profiles, including 249/250 ms coalescing, threshold and deadline boundaries, late confirmation and zero requests in either disabled profile. Early resolution was quiet through the deadline. The default deadline test verified English and French (fr-CA) live and visible text. TypeScript passed under Node 24.22.1. Final observer and keyboard reconnect controls passed 22/22 in Chromium and Firefox.

The broader Chromium and Firefox run passed **178**, with two existing Firefox skips for Chromium-only unmapped rejection recovery. All **72/72** deadline cases passed across polling, focus, viewport and normal/forced colors. Each checked the unfiltered AM-12 → AM-17 → AM-24 sequence through at least 24 seconds, values, same-turn focus, ring geometry and next Tab. After the sibling-order change to the shared observer, an overlapping **50/50** passed including the final controls, grid, palette, form and six 320×225 deadline cases. These counts overlap. Native zoom and speech were measured separately.

### Windows verification · before code review

Codex operated Windows 11 26H2 build 26300.10253, Firefox 155.0.1, Geckodriver 0.37.1 and NVDA 2026.2 AMD64 with English OneCore, add-ons disabled and automatic page reading off. The specific voice was not recorded. This run used 144 DPI at 150% display scaling. Ctrl+0 gave 1280×900 at DPR 1.5. Sixteen Ctrl+Plus steps gave 320×225 at DPR 6 with browser chrome visibly showing **400%** (`after/firefox.png`). CSS zoom and visual viewport scale stayed at 1.

The driver filled Batch Increment with Amount 2 and Note OI16 on the Counter.Web Release Test host at `/counter`. Windows Enter submitted. Focus either remained on submit, moved by Tab to Start over until its removal, or returned by late Shift+Tab. The driver checked foreground ownership, viewport and document focus. The hosts used the same 10 s threshold, 17 s deadline and 20.5 s simulated confirmation, on loopback ports 4474 (1000/25), 4475 (0/25) and 4476 (1000/0). The first desktop sizing attempt failed before submission and is excluded.

**Queue result.** All 18 operations had exactly one complete AM-12, AM-17 and AM-24 write and matching NVDA Speaking record. All 18 terminal sequences also appeared once in OneCore's synth input. No missing, partial, duplicated or late terminal record was observed through 24.863–25.453 s from submit. The same accessibility child reported all three insertions and remained exposed at the deadline in 18/18. Only removal produced a focus event at that point. Amount retained 2 and Tab reached Note with OI16. Surviving and late-moved focus stayed on Batch Increment and Tab reached Inline + popover.

| Zoom · path | Full AM-24 queued, all three profiles | Cancellation within 5 s of queueing |
|---|---|---|
| 100% · removal | 3/3 | 3/3 at +124, +163, +149 ms |
| 100% · submit or late move | 6/6 | 0/6 |
| 400% · removal | 3/3 | 3/3 at +174, +147, +158 ms |
| 400% · submit or late move | 6/6 | 0/6 |

**High residual risk for Framework and QA review.** On all six removals NVDA called `SpeechManager.cancel` during recovery to Amount. OneCore signalled done 1 ms after each cancellation. An operator may miss the outcome despite the correct queue record. For example, at 100% with polling enabled the write was 22:12:02.734, the complete Speaking record .869, cancellation .993, synth done .994 and the Amount record 22:12:03.014. With focus retained, the comparable write at 22:13:26.443 was queued at .493 with no cancellation before the next Tab. This is separate from the original loss before queueing.

The additional `TZ=Europe/Paris python3 validate.py` no-cancellation check **failed** (exit 1, line 12). See `native-results.log` and `python3 cancellation.py`. No human listening or audible completion is claimed. Preserve immediate delivery and keyboard recovery for review. No delayed replay was added. This pre-review run cannot serve as the independent 17.33 receipt. OI-16 stays open, 17.25 and 17.16 pending.

### Verification procedure and provenance

The working branch advanced externally from `c2f53697c9a9ec338dae821e636509498f92f4e4` to `d0b4626d8ff4a5fbcf94341d2bad3562b6f3a7ee` during investigation. Only the Builds gitlink changed. The actual checkout remained `3702ce2dfe9a505339def782e7c5871205cea3b4`, while HEAD points to `b3f1e2a9c67a0c974a022697707aab8cfb7a3247`. All seven pre-existing 17.23 file hashes matched the frozen inputs before editing. The tests used disposable working copies including those edits. This is local implementation evidence with no matching hosted review or CI. The existing npm critical advisory remains open. No dependencies were updated.

The SHA-256 digest of `SHA256SUMS` is `56ae64ac61bb133ddc830c3a1cbda1108b9201238d5ea83c21efbe35d78e8008`. It includes the product and test file hashes, red and green results, capture scripts, zoom evidence and `native-summary.log` with per-operation submission, acknowledgement, write and queue times, accessibility identity, focus, cancellation and observation duration. The earlier evidence and built plans were preserved.

## Plan Change Log

### Review patches · 19 December 2026

Applied the recorded decisions on source `8b637bafe8ecb4e93622d5a80f6d22070fcfd481` with uncommitted changes. Restored the clean Builds checkout with `git submodule update references/Hexalith.Builds` to HEAD’s existing pin `b3f1e2a9c67a0c974a022697707aab8cfb7a3247`. No gitlink, package, receipt or ticket changes. The December 18 native run remains attributed to its original inputs.

- **F1, F4, F5.** The timing check reads the shared lifecycle constant. Startup reports both violated limits independently. The public range is unchanged. Updated both XML comments and the Shell reference. Docs validation also required one missing parameter row for the existing projection recovery heading.
- **F7–F10, F31.** Failed outcome focus falls through to the form heading and then the route heading. At 320×225 Chromium found Fluent text over the outward ring in both color modes. Applied F6’s conditional inset to that target alone. The real standalone wrapper passed both modes in all three engines. Tests pin the direct child and static states, prompt timing, localized copy and heading, distinct revisions, early resolution and silence after closure, including request counts.
- **F11–F16, F39–F41.** The shared observer reconstructs ancestry, live attributes, roles and text at each write. It detects owner churn, excludes detached and muted edits, reports a missing input with a negative delay and flushes on stop. Summary snapshots preserve ordered references and unlinked errors. Controls cover timing and focus directly.
- **F32–F33.** One owned host per viewport and polling profile serves fresh contexts, normally six hosts per engine. Startup checks the configured assembly and child process. The test budget is 90 s with 16 s for the terminal assertion. Test-only acknowledgement and syncing delays are 25 ms each to fit the 250 ms coalescing window. The 17 s deadline, 20.5 s confirmation delay and ≥24 s observation remain. Tests compare all form writes with the single owner and check wrapper semantics.
- **F3, F36.** See the erratum and [open cancellation handoff](../../../deferred-work.md#story-1726--deadline-speech-after-focus-recovery). Framework and UX review the six cancellations in 17.32. QA checks queued and audible completion separately in 17.33. UX and Product decide disposition in 17.25. No delay, replay or change to Amount recovery. OI-16 stays open, 17.25 and 17.16 pending.

## Review Triage Log

### Quick review · 19 December 2026

| R5 finding | Verdict | Evidence and disposition |
|---|---|---|
| Q1 · Warning at expiry | High · defer | A disposable bUnit probe held the callbacks until 120 s and ran the degraded tick before the deadline tick. Both AM-17 and AM-24 reached the subscriber. The baseline already lacked the time check in `ScheduleDegraded`. Framework owns the open correction. |
| Q2 · Fallback focus | Medium · patch | With the outcome and local heading missing, the reconnect fixture landed on the other form. Recovery now tries the local heading then the shell route heading. Generated command pages mark the route h1 as their form heading. |
| Q3 · Owner continuity | Medium · patch | Removing and reinserting the observed section or its parent in one batch counted a detached write and hid the interruption. The observer now checks historical attachment to the document and records the populated subtree on reattachment. |
| Q4 · Implicit live regions | Medium · patch | The deadline selector missed empty status, log and output elements. The form now uses the shared live-region selector, with a control for implicit and explicitly muted owners. |

## Design Notes

The fallback is a sibling of the polite owner. It remains outside normal Tab order. The existing watcher still checks mounted scope, actual removal and whether focus has already moved.

## Verification

Run the following in a `run-with-temp` copy. Local commands, logs, digests and native captures are under `~/.local/state/frontcomposer-17-26/`.

- `dotnet build samples/Counter/Counter.Web -c Release` and `dotnet build tests/Hexalith.FrontComposer.Shell.Tests -c Release`.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll` with repeated `-class` arguments from `localized-receipt.log` for FcLifecycleWrapper*Tests, FcLifecycleRestartTests, FcShellOptionsValidationTests, PendingCommandPollingCoordinatorTests, PendingCommandOutcomeResolverTests, PendingCommandPollingDriverTests, FcSurfaceStatusTests and SurfaceAnnouncementCoordinatorTests.
- In tests/e2e, Node 24.22.1 and Playwright 1.64.1, `npm ci`, `npm run typecheck` and `npx playwright test specs/{announcement-observers,palette-native-accessibility,speech-transitions,policy-gated-command-authorization,projection-command-announcements,shell-key-filter-reconnect,command-lifecycle-budgets,retry-and-degraded-state-handling}.spec.ts --project=chromium --project=firefox --workers=7`. See `browser.sh` and `current-browser.sh` for the additional focused run.
- In the local evidence directory, `TZ=Europe/Paris python3 check.py before2 before3 after` compares the recorded native operations, owner, focus and speech. `sha256sum -c SHA256SUMS` verifies the retained files.

### Patch verification · 19 December 2026

Local logs, exact command list (`commands.txt`) and hashes are in `~/.local/state/frontcomposer-17-26-patches-20261219/`. The Debug AppHost started under `aspire run` and `aspire describe` listed running and waiting resources. Release verification used disposable copies with the restored Builds checkout, SDK 11.0.100, Node 24.22.1 and Playwright 1.64.1. No hosted run or new Windows receipt. The SHA-256 digest of the patch evidence manifest `SHA256SUMS` is `63aa6dfbc880fc44baa6d7a0feff3d9e0ce1524472b883d16376b387347e6230`.

| Check | Result |
|---|---|
| Before correction | The canonical timing test failed at line 1218. Four of eight option cases missed the independent diagnostic. Chromium failed 13 of 25 observer and reconnect checks. Both 320×225 standalone color modes exposed the outward outline overlap. |
| Release builds and direct xUnit | Counter.Web, Shell.Tests and Testing.Tests built cleanly. The class list above passed 396/396. Testing.Tests passed 208/208. Infrastructure, Fluent and localization governance passed 92/92 and the identifier seal passed 1/1. |
| `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-build --filter-trait "Category=GovernanceBuild" --results-directory ./TestResults/governance-build --report-xunit-trx --no-artifact-post-processing` | 3/3 passed. |
| `pwsh ./eng/validate-docs.ps1` | Passed in isolation after adding the missing parameter row. A concurrent governance rebuild removed intermediate files during the first recheck. |
| `npm ci`, `npm run typecheck`, `npm run test:a11y -- --workers=4`, `npm run validate:a11y-artifacts` | Install, typecheck and artifact validation passed. Chromium passed 432/432. npm still reported one critical advisory. No dependency changes. |
| Eight specs above, plus `--project=webkit --workers=6` separately | Chromium/Firefox first ran 199 passes, 14 failures, 1 interrupted and 2 skips. WebKit ran 93 passes, 9 failures, 4 interrupted and 2 skips. Governance rebuilt the host during the runs. All 15 and 13 affected cases passed with `--last-failed --workers=5` on an isolated build. Matching test IDs gives 320 unique passes and 4 existing Chromium-only rejection skips. All 108 deadline cases and 6 standalone ring cases passed. WebKit forced colors cover the media query only. |
| Retained native evidence | `sha256sum -c SHA256SUMS` passed 40/40. `TZ=Europe/Paris python3 check.py before2 before3 after` reproduced the four baseline and 18 corrected records. `TZ=Europe/Paris python3 validate.py` still exits 1 at line 12. See F3 above. |

**Open verification blockers**

The Release default lane returned exit 2 with 9,380 passed, four failed and zero skipped. All eight modules produced TRX and Cobertura files. The exact command was

```bash
DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing
```

- Two `CounterStoryVerificationTests` snapshots omit the existing `h2.fc-projection-recovery` element. Both `CounterProjectionView_LoadedState_RendersColumnsAndFormatting` and `StatusProjectionView_NullAndBooleanValues_RenderSnapshot` also failed on unpatched HEAD with the restored Builds checkout.
- `AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` failed on both trees. The effective version is 7.1.0 and the catalog expects 7.2.0. No dependency or snapshot updates.
- Intermittent test failure in `HeldGeneratedScrollCleanupCannotTargetReplacementGeneration`. bUnit reported an incomplete `disposeViewKey` invocation in the full run. The same test passed on unpatched HEAD and passed 1/1 on the patched tree with `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method '*HeldGeneratedScrollCleanupCannotTargetReplacementGeneration'`. The Release gate remains red.
- `python3 references/Hexalith.Builds/check.py` on clean HEAD reached the CLI suite and stopped with 391 passes and two failures including the missing projection reference. The patched Release lane passed all 393 CLI tests. The shared checker refuses uncommitted inputs, so its full gate remains outstanding.
- `python3 eng/dependency_graph.py --root . validate` requires `--commit`. Symbolic `HEAD` is refused. With `--commit "$(git rev-parse HEAD)"` it reports “consumer source projection owner pin changed” for Platform `e2985c46a27cc9c29fafb3fbb0ae0c231295202c`. No dependency reseal.

### Quick review verification · 19 December 2026

This pass used uncommitted inputs on `8b637bafe8ecb4e93622d5a80f6d22070fcfd481` with Builds `b3f1e2a9c67a0c974a022697707aab8cfb7a3247`. Local commands, source hashes and logs are in `~/.local/state/frontcomposer-17-26-quick-Oq7lyKSN/`. No hosted CI or new Windows run.

- Before correction, Chromium failed 3/6 competing-heading and reattachment cases. The disposable `DelayedDegradationAtDeadline` probe failed 1/1 with the extra AM-17. See Q1 and the [integrated review note](story-review-the-integrated-accessibility-corrections.md#notes).
- The first isolated AppHost build hit MSB4018 on a shared Debug file. The retry with `DOTNET_PROCESSOR_COUNT=4` started, reported 10 running, 2 starting and 20 waiting, then stopped. Both Release builds above passed cleanly. The same focused classes passed 396/396, governance classes 92/92, inventory 1/1 and GovernanceBuild 3/3. DocFX passed.
- TypeScript passed. The eight Playwright specs passed 220 in Chromium and Firefox and 109 in WebKit. All 108 deadline and 6 standalone focus cases passed. Four existing Chromium-only rejection cases skipped across Firefox and WebKit. The 84 passing observer and keyboard checks overlap these totals. Chromium accessibility passed 432/432 and artifact validation passed. npm still reported one critical advisory.
- The retained native manifest verified 40/40. The replay confirmed 18 complete queued instructions. `TZ=Europe/Paris python3 validate.py` still exits 1 on line 12 for cancellation on all six removals. Audible completion remains unverified.
- The Release default command above exited 2 with 9,372 passed, 12 failed and zero skipped across eight modules. The disposable copy lacked the Builds submodule’s Git metadata. Restoring the copied metadata resolved nine failures on direct rerun (2 CLI and 7 SourceTools). The two projection snapshots and the Aspire catalog mismatch above still fail. The earlier scroll cleanup failure did not recur. Verification remains blocked and the plan stays in review.

The SHA-256 digest of this run’s `SHA256SUMS` is `7e40d49cd5dcacd591a1909323eaeb81f034d04ab8aa9b8a88983adfb083243a`.

## Code Review

### 2026-12-18

**Code review complete.** 9 `decision-needed`, 18 `patch`, 21 `defer`, 1 rejected.

_Reviewed diff: full plan baseline against `d0b4626d8ff4a5fbcf94341d2bad3562b6f3a7ee` (33 files, +2,078 / -192, including bundled uncommitted Story 17.23/17.24/PO-replan edits and `references/Hexalith.Builds`). Lenses run: `blind-hunter`, `edge-case-hunter`, `verification-gap`, `intent-alignment` (80 raw findings, 48 grouped, 1 rejected)._

- [x] [Review][Patch] (F2, high) Working tree downgrades Hexalith.CiCd-owned references/Hexalith.Builds pin and invalidates 17.26 provenance [references/Hexalith.Builds] — references/Hexalith.Builds is checked out at 3702ce2dfe9a505339def782e7c5871205cea3b4 instead of HEAD d0b4626d8's b3f1e2a9c67a0c974a022697707aab8cfb7a3247 (v6.22.0), reverting a Hexalith.CiCd-owned gitlink in violation of AGENTS.md. Plan line 113 confirms every 17.26 build and test ran against the stale 3702ce2df checkout.
  Options:
  - (A) Restore references/Hexalith.Builds to HEAD (b3f1e2a9c67a0c974a022697707aab8cfb7a3247) via `git submodule update references/Hexalith.Builds` and re-run validation + `python3 references/Hexalith.Builds/check.py` (no gitlink edit).
  - (B) Keep 3702ce2df temporarily while splitting/archiving 17.23/17.24, then restore b3f1e2a9c before staging, committing, or pushing.
  Recommended: (A), because AGENTS.md reserves references/Hexalith.Builds to Hexalith.CiCd and validation must match HEAD's pin.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): restore `references/Hexalith.Builds` to `HEAD` (`b3f1e2a9c67a0c974a022697707aab8cfb7a3247`) via `git submodule update references/Hexalith.Builds` and re-verify + run `python3 references/Hexalith.Builds/check.py` (no gitlink edit).
- [x] [Review][Patch] (F3, high) NVDA cancels AM-24 speech on 6/6 Start over removals without recorded disposition or deferred-work handoff [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:779-782] — Although AM-24 queued completely in 18/18 native trials, NVDA called SpeechManager.cancel 124-174 ms after queueing (OneCore done 1 ms later) on all 6/6 Start over removals when fc-focus.js restored focus to Amount, causing validate.py to exit 1. An NVDA operator on Start over can miss the unconfirmed outcome. No follow-up entry was added to deferred-work.md or handed off in 17.32/17.33/17.25. Note: altering the no-delay/no-replay/immediate-delivery/restore-to-Amount contract requires human renegotiation of the plan's frozen intent rather than a unilateral code edit.
  Options:
  - (A) Record the 6/6 SpeechManager.cancel gap as an open deferred-work entry and hand it off in the 17.26 plan / 17.32 / 17.33 for UX + Product decision in 17.25, preserving 17.26's literal 18/18 queue scope and frozen no-delay/no-replay contract.
  - (B) Renegotiate 17.26's frozen intent and UX-AM-1/UX-FM-1 with UX and Product before accepting 17.26 (e.g., focus the outcome group or defer Amount restoration) and re-run Windows NVDA verification.
  - (C) Accept the residual risk in 17.26 with a named owner sign-off recorded in the plan and close without code changes.
  Recommended: (A), because 17.26's frozen intent forbids adding a delay/replay or altering Amount restoration unilaterally, yet the failed validate.py check must be explicitly tracked for Product/UX.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): record the 6/6 `SpeechManager.cancel` gap as an explicit open entry in `deferred-work.md` and hand it off in the 17.26 plan for UX + Product decision in 17.25/17.32/17.33; no code change.
- [x] [Review][Patch] (F5, medium) FcShellOptions [Range] / XML doc and front-composer-shell.md diverge from the new > 10,000 ms floor [src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs:325-330] — FcShellOptions.cs:325-330 retains [Range(1_000, 3_600_000)] with no mention of the 10,000 ms floor (previously 5_001..10_000 were valid when TimeoutActionThresholdMs = 5_000), and docs/reference/components/front-composer-shell.md:58-72 documents only MaxPendingCommandPollingDurationMs > TimeoutActionThresholdMs and states failures name both properties and their values.
  Options:
  - (A) Keep `[Range(1_000, 3_600_000)]` (preserving FcShellOptionsValidationTests.cs:287 and avoiding a public attribute change) and document the unconditional `> 10_000 ms` degraded-threshold rule in FcShellOptions.cs XML doc, FcShellOptionsThresholdValidator.cs XML doc, and docs/reference/components/front-composer-shell.md:58-72 (plus clarify that the fixed-threshold rule names `MaxPendingCommandPollingDurationMs` and the 10,000 ms threshold).
  - (B) Tighten the public `[Range(1_000, 3_600_000)]` attribute to `[Range(10_001, 3_600_000)]` (public surface change), update FcShellOptionsValidationTests.cs:287, and update XML docs and front-composer-shell.md.
  Recommended: (A), because it avoids an unrequested DataAnnotations attribute change and lets FcShellOptionsThresholdValidator report the exact reason (and both constraints when prompt > 10_000) for values in 1_000..10_000.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): keep `[Range(1_000, 3_600_000)]` and document the fixed `> 10_000 ms` degraded-threshold rule in `FcShellOptions.cs`, `FcShellOptionsThresholdValidator.cs`, and `docs/reference/components/front-composer-shell.md:58-72` (validate with `pwsh ./eng/validate-docs.ps1`).
- [x] [Review][Defer] (F6, medium) Outward focus ring on [data-fc-lifecycle-recovery]:focus can clip in tight or overflow-clipped containers [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.css:13-17] — FcLifecycleWrapper.razor.css:13-17 applies an outward outline and outline-offset of var(--strokeWidthThick) (4 px past each edge) without border-radius or inline/bottom spacing, and margin-block-start (line 82) applies only after form, risking AE-05 focus-ring clipping in tight or overflow-clipped containers at 320 px. — deferred: Option 2 selected (2026-12-19): Keep outward focus ring matching sibling summary/heading rings; verify in F8 at 320 px and switch to inset only if clipping occurs.
  Options:
  - (A) Change `[data-fc-lifecycle-recovery]:focus` to an inset outline (`outline-offset: calc(-1 * var(--strokeWidthThick))`) or add inline/block margin `var(--strokeWidthThick)` plus `border-radius: var(--control-corner-radius, 4px)` and verify in normal and forced colors at 320 px.
  - (B) Keep the outward ring matching `[data-fc-lifecycle-heading]:focus` (lines 72-75) and rely on geometry testing (F8) to determine whether any actual container clips it.
  Recommended: (A) (inset outline or reserved margin), because AE-05 requires the entire focus indicator visible and the outward 4 px ring has not yet been demonstrated unclipped at 320 px.
  Resolved (2026-12-19): Option 2 selected (2026-12-19): Keep outward focus ring matching sibling summary/heading rings; verify in F8 at 320 px and switch to inset only if clipping occurs.
- [x] [Review][Patch] (F7, medium) watchRecoveryFocus ignores fallback focusTarget return value and has no secondary fallback [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js:777-782] — fc-focus.js:777-782 calls stop() and does not inspect the return value of focusTarget(wrapper.querySelector(':scope > [data-fc-lifecycle-recovery]')) or fall back to [data-fc-form-heading='true'] / #fc-main-content h1, main h1 (unlike watchLifecycleSettle at lines 815-818), stranding focus on document.body if the direct child is missing, nested, hidden, or unfocusable.
  Options:
  - (A) Check `focusTarget`'s return value at fc-focus.js:781 and fall back to `[data-fc-form-heading="true"]` then `#fc-main-content h1, main h1` (matching watchLifecycleSettle at lines 815-818).
  - (B) Leave fc-focus.js:781 unchanged and rely on the pinned `:scope > [data-fc-lifecycle-recovery]` contract test in F10 (since FcLifecycleWrapper always renders it when DegradedExhausted).
  Recommended: (A), because it matches watchLifecycleSettle and prevents document.body stranding if the outcome element is hidden or wrapped, though no live caller currently triggers its absence.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): add 3-line fallback in `fc-focus.js:781` to `[data-fc-form-heading="true"]` then `#fc-main-content h1, main h1` (matching `watchLifecycleSettle`) when `focusTarget` returns `false`, and exercise in `shell-key-filter-reconnect.spec.ts`.
- [x] [Review][Defer] (F35, medium) Uncommitted working tree on main bundles multiple unrelated work items [working tree (main)] — Story 17.23, Story 17.24, PO replan (deferred-work.md, epic notes, 17.25, tickets.toml, 17.26-17.33), Story 17.26, and references/Hexalith.Builds are all mixed directly on main, violating AGENTS.md ('Start each product branch from current main') and preventing an auditable per-story candidate. Preserve 17.23/17.24's historical baseline_revision (c2f53697c) when separating. — deferred: Option 1 selected (2026-12-19): Keep uncommitted working tree in place during this fix pass; owner will branch from origin/main and separate stories before committing/pushing.
  Options:
  - (A) Leave working tree on `main` during this review-fix pass and have the owner separate 17.23, 17.24, PO replan, and 17.26 onto clean branches from `origin/main` before committing/pushing.
  - (B) Create a new product branch from current `main` (`d0b4626d8`) now for the combined working tree (or split commits/branches as specified).
  Recommended: (A), because AGENTS.md requires starting each product branch from current `main` and forbids creating branches/commits unless explicitly requested, and the owner may have a specific stacking order for 17.23-17.26.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): Keep uncommitted working tree in place during this fix pass; owner will branch from origin/main and separate stories before committing/pushing.
- [x] [Review][Patch] (F36, medium) 17.24 report misclassifies native9:579 'Confirmation wa' fragment as missing, contradicting 17.26 plan recount [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-deliver-the-complete-deadline-instruction-once-plan.md:67] — Verified in native9.log:579 that 400% 1000,25 Survive (21:23:45.689) logged 'Confirmation wa' (3 total, matching 17.26 plan line 67), whereas review-oi-16-story-17-24.md:98, 102 marks it missing and reports only 2 fragments. Both keep 2/16 complete; reconcile via an explicit erratum while preserving original receipt attribution.
  Options:
  - (A) Preserve review-oi-16-story-17-24.md untouched as the immutable prior receipt and add an explicit one-line erratum note in 17.26's plan explaining that native9.log:579 (21:23:45.689, 400% 1000,25 Survive) logged 'Confirmation wa' (3 fragments / 9 absent vs 17.24's 2 fragments / 10 absent; 2/16 complete unchanged).
  - (B) Amend review-oi-16-story-17-24.md:98, 102 with a dated erratum note referencing native9.log:579 while preserving original-receipt attribution and the 2/16 conclusion.
  Recommended: (A), because 17.26's frozen plan instructs preserving prior evidence.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): leave `review-oi-16-story-17-24.md` untouched as the immutable prior receipt and add a 1-line erratum beside line 67 of the 17.26 plan reconciling `native9.log:579`.
- [x] [Review][Defer] (F38, medium) Native Windows evidence is self-operated pre-review with disclosed instrumentation/provenance limits [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-deliver-the-complete-deadline-instruction-once-plan.md:65-115] — Plan lines 65-115 record a single-trial-per-cell, Codex-operated pre-review run without hosted CI/review, native Windows high-contrast, speech-manager debugging on 3/4 baseline probes, or direct DOM-to-IA2 mapping. It cannot serve as an independent QA acceptance receipt (deferred to 17.32/17.33). — deferred: Option 1 selected (2026-12-19): Accept disclosed pre-review native Windows trace for 17.26 handoff; independent QA replay, hosted CI, and OI-16 acceptance remain gated on 17.32, 17.33, and 17.25.
  Options:
  - (A) Accept the disclosed pre-review native Windows trace for 17.26's dev handoff, keeping independent QA replay, hosted CI, and OI-16 acceptance gated on Stories 17.32, 17.33, and 17.25.
  - (B) Hold 17.26 in review until an independent QA run records a fresh Windows trace with the specific voice, baseline speech-manager debugging, and native high-contrast verification.
  Recommended: (A), matching the Epic 17 replan's division of responsibilities (17.32/17.33 own the immutable candidate review/CI and independent native receipt).
  Resolved (2026-12-19): Option 1 selected (2026-12-19): Accept disclosed pre-review native Windows trace for 17.26 handoff; independent QA replay, hosted CI, and OI-16 acceptance remain gated on 17.32, 17.33, and 17.25.
- [x] [Review][Defer] (F44, low) 17.26 plan omits the specific Windows OneCore voice name [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-deliver-the-complete-deadline-instruction-once-plan.md:94] — Plan line 94 discloses the specific OneCore voice was not recorded; cannot be recovered without a fresh Windows run (covered by 17.33). — deferred: Option 1 selected (2026-12-19): Accept disclosed omission of the specific OneCore voice for 17.26 pre-review; capture the exact voice name in 17.33's independent Windows run.
  Options:
  - (A) Accept the disclosed omission of the specific OneCore voice for 17.26's pre-review run and require capturing the exact voice name in Story 17.33's independent Windows run.
  - (B) Re-run the Windows trace now with the voice name recorded and update the 17.26 plan.
  Recommended: (A), because 17.33 already owns the authoritative native receipt.
  Resolved (2026-12-19): Option 1 selected (2026-12-19): Accept disclosed omission of the specific OneCore voice for 17.26 pre-review; capture the exact voice name in 17.33's independent Windows run.
- [x] [Review][Patch] (F1, high) Moving DegradedAfterAcceptanceMs breaks reflection in TestingFailureModeTests.cs:1218 [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:29-31]
- [x] [Review][Patch] (F4, medium) FcShellOptionsThresholdValidator uses else if, suppressing the 10,000 ms failure when duration <= prompt < 10_000 [src/Hexalith.FrontComposer.Shell/Options/FcShellOptionsThresholdValidator.cs:83-87]
- [x] [Review][Patch] (F8, medium) Exhaustion fallback target is untested on a real rendered FcLifecycleWrapper with CSS and forced colors [tests/e2e/specs/shell-key-filter-reconnect.spec.ts:293-297]
- [x] [Review][Patch] (F9, medium) FcLifecycleWrapper .fc-lifecycle-outcome IsExhausted guard is untested on non-exhausted states [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor:97-112]
- [x] [Review][Patch] (F10, medium) Direct-child :scope > [data-fc-lifecycle-recovery] contract between FcLifecycleWrapper and watchRecoveryFocus is unpinned [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor:100-104]
- [x] [Review][Patch] (F11, medium) observeAnnouncements misses same-batch aria-live churn when single-mode owner starts null [tests/e2e/helpers/announcement-observers.ts:10-49]
- [x] [Review][Patch] (F12, medium) observeAnnouncements single-mode misses nested and pre-existing duplicate live owners [tests/e2e/helpers/announcement-observers.ts:54]
- [x] [Review][Patch] (F13, medium) observeLiveWrites ignores attribute history, omits role, reads final DOM, and crosses aria-live='off' descendants [tests/e2e/helpers/announcement-observers.ts:37-74]
- [x] [Review][Patch] (F14, medium) observeAnnouncements initializes changed = 0, failing open on delay >= 250 without an input event [tests/e2e/helpers/announcement-observers.ts:11]
- [x] [Review][Patch] (F15, medium) observeAnnouncements falsely records mutations made while a node was detached before same-batch reattachment [tests/e2e/helpers/announcement-observers.ts:38-64]
- [x] [Review][Patch] (F16, medium) observeSummaryFocus omits unlinked validation error items and ignores space-separated ARIA IDREFS [tests/e2e/helpers/announcement-observers.ts:117-123]
- [x] [Review][Patch] (F31, medium) bUnit lifecycle and option test coverage gaps (early resolution, post-exhaustion polling, revision increment, 5s/15s prompt, fr-CA) [tests/Hexalith.FrontComposer.Shell.Tests/Components/Lifecycle/FcLifecycleWrapperThresholdTests.cs:213-251]
- [x] [Review][Patch] (F32, medium) deadlineHost spawns 36 per-test processes per browser with tight 60 s timeout, hardcoded Release, and no fail-fast [tests/e2e/specs/projection-command-announcements.spec.ts:677-706]
- [x] [Review][Patch] (F33, medium) deadlineTest has tight exhausted-timeout headroom, coalescing flake risk, and missing outer-live/wrapper-attribute assertions [tests/e2e/specs/projection-command-announcements.spec.ts:736-782]
- [x] [Review][Patch] (F34, medium) Recorded 17.26 verification omits Testing.Tests, governance suites, Release default lane, npm run test:a11y, and WebKit [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-deliver-the-complete-deadline-instruction-once-plan.md:88-90]
- [x] [Review][Patch] (F39, low) observeAnnouncements skips surface itself if it matches the single-mode selector [tests/e2e/helpers/announcement-observers.ts:10]
- [x] [Review][Patch] (F40, low) observeAnnouncements stop() does not flush observer.takeRecords() before disconnecting [tests/e2e/helpers/announcement-observers.ts:79-82]
- [x] [Review][Patch] (F41, low) announcement-observers.spec.ts lacks direct tests for waitFromMessage and observeSummaryFocus [tests/e2e/specs/announcement-observers.spec.ts]
- [x] [Review][Defer] (F17, medium) preparePaletteEntry steals focus if focusElement cleared __fcOverlayOpenIntent or __fcModalReservation.moved is set (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:88-109] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js unchanged from 17.23); already tracked in deferred-work.md:9670-9672 for Story 17.27. Story 17.26's frozen plan forbids implementing 17.27-17.33 or modifying other edits.
- [x] [Review][Defer] (F18, medium) preparePaletteEntry strands focus on document.body when dialog.inert suppresses showModal autofocus and microtask aborts (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:103-108] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk; already tracked in deferred-work.md:9670-9672 for Story 17.27. Story 17.26's frozen plan forbids implementing 17.27-17.33.
- [x] [Review][Defer] (F19, medium) preparePaletteEntry focuses a synchronously replaced shadow input before shadowObserver runs sync() (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:95-107] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk; already tracked in deferred-work.md:9674-9676 for Story 17.27. Story 17.26's frozen plan forbids implementing 17.27-17.33.
- [x] [Review][Defer] (F20, medium) preparePaletteEntry returns early when !searchInput(), skipping Escape filter and focus containment (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:91-99] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js:95-99), not caused by Story 17.26. NOT yet tracked in deferred-work.md — record for Story 17.27/17.32.
- [x] [Review][Defer] (F21, medium) containDialogFocus('fc-palette-root') targets the first matching dialog rather than the opening host (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:99] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js:99 / fc-focus.js:266), not caused by Story 17.26. NOT yet tracked in deferred-work.md — record for Story 17.27/17.32.
- [x] [Review][Defer] (F22, medium) preparePaletteEntry does not guard defaultPrevented, dialog.open, or native event.newState (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:90-95] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js:90-95), not caused by Story 17.26. NOT yet tracked in deferred-work.md — record for Story 17.27/17.32.
- [x] [Review][Defer] (F23, medium) preparePaletteEntry microtask guards are untested (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:74] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js:74, 88-109), not caused by Story 17.26. !dialog.open and !palette.isConnected are NOT yet tracked in deferred-work.md — record for Story 17.27.
- [x] [Review][Defer] (F24, medium) Palette first-focus Escape test overwrites events.prevented and does not scope to fc-palette-search (17.23 hunk) [tests/e2e/specs/palette-native-accessibility.spec.ts:185-195] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (palette-native-accessibility.spec.ts:180-206); already tracked in deferred-work.md:9678-9680 for Story 17.27.
- [x] [Review][Defer] (F25, medium) Palette AM-28 test uses fixed 500 ms delay and stops observer before Escape (17.23 hunk) [tests/e2e/specs/palette-native-accessibility.spec.ts:275-293] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (palette-native-accessibility.spec.ts:275-295); fixed 500 ms sleep is tracked in deferred-work.md:9686-9688 for Story 17.27; early log.stop() before Escape is NOT yet tracked — record for Story 17.27.
- [x] [Review][Defer] (F26, medium) Palette geometry test measures active option only after typing 'counter' (17.23 hunk) [tests/e2e/specs/palette-native-accessibility.spec.ts:300-320] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (palette-native-accessibility.spec.ts:300-320); already tracked in deferred-work.md:9666-9668 for Story 17.27.
- [x] [Review][Defer] (F27, medium) Mapped rejection test reads summaries() and messages() only before Dismiss (17.23 hunk) [tests/e2e/specs/policy-gated-command-authorization.spec.ts:233-244] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (policy-gated-command-authorization.spec.ts unchanged from 17.23); already tracked in deferred-work.md:9690-9692 for Story 17.29.
- [x] [Review][Defer] (F28, medium) AM-18 test uses observeStatus(form) instead of observeLiveWrites(form) (17.23 hunk) [tests/e2e/specs/speech-transitions.spec.ts:20] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (speech-transitions.spec.ts unchanged from 17.23); already tracked in deferred-work.md:9690-9692 for Story 17.29.
- [x] [Review][Defer] (F29, medium) Drawer Escape test attaches return focusin listener before entry focus settles (17.23 hunk) [tests/e2e/specs/speech-transitions.spec.ts:54-65] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (speech-transitions.spec.ts unchanged from 17.23); already tracked in deferred-work.md:9698-9700 for Story 17.30.
- [x] [Review][Defer] (F30, medium) AM-04 grid test lacks repeat/state completion proof and filters out non-stale announcements (17.23 hunk) [tests/e2e/specs/speech-transitions.spec.ts:138-149] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (speech-transitions.spec.ts unchanged from 17.23); repeat-completion is tracked in deferred-work.md:9694-9696 for Story 17.31; line 148 `.filter(message === stale)` is NOT yet tracked — record for Story 17.31.
- [x] [Review][Defer] (F37, medium) Story 17.27 sets hitl = false despite high risk and native Windows visual verification [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/tickets.toml:317] — deferred: Edits ticket files (tickets.toml:317 and story-show-the-full-initial-palette-selection-at-400-percent.md:11) from the pre-existing PO replan, not caused by Story 17.26. Flag to Product Owner to confirm whether `hitl = false` was intentional before Story 17.27 is picked up.
- [x] [Review][Defer] (F42, low) Early palette dispose before _keyboardModule imports skips unregisterPaletteKeyFilter (17.23 hunk) [src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-keyboard.js:95-99] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (fc-keyboard.js:98 / FcCommandPalette.razor.cs:208-218), not caused by Story 17.26. NOT yet tracked in deferred-work.md — record for Story 17.27/17.32.
- [x] [Review][Defer] (F43, low) Mapped rejection spec duplicates test.describe title, focuses Dismiss programmatically, and omits expectFocusVisible(amount) (17.23 hunk) [tests/e2e/specs/policy-gated-command-authorization.spec.ts:190-245] — deferred: Pre-existing in bundled uncommitted Story 17.23 hunk (policy-gated-command-authorization.spec.ts unchanged from 17.23); keyboard route to Dismiss is tracked for Story 17.29.
- [x] [Review][Defer] (F45, low) Counter.Web dev-mode host leaves zero-request and FcPendingCommandSummary assertions bUnit-only [samples/Counter/Counter.Web/Program.cs:81] — deferred: Pre-existing dev-mode host architecture in samples/Counter/Counter.Web/Program.cs:81 (AddFrontComposerDevMode), not caused by Story 17.26; bUnit already tests PendingCommandPollingCoordinator + Driver + FcPendingCommandSummary across all three profiles.
- [x] [Review][Defer] (F46, low) ConfirmDelayMs=20500 stacks after 150 ms Ack + 150 ms Syncing delays (~20.8 s after submit) [samples/Counter/Counter.Web/Program.cs:198-202] — deferred: Pre-existing delay stacking in samples/Counter/Counter.Web/Program.cs:198-202 (ConfirmDelayMs=20500 matches 17.24's documented host config; ~20.8 s after submit remains well inside the 24 s+ observation window).
- [x] [Review][Defer] (F47, low) Three older E2E specs retain inline MutationObservers instead of reusing announcement-observers.ts [tests/e2e/specs/epic-9-fresh-row-acceptance.spec.ts:65] — deferred: Pre-existing inline MutationObservers in three untouched E2E specs (epic-9-fresh-row-acceptance.spec.ts, one-at-a-time-execution-policy.spec.ts, responsive-accessibility.spec.ts), not caused by Story 17.26.
- [x] [Review][Defer] (F48, maybe-false) FcLifecycleWrapper does not reschedule _deadlineTimer on ShellOptions.OnChange [src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:230-237] — deferred: Unverified `medium` (all members `maybe-false`), pre-existing at FcLifecycleWrapper.razor.cs:230-237. Would be settled by clarifying whether an already-accepted in-flight command's deadline should be snapshotted at acceptance or rescheduled on live `ShellOptions.OnChange` (note PendingCommandPollingCoordinator reads `IOptions<FcShellOptions>`, not `IOptionsMonitor`).

#### Rejected

- `R77` (intent-alignment, `false`): observeLiveWrites uses single = false and does not track owner loss/duplication — Disproved by design at announcement-observers.ts:3, 84, 87-108: observeLiveWrites intentionally watches all matching live regions in a multi-region subtree (body/form), while observeStatus / observeAnnouncements(root, selector) enforces the single-owner stability contract.

## 24 December 2026 follow-up from 17.32

**F9.** The warning callback now checks the same acceptance deadline and generation as the expiry callback. At or after expiry it takes the terminal path directly. The queued-clock regression failed warning-first at 17 and 120 seconds before the change. Both callback orders now produce only AM-24 at expiry. The lifecycle suite went from 201/203 to 203/203. Framework still needs to confirm the deadline behavior. F10 remains open for UX and QA because a recorded write cannot establish audible completion.

See the [integrated verification record](story-review-the-integrated-accessibility-corrections-result.md) for revisions, commands, independent review and outstanding gates. This follow-up grants no acceptance.

## 25 December 2026 development handoff

The [17.29 prerequisite check](story-verify-terminal-command-feedback-in-flight-result.md#development-handoffs) confirmed F9 on `173ed885a`. All four queued cases passed at 17 and 120 seconds in both callback orders. Only AM-24 published at expiry. All 24 disposable variants passed at expiry and one millisecond later. The development handoff is ready for review. F10 and audible completion remain open.
