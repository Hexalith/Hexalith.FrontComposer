---
title: 'Harden tenant segment Unicode validation against invisible and surrogate characters (DW-913)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: 'c0f9f609a7d811e0986f3ac5bb997f16739d922e'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerReturnUrl.cs', 'src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerDiagnosticLog.cs']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-913 in the active deferred-work ledger.

`FrontComposerTenantContextAccessor.IsValidSegment` currently only rejects `':'` and `char.IsControl(ch)` (C0/C1 control characters). Invisible Unicode format (`Cf`) characters (such as `U+200B`, `U+200E`/`U+200F`, BiDi overrides/isolates, `U+FEFF`, soft hyphen, and astral `Cf` tags such as `U+E0001`), line/paragraph separators (`U+2028`/`U+2029`), and unpaired UTF-16 surrogates pass validation and can bypass the synthetic identifier denylist (for example `"demo\u200B"`). Harden `IsValidSegment` to walk UTF-16 code points using the same pattern as `FrontComposerReturnUrl` and `FrontComposerDiagnosticLog`, rejecting those classes while keeping valid international Unicode letters/digits and valid non-`Cf` supplementary characters accepted.

## Boundaries & Constraints

Preserve the public API, caller compatibility, UTF-16 length caps (`MaxTenantLength = 64`, `MaxUserLength = 1024`), and existing repository checks. Do not enforce ASCII-only restrictions or NFKC homoglyph folding (non-breaking scope). Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs` — `IsValidSegment` enforces segment hygiene for `tenant`, `user`, and `requestedTenant` before tenant-mismatch and synthetic-identifier checks.
- `src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerReturnUrl.cs` — reference code-point-aware UTF-16 surrogate and `UnicodeCategory.Format` check.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerDiagnosticLog.cs` — reference `UnicodeCategory.Format`, `LineSeparator`, and `ParagraphSeparator` check.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Tenancy/TenantContextValidationMatrixTests.cs` — unit test matrix for tenant/user segment validation, diagnostics, and synthetic-context rejection.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs` — update `IsValidSegment` to walk UTF-16 code points and reject `':'`, `char.IsControl`, unpaired surrogates, `UnicodeCategory.Format` (BMP and astral), `UnicodeCategory.LineSeparator`, and `UnicodeCategory.ParagraphSeparator` while accepting valid Unicode and non-`Cf` surrogate pairs.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Tenancy/TenantContextValidationMatrixTests.cs` — add focused regression tests for zero-width/BiDi/BOM/soft-hyphen/astral-`Cf`/line-and-paragraph-separator/unpaired-surrogate rejection, synthetic-bypass rejection (`"demo\u200B"`), and valid Unicode acceptance (accented Latin, CJK, valid non-`Cf` supplementary pairs).
- WHEN a tenant, user, or requested-tenant segment contains a `Cf`, line/paragraph separator, or unpaired UTF-16 surrogate character, `TryGetContext` shall fail closed with `TenantContextFailureCategory.MalformedSegment` (`HFC2016`), while valid non-ASCII Unicode and non-`Cf` surrogate pairs remain accepted.

## Implementation Notes

Leave Git staging, CA1707 seal refresh, ledger closure, and commit to the coordinator. Modify only the product, test, and plan files owned by this item.

## Plan Change Log

## Review Triage Log

Self-review confirmed:
- Empty/whitespace handling remains unchanged in `HasValue` (`TenantMissing`/`UserMissing`), while standalone invisible `Cf` inputs (e.g., `"\u200B"`) fail closed in `IsValidSegment` as `MalformedSegment`.
- Trailing high surrogates at string end (`i + 1 >= value.Length`), embedded lone high surrogates, stray low surrogates, and reversed surrogate pairs all fail safely without out-of-bounds indexing; lone surrogates are synthesized inside tests from case labels to avoid invalid UTF-16 in TRX/xUnit serialization.
- Valid surrogate pairs are classified via `CharUnicodeInfo.GetUnicodeCategory(value, i)` and advance `i++` past the low surrogate, rejecting astral `Cf` (`U+E0001`) while accepting non-`Cf` supplementary letters/symbols (`U+20000`, `U+1D400`, `U+1F680`) and international BMP Unicode.
- All modified files keep UTF-8 (no BOM), CRLF line endings, Allman braces, 4-space indentation, and zero compiler/analyzer warnings in Release (`TreatWarningsAsErrors=true`, `AnalysisMode=Recommended`).

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release` — succeeded (0 warnings, 0 errors).
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class "*Tenant*"` — Total: 61, Passed: 60, Failed: 0, Errors: 0, Skipped: 1 (`LiveTwoTenantProductionAdapterTests` requires live EventStore config).
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class "Hexalith.FrontComposer.Shell.Tests.Infrastructure.Tenancy.TenantContextValidationMatrixTests" -verbose` — Total: 50, Passed: 50, Failed: 0, Errors: 0, Skipped: 0.
