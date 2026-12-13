---
title: 'Tag ProjectionFallbackRefreshScheduler fallback poll activities with ProjectionType (DW-977)'
type: fix
ticket: 'DW-977'
created: '2026-12-13'
status: done
baseline_revision: '946b2452eee20b8f0e020340a1fa6f639cab007d'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `ProjectionFallbackRefreshScheduler.TriggerFallbackOnceAsync` started an aggregate `frontcomposer.projection.fallback_poll` activity (`FrontComposerTelemetry.StartProjectionFallbackPoll()`) with no `frontcomposer.projection.type` (`ProjectionTypeTag`) tag and emitted no per-lane child spans, leaving fallback poll traces unfilterable by projection type (DW-977).

**Approach:** Preserve the single aggregate `frontcomposer.projection.fallback_poll` activity contract and add low-cardinality, redaction-safe `ProjectionType` telemetry in two complementary layers without altering any public API:
1. Emit a per-lane child activity (`frontcomposer.projection.fallback_poll.lane`, parented under the outer sweep activity) around each lane refresh in `TriggerFallbackOnceAsync`, tagged with sanitized `frontcomposer.projection.type`, `frontcomposer.tenant` (`present`/`absent` marker only), `frontcomposer.transport = "polling"`, and per-lane `frontcomposer.outcome` (`refreshed`, `failed`, `stale`, `skipped`, `canceled`).
2. Tag the outer `frontcomposer.projection.fallback_poll` activity with `frontcomposer.transport = "polling"` and allocation-free `frontcomposer.projection.type` derived from lanes that actually executed an attempt (`results.Count > 0`): omitted when 0 lanes were polled/attempted (connected, disabled, empty, zero budget, or all in-flight skipped), the sanitized projection type when 1 distinct projection type was polled (including across multiple views), or the bounded sentinel `"multiple"` (`MultipleProjectionTypesMarker`) when 2+ distinct projection types were polled in one sweep.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs` (`internal static class`, zero public API changes):
  - Added `ProjectionFallbackPollLaneOperation = "frontcomposer.projection.fallback_poll.lane"` and `MultipleProjectionTypesMarker = "multiple"`.
  - Updated `StartProjectionFallbackPoll()` to tag `(TransportTag, "polling")`.
  - Added `StartProjectionFallbackPollLane(string projectionType, string tenantMarker)` and `SetProjectionType(Activity? activity, string? projectionType)` using existing `SafeTypeName` / `SetTag` sanitization helpers.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/ProjectionConnection/ProjectionFallbackRefreshScheduler.cs`:
  - Updated `TriggerFallbackOnceAsync` to wrap each visited lane's `RefreshLaneSequenceAsync` call in `FrontComposerTelemetry.StartProjectionFallbackPollLane(...)`, record per-lane outcome via `ClassifyFallbackLaneOutcome` (including `canceled` on `OperationCanceledException`), and track distinct attempted projection types via allocation-free `TrackPolledProjectionType` to set `ProjectionTypeTag` on the outer sweep span in `finally`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/FrontComposerTelemetryTests.cs`:
  - Added PascalCase test `ProjectionFallbackPollHelpersSanitizeAndTolerateDegenerateInputs` covering null-activity safety, degenerate-input omission, sanitization, parent-child span linkage, and tenant redaction.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/ProjectionConnection/ProjectionFallbackRefreshSchedulerTests.cs`:
  - Added 6 PascalCase test methods (9 test cases):
    - `FallbackPollSingleLaneTagsSweepAndChildSpanWithProjectionType`
    - `FallbackPollMultipleViewsOfSameProjectionTypeDeduplicatesOuterTag`
    - `FallbackPollMultipleDistinctProjectionTypesUsesMultipleMarkerAndPerLaneTags`
    - `FallbackPollSkippedAndEmptySweepsOmitProjectionTypeTag` (`connected`, `disabled`, `no_lanes`, `zero_budget`)
    - `FallbackPollMidLoopReconnectTagsOnlyPolledProjectionType`
    - `FallbackPollInFlightLaneSkipsOuterProjectionTypeTagAndMarksLaneSkipped`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-977` from `status: open` to `status: done 2026-12-13` with concise resolution summary.

## Review Triage Log

- Self-review verified:
  1. `FrontComposerTelemetry` is `internal`; `ProjectionFallbackRefreshScheduler` public signatures and `PublicAPI.*.Shipped.txt` baselines are untouched.
  2. Existing `FailedEligibleLanesConsumeFallbackAndNudgeAttemptBudget` continues to observe exactly one `frontcomposer.projection.fallback_poll` span with zero secret or tenant leakage.
  3. Zero heap allocation for multi-type tracking (`polledProjectionType` + `hasMultipleProjectionTypes`), bounded cardinality (`"multiple"` sentinel on outer span + exact per-lane child tags), and deterministic results across `RotateLanes` cursor rotation.
  4. All new test methods use PascalCase without underscores; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.ProjectionConnection.ProjectionFallbackRefreshSchedulerTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry.FrontComposerTelemetryTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry.EventStoreTelemetryTests`: `128/128` passed (`0` errors, `0` failed, `0` skipped, `2.441s`).
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-build --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --no-artifact-post-processing`: `4806/4806` passed (`0` failed, `0` skipped, `3m 26s`).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
