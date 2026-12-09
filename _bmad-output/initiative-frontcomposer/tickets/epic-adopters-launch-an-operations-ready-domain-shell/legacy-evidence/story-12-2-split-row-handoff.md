# Story 12.2 split-row handoff

The 142 rows routed by the May 14, 2026 Story 12.2 release certification are
independent items in today's [deferred-work ledger](../../../deferred-work.md).
The story numbers in their original `Target owner` and `Close trigger` text are
historical. Those stories are retired or their numbers have been reassigned.
Their status in [the current sprint](../../../archive-v6/sprint-status.yaml) does not close these rows.

Use the current DW ID below to locate the item. The left column is the ID from
the pre-migration reconciliation and is not a current row number.

- For an open row, use the `decision:` entry with the latest date, regardless
  of where it appears in the row. If there is no dated decision, verify the
  row's location and evidence against the current repository to determine the
  next action or record what blocks it. Do not treat the original route as an
  approval. Where the row needs contract or owner approval, obtain it before
  proceeding.
- Close an individual row only when the implementation and its verification,
  or documented evidence that the work is already resolved or superseded,
  support its own resolution. Record the evidence under its **current** DW ID.
  A skip or an unmet prerequisite leaves the row open.
- A done row stays closed. If the ledger entry is an archive stub, read the
  body from [the archive](../../../../implementation-artifacts/deferred-work-archive.md) or
  [the September archive](../../../../implementation-artifacts/deferred-work-archive-2026-09.md). The latest state
  in the live ledger takes precedence over any archived copy.

For example, the old row `DW-0200` is now `DW-931`. Its November 29 decision
requires an approved identity contract for scoped token brokers. Neither the old
11.7 route nor completion of the current, unrelated Story 11.7 satisfies that
prerequisite.

## Decisions by work set

These sets explain why the concerns can be considered separately and what
would change downstream if a row is implemented. Membership uses the original
IDs in the inventory below; ranges include both endpoints. These are handoff
directions, not new owners, approvals, or closure decisions. Each member still
uses the current ledger and its individual evidence to determine the next step.

