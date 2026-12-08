---
title: 'Retire the Shell prerelease packaging exception (DW-1072)'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'e5a3614f8c16326fb9884ddd98971816b37707ea'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Shell has a local NU5104 exception for former release-candidate dependencies. The resolved Fluent UI and Reactive packages are now stable.

**Approach:** Remove the Shell-only suppression and its two inventory references, preserving the other projects' policy. Verify that Shell can pack at a stable version with no NU5104 suppression and that the governance census matches the actual sources.

</frozen-after-approval>

## Implementation Notes

The resolved Shell graph uses Fluent UI Components and Icons 5.1.0 and System.Reactive 7.0.0. The Shell-only project exception and its inventory reference are gone. Contracts.UI and Testing retain their existing policy and dependencies.

The exact starting revision already failed analyzer governance because the source suppression census recorded 84 entries. Commit `537b7852d9848fb361ff41fa311bcd2a876134e8` added the member-scoped IL2055 attribute on `ProjectionSlotRegistry.TryMakeSlotContextType`. Its existing justification constrains the production caller to an unannotated generic definition. The source census now records 85 attributes and the IL2055 ID. No census path or source declaration changed.

## Review Triage Log

- Patched: The committed-object consumer projection seals every MSBuild configuration file by its full bytes. Removing the Shell `NoWarn` changed only the Shell project in that input set. Recomputed the Platform consumer configuration SHA-256 from the exact candidate and updated the single policy digest. No selectors, dependency pins, source links, or validation rules changed.

Hosted activation is separate. CI evaluates the previous push event's committed policy. Following [the tracked seal activation procedure](../../eng/dependency-governance.md#activating-and-replaying-this-seal), the reseal must land first. Once remote-visible, a separate documentation-only activation commit must be pushed with the landed seal as its immediate parent. No hosted activation or readiness is asserted here.

## Verification

- `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release -m:1 --disable-build-servers -o "$TMPDIR/packages" -p:MinVerVersionOverride=6.4.0 -p:PackageVersion=6.4.0` under `run-with-temp` produced the stable 6.4.0 package without NU5104. Its nuspec contains no prerelease dependency across all 17 dependency entries and pins the three former release candidates to their stable versions.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -noLogo -noColor -method "*AnalyzerPolicy_GovernanceContract_FailsClosed" -method "*AnalyzerPolicy_SolutionBuildArguments_ForceRecommendedWithoutWeakeningWarnings"` passed both tests.
- With both stable versions set, `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release -m:1 --disable-build-servers -o "$TMPDIR/packages" -p:Version=6.4.0 -p:PackageVersion=6.4.0 -p:EnableFrontComposerPackageValidation=true -p:FrontComposerPackageValidationBaselineVersion=6.3.0 -p:FrontComposerPackageValidationSkipBaseline=false` under `run-with-temp` passed package and runtime API validation against published 6.3.0. The stable nuspec checks passed again. NuGet emitted its existing missing-readme advisory without failing pack.
- The committed-object validator returned `ok: true`, 76 edges and 9 selectors for the starting revision. The original task commit failed with the old digest. Against HEAD, `run-with-temp` supplied a disposable copy of the proposed policy to `python3 eng/dependency_graph.py --root . --policy <disposable-policy> validate --commit <HEAD>`, which passed with 76 edges and 9 selectors. This verifies the proposed local seal only.
