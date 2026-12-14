# Story 12.2 MCP accepted-constraint decision owners

This lookup addresses DW-1442 for the eight rows assigned a team-only owner in the
[May 2026 Story 12.2 MCP ledger][historical-ledger]. The named decision artifacts
below supply the lookup required by [Story 12.2 AC18 and D13][historical-review].
They identify the recorded decision or the successor that delivered the work, not
an inferred individual maintainer. The original release evidence is unchanged.

Current IDs and states come from the [deferred-work ledger][current-ledger] at
`200c4280a058841c571d9667018cda71db7cad05`. An open state is not proof the report
still reproduces. This index does not close any of the eight rows, create a new
release gate, or replace the separate [resolved evidence index][resolved-index].

| Historical row | Current ledger row and state | Named decision artifact | What the artifact establishes |
| --- | --- | --- | --- |
| DW-0091 | DW-822 (done, [archived][archive]) | [DW-822 baseline lookup identifier hardening][baseline-identifier] | The successor preserves the provider's fail-closed lookup and rejects malformed identifiers. It implements the identifier follow-up, not a change to the canonical provenance format. |
| DW-0093 | DW-824 (done) | [DW-824 snapshot-seeded baseline provider][provider-constructor] | The successor gives tests a seeded constructor and keeps default DI on the empty constructor. It does not publish an embedded baseline catalog. |
| DW-0094 | DW-825 (open) | [Story 8.6a compatibility-classification review decision][negotiation-review] | The review called for separate warning and additive kinds. [Current negotiation tests][negotiation-tests] assert distinct results and agent categories while both remain eligible for admission. The current ledger row is still open. |
| DW-0096 | DW-827 (done) | [DW-827 snapshot algorithm validation][snapshot-algorithm] | The successor validates both provenance and fingerprint algorithms before snapshot comparison. An unsupported snapshot is not silently compared using a supported algorithm from another input. |
| DW-0098 | DW-829 (open) | [Story 11.5 D6, D13 and D19 for agent wire categories and keys][wire-decisions] | The recorded compatibility decision preserves stable, invariant values. [Current wire tests][wire-tests] pin category, message key and docs code without assigning a rename or a new API contract. |
| DW-0101 | DW-832 (done) | [DW-832 skill descriptor refresh on corpus reload][corpus-reload] | The successor resolves current descriptors after a validated corpus reload. It preserves fail-closed reads for a URI absent from the replacement corpus. |
| DW-0108 | DW-839 (open, accepted constraint) | [Story 8.4a snapshot review R2-D1][snapshot-review] and the dated DW-839 decision in the [current ledger][current-ledger] | The snapshot uses one projection URI category, `frontcomposer_projection`. Keep it as decorative metadata until a supported read exposes another URI shape. |
| DW-0109 | DW-840 (open, accepted constraint) | [Story 8.4a snapshot review R2-D2][snapshot-review] and the dated DW-840 decision in the [current ledger][current-ledger] | The snapshot uses one query category, `take`. Keep it as decorative metadata until a supported query exposes another shape. |

[historical-ledger]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/deferred-work.md
[historical-review]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/12-2-mcp-ledger-closure-and-contract-snapshot-decisions.md
[current-ledger]: ../../../deferred-work.md
[resolved-index]: story-12-2-resolved-mcp-evidence.md
[archive]: ../../../deferred-work-archive.md
[baseline-identifier]: https://github.com/Hexalith/Hexalith.FrontComposer/commit/76117c0eae6a9902a24e6cab5067b7ad76431b6c
[provider-constructor]: https://github.com/Hexalith/Hexalith.FrontComposer/commit/4d71170c2a8491e5818e728838eb0de2d1949d0d
[negotiation-review]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/8-6a-schema-negotiation-runtime-gate.md#patches--medium
[negotiation-tests]: ../../../../../tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationTests.cs
[snapshot-algorithm]: https://github.com/Hexalith/Hexalith.FrontComposer/commit/af44ca9c884535348c4b0777baa893f8310bc8e3
[wire-decisions]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/11-5-mcp-schema-negotiation-and-agent-contract-hardening.md#critical-decisions
[wire-tests]: ../../../../../tests/Hexalith.FrontComposer.Mcp.Tests/Schema/Story115ResolutionTests.cs
[corpus-reload]: https://github.com/Hexalith/Hexalith.FrontComposer/commit/637f0719e5ac5c9fdf2b4c096093f015dccfa2c2
[snapshot-review]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/8-4a-projection-rendering-sanitized-taxonomy-and-snapshot.md#re-review-findings-2026-05-04-bmad-code-review-8-4a-pass-2
