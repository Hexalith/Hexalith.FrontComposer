---
title: 'DW-1361 Document Schema package dependency ownership'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Schema targets .NET Standard 2.0 without explicitly documenting why it does not declare the compatibility packages used by Contracts.

**Approach:** Explain the direct dependency boundary in the Schema project and the adopter package overview. Keep both target frameworks, existing package references, and the runtime behavior unchanged.

</frozen-after-approval>

## Implementation Notes

- Schema directly uses framework APIs and Contracts types. Compatibility dependencies needed by Contracts belong to that project.
- A future direct use of a non-framework API in Schema should carry its own centrally managed dependency on the applicable target, rather than relying on a transitive package.
- A fresh Release build compiled Schema for net11.0 and netstandard2.0 without warnings or errors. The restored graphs confirm zero explicit PackageReferences and only the Contracts project reference on both targets. The SDK supplies an implicit NETStandard.Library reference on netstandard2.0.

## Review Triage Log

- Patched: distinguish SDK auto-reference NETStandard.Library from explicit package references.
- Patched: document affected-target direct reference ownership for any directly used API unavailable in the framework.
