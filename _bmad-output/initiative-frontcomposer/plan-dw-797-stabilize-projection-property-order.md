---
title: 'Stabilize projection property order (DW-797)'
type: bugfix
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
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A projection in one declaration relies on Roslyn's incidental `GetMembers()` order for field order. An ordinal name sort would change established UI order. Multi-declaration projections already use canonical ordinal property names to keep output invariant under syntax-tree permutations.

**Approach:** Order single-declaration properties by their actual source positions, including positional record properties. Preserve property filtering, canonical multi-declaration order, and existing generated outputs. Verify parser order on a nonalphabetical class and a positional record, and run SourceTools approval and byte-stability tests.

</frozen-after-approval>

## Implementation Notes

Roslyn 5.12 reports source spans for both ordinary properties and synthesized positional record properties. Use those spans for single declarations, with ordinal-name order as the deterministic fallback for source-less members or equal spans. Filtering and multi-declaration canonical ordering are unchanged. The nonpartial fixture now includes `Name` before `Count` to distinguish source order from ordinal names, and the existing record approval snapshot pins the same nonalphabetical positional order.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -c Release -m:1 --no-restore --disable-build-servers` passed with no warnings or errors.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class '*AttributeParserTests' -class '*DriftByteStabilityRegressionTests' -class '*CounterProjectionApprovalTests' -class '*RoleSpecificProjectionApprovalTests' -class '*Hfc1003TreatWarningsAsErrorsTests' -class '*RazorModelColumnPriorityOrderTests'` passed all 178 tests.
- The current compiler already returns declaration order on the new fixture, so the case pins compatibility against an alphabetical sort rather than reproducing a current compiler regression.
