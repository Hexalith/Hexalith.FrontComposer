---
title: 'Detect unset struct Parent parameter in FcFieldSlotHost (DW-1253)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: 'ab6189b8e4307c15f45e36f34db12077c7d28852'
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

**Problem:** `FcFieldSlotHost<TProjection, TField>.BuildRenderTree` in `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcFieldSlotHost.cs` checked `if (Parent is null || Field is null || RenderContext is null)` to catch missing required parameters and emit `HFC2120_ProjectionSlotHostMissingParameter`. When `TProjection` is a value type (`struct` / `readonly record struct`), omitting the `[EditorRequired]` `Parent` parameter leaves `Parent` at `default(TProjection)`, for which `Parent is null` is always `false`. As a result, an uninitialized struct projection silently bypassed the missing-parameter guard and flowed into `FieldSlotContext<TProjection, TField>`, custom slots, or `RenderDefault` (DW-1253).

**Approach:** Override `ComponentBase.SetParametersAsync(ParameterView parameters)` in `FcFieldSlotHost<TProjection, TField>` (preserving binary and public API compatibility without adding any new public members) to track `_hasParentParameter` whenever `nameof(Parent)` is supplied in `ParameterView` (`rawParent is TProjection`). Preserve `_hasParentParameter` across subsequent partial parameter updates that omit `Parent`, roll it back if `base.SetParametersAsync` throws synchronously, and evaluate `bool parentMissing = Parent is null || !_hasParentParameter` in `BuildRenderTree`, passing `parentMissing` to `FrontComposerWarningLog.FieldSlotMissingParameters`. Add comprehensive PascalCase bUnit tests in `FcFieldSlotHostTests` covering omitted struct `Parent`, explicit `default(TProjection)`, partial parameter updates, recovery on subsequent renders, nullable struct projections, reference-type transitions to `null`, parent-component omission/recovery, and boxed `null` parameter resets.

</frozen-after-approval>

## Implementation Notes

- Updated `src/Hexalith.FrontComposer.Shell/Components/Rendering/FcFieldSlotHost.cs`:
  - Added private `bool _hasParentParameter` field.
  - Overrode `public override Task SetParametersAsync(ParameterView parameters)` with `/// <inheritdoc />`:
    - Inspects `parameters.TryGetValue<object?>(nameof(Parent), out object? rawParent)` and sets `_hasParentParameter = rawParent is TProjection` when `Parent` is present in `parameters`.
    - Leaves `_hasParentParameter` unchanged on partial `ParameterView` updates that do not re-supply `Parent`.
    - Restores `previousHasParentParameter` if `base.SetParametersAsync(parameters)` throws synchronously before completing parameter binding.
  - Updated `BuildRenderTree` to compute `bool parentMissing = Parent is null || !_hasParentParameter`, abort rendering when `parentMissing || Field is null || RenderContext is null`, and pass `parentMissing` to `FrontComposerWarningLog.FieldSlotMissingParameters`.
- Updated `tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/FcFieldSlotHostTests.cs`:
  - Added nested `StructProjection`, `EchoStructPrioritySlot`, `ConditionalStructParentHost`, and `CreateStructSlotRegistry()` helpers.
  - Added 9 PascalCase test methods (no underscores, preserving the CA1707 identifier inventory seal unchanged):
    - `OmittedStructParentLogsHfc2120AndRendersNothing`
    - `ExplicitDefaultStructParentRendersSlotWithoutHfc2120`
    - `ExplicitDefaultStructParentFallsBackToRenderDefaultWithoutHfc2120`
    - `NonDefaultStructParentSurvivesPartialParameterUpdateWithoutRePassingParent`
    - `OmittedStructParentRecoversWhenParentIsSuppliedOnSubsequentRender`
    - `NullableStructParentWithNullLogsHfc2120AndRendersNothing`
    - `ReferenceParentTransitioningToNullLogsHfc2120AndRendersNothing`
    - `ParentComponentOmittingStructParentLogsHfc2120AndRecoversWhenAdded`
    - `ExplicitNullBoxedStructParentLogsHfc2120AndRendersNothing`

## Plan Change Log

- During test verification, confirmed Blazor's `RenderTreeDiffBuilder` omits removed attributes from subsequent `ParameterView` frames without clearing the child component's existing `[Parameter]` property (identical at `SetParametersAsync` time to bUnit partial parameter updates where `Parent` retains its previously supplied valid value). Verified both parent-component omission/recovery (`ParentComponentOmittingStructParentLogsHfc2120AndRecoversWhenAdded`) and explicit boxed `null` reset (`ExplicitNullBoxedStructParentLogsHfc2120AndRendersNothing`).

## Review Triage Log

- Self-review verified five critical edges before committing:
  1. `rawParent is TProjection` evaluates `true` for any boxed value of `TProjection` (including an explicitly passed `default(StructProjection)` and boxed `StructProjection` for `StructProjection?`) and `false` for `null` (including nullable structs and reference types) or mismatched types.
  2. Preserving `_hasParentParameter` when `Parent` is absent from a subsequent `ParameterView` keeps bUnit partial updates (`cut.Render(p => p.Add(x => x.Value, ...))`) and unchanged-parameter re-renders working cleanly.
  3. Rolling back `_hasParentParameter` on a synchronous exception in `base.SetParametersAsync(parameters)` prevents stale parameter-presence state if another parameter fails binding.
  4. Overriding `ComponentBase.SetParametersAsync` introduces zero new public APIs and passed `dotnet pack` PackageValidation against baseline `6.3.0` with 0 warnings.
  5. All new test methods and nested helper types use PascalCase without underscores, preserving the CA1707 identifier inventory seal (`3807` / `ad2f4f0d...`) unchanged.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-build -o /tmp/dw1253-pack`: succeeded (PackageValidation baseline `6.3.0` passed).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests`: `26/26` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTests`: `51/51` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.ShellTypeOrganizationGovernanceTests`: `65/65` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `9/9` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Generated.CounterStoryVerificationTests`: `47/47` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: `testPublicDeclarationIdentifiers=3807`, `testInventorySha256=ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, `contractsPublicDeclarationIdentifiers=90`, `contractsInventorySha256=f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2` (matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` unchanged).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`: `1/1` passed.
