---
title: 'DW-1574 Guard the effective AppHost EventStore Aspire pin'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The AppHost governance fact only checks that the Builds catalog contains a non-empty package version attribute. It misses version drift in the effective Release package selection.

**Approach:** Evaluate the selected Builds catalog and the actual Release project independently with MSBuild. Compare the effective central pin, check its origin and verify that the direct reference does not override it. Do not change any dependency selection.

</frozen-after-approval>

## Implementation Notes

- The existing source/package shape guard remains focused on configuration. The new governance fact evaluates two independent MSBuild projects without building or restoring dependencies.
- Evaluate the Release AppHost with FrontComposer's package wrapper, allow the wrapper to select an umbrella alternative or sibling fallback, then evaluate the selected Builds catalog without FrontComposer overrides. Compare expanded version and defining-project origin. Reject inline version and VersionOverride metadata.
- Evaluation-only checks matched the normal Builds pin and a disposable umbrella catalog with a deliberately different pin. A process-only EventStore override changed the effective AppHost version without changing the catalog or item origin and was detected by the exact comparison.
- Review hardened the actual evaluation to observe the SDK's natural package-wrapper selection and assert central package management stays enabled. The independent catalog evaluation drops both inherited EventStore version inputs, including the catalog-snapshot alias.
- Evaluation-only mutation probes detected a redirected package wrapper, disabled central package management, and inherited version inputs that would otherwise make both evaluators agree on a drifted pin. The authorized alternate umbrella catalog still matched.

## Review Triage Log

- Patched natural wrapper resolution, central package enablement, and independently cleared catalog version inputs after review reproduced three paths that could otherwise mask drift.
- The Release Shell test project built with 0 warnings and 0 errors. Both focused dependency governance tests passed. Direct evaluation controls also passed for normal and alternate umbrella catalogs and rejected wrapper redirection, disabled central management, and inherited version drift.
