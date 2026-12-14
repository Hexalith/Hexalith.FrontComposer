---
title: 'DW-1240 Exercise concurrent slot resolution'
type: chore
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

Slot registrations are constructor-only. Competing callers can resolve the singleton while the first caller is still building the registry. Existing tests only exercise sequential use.

Exercise the real DI publication boundary under contention. Require the complete singleton registration set and stable resolution across competing callers. Verify conflicts cannot expose partial results. Avoid sleeps or unspecified timing requirements.

</frozen-after-approval>

## Implementation Notes

The test in `ProjectionSlotServiceCollectionExtensionsTests.cs` pauses descriptor enumeration during singleton construction using the existing `FromRawDescriptors` test hook. Three dedicated readers must block inside dependency resolution before enumeration continues. A bounded wait checks each reader only during its service request. All four callers check the final exact match, fallback, suppressed conflict and complete set of visible descriptors. The test also requires one enumeration and a shared registry instance. No registration API or runtime behavior changed.

## Plan Change Log

## Review Triage Log

Patched two medium findings by observing blocked readers before resuming registration and resealing the inventory. Patched one low finding by checking both visible descriptors exactly. Added explicit await configuration after CA2007 in the first build.

## Verification

Run `ProjectionSlotServiceCollectionExtensionsTests` and `ProjectionSlotRegistryTests` including repeat contention runs.

Release Shell test build passed. The 17 extension cases passed five consecutive runs. All 63 registry cases and the analyzer inventory check passed.
