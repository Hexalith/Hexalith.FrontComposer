---
title: 'Add bounded AssemblyLoad-invalidated negative-lookup cache to ProjectionTypeResolver (DW-1167)'
type: task
ticket: 'DW-1167'
created: '2026-12-14'
status: built
baseline_revision: '1242ccb5da340414c6497d77db697c05a8e58c08'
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

**Problem:** `ProjectionTypeResolver.Resolve` (`src/Hexalith.FrontComposer.Shell/State/CommandPalette/ProjectionTypeResolver.cs`) cached only positive `Type` resolutions and re-ran `Type.GetType` plus a full `AppDomain.CurrentDomain.GetAssemblies()` scan on every lookup for an unresolved projection or command type name across hot paths (`CommandPaletteEffects`, `FrontComposerNavigation`, `FcHomeDirectory`). A prior 2026-11-27 skip noted that naive negative caching could hide projection types loaded later (plugins, lazy-loaded, or hot-reloaded adopter assemblies).

**Approach:** Add a bounded, thread-safe, `AppDomain.CurrentDomain.AssemblyLoad`-invalidated negative-lookup cache without changing any public API or diagnostic suppression baseline:
1. Extract the cache state machine into an `internal sealed class ProjectionTypeLookupCache` (single type per file) holding a lock-free `ConcurrentDictionary<string, Type>` for permanent positive hits and a `Lock`-synchronized bounded `HashSet<string>` + `Queue<string>` (O(1) FIFO eviction, max 512 entries) scoped to a monotonic 64-bit `_assemblyLoadGeneration`.
2. Subscribe to `AppDomain.CurrentDomain.AssemblyLoad` in `ProjectionTypeResolver`'s static initializer with a strictly lock-free `Interlocked.Increment` generation bump (`NotifyAssemblyLoaded()`) so `AssemblyLoad` callbacks can never deadlock on loader locks while invalidating all cached misses immediately.
3. Guard against mid-scan load races: record `scanGeneration` before running `ResolveCore`, and only cache a miss if `_assemblyLoadGeneration` still equals `scanGeneration` under `_negativeCacheSync` (preventing stale generation-N misses from polluting generation N+1 or rolling back `_negativeCacheGeneration`).
4. Add deterministic unit tests for `ProjectionTypeLookupCache` (positive caching, negative hit short-circuiting, generation invalidation, mid-scan race safety, FIFO upper-bound enforcement, concurrency) plus an end-to-end static `ProjectionTypeResolver` test emitting and loading a real `PersistedAssemblyBuilder` assembly to prove real `AppDomain.CurrentDomain.AssemblyLoad` invalidation.

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.Shell/State/CommandPalette/ProjectionTypeLookupCache.cs`:
  - `internal sealed class ProjectionTypeLookupCache` encapsulating positive (`ConcurrentDictionary<string, Type>`) and generation-scoped bounded negative (`HashSet<string>` + `Queue<string>` under `Lock`) caching with monotonic `_negativeCacheGeneration <= _assemblyLoadGeneration`.
  - `NotifyAssemblyLoaded()` performs a lock-free `Interlocked.Increment(ref _assemblyLoadGeneration)`.
  - `TryGetCachedMiss` clears stale negative entries lazily when `_negativeCacheGeneration < latestGeneration` and never rolls `_negativeCacheGeneration` backward.
  - `RecordMiss` aborts if `_assemblyLoadGeneration != scanGeneration` or if the type was already positively cached, and evicts oldest entries FIFO when `_negativeCache.Count >= _maxNegativeEntries`.
- `src/Hexalith.FrontComposer.Shell/State/CommandPalette/ProjectionTypeResolver.cs`:
  - Added `internal const int MaxNegativeCacheEntries = 512`, `internal static long AssemblyLoadGeneration`, `internal static int NegativeCacheCount`, and `internal static void NotifyAssemblyLoaded()`.
  - Wired `static ProjectionTypeResolver()` to subscribe to `AppDomain.CurrentDomain.AssemblyLoad` and delegate `Resolve(string? typeName)` to `_cache.Resolve(typeName)`.
  - Preserved `ResolveCore(string typeName)` and its existing `IL2057` / `IL2026` `[UnconditionalSuppressMessage]` attributes unchanged (zero ledger or public API changes).
- `tests/Hexalith.FrontComposer.Shell.Tests/State/CommandPalette/ProjectionTypeResolverTests.cs`:
  - Added 10 test methods (13 test cases including theory rows), all PascalCase without underscores (CA1707 seal unchanged):
    - `ConstructorRejectsInvalidArguments`
    - `ResolveNullOrWhitespaceReturnsNullWithoutScanning` (4 theory cases)
    - `ResolvePositiveHitCachesResultWithoutRescanning`
    - `ResolveRepeatedMissHitsNegativeCacheWithoutRescanning`
    - `NotifyAssemblyLoadedInvalidatesNegativeCacheAndResolvesNewlyAvailableType`
    - `AssemblyLoadDuringActiveScanDoesNotCacheStaleMiss`
    - `NegativeCacheEnforcesUpperBoundWithFifoEviction`
    - `NegativeCacheRemainsBoundedUnderHighCardinalityMissBurst`
    - `ConcurrentLookupsAndAssemblyLoadNotificationsRemainThreadSafeAndBounded`
    - `StaticResolverResolvesKnownTypeAndInvalidatesMissOnRealAssemblyLoad` (emits a real PE assembly with `PersistedAssemblyBuilder`, loads it via `Assembly.Load`, verifies `AppDomain.CurrentDomain.AssemblyLoad` advances `AssemblyLoadGeneration`, and resolves the previously missed type).
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-1167` from `status: open` to `status: done 2026-12-14` with concise `resolution:` while preserving the historical `decision:` line.

