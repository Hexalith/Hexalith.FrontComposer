---
title: 'Resolve MCP runtime types across plugin AssemblyLoadContext instances safely (DW-1307)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '8f9238b103ca772b50ea8adbb2c906566f62efeb'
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

**Problem:** Both `FrontComposerMcpCommandInvoker.ResolveType` (`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpCommandInvoker.cs`) and `FrontComposerMcpProjectionReader.ResolveType` (`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs`) relied on `AppDomain.CurrentDomain.GetAssemblies()` as their only ambient fallback after `Type.GetType` and `options.Value.ManifestAssemblies`. That pattern had a blind spot for assemblies loaded in custom or collectible plugin `AssemblyLoadContext`s, could fail when encountering concurrently unloading contexts, and — in the command-invocation path — calling `System.ComponentModel.DataAnnotations.Validator.TryValidateObject` pinned collectible command types inside static BCL `ValidationAttributeStore._typeStoreItems`, preventing collectible contexts from unloading (DW-1307).

**Approach:** Introduce an internal, stateless helper `McpRuntimeTypeResolver` (`src/Hexalith.FrontComposer.Mcp/Invocation/McpRuntimeTypeResolver.cs`) that preserves the exact resolution precedence (`Type.GetType` → `options.Value.ManifestAssemblies` → `AppDomain.CurrentDomain.GetAssemblies()` → `AssemblyLoadContext.All`), deduplicates probed assemblies with a call-scoped `HashSet<Assembly>`, recovers safely from transient unloading/load exceptions (`InvalidOperationException`, `FileLoadException`, `BadImageFormatException`, `FileNotFoundException`, and malformed-name `ArgumentException`), and retains zero references beyond the call. Wire both `FrontComposerMcpCommandInvoker` and `FrontComposerMcpProjectionReader` through `McpRuntimeTypeResolver.ResolveOrThrow`, keep collectible command DataAnnotations validation off static `ValidationAttributeStore` caches when `command.GetType().Assembly.IsCollectible` is true, preserve all fail-closed contracts (`UnsupportedSchema` on unresolved types, zero new MCP tools, zero public API changes), and add focused regression tests proving discovery, precedence, deduplication, fault tolerance, and full collectible `AssemblyLoadContext` unloadability.

</frozen-after-approval>

## Implementation Notes

- Added `src/Hexalith.FrontComposer.Mcp/Invocation/McpRuntimeTypeResolver.cs`:
  - `internal static class McpRuntimeTypeResolver` with `ResolveOrThrow` and `TryResolve` (plus an internal provider-injected `TryResolve` overload for deterministic blind-spot, precedence, deduplication, and unloading-fault tests).
  - Enforces precedence: `Type.GetType(typeName, throwOnError: false, ignoreCase: false)` → `manifestAssemblies` → `AppDomain.CurrentDomain.GetAssemblies()` → `AssemblyLoadContext.All` (`alc.Assemblies`).
  - Uses a call-local `HashSet<Assembly> visited` so each `Assembly` instance is probed at most once and no `Assembly` or `AssemblyLoadContext` strong reference escapes the call.
  - Guards provider invocation, enumerator creation, `MoveNext`, `Current`, `loadContext.Assemblies`, and `assembly.GetType` against transient unloading/load failures (`InvalidOperationException`, `FileLoadException`, `BadImageFormatException`, plus `FileNotFoundException`/`ArgumentException` on type-name resolution) so one unloading or corrupt plugin context cannot poison resolution of healthy contexts.
  - Fails closed with `FrontComposerMcpException(FrontComposerMcpFailureCategory.UnsupportedSchema)` for null, whitespace, malformed, or unresolved type names.
- Updated `src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpCommandInvoker.cs`:
  - Delegated `ResolveType` to `McpRuntimeTypeResolver.ResolveOrThrow(typeName, options.Value.ManifestAssemblies)`.
  - Added `TryValidateCollectibleCommand` for `command.GetType().Assembly.IsCollectible` so DataAnnotations (`[Required]`, other `ValidationAttribute`s, type-level attributes, and `IValidatableObject`) are enforced without calling `Validator.TryValidateObject` (which caches `Type` metadata in static `ValidationAttributeStore._typeStoreItems` and permanently pins collectible `AssemblyLoadContext`s in .NET 11). Non-collectible commands continue using `Validator.TryValidateObject` unchanged.
