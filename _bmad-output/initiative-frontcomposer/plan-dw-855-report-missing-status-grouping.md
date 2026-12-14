---
title: 'DW-855 Report missing status grouping'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

An MCP status overview with rows and no usable status field looks complete to operators even though grouping was skipped.

Use the existing MCP logging infrastructure to record a bounded diagnostic at the actual fallback. Keep Markdown, wire shape and outcomes unchanged. Avoid payload or identity data and false positives on empty input, supported fields beyond the column limit and other rendering strategies.

</frozen-after-approval>

## Implementation Notes

The DI registration supplies an optional logger to the default renderer. The status overview branch emits warning 8321 only when a nonempty result lacks a supported grouping field. The generated event contains a fixed message and no parameters. The existing logging failure filter protects the fallback document.

The logging inventory covers the new event. Adapter tests compare the host result with standalone rendering and cover unsupported fields, a usable field outside the column limit, empty input, a table and a failing logger.

## Plan Change Log

## Review Triage Log

Patched one medium inventory mismatch by sealing the new parameterized regression method. Logging governance includes event 8321.

## Verification

Exercise missing, empty and groupable status overviews with the default renderer and a recording logger.

Release MCP test build passed. All five logging governance and seven adapter cases passed, as did the analyzer inventory test.