| Work set | Original IDs | Next decision and rationale | Downstream effect and evidence |
| --- | --- | --- | --- |
| Generated schema and its fixtures | `DW-0058`, `DW-0069`, `DW-0072–DW-0074`, `DW-0076`, `DW-0083–DW-0086`, `DW-0088`, `DW-0097`, `DW-0110`, `DW-0121` | Separate emitter/normalization and analyzer contract changes from test fixture, packaging, and documentation cleanup. Missing metadata, delta truncation, and unsafe path text are producer-side issues; prove them at that layer before changing an MCP classification. | Packaging or fixture-only changes affect repeatability. When emitted manifest bytes, fingerprints, or bounded diagnostics change, compare the affected cross-package snapshots and check whether existing baselines need migration. |
| MCP baseline and schema negotiation | `DW-0067`, `DW-0070`, `DW-0075`, `DW-0077–DW-0081`, `DW-0095`, `DW-0579` | Separate fixture maintenance and legacy request input removal from changes to admission or aggregate integrity. Confirm the current negotiation precedence and fingerprint provenance first. | Changes can affect whether an adopter’s schema request proceeds, which category explains refusal, and whether malformed aggregates fail closed. Exercise known, unknown, compatible and incompatible inputs and verify the protocol keys when behavior is touched. |
| MCP projection-read boundary | `DW-0112`, `DW-0116`, `DW-0118`, `DW-0122`, `DW-0577` | Resolve URI grammar, visibility scope, descriptor copying, awaitable shapes and option bounds at the read boundary before layering on rendering changes. Leave unsupported caller inputs and scope changes behind their existing contract decisions. | A reader change can affect what reaches the tenant-gated query, which fields and rows are admitted, and how extension services are resolved. Exercise the reader with the real gate, invalid inputs, and explicit limits. |
| MCP projection rendering | `DW-0068`, `DW-0113–DW-0115`, `DW-0117`, `DW-0119–DW-0120`, `DW-0123–DW-0124`, `DW-0578` | Determine which changes are safe formatting fixes versus changes to redaction, adapter option binding or bounded output. Rendering can be qualified with existing authorized result fixtures without weakening resource admission. | Agents can see changed text, truncation, grouping and fallback messages. Test hostile-looking text without leaking it, tiny and normal output budgets, Unicode boundaries, and missing status/empty data where relevant. |
| MCP skill corpus and generated examples | `DW-0099`, `DW-0102–DW-0107`, `DW-0111`, `DW-0583` | Separate corpus identity, metadata, source diagnostics and registration from validation of generated examples. Require an owning execution or benchmark decision for live compiler coverage; parser and resource evidence does not substitute for it. | Corpus or schema changes affect which skill resources agents receive and which examples are accepted. Test published resource identity and parse/validation failures, preserving redaction of original paths. |
| MCP command lifecycle and retention | `DW-0125–DW-0130`, `DW-0132–DW-0136`, `DW-0138`, `DW-0140`, `DW-0142`, `DW-0580` | Decide whether durable lifecycle ownership exists before changing pre-dispatch reservation or restart recovery. Treat capacity, idempotency, cancellation and retention as lifecycle-state behavior, not as release infrastructure. | A change can affect whether an accepted command remains trackable, reports one terminal outcome, or can be resumed. Test dispatch ordering, duplicates, cancellation, timeout, and bounded history; require recovery evidence where promised. |
| MCP privacy and provider credentials | `DW-0131`, `DW-0137`, `DW-0139`, `DW-0141`, `DW-0582` | Define the permitted telemetry and denial surface before exposing additional failure details, changing response parity, tuning abuse controls, or changing API-key storage. Keep secret policy and tenant visibility decisions explicit. | Logs, denial shapes and credentials can disclose operator or tenant details even when a command does not run. Verify benign denial equivalence and sanitized evidence without changing public failure categories unintentionally. |
| Shell command authorization policy | `DW-0145–DW-0146`, `DW-0149`, `DW-0153–DW-0154`, `DW-0163–DW-0169`, `DW-0172–DW-0174`, `DW-0176–DW-0179` | Distinguish declaration/catalog ownership from generated display gating and server-side authorization. Evaluate caching and latency separately so performance does not remove a fresh submit-time decision. | Policy discovery and generated controls can change which commands users see, but the submit gate must continue to deny unauthorized execution. Test generated policy metadata, allowed/denied/anonymous paths and a scope change between presentation and submit. |
| Shell command presentation and feedback | `DW-0147`, `DW-0150–DW-0152`, `DW-0155`, `DW-0170–DW-0171`, `DW-0175` | Qualify presentation across prerender, remount, navigation and scope changes. Treat escaped labels, localized feedback and accessible warnings as user-facing behavior while leaving authorization enforcement unchanged. | Operators may see stale controls, incorrect localized copy, or missing warning announcements. Use generated forms and mounted-component evidence, including reinitialization, language and accessibility checks as relevant. |
| Shell authorization and tenant diagnostics | `DW-0144`, `DW-0148`, `DW-0161–DW-0162`, `DW-0180`, `DW-0184–DW-0186`, `DW-0199` | Pin diagnostic identity, traceability and redaction before expanding instrumentation. Treat traceability-only evidence separate from changes to log events, trace ownership or recurring warning volume. | Support can better diagnose denied commands or lost scope, but no raw user, tenant, credential, filter or payload data should enter evidence. Check diagnostic IDs/categories, safe correlation, bounded noise and representative redaction cases. |
| Shell and EventStore tenant isolation | `DW-0156–DW-0160`, `DW-0181–DW-0183`, `DW-0187–DW-0194` | Confirm the owner and validation of tenant/user context before changing query, tenant-gate, or subscription behavior. Preserve fail-closed behavior when identity is missing, invalid, disposed, or changes during work. | Rows affect tenant-safe calls, subscriptions, caches and data visibility. Verify that invalid or stale scope produces no unauthorized requests, cached data, tool visibility or notifications, including failures and races named by the row. |
| Shell authentication and connection lifecycle | `DW-0195–DW-0198`, `DW-0200–DW-0203` | Treat token refresh/reconnect behavior and authentication provider or broker changes as integration decisions. Use focused documentation or adapter tests if the row is not a new identity transport contract. | Changes may alter when projections reconnect and which user credentials an approved provider uses. Verify expired/disconnected sessions, tenant switches, and actual provider behavior before changing retry, challenge or lifetime defaults. |
| Shell lifecycle and shared notifications | `DW-0253–DW-0255` | Confirm exception, unsubscribe and notification DTO contracts independently of MCP release. Keep internal cleanup distinct from a change to a public badge event shape. | Navigation and badge consumers can be affected by callbacks after teardown or changed event data. Exercise detach/dispose and event values against current subscribers; retain compatibility for shared event fields. |
| Release packaging and checkout provenance | `DW-0143`, `DW-0341–DW-0344` | Evaluate against the current governed Release, approved catalog and root-only dependency checkout, not the old trigger names or submodule states. Changes to release authority belong with the owning workflow or dependency policy. | These are reproducibility and publication risks rather than changes to MCP reply semantics. Verify intended dependency revisions, stable package graph, and authorized publication behavior with the current release evidence chain. |
| MCP discovery, adapters and host composition | `DW-0576`, `DW-0581`, `DW-0584–DW-0587` | Distinguish assembly discovery, service registration and SDK representation from normalized tool admission/suggestions. Check the retained host and public SDK contracts before changing matching or options. | Adopters can see missing or colliding commands, changed discovery output, or altered omitted fields. Verify deterministic collision handling, visibility-scoped suggestions and the relevant SDK round-trip before closing behavior rows. |

