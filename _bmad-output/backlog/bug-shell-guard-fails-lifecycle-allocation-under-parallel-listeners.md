---
id: 1
type: bug
title: "Shell pre-push guard fails lifecycle allocation test under parallel telemetry listeners"
parent: none
covers: []
invariants: []
context: ["AGENTS.md", "CONTRIBUTING.md", "_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md"]
after: []
assignee: ""
refined: true
hitl: false
risk: medium
severity: P2
---

# Shell pre-push guard fails lifecycle allocation test under parallel telemetry listeners

## Description

Running the mandatory pre-push Builds guard fails the Shell lifecycle disabled-logging allocation test under parallel execution, even when zero product or test files changed relative to a green hosted CI commit. The same test passes immediately in isolation. Parallel telemetry listener interference blocks pushing clean branches through the standard guard.

## Reproduction

Observed on commit `bfb537dcec88b44b35ab3e0818c14862feaa6ab0` (zero diff outside `_bmad-output/` vs. `origin/main` `4486ef32b385927f674c2fc0e76ed4459dd3ec5a`, `Hexalith.Builds` `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`) on Ubuntu 26.04 WSL2 x64 (`28` vCPUs, `.NET SDK 11.0.101`):

1. From the repository root, run `python3 references/Hexalith.Builds/check.py`.
2. **Expected:** The guard policy passes and all unit test projects pass (with only the expected unconfigured live two-tenant skip), exiting `0`.
3. **Actual (Run 1, `6m31s`, exit `2`, host load not captured):** Guard policy passed; `Hexalith.FrontComposer.Shell.Tests` failed `1/5,146` (`5,144` passed, `1` expected skip):
   ```text
   failed Hexalith.FrontComposer.Shell.Tests.Services.Lifecycle.LifecycleStateServiceTests.InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries (350ms)
     Shouldly.ShouldAssertException : GC.GetAllocatedBytesForCurrentThread() - before;
             allocated
         should be less than or equal to
     7680000L
         but was
     8456936L
     Additional Info:
         the disabled Information guard must add no digest or rendered-log allocations
   ```
4. **Actual (Run 2, `5m48s`, exit `2`, host load `14.60 / 17.99 / 17.87` on `28` vCPUs):** `Hexalith.FrontComposer.Shell.Tests` failed `2/5,146` (`5,143` passed, `1` expected skip):
   - `InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries` reproduced with `8006456L` vs. `<= 7680000L` (`465ms`).
   - One separate load-sensitive test (`Epic9CompositionTests.AlreadyRenderedGrid_FirstWinsAndEveryInvalidation_RerendersAutomatically`) also timed out with `Bunit.Extensions.WaitForHelpers.WaitForFailedException` (`1s 932ms`, `Check count: 2`).
5. **Control (isolated direct DLL run):** `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method '*InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries' -method '*AlreadyRenderedGrid_FirstWinsAndEveryInvalidation_RerendersAutomatically'` passed `2/2` (`0` failed, `1.037s`).

## Cause Hypothesis

The lifecycle allocation test runs in parallel with sibling Shell tests that register process-global activity listeners on the FrontComposer activity source. When a sibling listener is active during the 10,000-transition measurement loop, each transition starts a live activity and records tags. Those listener-driven allocations push per-transition memory above the 768-byte ambient ceiling even though disabled Information logging performs zero digest or rendered-log allocations.

## Acceptance Criteria

- **BUG-01 — Pre-push guard passes:** WHEN `python3 references/Hexalith.Builds/check.py` runs unmodified from the repository root, the Shell test suite shall pass `InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries` with zero failures.
- **BUG-02 — Digest-allocation guard preserved:** WHEN `LifecycleStateService` allocates SHA-256 digests or rendered log messages during disabled-Information transitions on oversized identifiers, `InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries` shall fail.
- **BUG-03 — Deterministic listener isolation regression:** WHEN a regression test executes `InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries` while an activity listener is registered on the FrontComposer activity source, the test shall fail without the fix and pass with the fix.
- **BUG-04 — No-change proof:** IF unmodified `python3 references/Hexalith.Builds/check.py` passes `InformationDisabledOversizedIdentifiersAddNoDigestAllocationsOrEntries` with zero failures across 3 consecutive runs on current code, THEN the implementer shall record proof in `bug-shell-guard-fails-lifecycle-allocation-under-parallel-listeners-result.md` without editing this ticket file (superseding `BUG-01` through `BUG-03`).

## References

- parent — none
- repository policy — `AGENTS.md`, Running and verifying
- contributor guide — `CONTRIBUTING.md`, Refresh the CA1707 identifier seal
- epic 17 sequencing decision — `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md`, Notes
- epic 17 integrated review — `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections.md`, 26 December 2026 replan
- deferred work — `_bmad-output/initiative-frontcomposer/deferred-work.md`, Story 17.32 recheck follow-ups (`355ebc88` / Builds `v6.22.4`, 2026-12-20) — F47 · Parallel Release module-run failures

## Notes

- **Risk rationale (`medium`):** Over-loosening the allocation ceiling could hide genuine SHA-256 digest allocations on the disabled Information hot path, while leaving parallel listener interference unresolved blocks the mandatory `check.py` pre-push guard.
- **Candidate impact:** Landing a fix in `tests/` or `src/` advances `main` beyond verified candidate `4486ef32b385927f674c2fc0e76ed4459dd3ec5a`, creating a replacement candidate that requires fresh hosted CI and Story 17.32 verification (`R1`) before Story 17.33.
- Decision: 2026-12-26 Fix this pre-push test flake first on a new product branch from `origin/main` (`4486ef32b`) rather than pushing `docs/story-17-32-review-4486ef32b` under bounded-CPU `check.py` (see Epic 17 Notes).
- Decision: 2026-12-26 Confirmed `risk: medium`, `severity: P2`, and keeping the single load-induced `Epic9CompositionTests` bUnit timeout out of scope unless it recurs under normal load.
