---
title: 'Constant-time zero-allocation chord-prefix lookup in ShortcutService (DW-1029)'
type: fix
ticket: 'DW-1029'
created: '2026-12-13'
status: done
baseline_revision: '0899909651b6489e5c8280e5bb83fbfc690f8eed'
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

**Problem:** `ShortcutService.IsChordPrefix(string binding)` (`src/Hexalith.FrontComposer.Shell/Shortcuts/ShortcutService.cs`) performed an O(N) linear scan over `_entries.Keys` while allocating `binding + " "` (plus the `ConcurrentDictionary.Keys` snapshot copy) on every bare-letter keystroke (DW-1029).

**Approach:** Maintain an exact, reference-counted chord-prefix index (`Dictionary<string, int> _chordPrefixCounts`, `StringComparer.Ordinal`) synchronized with `_entries` mutations under the existing `_chordSync` lock without altering any public API:
1. Extract each normalised binding's chord prefix once on `Register` (`normalised[..separatorIndex]` when a `' '` separator exists; `null` for non-chord single-key / modifier bindings) and cache it on `ShortcutEntry`.
2. Serialize `_entries` mutations (`Register`, `RemoveIfMatches`, `Dispose`) together with `_chordPrefixCounts` updates under `_chordSync`:
   - New chord slot inserts increment `_chordPrefixCounts[prefix]`; duplicate/replacement registrations for the same binding keep the count unchanged.
   - `RemoveIfMatches` atomically checks `ReferenceEquals(current, entry)`, removes the slot, and decrements `_chordPrefixCounts[prefix]` (removing the key when the count reaches 0).
   - `Dispose` clears `_entries` and `_chordPrefixCounts` together under `_chordSync`; post-dispose `Register` calls return a static no-op `IDisposable` without mutating either map.
3. Replace `IsChordPrefix(string binding)` (called while holding `_chordSync`) with a single O(1), zero-allocation `_chordPrefixCounts.ContainsKey(binding)` lookup.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Shortcuts/ShortcutService.cs`:
  - Added `_chordPrefixCounts` (`Dictionary<string, int>(StringComparer.Ordinal)`) guarded by `_chordSync`.
  - Cached `string? ChordPrefix` on `ShortcutEntry` via `ExtractChordPrefix(string normalisedBinding)`.
  - Synchronized `Register`, `RemoveIfMatches`, and `Dispose` under `_chordSync` to keep `_entries` and `_chordPrefixCounts` strictly consistent, added post-dispose no-op `RegistrationDisposable.NoOp`, and replaced `IsChordPrefix` linear scan with `_chordPrefixCounts.ContainsKey(binding)`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Shortcuts/ShortcutServiceTests.cs`:
  - Added 6 PascalCase (underscore-free) unit tests and a private `CountingTimeProvider` helper:
    - `ChordPrefixActivatesOnRegisterAndDeactivatesOnDispose`
    - `SharedChordPrefixRemainsActiveUntilLastChordDisposed`
    - `DuplicateChordRegistrationAndDoubleDisposePreservePrefixCount`
    - `NonChordBindingsDoNotPolluteChordPrefixIndex`
    - `ConcurrentRegisterUnregisterAndDispatchPreserveChordPrefixState`
    - `DisposeClearsChordPrefixIndexAndIgnoresSubsequentRegistrations`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`:
  - Updated `DW-1029` from `status: open` to `status: done 2026-12-13` with resolution summary and verification evidence.

## Review Triage Log

- Self-review verified:
  1. Zero public API changes (`PublicAPI.*.Shipped.txt` baselines untouched).
  2. Hot-path `IsChordPrefix(string binding)` executes `_chordPrefixCounts.ContainsKey(binding)` while `_chordSync` is already held by `TryInvokeAsync` — O(1) time, zero allocations (eliminating both `binding + " "` and `ConcurrentDictionary.Keys` snapshot copies).
  3. Reference-counting invariant is strictly preserved under new registrations, duplicate/replacement registrations, original-vs-replacement disposal order, idempotent double-dispose, non-chord registrations, concurrent bursts, and `Dispose()` races; logging and user handlers remain strictly outside `_chordSync` (no deadlock risk).
  4. All new test methods use PascalCase without underscores; CA1707 inventory seal (`3707` test / `90` contracts identifiers) is unchanged.

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Shortcuts.ShortcutServiceTests -class Hexalith.FrontComposer.Shell.Tests.Shortcuts.ShortcutBindingNormalizeTests -class Hexalith.FrontComposer.Shell.Tests.Shortcuts.FrontComposerShortcutRegistrarTests`: `89/89` passed (`0` errors, `0` failed, `0` skipped, `0.367s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.EndToEnd.CommandPaletteE2ETests -class Hexalith.FrontComposer.Shell.Tests.State.CommandPalette.CommandPaletteEffectsTests`: `73/73` passed (`0` errors, `0` failed, `0` skipped, `0.490s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Architecture.FatalExceptionGuardGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Architecture.SecurityLoggingGovernanceTests`: `23/23` passed (`0` errors, `0` failed, `0` skipped, `15.106s`).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 inventory seal unchanged (`testPublicDeclarationIdentifiers: 3707`, `testInventorySha256: f9785095b160ecbcc2927e3388c612136abef910104474bf8364d64b5fc23647`, `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
