---
title: 'Stop superseded palette scoring (DW-989)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'a38a690c13d60aaa1962825398884ba75addd539'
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

**Problem:** A superseded search stops at manifest boundaries but can keep scoring and resolving routes for every remaining candidate in a single manifest. It also begins sorting before it checks for cancellation again.

**Approach:** Cooperatively end scoring before processing another candidate and before sorting the results of a stale search. Preserve active-query rankings, route and authorization filters, debounce, and the reducer stale-query guard. A route registry that supersedes the active query during lookup proves that no later stale lookup or result dispatch occurs and that the replacement still runs normally.

</frozen-after-approval>

## Implementation Notes

The effect checks cancellation within projection, command, and recent scoring, directly after returning from the route registry, and at the ranking boundary before `OrderByDescending` starts sorting. The debounce, shortcut and default branches, score ordering, authorization, and stale-result guard are unchanged. The failed registry lookup path also discards cancelled queries before logging or publishing its fallback. Only the replacement query reaches the second route and publishes results.

## Review Triage Log

- Medium, patched: a cancelled registry lookup could throw and publish empty results for a query superseded away and back to the same text. Added a pre-dispatch cancellation guard and a deterministic repeated-query regression. Live query failures still log and return fallback results.
- Low, patched: used the `Async` suffix on the new asynchronous regressions per the naming convention.

## Verification

- Red: Release Shell.Tests build passed. Native `-method "*HandlePaletteQueryChanged_SupersededDuringRouteLookup_StopsScoringCurrentManifest"` reproduced `Counter.FindLaterCommand` being looked up by the already-cancelled query. Expected no route lookup before running the replacement.
- Review red: native `-method "*HandlePaletteQueryChanged_SupersededRegistryFailure_DoesNotPublishToRepeatedQueryAsync"` observed two published actions for the same text before the catch guard. Only the newer result was valid.
- Green: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore --disable-build-servers` passed with no warnings or errors. `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -namespace Hexalith.FrontComposer.Shell.Tests.State.CommandPalette` passed all 105 tests.
