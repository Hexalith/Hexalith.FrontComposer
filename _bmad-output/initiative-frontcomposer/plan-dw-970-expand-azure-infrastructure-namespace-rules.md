---
title: 'Expand infrastructure governance rules to forbid Azure.Core, Azure.Identity, and Microsoft.Azure.WebJobs (DW-970)'
type: chore
ticket: 'DW-970'
created: '2026-12-13'
status: done
baseline_revision: '02417d4a33e4a9a414397cb2d7ccf8b1a6e5f549'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The shared infrastructure governance policy in `tests/contract-fixtures/infrastructure-namespace-rules.json` (loaded by `InfrastructureGovernanceTests` and `GeneratedInfrastructureGovernanceTests`) and the companion `PackageRules` deny-list in `tests/Hexalith.FrontComposer.Shell.Tests/Governance/InfrastructureGovernanceTests.cs` excluded `Azure.Core`, `Azure.Identity`, and `Microsoft.Azure.WebJobs` (DW-970). Infrastructure-agnostic FrontComposer libraries and generated sources could therefore import or depend on those Azure SDK/runtime packages without failing the governance lane.

**Approach:** Add `Azure.Core` (`Azure Core`), `Azure.Identity` (`Azure Identity`), and `Microsoft.Azure.WebJobs` (`Azure WebJobs`) to `tests/contract-fixtures/infrastructure-namespace-rules.json` and align `PackageRules` in `InfrastructureGovernanceTests.cs` (verified safe: none of the restored `src/*/obj/project.assets.json` `libraries` entries reference those packages; they exist only in inherited `centralPackageVersions`). Add PascalCase (no underscores) regression tests in `InfrastructureGovernanceTests.cs` and `GeneratedInfrastructureGovernanceTests.cs` covering exact/sub-namespace/`global using` imports, qualified references, direct/transitive package references, and comment/XML-doc/similar-name non-false-positives while verifying all real repository libraries and generated outputs pass cleanly.

</frozen-after-approval>

## Code Map

- `tests/contract-fixtures/infrastructure-namespace-rules.json`:
  - Added `"Azure.Core": "Azure Core"`, `"Azure.Identity": "Azure Identity"`, and `"Microsoft.Azure.WebJobs": "Azure WebJobs"` using provider family names consistent with `"Azure Storage"` and `"Azure Service Bus"`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Governance/InfrastructureGovernanceTests.cs`:
  - Added matching `PackageRules` entries for `Azure.Core`, `Azure.Identity`, and `Microsoft.Azure.WebJobs` so direct project references, restored transitive assets (`project.assets.json`), and assembly references stay aligned with `NamespaceRules`.
  - Added 3 PascalCase regression test methods (16 new test cases):
    - `AzureInfrastructureNamespaceImportsAreDetectedAcrossSourceTree` (9 inline cases covering `using`, sub-namespace `using`, and `global using` for `Azure.Core`, `Azure.Identity`, and `Microsoft.Azure.WebJobs`).
    - `AzureInfrastructureNamespaceCommentsAndXmlDocsDoNotFalsePositive` (comments, XML docs, string literals, and similar non-matching namespace prefixes).
    - `AzureInfrastructurePackagesAreRejectedInDirectAndTransitiveScans` (6 inline cases covering direct `<PackageReference>` and transitive `project.assets.json` scans for root and sub-packages).
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Governance/GeneratedInfrastructureGovernanceTests.cs`:
  - Added 2 PascalCase regression test methods (10 new test cases):
    - `GeneratedNamespaceScanDetectsAzureCoreIdentityAndWebJobs` (9 inline cases covering `using`, `global using` sub-namespaces, and `global::` qualified type references for `Azure.Core`, `Azure.Identity`, and `Microsoft.Azure.WebJobs`).
    - `GeneratedNamespaceScanIgnoresAzureCommentsXmlDocsAndSimilarNames` (comments, XML docs, string literals, and similar non-matching namespace names).
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-970` from `status: open` to `status: done 2026-12-13` with resolution summary and verification counts.

## Review Triage Log

- Self-review verified:
  1. Audited every `src/*/obj/project.assets.json` `libraries` section: zero production projects pull `Azure.Core`, `Azure.Identity`, or `Microsoft.Azure.WebJobs` directly or transitively (`centralPackageVersions` from `Hexalith.Builds` is not scanned by `ScanRestoredAssetsTracked`).
  2. Verified `tests/contract-fixtures/infrastructure-namespace-rules.json` is referenced only by `InfrastructureGovernanceTests.cs` and `GeneratedInfrastructureGovernanceTests.cs` with no hardcoded rule-count assertions anywhere in the repository.
  3. All new test methods use PascalCase without underscores, `Shouldly` assertions, Allman braces, UTF-8 without BOM, and CRLF line endings; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged and `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passes.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release && dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests`: `37/37` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests -class Hexalith.FrontComposer.SourceTools.Tests.Governance.GeneratedInfrastructureGovernanceTests`: `25/25` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal`: `1/1` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
