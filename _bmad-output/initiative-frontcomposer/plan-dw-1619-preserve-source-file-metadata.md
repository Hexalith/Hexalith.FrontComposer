---
title: 'Preserve source-file metadata when replacing a migrated file (DW-1619)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'c13ea026a6d1c9433f463e2cbd99deed2ea51bdf'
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

**Problem:** `SourceFile.TryWriteAsync` in `src/Hexalith.FrontComposer.Cli/SourceFile.cs` previously staged replacements by writing a fresh same-directory temporary file and moving it over the target (`File.Move(tempPath, path, overwrite: true)`) without capturing or preserving the existing target file's Unix permission bits (`UnixFileMode`) or safe cross-platform `FileAttributes`.

**Approach:** Inspect the existing target file's metadata without following symlinks (`File.GetAttributes` rejecting `FileAttributes.ReparsePoint | FileAttributes.Directory` plus `FileInfo.LinkTarget` verification), stage replacements for existing Unix targets using `FileMode.CreateNew` with owner-only `UnixCreateMode` (`0600`) so private targets are never transiently exposed while staging, write the exact encoding preamble and payload bytes, apply normalized metadata to the staged temporary file before `canReplace()` and `File.Move(tempPath, fullPath, overwrite: true)` (retaining all 9 standard POSIX rwx bits while stripping `SetUser | SetGroup | StickyBit`, and preserving `Hidden | Archive | NotContentIndexed` on Windows while excluding `ReadOnly`, `System`, and structural flags), ensure `finally` temp-file cleanup still succeeds on read-only modes (`0444` on Unix, clearing `ReadOnly` before delete on Windows), and add comprehensive unit and end-to-end tests in `tests/Hexalith.FrontComposer.Cli.Tests/SourceFileTests.cs` using PascalCase method names without underscores so the CA1707 identifier inventory seal remains unchanged.

</frozen-after-approval>

## Implementation Notes

- Updated `src/Hexalith.FrontComposer.Cli/SourceFile.cs` without adding new top-level types or project/package dependencies:
  - Added `PreservedUnixFileModeMask` (the 9 standard `User* | Group* | Other*` rwx bits, `0777`, intentionally excluding `SetUser | SetGroup | StickyBit`) and `NormalizeUnixFileMode(UnixFileMode)`.
  - Added `PreservedFileAttributesMask` (`Hidden | Archive | NotContentIndexed`, excluding `ReadOnly`, `System`, `Directory`, `ReparsePoint`, `Temporary`, and filesystem-structural flags) and `NormalizePreservedAttributes(FileAttributes)`.
  - Added `TryCaptureTargetMetadata(string fullPath)` and `HasLinkTarget(string fullPath)`: handles `FileNotFoundException` / `DirectoryNotFoundException` (new files or concurrent removal) and I/O/platform failures gracefully, refuses symlinks/reparse points and directories without dereferencing them, and captures normalized attributes and (on `!OperatingSystem.IsWindows()`) normalized `UnixFileMode`.
  - Added `WriteStagedFileAsync`: opens the staged temporary file with `FileMode.CreateNew` and (when replacing an existing Unix target) `UnixCreateMode = UserRead | UserWrite` (`0600`) so restrictive files such as `0600` are never transiently world-readable during staging, leaving default umask permissions when creating a brand-new file; writes `encoding.GetPreamble()` (even for empty strings) followed by `encoding.GetBytes(text)` and flushes synchronously/asynchronously before closing.
  - Added `ApplyTargetMetadata`: applies normalized `FileAttributes` on Windows (`OperatingSystem.IsWindows()`) and normalized `UnixFileMode` on non-Windows (`!OperatingSystem.IsWindows()`) before `canReplace()` and `File.Move(tempPath, fullPath, overwrite: true)`, tolerating `PlatformNotSupportedException` / `NotSupportedException` / `IOException` / `UnauthorizedAccessException` on non-POSIX filesystems.
  - Hardened `TryWriteAsync` argument/cancellation/parent-directory validation and `finally` cleanup (clearing `FileAttributes.ReadOnly` on Windows before `File.Delete(tempPath)` while Unix `unlink` cleanly removes `0444` staged temp files in a writable directory).
- Extended `tests/Hexalith.FrontComposer.Cli.Tests/SourceFileTests.cs` with 9 new PascalCase test methods (17 additional test cases, bringing `SourceFileTests` from 4 to 21 cases) covering Unix permission preservation (`0600`, `0755`, `0640`, `0664`, `0444`), privilege-bit stripping (`SetUser | SetGroup | StickyBit`), safe `FileAttributes` normalization, brand-new target creation, empty-text BOM preamble preservation, read-only (`0444`) staged temp cleanup when `canReplace()` rejects, live and dangling symlink no-follow safety, end-to-end `MigrationApplier.ApplyAsync` permission preservation (`0600`, `0755`, `0640`, `0444`), and pre-write cancellation.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught and hardened three edge cases before final verification:
  1. Restricted `File.SetAttributes` application in `ApplyTargetMetadata` to `OperatingSystem.IsWindows()` instead of `IsWindows() || IsMacOS()`, preventing macOS dot-prefixed temp/target filenames from conflating synthetic `FileAttributes.Hidden` with the BSD `UF_HIDDEN` inode flag.
  2. Used the pre-resolved `fullPath` consistently for `File.Move(tempPath, fullPath, overwrite: true)` and validated that `Path.GetDirectoryName(fullPath)` is non-empty so relative paths and root-path inputs behave deterministically across `await` boundaries.
  3. Added an explicit dangling-symlink metadata-inspection regression (`TryWriteHandlesDanglingSymlinkWithoutFailingMetadataInspectionAsync`) alongside the live-symlink test.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj -c Release --no-restore`: succeeded (`0 Warning(s), 0 Error(s)`).
- `dotnet build tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj -c Release --no-restore`: succeeded (`0 Warning(s), 0 Error(s)`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Cli.Tests -class Hexalith.FrontComposer.Cli.Tests.SourceFileTests`: passed `21/21` (`0` errors, `0` failures, `0` skips).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Cli.Tests -class- Hexalith.FrontComposer.Cli.Tests.ToolPackagingSmokeTests -verbose`: passed `379/379` across all non-smoke CLI test classes (`0` errors, `0` failures, `0` skips). (`ToolPackagingSmokeTests` was excluded due to the pre-existing upstream `NU1903` NuGet audit advisory on `System.Text.Json 11.0.0` / `Microsoft.Bcl.Cryptography 10.0.2` when building `Counter.Domain.csproj`.)
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified unchanged CA1707 inventory seal (`testPublicDeclarationIdentifiers: 3807`, `testInventorySha256: ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`; `contractsPublicDeclarationIdentifiers: 90`, `contractsInventorySha256: f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
- `git diff --check` and UTF-8 BOM check across all modified and created files: passed cleanly.
