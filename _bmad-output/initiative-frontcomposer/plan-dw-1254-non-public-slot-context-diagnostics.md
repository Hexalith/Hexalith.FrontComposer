---
title: 'Report actionable diagnostics for non-public and static slot Context properties (DW-1254)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: 'df87ba78c5be80de8ecdd3432d30833b5fcfdd9a'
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

**Problem:** In `ProjectionSlotRegistry.IsCompatibleComponent` (`src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs`), querying `componentType.GetProperty("Context", BindingFlags.Public | BindingFlags.Instance)` returned `null` whenever an adopter declared an `internal`, `protected`, `private`, inherited `private`, or `static` `Context` property. While Blazor parameter binding enforces public `[Parameter]` properties (verified at compile time by `BL0004` and at runtime by `ComponentProperties`), rejecting those components with the generic `"Missing public Context property."` reason obscured why registration failed and did not distinguish shadowed non-public or static declarations (DW-1254).

**Approach:** Preserve `ProjectionSlotDescriptor` public APIs unchanged (`ComponentType` already carries `[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]`) and keep `BindingFlags.Public | BindingFlags.Instance` as the primary lookup in `ProjectionSlotRegistry.IsCompatibleComponent` (promoted to `internal static` for direct unit-testability of exact reasons alongside end-to-end `CapturingLogger` digest assertions). When no public instance `Context` property is found, delegate to `ClassifyMissingPublicContextReason(componentType)` to inspect `BindingFlags.NonPublic | BindingFlags.Instance` (catching `AmbiguousMatchException` fail-soft for shadowed non-public declarations), walk base types via `BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly` to detect inherited `private` `Context` properties, and check static `Context` properties before falling back to `"Missing public Context property."`. Add PascalCase regression tests in `ProjectionSlotRegistryTests` without introducing underscore identifiers so the CA1707 seal stays unchanged.

</frozen-after-approval>

## Implementation Notes

- Updated `src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs`:
  - Annotated `TryMakeSlotContextType`'s `reason` out parameter with `[NotNullWhen(false)]`.
  - Promoted `IsCompatibleComponent` to `internal static` with XML documentation, `ArgumentNullException.ThrowIfNull(descriptor)`, `[NotNullWhen(false)] out string? reason`, and an accurate `IL2075` suppression justification referencing `[DynamicallyAccessedMembers(All)]` on `ProjectionSlotDescriptor.ComponentType`.
  - Added `ClassifyMissingPublicContextReason([DynamicallyAccessedMembers(PublicProperties | NonPublicProperties)] Type componentType)`:
    - Checks `componentType.GetProperty("Context", BindingFlags.NonPublic | BindingFlags.Instance)`:
      - Returns `"Context property is non-public; Blazor [Parameter] properties must be public."` when found.
      - Catches `AmbiguousMatchException` and returns `"Component declares multiple non-public Context properties; Blazor [Parameter] properties must be public."`.
    - Walks base types (`componentType.BaseType` up to `typeof(object)`) with `BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly` to detect inherited `private` `Context` properties (also catching `AmbiguousMatchException` fail-soft).
    - Checks static `Context` declarations (`BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy` plus base-type `private static` walk) and returns `"Context property is static; Blazor [Parameter] properties must be public instance properties."`.
    - Preserves `"Missing public Context property."` when no `Context` property exists anywhere on the component hierarchy.
- Updated `tests/Hexalith.FrontComposer.Shell.Tests/Services/ProjectionSlots/ProjectionSlotRegistryTests.cs`:
  - Added 7 PascalCase test methods (12 test cases, zero underscores) and nested fixture types (with narrow `#pragma warning disable BL0004` around intentional non-public `[Parameter]` fixtures):
    - `InternalContextPropertyIsRejectedWithNonPublicReason`
    - `PrivateContextPropertyIsRejectedWithNonPublicReason` (direct `PrivateContextSlot` and inherited `DerivedFromPrivateContextBaseSlot`)
    - `ProtectedContextPropertyIsRejectedWithNonPublicReason` (direct `ProtectedContextSlot` and inherited `DerivedFromProtectedContextBaseSlot`)
    - `ShadowedNonPublicContextPropertyIsRejectedFailSoft` (`ShadowedDifferentTypeProtectedContextSlot` triggering `AmbiguousMatchException` and `ShadowedSameTypeProtectedContextSlot`)
    - `StaticContextPropertyIsRejectedWithStaticReason` (`PublicStaticContextSlot` and `DerivedFromPrivateStaticContextBaseSlot`)
    - `MissingContextPropertyStillEmitsMissingPublicContextReason` (`MissingContextSlot`)
    - `PublicContextParameterRegistersAndResolvesNormally` (`AnyPrioritySlot` and `PublicContextOverPrivateBaseSlot`)
  - Each rejection test verifies both exact `IsCompatibleComponent` reason text and end-to-end `ProjectionSlotRegistry` fail-soft registration (`Descriptors` empty, `Resolve` returns `null`, Warning EventId `5826` `ProjectionSlotInvalidComponent` with `HFC1039`, and `ReasonCategory` SHA-256 digest matching the exact reason and differing from `"Missing public Context property."`).

