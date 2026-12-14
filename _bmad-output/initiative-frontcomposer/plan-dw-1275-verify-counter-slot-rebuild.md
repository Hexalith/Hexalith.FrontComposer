---
title: 'DW-1275 Verify Counter slot rebuilds'
type: chore
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

The Counter sample relies on manual evidence that editing the Level 3 slot and rebuilding picks up the new rendering.

Automate a real incremental rebuild against the Counter sample. Change only the slot in a disposable copy, verify compiled output reflects the change and retain the original sources. Document how to run it. Cover the supported rebuild path without claiming live hot reload or latency qualification.

</frozen-after-approval>

## Implementation Notes

`tests/eng/test_counter_slot_rebuild.py` copies tracked working sources, build inputs and the local package catalog into a temporary directory. It builds Counter.Web in Release and changes the FluentBadge class literal in the copy of `CounterCountSlot.razor`. A second build reuses the same intermediate files with `--no-restore`. Each check reads `Counter.Web.dll` and requires the expected UTF-16 literal and the absence of the other version. This catches stale output even when a build reports success.

## Plan Change Log

## Review Triage Log

Patched a medium checkout dependency by preserving the selected catalog layout, including both umbrella layouts. Patched a low diagnostic issue by avoiding a binary dump on assertion failure.

## Verification

Run the new Counter rebuild check in isolation against the pinned SDK and verify the tracked sample stays unchanged.

`run-with-temp python3 tests/eng/test_counter_slot_rebuild.py` passed 1/1 on SDK 11.0.100. Both builds reported zero warnings and zero errors. `git diff --exit-code HEAD -- samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor` passed.

After review, all three catalog layout probes passed. Repeating the incremental build test passed both compilation steps and the assembly checks.
