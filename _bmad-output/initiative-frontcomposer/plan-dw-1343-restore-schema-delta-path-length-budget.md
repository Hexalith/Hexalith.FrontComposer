---
title: 'DW-1343 Restore schema delta path length budget'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: 'b7d5d42e9e01b29b9faad257be1e32fa014fff09'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent">

## Intent

The ASCII abbreviation marker grew diagnostic paths beyond their former maximum of 257 UTF-16 code units. Reserve room for the marker while preserving complete short paths, diagnostic ordering and Unicode/escape safety.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs` — Keep selection and sorting based on the historical keys. Apply the bounded display budget to returned paths.
- `src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaDeltaPath.cs` — Detect a quoted name escape that crosses the display cutoff while still detecting fully representable paths.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/SchemaMigrationDeltaPathTruncationTests.cs` — Cover short paths, ASCII boundaries, quoted escapes, supplementary characters and combining marks.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs` — Keep selection and sorting based on the historical keys. Apply the bounded display budget to returned paths.
- [x] `src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaDeltaPath.cs` — Detect a quoted name escape that crosses the display cutoff while still detecting fully representable paths.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/SchemaMigrationDeltaPathTruncationTests.cs` — Cover short paths, ASCII boundaries, quoted escapes, supplementary characters and combining marks.

When a diagnostic path is too long to display in full, the emitted path shall end in the existing ASCII marker and occupy at most 257 UTF-16 code units. Truncation shall preserve valid surrogate pairs and complete escapes and shall not change which deltas are selected.

## Implementation Notes

- DW-819 verified that `b115e11` already retained up to 256 UTF-16 code units before appending
  three ASCII periods. This change establishes a 257-unit display cap by reserving three of
  those units for `...`. The analyzer keeps its 256-unit cutoff for complete paths and uses
  historical sort keys for ranking and selection.
- Quoted paths are probed past the full-path cutoff. When shortening, the analyzer accounts
  for the most recent escape before the display cutoff, including when a combining mark
  moves the cutoff into an otherwise complete escape.
- The SourceTools tests pin the public 257-unit cap and compare ASCII and surrogate outputs
  against the independent `Substring` oracle using the production cutoff. The tests also
  cover the full 256-unit quoted path, escaped cuts, combining marks, and capped selection
  between distinct historical keys with the same display prefix. The CA1707 comparison
  recorded 3,795 test declarations, up from 3,792, and 93 Contracts declarations.

## Plan Change Log

## Review Triage Log

- Low, patched. The resolution and notes distinguish the explicit display cap from the historical three-period behavior confirmed by DW-819, preserving the original ledger record.
- Medium, patched. The ASCII and surrogate tests retain the production-derived Substring oracle and independently pin the 257-unit cap.
- Low, patched. Added XML summaries and Allman braces for the new and renamed tests.
- False for the disposable-output claim. The planned repository-relative seal check uses the ordinary owning-checkout build artifacts and the wrapper for scratch; the checkout itself is not a disposable workspace. Focused post-review truncation tests passed 36/36.

- Restored the DW-696 `Substring` oracle using the 257-unit production limit minus the
  three-character marker. The reviewed test updates kept the sealed public declarations.
- Recorded the DW-819 marker history in the implementation notes and ledger resolution.

## Implementation handoff

- Read the DW-1343 entry in `_bmad-output/initiative-frontcomposer/deferred-work.md` before editing.
- Read the applicable repository instructions and the Hexalith baseline. The existing untracked plans
  for other deferred items belong to the batch. Work only on this item and this plan.
- Use `run-with-temp` for disposable job workspaces, keep test evidence in
  `artifacts/deferred-seven-20261214/`, and record exact commands and pass/fail counts here.
- If test declarations are added or renamed, follow the repository identifier-inventory reseal
  procedure. Stage only owned new test paths where required for inventory discovery. The parent
  handles the commit.
- After verification, mark only this item done in the ledger with a factual resolution. Check off
  completed tasks and add implementation notes. Report any blocker before closing the ledger.
- Include a quoted path whose full form reaches 256 UTF-16 code units, and a long quoted escape
  straddling the 254-unit prefix. Escape correction applies only when the path is actually shortened.

- The batch Aspire baseline already started the AppHost and recorded Counter Web healthy in
  `artifacts/deferred-seven-20261214/aspire-resources.json`. Use the focused checks for this item;
  the parent runs the default solution test lane after all item commits.

- Run the focused Release build and test assemblies from the owning Git checkout, using
  `run-with-temp` for their scratch. Use a disposable clean checkout for identifier comparison
  if required. Shared default Release verification is the parent's batch check.

## Verification

Build Schema for both target frameworks. Run the existing SourceTools delta/path tests plus the MCP schema negotiation tests and reseal test identifiers if declarations change.

Logs and the identifier comparison are in `artifacts/deferred-seven-20261214/dw-1343-*`.

```bash
run-with-temp bash -c 'set -euo pipefail
build_args=(--configuration Release --artifacts-path "$TMPDIR/build" -m:2 --nologo --disable-build-servers)
dotnet build src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj "${build_args[@]}"
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj "${build_args[@]}"
dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj "${build_args[@]}"
DiffEngine_Disabled=true dotnet "$TMPDIR/build/bin/Hexalith.FrontComposer.SourceTools.Tests/release/Hexalith.FrontComposer.SourceTools.Tests.dll" -class "Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.SchemaMigrationDelta*"
DiffEngine_Disabled=true dotnet "$TMPDIR/build/bin/Hexalith.FrontComposer.Mcp.Tests/release/Hexalith.FrontComposer.Mcp.Tests.dll" -class "Hexalith.FrontComposer.Mcp.Tests.Schema.SchemaNegotiation*"'
run-with-temp bash -c 'set -euo pipefail
git clone --quiet --shared --no-checkout . "$TMPDIR/baseline"
git -C "$TMPDIR/baseline" -c advice.detachedHead=false checkout --quiet --detach b7d5d42e9e01b29b9faad257be1e32fa014fff09
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" --disable-build-servers -- . --compare "$TMPDIR/baseline"'
run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal
git diff --check
```

- Schema built for `net11.0` and `netstandard2.0`. The Schema, SourceTools, MCP, and Shell Release
  builds reported zero warnings and errors.
- SourceTools schema delta and path tests passed 100/100. MCP schema negotiation tests passed 86/86.
  The Shell identifier seal test passed 1/1. All three runs had zero failures and skips.
- The identifier comparison reproduced both baseline seals, confirmed the Contracts inventory, and
  recorded the focused test declaration changes. `git diff --check` passed.
- After review, the Release build passed with zero warnings and errors, and the focused path
  truncation class passed 36/36 with zero failures and skips. The result is in
  `artifacts/deferred-seven-20261214/dw-1343-review-path-tests.log`.

```bash
run-with-temp bash -c 'set -euo pipefail
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/build" -m:2 --nologo --disable-build-servers
DiffEngine_Disabled=true dotnet "$TMPDIR/build/bin/Hexalith.FrontComposer.SourceTools.Tests/release/Hexalith.FrontComposer.SourceTools.Tests.dll" -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.SchemaMigrationDeltaPathTruncationTests'
```