The [individual split-row rationales](story-12-2-split-row-rationales.md)
explain each of the 142 rows from its underlying finding.

## MCP rows formerly routed to Story 11.7

These twelve rows were routed to EventStore and release governance even though
their affected behavior belongs to the MCP compatibility surface. This routing
correction reflects the [live ledger](../../../deferred-work.md) checked on
December 8, 2026. It does not change the historical route or the December 3
snapshot below. Eleven rows are already done and need no successor. Refer to
their current ledger rows and the [current archive](../../../deferred-work-archive.md)
or [September archive](../../../../implementation-artifacts/deferred-work-archive-2026-09.md)
for closure evidence.

| Original ID | Current DW ID | Recorded disposition or next review |
| --- | --- | --- |
| `DW-0067` | `DW-798` | Done. The resolver test asserts that a host without a baseline provider has no snapshot. |
| `DW-0068` | `DW-799` | Done. MCP rendering tests verify all four Markdown bounds match the configured options. |
| `DW-0070` | `DW-801` | Open. Route the remaining compatibility decision to the FrontComposer MCP side of the G4 retirement review described below. |
| `DW-0075` | `DW-806` | Done. The matrix pins server-algorithm rejection before missing client version, with no side effects. |
| `DW-0077` | `DW-808` | Done. Resolver tests pin identifier length and reject the documented invalid characters and separators. |
| `DW-0078` | `DW-809` | Done. The matrix covers unsupported client algorithms separately from server algorithms. |
| `DW-0079` | `DW-810` | Done. The additive case pins the exact message key and permission for side effects. |
| `DW-0080` | `DW-811` | Done. A nested manifest fingerprint mismatch is detected independently of the skill corpus. |
| `DW-0081` | `DW-812` | Done. Invocation fixtures choose fingerprints explicitly for exact and host-baseline additive paths. |
| `DW-0103` | `DW-834` | Done. The skill parser requires a lowercase-letter prefix and caps the ID length. |
| `DW-0105` | `DW-836` | Done. The skill corpus parser documents trimming before ordinal validation and duplicate detection. |
| `DW-0587` | `DW-1318` | Done since the December 3 snapshot. MCP registration rejects colliding normalized tool names. |

