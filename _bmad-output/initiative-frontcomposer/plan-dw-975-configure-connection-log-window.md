---
title: 'DW-975 Configure the connection log suppression window'
type: feature
created: '2026-12-14'
status: built
baseline_revision: 'e4032a45fefe381cd90bd9dc38ac2c5443d1b27a'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - CONTRIBUTING.md
  - _bmad-output/project-docs/architecture.md
  - references/Hexalith.AI.Tools/hexalith-llm-instructions.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem.** Hosts can tune connection behavior but cannot tune the hard-coded 30-second connection-log window.

**Approach.** Expose a positive, validated shell setting in milliseconds and use it in the projection connection state service. Retain the current 30-second default.

## Boundaries & Constraints

**Always.** Preserve existing constructor, default options and scoped lifetimes. Apply the same window to synchronous transition rollover and any idle-window schedule. Preserve pending-command polling, state transitions and suppression totals.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs` owns Shell setting defaults and ranges.
- `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStateService.cs` owns log suppression. This change should follow DW-962 if the idle expiry implementation is present. Use the already configured Shell options, without adding a separate options binding.
- `tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs` provides FakeTimeProvider and structured-log assertions.
- `docs/reference/components/front-composer-shell.md` is the adopter configuration guide.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs` expose a documented validated window. The default shall be 30000 ms and invalid durations shall fail validation.
- [x] `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStateService.cs` use the configured duration and keep source/binary compatibility for the two-argument constructor.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs` verify a nondefault duration with fake time and run existing default tests.
- [x] `docs/reference/components/front-composer-shell.md` document the option and default.

## Implementation Notes

Use a private source checkout and build output under `run-with-temp`. Start that checkout from the committed DW-962 prerequisite and copy only this item's changed files. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required. Scope edits to this item.

The focused Release build passed 126 telemetry and option-validation cases. The new setting retains the two-argument service constructor and sets the same elapsed duration for rollover and timer expiry.

The reviewed Release build passed 82 focused tests. The supported window from 1 through 3,600,000 ms is enforced at startup and when constructing the service with direct options. Tests cover activation with the legacy factory arguments, configured DI, and the original default. Full docs validation passed with the earlier wording; the final solution and DocFX checks cover the batch revision.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | A direct IOptions wrapper bypasses annotation validation. The service must reject an invalid duration before creating a zero-length window. |
| Low | Patch | Connected and Disconnected transitions flush pending counts, so the description should identify reconnecting events as the suppressed transitions. |
| Medium | Patch | ActivatorUtilities can match both public constructors when supplied the two original argument types. The activation path must resolve unambiguously with or without shell options. |
| Medium | Patch | The tracked telemetry test declaration requires the scoped identifier reseal. |
| Low | Patch | An approximately 25-day configured window permits suppression counts to wrap at realistic sustained rates. Bound the setting consistently with existing Shell millisecond options. |

## Verification

Run the Release Shell tests in `ProjectionConnectionTelemetryTests` and the existing Shell options validation tests with `DiffEngine_Disabled=true`.
