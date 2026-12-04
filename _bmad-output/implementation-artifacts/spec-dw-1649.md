---
title: 'DW-1649 Detect removals in skill corpus migration validation'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="DW-1649 delegated implementation">

## Intent

**Problem:** A supplied corpus baseline does not block release validation when a previously shipped resource URI disappears. A replacement at a different URI cannot preserve the old resource identity.

**Approach:** Require every baseline URI to remain present when comparing valid snapshots. Report a blocking migration diagnostic for each missing URI and explain how to handle intentional removals separately. No current approval channel authorizes removing a URI against the unchanged baseline, and historical owner metadata is not removal evidence. Preserve current-only additions, migration metadata checks for changed resources, and invalid or absent baseline behavior.

</frozen-after-approval>

## Implementation Notes

- `Skills/SkillCorpusReleaseGuard.cs` compares exact ordinal URI identity. Missing resources each get a blocking `MigrationGuideMissing` tied to the baseline source document, irrespective of old owner metadata or a replacement resource. The guard avoids removal findings when existing parse errors make the current snapshot incomplete. The existing additive, retained-resource, invalid-baseline and no-baseline behavior is unchanged.
- `docs/how-to/migration-guides.md` records the release-operator remedy and separately reviewed migration requirement. The embedded legacy MCP corpus and public schema are unchanged.
- Before implementation, the three removal and rename controls and the multi-resource disappearance control all failed because validation accepted the missing baseline resource. The addition and retained-resource downgrade controls passed unchanged. The updated Release test project build passed without warnings or errors. The test runner passed all 70 focused skill corpus and type-organization cases, all 848 MCP project tests with the DW-1694 review changes included, and the SourceTools migration-guidance check. `git diff --check` passed.
- Review follow-through proves one missing-URI result when the current snapshot has both a retained resource and a current-only addition, with or without a preserved advisory. The human guide clarifies that the comparison requires valid snapshots and that the guard is opt-in. The final Release build produced no warnings or errors. The xUnit runner passed all 72 focused corpus and organization cases, all 850 MCP project tests, and the SourceTools migration-guidance check.
- The new test methods use PascalCase without introducing CA1707 exceptions. The Release build and 72 corpus and type-organization tests passed. The Roslyn scan matched the starting revision `1e86c83572d1d432d123cd451bc25f5f5d1ba608` exactly for both declaration inventories. The five-declaration gap between the starting test inventory (3688) and the existing seal (3683) remains unchanged.

## Review Triage Log

- Medium, patched: A mixed current snapshot containing a retained URI and an addition still detects exactly the missing baseline URI.
- Medium, patched: A valid snapshot carrying an advisory still reports the removal and preserves the advisory.
- Low, patched: The guide identifies the opt-in hook and requires both snapshots to be valid. This change does not add release workflow wiring.
