---
title: 'Enforce readable public property validation in ProjectionSlotSelector (DW-1252)'
type: task
ticket: 'DW-1252'
created: '2026-12-14'
status: built
baseline_revision: '18a7c2464aba63377e75e15367d2dc87a5fc8003'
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

**Problem:** Deferred-work item `DW-1252` tracks that `AddSlotOverride` (`ProjectionSlotServiceCollectionExtensions.cs`) relies on `ProjectionSlotSelector.ParseCore` (`src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionSlotSelector.cs`), which verified expression shape (`MemberExpression` on a non-indexed `PropertyInfo` off `lambda.Parameters[0]`) but did not verify that the selected property is readable with a public non-static getter on `TProjection`. As a result, selectors targeting `internal`, `private`, `protected`, explicit-interface-implementation, or public-property-with-restricted-getter members (and custom `PropertyInfo` instances reporting `CanRead == false` or `GetMethod == null`) slipped past `ProjectionSlotSelector.Parse` and `AddSlotOverride` without throwing `HFC1038`.

**Approach:** Enforce `!property.CanRead`, `property.GetMethod is not { IsPublic: true, IsStatic: false }`, and `property.DeclaringType is null || !property.DeclaringType.IsAssignableFrom(parameter.Type)` inside `ProjectionSlotSelector.ParseCore`, throwing the existing `ProjectionSlotSelectorException` with `HFC1038` and its canonical `HelpLink`. Because both `AddSlotOverride` overloads invoke `ProjectionSlotSelector.Parse(field)` before mutating `IServiceCollection`, invalid selectors fail fast with zero side effects across both `net11.0` and `netstandard2.0`. Add focused regression tests in `ProjectionSlotContractsTests` and `ProjectionSlotServiceCollectionExtensionsTests`.

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionSlotSelector.cs`:
  - `ParseCore(LambdaExpression lambda)`: rejects properties where `!property.CanRead`, `property.GetMethod is not { IsPublic: true, IsStatic: false }`, or `property.DeclaringType is null || !property.DeclaringType.IsAssignableFrom(parameter.Type)` with `Invalid(lambda)` (`ProjectionSlotSelectorException`, `HFC1038`, canonical `HelpLink`).
  - Updated XML `<exception>` documentation on both `Parse` overloads and clarified the `Got:` list in `Invalid(LambdaExpression)` to include `non-public or write-only property` while preserving `HFC1038`, `Expected:`, `Fix:`, and `Docs:`.
  - Confirmed `ProjectionSlotServiceCollectionExtensions.AddSlotOverride` (both typed and runtime-`Type` overloads) already calls `ProjectionSlotSelector.Parse(field)` prior to any `IServiceCollection` mutations; `ProjectionSlotRegistry` intentionally remains a descriptor-only registry without reflecting on projection properties (preserving existing unit tests for synthetic field names).
- `tests/Hexalith.FrontComposer.Contracts.Tests/Rendering/ProjectionSlotContractsTests.cs`:
  - `ProjectionSlotSelectorRejectsWriteOnlyProperty`: confirms CLR `Expression.Lambda` blocks real write-only properties and verifies `ParseCore` independently rejects custom `PropertyInfo` instances missing a getter (`GetMethod == null`) or reporting `CanRead == false` for both typed and boxed `object?` overloads.
  - `ProjectionSlotSelectorRejectsPublicPropertyWithNonPublicGetter`: covers `private get`, `internal get`, and `protected get` (typed and boxed).
  - `ProjectionSlotSelectorRejectsNonPublicProperties`: covers `internal`, `private`, and `protected` properties (typed and boxed).
  - `ProjectionSlotSelectorRejectsExplicitInterfaceImplementationOnClass`: covers both cast expressions (`p => ((IExplicitProjectionContract)p).ExplicitCode`) and reflection-built `MemberExpression` targeting the private explicit interface property.
  - `ProjectionSlotSelectorAcceptsPublicReadableGetOnlyInitOnlyInheritedAndInterfaceProperties`: confirms `get`-only, `init`-only, `private set`, inherited public, boxed `object?`, lifted nullable `int?`, and interface public properties continue to succeed.
- `tests/Hexalith.FrontComposer.Shell.Tests/Extensions/ProjectionSlotServiceCollectionExtensionsTests.cs`:
  - `AddSlotOverrideRejectsWriteOnlyAndNonPublicPropertiesBeforeRegisteringServices`: verifies both `AddSlotOverride` overloads fail fast with `ProjectionSlotSelectorException` (`HFC1038` + canonical `HelpLink`) and leave `IServiceCollection` empty for write-only, `private get`, `internal get`, and `internal` properties.
  - `AddSlotOverrideAcceptsInheritedGetOnlyAndInitOnlyPublicProperties`: verifies inherited, `get`-only, and `init`-only public properties register and resolve through `IProjectionSlotRegistry`.

## Review Triage Log

- Low, fixed during test verification: `FcDiagnosticLinks.Prefix` is `internal` to `Hexalith.FrontComposer.Contracts`, so `ProjectionSlotServiceCollectionExtensionsTests` uses the canonical URI literal `"https://hexalith.github.io/FrontComposer/diagnostics/HFC1038"` matching `ProjectionSlotContractsTests`.
- Low, refined during test verification: .NET's `Expression.Lambda` itself throws `ArgumentException("Expression must be readable")` on real CLR write-only `PropertyInfo`; updated the write-only tests to assert both that BCL rejection and `ParseCore`'s defense-in-depth `HFC1038` rejection via delegating `PropertyInfo` wrappers exercising both `GetMethod == null` and `CanRead == false`.
- Hygiene verified: all new test methods use PascalCase without underscores (leaving the CA1707 identifier inventory unchanged at `3761` test / `90` contracts declarations), no `PublicAPI.Shipped.txt` / `.csproj` / `references/` / `.github/` edits, pure CRLF with no UTF-8 BOM, no `Debugger.Launch()`, and clean `eng/check-committed-files.sh --staged`.

## Verification

- Release builds (0 warnings, 0 errors, including `Contracts` on both `netstandard2.0` and `net11.0`):
  - `dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release`
  - `dotnet build tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj --configuration Release`
  - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release`
- Targeted & full `Contracts.Tests`:
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.Tests.dll -class Hexalith.FrontComposer.Contracts.Tests.Rendering.ProjectionSlotContractsTests` — `Total: 9, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.Tests.dll` — `Total: 299, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- `Shell.Tests` slot, registry, Counter, and analyzer governance suites:
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Extensions.ProjectionSlotServiceCollectionExtensionsTests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryGenericArgumentTests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistrySourceEnumerationTests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTypeNameTests` — `Total: 161, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Generated.CounterStoryVerificationTests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcProjectionViewOverrideHostTests` — `Total: 113, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_GovernanceContract_FailsClosed` — `Total: 2, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- CA1707 identifier inventory check: `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` — matched sealed ledger (`testPublicDeclarationIdentifiers: 3761`, `contractsPublicDeclarationIdentifiers: 90`).
