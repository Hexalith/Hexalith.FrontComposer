---
title: 'DW-1764 Reuse analyzer governance inputs'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The analyzer policy Governance fact repeatedly inventories the Git index, reads and parses the same files, and constructs the same repository-wide directive regular expressions.

**Approach:** Reuse one fact-local working-tree input cache across the existing checks. Collect the three source-control summaries together and reuse generated patterns for the repeated directive checks. Preserve the inputs, the policy, and the independence of the separate identifier-seal fact.

</frozen-after-approval>

## Implementation Notes

- Captured one Git file inventory inside the contract fact, down from seven calls on its healthy path. Reused the same computed warning-control keys for its positive and negative parity assertions.
- Shared working-tree text and MSBuild XML documents across the fact's lanes. Scanned each source once for pragma, suppression attribute, and generated pragma summaries, using generated patterns for the two directive scans. The archive exclusion and exact policy checks are unchanged.
- Kept a fresh cache per fact and left the separate identifier-seal fact and resealing tool unchanged. Added focused coverage for within-fact reuse, distinct parsed inputs across facts, and streaming without caching.
- Standalone .NET 11 verification compiled the generated patterns and matched the original interpreter results on all 1,719 tracked C# inputs and 88 directive matches. The focused Shell Governance run verifies end-to-end equivalence.
- Independent review found that caching every syntax root added about 108 MiB of managed retention. The contract fact now runs targeted exact-scope and fixture-span checks before the source census. It reuses their cached roots and streams all other trees. Diagnostic aggregation remains in the same order.

- The Release solution build and all three focused Shell analyzer facts passed, including repository policy, cache lifetime, and the identifier seal.

## Review Triage Log

- Patched the whole-repository syntax retention found in review by streaming one-use roots. The regression verifies that scans reuse targeted roots and do not cache transient roots.
- Confirmed the cache still reads working-tree files from the same Git-tracked path list. A separate staged-vs-unstaged fixture was not needed for this refactor.