## Review Triage Log

- Medium, caught and prevented during design review: a preempted thread holding an older `scanGeneration` could have rolled back `_negativeCacheGeneration` or cleared a newer generation's cache if `TryGetCachedMiss` compared `_negativeCacheGeneration != scanGeneration`. Fixed by reading `latestGeneration = Volatile.Read(ref _assemblyLoadGeneration)` inside `_negativeCacheSync` and advancing monotonically only when `_negativeCacheGeneration < latestGeneration`, returning `out long scanGeneration` from the same critical section.
- Low, caught during initial Release build: three test lambdas used parameter `_` with `_ = Interlocked.Increment(...)` (assigning `int` to the `string` parameter). Changed to `Interlocked.Increment(ref scanCount);` and rebuilt cleanly (`0 Warning(s)`, `0 Error(s)`).
- Hygiene verified: all 5 DW-1167 files use pure CRLF line endings with no UTF-8 BOM, zero `Debugger.Launch()`, zero public API or diagnostic suppression changes, CA1707 identifier inventory unchanged (`3767` / `e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`), unrelated working-tree edits left unstaged/untouched, and `bash eng/check-committed-files.sh --staged` passed.

## Verification

- Release build: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-restore` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Isolated stress run (5x consecutive): `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.ProjectionTypeResolverTests` — `13/13` passed on all 5 runs (`65/65`, `0` errors, `0` failed, `0` skipped).
- Resolver + callers + reflection catalog suite: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.ProjectionTypeResolverTests -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.CommandPaletteEffectsTests -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.CommandPaletteEffectsScopeTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerNavigationTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerNavigationCapabilityBadgeTests -class Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerNavigationNavEntryTests -class Hexalith.FrontComposer.Shell.Tests.Components.Home.FcHomeDirectoryTests -class Hexalith.FrontComposer.Shell.Tests.Badges.ReflectionActionQueueProjectionCatalogTests` — `Total: 214, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0` (`2.940s`).
- Governance tests (after staging new test file): `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests -notrait Category=GovernanceBuild` — `Total: 62, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0` (`26.127s`).
- CA1707 inventory check: `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` — matched sealed values (`testPublicDeclarationIdentifiers: 3767`, `testInventorySha256: e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
