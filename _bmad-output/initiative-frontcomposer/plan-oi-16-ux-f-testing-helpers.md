---
title: 'OI-16 UX-F Testing helper coverage'
type: bugfix
created: '2026-12-17'
status: built
baseline_revision: '9b25c63455f2665ede79cc806c28e0bc40d48937'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md
  - _bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The UX-F Testing package needs to express the accepted operator behavior for terminal projection disconnection and Degraded commands. Extend its existing assertions and exercise them with deterministic consumer tests.

- SS-50 verifies terminal Disconnected, the visible failure cue, and measured inactivity of automatic fallback polling and hub restart.
- AM-32 verifies canonical localized copy and the polite status channel. One surface-scoped connection epoch allows one occurrence, including when repeated observations carry a different state identity. A later epoch allows its own occurrence.
- SS-24 verifies non-terminal Degraded at 10,000 ms from acknowledgement while time remains. The expected polling mode can be enabled or disabled, including when either command polling option independently equals zero. The local confirmation deadline still applies.

OI-16 remains open for UX/QA evidence review. Story 17.16 final Product readiness remains pending.

</frozen-after-approval>

## Implementation Notes

The direct route reuses the existing row tables, localization resource, redacted assertion diagnostics and consumer fixtures. Preserve the existing two-argument state assertion for polling-enabled SS-24 callers. Scope changes to Testing helpers and their adopter guidance and evidence.

The SS-50 state matrix accepts the shipped unnamed, silent group and rejects a live banner, missing facts, and active background polling or restart. The English and French bUnit projection cases verify the banner, the rendered polite status text, silence on repeat close within the first epoch, and delivery in the second epoch. An active lane observes zero fallback reads. The Shell transport regression covers hub restarts and rejoins.

The SS-24 cases use fake time and a counted status-query seam across the enabled, zero interval, and zero per-tick configurations. They check the pending text, visible Degraded cue, and one AM-17 and AM-24 at the acknowledgement-based boundaries. The separate mounted-wrapper exhaustion test still exercises the wrapper's timer without pending registration.

