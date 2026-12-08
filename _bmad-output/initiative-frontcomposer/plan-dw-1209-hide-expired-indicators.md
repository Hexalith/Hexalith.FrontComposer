---
title: 'Hide expired fresh-row indicators before delayed timer cleanup'
type: bugfix
created: '2026-12-08'
status: built
baseline_revision: '498faf07ff76dbda2729a08d443d770d440d05a2'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A generated grid or a state-owned cue that renders after the timer's due time but before its callback sees an expired indicator as live.

**Approach:** Use the existing provider's elapsed time to omit expired entries from snapshots. Preserve the active-set mutation, duplicate suppression, notification, and disposal behavior. Verification observes the cue in a bUnit component immediately before and at the exact deadline with timer delivery held, then checks callback disposal and the next accepted entry.

</frozen-after-approval>

## Implementation Notes

The state service records the provider timestamp immediately after the timer is scheduled, then uses one timestamp per snapshot to hide elapsed entries. The timestamp does not replace `CreatedAt`, which remains producer provenance. The existing timer callback still removes the tracked entry and publishes the change. The component checks exact tracking for the built-in service, including an expired entry awaiting cleanup. Adopter implementations still use snapshot membership.

The bUnit regression uses the existing recording test timer to hold that callback and count disposals. It confirms the cue is visible one tick before expiry and absent at expiry. Duplicate additions remain suppressed until callback delivery, which disposes the timer and publishes once. The next accepted entry receives a full fresh lifetime.

## Review Triage Log

- Medium, patched. A new component mounted after the deadline could see an omitted snapshot entry as standalone and render it using its future `CreatedAt`. Added a scope-fenced internal exact-entry check and a late-mount test that also verifies the unrelated standalone cue still renders.
- Medium, patched. A custom provider that does work before scheduling could consume the display lifetime before its timer started. The clock now starts after `CreateTimer` returns, with focused coverage for an advancing clock in the timer creation hook.

## Verification

- The Release bUnit regression failed before implementation because one expired cue was still rendered at the deadline.
- Both added review regressions failed before their respective patches. Release `FcNewItemIndicatorTests`, `FcNewItemIndicatorLaneIntegrationTests`, and `FcFreshRowIndicatorTests` then passed 70 of 70 cases with no failures or skips. Used native MTP `--filter-class` flags and `DiffEngine_Disabled=true`.
- `git diff --check` passed for all item files.
