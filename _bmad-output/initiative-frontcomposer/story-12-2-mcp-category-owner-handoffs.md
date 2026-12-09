# Story 12.2 Category A–E owner handoffs

The [Story 12.3 review][finding] found that the Category A–E notes no longer
identified a current owner after the rows were reclassified. This lookup uses
the 202 IDs in the [review diff][patch], not all 205 IDs in the
[release certification summary][summary]. Category D already distinguished
design and verification roles, but those were likewise historical. Neither
the former role labels nor completion of a different story that reused the
same number is a current implementation assignment.

Current IDs and states reflect the [ledger][ledger] at `da427e98e90fb931f32ba9b311e743fa502f7dd4`.
The open table gives the next decision venue, not a new approval or a
claim that a named person accepted the work. “Unassigned” means no current
implementation owner is recorded. Recheck the live row before acting.

| Category | Historical role | Open | Done | Total |
| --- | --- | ---: | ---: | ---: |
| A · Diagnostic registry and docs | Story 11.2 | 28 | 114 | 142 |
| B · Schema and SourceTools drift | Story 11.4 | 1 | 11 | 12 |
| C · Diagnostic UX and paths | Story 11.2 for diagnostic prose, otherwise v1.x | 4 | 21 | 25 |
| D · Runtime gates and aggregate verification | Stories 8.6/8.6a for design and 11.5 for verification | 4 | 11 | 15 |
| E · Schema negotiator | Story 11.5 | 1 | 7 | 8 |
| **Total** | | **38** | **164** | **202** |

## Open rows and next decision

