---
title: 'DW-1689 Guard Shell folder namespaces'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A handwritten Shell file containing a single correctly named type passes the organization scan even when its declared namespace disagrees with its containing folder.

**Approach:** Apply the existing folder-to-namespace convention to these files and report mismatches with both namespaces. Keep the existing action group, declaration count, filename, and partial type checks intact.

</frozen-after-approval>

## Implementation Notes

- The single-declaration branch in `ShellTypeOrganizationGovernanceTests.FindOrganizationViolations` checks the same `NamespaceFromPath` rule already used for exact action groups. Namespace casing is significant and a missing namespace is reported as `<global>`.
- Added synthetic cases for a mismatched namespace, missing namespace, valid Shell root namespace, and valid nested Razor code-behind namespace. Existing synthetic cases isolate their original assertions by using matching namespaces.

- The Release solution build passed and the full Shell type-organization class passed 58 of 58 checks.

## Review Triage Log

- Confirmed that the existing conditional declaration identity includes the canonical namespace. Escaped identifiers, Razor companions and partial declarations retain their existing handling. New theory names use PascalCase without widening the CA1707 seal.
