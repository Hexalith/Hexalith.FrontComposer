---
title: 'Announce the fresh row on Projection reveal'
type: bugfix
ticket: 22
created: '2026-12-18'
status: built
baseline_revision: '5fbe16404c3bbfa5761c7b6f5e5bf9e7d95c0f79'
route: full
route_source: pinned
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces** R3, R4

A screen-reader user who waits for confirmation on Overview can miss the fresh row on first entering Projection. Expose the shared polite region before publishing the localized update. Preserve the working order where Projection is already open at confirmation.

## Boundaries & Constraints

**Always** preserve the resolver’s materiality decision, the first entry’s ten-second lifetime, scoped identity, one shared status and the standalone indicator contract. Recheck eligibility before claiming speech.

**Never** infer a target from a grid diff, move focus for speech, or add a competing live region. Separate palette speech investigation (17.23), integrated native repeat (17.24) and Product disposition (17.25) remain with those stories.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R3, R4 | OI16 create | Confirm on Overview | When Projection first exposes the active cue, its polite status shall announce “Updated row: OI16.” once. | While hidden, it shall stay silent. |
| R3, R4 | Unmatched OI16X update | Reveal before confirmation | When confirmed, the exposed status shall announce “Updated row: OI16X.” once. | At expiry it shall clear silently. |
| R3 | Same tenant, user, entity and message | Two views, duplicate, rerender or return | During the window the event shall produce one publication across views. | Replay shall remain silent. |
| R3, R4 | Removal | Materialization, dismissal or expiry | When removed, the cue shall clear silently. | When revealed at or after ten seconds it shall stay absent. |
| R3, R4 | Scope transition | Switch tenant or user while active | When identity changes, the old key shall disappear from status and subsequent announcements. | While unresolved, the view shall withhold the cue. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs` renders an exclusive FcSurfaceStatus and keyed indicators with SharedStatusOwner. Keep generated output unchanged.
- `src/Hexalith.FrontComposer.Shell/Components/Layout/FcPageTabs.razor.cs` cascades effective PagePanelVisibility. `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcSurfaceStatus.razor` relinquishes ownership while hidden and suppresses replay on reactivation.
- `src/Hexalith.FrontComposer.Shell/Services/Announcements/FreshRowAnnouncementLedger.cs` arbitrates claims across views. Preserve origin checks and coordinator cancellation.
- `samples/Counter/Counter.Web/Components/Pages/CounterCommandProjectionCatchUp.razor` exposes confirmation counters and delays materialization five seconds. The existing Aspire evidence validator expects one case.

## Tasks & Acceptance

- [x] `tests/e2e/specs/epic-9-fresh-row-acceptance.spec.ts` add independent Test-host journeys from Overview at 1280×900 and 320×225. Observe polite revisions across paint, tab switches and removal. Preserve the separate Aspire proof.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Generated/GeneratedFreshRowAnnouncementTests.cs` exercise the matrix using two generated views, fake time, scope changes and observed status revisions. Verify the identifier seal in `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.
- [x] `src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcNewItemIndicator.razor.cs` separate reveal and delivery using the existing panel and status lifecycle. If needed, use `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js` for a browser paint boundary. Guard pending work against hide, replacement, disposal, removal and scope change.

**Acceptance criteria**

- R3 (FM-02) When Right selects Projection, keyboard focus shall remain on the selected tab.
- R3, R4 (AM-21, AE-09) When an eligible event is published, the existing exposed polite status shall receive the complete localized row text in a distinct update.
- R4 When a distinct eligible identity arrives, an earlier claim shall leave it eligible.

## Implementation Notes

Use the workspace instruction to run disposable verification via `run-with-temp`, keeping temporary repository copies and build outputs beneath its `$TMPDIR`.

- Reproduced early publication in Chromium at 1280×900 before the fix (7/8 passed). The Shell now waits for a browser paint opportunity in retained and deferred page panels. A pending attempt is invalidated on hide, replacement or removal. Eligibility is checked again after interop. The generator, resolver, standalone path and ledger are unchanged.
- Aspire isolated baseline reported Counter.Web healthy and was stopped. Two disposable Release runs passed with zero build warnings or errors. The 41 generated cases cover distinct view keys, duplicate publication, invalidation, identity changes and reveal at 10,000 and 10,001 ms. All 215 adjacent cases and the identifier seal test passed. The ledger records 3,835 test identifiers and 93 Contracts identifiers.
- Node 24 typecheck and all eight keyboard journeys passed. Both browsers saw one exposed revision per event, retained focus and silent removal. The separate Aspire proof still lists exactly one case. Native speech is pending 17.24. npm ci reported one critical audit finding in the existing dependency tree.

- After review, the exclusive status lease now prepares an empty polite region for a new identity. A read-only ledger lookup avoids disturbing replay for an already claimed update. Rechecking scope after interop protects both success and failure. A transient failure gets one retry while the attempt remains current.
- Final Release verification passed with 46 generated, 215 adjacent and one governance case (262 total, zero skipped), zero build warnings or errors, 3,836 sealed test identifiers, 93 Contracts identifiers, clean typecheck and 8/8 Playwright cases. The tests now require two consecutive exposed animation frames and check that OI16X survives the five-second refresh.

- The existing overlapping-update proof also passed (1/1 Chromium) using `BASE_URL="$base_url" npm run test:epic-9` with the isolated Aspire endpoint. The first `aspire start --isolated --non-interactive --nologo` encountered MSB4018 on a locked Shell DLL. `dotnet build src/Hexalith.FrontComposer.AppHost -c Debug -m:1 --disable-build-servers` and `aspire start --isolated --no-build --non-interactive --nologo` succeeded. The AppHost was stopped. Verification is local to this change.

## Plan Change Log

## Review Triage Log

### Thorough review

Two high, twelve medium, two low, one maybe-false and zero false findings. The letters identify the blind review (B), edge cases (E), verification gaps (G) and intent alignment (I).

| Finding | Verdict | Route | Evidence and action |
| --- | --- | --- | --- |
| B1 | medium | patch | Reactivation can keep the owner off. Prepare the owner before waiting for paint. |
| B2 | medium | patch | An import or invocation failure formerly ended the attempt with no guaranteed render. Bound the retry. |
| B3 | high | patch | Failed interop returned before the scope check, risking stale visible copy. Revalidate on failure. |
| B4 | maybe-false | reject | Independent completions could reorder two updates. A reversed browser completion trace would settle this. Order alone has low impact because the contract counts each distinct identity, and the burst tests check both revisions. |
| B5 | low | reject | Background frame suspension can delay module disposal. Repeated manual tab switches require a foreground page where frames resume. References are disposed on return and obsolete attempts cannot publish. Explicit browser cancellation adds another protocol for a rare delay. |
| B6 | medium | patch | Release the stale response while the second reveal is waiting and assert silence. |
| B7 | medium | patch | A single frame callback precedes paint. Check two successive exposed frames. |
| B8 | low | patch | A 15-second upper bound alone permits removal at the unmatched five-second refresh. Check survival as well as removal. |
| E1 | medium | patch | A retained silent revision can coincide with a new cue. Separate enabling speech from text delivery. |
| E2 | high | patch | A scope change during a failed wait could leave the old key visible. Exercise the failure path. |
| E3 | medium | patch | An already open panel also uses interop. Recover from one transient failure. |
| E4 | medium | patch | Verify a paint opportunity before accepting an exposed revision. |
| E5 | medium | patch | Observe the owner before the next identity following silent expiry. |
| G1 | medium | patch | Combine retained ordinary projection copy and a pending fresh announcement. Check the preceding polite state. |
| G2 | medium | patch | Exercise rapid hide and return before the earlier wait finishes. |
| G3 | medium | patch | Verify recovery preserves the claim and delivers exactly once. |
| I1 | medium | patch | A second eligible claim previously proved only final copy. Verify prior polite exposure as well. Native speech remains with story 17.24. |

## Design Notes

A renderer yield alone gives no evidence that the newly exposed node has painted. Measure the ordering before choosing the narrowest fix. Reuse shared ownership and deduplication. Browser observations measure exposure and revisions. Story 17.24 checks actual NVDA/Firefox speech at 100% and 400%.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests -c Release` then `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Generated.GeneratedFreshRowAnnouncementTests`. Check adjacent status, ledger and indicator suites.
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` and compare the seal.
- In `tests/e2e` with Node 24, run `npm run typecheck` and `npx playwright test specs/epic-9-fresh-row-acceptance.spec.ts --grep 'AM-21' --project=chromium --project=firefox` against Release Counter.Web. Require both timing orders and silent removal.
