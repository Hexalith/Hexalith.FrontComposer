---
title: 'Clean obsolete deferred work'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The active deferred-work ledger includes historical metadata entered as work, duplicate reports, and findings that no longer apply or have already been addressed. Close only entries with item-specific evidence, then archive their bodies without losing IDs, provenance, or the remaining backlog.

</frozen-after-approval>

## Implementation Notes

- Closed 68 canonical items with evidence: imported routing or example metadata, duplicate reports with canonical IDs, and findings resolved or superseded by specific code, tests, or decisions. Kept all 405 other canonical open items and all 544 legacy records unchanged.
- Archived the 68 new closures and the previously closed DW-1987, whose existing tracking reconciliation dates to 2026-10-22. Kept legacy aliases DEF-9-4-C1/C2 in the corresponding stub headings so the diagnostic registry governance check can still resolve their historical markers.
- BMad Loop parsed all 1,327 canonical IDs and resolved all 922 archive pointers uniquely. The archive dry-run found no remaining dated closures to archive. The focused xUnit ledger check, Python merge-evidence test, 20 expand-in-row JavaScript tests, and `git diff --check` passed.

- Repeat the ledger regression with `run-with-temp dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Debug/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -method '*Story112_LedgerRowsMapToOneOfThreeFinalStates'`. The existing test assembly ran one test successfully.
- Supporting regressions passed with `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest eng.tests.test_validate_story_artifacts.CommitScopeEvidenceTests.test_merge_resolutions_use_commit_classification_in_text_and_json` and `run-with-temp node --test tests/e2e/scripts/expand-in-row.test.mjs`.
- For archive integrity, compare BMad Loop parser output against ledger snapshot `e06263ba313739a781f2ccee61abb260892e474f`: require the same IDs in order, identical bodies for other open items, the same legacy IDs and bodies, and exactly one archived body per live ID and archive date. For moved rows, compare historical body text after excluding status and resolution fields, archive stamps, and the added legacy alias labels. Run `bmad-loop sweep --archive --dry-run` and `git diff --check`.

## Review Triage Log

- DW-838 (medium, patched) — left open because the migration guide documents relocation of the harness, not retirement of the generated compile requirement.
- DW-928 (medium, patched) — left open because the captured token delegate test does not exercise reconnect pre-flight.
- DW-976 (low, patched) — clarified that the resolution is line-prefix narrowing, not a syntax parse.
- DW-930 (low, patched) — distinguished the retired annotation scheme from behavior that still has coverage, and cited the fail-closed claim matrix.
- DW-906 (low, patched) — named both replacement denial-focus regressions.
- DW-918 (low, patched) — named the SDK enumeration regression and its two anonymous-context cases.
- DW-732 and DW-733 (medium, patched) — preserved the two legacy alias IDs in the live headers and archive, keeping the diagnostic ledger test meaningful.
- Story 12.2 handoff (low, patched) — pinned its historical status counts to the verified pre-cleanup snapshot.
- Archive navigation (low, patched) — linked both archives from the active ledger preamble.
- DW-1932 (low, rejected) — the source path belongs to an existing archive block from an earlier batch. Its provenance was preserved and the unrelated historic block was not rewritten.
- DW-1417 (low, rejected) — the live stub retains all three revalidation triggers in its title and the archive explicitly names DW-1415 and DW-820. No past archived decision or active requirement was rewritten for a reverse link.
- Verification reproducibility (low, patched) — recorded exact focused commands and the archive-integrity assertions above.
