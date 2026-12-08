---
title: 'Show the Counter slot’s rendering context in Development (DW-1264)'
type: feature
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
context: ['AGENTS.md', '_bmad-output/project-docs/architecture.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The live Counter sample demonstrates density and generated fallback, but not how a slot can consume the host rendering mode, effective field read-only policy, or developer-diagnostics flag.

**Approach:** Enable slot diagnostics in the Counter sample only for Debug builds running in Development. Expose host mode and effective read-only state as inspectable, non-interactive metadata only when the slot context requests diagnostics. Preserve the normal count display, accessible name, and Compact fallback. Never put tenant or user identifiers in the metadata or add an edit affordance.

</frozen-after-approval>

## Implementation Notes

`CounterPage` sets the developer flag only in Debug when the web host is in Development, as in the sample launch profile. This is separate from shell overlay state. `CounterCountSlot` reads the incoming flag on each render and exposes only the host mode and effective read-only state for browser inspection. The badge, accessible name, localization, and Compact fallback are unchanged. The cookbook shows where to find the development metadata.

## Review Triage Log

- Medium, patched: the integration gate rejected a new Debug compile guard in the always-run Counter story class. Its production page assertion remains unconditional, while the existing Debug-selected Counter overlay fixture now exercises the real Development page and its slot metadata independently of the overlay toggle.
- Low, patched: a literal environment-name pattern was case-sensitive while the host's normal `IsDevelopment()` predicate is not. Reused the common predicate and exercised a lowercase Development name in the page fixture.

## Verification

- Red: Release Shell.Tests build passed. Native `-method "*CounterProjectionViewPassesCurrentRenderContextAndParentToCountSlot"` failed on the missing Server diagnostic attribute with the old sample.
- Green: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore --disable-build-servers` and the same command with `-c Debug` passed with zero warnings and errors. The resulting native xUnit assemblies each passed four tests with `DiffEngine_Disabled=true`, `-class "*CounterCountSlotTests"`, and a separate `-method "*CounterPageUsesGeneratedCountAtExplicitCompactDensityAsync" -method "*CounterProjectionViewPassesCurrentRenderContextAndParentToCountSlot"` invocation. Debug covered the final case-insensitive Development check.
- `pwsh ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed for the prose-only cookbook change. `git diff --check` passed.
