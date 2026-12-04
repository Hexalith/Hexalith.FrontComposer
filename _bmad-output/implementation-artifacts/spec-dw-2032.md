---
title: 'DW-2032 Show validation detail when the field map has no messages'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A server validation map can name valid fields but give them empty message lists. The field keys alone suppress the problem detail, leaving the validation summary without feedback.

**Approach:** Base the existing plain-text detail fallback on the messages actually routed to fields or the form. Preserve the priority and routing of listed messages, disregard blank detail, and leave the public validation and rejection APIs unchanged.

</frozen-after-approval>

## Implementation Notes

- The shared applicator now uses the routed field count and form-level message count to decide whether to use the existing bounded problem detail. A fallback is plain text from the same payload and is not logged. An empty map or one whose entries give no messages can use the fallback without creating any field links or promoting an unmapped rejection.
- The regressions cover two allowlisted fields with empty lists, detail precedence under mapped, unmapped, and global errors, blank or absent detail, and rejection classification. Against the previously built Debug Shell assembly the new nonblank-detail validation and rejection cases both failed because the form-level list was empty. The other ten applicator cases passed.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug -m:1` passed with zero warnings and errors. The resulting Debug assembly passed all 48 cases for `ServerValidationApplicatorTests`, `FcValidationSummaryTests`, `AsyncCommandFormValidationTests`, and `FcLifecycleWrapperRejectionTests`.

- Review follow-through proves the same fallback with a truly empty dictionary and one with only an unallowlisted empty-list field. A generated two-field form receives the typed validation failure from its substituted command dispatcher and visibly renders one plain-text summary item without a field link. The HTTP parser and listed-message handling are unchanged.
- Rebuilding the Debug Shell test project and its project references with `--no-restore` succeeded with zero warnings and errors, and the same four focused classes passed all 51 cases.

## Review Triage Log

- Medium, patched: Tests cover absent, allowlisted and unallowlisted empty-list maps with no field message.
- Medium, patched: A generated form consuming a typed validation failure renders one plain summary message without a field link.
- Low, deferred: Whitespace-only strings inside a nonempty field or global message list retain their existing routing. Empty lists are the scope of this correction.
