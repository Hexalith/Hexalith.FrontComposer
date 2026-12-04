---
title: 'DW-1317 Pin the SDK round-trip for optional tool descriptions'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** No SDK boundary test pins what happens when the retained MCP adapter lists a tool with no description.

**Approach:** Run the actual tool-list handler, round-trip its result through the installed SDK protocol serializer, and verify both absent and present descriptions without changing production behavior.

</frozen-after-approval>

## Implementation Notes

- `McpCommandToolAdapterTests.ListToolsRoundTripsOptionalToolDescriptionsAsync` hosts `AddFrontComposerMcp` over the existing in-memory `McpSdkPipeSession` and sends a real SDK `tools/list` request. Both manifest commands use the same catalog and protocol mapper.
- The raw SDK response omits the undescribed tool's `description` and carries the described tool's exact fixture text. Deserializing that response with `McpJsonUtilities.ProtocolOptions` preserves both values.
- In one `run-with-temp` job, `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj -c Debug -m:1 -p:ArtifactsPath="$TMPDIR/artifacts"` passed with zero warnings and zero errors. `DiffEngine_Disabled=true dotnet "$TMPDIR/artifacts/bin/Hexalith.FrontComposer.Mcp.Tests/debug/Hexalith.FrontComposer.Mcp.Tests.dll" -class Hexalith.FrontComposer.Mcp.Tests.Invocation.McpCommandToolAdapterTests` passed all 27 tests.

## Review Triage Log

- Medium, fixed: the positive control now uses a second manifest command through the same mapper.
- Medium, fixed: the regression sends tools/list through the registered SDK pipe session and checks its response.