- Updated `src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs`:
  - Delegated `ResolveType` to `McpRuntimeTypeResolver.ResolveOrThrow(typeName, options.Value.ManifestAssemblies)`, eliminating the duplicated `AppDomain.CurrentDomain.GetAssemblies()` loop.
- Added `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/ProbeTrackingAssembly.cs` and `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/McpRuntimeTypeResolverTests.cs` (single type per `.cs` file, PascalCase test names with no underscores):
  - Verified direct resolution in a custom collectible `AssemblyLoadContext` (compiled via Roslyn into a `MemoryStream` and loaded via `LoadFromStream`, omitted from `ManifestAssemblies`) plus clean unload (`WeakReference.IsAlive == false`).
  - Verified `AssemblyLoadContext.All` fallback resolves plugin types even when `AppDomain.CurrentDomain.GetAssemblies()` omits them.
  - Verified end-to-end `FrontComposerMcpCommandInvoker.InvokeAsync` (both valid dispatch with server-side identity injection and DataAnnotations `[Range]` validation failure) and `FrontComposerMcpProjectionReader.ReadAsync` against collectible plugin types, with full ALC unloadability after every test.
  - Verified `ManifestAssemblies` precedence over ambient `AppDomain` and `AssemblyLoadContext.All` assemblies defining the same type name, assembly deduplication (`ProbeCount == 1`), fault tolerance for `InvalidOperationException` / `FileLoadException` / `BadImageFormatException` and already-unloading ALCs, and fail-closed `UnsupportedSchema` for missing/invalid type names.

## Plan Change Log

- During verification of `InvokeAsyncResolvesAndDispatchesCommandFromCollectibleAssemblyLoadContextAndAllowsUnloadAsync`, the unload check caught a real .NET 11 BCL pinning behavior: `System.ComponentModel.DataAnnotations.Validator.TryValidateObject` caches `Type` metadata in static `ValidationAttributeStore._typeStoreItems`, preventing collectible plugin command ALCs from unloading. Added `TryValidateCollectibleCommand` in `FrontComposerMcpCommandInvoker` for collectible assemblies (`command.GetType().Assembly.IsCollectible`) and added a dedicated DataAnnotations validation + unload regression test (`InvokeAsyncValidatesDataAnnotationsOnCollectibleCommandAndAllowsUnloadAsync`).

## Review Triage Log

- Self-review verified:
  1. Audited every `GetAssemblies`, `AssemblyLoadContext`, and `GetType` site in `src/Hexalith.FrontComposer.Mcp/`: only `FrontComposerMcpCommandInvoker.ResolveType` and `FrontComposerMcpProjectionReader.ResolveType` used `AppDomain.CurrentDomain.GetAssemblies()`; both now route through `McpRuntimeTypeResolver.ResolveOrThrow`.
  2. Continuity/safety scope preserved: zero new MCP tools, zero public API changes, zero changes to `docs/validation/api-summary-baseline.txt`, and all fail-closed security gates (`IFrontComposerMcpTenantToolGate`, `IFrontComposerMcpResourceVisibilityGate`, server-side identity injection, `UnsupportedSchema` failure category) remain intact.
  3. Every new `.cs` file contains a single type, has XML documentation on internal/public members, has no copyright header, uses CRLF without BOM, and passes Release build with `TreatWarningsAsErrors=true`.
  4. All new test methods use PascalCase with no underscores, keeping the CA1707 identifier inventory seal (`3807` / `ad2f4f0d...`) unchanged.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Mcp/Hexalith.FrontComposer.Mcp.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Mcp.Tests -class Hexalith.FrontComposer.Mcp.Tests.Invocation.McpRuntimeTypeResolverTests`: `17/17` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Mcp.Tests`: `1230/1230` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: `testPublicDeclarationIdentifiers=3807`, `testInventorySha256=ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, `contractsPublicDeclarationIdentifiers=90`, `contractsInventorySha256=f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2` (matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` unchanged).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`: `1/1` passed.
