---
title: 'DW-822 Harden MCP baseline lookup identifiers'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The in-memory MCP schema baseline lookup considers trailing and consecutive separators safe, although neither the current package-owner key nor the default fixture key uses them.

**Approach:** Require lookup identifiers to start and end with ASCII alphanumerics and allow dots, underscores, and hyphens only as individual separators between alphanumerics. Keep the 128-character limit, current runtime keys, empty-store fallback, and public provenance contract unchanged.

</frozen-after-approval>

## Implementation Notes

- `InMemorySchemaBaselineProvider.IsSafeIdentifier` rejects leading, trailing, and adjacent separators before lookup. The built-in runtime keys `Hexalith.FrontComposer` and `baseline-known-v1` still pass, and the empty store still returns no snapshot.
- `SchemaBaselineResolverTests` asserts the validator directly. Its two `TryResolve` assertions only verify that either argument position yields no snapshot because the default store is empty. The six new malformed cases failed before the production change.
- In a `run-with-temp` checkout, `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj -c Debug -m:1` passed with zero warnings and zero errors. The isolated resolver class passed all 24 cases. The full MCP test assembly passed all 821 tests after restoring its Release package-validation baseline and supplying the existing Bench dependency DLLs required by source governance.

- After the review fixes, the Debug MCP build with disposable artifacts again passed with zero warnings and zero errors, and the focused resolver class passed all 25 cases.

## Review Triage Log

- Low, fixed: separated the direct validation evidence from the empty-store `TryResolve` outcome. The outcome cannot prove the lookup guard ran for either position.
- Medium, fixed: the new compatibility regression verifies public `SchemaBaselineProvenance` accepts and preserves a trailing dot in the package owner and a trailing underscore in the fixture ID, while the local guard rejects both values.
