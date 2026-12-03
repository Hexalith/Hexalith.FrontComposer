---
title: 'DW-1717 Validate guarded import properties'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A guarded-import policy accepts the required property text even when the owner’s XML places the declaration behind a condition or selection that the static validator cannot prove.

**Approach:** Apply the existing selected-catalog condition rules to required properties in guarded-import policies. Keep the configured import projects and conditions exact, and do not enroll or change any policy profile.

</frozen-after-approval>

## Implementation Notes

- Extracted the existing static property-condition check in `eng/dependency_graph.py` and applied it to guarded-import shim properties. Exact import checks and current profile enrollment are unchanged.
- Added regression fixtures in `tests/eng/test_dependency_graph.py` for unconditional and canonical self-default acceptance and for rejecting foreign/default-false conditions, conditional groups, and Choose branches. All four rejection cases failed before the patch.
- `run-with-temp python3 tests/eng/test_dependency_graph.py SemanticEvaluationTests` passed all 42 tests. The full file ran 216 tests with two skips and two known failures in `PolicyShapeTests`, both reproduced using the pre-change dependency graph from `e1df79c5eb4523f7211afbeb54609c27b4f7d110`. One test expects a different project inventory. The other rejects the current Builds catalog’s EventStore and Tenants declaration counts and Verify package versions.
- `git diff --check -- eng/dependency_graph.py tests/eng/test_dependency_graph.py` passed.

## Review Triage Log

- **Patched:** A required shim property beneath an unconditional `Target` or `ProjectExtensions` is not available during project evaluation. A local `dotnet msbuild -nologo -getProperty:TopLevel,TargetOnly,ExtensionOnly` probe returned the top-level property and empty values for both nested declarations. Guarded-import properties must now be declared directly in a top-level `PropertyGroup`. The existing condition diagnostics run first, and the selected shared catalog behavior and namespace scope are unchanged.
- The new target, project-extension, and direct `Project` child regression cases failed before the patch. `run-with-temp python3 tests/eng/test_dependency_graph.py SemanticEvaluationTests` passed all 42 tests after the patch, and scoped `git diff --check` passed.

## Review Triage Log

- Patched the review finding that an unconditional property in an MSBuild Target could pass despite being unavailable during evaluation. Regression checks passed for Target, ProjectExtensions, and direct Project child placement. The existing selected-catalog checker remains unchanged.
