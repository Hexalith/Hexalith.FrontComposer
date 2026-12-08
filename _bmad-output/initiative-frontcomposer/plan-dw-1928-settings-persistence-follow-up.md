---
title: 'Verify the settings-persistence CI guard (DW-1928)'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'e5a3614f8c16326fb9884ddd98971816b37707ea'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/implementation-artifacts/spec-settings-persistence-ci.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The earlier settings-persistence CI change reached its review limit before the recommended independent follow-up. Its three remaining findings may no longer describe the runner.

**Approach:** Verify that the exact blocking command executes the Unicode storage-key regression without a host, rejects a real mismatch, and does not produce hosted evidence. Recheck the other storage-key paths and selection of the browser-driven settings scenarios. Keep runtime identity rules and hosted workflow ownership unchanged.

</frozen-after-approval>

## Implementation Notes

No product or workflow change was needed. This independent review is the requested deliverable. All three residual findings from the original spec were checked against current code and local execution or discovery.

## Review Triage Log

- **Reports no longer collide.** `cb666eaae5bd82970150130139d94d11c695a5d7` added `FC_E2E_REPORT_SCOPE`. The guard uses `browserless/settings-storage-key` under the upload roots. Both its passing and deliberately failing runs produced scoped HTML, JUnit, and JSON. A browserless-only run produced none of the required hosted reports, and `validate:a11y-artifacts` reported those reports missing rather than treating the scoped artifacts as hosted evidence.
- **The other mirror paths now execute.** `cb7529ac5c073cada1aa19f429405dfc06ebe136` added two golden vectors to the same selected test. They exercise tenant whitespace trimming and NFC normalization, the non-email user path including BOM preservation, and escaping of `!'()*` alongside the original invariant email casing vector.
- **The seven browser-driven cases now have a CI lane.** `cf5fe8da100bd5224a0d7f597fc92e1ebb98a5f4` added the `browser-regressions-linux` matrix, which invokes Playwright for all specs on each selected engine. Chromium discovery returned all eight settings cases, including all seven hosted scenarios. This review did not execute the hosted Windows or Linux browser jobs.

## Verification

- Node 24.22.1, disposable checkout: `npm run typecheck` passed. `CI=true npm run test:settings-persistence-storage-key` passed exactly one Chromium test, zero skipped or flaky, and did not start a web server. The same command with the U+0130 exemption removed in the disposable copy failed the one test and reported `tenant:i%CC%87%CF%83%40example.com:theme`; the scoped failure reports remained present and the hosted reports remained absent.
- `PLAYWRIGHT_SKIP_WEBSERVER=1 npx --no playwright test specs/settings-persistence.spec.ts --project=chromium --list --reporter=list` discovered eight cases without a host.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore --disable-build-servers` passed with zero warnings and errors. The Release xUnit runner (`DiffEngine_Disabled=true`) passed both `CiGovernanceTests.QualityWorkflow_PinsAccessibilityVisualGate` and `CiGovernanceTests.PlaywrightBrowserlessScripts_UseCrossPlatformEnvironmentAssignment`, and all 17 `StorageKeysTests`, with zero skipped.
- `actionlint .github/workflows/quality.yml` passed.
