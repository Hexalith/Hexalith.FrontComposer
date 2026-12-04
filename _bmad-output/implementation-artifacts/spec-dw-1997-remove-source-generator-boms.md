---
title: 'DW-1997 Remove BOMs from two generator sources'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Two SourceTools emitter files begin with a UTF-8 byte-order mark despite the root EditorConfig selecting `charset = utf-8`.

**Approach:** Remove exactly the BOM from both sources, preserve every remaining byte, and verify the source generator build and the two focused emitter test classes.

</frozen-after-approval>

## Implementation Notes

- `.editorconfig` applies `charset = utf-8` without a nested override. The finite mutation target manifest explicitly excludes `src/Hexalith.FrontComposer.SourceTools/Emitters/**`.
- Both original worktree files matched `git cat-file --filters 991c10f427321c890ca472ca3336e5d4ddaf225e:<path>` and began with exactly one `EF BB BF` sequence. A byte-for-byte comparison verified no changes after that prefix, including line endings.
- `GeneratedLogMethodEmitter.cs`: preserved 14999 bytes. SHA-256 of those worktree bytes: `c5094ffc40555188ea70c3e0f8d2d796773d91905a79f288805dd52c0f4aa8ac`.
- `RenderTreeSequenceRewriter.cs`: preserved 29288 bytes. SHA-256 of those worktree bytes: `6ebdcd4131bb50c2a08b1e0f6d2b4673f248d9a66ad583a2072b190b37de1623`.
- In one `run-with-temp` job, `dotnet build src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj -c Debug -m:1 -p:ArtifactsPath="$TMPDIR/artifacts"` and the same build command against `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj` each passed with zero warnings and zero errors.
- With `DiffEngine_Disabled=true`, the built SourceTools test assembly passed all 101 cases across `GeneratedLogMethodEmitterTests` and `RenderTreeSequenceRewriterTests` using two xUnit `-class` selections. `git diff --check` passed for both emitter edits.

## Review Triage Log

- Low, fixed: recorded the canonical pre-change Git revision for reproducible byte comparisons.
- Low, fixed: limited the unstaged whitespace claim to the two tracked emitters and checked the staged spec at commit time.
