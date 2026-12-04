---
title: 'DW-1260 aggregate field-slot registrations'
type: 'refactor'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Each call to `AddSlotOverride` registers a new descriptor-source singleton even when the previous source can supply both overrides.

**Approach:** Aggregate consecutive framework-owned descriptor sources, preserving explicitly registered sources and their order. The registry must retain its existing exact-role, fallback, and duplicate handling, and building a new provider must not mutate an earlier provider's snapshot.

</frozen-after-approval>

## Implementation Notes

- Replaced the most recent unkeyed source only when its service registration belongs to the override extension. A separate unkeyed source ends a group of overrides, preserving the flattened descriptor order even when an adopter reuses a source from another provider. Direct unkeyed single-service resolution returns the last registration, which now contains all overrides from its group.
- The replacement shares the earlier immutable descriptor list without mutating it, so existing providers keep their registration-time view even if they have not resolved the source.
- Added regressions covering both overloads, keyed and separate sources, duplicate handling during aggregation, exact-role ambiguity with an any-role fallback, and provider snapshot isolation.

## Review Triage Log

- Patched: clarified unkeyed grouping and last-group behavior, and verified exact-role ambiguity excludes fallback only for the conflicted role.
- Patched: ownership lives on the extension registration rather than on the externally reusable source instance.
- Rejected low: copying the extension-specific ServiceDescriptor preserves its origin by design, leaves flattened order intact, and is distinct from registering a source instance.
