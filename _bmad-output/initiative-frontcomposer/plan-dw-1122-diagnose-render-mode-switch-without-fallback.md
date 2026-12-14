---
title: 'DW-1122 Diagnose render mode switch without fallback'
type: feature
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '9fe9bbe3f3a6cd25965cb8023b17cac5f49b0571'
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

C# switch statements over CommandRenderMode can silently ignore unhandled values. Report statements that omit an unconditional fallback so callers can explicitly handle future, undefined, or null values.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Diagnostics/CommandRenderModeSwitchAnalyzer.cs` — Analyze switch statements over the exact Contracts enum, including its nullable form, using the existing analyzer conventions.
- `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register informational HFC1075 in descriptors and analyzer release notes.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/CommandRenderModeSwitchAnalyzerTests.cs` — Test all-current cases without a fallback, unconditional fallbacks, guarded patterns, unrelated enums, generated statements, and switch expressions.
- `docs/diagnostics/diagnostic-registry.json` — Add the registry and DocFX help entry.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Diagnostics/CommandRenderModeSwitchAnalyzer.cs` — Analyze switch statements over the exact Contracts enum, including its nullable form, using the existing analyzer conventions.
- [x] `src/Hexalith.FrontComposer.SourceTools/Diagnostics/DiagnosticDescriptors.cs` — Register informational HFC1075 in descriptors and analyzer release notes.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/CommandRenderModeSwitchAnalyzerTests.cs` — Test all-current cases without a fallback, unconditional fallbacks, guarded patterns, unrelated enums, generated statements, and switch expressions.
- [x] `docs/diagnostics/diagnostic-registry.json` — Add the registry and DocFX help entry.

When a switch statement on CommandRenderMode or its nullable form has no unconditional fallback, SourceTools shall report HFC1075. An explicit unconditional fallback shall satisfy the rule.

## Implementation Notes

- `CommandRenderModeSwitchAnalyzer` resolves the framework enum from the Contracts reference and compares semantic symbols. It reports HFC1075 at the `switch` keyword, including in generated statements.
- `default` or an unconditional catch-all covers every mode, including values without named enum members. A nullable switch can cover `null` with that catch-all or with a separate unconditional label. Guards must be absent or compile-time `true` for their labels to count. The tests cover separate and shared labels for the nullable fallback.
- The diagnostic constant, descriptor, release row, catalog entry, and compiled help example agree on HFC1075. The registry producer fingerprint and build-diagnostic severity guard cover the new row.
- The CA1707 comparison against `9fe9bbe3f3a6cd25965cb8023b17cac5f49b0571` recorded five new test declarations and one new Contracts constant. The seals cover 3,790 test declarations and 93 Contracts constants.

## Plan Change Log

## Review Triage Log

- Medium, patched. A negated empty property pattern now supplies null coverage alongside a non-null catch-all. The existing theory covers both labels, with all 21 analyzer cases passing after the review fix.

## Implementation handoff

- Read the DW-1122 entry in `_bmad-output/initiative-frontcomposer/deferred-work.md` before editing.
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

- The batch Aspire baseline already started the AppHost and recorded Counter Web healthy in
  `artifacts/deferred-seven-20261214/aspire-resources.json`. Use the focused checks for this item;
  the parent runs the default solution test lane after all item commits.

- Follow DW-1121's descriptor convention. Use `{0}` as the descriptor format and supply the
  structured payload from the analyzer, preserving the unpunctuated canonical DocsLink while
  satisfying RS1032. Resolve the real enum from the Contracts reference to avoid source shadows.

- Mark complete C# help snippets with the published docs' `csharp compile` fence, or use a
  `text` fence for the actual diagnostic output.

- The acceptance rule applies to generated statements too. Keep generated-code analysis and
  reporting enabled. Follow the repository's private-field naming and Async suffix rules in
  product and test code.

## Verification

The focused Release build used a disposable checkout of `9fe9bbe3f3a6cd25965cb8023b17cac5f49b0571` with the candidate files overlaid and the selected Builds revision cloned locally. The inventory comparison used a clean checkout of the same baseline. The disposable jobs ran under `run-with-temp`.

```bash
dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --artifacts-path "$checkout/artifacts/build" -m:2 --nologo
DiffEngine_Disabled=true dotnet artifacts/build/bin/Hexalith.FrontComposer.SourceTools.Tests/release/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.CommandRenderModeSwitchAnalyzerTests -class Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.DiagnosticRegistryTests
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" -- . --compare "$TMPDIR/baseline"
run-with-temp env DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal
run-with-temp pwsh ./eng/validate-docs.ps1
git diff --check
git diff --cached --check
```

- Release build passed with zero warnings and zero errors. The two focused classes passed 134 tests with zero failures or skips.
- The initial run built successfully but put the test assembly outside a Git checkout. It recorded 23 passes and 111 registry failures because the registry harness could not locate the repository root. The same test filters passed from the disposable checkout.
- The test and Contracts identifier comparison succeeded, and the Shell seal check passed one test with zero failures or skips.
- Full DocFX validation passed from the owning checkout. The C# example compiled and the site contains `docs/_site/diagnostics/HFC1075.html`.
- Logs, the manifest, and the exact inventory delta are saved in `artifacts/deferred-seven-20261214/`.