The canonical matrices and December 16 acceptance records define the outcomes. Both acceptance records refer to candidate `7dab8a2c175146c842087cbbae22cdb91eda4639`. [Surface states](ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) · [Announcements](ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix) · [Story 17.17 acceptance](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-fix-navigation-status-labels-and-pending-command-text-plan.md#oi-16-acceptance-review-2026-12-16) · [Story 17.18 acceptance](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-show-terminal-projection-disconnection-truthfully-plan.md#oi-16-acceptance-review-2026-12-16)

## Plan Change Log

## Review Triage Log

| Finding | Verdict | Disposition |
| --- | --- | --- |
| SS-50 would reject the shipped unnamed group | Medium | Accept an unnamed group with the required visible facts and silent channel. The matrix uses an empty computed name and rejects a live banner. [WAI-ARIA group role](https://www.w3.org/TR/wai-aria-1.2/#group) |
| SS-50 fixture supplied recovery facts without observing transport behavior | Medium | The Testing fixture registers an active lane and observes zero fallback reads. The focused Shell transport test drives repeated hub closes and observes zero restarts, rejoins, and fallback polls. |
| AM-32 fixture read browser metadata while the live span was empty | Medium | Exercise the server-rendered status with the browser module unavailable and assert its localized text in both epochs. |
| The Testing fixture measures a single Degraded poll attempt | Medium | The Testing fixture uses the real coordinator to measure polling at Degraded and after the deadline. The focused Shell runs cover the periodic driver and each disabled option. |
| Pending and Degraded cues and announcement counts needed direct observations | Medium | Assert the rendered pending and Degraded text, rendered polite text, and exact AM-17 and AM-24 counts. |
| Pending registration could mask the wrapper deadline regression | Medium | Keep the prior wrapper-only test and exercise the three polling configurations in a separate theory. |
| Integration review: hidden banner or stale second-epoch status could pass | Medium | The fixture checks the banner host's hidden attribute and observes an empty status between the two distinct polite renders. |
| Integration review: enabled driver cadence is outside the adopter fixture | Medium | Carried. The real coordinator is exercised at Degraded and after the deadline. The focused Shell driver suite checks periodic scheduling separately. |
| Integration review: pending registration can mask the disabled wrapper deadline | Medium | The wrapper-only theory now covers each zero option with no pending registration, along with the enabled profile. |
| Integration review: AM-17 and AM-24 could be published early or muted in the DOM | Medium | The fixture checks silence 1 ms before both deadlines, one expected publication at each deadline, and polite live-region attributes. |
| Integration review: trace JSON counts coverage gaps as confirmed findings | Out of scope | The local trace records predate the integration and are excluded from the product commit. Use the assessment's owner-review scope for OI-16. |
| Integration review: generated trace records appear in the worktree diff | Out of scope | The generated trace records stay local. Candidate evidence is recorded in this plan and the PR. |

## Verification

Tested base commit `9b25c63455f2665ede79cc806c28e0bc40d48937` with the uncommitted helper, test, adopter documentation, and inventory changes. SHA-256 of the Git binary diff for those paths is `67641653b4b6f4cbf966eee6097a0eaf75066539feb4dc4d9cc7e9d7f60d713f`. The diff includes the new test fixture and excludes this evidence record.

| Check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Focused Release Testing suite | 206 | 0 | 0 |
| Existing Shell transport and zero-option lifecycle cases | 5 | 0 | 0 |
| Existing Shell command polling driver cases | 9 | 0 | 0 |
| Shell CA1707 inventory seal | 1 | 0 | 0 |

The Testing build completed with zero warnings and errors under .NET SDK 11.0.100. Published adopter documentation passed `pwsh ./eng/validate-docs.ps1`. The inventory comparison against a clean copy of the tested base added two test declarations (3,829 to 3,831) and left the contracts inventory at 93. Local logs are in `TestResults/oi-16-ux-f/`.

```bash
run-with-temp dotnet build tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj -c Release --disable-build-servers -m:1
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Testing.Tests.dll -noColor

shell=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
run-with-temp env DiffEngine_Disabled=true dotnet "$shell" \
  -method '*Closed_WithFallbackDisabled_DoesNotRestart' \
  -method '*Driver_DoesNotRun_WhenIntervalIsZero' \
  -method '*TriggerFallbackOnce_DoesNotPoll_WhenConnectedOrDisabled' \
  -method '*LifecycleWrapper_PollingDisabled_AnnouncesAtAcknowledgementThresholds' -noColor
run-with-temp env DiffEngine_Disabled=true dotnet "$shell" -class '*PendingCommandPollingDriverTests' -noColor
run-with-temp env DiffEngine_Disabled=true dotnet "$shell" -method '*AnalyzerPolicy_IdentifierInventory_MatchesSeal' -noColor
run-with-temp pwsh ./eng/validate-docs.ps1
```

The helper evidence is available for the open OI-16 UX/QA review. Story 17.16 final Product readiness remains pending.

## Integration candidate

The product branch `fix/oi-16-ux-f-testing-helpers` started at freshly fetched `origin/main` revision `6ac83de6b61d6d61727a52650ba49d6473af4de9`. Its source commit is `6c8d02206a486df1f3656cec9d5faaebaa9782f4`. Its inherited Hexalith.Builds v6.20.0 gitlink is `1baff7c591cc184838d7b269301626b1b13c9ee3`.

The incoming 11-path patch reproduced the December 17 assessment's full-index binary diff hash. The integration review tightened the bUnit observations and ran the wrapper-only deadline test under both zero-option profiles. The committed full-index binary diff has SHA-256 `3509f9537fe572dd16e071b9dee2621e75c2c98da398e9d99977298e60e6e050`.

| Focused Release check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Testing suite | 208 | 0 | 0 |
| Shell transport and zero-option lifecycle | 5 | 0 | 0 |
| Shell command polling driver | 9 | 0 | 0 |
| Shell CA1707 inventory seal | 1 | 0 | 0 |

The commands in [Verification](#verification) were repeated for the product candidate. The Release Shell build also ran with `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --disable-build-servers -m:1`. Both builds had zero warnings and errors. The docs check passed. The inventory comparison ran with `dotnet run --project eng/analyzer-identifier-inventory -c Release -- . --compare "$TMPDIR/base"` inside `run-with-temp`, with a clean clone of the product branch base at `$TMPDIR/base`. The two inventory seals reproduced 3,831 test declarations and 93 contracts declarations. Local logs are in `TestResults/oi-16-ux-f-integration/`.

### Pre-push blocker

The required `python3 references/Hexalith.Builds/check.py` run used a disposable clean clone at the candidate SHA. The ownership guard and Release compilation passed. The Shell test `ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` failed because the AppHost resolves EventStore.Aspire `7.0.1` and the selected Builds catalog expects `7.1.0`.

The checker exited 2 after 5,019 Shell tests passed, one failed, and one was skipped. The exact `origin/main` push recorded the same Shell counts and failure. A clean local checkout of the base also reproduced the failure with the focused `-method '*AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog' -noColor` selection. This run covers the branch base. The local pre-push gate blocks a candidate push, PR, and candidate CI run. [Hosted CI on the base](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50024318949)

### UX/QA handoff pending

Use the candidate identity above once its hosted CI evidence is available. Record what native NVDA/Firefox speaks for navigation, linked validation and focus-only rejection, command AM-17 and AM-24, and projection AM-32, including silence during repeated close, rerender, poll, and retry. Exercise actual 400% browser zoom from a 1280 CSS px reference across navigation, projection, command lifecycle, recovery, and overlays. Record the platform and device versions, journey, observed result, and any dated reuse or capability disposition.

OI-16 stays open and Story 17.16 stays pending.
