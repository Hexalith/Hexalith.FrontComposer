---
title: 'DW-1058 Recognize digit after destructive verb'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '097e50c3f1766f41066c719c3bdb04aebcf5cc7f'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

The HFC1020 destructive-name heuristic misses command names such as `Delete2Items`. Recognize ASCII digits immediately after the existing destructive verbs while preserving the original word-boundary behavior.

</frozen-after-approval>

## Implementation Notes

- Extend the HFC1020 matcher with the ASCII digit range after the existing destructive verbs.
- Cover digit-prefixed names and confirm unrelated names, lowercase continuations, and non-ASCII digits stay quiet.
- Refresh the 68 source-bound parser identity digests and manifest bindings. The reviewed IDs, spans,
  expressions, status allowances, crosswalk, and historical receipts all still match.

## Plan Change Log

## Review Triage Log

- Low, patched. Added the exact Release commands and the tracked-only replay inputs to Verification.

## Verification

Commands ran in disposable workspaces supplied by `run-with-temp`.

```bash
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/build" -m:1
test_executable=$(find "$TMPDIR/build/bin" -name Hexalith.FrontComposer.SourceTools.Tests.dll | head -1)
DiffEngine_Disabled=true dotnet "$test_executable" \
  -class Hexalith.FrontComposer.SourceTools.Tests.Parsing.CommandParserDestructiveTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Parsing.CommandParserTests
dotnet build Hexalith.FrontComposer.slnx --configuration Release -m:1
```

In a tracked-only archive of `097e50c3f1766f41066c719c3bdb04aebcf5cc7f`, the metadata replay invoked
`eng/check-mutation-triage.py` via `load_metadata` before and after overlaying the parser, tests,
and two metadata files. After the overlay, it ran `python3 -m unittest discover -s tests/eng -p test_mutation_triage.py`.

- The Release SourceTools.Tests build completed with zero warnings and errors.
- The three new ASCII-digit cases failed before the matcher change. The two parser test classes
  passed all 80 cases afterward.
- The tracked-only copy admitted all 851 reviewed mutation identities and passed 47 finite
  validator tests. Fresh native Stryker mutation results were outside this verification run.
