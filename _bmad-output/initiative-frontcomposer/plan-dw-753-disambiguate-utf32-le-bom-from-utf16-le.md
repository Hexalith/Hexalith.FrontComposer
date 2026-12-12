---
title: 'Disambiguate UTF-32 LE BOM from UTF-16 LE payloads starting with U+0000 (DW-753)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'f80d958795adaa60d233379b12569058c3a9ed14'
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

**Problem:** `SourceFile.DetectEncoding` in `src/Hexalith.FrontComposer.Cli/SourceFile.cs` (extracted from `MigrationCommand.cs`) matched the 4-byte prefix `FF FE 00 00` unconditionally as UTF-32 LE BOM, misclassifying UTF-16 LE BOM (`FF FE`) files beginning with `U+0000` (`00 00`) followed by UTF-16 LE payload bytes whose length is not a multiple of 4 or whose 4-byte chunks are not valid UTF-32 LE Unicode scalar values (DW-753).

**Approach:** Add deterministic, allocation-free UTF-32 LE payload validation (`IsValidUtf32LittleEndianPayload`) to `SourceFile.DetectEncoding` so buffers starting with `FF FE 00 00` select UTF-32 LE only when `bytes[4..]` has length divisible by 4 and every 4-byte little-endian unit is a valid Unicode scalar value (`Rune.IsValid(codePoint)`), preserving standard BOM precedence for the exact 4-byte `FF FE 00 00` tie-breaker and falling through to UTF-16 LE (`Encoding.Unicode`) otherwise. Document the disambiguation and 4-byte tie-breaker in XML docs and `src/Hexalith.FrontComposer.Cli/README.md`, and add comprehensive unit and round-trip regression tests in `tests/Hexalith.FrontComposer.Cli.Tests/SourceFileTests.cs`.

</frozen-after-approval>

## Implementation Notes

- Updated `src/Hexalith.FrontComposer.Cli/SourceFile.cs`:
  - Made `SourceFile.DetectEncoding(ReadOnlySpan<byte> bytes)` `internal` with XML documentation detailing BOM precedence and the exact 4-byte `FF FE 00 00` tie-breaker.
  - Added private `IsValidUtf32LittleEndianPayload(ReadOnlySpan<byte> payload)` checking `(payload.Length & 3) == 0` and `Rune.IsValid(BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(offset, 4)))` across all 4-byte units in `bytes[4..]`.
  - Kept UTF-32 BE (`00 00 FE FF`), UTF-8 BOM (`EF BB BF`), UTF-16 LE (`FF FE`), UTF-16 BE (`FE FF`), and strict UTF-8 without BOM unchanged; converted `DetectEncoding` braces to Allman style.
- Updated `src/Hexalith.FrontComposer.Cli/README.md`:
  - Documented the `FF FE 00 00` UTF-32 LE vs UTF-16 LE disambiguation and exact 4-byte BOM-precedence tie-breaker under Migration Output Notes.
- Updated `tests/Hexalith.FrontComposer.Cli.Tests/SourceFileTests.cs`:
  - Added 7 new PascalCase test methods (12 test cases total, including a 6-case round-trip `[Theory]`) covering exact 4-byte `FF FE 00 00` precedence, valid UTF-32 LE (ASCII, non-BMP `U+1F600`, scalar boundaries `U+0000`/`U+D7FF`/`U+E000`/`U+10FFFF`), valid UTF-32 BE, UTF-16 LE with leading `U+0000` and non-multiple-of-4 lengths (`6` and `10` bytes), UTF-16 LE with leading `U+0000` and out-of-range 32-bit units (`0x00420041`, later-chunk invalid `0x00430042`, `0x00110000`, UTF-16 LE surrogate pair `0xDE00D83D`), UTF-32 surrogate scalar fallback (`0x0000D800`, `0x0000DFFF`), standard UTF-16/UTF-8/strict-UTF-8 detection, and `ReadAsync` -> `TryWriteAsync` byte-for-byte round-trips.

## Plan Change Log

- None.

## Review Triage Log

- Self-review verified four edge cases before committing:
  1. `IsValidUtf32LittleEndianPayload` scans the entire `bytes[4..]` slice (not just the first 4 bytes), preventing misclassification when the first 4-byte unit after `FF FE 00 00` is a valid scalar (e.g., `0x00000041`) but a later 4-byte unit is out of range (`0x00430042`).
  2. `Rune.IsValid(uint)` validates exact Unicode scalar values (`<= 0x10FFFF` excluding `0xD800..0xDFFF`), cleanly rejecting both out-of-range 32-bit values and UTF-32 surrogate values while accepting `U+0000`, `U+D7FF`, `U+E000`, `U+1F600`, and `U+10FFFF`.
  3. Exact 4-byte `FF FE 00 00` has empty `bytes[4..]`, returning `true` for UTF-32 LE by standard BOM precedence and round-tripping identically through `TryWriteAsync`.
  4. All new test methods use PascalCase with no underscores and `Async` suffixes, preserving the CA1707 identifier inventory seal without modifying `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Cli.Tests -class Hexalith.FrontComposer.Cli.Tests.SourceFileTests`: `34/34` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Cli.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Cli.Tests -class- Hexalith.FrontComposer.Cli.Tests.ToolPackagingSmokeTests`: `392/392` passed (`0` errors, `0` failed, `0` skipped).
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: verified CA1707 identifier inventory seal matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` unchanged.
