---
title: 'DW-1759 Derive analyzer census counts from the ledger'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Analyzer Governance repeats approved census totals as literals instead of validating the recorded census and its finding rows.

**Approach:** Reconcile approved Recommended and Naming totals with the category breakdown, and refreshed Naming with its per-diagnostic buckets and finding rows. Preserve the recorded unchanged non-Naming count at refresh, reject malformed or contradictory counts, and do not rewrite historical evidence.

</frozen-after-approval>

## Implementation Notes

- Reconciled the approved category totals and refreshed diagnostic buckets against the existing typed ledger data. Grouping the refreshed finding rows by diagnostic also catches redistribution that leaves the aggregate unchanged. The refreshed Recommended total uses the approved non-Naming count, which Story 11.20 recorded as unchanged at refresh.
- The evidence ledger, release controls, and current analyzer settings are untouched. Existing finding-total checks remain in force. Missing, malformed, or negative finding counts and malformed diagnostic IDs now receive explicit errors.
- An independent parse of the historical ledger reproduced approved Recommended 4,070 / Naming 2,958 and refreshed Recommended 4,071 / Naming 2,959 without rerunning the historical toolchain.
- The final Release solution build succeeded with 0 warnings and 0 errors. The eight synthetic census theory cases and the existing full-ledger Governance validator fact passed 9/9 from the Release Shell tests assembly. The validator fact also exercised aggregate drift, negative finding count, malformed diagnostic identity, and count-neutral diagnostic redistribution.

## Review Triage Log

- Independent review recomputed the approved and refreshed ledgers and confirmed the count invariants and safe arithmetic. Patched numeric diagnostic IDs to produce a row-scoped error. All nine focused tests passed.
