---
title: 'Record row-specific risks and regression guards for historical MCP constraints (DW-1437)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '200c4280a058841c571d9667018cda71db7cad05'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 12.2 reused the same risk and regression-guard prose for 35 separate accepted constraints. That prose gave no focused proof for the raw JSON duplicate-property concern and did not distinguish claims later proved by different tests from still-unverified behavior.

**Approach:** Add a read-side index for the exact historical cohort. When reviewers look up a row, they shall find the affected downstream behavior, current ledger state, and a named guard with its scope, or an explicit evidence gap. Preserve historical decisions and current ledger statuses.

</frozen-after-approval>

## Implementation Notes

This documentation-only index reports current evidence, not a new acceptance, release gate, or test run. The separate decision-owner and trigger-metadata follow-ups retain their own scopes.

## Verification

- Replay the original Story 12.2 ledger at `bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`. Verify 35 unique accepted-constraint IDs in original order, 35 distinct current mappings, and distinct likelihood, downstream impact, release exposure, and guard-or-gap cells for every row. Compare the same 35 mappings with the trigger matrix for release-note consequences.
- Resolve each subject link or commit against the baseline. Verify every named test method in linked target source. Check the original ledger and archives remain unchanged by this follow-up and run `git diff --check`.

Verification passed in a `run-with-temp python3` replay: 35 rows (10 open and 25 done), 140 distinct populated risk/evidence cells, 28 resolvable links, 25 named methods verified in linked source, exact trigger-matrix alignment, and unchanged original evidence. `git diff --check` and the per-file new-document whitespace checks reported no errors. No product files changed and the named tests were inspected, not rerun.

## Review Triage Log

- Review found that the first draft described impact and guards without separate likelihood and release risk. Patched by adding conditional likelihood and release exposure to every row, then cross-linking the trigger matrix for row-level release-note impact. No new release gate or approval was added.
