---
title: 'DW-1114 Reject metadata only command parser input'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '601bae4070e147144d12197763bbb823af9af4c8'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

A direct symbol-based parser call can receive a metadata-only command symbol even though normal generator discovery is source-based. Reject it with a stable diagnostic before model emission, as the deferred-work decision specifies.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs` — Reject symbols with no declaring syntax at the explicit parser boundary, preserving reviewed source spans.
- `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register and document HFC1073 through the normal diagnostic descriptors, analyzer release notes, and DocFX reference.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/CommandParserDestructiveTests.cs` — Exercise an actual metadata reference and a supported local declaration with the existing Roslyn test infrastructure.
- `docs/diagnostics/diagnostic-registry.json` — Add the registry and help entry following adjacent SourceTools diagnostics.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json` — Verify exact reviewed spans and reseal current hashes and manifest bindings without altering retained evidence.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs` — Reject symbols with no declaring syntax at the explicit parser boundary, preserving reviewed source spans.
- [x] `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register and document HFC1073 through the normal diagnostic descriptors, analyzer release notes, and DocFX reference.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/CommandParserDestructiveTests.cs` — Exercise an actual metadata reference and a supported local declaration with the existing Roslyn test infrastructure.
- [x] `docs/diagnostics/diagnostic-registry.json` — Add the registry and help entry following adjacent SourceTools diagnostics.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json` — Verify exact reviewed spans and reseal current hashes and manifest bindings without altering retained evidence.

When the explicit parser receives a metadata-only command symbol, the result shall contain no command model and shall report HFC1073 at the caller-provided syntax anchor. Normal discovery shall keep generating local annotated commands.

## Implementation Notes

- `CommandParser.Parse` returns a null model and HFC1073 at the caller's syntax anchor when the symbol has no declaring syntax references. The descriptor uses the existing SourceTools reporting path.
- The regression emits an attributed command into an in-memory PE reference. It checks the diagnostic ID, severity, command name, and anchor coordinates. The generator emits the local command form in the same compilation and ignores the referenced command.
- The registry, unshipped analyzer ledger, canonical help page, and producer fingerprint cover HFC1073. Its help metadata uses the next patch version, 6.5.1, after tag `v6.5.0`. The severity governance test now discovers build diagnostics from the registry.
- All 68 reviewed CommandParser spans and expressions match the baseline exactly. The parser source digests, its current identity digests, and their span-correction and manifest bindings were resealed. The reviewed crosswalk, retained evidence, status allowances, and other source digests were preserved.
- The CA1707 test declaration inventory grew from 3,777 to 3,778. The comparison identified one new regression method and one renamed governance method. The Contracts inventory grew from 90 to 91 with the new HFC1073 constant.

## Plan Change Log

## Review Triage Log

- Medium, patched. The parser now emits the exact registry message, and the PE-backed test checks it.
- Medium, patched. Added the symbolic Contracts ID and reused it across all code producers.
- Low, patched. Restored HFC1072's presence assertion alongside HFC1073.
- Low, patched. The registry and help page now identify this plan by its filename stem.
- Low, patched. The new test method now follows Allman formatting.
- Batch verification. The default Release solution lane runs once after the seven verified item commits. This item's focused verification includes the complete Unit/Docs/Mutation checks listed below.

## Implementation handoff

- Read the applicable repository instructions and the Hexalith baseline. The existing untracked plans
  for other deferred items belong to the batch. Work only on this item and this plan.
- Use `run-with-temp` for disposable job workspaces, keep test evidence in
  `artifacts/deferred-seven-20261214/`, and record exact commands and pass/fail counts here.
- If test declarations are added or renamed, follow the repository identifier-inventory reseal
  procedure. Stage only owned new test paths where required for inventory discovery. The parent
  handles the commit.
- After verification, mark only this item done in the ledger with a factual resolution. Check off
  completed tasks and add implementation notes. Report any blocker before closing the ledger.
- Reuse the DW-1058 mutation reseal approach. A disposable trial showed that a short guard before
  validation plus a naturally formatted private helper after the last reviewed span preserves all 68
  CommandParser spans and all 851 reviewed identities. HFC1073 is a build error using the existing
  diagnostic pipeline. Update diagnostic producer fingerprints and scope-specific baselines only as required.

## Verification

Commands ran under `run-with-temp`. The Release, DocFX, and mutation jobs used separate checkouts of `601bae4070e147144d12197763bbb823af9af4c8` with the relevant candidate files overlaid. The identifier comparison used a clean checkout of that revision.

```bash
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/build" -m:1
test_executable=$(find "$TMPDIR/build/bin" -name Hexalith.FrontComposer.SourceTools.Tests.dll | head -1)
DiffEngine_Disabled=true dotnet "$test_executable" \
  -method Hexalith.FrontComposer.SourceTools.Tests.Parsing.CommandParserDestructiveTests.Parse_MetadataOnlyCommand_ReportsErrorAtSyntaxAnchor

dotnet build Hexalith.FrontComposer.slnx --configuration Release -m:1
source_tools=tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll
shell=tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll
export DiffEngine_Disabled=true
dotnet "$source_tools" \
  -class Hexalith.FrontComposer.SourceTools.Tests.Parsing.CommandParserTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Parsing.CommandParserDestructiveTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticDescriptorTests
dotnet "$source_tools" \
  -method Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests.ContentPagesDeclareRequiredFrontMatterAndStableIdentities \
  -method Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests.DiagnosticRegistryEntriesHavePublishedPagesWithRequiredSections \
  -method Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests.ProducerFingerprintBaselineCoversRequiredInputs
dotnet "$shell" -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal

dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" -- . --compare "$TMPDIR/baseline"
dotnet tool restore
pwsh ./eng/validate-docs.ps1
python3 -m unittest discover -s tests/eng -p test_mutation_triage.py
git diff --check
```

Tracked-only mutation admission invoked `load_metadata` from `eng/check-mutation-triage.py` before and after overlaying the parser, its test file, the current identity ledger, and the target manifest. The comparison checked all IDs, each original span and expression, status allowances, and retained evidence bindings.

- The new regression failed before implementation because the parser returned a model for the PE-backed command symbol.
- The Release solution build reported zero warnings and errors. The parser and diagnostic governance classes passed 215 tests, the focused docs validation methods passed three tests, and the Shell CA1707 seal test passed.
- The tracked-only validator admitted all 851 reviewed identities, and 47 mutation validator controls passed. This verification covered finite metadata admission. Fresh native Stryker outcomes were outside the plan.
- Full DocFX validation passed and produced `docs/_site/diagnostics/HFC1073.html`. The first disposable run rejected a symlinked Builds checkout. A local checkout at the exact Builds gitlink resolved the path-authority check.
- A preliminary candidate also passed 324/324 tests with `DocsSiteValidationTests` added as a fifth `-class` filter to the parser and diagnostic suite above. The trailing duplicate DocFX command in that job was stopped after both final-candidate DocFX runs passed.
- After review, six focused parser, registry, and docs tests passed in the owning checkout. The Shell CA1707 seal test passed, and tracked-only mutation admission revalidated all 851 identities. The review logs use the `dw-1114-review-` prefix.
- Logs and the identifier inventory delta are under `artifacts/deferred-seven-20261214/` with the `dw-1114-` prefix.