| Category | Original row | Current ledger row | Current decision handoff |
| --- | --- | --- | --- |
| A | `DW-0070` | `DW-801` | The retained MCP host maintainer’s [G4 retirement review][g4] owns the legacy negotiation decision alongside DW-1370. The [corrected handoff][g4-route] rules out the former EventStore route. |
| A | `DW-0089` | `DW-820` | The [baseline and corpus publication review][triggers] needs a release and schema-baseline decision if a candidate ships materialized baselines. There is no named signing successor. |
| A | `DW-0094` | `DW-825` | The [recorded negotiation decision][named] keeps warning and additive outcomes distinct. Reopen through MCP schema compatibility review if a candidate changes that distinction. |
| A | `DW-0098` | `DW-829` | The [recorded wire contract decision][named] preserves stable categories and keys. Route any proposed change through MCP protocol compatibility review. |
| A | `DW-0099` | `DW-830` | Route to the [retained MCP host maintainer][g4] for result-shape review. The live decision requires compatibility approval before a refactor. |
| A | `DW-0107` | `DW-838` | Unassigned. The live decision names the retired Story 10.6 benchmark harness. A replacement needs an owner for compiler execution evidence, not just for docs or corpus parsing. |
| A | `DW-0108` | `DW-839` | The [recorded projection URI decision][named] keeps one category. The projection-resource reviewer takes this up only if a second supported URI form enters the contract. |
| A | `DW-0109` | `DW-840` | The [recorded query-shape decision][named] keeps one category. The projection-query reviewer takes this up only if supported selectors expand. |
| A | `DW-0118` | `DW-849` | Unassigned for implementation. The [retained MCP read contract reviewer][split] must define whether host-supplied map comparers survive snapshotting before a change. |
| A | `DW-0124` | `DW-855` | Unassigned pending the telemetry owner’s decision on a safe logging event or an approved statusless response variant. Use the [projection-rendering handoff][split] for the boundary. |
| A | `DW-0125` | `DW-856` | Unassigned pending lifecycle-store coordination and a retained MCP behavior decision. Route through the [command lifecycle handoff][split] before changing reservation order. |
| A | `DW-0126` | `DW-857` | Same [lifecycle handoff][split] and prerequisites as DW-856. Do not assign recovery to the obsolete EventStore story or treat reservation as approved. |
| A | `DW-0127` | `DW-858` | No active implementation owner. The live decision excludes this cleanup from the [retained host’s safety and continuity scope][g4]. |
| A | `DW-0130` | `DW-861` | Unassigned pending the [retained MCP lifecycle reviewer’s][split] decision on distinct outcomes for each cancellation source. |
| A | `DW-0131` | `DW-862` | Unassigned pending an approved abuse-control policy and an owner for the live benchmark evidence. Review the [privacy and credentials handoff][split] before changing the retained host. |
| A | `DW-0132` | `DW-863` | Unassigned until durable reservation and Shell recovery have an approved design. Use the [lifecycle handoff][split] with both seams represented. |
| A | `DW-0134` | `DW-865` | Unassigned. The live decision keeps this open. Review the [MCP configuration contract work set][split] before changing the lifetime bound or sentinel. |
| A | `DW-0136` | `DW-867` | Route to the [MCP lifecycle maintainer][split] if bounded retention becomes a safety or continuity concern. No current implementation assignment is recorded. |
| A | `DW-0138` | `DW-869` | Unassigned. The [lifecycle handoff][split] needs a decision on which component owns command outcomes before changing the MCP and Shell integration. |
| A | `DW-0148` | `DW-879` | Unassigned pending a cross-cutting interaction-key contract through presentation and dispatch. Route to the [Shell authorization and telemetry reviewers][split]. |
| A | `DW-0153` | `DW-884` | The [Shell command authorization policy reviewer][split] needs to decide whether late manifests are rejected or warned on. No implementation assignment is recorded. |
| A | `DW-0154` | `DW-885` | No current implementation owner. The live decision documents the startup copy and separate runtime authorization service. Revisit only if the [Shell policy reviewer][split] finds a remaining gap. |
| A | `DW-0182` | `DW-913` | Unassigned. The live decision keeps this open. The [tenant-isolation work set][split] is the relevant scope for an identifier-policy change, not a transfer of ownership. |
| A | `DW-0195` | `DW-926` | Unassigned pending a reload and reconnect policy for live option changes. The [Shell connection lifecycle review][split] is the handoff. |
| A | `DW-0197` | `DW-928` | No current implementation owner. The live decision records existing token-refresh behavior and focused coverage. The [Shell connection lifecycle review][split] handles any later regression. |
| A | `DW-0200` | `DW-931` | Unassigned pending an approved scoped token-broker identity contract. The [authentication and connection review][split] coordinates the option and reconnect paths. |
| A | `DW-0201` | `DW-932` | Unassigned. The [Shell authentication handoff][split] needs a broker-specific state and validation decision before the supported provider model changes. |
| A | `DW-0254` | `DW-985` | No current implementation owner. The live decision says the lock protects registration and teardown and the third-reader trigger has not occurred. The [Shell lifecycle reviewer][split] would revisit the seam. |
| B | `DW-0576` | `DW-1307` | Unassigned. The [MCP discovery and composition work set][split] is the relevant scope for plugin discovery or collectible assembly loading. No successor owner is recorded. |
| C | `DW-0592` | `DW-1323` | Unassigned for strong evidence after Story 10.6. The [security performance reviewer][triggers] must decide when timing-equivalence evidence is needed. The ordinary latency suite is not a substitute. |
| C | `DW-0600` | `DW-1331` | The [projection reader cancellation review][triggers] owns revalidation when result enumeration changes. No current implementation assignment is recorded. |
| C | `DW-0612` | `DW-1343` | The affected [diagnostic telemetry reviewer][triggers] owns revalidation only if the consumer’s field cap conflicts with the retained marker and path bounds. |
| C | `DW-0613` | `DW-1344` | The [schema compatibility and consuming CI reviewers][triggers] need to reconcile any changed additive/warning rule. The ledger’s implementation decision does not name an assignee. |
| D | `DW-0619` | `DW-1350` | The live decision keeps the fingerprint requirement open. Route to release and schema-integrity review under the [D11 evidence][historical-d11] before changing whether missing claims are accepted. No approved successor is recorded. |
| D | `DW-0626` | `DW-1357` | The [resolved evidence index][resolved] identifies current API remarks and tests. Route the still-open ledger entry to Schema diagnostic review to reconcile that evidence. It does not need a new runtime owner. |
| D | `DW-0632` | `DW-1363` | The [resolved evidence index][resolved] identifies the current analyzer and ordering coverage. Route ledger reconciliation to Schema diagnostic review rather than restoring the original MCP assignment. |
| D | `DW-0633` | `DW-1364` | The [corpus integrity and release review][triggers] owns revalidation if signed metadata or served aggregate semantics change. No signing successor is named. |
| E | `DW-0639` | `DW-1370` | The retained MCP host maintainer’s [G4 review][g4-route] is the current handoff for removing the obsolete bool or recording compatibility retirement. The [resolved evidence index][resolved] does not claim removal. |

