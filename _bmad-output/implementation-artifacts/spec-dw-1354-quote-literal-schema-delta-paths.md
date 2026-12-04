---
title: 'DW-1354: Quote literal names in schema delta paths'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A literal field named Price.Type and a type change on the field Price share the same diagnostic path. Literal dotted metadata keys likewise look like several member names.

**Approach:** Render literal field and metadata names with bracket quoting when dot notation would be ambiguous. Retain ordinary dot paths, compatibility decisions, fingerprints, and existing diagnostic length limits.

</frozen-after-approval>

## Implementation Notes

- Field and metadata deltas retain their existing bounded sort keys until selection and ordering finish. Only deltas with literal names that need quoting carry formatting metadata. The retained deltas are formatted without changing canonical schema material, decision logic, or the findings selected by the count budget.
- Isolated Debug Schema build passed on net11.0 and netstandard2.0 with zero warnings and errors. Isolated Debug SourceTools test build passed with zero warnings and errors. Direct xUnit classes passed: SchemaMigrationDeltaAnalyzerTests (13), SchemaMigrationDeltaTruncationTests (13), SchemaMigrationDeltaPathTruncationTests (30).

## Review Triage Log

- Medium, fixed. Sorting by display notation would change which capped finding survives. A lazy identity-keyed map retains literal segments without collapsing distinct findings that share a bounded path. A cap of one now demonstrably retains the same bounds finding.
- Medium, fixed. A display cut never leaves a partial escape. Tests exercise short escapes, control-character escapes and escaped text ending exactly at the limit. The public Path documentation distinguishes abbreviated diagnostics from lookup expressions.
- Low, fixed. Quoted-prefix rendering stops at the limit plus two UTF-16 code units for scalar look-ahead and uses explicit hexadecimal digits. It does not allocate a fully escaped string or per-character hexadecimal strings.