At the [coupled G4 retirement review](../../../../../README.md#legacy-compatibility-surfaces),
the maintaining owner of the retained FrontComposer HTTP MCP host should
disposition `DW-801` alongside the related runtime deprecation item `DW-1370`.
The [precedence matrix](../../../../../tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs)
no longer uses a `CS0618` suppression and exercises additive compatibility with
snapshots. Its fixture still passes the ignored legacy boolean to the
[compatibility input constructor](../../../../../src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs).
Removal is not a SourceTools fingerprint change or an EventStore reliability
task. Resolve this row with evidence of a compatible, owner-approved change
and focused matrix coverage, or with proof that the coupled retirement removed
the compatibility surface. Assigning the gate does not satisfy it or close the
row.

## Inventory on December 3, 2026

The original 142 IDs come from the Story 12.2 Release Owner Summary at
[`bf9636639c1acb5ca60b485e06ac2e17e0b2f85f`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/deferred-work.md).
Their preserved `Reconciliation: Row:` markers connect them to the new IDs.
Look for the marker with the original ID inside the current entry's heading or
`reason:` text. For an archive stub, inspect the matching archived body.
The ledger at [the snapshot before the December 3 cleanup](https://github.com/Hexalith/Hexalith.FrontComposer/blob/e06263ba313739a781f2ccee61abb260892e474f/_bmad-output/implementation-artifacts/deferred-work.md) showed **38 open** and **104 done**.
The table preserves that snapshot. Use the live ledger for current status.

| Historical route | Total | Open | Done |
| --- | ---: | ---: | ---: |
| 10.6 – Benchmark/release guard | 5 | 3 | 2 |
| 11.2 – Diagnostic/docs governance | 14 | 4 | 10 |
| 11.4 – SourceTools/schema fingerprint | 22 | 3 | 19 |
| 11.6 – Shell/sample/accessibility | 25 | 8 | 17 |
| 11.7 – EventStore/release governance | 76 | 20 | 56 |

| Original ID | Current DW ID | State on December 3 |
| --- | --- | --- |
| `DW-0058` | `DW-789` | done |
| `DW-0067` | `DW-798` | done |
| `DW-0068` | `DW-799` | done |
| `DW-0069` | `DW-800` | done |
| `DW-0070` | `DW-801` | open |
| `DW-0072` | `DW-803` | done |
| `DW-0073` | `DW-804` | done |
| `DW-0074` | `DW-805` | done |
| `DW-0075` | `DW-806` | done |
| `DW-0076` | `DW-807` | open |
| `DW-0077` | `DW-808` | done |
| `DW-0078` | `DW-809` | done |
| `DW-0079` | `DW-810` | done |
| `DW-0080` | `DW-811` | done |
| `DW-0081` | `DW-812` | done |
| `DW-0083` | `DW-814` | done |
| `DW-0084` | `DW-815` | done |
| `DW-0085` | `DW-816` | done |
| `DW-0086` | `DW-817` | done |
| `DW-0088` | `DW-819` | open |
| `DW-0095` | `DW-826` | done |
| `DW-0097` | `DW-828` | open |
| `DW-0099` | `DW-830` | open |
| `DW-0102` | `DW-833` | done |
| `DW-0103` | `DW-834` | done |
| `DW-0104` | `DW-835` | done |
| `DW-0105` | `DW-836` | done |
| `DW-0106` | `DW-837` | done |
| `DW-0107` | `DW-838` | open |
| `DW-0110` | `DW-841` | done |
| `DW-0111` | `DW-842` | done |
| `DW-0112` | `DW-843` | done |
| `DW-0113` | `DW-844` | done |
| `DW-0114` | `DW-845` | done |
| `DW-0115` | `DW-846` | done |
| `DW-0116` | `DW-847` | done |
| `DW-0117` | `DW-848` | done |
| `DW-0118` | `DW-849` | open |
| `DW-0119` | `DW-850` | done |
| `DW-0120` | `DW-851` | done |
| `DW-0121` | `DW-852` | open |
| `DW-0122` | `DW-853` | done |
| `DW-0123` | `DW-854` | done |
| `DW-0124` | `DW-855` | open |
| `DW-0125` | `DW-856` | open |
| `DW-0126` | `DW-857` | open |
| `DW-0127` | `DW-858` | open |
| `DW-0128` | `DW-859` | done |
| `DW-0129` | `DW-860` | done |
| `DW-0130` | `DW-861` | open |
| `DW-0131` | `DW-862` | open |
| `DW-0132` | `DW-863` | open |
| `DW-0133` | `DW-864` | done |
| `DW-0134` | `DW-865` | open |
| `DW-0135` | `DW-866` | done |
| `DW-0136` | `DW-867` | open |
| `DW-0137` | `DW-868` | done |
| `DW-0138` | `DW-869` | open |
| `DW-0139` | `DW-870` | open |
| `DW-0140` | `DW-871` | done |
| `DW-0141` | `DW-872` | done |
| `DW-0142` | `DW-873` | done |
| `DW-0143` | `DW-874` | done |
| `DW-0144` | `DW-875` | done |
| `DW-0145` | `DW-876` | done |
| `DW-0146` | `DW-877` | done |
| `DW-0147` | `DW-878` | done |
| `DW-0148` | `DW-879` | open |
| `DW-0149` | `DW-880` | done |
| `DW-0150` | `DW-881` | done |
| `DW-0151` | `DW-882` | done |
| `DW-0152` | `DW-883` | done |
| `DW-0153` | `DW-884` | open |
| `DW-0154` | `DW-885` | open |
| `DW-0155` | `DW-886` | done |
| `DW-0156` | `DW-887` | done |
| `DW-0157` | `DW-888` | done |
| `DW-0158` | `DW-889` | done |
| `DW-0159` | `DW-890` | done |
| `DW-0160` | `DW-891` | done |
| `DW-0161` | `DW-892` | done |
| `DW-0162` | `DW-893` | done |
| `DW-0163` | `DW-894` | done |
| `DW-0164` | `DW-895` | done |
| `DW-0165` | `DW-896` | done |
| `DW-0166` | `DW-897` | done |
| `DW-0167` | `DW-898` | done |
| `DW-0168` | `DW-899` | done |
| `DW-0169` | `DW-900` | done |
| `DW-0170` | `DW-901` | done |
| `DW-0171` | `DW-902` | done |
| `DW-0172` | `DW-903` | done |
| `DW-0173` | `DW-904` | done |
| `DW-0174` | `DW-905` | done |
| `DW-0175` | `DW-906` | open |
| `DW-0176` | `DW-907` | done |
| `DW-0177` | `DW-908` | done |
| `DW-0178` | `DW-909` | done |
| `DW-0179` | `DW-910` | done |
| `DW-0180` | `DW-911` | done |
| `DW-0181` | `DW-912` | done |
| `DW-0182` | `DW-913` | open |
| `DW-0183` | `DW-914` | done |
| `DW-0184` | `DW-915` | done |
| `DW-0185` | `DW-916` | done |
| `DW-0186` | `DW-917` | done |
| `DW-0187` | `DW-918` | open |
| `DW-0188` | `DW-919` | done |
| `DW-0189` | `DW-920` | done |
| `DW-0190` | `DW-921` | done |
| `DW-0191` | `DW-922` | done |
| `DW-0192` | `DW-923` | done |
| `DW-0193` | `DW-924` | done |
| `DW-0194` | `DW-925` | done |
| `DW-0195` | `DW-926` | open |
| `DW-0196` | `DW-927` | open |
| `DW-0197` | `DW-928` | open |
| `DW-0198` | `DW-929` | done |
| `DW-0199` | `DW-930` | open |
| `DW-0200` | `DW-931` | open |
| `DW-0201` | `DW-932` | open |
| `DW-0202` | `DW-933` | done |
| `DW-0203` | `DW-934` | done |
| `DW-0253` | `DW-984` | done |
| `DW-0254` | `DW-985` | open |
| `DW-0255` | `DW-986` | open |
| `DW-0341` | `DW-1072` | open |
| `DW-0342` | `DW-1073` | done |
| `DW-0343` | `DW-1074` | done |
| `DW-0344` | `DW-1075` | done |
| `DW-0576` | `DW-1307` | open |
| `DW-0577` | `DW-1308` | open |
| `DW-0578` | `DW-1309` | done |
| `DW-0579` | `DW-1310` | done |
| `DW-0580` | `DW-1311` | done |
| `DW-0581` | `DW-1312` | done |
| `DW-0582` | `DW-1313` | done |
| `DW-0583` | `DW-1314` | done |
| `DW-0584` | `DW-1315` | done |
| `DW-0585` | `DW-1316` | done |
| `DW-0586` | `DW-1317` | open |
| `DW-0587` | `DW-1318` | open |
