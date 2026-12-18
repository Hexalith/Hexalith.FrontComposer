---
title: 'OI-16 UX-F integration after EventStore qualification'
status: in-review
created: '2026-12-17'
---

## Candidate

- Base SHA `54cab10e10e2cc5a154eedeb4e85620bb65fdea1`, landed by [dependency PR #135](https://github.com/Hexalith/Hexalith.FrontComposer/pull/135).
- Source SHA `6b0981d71672ded811903c5f504a24749df63355` on `fix/oi-16-ux-f-post-eventstore`.
- Builds SHA `1baff7c591cc184838d7b269301626b1b13c9ee3`.
- Carried original commit `6c8d02206a486df1f3656cec9d5faaebaa9782f4`. Its complete binary patch SHA-256 remains `3509f9537fe572dd16e071b9dee2621e75c2c98da398e9d99977298e60e6e050`.

The event-base dependency graph replay passed against the landed main seal.
The existing product branch and its [integration evidence](plan-oi-16-ux-f-testing-helpers.md#integration-candidate)
retain their original identities. Story 17.16 stays pending.

## Local verification and pull request

| Check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Shared Builds unit suites | 7,207 | 0 | 1 |
| Focused Testing suite | 208 | 0 | 0 |
| Shell transport and zero-option lifecycle | 5 | 0 | 0 |
| Shell polling driver | 9 | 0 | 0 |
| Shell analyzer seal | 1 | 0 | 0 |

`python3 references/Hexalith.Builds/check.py` passed on a clean standalone
clone with zero Release warnings and errors. The focused checks use the
[original plan’s commands](plan-oi-16-ux-f-testing-helpers.md#verification).
The analyzer comparison against the landed main revision counts 3,831 test
declarations and 93 contracts declarations. `pwsh ./eng/validate-docs.ps1`
passed. The dependency replay found zero graph changes and affected modules.

[UX-F PR #136](https://github.com/Hexalith/Hexalith.FrontComposer/pull/136)
carries this source. Local logs are in `TestResults/oi-16-ux-f-post-eventstore/`.

[Hosted PR CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50093257521)
uses this candidate. GitHub reported merge preview
`3b72069a80c2652ce84d591a99e0b0d7376437dc` against base
`54cab10e10e2cc5a154eedeb4e85620bb65fdea1`.

## Main advanced during PR #136

GitHub checked out the reported merge preview for PR #136. During that run,
CiCd delivered main commit `0d70cfeacac08d5c13d00ff218981d130bb96ed1`.
The visual-governance step subsequently fetched the moving main ref with
`--depth=1` and failed with `FETCH_HEAD...HEAD: no merge base`.
The repository’s visual-governance command reproduced that error locally
on `6b0981d71672ded811903c5f504a24749df63355` against current main.
The Chromium regression suite recorded 635 passed and four skipped before
the failing visual step. [PR #136 run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50093257521)

The local Counter Test host started on loopback. `/counter`,
`/counter/counter-projection`, and the accessibility specimen route all
returned HTTP 200 on the first UX-F source.

## Replacement candidate

- Base SHA `0d70cfeacac08d5c13d00ff218981d130bb96ed1`.
- Source SHA `223c91842c399e703239213d5f5cc569ed582fcf` on `fix/oi-16-ux-f-current-main`.
- Builds v6.20.1 SHA inherited from main `53b8ac80c4758a8df5f472be36ec87771a4a5cef`.
- The same complete binary patch SHA-256 `3509f9537fe572dd16e071b9dee2621e75c2c98da398e9d99977298e60e6e050`.

The fresh branch carries only the original UX-F product commit. The pinned
catalog still selects EventStore 7.1.0. The visual-governance command passed
on the replacement source. The direct dependency graph replay on its main
base reported `consumer projection root source selectors changed` after the
CiCd-owned Builds gitlink changed. The earlier graph seal and successful
replay retain their original attribution. This UX-F patch adds no graph inputs.

[Replacement PR #137](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137)
runs [hosted CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50107402830)
for source `223c91842c399e703239213d5f5cc569ed582fcf`. GitHub reported
merge preview `1b549b916e86f28e41470ef07cf5433e2fecd08f`.
The required Builds checker on v6.20.1 passed with 7,207 passed, zero failed,
and one skipped. The focused outcomes repeated at 208, 5, 9, and 1 passed,
all with zero failures and skips. The AppHost catalog contract also passed
its focused run. Documentation and analyzer inventory validation passed
again. Local logs are in `TestResults/oi-16-ux-f-current-main/`.

The superseded run completed. The core, live acceptance, and source-router
jobs passed. The main browser suites recorded 635 passed and four skipped in
Chromium, and 610 passed and 29 skipped each in Firefox and WebKit. Each
browser job then failed the same visual-governance merge-base check.

The replacement Counter Test host started on loopback. The Counter overview,
projection, and accessibility specimen routes each returned HTTP 200.

Hosted attempt 1 stayed in `Stage 3 unit tests` for about 40 minutes with no
published job log. `gh run cancel 50107402830 -R Hexalith/Hexalith.FrontComposer`
returned HTTP 403 under the restricted module credential. Monitoring continues
with the draft PR and candidate intact.

## Main contains the UX-F candidate

A separate `/pushall` operation merged the replacement through
`f415bc423f83b2dedb55cc524967da956d3c3d25`, then merged the superseded
branch into `850f1419421b5519682ff8b71908c22297c27cf8`. The latter source
has the same Git tree as the replacement candidate
`223c91842c399e703239213d5f5cc569ed582fcf`, at tree
`887cd22d05fce1bef5d3fac531cf0936c5d32529`. Both carry Builds
`53b8ac80c4758a8df5f472be36ec87771a4a5cef`. The original local UX-F branch
and its evidence remain at their recorded identities.

The [new main run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50125851840)
covers the exact landed revision.

The draft PR attempt ultimately failed after `Stage 3 unit tests` timed
out in `Hexalith.FrontComposer.Shell.Tests` after 6,612.46 seconds.
Four earlier shared suites passed with 1,979 tests. The replacement and
main revision have identical trees, and the main run passed the same
shared unit step. No PR re-run was initiated. [Timed-out PR run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50107402830)

## CI-verified handoff

The main run completed successfully on
`850f1419421b5519682ff8b71908c22297c27cf8` with Builds
`53b8ac80c4758a8df5f472be36ec87771a4a5cef`.
[Successful main CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50125851840)

| Hosted check | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Shared unit suites | 7,207 | 0 | 1 |
| Testing subset | 208 | 0 | 0 |
| Offline Python suites | 459 | 0 | 2 |
| SourceTools | 2,154 | 0 | 0 |
| Debug-gated Shell | 154 | 0 | 0 |
| Chromium browser regression suite | 635 | 0 | 4 |
| Firefox browser regression suite | 610 | 0 | 29 |
| WebKit browser regression suite | 610 | 0 | 29 |

Live acceptance, source routing, documentation, and visual governance
passed. Each browser also passed four command-target identity checks and one
settings-storage-key check.

The [UX/QA handoff on PR #137](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7818071968) requests the native speech and actual 400% browser-zoom observations. GitHub returned HTTP 403 when the restricted credential listed repository teams, so no team was assigned. Story 17.16 stays pending.

## UX/QA manual verification

Check out the exact candidate SHA above. Use the Counter sample Test host. Start navigation at `/counter` and `/counter/counter-projection`. The accessibility specimen controls are at `/__frontcomposer/specimens/type?accessibilityScenarios=true`. On Windows PowerShell, start the host on loopback with:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Test'
$env:Hexalith__FrontComposer__Specimens__Enabled = 'true'
dotnet run --project samples/Counter/Counter.Web/Counter.Web.csproj --configuration Release --no-launch-profile --urls http://127.0.0.1:5070
```

- Use native NVDA with Firefox on Windows. Record what NVDA speaks on drawer opening, route-heading focus, Escape returning focus, linked validation, and focus-only rejection. Exercise AM-17 and AM-24 during command confirmation and AM-32 on terminal projection disconnect. Record expected speech once per transition and silence during repeated close, rerender, poll, and retry. Include applicable fresh-row appearance and silent expiry, palette/dialog focus return, and zero-field feedback from AE-09.
- Start at a 1280 CSS-pixel viewport at 100% zoom, then set the browser’s zoom to 400%. Exercise navigation, projection, command lifecycle, recovery, and overlays with the keyboard. Record any clipping, obscured focus, lost content, or unavailable action.
- Include the source and Builds SHAs above, the Windows, NVDA, Firefox and device versions, the journey, and the observed result. Attach a dated owner disposition for any reused evidence or capability exception.

The December 16 scoped acceptances stay bound to their original source. OI-16 stays open and Story 17.16 stays pending.
