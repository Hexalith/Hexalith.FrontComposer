---
title: 'Qualify EventStore 7.1.0 in FrontComposer'
type: bugfix
created: '2026-12-17'
status: built
baseline_revision: '6ac83de6b61d6d61727a52650ba49d6473af4de9'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - eng/dependency-governance.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The Release AppHost must resolve the qualified EventStore 7.1.0 family selected by the pinned Builds catalog. The existing catalog contract must reproduce on freshly fetched main and pass on the repair. Qualify standalone and umbrella selection with the existing fail-closed version guard. Preserve the C# contract test, CI/CD configuration, and Builds gitlink.

Publish the repair in its own PR after the shared local Builds gate passes. Record the source, Builds revision, tests, and hosted CI. Story 17.16 stays pending. The existing UX-F commit and evidence are inputs for a separate, later integration from main after the dependency repair lands.

</frozen-after-approval>

## Implementation Notes

The change is a narrow update to the central cohort and version guard. The companion package versions already match the pinned Builds catalog. Keep earlier qualified umbrella selections, update the existing dependency-mode fixtures, and reseal the consumer projection against the exact MSBuild blobs and existing gitlinks. The existing AppHost contract reproduced the 7.0.1 versus 7.1.0 mismatch on main. The 20 AppHost dependency-mode tests passed on the repair, including the Release restore.

## Plan Change Log

## Review Triage Log

- Patched documentation to identify the inherited Platform owner drift and distinguish the new exact-source seal from later event-base activation.
- Deferred the inherited explicit-catalog precedence mismatch when both a local Builds checkout and a different umbrella catalog are supplied. The package importer accepts the explicit path while the existing guard locates its own catalog. The supported standalone and sibling-catalog paths exercise the same qualified version independently.
- Deferred tightening the inherited empty-catalog fixture. Its existing nonzero exit can come from an unresolved fallback import. The added 7.1.0, downgrade, and 7.2.0 checks use complete catalog fixtures.

## Verification

- Run the unchanged `ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` on main and the candidate.
- Run the existing AppHost dependency-mode suite, including Release package restore and standalone and umbrella guard cases.
- Replay the dependency graph against the exact committed inputs and record the verification and any existing policy drift.
- Validate the exact commit message with the Builds-pinned commitlint CLI, run `python3 references/Hexalith.Builds/check.py` on the committed candidate, and record the hosted CI result and counts.

## Candidate evidence

- Source SHA `399dec7d96b3ab3803abaa97c87dbecff25c5bc2`
- Builds SHA `1baff7c591cc184838d7b269301626b1b13c9ee3`
- Dependency fix [PR #135](https://github.com/Hexalith/Hexalith.FrontComposer/pull/135)

| Check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| AppHost catalog contract on main | 0 | 1 | 0 |
| AppHost catalog contract on the candidate | 1 | 0 | 0 |
| AppHost dependency modes | 20 | 0 | 0 |
| Dependency graph unit suite | 220 | 0 | 2 |
| Shared Builds pre-push unit lane | 7,198 | 0 | 1 |
| Shell subset of pre-push unit lane | 5,020 | 0 | 1 |

The main reproduction measured effective 7.0.1 against catalog 7.1.0. Candidate
validation covered 76 graph edges. The required Builds checker exited zero after
the ownership check, a zero-warning Release build, and the shared unit lane.
Commitlint reported zero problems and warnings. Local verification logs are in
`TestResults/eventstore-7.1.0/`. Story 17.16 stays pending.

Hosted PR [CI run 50072072142](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50072072142)
is bound to the source above. GitHub reported PR merge preview
`4730dbf1b98d4c2e859ee8f0d304bdd15848e328` against base
`6ac83de6b61d6d61727a52650ba49d6473af4de9`.

## Hosted failure and follow-up

The first PR run completed with a failure in the offline Python suite. All six
shared unit suites passed with 7,198 passed, zero failed, and one skipped.
The offline Python suite recorded 458 passed, one error, and two skipped. The
AppHost dependency-mode cases passed. The error was
`testDefinitionAndLicenseDriftRefuseBeforeBuild`, which reported
`Official base pin drift`. The browser, live acceptance, and router jobs
were skipped. [Failing hosted run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50072072142)

The same Stryker test failed on the original main SHA with the same diagnostic.
The local tool manifest selected Stryker 5.2.0 after a Dependabot update. The
authenticated mutation runner and its tracked policy require 5.1.0. The
follow-up commit `b7cbbf46d9f227fcdb6af59440ab45f609673f5e` restores the
qualified 5.1.0 tool pin. The 28 Stryker contract tests and the live audit of
two tools and 117 bundled dependencies passed. The mutation checks and
owned CI/CD inputs are preserved.

The updated source passed the exact-source graph check with 76 edges and the
full offline Python suite with 459 passed, zero failed, and two skipped.
The repeat Builds checker passed with 7,198 passed, zero failed, and one
skipped. The focused AppHost contract passed. The updated
[hosted run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50078430162)
uses head `b7cbbf46d9f227fcdb6af59440ab45f609673f5e` and reported merge
preview `141f52dfb6e974648f9f1dec74a013e45a71cf13`. Builds SHA stays
`1baff7c591cc184838d7b269301626b1b13c9ee3`.

## Landed result

PR #135 merged to main as `54cab10e10e2cc5a154eedeb4e85620bb65fdea1`.
The landed tree matches the successful PR head. Hosted CI evaluated merge
preview `141f52dfb6e974648f9f1dec74a013e45a71cf13` for source
`b7cbbf46d9f227fcdb6af59440ab45f609673f5e` and Builds
`1baff7c591cc184838d7b269301626b1b13c9ee3`.

| Hosted check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Shared unit suites | 7,198 | 0 | 1 |
| Offline Python suites | 459 | 0 | 2 |
| SourceTools | 2,154 | 0 | 0 |
| Debug-gated Shell | 154 | 0 | 0 |
| Chromium browser regression suite | 635 | 0 | 4 |
| Firefox browser regression suite | 610 | 0 | 29 |
| WebKit browser regression suite | 610 | 0 | 29 |

Each browser also passed four command-target identity checks and one
settings-storage-key check. Live acceptance, the source-router job, the .NET tool audit,
and documentation validation passed. [Successful PR CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50078430162)

The [main push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50091200448)
covers the landed merge commit.

The main push run completed successfully on the landed source. The shared
unit suites again recorded 7,198 passed, zero failed, and one skipped. The
offline Python suites recorded 459 passed, zero failed, and two skipped.
Live acceptance, the router, and Chromium, Firefox, and WebKit all passed.