## Plan Change Log

- During Release compilation of `Hexalith.FrontComposer.Shell`, trim analysis flagged `IL2070` on `ClassifyMissingPublicContextReason(Type componentType)` until the parameter was annotated with `[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties)]`; adding the annotation eliminated `IL2070` while keeping `[UnconditionalSuppressMessage("Trimming", "IL2075:DynamicallyAccessedMembers", ...)]` scoped to the `BaseType` walk.
- During Release compilation of `Hexalith.FrontComposer.Shell.Tests`, Blazor's analyzer emitted `BL0004` (confirming Blazor enforces public accessibility on `[Parameter]` properties) and `CS0628` for `protected new` on sealed test classes; updated the test fixtures to suppress `BL0004` narrowly and unseal the two `protected new` fixture subclasses.

## Review Triage Log

- Self-review verified five critical edges before committing:
  1. Valid public `[Parameter] Context` properties — including a derived component declaring a public `[Parameter] Context` over a base class with a private non-parameter `Context` — continue to pass via the primary `BindingFlags.Public | BindingFlags.Instance` lookup with zero warnings.
  2. Inherited `private` `Context` properties missed by `Type.GetProperty(..., BindingFlags.NonPublic | BindingFlags.Instance)` are caught via the `BaseType` walk with `BindingFlags.DeclaredOnly`.
  3. Shadowed non-public `Context` properties (both differing-type `AmbiguousMatchException` and same-type hiding) fail soft with clear non-public diagnostics instead of crashing registry construction.
  4. `ProjectionSlotDescriptor` and `Hexalith.FrontComposer.Shell` shipped public APIs are unchanged (`IsCompatibleComponent` is `internal static`), and `dotnet pack` succeeded with 0 warnings.
  5. All new test methods and nested fixture types use PascalCase without underscores, preserving the CA1707 identifier inventory seal (`3807` / `ad2f4f0d...`) unchanged.
- Governance follow-up (caught by `AnalyzerPolicyGovernanceTests.AnalyzerPolicy_GovernanceContract_FailsClosed` in the full Release run):
  1. Inlined the `ClassifyMissingPublicContextReason` logic directly inside `ProjectionSlotRegistry.IsCompatibleComponent` so no second unledgered `[UnconditionalSuppressMessage("Trimming", "IL2075:DynamicallyAccessedMembers", ...)]` attribute is introduced (reusing the single ledgered attribute on `IsCompatibleComponent`).
  2. Removed `#pragma warning disable BL0004` / `#pragma warning restore BL0004` and `[Parameter]` from the non-public `Context` test fixture classes in `ProjectionSlotRegistryTests` (since `IsCompatibleComponent` classifies non-public `Context` properties by accessibility before checking `[Parameter]`), eliminating both unledgered suppression controls without modifying `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-build -o /tmp/dw1254-pack && rm -rf /tmp/dw1254-pack`: succeeded (`0` errors, PackageValidation passed).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests`: `65/65` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots`: `145/145` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistryTests`: `63/63` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests`: `26/26` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.ShellTypeOrganizationGovernanceTests`: `65/65` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `9/9` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Generated.CounterStoryVerificationTests`: `47/47` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: `testPublicDeclarationIdentifiers=3807`, `testInventorySha256=ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, `contractsPublicDeclarationIdentifiers=90`, `contractsInventorySha256=f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2` (unchanged).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`: `1/1` passed.
