---
title: 'DW-1694 Bound schema decision log tags to the framework catalog'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="DW-1694 delegated implementation">

## Intent

**Problem:** The MCP schema decision logger accepts arbitrary short token-shaped text as a category, message key or documentation code. Current negotiation producers use fixed strings, but a future caller could accidentally send confidential request or descriptor text into logs.

**Approach:** Bind each log field to the existing framework tag for the selected decision kind. Replace nonmatching inputs with the fixed unknown label. Preserve the existing schema negotiation, protocol payloads, and information event identity, fields and known tag values.

</frozen-after-approval>

## Implementation Notes

- `Schema/SchemaNegotiation.cs` contains one kind-indexed catalog for the ten existing combinations. An exact-source comparison matched all six result values, including failure category and side-effect permission, in each of the 15 existing branches.
- `FrontComposerMcpLog.cs` writes only canonical tags that exactly match the position and decision kind, or the fixed `unknown` label. The logger preserves the defined enum names, the existing undefined-enum fallback, and generated Information event 8318.
- `FrontComposerMcpLogTests` pins all existing known tuples, mixed good and invalid tags, case sensitivity, unmapped and undefined kinds, and the complete structured and rendered event. Before the fix a short synthetic token reached the captured structured category as provided.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj -c Release -m:1` passed (zero warnings or errors). The Release xUnit runner passed all 65 focused logger, schema precedence, command and projection cases, and all 838 tests for the full MCP project. `git diff --check` passed.
- Review follow-through pins cross-decision category and docs-code swaps, independent category and message-key casing changes, and actual structured tag values emitted by the command runtime gate. The updated Release build passed with no warnings or errors. All 68 focused schema and logging tests and all 848 MCP tests passed with the concurrent DW-1649 changes included.
- The new test methods use PascalCase without introducing CA1707 exceptions. The Release build and 68 schema and logging tests passed. The Roslyn scan matched the starting revision `1e86c83572d1d432d123cd451bc25f5f5d1ba608` exactly for both declaration inventories. The five-declaration gap between the starting test inventory (3688) and the existing seal (3683) remains unchanged.

## Review Triage Log

- Medium, patched: Each field rejects a canonical tag from the wrong decision kind.
- Medium, patched: Category, message key and docs code are matched case-sensitively and covered independently.
- Low, patched: The command gate integration pins the actual production logger values.
- Low, unchanged: Exact runtime decisions still produce no event. This patch bounds values when the event is emitted.
