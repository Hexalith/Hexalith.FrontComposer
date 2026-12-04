---
title: 'DW-1333 Snapshot projection row membership for rendering'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A retained MCP projection render can observe rows being replaced, reordered, or removed through the caller's mutable list while the renderer reads row properties.

**Approach:** Render from a private snapshot of the needed row references. Preserve the public request record, row-object behavior, output strategy, and configured rendering limits.

</frozen-after-approval>

## Implementation Notes

- The table snapshots only the bounded visible prefix and uses the captured original count to decide truncation. Status and timeline snapshot the row references they already process.
- The source list must remain stable from the row-count read through its synchronous copy. The private read-only snapshot isolates subsequent or reentrant formatting without cloning adopter row objects or changing the public request. A failed copy returns the existing sanitized failure without rendering any row.
- Five regression cases exercise source-list replacement or removal after capture across the three strategies, including a timeline with tied timestamps and stable keys. The guarded table fixture rejects reads beyond the prefix and verifies that capture failure produces no document.
- In one `run-with-temp` job, `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj -c Debug -m:1 -p:ArtifactsPath="$TMPDIR/artifacts"` passed with zero warnings and zero errors. `DiffEngine_Disabled=true dotnet "$TMPDIR/artifacts/bin/Hexalith.FrontComposer.Mcp.Tests/debug/Hexalith.FrontComposer.Mcp.Tests.dll" -class Hexalith.FrontComposer.Mcp.Tests.Rendering.McpMarkdownProjectionRendererTests` passed all 38 tests.

## Review Triage Log

- Medium, fixed: documented that capture is not atomic against concurrent mutation of the caller's list.
- Medium, fixed: a guarded list now verifies the table reads only its capped prefix.
- Medium, fixed: timeline rows use tied sort keys so rendered order proves the captured ordinal is preserved.
- Medium, fixed: a second-read failure now verifies no document or row getter access escapes the capture failure.
