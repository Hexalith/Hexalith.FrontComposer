---
title: "FrontComposer compatibility with EventStore 8.1.0"
references:
  - ../../../projects/_bmad-output/initiative-projects/eventstore-8-consumption-result.md
  - ../../../projects/_bmad-output/initiative-projects/eventstore-8-jwt-compatibility-result.md
  - ../../eng/dependency-governance.md
  - ../../../builds/Tools/README.md
---

## Intent & Invariants

Qualify the published 8.1.0 family and matching source with FrontComposer. Prepare the central Builds catalog change.

1. INV-1 The guard shall require an exact qualified catalog version and matching selection.
2. INV-2 The work shall preserve existing consumers, identity and authorization controls, and user edits.

Out of scope are commits, publication, CiCd delivery, changes to Projects pins or planning, production authority, and deployed routes. Epic 7 remains NOT_READY.

## Requirements

1. REQ-01 When Projects uses its pinned FrontComposer, the test shall reproduce the historical rejection.
2. REQ-02 When Builds selects 8.1.0, all catalog family members shall identify that release.
3. REQ-03 When testing the candidate, FrontComposer shall build in Debug source and Release package modes.
4. REQ-04 When running the isolated host and consumer tests, the evidence shall distinguish startup, authentication, authorization and query handling.
5. REQ-05 If a version is unknown or conflicts with the catalog, restore shall reject it.

## Verification

Use the Projects integration build for REQ-01, the family updater, package provenance, catalog validators and audit for REQ-02, and solution builds, assets and AppHostDependencyModeTests for REQ-03, REQ-05 and INV-1. For REQ-04 and INV-2 exercise the Debug UI, Shell, isolated Aspire resources and disposable Projects consumer. Check both worktrees and record outstanding owner gates separately.
