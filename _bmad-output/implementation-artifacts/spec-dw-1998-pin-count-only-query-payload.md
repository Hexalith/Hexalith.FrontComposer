---
title: 'DW-1998 Pin count-only EventStore query payload'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Badge count queries use an explicit `Take: 0` to request no rows while still receiving the total count, but no HTTP request regression proves the zero reaches EventStore.

**Approach:** Exercise the production query client through the existing recording HTTP handler. Pin an object payload containing numeric zero for a query with no other meaningful criteria and verify the empty response still returns the server's total.

</frozen-after-approval>

## Implementation Notes

- The regression supplies only `Take: 0` beyond the default projection criteria. It fails if the payload is omitted, the take property is lost, or zero becomes a string. The existing default-criteria test continues to require a null payload.
- No production serializer or badge-count behavior changed.
- Isolated Release build succeeded with no warnings or errors. EventStoreClientTests and EventStoreActionQueueCountReaderTests passed all 75 tests.

## Review Triage Log

- Reviewed: the regression exercises the real HTTP serialization boundary with no other meaningful criteria and preserves the existing no-criteria control.