## Done rows

The ledger records these rows as done, so no active owner carries the old
assignment. Use the current ID for the closure in the [ledger][ledger] or
the [current archive][archive] or [September archive][september]. Paired ranges
map in order, endpoint to endpoint.
The [split inventory][split], [accepted-constraint evidence][constraints]
and [resolved evidence][resolved] explain the distinct historical decisions.

| Category | Closed original → current IDs |
| --- | --- |
| A | `DW-0067–DW-0069` → `DW-798–DW-800`, `DW-0071–DW-0088` → `DW-802–DW-819`, `DW-0090–DW-0093` → `DW-821–DW-824`, `DW-0095–DW-0097` → `DW-826–DW-828`, `DW-0100–DW-0106` → `DW-831–DW-837`, `DW-0110–DW-0117` → `DW-841–DW-848`, `DW-0119–DW-0123` → `DW-850–DW-854`, `DW-0128–DW-0129` → `DW-859–DW-860`, `DW-0133` → `DW-864`, `DW-0135` → `DW-866`, `DW-0137` → `DW-868`, `DW-0139–DW-0144` → `DW-870–DW-875`, `DW-0147` → `DW-878`, `DW-0149–DW-0152` → `DW-880–DW-883`, `DW-0155–DW-0181` → `DW-886–DW-912`, `DW-0183–DW-0194` → `DW-914–DW-925`, `DW-0196` → `DW-927`, `DW-0198–DW-0199` → `DW-929–DW-930`, `DW-0202–DW-0203` → `DW-933–DW-934`, `DW-0253` → `DW-984`, `DW-0255` → `DW-986`, `DW-0341–DW-0344` → `DW-1072–DW-1075` |
| B | `DW-0577–DW-0587` → `DW-1308–DW-1318` |
| C | `DW-0590–DW-0591` → `DW-1321–DW-1322`, `DW-0593–DW-0599` → `DW-1324–DW-1330`, `DW-0601–DW-0611` → `DW-1332–DW-1342`, `DW-0614` → `DW-1345` |
| D | `DW-0616` → `DW-1347`, `DW-0620` → `DW-1351`, `DW-0622–DW-0625` → `DW-1353–DW-1356`, `DW-0627–DW-0631` → `DW-1358–DW-1362` |
| E | `DW-0634–DW-0638` → `DW-1365–DW-1369`, `DW-0640–DW-0641` → `DW-1371–DW-1372` |

[finding]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/12-3-eventstore-pending-command-provider-release-gate.md#L449
[patch]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/12-3-review-diff.patch#L901-L925
[historical-d11]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/deferred-work.md#L1110
[summary]: story-12-2-mcp-release-owner-summary.md#row-lookup
[ledger]: deferred-work.md
[archive]: deferred-work-archive.md
[september]: ../implementation-artifacts/deferred-work-archive-2026-09.md
[resolved]: story-12-2-resolved-mcp-evidence.md
[constraints]: story-12-2-mcp-constraint-evidence.md
[triggers]: story-12-2-mcp-constraint-trigger-matrix.md
[named]: story-12-2-mcp-decision-owners.md
[split]: tickets/epic-adopters-launch-an-operations-ready-domain-shell/legacy-evidence/story-12-2-split-row-handoff.md#decisions-by-work-set
[g4-route]: tickets/epic-adopters-launch-an-operations-ready-domain-shell/legacy-evidence/story-12-2-split-row-handoff.md#mcp-rows-formerly-routed-to-story-117
[g4]: ../../README.md#legacy-compatibility-surfaces
