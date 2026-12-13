---
title: 'Use O(1) cached FrozenSet lookup in BadgeCountService.ContainsCatalogType (DW-1019)'
type: fix
ticket: 'DW-1019'
created: '2026-12-13'
status: done
baseline_revision: '3f6488038c95fdd9f5cfd5706a426f83f203682d'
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

**Problem:** `BadgeCountService.ContainsCatalogType(Type resolved)` in `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` performed an O(n) linear scan over `_catalog.ActionQueueTypes` on every SignalR projection-change notification hot path (DW-1019).

**Approach:** Replace the linear scan with a thread-safe, lock-free-fast-path O(1) `FrozenSet<Type>` lookup snapshot without changing any public API or existing error-handling semantics:
1. Audit all `IActionQueueProjectionCatalog` implementations in `src/` and `tests/`: production `ReflectionActionQueueProjectionCatalog` caches a fixed `List<Type>` via `Lazy<IReadOnlyList<Type>>` and test catalogs return fixed arrays/empty lists.
2. Cache an immutable `CatalogLookupSnapshot(IReadOnlyList<Type> Source, int SourceCount, FrozenSet<Type> Lookup)` read via `Volatile.Read(ref _catalogLookup)`. When `ReferenceEquals(cached.Source, types) && cached.SourceCount == count`, perform a zero-allocation, lock-free O(1) `cached.Lookup.Contains(resolved)` lookup.
3. On cold start, dynamic catalog list swap (new `IReadOnlyList<Type>` reference), or count change, rebuild the `FrozenSet<Type>` under a dedicated leaf `Lock _catalogLookupSync` with double-checked locking (invoking `_catalog.ActionQueueTypes` outside the lock so adopter code never runs under internal locks). Filter `null` entries cleanly and reuse `FrozenSet<Type>.Empty` for empty catalogs.
4. Clear `_catalogLookup` in `Dispose()` under `_catalogLookupSync` and guard publication with `!IsDisposed` so circuit teardown immediately releases references without repopulation races.
5. Preserve the exact fail-soft exception contract (`catch (Exception ex) when (ex is not OperationCanceledException)` returns `false` without logging `HFC2112`) and null-list safety (`types is null` returns `false`).
6. Expose `internal int CatalogLookupBuildCount` (via existing `InternalsVisibleTo`) for deterministic cache-reuse and swap-invalidation unit tests.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` (zero public API changes):
  - Added `using System.Collections.Frozen;`, `Lock _catalogLookupSync`, `CatalogLookupSnapshot? _catalogLookup`, `_catalogLookupBuildCount`, and `internal int CatalogLookupBuildCount`.
  - Replaced linear `for` scan in `ContainsCatalogType(Type resolved)` with `Volatile.Read` fast path (`ReferenceEquals` + `SourceCount`) backed by `FrozenSet<Type>.Contains` and double-checked `GetOrBuildCatalogLookup` / `BuildCatalogLookup`.
  - Cleared `_catalogLookup` under `_catalogLookupSync` in `Dispose()`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Badges/BadgeCountServiceTests.cs`:
  - Added private `DynamicCatalog` and `ThrowingCatalog` helpers and 5 PascalCase (no underscores) unit tests:
    - `CatalogLookupCachesFrozenSetAcrossHitsAndMissesForStableCatalog`
    - `CatalogLookupRefreshesWhenDynamicCatalogSwapsListReference`
    - `CatalogLookupHandlesNullListAndNullElementsGracefully`
    - `CatalogLookupFailsSoftWhenCatalogThrowsWithoutLoggingHfc2112`
    - `CatalogLookupConcurrentBurstBuildsOnceForStableCatalog`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-1019` from `status: open` to `status: done 2026-12-13` with concise resolution and verification summary.

## Review Triage Log

- Self-review verified:
  1. Zero public API changes (`CatalogLookupBuildCount` is `internal` with XML doc; `PublicAPI.*.Shipped.txt` untouched).
  2. `_catalog.ActionQueueTypes` is always evaluated outside `_catalogLookupSync`; `_catalogLookupSync` is a leaf lock with no nested lock acquisition and no callback invocation.
  3. Existing `FatalExceptionGuardGovernanceTests` (`ExpectedCatchFilterCount = 101`) and `SecurityLoggingGovernanceTests` baselines pass untouched.
  4. All 5 new test methods use PascalCase without underscores; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests`: `33/33` passed (`0` errors, `0` failed, `0` skipped, `0.632s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceNoChurnTests -class Hexalith.FrontComposer.Shell.Tests.Badges.EventStoreActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.NullActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.ReflectionActionQueueProjectionCatalogTests`: `48/48` passed (`0` errors, `0` failed, `0` skipped, `0.669s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceNoChurnTests -class Hexalith.FrontComposer.Shell.Tests.Badges.EventStoreActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.NullActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.ReflectionActionQueueProjectionCatalogTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.FatalExceptionGuardGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `71/71` passed (`0` errors, `0` failed, `0` skipped, `12.593s`).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
