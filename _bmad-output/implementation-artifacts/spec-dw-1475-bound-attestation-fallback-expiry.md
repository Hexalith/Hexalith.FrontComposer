---
title: 'DW-1475'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A recent approval can record an expiry arbitrarily far in the future even though the release helper's fallback window is bounded to one year.

**Approach:** Require the fallback expiry to be no more than 365 days after approval, using full UTC instants. Keep the existing approval-age, ordering, expiry, evidence, and fingerprint checks.

</frozen-after-approval>

## Implementation Notes

The bound belongs in `fallback_complete`, where both instants are available. UTC conversion outside the supported datetime range now returns a validation diagnostic. Bump the helper version according to its intentional release-definition change policy. Extend the production CLI regression and add boundary and diagnostic-precedence assertions.

Validation passed for the release evidence, prepublish, release contract, and release disposition test suites. The production classification fixture denies an overlong record without modifying the owner evidence. Exactly 365 days remains a valid authored span, but the existing wall-clock checks still expire the approval at that instant.

## Review Triage Log

- Fixed: Document resealing and the need for fresh owner approval under 4.3.3 rather than automatic rewriting of the old approval.
- Fixed: Freeze the wall clock in the precedence test to pin exact expiry and staleness. Exercise both UTC range limits in the helper and verify structured denial from the production classification command.
