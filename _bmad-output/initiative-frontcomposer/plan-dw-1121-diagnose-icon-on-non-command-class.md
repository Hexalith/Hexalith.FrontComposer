---
title: 'DW-1121 Diagnose icon on non command class'
type: feature
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '525f1cac5870a903a30f58424fe62168a93e9416'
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

The framework icon attribute accepts any class in C# even though only command classes consume it. Report the unsupported application with an informational analyzer diagnostic.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Diagnostics/ProductionDevModeReferenceAnalyzer.cs` — Use the existing analyzer conventions to match exact framework attribute symbols and report the unsupported Icon use.
- `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register HFC1074 in the descriptors and analyzer release notes.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/ProductionDevModeReferenceAnalyzerTests.cs` — Use the Roslyn analyzer harness to test valid, invalid, aliased, partial and namesake declarations.
- `docs/diagnostics/diagnostic-registry.json` — Add the registry and DocFX help entry.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Diagnostics/ProductionDevModeReferenceAnalyzer.cs` — Use the existing analyzer conventions to match exact framework attribute symbols and report the unsupported Icon use.
- [x] `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register HFC1074 in the descriptors and analyzer release notes.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/ProductionDevModeReferenceAnalyzerTests.cs` — Use the Roslyn analyzer harness to test valid, invalid, aliased, partial and namesake declarations.
- [x] `docs/diagnostics/diagnostic-registry.json` — Add the registry and DocFX help entry.

When a class carries the framework Icon attribute and lacks the framework Command attribute, SourceTools shall report informational HFC1074 at the icon application. Correct commands and unrelated attributes shall produce no such finding.

## Implementation Notes

- `CommandIconAnalyzer` resolves the framework attributes from the referenced Contracts assembly. It checks the complete class symbol and reports HFC1074 at the icon application when the class lacks the framework command attribute.
- The analyzer tests cover classes, record classes, aliases, cross-file partials, direct versus inherited command annotations, generated code, and same-full-name source declarations. The namesake test uses an extern alias for the real Contracts reference in the same compilation.
- The registry and help page identify this plan as the owner and list 6.5.1, the next patch version used by HFC1073. The emitted message, registry template, and help example agree. The producer fingerprint and build-diagnostic severity guard cover the new row.
- The Roslyn CA1707 inventory comparison against `525f1cac5870a903a30f58424fe62168a93e9416` recorded seven added test declarations and one added Contracts constant. The test seal now covers 3,785 declarations, and the Contracts seal covers 92.

## Plan Change Log

## Review Triage Log

- Medium, patched. HFC1074 now reports in generated source and the regression verifies its attribute location.
- Low, patched. The seven asynchronous tests use the Async suffix and the test inventory was resealed.
- Low, patched. The private help link field now follows the repository naming rule.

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
- Add an independent analyzer based on the referenced analyzer conventions. Keep existing analyzers'
  behavior. Update producer fingerprints and the diagnostic registry severity guards as needed.

- Run DocFX from the owning Git checkout via `run-with-temp pwsh ./eng/validate-docs.ps1`.
  This allows the validator to read the selected Builds catalog from its Git object. Use the
  focused test classes listed below.

- Follow the HFC catalog authoring contract end to end. Add the symbolic `FcDiagnosticIds` constant,
  use it from the analyzer and descriptor, and match the emitted message to the registry and help
  example. Set matching registry and help owner metadata to this plan's filename stem. Keep prior
  severity sentinels. Check the Contracts identifier seal alongside the test seal.
- Run only the checks named for this item. The parent runs the default solution test lane once
  against the final seven-item branch.

## Verification

The focused Release build used a disposable checkout of `525f1cac5870a903a30f58424fe62168a93e9416` with the candidate files overlaid and the selected Builds revision cloned locally. The inventory comparison used a clean checkout of the same baseline. The verification jobs ran under `run-with-temp`.

```bash
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/candidate/artifacts/build" -m:2 --nologo
DiffEngine_Disabled=true dotnet artifacts/build/bin/Hexalith.FrontComposer.SourceTools.Tests/release/Hexalith.FrontComposer.SourceTools.Tests.dll \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.CommandIconAnalyzerTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests
DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.CommandIconAnalyzerTests \
  -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" -- . --compare "$TMPDIR/baseline"
DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll \
  -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal
run-with-temp pwsh ./eng/validate-docs.ps1
git diff --check
git diff --cached --check
```

- The Release build finished with zero warnings and zero errors. The two focused classes passed 122 of 122 tests in the disposable and owning checkouts. The Shell CA1707 seal test passed.
- The first Release builds stopped at RS1032 because the descriptor format contained the full multi-sentence message ending in a help URL. The analyzer now supplies the message through the established `{0}` descriptor format. The focused build and tests passed after the correction.
- DocFX caught a missing compilation marker on the C# fence and then reported CA1050 for the sample class. The help example uses a compile-marked fence and declares the class in a namespace. Full DocFX validation passed from the owning checkout, including the example compilation and publication of `docs/_site/diagnostics/HFC1074.html`.
- Logs and the exact inventory delta are under `artifacts/deferred-seven-20261214/` with the `dw-1121-` prefix.
