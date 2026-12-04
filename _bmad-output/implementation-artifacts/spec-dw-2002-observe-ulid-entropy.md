---
title: 'DW-2002 Verify entropy reaches generated ULIDs'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The cryptographic ULID test checks the type of a stored RNG without observing whether `NewUlid()` uses it.

**Approach:** Keep the parameterless factory and dependency injection on the existing cryptographic RNG. Expose a construction-time internal RNG seam and assert that the actual returned ULID contains the exact supplied entropy bytes, without inferring entropy quality from samples.

</frozen-after-approval>

## Implementation Notes

- The public parameterless constructor still selects the shared cryptographic `CSUlidRng`. Its internal constructor uses an immutable instance source so tests can substitute entropy without changing process-wide state or dependency injection.
- The regression runs the actual `NewUlid()` path and decodes the identifier. It interleaves calls to two factories and checks each returned identifier carries the next exact ten-byte payload from its own source. The production Quickstart and EventStore registration paths, alone and together, resolve one instance per provider across scopes and select `CSUlidRng`.

- CA1707: The clean baseline `0545224fc52572df6e4552ebc831442b93757b3c` reproduced both seals. The [Roslyn inventory comparison](../../artifacts/deferred-seven-20261204/dw2002-ca1707-delta.json) records only the two intended test-name replacements. The test count stays 3,683 and the test digest changes from `9279dd56f052a4b886fe1f88f931303856c2a236b464ae2cbabf1efd3e754a6b` to `26ccfb4465d02a90ca62a9daccbd39259a84534e8f5dc4caedff339955f8230a`. The Contracts seal is unchanged.

## Review Triage Log

- Patched: The interleaved calls require three distinct payloads and exact request counts. The fixture rejects missing or malformed payloads and non-80-bit buffers.
- Patched: The registration test exercises both actual registration entry points and their combination. The factory summary identifies the explicit RNG overload.
- Separate follow-up: The existing rapid-sort test still assumes wall-clock progression across sleeps. A later change can isolate its timestamp source; that contract is unchanged here.

## Review Triage Log

- Patched the regression to interleave distinct payloads across two factories, enforce ten-byte fixture inputs, and resolve the real registrations. All eight ULID tests passed in the Release focused run.
- Re-sealed only the two renamed test declarations. The clean baseline reproduced both existing seals, the Contracts inventory was unchanged, and the identifier inventory test passed.
- Both old ledger notes describe exactly the same item. The second keeps its source and is marked as a duplicate of this closure.
- Deferred the separate pre-existing wall-clock ordering assumption.
