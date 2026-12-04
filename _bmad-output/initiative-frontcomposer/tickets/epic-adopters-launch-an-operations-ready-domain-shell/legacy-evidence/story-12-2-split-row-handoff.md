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
