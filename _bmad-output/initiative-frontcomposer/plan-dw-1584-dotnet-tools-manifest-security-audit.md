---
title: 'Add dependency-security coverage for repository-local .NET tool manifests (DW-1584)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '160bc4709e9715aa7f5c5ca8cd90bff983327a92'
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

**Problem:** GitHub's dependency graph and `dependency-review` workflow do not parse `.config/dotnet-tools.json` (PR #52 upgraded `dotnet-stryker` with zero reported dependency changes), and .NET SDK 11 does not run NuGet vulnerability auditing on `DotnetTool` packages (`PackageReference` and `DotNetCliToolReference` reject `DotnetTool` packages with `NU1212`, while `PackageDownload` and `dotnet tool restore` silently skip `NuGetAudit` even on known-vulnerable tools).

**Approach:** Add a deterministic, fail-closed Python security validator (`eng/check_dotnet_tools_security.py`) enforcing strict `.config/dotnet-tools.json` schema/pinning rules and live vulnerability auditing against NuGet's official v3 `VulnerabilityInfo` advisory database (covering both pinned tool packages and their active TFM bundled `*.deps.json` runtime dependencies, with isolated temp-directory restore fallback). Wire the validator and its unit test suite (`tests/eng/test_check_dotnet_tools_security.py`) into a blocking Gate 2b step in `.github/workflows/quality.yml` and pin the gate in `CiGovernanceTests`.

</frozen-after-approval>

## Implementation Notes

- Empirical probes on .NET SDK 11.0.100 confirmed that:
  - `<PackageReference>` and `<DotNetCliToolReference>` fail with `error NU1212` for `DotnetTool` packages (`docfx@2.81.0`, `dotnet-stryker@5.1.0`).
  - `<PackageDownload>` silently skips `NuGetAudit` and `dotnet list package --vulnerable` (verified with known-vulnerable `Newtonsoft.Json@12.0.1`).
  - `dotnet tool restore` silently skips `NuGetAudit` (verified with known-vulnerable `metalama.tool@2025.1.17`, GHSA-m6wq-39m7-9xpp).
  - Neither `docfx.nuspec` nor `dotnet-stryker.nuspec` declares `<dependencies>`; runtime libraries are bundled inside `tools/<tfm>/any/*.deps.json`.
- Implemented `eng/check_dotnet_tools_security.py` using Python stdlib only:
  - Offline manifest integrity (`--manifest-only` or as phase 1 of `--audit`): rejects missing/BOM/malformed JSON, duplicate keys, case-insensitive NuGet tool ID collisions, unknown/missing schema fields, non-`1` `version`, non-`true` `isRoot`, empty `tools`, non-exact SemVer 2.0 pins (wildcards/ranges/whitespace), non-`false` `rollForward`, and empty/invalid/duplicate `commands`.
  - Live NuGet v3 `VulnerabilityInfo` audit (`--audit`, default): queries `https://api.nuget.org/v3/index.json` -> `VulnerabilityInfo/6.7.0` pages (validated against all 8,386 live advisories with 0 parse failures), evaluates full NuGet 1..4-part version ranges at `--min-severity low`, audits direct tool packages plus bundled NuGet dependencies from each tool's active TFM `*.deps.json` (restoring into an isolated temporary directory with `DOTNET_CLI_HOME` + `NuGet.Config` `globalPackagesFolder` when not already cached, cleaned up in `finally`), and fails closed on any vulnerability or network/HTTPS/schema/restore error.
- Wired blocking Gate 2b step `'Gate 2b: Local .NET tool manifest security audit'` in `.github/workflows/quality.yml` after `'Restore local .NET tools'` (running `tests/eng/test_check_dotnet_tools_security.py` and live `--audit`).
- Added `QualityWorkflow_PinsBlockingDotnetToolsManifestSecurityAudit` to `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` and re-sealed the CA1707 `identifierInventory` (`3806` -> `3807`, `testInventorySha256: ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`) in `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.

## Plan Change Log

## Review Triage Log

- Live cold-cache verification caught that `dotnet tool restore` consults `~/.dotnet/toolResolverCache` and default `globalPackagesFolder` unless `DOTNET_CLI_HOME` and an isolated `NuGet.Config` (`globalPackagesFolder` + explicit HTTPS source) are provided. Updated `default_restore_tool_manifest` and verified cold-cache isolated restore passes cleanly against `.config/dotnet-tools.json`.
- Self-review hardened `default_fetch_json` with `_HttpsOnlyRedirectHandler` (blocking HTTPS-to-HTTP redirect downgrades before transmission) and `_decompress_bounded_gzip` (streaming 32 MiB cap preventing gzip bombs), wrapped `subprocess.TimeoutExpired`/`OSError` in `default_restore_tool_manifest`, and added an empty package-ID guard for `.deps.json` library keys; added unit tests for all four cases.

## Verification

- Live negative control against `metalama.tool@2025.1.17` exited `1` and reported `MODERATE` advisory `GHSA-m6wq-39m7-9xpp` (`(, 2025.1.18)`).
- Live repo audit (`python3 eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --manifest-only` and `--audit`, plus cold-cache isolated restore) passed: 2 tools (`docfx@2.81.0`, `dotnet-stryker@5.1.0`), 117 active bundled runtime deps, 0 vulnerabilities.
- `python3 -m unittest tests/eng/test_check_dotnet_tools_security.py tests/eng/test_ci_governance.py tests/eng/test_workflow_source_closure.py -v` passed 42/42 tests (20 new, 0 failures, 0 skips).
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*CiGovernanceTests' --filter-class '*AnalyzerPolicyGovernanceTests' --filter-not-trait "Category=GovernanceBuild"` passed 184/184 tests (0 failures, 0 skips), and targeted re-verification of `QualityWorkflow_PinsBlockingDotnetToolsManifestSecurityAudit` and `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed 2/2 after hardening edits.
- `git diff --check`, BOM check, and `bash eng/check-committed-files.sh --staged` passed cleanly.
