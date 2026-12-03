---
title: 'DW-1779 Clarify the protected release publication path'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The solitary-publication-path governance fact still describes REL-4's former caller-side freeze as live.

**Approach:** Explain the Builds-owned preparation gate used by the protected FrontComposer publisher and why the fact scans both workflow extensions. Keep the executable test and workflows unchanged.

</frozen-after-approval>

## Implementation Notes

- Updated only the comment on `CiGovernanceTests.Workflows_HaveNoPublishPathOutsideGatedReleaseWorkflow`. Tracked workflow sources show `release.yml` calling `release-publish.yml`, which runs under `production` and delegates the gate to the pinned Builds preparation action. Inspected that pinned Git blob to confirm it disables publication unless the value is exactly `true`.
- Invoked the existing Release Shell.Tests assembly directly with `-method Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests.Workflows_HaveNoPublishPathOutsideGatedReleaseWorkflow`. One fact passed. The comment changes no compiled behavior.

## Review Triage Log

- Independently matched the comment to the protected publisher and exact pinned Builds preparation action. The exact fact also passed against the fresh Release solution build.
