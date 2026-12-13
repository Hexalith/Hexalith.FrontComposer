---
title: 'Bound _unresolvedTypes tracking cache in BadgeCountService (DW-1010)'
type: fix
ticket: 'DW-1010'
created: '2026-12-13'
status: done
baseline_revision: '63507b32bc767ae0700f853c079f089558cc58f5'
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

**Problem:** `_unresolvedTypes` (`ConcurrentDictionary<string, byte>`) in `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` grows without bound when distinct unresolvable `projectionTypeName` strings are delivered to `OnProjectionChanged` / `LogUnresolvedOnce`, allowing unbounded per-circuit memory growth and `HFC2113` log flooding (DW-1010).

**Approach:** Replace the unbounded `ConcurrentDictionary<string, byte>` with a finite-capacity `HashSet<string>(StringComparer.Ordinal)` synchronized under the existing `_unresolvedSync` lock (upgraded to `Lock`), capped at `internal const int MaxUnresolvedTypes = 256`, without changing any public API signature, diagnostic ID, or `ContainsCatalogType`:
1. Track distinct unresolved projection type names up to `MaxUnresolvedTypes`, emitting `HFC2113` (`BadgeProjectionTypeUnresolved`) exactly once per distinct name and suppressing repeats without allocating or growing.
2. Once saturated (`_unresolvedTypes.Count >= MaxUnresolvedTypes`), short-circuit under `_unresolvedSync` so additional distinct names neither grow memory nor emit additional `HFC2113` log entries.
3. Guard against post-disposal tracking (`IsDisposed` checked inside `lock (_unresolvedSync)`) and clear/trim `_unresolvedTypes` in `Dispose()` so circuit teardown immediately releases retained strings.
4. Expose `internal int UnresolvedTypeCount` (accessible via existing `InternalsVisibleTo`) for deterministic bounding and disposal unit tests.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Badges/BadgeCountService.cs` (zero public API changes):
  - Added `internal const int MaxUnresolvedTypes = 256` and `internal int UnresolvedTypeCount`.
  - Replaced `ConcurrentDictionary<string, byte> _unresolvedTypes` + `object _unresolvedSync` with `HashSet<string> _unresolvedTypes` (`StringComparer.Ordinal`) + `Lock _unresolvedSync`.
  - Updated `LogUnresolvedOnce` to enforce `IsDisposed`, `_unresolvedTypes.Count >= MaxUnresolvedTypes`, and deduplication atomically under `_unresolvedSync` while preserving the `SecurityLoggingGovernanceTests`-tracked `BadgeProjectionTypeUnresolved` call site.
  - Updated `Dispose` to clear and trim `_unresolvedTypes` under `_unresolvedSync`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Badges/BadgeCountServiceTests.cs`:
  - Added 4 PascalCase (no underscores) unit tests covering deduplication up to capacity, saturation cap on memory and `HFC2113` emission, concurrent burst thread safety and bounding, and disposal cleanup.
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-1010` from `status: open` to `status: done 2026-12-13` with concise resolution and verification summary.

## Review Triage Log

- Self-review verified:
  1. Zero public API changes (`MaxUnresolvedTypes` and `UnresolvedTypeCount` are `internal` with XML docs; `PublicAPI.*.Shipped.txt` and `FcDiagnosticIds.cs` are untouched; `ContainsCatalogType` is untouched).
  2. Preserved the `SecurityLoggingGovernanceTests`-tracked `Badges/BadgeCountService.cs:BadgeCountService.LogUnresolvedOnce:BadgeProjectionTypeUnresolved` call site (`52/52` badge + security-logging governance tests pass).
  3. Atomic guard under `Lock _unresolvedSync` enforces `IsDisposed`, `_unresolvedTypes.Count >= MaxUnresolvedTypes`, and deduplication together; `Dispose()` sets `_disposedFlag` before clearing/trimming `_unresolvedTypes` under `_unresolvedSync`, preventing any post-dispose repopulation.
  4. `ResetScope()` intentionally leaves `_unresolvedTypes` intact so scope switches cannot bypass the per-circuit `HFC2113` cap.
  5. All 4 new test methods use PascalCase without underscores; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests`: `28/28` passed (`0` errors, `0` failed, `0` skipped, `0.743s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceTests -class Hexalith.FrontComposer.Shell.Tests.Badges.BadgeCountServiceNoChurnTests -class Hexalith.FrontComposer.Shell.Tests.Badges.EventStoreActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.NullActionQueueCountReaderTests -class Hexalith.FrontComposer.Shell.Tests.Badges.ReflectionActionQueueProjectionCatalogTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `52/52` passed (`0` errors, `0` failed, `0` skipped, `21.238s`).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
