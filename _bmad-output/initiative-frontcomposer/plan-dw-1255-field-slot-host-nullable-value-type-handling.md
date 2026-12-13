---
title: 'Clarify and harden Nullable<T> and non-nullable value-type Value handling in FcFieldSlotHost (DW-1255)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: 'b26e732cc2454387be32a96aa3d8cb3ca4ac2fcf'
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

**Problem:** `FcFieldSlotHost<TProjection, TField>` in `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcFieldSlotHost.cs` declares `[Parameter] public TField? Value { get; set; }` on an unconstrained `TField` type parameter and forwards `Value` into `FieldSlotContext<TProjection, TField>`. Because unconstrained `TField?` does not turn non-nullable value types into `Nullable<TField>`, the runtime semantics for explicit `null` `ParameterView` values on non-nullable value-type `TField` (such as `int`, `DateTime`, `decimal`, or custom structs), the distinct `null` vs `default(T)` transitions for `Nullable<T>` (`int?`, `DateTimeOffset?`), and `Nullable<T>` vs `T` slot descriptor mismatches were neither explicitly enforced in `SetParametersAsync`, documented in XML comments, nor covered by unit tests (DW-1255).

**Approach:** Empirically verify .NET 11 Blazor `ParameterView.SetParameterProperties` behavior for non-nullable value types and `Nullable<T>`, then harden `FcFieldSlotHost<TProjection, TField>.SetParametersAsync` without breaking any public APIs (`dotnet pack` baseline `6.3.0`) or DW-1253 `Parent` checks: deterministically reset `Value = default!` when an explicit `null` is supplied for a non-nullable value-type `TField` (rolling back `Value` alongside `_hasParentParameter` if `base.SetParametersAsync` throws synchronously), preserve exact `null` (`HasValue == false`) vs `default(T)` (`HasValue == true`) semantics for `Nullable<T>` and partial parameter updates omitting `Value`, document the exact contract in `FcFieldSlotHost.Value` XML docs, and add comprehensive PascalCase bUnit tests in `FcFieldSlotHostTests`.

</frozen-after-approval>

## Implementation Notes

- Investigated .NET 11.0.0 `Microsoft.AspNetCore.Components.ParameterView.SetParameterProperties` empirically via `dotnet fsi` against `Microsoft.AspNetCore.Components.dll`:
  - Non-nullable value types (`int`, `DateTime`) receiving `null` in `ParameterView` do not throw; Blazor assigns `default(T)` (`0`, `0001-01-01T00:00:00`).
  - `Nullable<int>` receiving `null` yields `HasValue == false`; receiving `0` yields `HasValue == true, Value == 0`.
  - `SourceTools` (`RazorEmitter.RenderSlotField<TField>`) already infers `TField = int?` for nullable value-type properties and `TField = int` for non-nullable value-type properties, setting `FieldDescriptor.IsNullable` accordingly.
- Updated `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcFieldSlotHost.cs`:
  - Added `private static readonly bool IsNonNullableValueField = typeof(TField).IsValueType && Nullable.GetUnderlyingType(typeof(TField)) is null;` (JIT-folded per generic instantiation; zero overhead for reference types and `Nullable<T>`).
  - Documented exact `TField?`, `Nullable<T>`, non-nullable value-type explicit-`null` reset, partial-update preservation, and `HFC1039` `typeof(TField)` mismatch semantics in `FcFieldSlotHost<TProjection, TField>.Value` XML remarks.
  - Updated `SetParametersAsync(ParameterView parameters)` to detect explicit `null` `Value` for non-nullable value-type `TField`, deterministically reset `Value = default!` around `base.SetParametersAsync(parameters)`, preserve `Value` across partial parameter updates that omit `Value`, and roll back both `_hasParentParameter` and `Value` if `base.SetParametersAsync` throws synchronously.
