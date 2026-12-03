---
title: 'DW-1765 Warn before analyzer exception reviews expire'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Analyzer exception review dates can fail the existing Governance gate without notice when a date passes.

**Approach:** During the final 30 UTC days including the due date, emit an advisory from the existing Governance fact that identifies the disposition, its owner, and its due date. Keep the existing expiry and malformed-date failures unchanged.

</frozen-after-approval>

## Implementation Notes

- The existing analyzer-policy Governance fact emits native xUnit result warnings only for the actual ledger, not the mutated documents used as negative fixtures.
- Native `dotnet test` does not display successful xUnit result warnings in its terminal. On GitHub Actions the fact appends the warnings as plain-text lines in an indented block to the runner-provided step summary, visible on the workflow run page. It does not change the workflow or treat summary I/O as a policy failure.
- A fixed-date integration check exercises the document validator with one due and all remaining dispositions outside the warning window, independent of the host clock.
- The strict date parser still rejects malformed dates and dates earlier than the current UTC day. The 30-day advisory reports the stable disposition key, recorded owner, review date, and days remaining without changing the ledger or approval policy.
- A disposable Release Shell test project build passed with 0 warnings and 0 errors. The boundary theory, ledger integration fact, and fail-closed Governance fact passed all 7 focused cases.
- In that checkout, a single review date set 5 days ahead produced one matching warning in both the direct xUnit console/XML and the GitHub step summary populated by native `dotnet test`. The latter used the Governance trait filters and xUnit TRX reporter, narrowed to the exact fact, and its TRX recorded one passed test. The native terminal showed the pass without printing the warning, as expected.

## Review Triage Log

- Independent review found native MTP drops plain xUnit warnings and requested a ledger-level wiring test and corrected fix-entry guidance. Patched all three and verified seven focused tests plus exact native MTP warning delivery.
