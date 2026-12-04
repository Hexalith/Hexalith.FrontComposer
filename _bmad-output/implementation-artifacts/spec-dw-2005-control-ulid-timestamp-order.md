---
title: 'DW-2005 Make ULID timestamp ordering deterministic'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The ULID ordering test sleeps and assumes the wall clock advances. Two ULIDs generated in the same millisecond use unrelated cryptographic entropy and need not sort in emission order.

**Approach:** Exercise the production factory's timestamp encoding and string formatting with exact, distinct millisecond timestamps and fixed entropy. Preserve public construction, UTC time, and cryptographic entropy, with no promise of same-millisecond ordering.

</frozen-after-approval>

## Implementation Notes

- An immutable internal clock seam defaults to the system UTC clock. The regression advances a fake clock and invokes the public `NewUlid()` entry point for both values. The existing factory registration and explicit cryptographic RNG are unchanged.
- The earlier ULID receives the highest entropy bytes and the later ULID the lowest. The test verifies both encoded timestamps, both exact entropy payloads, and ordinal ordering. Its display name documents the actual timing guarantee without changing the existing declaration identity.
- The focused Shell Debug project build completed with zero warnings and errors. The eight `UlidFactoryTests` cases and the CA1707 identifier-inventory seal test passed separately with the native xUnit runner.

## Review Triage Log

- Medium, patched — run the deterministic timestamp check through public NewUlid() with an injected internal test clock. Public construction still uses system UTC.
- Low, patched — assert the decoded high and low entropy bytes before comparing ordinal order.
- Low, not scoped — keep the inventoried declaration name and use an accurate display name. Renaming it would require an unrelated identifier-seal renewal.