- Updated `tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/FcFieldSlotHostTests.cs`:
  - Added nested PascalCase helpers `NullableFieldProjection`, `ValueFieldAmount`, `BoxedValueFieldSlotHost<TField>`, `EchoNullablePrioritySlot`, `EchoNonNullableForNullableProjectionSlot`, `EchoNullableForSlotProjectionSlot`, and `NewNullableField`.
  - Added 11 PascalCase test methods (no underscores, keeping the CA1707 identifier inventory seal unchanged):
    - `NullableValueTypeFieldPreservesNullDefaultAndNonDefaultValuesInCustomSlot`
    - `NullableValueTypeFieldPreservesNullDefaultAndNonDefaultValuesInRenderDefault`
    - `NullableDateTimeOffsetFieldDistinguishesNullAndDefaultTimestamp`
    - `NonNullableValueTypeFieldWithExplicitNullInitialParameterCoercesToDefaultWithoutThrowing`
    - `NonNullableValueTypeFieldTransitionFromNonDefaultToExplicitNullResetsToDefault`
    - `NonNullableCustomStructFieldTransitionToExplicitNullResetsToDefault`
    - `NonNullableValueTypeFieldWithDefaultZeroRendersNormally`
    - `NonNullableValueTypeFieldPreservesExistingValueOnPartialParameterUpdate`
    - `NullableFieldHostWithNonNullableSlotDescriptorLogsHfc1039AndFallsBackToRenderDefault`
    - `NonNullableFieldHostWithNullableSlotDescriptorLogsHfc1039AndFallsBackToRenderDefault`
    - `ExplicitNullValueRollbackPreservesPreviousValueWhenAnotherParameterFailsBinding`

## Plan Change Log

- Confirmed empirically on .NET 11.0.0 that `ParameterView.SetParameterProperties` coerces explicit `null` to `default(T)` for non-nullable value types without throwing; kept explicit deterministic reset and rollback in `SetParametersAsync` so `FcFieldSlotHost` enforces the contract independently of renderer internals and stays aligned with DW-1253's rollback discipline.
- Avoided adding new `ILogger` event IDs because `Value` is optional (non-`[EditorRequired]`), no `HFCxxxx` diagnostic exists for null `Value`, and both `FrontComposerWarningLog` and `FrontComposerDiagnosticLog` have frozen governance inventories.

## Review Triage Log

- Self-review checked five edge cases before committing:
  1. `IsNonNullableValueField` is `false` for `Nullable<T>` (because `Nullable.GetUnderlyingType(typeof(TField))` is non-null) and for reference types, so `null` vs `default(T)` transitions (`42 -> null -> 0`) flow verbatim without interference.
  2. Partial parameter updates omitting `Value` leave `resetNonNullableValueToDefault == false` and retain the previous `Value`.
  3. Synchronous parameter-binding failures (e.g., mismatched `Field` type) restore both `_hasParentParameter` and `Value` before rethrowing, verified directly by `ExplicitNullValueRollbackPreservesPreviousValueWhenAnotherParameterFailsBinding`.
  4. `Nullable<int>` vs `int` slot descriptor mismatches fail soft in both directions with `HFC1039` (`FieldSlotTypeMismatch`) and fall back to `RenderDefault`.
  5. Zero public API additions or breaking changes (`dotnet pack` PackageValidation against baseline `6.3.0` passed with 0 warnings) and zero CA1707 inventory drift (`3807` / `ad2f4f0d...`).

## Verification

- `dotnet build src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-build -o /tmp/dw1255-pack`: succeeded (PackageValidation baseline `6.3.0` passed).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests`: `37/37` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTests`: `63/63` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.ShellTypeOrganizationGovernanceTests`: `65/65` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `9/9` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Generated.CounterStoryVerificationTests`: `53/53` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: `testPublicDeclarationIdentifiers=3807`, `testInventorySha256=ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, `contractsPublicDeclarationIdentifiers=90`, `contractsInventorySha256=f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2` (matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` unchanged).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`: `1/1` passed.
