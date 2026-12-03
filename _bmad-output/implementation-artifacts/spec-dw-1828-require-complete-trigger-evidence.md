---
title: 'DW-1828 Require complete trigger evidence'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Trigger evaluation can pass a negative query when the adapter fails, times out, or does not yield all required evidence.

**Approach:** Distinguish successful non-trigger observations from failed or incomplete runs. Require positive configured run counts and complete evidence for a query to pass.

</frozen-after-approval>

## Implementation Notes

- Validate positive repeat counts and the query manifest before creating a run. Keep an unconfigured adapter as an unscored skip, but reject invalid or missing selected configuration.
- Count a query attempt only after the adapter exits successfully and returns a complete UTF-8 JSONL transcript with a successful terminal result. File mode reads fresh regular evidence in the query workspace without link redirection or other hard links. Detection and validation agree on JSONL line separators, including Unicode characters inside JSON string values.
- Ascribe failures to their query and attempt. Incomplete queries have no measured trigger rate, cannot pass either expectation, and produce a nonzero exit after the report is written. Fully observed scores retain their existing exit behavior.
- Mirrored runner, adapter documentation, and regression tests across all three shipped skill directories. All three eval-runner suites passed independently with 202 tests each.
- During review, required nonempty assistant evidence and inspectable identifiers for recognized tools. Compare skill names exactly after JSON decoding. Use identical LF or CRLF framing for file and stdout evidence. Require a query placeholder in the trigger adapter and expand all template tokens in a single pass so literal tokens in input are preserved. Updated the existing trigger staging stubs to send the query. All three eval-runner suites now pass 213 tests independently.

## Review Triage Log

- High, patched — a terminal result without at least one well-formed nonempty assistant event does not prove a trigger evaluation occurred.
- High, patched — known tool signals require the documented identifying string rather than accepting empty or incidental input as a non-trigger.
- High, patched — match the decoded Skill identifier exactly, including non-ASCII names. Ancillary arguments no longer count as identity.
- Medium, deferred — the existing Read path heuristic uses a name substring. Actual synthetic-directory equality is a separate precision change; this item validates that file-path evidence is present.
- Medium, patched — stdout and file inputs use identical UTF-8 byte decoding and JSONL line framing.
- High, patched — require an invocation query placeholder and substitute template tokens once, so a literal token in the actual query is preserved.
