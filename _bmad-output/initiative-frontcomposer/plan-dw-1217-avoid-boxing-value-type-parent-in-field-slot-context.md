---
title: 'Avoid boxing value-type parent projections in FieldSlotContext (DW-1217)'
type: fix
ticket: 'DW-1217'
created: '2026-12-13'
status: built
baseline_revision: '8c61ebee697462568e29faab56525bf3d7ee618f'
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

**Problem:** `FieldSlotContext<TProjection, TField>` validated its unconstrained generic `TProjection parent` parameter via `ArgumentNullException.ThrowIfNull(parent)`. Because `ThrowIfNull` takes `object?`, C# emitted an escaping `box !TProjection` passed into `ArgumentNullException.ThrowIfNull(object, string)`, boxing value-type projections on every cell render (DW-1217).

**Approach:** Eliminate value-type boxing without relaxing null-class rejection or changing any public API:
1. Replace `ArgumentNullException.ThrowIfNull(parent);` in `src/Hexalith.FrontComposer.Contracts.UI/Rendering/FieldSlotContext.cs` with `if (parent is null) { throw new ArgumentNullException(nameof(parent)); }`. For an unconstrained generic `TProjection`, Roslyn compiles `parent is null` to `box !TProjection` consumed directly by a null branch (Release) or `ldnull; ceq` (Debug), which RyuJIT folds with zero heap allocation for non-nullable structs and non-null `Nullable<T>`, while preserving exact `ArgumentNullException("parent")` behavior for null reference types and null `Nullable<T>`, with zero analyzer warnings (`CA1510` does not trigger on unconstrained generic parameters) and zero warning suppressions.
2. Keep null-class rejection intact (matching `ProjectionSlotContractsTests.FieldSlotContext_NullRequiredArguments_Throws` and the placeholder-path render contract recorded on DW-1217) and leave `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt` untouched.
3. Add deterministic behavioral and IL-level regression tests in `tests/Hexalith.FrontComposer.Contracts.UI.Tests/Rendering/ProjectionSlotContractsTests.cs` covering `default(TValue)` and non-default struct projections (including a struct with a reference field), `Nullable<TValue>` null rejection (`ParamName == "parent"`) and non-null acceptance, class null `ParamName` checks, and constructor IL verification proving `box !TProjection` never escapes into a method call.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Contracts.UI/Rendering/FieldSlotContext.cs` (zero public API changes; `PublicAPI.Shipped.txt` untouched):
  - Replaced `ArgumentNullException.ThrowIfNull(parent);` with a non-escaping `if (parent is null) { throw new ArgumentNullException(nameof(parent)); }` check and an inline comment explaining why `ThrowIfNull(object?)` must not be used on unconstrained `TProjection`.
- `tests/Hexalith.FrontComposer.Contracts.UI.Tests/Rendering/ProjectionSlotContractsTests.cs`:
  - Preserved `FieldSlotContext_SuppliedInputs_ExposesThem` (expanded to assert all context properties) and `FieldSlotContext_NullRequiredArguments_Throws` (added `ParamName` assertions for `"parent"`, `"field"`, and `"renderContext"`).
  - Added 3 focused regression tests:
    - `FieldSlotContext_ValueTypeParent_ExposesDefaultAndNonDefaultValues` (`default(ValueProjection)`, non-default `ValueProjection(42)`, and `default(ValueProjectionWithReference)`).
    - `FieldSlotContext_NullableValueTypeParent_AcceptsValueAndRejectsNull` (`null` throws `ArgumentNullException("parent")`; `default(ValueProjection)` and `new ValueProjection(42)` wrapped in `ValueProjection?` succeed).
    - `FieldSlotContext_ConstructorIl_ChecksParentNullWithoutEscapingBox` (decodes `FieldSlotContext<,>..ctor` IL and verifies the single `box !TProjection` instruction is immediately consumed by a JIT-elided null branch in Release or `ldnull; ceq/cgt.un` in Debug, preventing regressions back to `ThrowIfNull(object?)`).

## Review Triage Log

- Self-review verified:
  1. Release IL (`box !TProjection; brtrue.s`) and Debug IL (`box !TProjection; ldnull; ceq`) both consume `box !TProjection` directly without passing a boxed reference to `ArgumentNullException.ThrowIfNull(object, string)` or any method call, eliminating heap boxing for value-type projections and non-null `Nullable<T>` projections.
  2. Exact `ArgumentNullException` with `ParamName == "parent"` is preserved for null reference-type parents and null `Nullable<T>` parents; `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt` is untouched.
  3. Zero `#pragma warning disable` or `[SuppressMessage]` directives added; builds cleanly under `AnalysisMode=Recommended` + `TreatWarningsAsErrors=true` with 0 warnings and 0 errors, and `AnalyzerPolicy_GovernanceContract_FailsClosed` passes.
  4. All modified/created files use UTF-8 without BOM, CRLF line endings, file-scoped namespaces, Allman braces on added code, 4-space indentation, and Shouldly assertions with `Subject_Scenario_Expectation` test names.
  5. Note for coordinator: 3 new underscore-named public test methods (`Subject_Scenario_Expectation`) were added to `ProjectionSlotContractsTests.cs`; re-seal `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` after staging in the coordinating commit.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.UI.Tests`: `13/13` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet build tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj --configuration Debug` + `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Contracts.UI.Tests/bin/Debug/net11.0/Hexalith.FrontComposer.Contracts.UI.Tests`: `0 Warning(s), 0 Error(s)`, `13/13` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_GovernanceContract_FailsClosed`: `1/1` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests`: `37/37` passed (`0` errors, `0` failed, `0` skipped).
