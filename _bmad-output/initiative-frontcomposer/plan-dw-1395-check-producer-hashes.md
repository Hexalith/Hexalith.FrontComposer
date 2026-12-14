---
title: 'DW-1395 Check diagnostic producer hashes'
type: chore
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

The documentation baseline test checks producer paths alone. A help-link change can leave a stale HFC1601 fingerprint undetected by the .NET tests.

Compare the required producers with their normalized SHA-256 digests using the docs validator rules. Require a single baseline record per required path. A stale digest must fail the test.

</frozen-after-approval>

## Implementation Notes

`DocsSiteValidationTests.ProducerFingerprintBaselineCoversRequiredInputs` now requires one record per required path and hashes each producer with the same CRLF and CR normalization as `Get-FileHashHex` in `eng/validate-docs.ps1`. The registry digest covers the HFC1601 help link. A mismatch identifies the file that needs review.

## Plan Change Log

## Review Triage Log

Patched a medium issue for case-variant duplicate paths and a low issue for uppercase hex digests. Both comparisons follow the docs validator while retaining the canonical path assertion.

## Verification

Run `DocsSiteValidationTests` and check that changing a help link in a disposable copy fails the fingerprint test.

Release SourceTools test build passed. The focused fingerprint test passed on the checked-in inputs, failed on a one-line HFC1601 help-link change, and passed again on restoration.
