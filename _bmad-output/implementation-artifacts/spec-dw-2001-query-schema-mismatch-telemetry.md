---
title: 'DW-2001 Report schema mismatches on EventStore query attempts'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An invalid EventStore 200 payload keeps a success outcome on the query span, while an unreadable cached 304 loses its original parse category from query telemetry.

**Approach:** Classify both failed attempts as schema mismatches using the existing activity and warning fields. Preserve exact-key cache eviction and the one uncached retry. A successful retry must retain its own success outcome without overwriting the first attempt's failure.

</frozen-after-approval>

## Implementation Notes

- Report the existing schema mismatch outcome, redacted failure category and structured warning together for HTTP 200 parse failure and HTTP 304 cache failure. Keep the existing empty-body category for HTTP 200.
- When the cache entry caused the first failure, keep its category on that attempt instead of reporting only protocol drift. The next span keeps its own success or failure signal. A 304 without a cached payload keeps the existing protocol-drift retry outcome.
- The existing cache-key and scope rules are unchanged. Integration cases pin original cause/status/log evidence, exact-key eviction without dropping another page or tenant, and one retry without cache or caller validators.

## Review Triage Log

- Patched: Log the fresh schema mismatch before awaited invalidation. The first attempt keeps its schema outcome when invalidation or a nested retry is canceled, while cancellation still propagates and the retry span reports cancellation.
- Patched: Event 5611 uses the same bounded type and category formatting as trace tags. The typed exception and routing keep the original projection type.
- Patched: Report ok or not_modified only after the remaining tenant guard. A terminal 304 with no readable cache reports a failed outcome and its protocol drift category.

## Review Triage Log

- Patched both attempt paths to record the original failure before cleanup, preserve it across cancellation, and use matching bounded warning and tracing fields.
- Success tags now follow successful decoding and revalidation. Terminal HTTP 304 without a compatible cache records the protocol failure rather than a no-change result.
- Focused verification passed as part of 135 Release Shell tests, including malformed fresh payloads, canceled cache cleanup and retries, exact eviction, eventual success and failure, and redaction.
