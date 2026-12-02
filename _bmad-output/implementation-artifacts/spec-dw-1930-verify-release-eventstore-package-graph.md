---
title: 'Verify the Release AppHost uses only EventStore packages'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The old version-specific observation has advanced with the dependency catalog, but Release verification still does not explicitly reject EventStore project references and project-typed restore entries.

**Approach:** Assert the evaluated Release AppHost has exactly the selected EventStore Aspire package and no EventStore project edges, and check package type and selected-version consistency in the restored graph. Use the existing authoritative version selector without changing any pins.

</frozen-after-approval>

## Implementation Notes

- Release MSBuild evaluation now checks for precisely one direct EventStore package reference (`Hexalith.EventStore.Aspire`) and no EventStore source project edge.
- The isolated Release restore checks every EventStore library's package type and checks that every resolved EventStore version matches the evaluated selector. The AppHost's own assets must contain Aspire at that version. Project-typed libraries with renamed package IDs are also checked by resolving their NuGet project paths relative to the project that owns the assets file. Debug retains its version-only check. No dependency pins changed.
- Verification: all three focused mode tests passed (actual Release restore, explicit-downgrade regression, and actual Debug source restore). Synthetic controls detected an unexpected direct project edge and a project-typed transitive asset sharing the correct package ID and version.
- Reviewed Release restore and downgrade were rerun with the renamed-ID regression, which proves both `msbuildProject` and fallback `path` identify a transitive EventStore project even when the library ID is outside the EventStore family. All three passed.

## Review Triage Log

- Medium, patched. The restored asset check resolves project paths relative to their owning project and rejects EventStore source even when the library ID is renamed.
