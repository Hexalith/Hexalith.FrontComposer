---
title: 'DW-1778 Reconcile deployment-guide Builds execution citations'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The deployment guide duplicates a stale Builds execution SHA, cites a stale working-tree catalog as though it were the candidate, and misidentifies the pinned execution component as the publisher itself.

**Approach:** Align the guide with the Release caller and repository-owned publisher's exact Builds action pin. Identify the authoritative workflow and policy sources and explain how to resolve the candidate catalog independently. Leave the workflows, configuration, freeze row, and broader release procedure unchanged.

</frozen-after-approval>

## Implementation Notes

- `_bmad-output/project-docs/deployment-guide.md` records the execution SHA once, points to both workflow sources and the executable pin check, and replaces the stale catalog snapshot with a candidate gitlink command and dependency-policy link. The guide names the local publisher separately from its pinned Builds action and clarifies the corresponding v3 provenance.
- Ran the non-publishing `eng/release_contract.py builds` validator against committed HEAD with the caller's declared approved value. It returned `ok: true`, execution `360a2b9c4e96809365a7de785be9a68152d5ac28`, and distinct catalog `fb30a00693d797c4063af0b6e573664b89c09570`. A focused Python check verified the guide cites the execution value once, removes both obsolete coordinates, resolves all new links, and leaves the freeze row unchanged.
- `run-with-temp python3 -B -m unittest -v tests.eng.test_release_contract` passed all 39 tests. `git diff --check` passed. No build was needed for the documentation-only change.
- Independent review found that candidate MSBuild overrides can differ from central defaults. Verified this in the committed candidate's `Directory.Packages.props` (Tenants 8.1.1) and the pinned Builds catalog (default 8.1.3). The guide now points to the fully evaluated candidate properties/imports for effective versions. Re-ran the executable pin check, all five local link checks, freeze-row comparison and `git diff --check`; all passed.

## Review Triage Log

- Independent review confirmed the pin and found that candidate properties can override catalog defaults. Patched the guide and verified the effective Tenants example, active identity gate, links, and all 39 release-contract tests.
