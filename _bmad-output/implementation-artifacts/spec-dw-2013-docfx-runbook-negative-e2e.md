---
title: 'Exercise rendered runbook rejection through the full docs validator'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** DW-2013 tracks the missing negative end-to-end coverage for the full PowerShell documentation validator with DocFX enabled. Existing tests call the rendering function in isolation or run the entry point with DocFX disabled, so they cannot detect a regression that bypasses the production rendering check.

**Approach:** Run the unmodified validator with DocFX enabled against an isolated fixture that builds successfully but renders the site outside its expected destination. Verify that stale runbook output is rejected through the normal exit status and exact validation-manifest diagnostics.

</frozen-after-approval>

## Implementation Notes

- The full validator runs the real Release build, reference resolution, DocFX metadata and DocFX renderer on a package-free two-project fixture. The fixture changes only the site destination and seeds otherwise valid stale output at the expected destination.
- The test requires exit code 1, all four specific missing-output diagnostics in the JSON manifest, and a successfully rendered runbook at the alternate destination. The existing source-only validation and isolated renderer cases remain intact.
- Release SourceTools.Tests build passed with zero warnings and errors. The focused xUnit test passed. See `artifacts/deferred-batch-20261204-next/DW-2013-focused.log`.

- After review, the alternate destination is unique and must not exist before the test runs. The test also requires fresh API metadata for the fixture's public type, independently of the rendered runbook.
- To reproduce from the repository root with PowerShell installed, seed the Release dependency outputs with `run-with-temp dotnet build Hexalith.FrontComposer.slnx -c Release -m:1`. Then run the focused check below. `dotnet tool restore` selects the pinned DocFX version from `.config/dotnet-tools.json`.

  ```sh
  run-with-temp bash -c '
    dotnet tool restore &&
    dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -c Release -m:1 --no-dependencies &&
    dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -method "*RenderedRunbookInWrongDestinationFailsFullValidationAsync"
  '
  ```

## Review Triage Log

- Patched: Unique output is absent before launch so copied stale content cannot satisfy the real-build witness.
- Patched: The test asserts the generated metadata UID as well as the alternate rendered runbook.
- Patched: The pinned restore and exact build and runner commands are recorded.
