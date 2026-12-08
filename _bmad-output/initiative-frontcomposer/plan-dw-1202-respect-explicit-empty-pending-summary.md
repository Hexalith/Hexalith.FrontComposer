---
title: 'DW-1202 — Respect an explicit empty pending-command summary'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '200c4280a058841c571d9667018cda71db7cad05'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `FcPendingCommandSummary` uses the scoped service snapshot when a caller supplies an empty `Entries` list, so an adopter cannot intentionally show no summary even when there are pending commands.

**Approach:** Distinguish an explicitly supplied list from the initial default. When a caller supplies an empty list, the component renders no summary. When no list has been provided, it renders the existing service snapshot. A later update to an unrelated parameter retains the supplied list using normal Blazor semantics.

**Success signal:** With a populated snapshot, the existing component test renders the pending command when `Entries` is initially omitted and renders no summary when the caller provides an empty list before or after the initial render.

</frozen-after-approval>

## Implementation Notes

- One-shot fits because the change affects one component, its reference documentation, and its existing test, without changing the `Entries` type, its default value, or the shell's live-source call site.
- `UseSnapshotWhenEntriesEmpty` defaults to `true`. A caller-owned list opts out by setting it to `false`. The regression verifies omission and explicit `Array.Empty<PendingCommandEntry>()` still select the live source by default, opt-out yields no summary, and an opted-out component still renders its supplied nonempty entries.

## Plan Change Log

- Quick review identified the documented compatibility contract in `docs/reference/components/command-lifecycle.md`: explicit empty entries select the live snapshot by default. Keep the explicit-empty override from the intent, but make it opt-in rather than changing what existing callers get. Replaced the parameter-presence approach with the additive `UseSnapshotWhenEntriesEmpty` switch.

## Review Triage Log

- Quick review, fixed. The original implementation contradicted the documented default for explicit empty lists. The opt-out preserves that default, and the retained regression name accurately describes the default in the patched test.

## Verification

- `run-with-temp env DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --filter-class '*FcPendingCommandSummaryTests' --no-artifact-post-processing` — Release build and all 7 focused tests passed (0 failed, 0 skipped) after the compatibility correction.
- `run-with-temp pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed the documentation source checks.
