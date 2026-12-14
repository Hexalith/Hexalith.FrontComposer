---
title: 'DW-1124 Cancel a stale popover close on teardown'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

During circuit teardown the scoped registry can stay blocked on a stale popover close. The registry now has the logger anticipated in the deferred item.

Allow teardown to cancel the registry wait even with existing popovers that expose only parameterless close. Keep IInlinePopover source and binary compatible, preserve cancellation and close-failure behavior, and avoid retaining the circuit after teardown.

</frozen-after-approval>

## Implementation Notes

The scoped `InlinePopoverRegistry` signals disposal under its existing registration lock. Pending opens race the stale close against that signal and propagate cancellation to the generated renderer. Existing popovers still own their parameterless close task. A detached continuation observes late faults without capturing circuit context.

`InlinePopoverRegistryTests` disposes a real quickstart scope while an incomplete close holds the next open. The test checks cancellation, late failure isolation and refusal to reopen after disposal.

## Plan Change Log

## Review Triage Log

Patched two medium findings. Resealed the test inventory and proved collection of a circuit marker while a close task remains pending. The fault observer reads the late exception without recording payloads.

## Verification

Run `InlinePopoverRegistryTests` with a pending close across scope disposal, and the generated inline renderer tests.

Release Shell test build passed. All 13 registry cases passed on five runs, all 18 generated inline renderer cases passed and the inventory check passed.
