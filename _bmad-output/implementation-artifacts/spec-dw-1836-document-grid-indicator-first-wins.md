---
title: 'DW-1836'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The published DataGrid reference does not tell adopters when a row suppresses a newer indicator or becomes eligible again.

**Approach:** Match the documentation to the state and resolver contracts and pin the new content through the existing shared contract fixture.

</frozen-after-approval>

## Implementation Notes

Document the first-wins row key, the suppression event and digests, the five entry removal triggers, and resolver-specific no-replay behavior. Extend the shared FC-NIP documentation contract fixture.

Independent diff review clarified that MessageId replay protection belongs to the built-in pending-outcome resolver. Full docs validation, all four Playwright contract checks, and all eight focused xUnit contract checks passed.
