---
title: 'DW-849 Preserve projection badge lookups'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

Copying projection badge mappings into an ordinal dictionary loses case-insensitive lookups during rendering.

Preserve standard ordinal comparer semantics when copying a projection descriptor. Keep copies detached, retain ordinal behavior for opaque dictionaries, and preserve the generated descriptor contract.

</frozen-after-approval>

## Implementation Notes

`FrontComposerMcpProjectionDescriptorSnapshot.CopyParameter` copies badges into a new dictionary using the standard ordinal comparer exposed by common mutable, frozen, and immutable collections, including immutable dictionary builders. Opaque wrappers and custom comparers retain the ordinal fallback. The copy keeps no reference to a host comparer. Enum display names, command snapshots, and generated descriptors remain unchanged.

`McpMarkdownProjectionRendererTests` exercises rendering after mutable sources are cleared, mixed-case keys, and an opaque read-only wrapper.

## Plan Change Log

## Review Triage Log

Patched one medium issue for immutable dictionary builders and two low issues for pre-mutation assertions and test documentation and naming. Updated the CA1707 inventory for both tests.

## Verification

Exercise projection snapshot lookups before and after mutation of the original map. Run the affected MCP tests.

Release MCP test build passed. All 90 Markdown renderer cases and the analyzer inventory test passed.
