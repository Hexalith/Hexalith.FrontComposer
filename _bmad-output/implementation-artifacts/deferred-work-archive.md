### DW-806: Precedence matrix Row 4 forbidden set does not include `unknown-version` [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1300-1307`] — Lower-priority `unknown-version` not blocked by Row 4's forbidden set. Owner: Defense-in-depth on negative-test coverage of precedence matrix. Sources: auditor. Reconciliation: Row: DW-0075; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1300-1307
reason: **DEF-CK4-9 — Precedence matrix Row 4 forbidden set does not include `unknown-version`** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1300-1307`] — Lower-priority `unknown-version` not blocked by Row 4's forbidden set. **Owner:** Defense-in-depth on negative-test coverage of precedence matrix. Sources: auditor. Reconciliation: Row: DW-0075; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-23
archived: 2026-11-23
resolution: The precedence matrix checks that an unsupported server algorithm wins over a missing client version and denies side effects. See spec-mcp-schema-negotiation-regressions.md.

### DW-808: Resolver tests lack 128-char length-cap, null-byte, NBSP/ZWSP, Windows backslash-traversal coverage [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1006-1070`] — `SafeIdentifier` regex enforces strict ASCII; coverage gaps are defensive. Owner: v1.x identifier-policy hardening. Sources: edge. Reconciliation: Row: DW-0077; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1006-1070
reason: **DEF-CK4-11 — Resolver tests lack 128-char length-cap, null-byte, NBSP/ZWSP, Windows backslash-traversal coverage** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1006-1070`] — `SafeIdentifier` regex enforces strict ASCII; coverage gaps are defensive. **Owner:** v1.x identifier-policy hardening. Sources: edge. Reconciliation: Row: DW-0077; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-23
archived: 2026-11-23
resolution: Baseline resolver tests cover the 128/129-character boundary, embedded NUL, nonbreaking space, zero-width space and Windows separators. Invalid owner and fixture lookups return false with a null snapshot. See spec-mcp-schema-negotiation-regressions.md.

### DW-809: Precedence matrix lacks client-side unsupported-algorithm row [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1257-1361`] — Only server-side algorithm flip is exercised. Owner: Defense-in-depth. Sources: edge. Reconciliation: Row: DW-0078; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1257-1361
reason: **DEF-CK4-12 — Precedence matrix lacks client-side unsupported-algorithm row** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1257-1361`] — Only server-side algorithm flip is exercised. **Owner:** Defense-in-depth. Sources: edge. Reconciliation: Row: DW-0078; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-23
archived: 2026-11-23
resolution: The matrix exercises an unsupported client algorithm against a supported server with the same digest and no trusted baseline. It requires the unsupported-algorithm result and denies side effects. See spec-mcp-schema-negotiation-regressions.md.

### DW-810: Precedence matrix Row 7 weak — asserts `Kind` only, not `MessageKey` [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1330-1338`] — A misclassification to CompatibleWarning could pass undetected. Owner: v1.x defense-in-depth. Sources: edge. Reconciliation: Row: DW-0079; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1330-1338
reason: **DEF-CK4-13 — Precedence matrix Row 7 weak — asserts `Kind` only, not `MessageKey`** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaNegotiationPrecedenceMatrixTests.cs:1330-1338`] — A misclassification to CompatibleWarning could pass undetected. **Owner:** v1.x defense-in-depth. Sources: edge. Reconciliation: Row: DW-0079; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-23
archived: 2026-11-23
resolution: The additive snapshot case checks the exact schema.compatible-additive message key and permits side effects. See spec-mcp-schema-negotiation-regressions.md.

### DW-811: `RuntimeAggregate_TamperedNestedFingerprint_TripsIntegrityMismatch` registers irrelevant corpus fingerprint [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/AggregateManifestIntegrityTests.cs:946-957`] — Per D6 integrity check is per-manifest. Cosmetic; misleads readers. Owner: Drop corpus provider registration on next touch. Sources: auditor. Reconciliation: Row: DW-0080; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/AggregateManifestIntegrityTests.cs:946-957
reason: **DEF-CK4-14 — `RuntimeAggregate_TamperedNestedFingerprint_TripsIntegrityMismatch` registers irrelevant corpus fingerprint** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/AggregateManifestIntegrityTests.cs:946-957`] — Per D6 integrity check is per-manifest. Cosmetic; misleads readers. **Owner:** Drop corpus provider registration on next touch. Sources: auditor. Reconciliation: Row: DW-0080; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-23
archived: 2026-11-23
resolution: The registry loads an intact manifest without a corpus provider and rejects a change to one nested fingerprint with SchemaIntegrityMismatch. See spec-mcp-schema-negotiation-regressions.md.

### DW-1466: `manifest_diagnostics` continues evaluating after `--root must be an existing directory` diagnostic: P52 promised an early exit; the implementation queues the diagnostic and continues, producing extra noise that confuses operators about whether the bogus `--root` is the root cause or one symptom of many. Deferred: UX issue, not a correctness defect; pick up when the diagnostics output is restructured. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:314-316` approx (manifest_diagnostics `--root` check path).

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 4 (2026-05-17)"), 2026-08-27
location: eng/release_evidence.py:314-316
reason: **CR-12-4-Def8 — `manifest_diagnostics` continues evaluating after `--root must be an existing directory` diagnostic:** P52 promised an early exit; the implementation queues the diagnostic and continues, producing extra noise that confuses operators about whether the bogus `--root` is the root cause or one symptom of many. Deferred: UX issue, not a correctness defect; pick up when the diagnostics output is restructured. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:314-316` approx (manifest_diagnostics `--root` check path).
status: done 2026-11-23
archived: 2026-11-23
resolution: Return one artifact-root diagnostic before reading or validating manifest evidence. See `spec-five-release-evidence-cli-validations.md`.

### DW-1468: `verify-manifest` accepts both `--root` and `--no-root` simultaneously: `--no-root` silently wins; operator awareness is incidental. Deferred: add a mutually-exclusive argparse group when a real misuse surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py` `verify-manifest` argparse handlers.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 4 (2026-05-17)"), 2026-08-27
location: eng/release_evidence.py
reason: **CR-12-4-Def10 — `verify-manifest` accepts both `--root` and `--no-root` simultaneously:** `--no-root` silently wins; operator awareness is incidental. Deferred: add a mutually-exclusive argparse group when a real misuse surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py` `verify-manifest` argparse handlers.
status: done 2026-11-23
archived: 2026-11-23
resolution: Reject combined live-root and offline verification options at argument parsing. See `spec-five-release-evidence-cli-validations.md`.

### DW-1478: `--started-at`/`--ended-at` malformed ISO crashes via raw `ValueError`: `release-budget` argparse handlers call `dt.datetime.fromisoformat(...)` directly on operator-supplied strings; an invalid/whitespace value crashes the helper with exit-2 "helper crashed" instead of a typed CLI diagnostic. Pre-existing pattern; fail-closed via outer `__main__` catch is correct, but operators lose the typed-diagnostic UX. Pick up when typed CLI-input diagnostic layer is added. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1808-1810`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1808-1810
reason: **CR-12-4-Def35 — `--started-at`/`--ended-at` malformed ISO crashes via raw `ValueError`:** `release-budget` argparse handlers call `dt.datetime.fromisoformat(...)` directly on operator-supplied strings; an invalid/whitespace value crashes the helper with exit-2 "helper crashed" instead of a typed CLI diagnostic. Pre-existing pattern; fail-closed via outer `__main__` catch is correct, but operators lose the typed-diagnostic UX. Pick up when typed CLI-input diagnostic layer is added. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1808-1810`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Name the invalid timestamp flag for malformed, empty, date-only or invalid-offset values. See `spec-five-release-evidence-cli-validations.md`.

### DW-1479: `started_at > ended_at` produces silent `minutes=0`: Inverted timing inputs (clock skew, copy/paste swap) record zero release minutes with no diagnostic. Tangential to release-readiness gates. Pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1811`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1811
reason: **CR-12-4-Def36 — `started_at > ended_at` produces silent `minutes=0`:** Inverted timing inputs (clock skew, copy/paste swap) record zero release minutes with no diagnostic. Tangential to release-readiness gates. Pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1811`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Reject reversed instants before writing the budget summary and preserve valid zero and positive durations. See `spec-five-release-evidence-cli-validations.md`.

### DW-1480: Non-numeric `package_count` in historical release-budget entries crashes: Legacy/corrupted history entries trigger `int(...)` `ValueError`; release-budget exits 2 with generic crash. Defensible because release-budget is monitoring-only. Pick up if historical-entry corruption surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1837`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1837
reason: **CR-12-4-Def37 — Non-numeric `package_count` in historical release-budget entries crashes:** Legacy/corrupted history entries trigger `int(...)` `ValueError`; release-budget exits 2 with generic crash. Defensible because release-budget is monitoring-only. Pick up if historical-entry corruption surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1837`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Identify the invalid history row and preserve legacy integer strings and whole-valued JSON counts. See `spec-five-release-evidence-cli-validations.md`.

### DW-1482: `args.output` directory path crashes with cryptic OSError: Operator misuse (passing a dir instead of file) crashes `write_json`'s `os.replace`; helper exits 2 instead of typed error. Pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1917`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1917
reason: **CR-12-4-Def39 — `args.output` directory path crashes with cryptic OSError:** Operator misuse (passing a dir instead of file) crashes `write_json`'s `os.replace`; helper exits 2 instead of typed error. Pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1917`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Reject incident output directories with a named --output diagnostic before writing. See `spec-five-release-evidence-output-fixes.md`.

### DW-1496: `--pattern` accepting absolute path crashes mid-glob: Checksum subcommand `pathlib.Path.glob(absolute_path)` raises. CLI misuse fail-closed; pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1547`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1547
reason: **CR-12-4-Def53 — `--pattern` accepting absolute path crashes mid-glob:** Checksum subcommand `pathlib.Path.glob(absolute_path)` raises. CLI misuse fail-closed; pick up alongside Def35. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1547`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Reject absolute checksum patterns before globbing and preserve the prior checksum report. See `spec-five-release-evidence-output-fixes.md`.

### DW-1524: `release_budget` tag/packages polymorphism — `str(manifest.get('tag') or args.tag)` short-circuits on empty string and accepts non-list packages: Blind Hunter BH-025 + Edge Case Hunter EC-26 — typed validation would be cleaner. Current path emits `package_count=0` rather than crashing. Pick up alongside typed-CLI hardening. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1853`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:1853
reason: **CR-12-4-Def65 — `release_budget` tag/packages polymorphism — `str(manifest.get('tag') or args.tag)` short-circuits on empty string and accepts non-list packages:** Blind Hunter BH-025 + Edge Case Hunter EC-26 — typed validation would be cleaner. Current path emits `package_count=0` rather than crashing. Pick up alongside typed-CLI hardening. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1853`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Validate the manifest object, tag and package list while retaining CLI fallbacks for omitted fields. See `spec-five-release-evidence-output-fixes.md`.

### DW-1534: `write_json` tmp filename suffix could collide under concurrent writers: Edge Case Hunter EC-10 — single-writer pattern by design. Pick up if release evidence becomes multi-writer. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:262-276`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:262-276
reason: **CR-12-4-Def75 — `write_json` tmp filename suffix could collide under concurrent writers:** Edge Case Hunter EC-10 — single-writer pattern by design. Pick up if release evidence becomes multi-writer. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:262-276`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Stage each JSON write independently on the destination filesystem and clean up after failure. See `spec-five-release-evidence-output-fixes.md`.

### DW-1550: `release_budget` `tag = str(manifest.get('tag') or args.tag)` writes empty-string tag when both are falsy: Blind Hunter BH-F20 — downstream consumers of `release-budget-summary.json` would compare empty-tag rows. No diagnostic emitted today. Pick up alongside typed-CLI hardening (Def65 territory). Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1715`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 10)"), 2026-08-27
location: release-budget-summary.json
reason: **CR-12-4-Def91 — `release_budget` `tag = str(manifest.get('tag') or args.tag)` writes empty-string tag when both are falsy:** Blind Hunter BH-F20 — downstream consumers of `release-budget-summary.json` would compare empty-tag rows. No diagnostic emitted today. Pick up alongside typed-CLI hardening (Def65 territory). Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1715`.
status: done 2026-11-23
archived: 2026-11-23
resolution: Require a nonblank effective tag before appending a current budget row. See `spec-five-release-evidence-output-fixes.md`.

### DW-1624: Treat non-object diagnostic JSON roots and entries as unreadable sidecars.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:14-20
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Treat non-object diagnostic JSON roots and entries as unreadable sidecars. evidence: `DiagnosticFileReader.Read` calls `TryGetProperty` on every non-array root and on every array entry without first requiring `JsonValueKind.Object`; valid scalar, `null`, string, or numeric JSON therefore throws `InvalidOperationException` outside the reader's catches and aborts `frontcomposer inspect` instead of emitting `HFCM0002` (`src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:14-20,64-67`). Both paths are byte-for-byte pre-existing in the bundled baseline.
status: done 2026-11-23
archived: 2026-11-23
resolution: Inspect reports one `HFCM0002` per malformed sidecar, retains readable diagnostics, and identifies the affected sidecar in text and JSON. See `spec-cli-diagnostic-reporting.md`.

### DW-1625: Handle diagnostic-sidecar directory enumeration races inside the reader.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:8-10
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Handle diagnostic-sidecar directory enumeration races inside the reader. evidence: The lazy `Directory.EnumerateFiles(...).Order(...)` enumeration runs outside the per-file `try`, so deletion, permission changes, or I/O failure while enumeration advances escapes `DiagnosticFileReader` and is mapped by the outer CLI to the generic apply/write failure path rather than the generated-output-unavailable contract (`src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:8-10`; `CliApplication.cs:35-38`). The placement predates the mechanical split.
status: done 2026-11-23
archived: 2026-11-23
resolution: The reader distinguishes an unavailable directory from an empty diagnostic set. Inspect returns exit code 3 with retry guidance for directory enumeration failures. See `spec-cli-diagnostic-reporting.md`.

### DW-1626: Normalize absent or null diagnostic related types so type filtering retains global diagnostics.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:29
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Normalize absent or null diagnostic related types so type filtering retains global diagnostics. evidence: Missing or JSON-null `relatedType` becomes `string.Empty` in `DiagnosticFileReader`, while `TypeMatcher.Filter` retains global diagnostics only when `RelatedType is null`; a valid global diagnostic therefore disappears whenever `frontcomposer inspect --type` is used (`src/Hexalith.FrontComposer.Cli/DiagnosticFileReader.cs:29,64-67`; `TypeMatcher.cs:35`). This behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Missing and null related types remain visible as global diagnostics under `inspect --type`. Invalid related-type values are reported as malformed entries. See `spec-cli-diagnostic-reporting.md`.

### DW-1628: Reject path-like configuration names before building or resolving generated output.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/GeneratedOutputLoader.cs:131-153
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Reject path-like configuration names before building or resolving generated output. evidence: User-controlled `configuration` is passed to `dotnet build`, embedded in `CompilerGeneratedFilesOutputPath`, and combined under the project `obj` directory without the framework validator's traversal/separator checks (`src/Hexalith.FrontComposer.Cli/GeneratedOutputLoader.cs:131-153`). A path-like configuration can therefore redirect generated-output writes or inspection outside the intended configuration subtree. The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Inspect rejects missing and unsafe configuration values before generated-output resolution or SDK invocation. Named custom configurations still work. See `spec-cli-diagnostic-reporting.md`.

### DW-1633: Treat primitive migration-sidecar roots and entries as unreadable payloads.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-15)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:37-46
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Treat primitive migration-sidecar roots and entries as unreadable payloads. evidence: The reader calls `TryGetProperty` on non-object roots and array entries; scalar or `null` JSON throws `InvalidOperationException` outside the existing catches (`src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:37-46,74-83`). The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Malformed sidecars produce one manual-only sentinel and readable sibling diagnostics are retained. See `spec-migration-diagnostics-and-results.md`.

### DW-1634: Canonicalize and validate migration-sidecar source keys before lookup so diagnostics cannot be silently disconnected.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-15)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:50-59
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Canonicalize and validate migration-sidecar source keys before lookup so diagnostics cannot be silently disconnected. evidence: Relative dot segments and redundant separators are not canonicalized, long/control-bearing keys are sanitized before dictionary lookup, and rooted path normalization can throw; the planner consumes only exact document-key matches (`src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:50-59,124-146`; `MigrationPlanner.cs:100-103`). These cases can silently drop or abort manual diagnostics and predate the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Sidecar lookup uses normalized project-relative paths before display sanitization. See `spec-migration-diagnostics-and-results.md`.

### DW-1635: Surface migration-sidecar directory enumeration failures instead of returning an empty diagnostic set.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-15)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:21-31
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Surface migration-sidecar directory enumeration failures instead of returning an empty diagnostic set. evidence: I/O or access failure while materializing the diagnostics directory returns an empty dictionary, making all generated manual diagnostics disappear without a sentinel (`src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:21-31`). The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Enumeration failures produce an obj sentinel and readable sibling directories are still scanned. See `spec-migration-diagnostics-and-results.md`.

### DW-1637: Preserve unapplied planned entries in cancellation results.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-15)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/MigrationApplier.cs:5-9
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Preserve unapplied planned entries in cancellation results. evidence: Apply removes all planned safe-fix entries up front, then on cancellation records only the current edit and breaks, so later unapplied edits disappear from the result and summary (`src/Hexalith.FrontComposer.Cli/MigrationApplier.cs:5-9,36-39`). The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Cancellation preserves applied changes and reports every unwritten planned file. See `spec-migration-diagnostics-and-results.md`.

### DW-1640: Avoid reporting unchanged when every discovered project document was skipped.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-15)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/MigrationPlanner.cs:246-257
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Avoid reporting unchanged when every discovered project document was skipped. evidence: The final fallback ignores `skipped` entries when deciding to add `HFCM0001 unchanged`, so a plan that scanned no eligible source can contain both skipped and unchanged claims (`src/Hexalith.FrontComposer.Cli/MigrationPlanner.cs:246-257`). The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: Plans that skip every discovered source file report the skips without an unchanged entry. See `spec-migration-diagnostics-and-results.md`.

### DW-1650: Reject reserved manifest URIs and duplicate corpus IDs during corpus parsing.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusParser.cs:57-67
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Reject reserved manifest URIs and duplicate corpus IDs during corpus parsing. evidence: `SkillCorpusParser` deduplicates resource URIs but not IDs and accepts `frontcomposer://skills/manifest` at `src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusParser.cs:57-67,165-173`, allowing ambiguous descriptors or collision with the synthetic manifest.
status: done 2026-11-23
archived: 2026-11-23
resolution: The parser reserves the aggregate URI and ID and detects duplicate skill IDs. Collision diagnostics identify the actual source file. See `spec-skill-corpus-validation-and-discovery.md`.

### DW-1653: Reject failed-redaction and contradictory result states in the benchmark gate's pass count.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkGate.cs:22-33
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Reject failed-redaction and contradictory result states in the benchmark gate's pass count. evidence: `SkillBenchmarkGate.Evaluate` counts `Valid` results with compile/validator success without checking `RedactionStatus` or `FailureCategory` at `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkGate.cs:22-33`; persistence has a separate redaction guard.
status: done 2026-11-23
archived: 2026-11-23
resolution: The gate rejects inconsistent outcomes and evidence that fails the artifact redaction checks. Rejected rows contribute to the invalid count and cannot contribute a pass. See `spec-benchmark-gate-evidence.md`.

### DW-1654: Require unique prompt IDs at load and gate boundaries.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkPromptSet.cs:29-36
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Require unique prompt IDs at load and gate boundaries. evidence: The loader and gate sort IDs but do not enforce uniqueness at `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkPromptSet.cs:29-36` and `SkillBenchmarkGate.cs:12-20`; the checked-in v1 fixture itself remains unique.
status: done 2026-11-23
archived: 2026-11-23
resolution: The embedded loader rejects duplicate IDs. The gate also checks supplied prompt sets and requires the results to match them one for one. See `spec-benchmark-gate-evidence.md`.

### DW-1657: Pin the exact 20 v1 benchmark prompt IDs.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/BenchmarkHarnessTests.cs:379-385
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Pin the exact 20 v1 benchmark prompt IDs. evidence: `PromptSet_LoadsExpectedTwentyIdsByOrdinalOrderingFromFixture` checks only count, a `p` prefix, and uniqueness at `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/BenchmarkHarnessTests.cs:379-385`; replacing the fixture with different ordered unique IDs still passes. The weak assertion predates the relocation.
status: done 2026-11-23
archived: 2026-11-23
resolution: The v1 fixture test asserts the full ordered list of 20 published prompt IDs. See `spec-benchmark-gate-evidence.md`.

### DW-1658: Bind approved benchmark baselines to the evidence contract before passing the gate.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkGate.cs:33
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Bind approved benchmark baselines to the evidence contract before passing the gate. evidence: `SkillBenchmarkGate.Evaluate` uses only `InitialPassRate` from the approved baseline at `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/SkillBenchmarkGate.cs:33`, so mismatched corpus, scorer, validator, redaction, and provider hashes can still produce `Passed`. The mechanically moved behavior predates Story 11.17c.
status: done 2026-11-23
archived: 2026-11-23
resolution: The gate binds every result to the approved scorer, validator, redaction policy, provider configuration and actual prompt corpus hash. See `spec-benchmark-gate-evidence.md`.

### DW-1659: Add positive cache-reuse verification to the benchmark harness.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/BenchmarkHarnessTests.cs:64-130
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Add positive cache-reuse verification to the benchmark harness. evidence: The cache tests at `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Skills/BenchmarkHarnessTests.cs:64-130` cover only key changes and cache misses; an implementation of `SkillBenchmarkCachePolicy.CanReuse` that always returns false would remain green. This verification gap predates the relocation.
status: done 2026-11-23
archived: 2026-11-23
resolution: The harness creates equivalent cache keys independently and verifies that reuse succeeds with an empty miss reason. See `spec-benchmark-gate-evidence.md`.

### DW-1661: Snapshot mutable corpus resources when constructing the resource provider.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation — chunk 1 (2026-07-17)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/FrontComposerSkillResourceProvider.cs:25-30
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Snapshot mutable corpus resources when constructing the resource provider. evidence: `FrontComposerSkillResourceProvider` retains `snapshot.Resources` while separately freezing its URI lookup and rendering its manifest (`src/Hexalith.FrontComposer.Mcp/Skills/FrontComposerSkillResourceProvider.cs:25-30`); mutation through a caller-supplied mutable `IReadOnlyList` can make discovery disagree with reads. The behavior predates the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: The provider copies its resource list and nested metadata once for discovery, lookup and manifest rendering. See `spec-skill-corpus-validation-and-discovery.md`.

### DW-1665: Reconcile the documented no-op baseline mode with `SkillCorpusValidationResult.IsValid`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation — chunk 1 (2026-07-17)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:41-49
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Reconcile the documented no-op baseline mode with `SkillCorpusValidationResult.IsValid`. evidence: `ValidateAgainstBaseline` describes a missing baseline as a benign no-op but returns a `BaselineMismatch` diagnostic (`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:41-49`), while `SkillCorpusValidationResult.IsValid` treats every diagnostic as invalid. There is no production caller today, and both declarations predate the split.
status: done 2026-11-23
archived: 2026-11-23
resolution: A missing baseline still produces the existing BaselineMismatch diagnostic. Its informational flag allows validation to succeed when the current corpus is valid. See `spec-skill-corpus-validation-and-discovery.md`.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1665, update affected contracts and consumers, and add focused regression evidence.

### DW-1666: Carry current corpus diagnostics through baseline release validation.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation — chunk 1 (2026-07-17)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:52-73
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Carry current corpus diagnostics through baseline release validation. evidence: `ValidateAgainstBaseline` starts with an empty diagnostic list and iterates `current.Resources` (`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:52-73`); a parser-invalid snapshot has no resources and can therefore produce an apparently valid release result. The release-guard body is unchanged from baseline.
status: done 2026-11-23
archived: 2026-11-23
resolution: Baseline comparison returns all current parser diagnostics whether a baseline exists or is absent. See `spec-skill-corpus-validation-and-discovery.md`.

### DW-1667: Reject negative skill-resource character limits at construction.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation — chunk 1 (2026-07-17)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillResourceReadOptions.cs:10-13
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Reject negative skill-resource character limits at construction. evidence: `SkillResourceReadOptions` accepts any integer (`src/Hexalith.FrontComposer.Mcp/Skills/SkillResourceReadOptions.cs:10-13`); a negative cap causes every resource read to return `SkillResourceTooLarge`. This public-boundary validation gap predates the relocation.
status: done 2026-11-23
archived: 2026-11-23
resolution: Read limits reject negative values in the positional constructor and during record initialization or copying. A zero limit admits an empty resource. See `spec-skill-corpus-validation-and-discovery.md`.

### DW-1702: Support a partial type legally split across two files in the Shell organization guard, or record the one-file contract as deliberate.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion delta (2026-08-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Support a partial type legally split across two files in the Shell organization guard, or record the one-file contract as deliberate. evidence: The all-`partial` same-identity collapse added in `48862e9a` lives inside the per-file parse (`ShellTypeOrganizationGovernanceTests.ParseDirectDeclarations`, via `IsCollapsiblePartialGroup`), while `SplitDeclarations_SourceShapes_MatchExactPinnedManifest` flattens declarations across every source file before matching and asserts exactly one match per pinned identity; `ShellTypeOrganizationGovernanceTests.FindOrganizationViolations` additionally requires filename==typename. The idiomatic two-file partial split therefore still false-fails. Citations are symbol-based: line coordinates in this ledger have repeatedly gone stale within days. Deferred because AC4 scopes the guard to one direct declaration per file with a matching filename, so this is a design tension rather than a defect. Reopen trigger: a two-file partial type is introduced under `src/Hexalith.FrontComposer.Shell`, or AC4 is extended to cross-file partial identities.
status: done 2026-11-23
archived: 2026-11-23
resolution: Enforce one handwritten file per Shell type identity, including partial types. File-local types keep their per-file identities.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1702, update affected contracts and consumers, and add focused regression evidence.

### DW-1704: Distinguish compiler-synthesized record-struct PrintMembers methods from matching hand-written methods.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion delta (2026-08-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell
source_spec: `_bmad-output/implementation-artifacts/spec-actions-30689929161-fix-ca1822.md`
reason: summary: Distinguish compiler-synthesized record-struct PrintMembers methods from matching hand-written methods. evidence: `ShellTypeOrganizationGovernanceTests.DeclaresSynthesizedPrintMembers` recognizes only the method name, exact `bool (StringBuilder)` signature, and declaring type; a plain struct can hand-write that same legal signature and be classified as a record struct. Reflection alone cannot resolve this: the synthesized and hand-written members are indistinguishable at runtime. The 2026-08-01 promotion-delta re-review narrowed the surface — the binder now pins the parameter list and return type, so only an exact-signature duplicate collides, and an unrelated overload no longer throws `AmbiguousMatchException` — and added `RuntimeKind_ValueTypeWithLookalikePrintMembers_RemainsStruct` plus `RuntimeKind_RecordStructWithExtraPrintMembersOverload_DoesNotThrow` to pin both constraints. The residual exact-signature collision remains open because no production type or manifest entry exercises it. Reopen trigger: a plain struct under `src/Hexalith.FrontComposer.Shell` declares `bool PrintMembers(StringBuilder)`, or the pin set gains a plain-struct row.
status: done 2026-11-23
archived: 2026-11-23
resolution: Identify record structs by their compiler-generated equality operator and cover handwritten PrintMembers methods on both struct kinds.

### DW-1705: Same-shape conditional-branch duplicates escape the Shell organization guard entirely when the author writes `partial`, defeating the mutually-exclusive-duplicate reporting the collapse comment claims to preserve.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion-delta re-review (2026-08-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Same-shape conditional-branch duplicates escape the Shell organization guard entirely when the author writes `partial`, defeating the mutually-exclusive-duplicate reporting the collapse comment claims to preserve. evidence: `ShellTypeOrganizationGovernanceTests.IsCollapsiblePartialGroup` collapses a same-identity group whenever every member is `partial` and all members agree on kind, accessibility, and modifiers. A single file containing `#if FIRST` / `public sealed partial record ConditionalOwner(string First);` / `#else` / `public sealed partial record ConditionalOwner(string Second);` / `#endif` satisfies both conditions, so the group collapses to the lowest-`SpanStart` branch and nothing is reported; the identical non-partial source is reported by `OrganizationGuard_ConditionalDeclarationsWithSameIdentity_AreReported`. The collapse key is the declaration identity only, so divergent positional parameters are invisible. Pre-existing: the predicate introduced in `48862e9a` collapsed the same input via `group.All(d => d.Modifiers.Contains("partial"))`, so this pass narrows rather than introduces the hole. Deferred because closing it requires deciding whether conditional `partial` branches are legal Shell source at all, which is beyond AC4's declaration/file-parity scope. Reopen trigger: a conditionally-compiled `partial` declaration is introduced under `src/Hexalith.FrontComposer.Shell`, or AC4 is extended to conditional-branch shape divergence.
status: done 2026-11-23
archived: 2026-11-23
resolution: Keep same-shape partial declarations separate when their identifier spans cannot coexist under any preprocessor configuration.

### DW-1709: Distinguish a submodule gitlink path from an ordinary directory before the scan-scope rejection rule discards it.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion-delta commit re-review (2026-08-01)"), 2026-08-27
location: references/Hexalith.Builds
source_spec: `eng/validate-story-artifacts.py`
reason: summary: Distinguish a submodule gitlink path from an ordinary directory before the scan-scope rejection rule discards it. evidence: A gitlink bump is reported by `git diff --name-only` as the bare submodule path, but that path is a directory on disk, so `mention_is_not_an_output_path` rejects it as "a directory names a scan scope, not a produced file". Verified directly: the probe returns `True` for `references/Hexalith.Builds`. A checked task claiming to have advanced a gitlink therefore contributes no path to reconcile and falls through to the general-evidence branch. The File List side already pins the opposite behaviour via `test_submodule_pointer_path_is_not_silently_ignored`, so the two halves of the gate disagree. Deferred because closing it requires reading `.gitmodules` inside the shape-based rule, which is a design change beyond correcting this commit's rules. Reopen trigger: a story's only evidence for a gitlink change is a checked review-follow-up line, or the directory rule is revisited.
status: done 2026-11-23
archived: 2026-11-23
resolution: The validator reads the Git index mode to reconcile named submodule pointers. The checked-task fixture covers nested and root-level pointers alongside an ordinary directory. See `spec-checked-task-evidence.md`.

### DW-1710: Remove or re-pin `TASK_PATH_SUFFIXES`, which is now unreachable while two tests named after it still appear to cover it.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion-delta commit re-review (2026-08-01)"), 2026-08-27
location: TASK_PATH_SUFFIXES
source_spec: `eng/validate-story-artifacts.py`
reason: summary: Remove or re-pin `TASK_PATH_SUFFIXES`, which is now unreachable while two tests named after it still appear to cover it. evidence: Three independent mutations leave the suite green — dropping the dotfile guard, dropping the suffix filter, and replacing the constant with an empty set. The dotfile guard is provably unreachable: a bare dot-token reaches it only after surviving `mention_is_not_an_output_path`, which requires it to be a tracked basename, and the intersection of tracked basenames with the suffix literals is empty. `test_checked_task_ignores_extension_and_assembly_name_tokens` now passes through the tree-absent-basename rule rather than the allow-list its name and fixture describe, and `test_checked_deferred_review_task_accepts_preexisting_path_classification` likewise passes without its defer marker because the cited dotfile is untracked in the temp fixture. Deferred because deleting a constant that three tests transit needs its own verification pass. Reopen trigger: the rejection rules are revised, or a tracked basename collides with a suffix literal.
status: done 2026-11-23
archived: 2026-11-23
resolution: The fixture now tracks a suffix literal, an assembly name and a supported source filename, so it exercises the suffix rules directly. The tracked dotfile fixture also checks that removing its defer marker exposes the missing output. See `spec-checked-task-evidence.md`.

### DW-1711: Decide how the organization guard should treat mutually exclusive conditional modifier branches, which currently merge into a modifier set that compiles in no configuration.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion-delta commit re-review (2026-08-01)"), 2026-08-27
location: .Modifiers.Sh
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Decide how the organization guard should treat mutually exclusive conditional modifier branches, which currently merge into a modifier set that compiles in no configuration. evidence: `ShellTypeOrganizationGovernanceTests.ActivateAllConditionalBranches` makes `#if`/`#elif` arms simultaneously active, and the per-`SpanStart` fold then elects the longest modifier list. Measured on a standalone Roslyn re-implementation: `public #if A sealed #elif B abstract #endif partial class Owner` folds to one declaration carrying `public sealed abstract partial` — a combination legal in neither configuration. Were such a type ever pinned, `matches[0].Modifiers.ShouldBe(pin.Modifiers)` would demand that impossible string in the manifest while both real per-configuration shapes failed. Conditional accessibility behaves worse, yielding `public internal partial` alongside a second entry at a different span and reporting one physical type as two. Deferred because no source under `src/Hexalith.FrontComposer.Shell` conditionally compiles any type's modifiers — the three `#if` sites are a property body, a method body, and a using directive — so this is latent, and choosing between reporting and normalising is an AC4 scope decision. Reopen trigger: a Shell type acquires conditionally compiled modifiers or accessibility.
status: done 2026-11-23
archived: 2026-11-23
resolution: Select the most specific observed modifier shape and reserve synthetic parsing for declarations absent from all configurations.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1711, update affected contracts and consumers, and add focused regression evidence.

### DW-1712: Pin the token-based `partial` match that replaced substring matching, so the requested hardening cannot be silently reverted.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split.md — promotion-delta commit re-review (2026-08-01)"), 2026-08-27
location: ShellTypeOrganizationGovernanceTests.IsPartial
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Pin the token-based `partial` match that replaced substring matching, so the requested hardening cannot be silently reverted. evidence: `ShellTypeOrganizationGovernanceTests.IsPartial` was rewritten this commit to `ModifierTokens(declaration).Contains("partial", StringComparer.Ordinal)` in response to an explicit prior-review requirement to match `partial` as a token rather than as a substring of the space-joined modifier text. Measured: reverting to `declaration.Modifiers.Contains("partial", StringComparison.Ordinal)` leaves the guard **23/23 green**, so the fix is unverified in both directions. Deferred because no C# modifier keyword contains `partial` as a proper substring, making the practical regression surface empty; the gap is that the requested hardening carries no test signal. Reopen trigger: the modifier vocabulary gains a token containing `partial`, or `ModifierTokens` is reused where substring collisions are reachable.
status: done 2026-11-23
archived: 2026-11-23
resolution: Exercise complete partial modifier tokens and reject longer tokens containing partial.

### DW-1729: Past-tense irregular-verb table covers only `split`/`write`; future ACTION_VERBS additions stay brittle.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split (2026-08-02, AC6 promotion chunk C)"), 2026-08-27
location: eng/validate-story-artifacts.py
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Past-tense irregular-verb table covers only `split`/`write`; future ACTION_VERBS additions stay brittle. evidence: `eng/validate-story-artifacts.py` `_IRREGULAR_PAST`. Pre-existing incomplete hardening surfaced again in Chunk C. Reopen trigger: table is generated from / pinned against the full ACTION_VERBS+CREATION_VERBS set, or irregular stems are rejected at vocabulary-edit time.
status: done 2026-11-23
archived: 2026-11-23
resolution: The verb regression pins every supported task verb and its accepted forms, including both past forms of write. See spec-story-markdown-task-evidence.md.

### DW-1769: The new 6000-band `ScopeReadinessStorageReadyDispatched` event logs a correlation id verbatim while the Story 11.18 hot-path family always digests correlation ids, so the two cannot be joined and the raw identifier reaches logs.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: FrontComposerDiagnosticLog.cs:1181-1190
source_spec: `_bmad-output/implementation-artifacts/11-21-recommended-analyzer-product-and-generator-burndown.md`
reason: summary: The new 6000-band `ScopeReadinessStorageReadyDispatched` event logs a correlation id verbatim while the Story 11.18 hot-path family always digests correlation ids, so the two cannot be joined and the raw identifier reaches logs. evidence: `FrontComposerDiagnosticLog.cs:1181-1190` passes `correlationId` through `Bounded()`, which returns any value under 512 chars without line-forging characters verbatim — a 26-char ULID is unchanged. `LifecycleStateService.cs:282` documents "Join key with HotPath lifecycle events: same opaque sha256 digest (Decision 2)" and uses `FrontComposerHotPathLog.DigestIdentifier`, which always returns `sha256:<16 hex>`. Not a regression (the pre-migration direct call also logged it raw), but it leaves the 11.18 digest posture unapplied. Fixing it changes operator-visible output, which trades against Story 11.21's migration-fidelity property that values stay unchanged — a Framework Maintainer decision.
status: done 2026-09-22
archived: 2026-11-23
resolution: `ScopeReadinessStorageReadyDispatched` and the diagnostic-correlation event now use the same canonical pseudonymizer as lifecycle-observation and hot-path events; runtime action and transition identifiers remain unchanged.
closure_evidence: The Story 11.31 focused behavior/security/governance lane passed 21/21, and the diagnostic/hot-path/lifecycle/readiness regression lane passed 45/45. `FrontComposerLogPseudonymizerTests.LogFamilies_SameIdentifier_EmitJoinablePseudonym` proves byte-identical structured tokens and no raw leakage.
decision: 2026-08-28 Implement requested change — Implement the behavior described by DW-1769 across affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement requested change — Implement the behavior described by DW-1769 across affected contracts and consumers, and add focused regression evidence.

### DW-1770: `FrontComposerDiagnosticLog.Digest` and `FrontComposerHotPathLog.DigestIdentifier` are two independent digest implementations with different token formats.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: FrontComposerHotPathLog.cs:588
source_spec: `_bmad-output/implementation-artifacts/11-21-recommended-analyzer-product-and-generator-burndown.md`
reason: summary: `FrontComposerDiagnosticLog.Digest` and `FrontComposerHotPathLog.DigestIdentifier` are two independent digest implementations with different token formats. evidence: HotPath emits `sha256:<16 hex>` (`FrontComposerHotPathLog.cs:588`); the new family emits `sha256:<16 hex>:len:<n>` with different null/empty handling and a 4096-character pre-hash truncation (`FrontComposerDiagnosticLog.cs:1711-1712`). The same value therefore hashes to different tokens across the two families.
status: done 2026-09-22
archived: 2026-11-23
resolution: `FrontComposerLogPseudonymizer` is the single streaming UTF-8/SHA-256 implementation. Correlation paths use its normalized token while generic diagnostic bounding composes its raw hash core and preserves the existing `:len:` shape and prefix limit.
closure_evidence: The Story 11.31 focused behavior/security/governance lane passed 21/21, the generic diagnostic and established hot-path token regressions passed in the 45/45 targeted lane, and the Release solution build completed with zero warnings/errors.
decision: 2026-08-28 Implement requested change — Implement the behavior described by DW-1770 across affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement requested change — Implement the behavior described by DW-1770 across affected contracts and consumers, and add focused regression evidence.

### DW-1861: Add negative candidate-verifier fixtures for assembly, file, and informational version mismatches.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Add negative candidate-verifier fixtures for assembly, file, and informational version mismatches. evidence: The standalone verifier checks all three binary metadata dimensions, but its negative fixture fails earlier on a nuspec mismatch. Removing any binary comparison leaves the existing verifier tests green.
status: done 2026-11-23
archived: 2026-11-23
resolution: independent assembly, file, and informational version failures exercised on the second target assembly in `spec-five-release-package-verification-fixes.md`

### DW-1862: Pin the exact expected primary-assembly paths and copy count in candidate packages.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: eng/verify-candidate-packages.cs
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Pin the exact expected primary-assembly paths and copy count in candidate packages. evidence: `eng/verify-candidate-packages.cs` requires at least one primary assembly per package and rejects duplicate paths, but it does not require the expected multitarget path set or the currently asserted total of ten copies. A package can silently lose a target-framework assembly while verification passes.
status: done 2026-11-23
archived: 2026-11-23
resolution: exact primary assembly paths enforced for all eight candidate packages in `spec-five-release-package-verification-fixes.md`

### DW-1870: Validate symbol-package metadata rather than checking only expected filenames.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 5)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Validate symbol-package metadata rather than checking only expected filenames. evidence: The release-prepublish path verifies binary metadata in `.nupkg` files but treats the expected `.snupkg` filename as sufficient. It does not inspect the symbol package nuspec or its expected symbol/source entry shape, so stale or mismatched symbol bytes can reach later sealing. Owned by the release-compatibility work declared `shared`, not by Story 9.7.
status: done 2026-11-23
archived: 2026-11-23
resolution: symbol identity, archive layout, and portable PDB checksums verified before sealing in `spec-five-release-package-verification-fixes.md`

### DW-1872: Emit the commit-scope report in a machine-readable form for the calling skill.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 6)"), 2026-08-27
location: step-04-review.md
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Emit the commit-scope report in a machine-readable form for the calling skill. evidence: `format_commit_scope_evidence` produces free-form English that `step-04-review.md` must pattern-match to assert classifications, and `json` is imported solely for control escaping. A `--json` or `--report <path>` emission of `CommitScopeEvidence` would let the review workflow assert on `classification` and path labels directly, and would remove the current stdout-notice / stderr-failure interleaving as a parsing concern.
status: done 2026-11-23
archived: 2026-11-23
resolution: Strict mode emits JSON evidence, path labels and failures with the --json option. See `spec-strict-merge-scope-evidence.md`.

### DW-1875: Decide whether an unresolved merge-conflict path should be a hard validation failure.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 6)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Decide whether an unresolved merge-conflict path should be a hard validation failure. evidence: `collect_workspace_evidence` collects unmerged paths into `unresolved` and `collect_reconciled_changed_files` folds them into the changed set, but nothing fails on them, so a run performed mid-merge-conflict exits 0 whenever the conflicted paths happen to be listed in the File List. The evidence then describes a tree that is not in a reviewable state. Human decision 2026-08-25: fix the duplicate reporting now and treat failing closed on conflict as a separate policy decision rather than a review patch, because it is a behavior change with no failing test today and would red-flag anyone running the report mid-rebase.
status: done 2026-11-23
archived: 2026-11-23
resolution: Strict review fails on unresolved Git index entries and reports their paths. See `spec-strict-merge-scope-evidence.md`.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1875, update affected contracts and consumers, and add focused regression evidence.

### DW-1876: Reject duplicate JSON keys in the release compatibility suppression ledger.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 7)"), 2026-08-27
location: eng/release_compatibility.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Reject duplicate JSON keys in the release compatibility suppression ledger. evidence: `eng/release_compatibility.py` loads the policy with the default JSON decoder, so a duplicate top-level or row key silently keeps the last value and can replace a reviewed compatibility-policy field without a validation error. This belongs to the release-compatibility work declared `shared`, not Story 9.7.
status: done 2026-11-23
archived: 2026-11-23
resolution: duplicate JSON keys refused in the suppression ledger and its rows in `spec-five-release-package-verification-fixes.md`

### DW-1877: Restore exact package-and-symbol inventory validation after shared CI packing.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 7)"), 2026-08-27
location: eng/pack_release_packages.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Restore exact package-and-symbol inventory validation after shared CI packing. evidence: The removed `eng/pack_release_packages.py` validation asserted the complete expected `.nupkg` and required `.snupkg` inventory, while `scripts/pack-release-packages.py` now returns after `dotnet pack` without an equivalent postcondition. A successful pack can therefore omit a required symbol package without failing that shared CI path. This belongs to the release-compatibility work declared `shared`, not Story 9.7.
status: done 2026-11-23
archived: 2026-11-23
resolution: shared packer requires the complete root-level package and symbol inventory in `spec-five-release-package-verification-fixes.md`

### DW-1878: Collapse the repeated document scans and the padded section bodies in story parsing.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:1086
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Collapse the repeated document scans and the padded section bodies in story parsing. evidence: `parse_story_metadata` runs the semantic-line scanner four times -- `extract_sections`, `extract_section_headings`, `extract_checked_tasks`, and `scan_semantic_lines` for structural failures -- each discarding what the previous one computed, and `extract_sections` pads bodies to preserve source offsets, so two `## File List` headings 300 lines apart produce a 607-line body. `eng/validate-story-artifacts.py:1086`
status: done 2026-11-23
archived: 2026-11-23
resolution: Story metadata indexes semantic lines once and stores disposition source lines directly. Merging repeated sections no longer pads their bodies. See spec-story-markdown-task-evidence.md.

### DW-1879: Stop building every H1 for a caller that reads only the first.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:769
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Stop building every H1 for a caller that reads only the first. evidence: `markdown_h1_headings` materializes the full H1 list while `extract_story_id` breaks unconditionally after the first element. `eng/validate-story-artifacts.py:769`
status: done 2026-11-23
archived: 2026-11-23
resolution: Story identity uses only the first structural H1. A regression covers an initial heading with no story identity. See spec-story-markdown-task-evidence.md.

### DW-1881: Remove the dead second guard in checked-task collection.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:2111
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Remove the dead second guard in checked-task collection. evidence: `excluded_subsection_level is None` at the task extractor is always true because the preceding branch already continued; it reads as a second guard but is not one. `eng/validate-story-artifacts.py:2111`
status: done 2026-11-23
archived: 2026-11-23
resolution: Checked-task collection applies the review exclusion once before deciding whether the item belongs to the active task section. See spec-story-markdown-task-evidence.md.

### DW-1882: Name the report-delimiter rule at its enforcement point.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:1857
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Name the report-delimiter rule at its enforcement point. evidence: `contains_terminal_control` also returns true for `|`, the report field delimiter, which is neither a terminal control nor covered by its docstring, so the delimiter-escaping contract is undocumented where it is enforced. `eng/validate-story-artifacts.py:1857`
status: done 2026-11-23
archived: 2026-11-23
resolution: Named and documented the shared pipe and control-character check used for paths and report values. See spec-story-scope-evidence-reliability.md.

### DW-1883: Order the report and its failures deterministically under CI buffering.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:458
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Order the report and its failures deterministically under CI buffering. evidence: `main` writes notices to stdout and failures to stderr with no flush between them; when stdout is piped in CI it is block-buffered while stderr is not, so failures can appear before the evidence report they reference. `eng/validate-story-artifacts.py:458`
status: done 2026-11-23
archived: 2026-11-23
resolution: The validator flushes its evidence before writing failures. A combined-stream CLI test verifies their order. See spec-story-scope-evidence-reliability.md.

### DW-1884: Return the most specific classification reason when entries overlap.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:1869
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Return the most specific classification reason when entries overlap. evidence: `classified_path_reason` returns an arbitrary dict-order reason when two classified entries overlap (`a` and `a/b`) instead of the most specific match. `eng/validate-story-artifacts.py:1869`
status: done 2026-11-23
archived: 2026-11-23
resolution: Workspace reports use the exact path or closest matching directory, independent of declaration order. See spec-story-scope-evidence-reliability.md.

### DW-1885: Detect a baseline ref that moves during evidence collection.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:1619
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Detect a baseline ref that moves during evidence collection. evidence: Candidate ref movement is re-checked after collection, but a baseline given as a branch or tag that moves mid-run silently changes the commit range. `eng/validate-story-artifacts.py:1619`
status: done 2026-11-23
archived: 2026-11-23
resolution: Strict validation re-resolves both refs after collecting evidence and reports their original and current commits if they move. See spec-story-scope-evidence-reliability.md.

### DW-1886: Decide whether documented-blocker prose inside an example should still exempt a task.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:638
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Decide whether documented-blocker prose inside an example should still exempt a task. evidence: `extract_sections` builds bodies from the semantic-line scanner, so fenced and indented example content is dropped from `evidence_text`; a story whose only `blocker` mention sits inside such a block loses that exemption, and no test observes the old or new behavior. `eng/validate-story-artifacts.py:638`
status: done 2026-11-23
archived: 2026-11-23
resolution: The operator reference and regressions distinguish blocker evidence in ordinary prose from fenced and indented examples. See spec-story-markdown-task-evidence.md.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1886, update affected contracts and consumers, and add focused regression evidence.

### DW-1887: Report an unsupported git version as a tooling prerequisite.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: eng/validate-story-artifacts.py:1276
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Report an unsupported git version as a tooling prerequisite. evidence: `canonical_commit` passes `--end-of-options` unconditionally; on git < 2.24 this surfaces as an opaque "git failure while resolving baseline ref" rather than a prerequisite message. `eng/validate-story-artifacts.py:1276`
status: done 2026-11-23
archived: 2026-11-23
resolution: Revision lookup checks for Git versions older than 2.30, the first release with rev-parse --end-of-options. See `spec-strict-merge-scope-evidence.md`.

### DW-1888: Reconcile merge-commit content that belongs to neither parent.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 8)"), 2026-08-27
location: Directory.Packages.props
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Reconcile merge-commit content that belongs to neither parent. evidence: Merge commits are appended to `merges` and skipped before path collection, so conflict resolutions and evil merges never enter classification or File List reconciliation. Both merges in Story 9.7's own range are clean, so nothing is currently mis-attributed, but 9 of the last 60 merges in this repository carry combined-diff content touching `Directory.Packages.props`, `CiGovernanceTests.cs`, `sprint-status.yaml`, and release test files. The fix must read the combined diff (`git diff-tree --cc`), which is empty for a clean merge and yields only neither-parent content; `git diff-tree -m` is the wrong tool because it diffs against each parent and would flood classification with every path in the merged branch. `eng/validate-story-artifacts.py:1506`
status: done 2026-11-23
archived: 2026-11-23
resolution: Combined-diff paths on merge rows participate in classification and File List reconciliation. See `spec-strict-merge-scope-evidence.md`.

### DW-1889: Decide what a disposition declared on a merge SHA should mean.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 9)"), 2026-08-27
location: eng/validate-story-artifacts.py:1506
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Decide what a disposition declared on a merge SHA should mean. evidence: A `shared` or `process` declaration whose SHA is a merge is accepted by the parser, passes the in-range staleness check, and is rendered on the merge row as `disposition=...`, but merges are never path-reconciled, so the declaration changes nothing. It reads as an effective exception while being inert. Either reject a disposition on a merge, or give it meaning once merge reconciliation exists -- the two decisions are coupled, so this waits on the merge-reconciliation entry above. `eng/validate-story-artifacts.py:1506`
status: done 2026-11-23
archived: 2026-11-23
resolution: Shared and process declarations classify nonmatching merge resolutions. A declaration on a pathless merge fails validation. See `spec-strict-merge-scope-evidence.md`.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1889, update affected contracts and consumers, and add focused regression evidence.

### DW-1894: The permissive direction of `is_accepted_extra_reason` (`eng/validate-story-artifacts.py:2040`) is unpinned: forcing it to `return False` leaves all 175 tests green, so no test exercises a listed path exempted by a reason containing `unrelated`, `pre-existing`, `exception` or `blocker`. Only the strict direction is covered. Pre-existing.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-26)"), 2026-08-27
location: eng/validate-story-artifacts.py:2040
reason: The permissive direction of `is_accepted_extra_reason` (`eng/validate-story-artifacts.py:2040`) is unpinned: forcing it to `return False` leaves all 175 tests green, so no test exercises a listed path exempted by a reason containing `unrelated`, `pre-existing`, `exception` or `blocker`. Only the strict direction is covered. Pre-existing.
status: done 2026-11-23
archived: 2026-11-23
resolution: A CLI fixture accepts unchanged File List entries with each of the four reasons identified in this item. See spec-story-scope-evidence-reliability.md.

### DW-1937: The fail-closed render-tree check accepts nonliteral sequence expressions that contain no increment or decrement.
origin: spec-deferred 2745e2ffd46d
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:182
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: The text gate and syntax walk detect ++/-- nodes only, so seq, seq + 1, or GetSequence() can pass. The deferred bundle was limited to comment trivia around increment expressions, and this broader gap predates it.
status: done 2026-11-22
archived: 2026-11-23
resolution: The emitter checks every discovered sequence expression for an integer literal. See `spec-five-render-tree-sequence-deferrals.md`.

### DW-1938: The governed render-tree method catalog omits AddComponentParameter.
origin: spec-deferred f3db81064974
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:52
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: The pinned framework exposes RenderTreeBuilder.AddComponentParameter(int sequence, string name, object? value), while SequenceMethodNames and the masking helper omit it. No SourceTools emitter currently calls it, so this is a pre-existing future-coverage gap.
status: done 2026-11-22
archived: 2026-11-23
resolution: The shared render-tree catalog includes AddComponentParameter. See `spec-five-render-tree-sequence-deferrals.md`.

### DW-1939: GeneratedRenderTreeText can mask the numeric prefix of a runtime arithmetic expression.
origin: spec-deferred 19719ee54ab0
location: tests/Hexalith.FrontComposer.SourceTools.Tests/GeneratedRenderTreeText.cs:25
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: SequenceArgumentPattern has no delimiter after its digit run, so AddContent(12 + seq, ...) becomes AddContent(# + seq, ...). This pre-existing test-helper behavior is outside the four ledger boundaries.
status: done 2026-11-22
archived: 2026-11-23
resolution: The snapshot helper masks parsed integer literals and preserves runtime expressions. See `spec-five-render-tree-sequence-deferrals.md`.

### DW-1942: Named render-tree sequence arguments can evade the positional first-argument scan.
origin: spec-deferred 12d8822fcb18
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:199
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: C# permits named arguments to be reordered, while FindRuntimeSequenceArgument inspects syntax argument zero rather than the parameter named sequence. Current emitters use positional calls, making this a pre-existing low-risk gap.
status: done 2026-11-22
archived: 2026-11-23
resolution: The scanner resolves the explicitly named sequence before considering positional arguments. See `spec-five-render-tree-sequence-deferrals.md`.

### DW-1943: GeneratedLogMethodEmitter does not validate the emitted LogLevel member name.
origin: spec-deferred 0f4a4c789ccd
location: src/Hexalith.FrontComposer.SourceTools/Emitters/GeneratedLogMethodEmitter.cs:111
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: level is appended directly as LogLevel.<value>, so a malformed internal caller value would emit invalid semantic C# after other validation. All current call sites use controlled literals; this was not part of DW-688.
status: done 2026-11-22
archived: 2026-11-23
resolution: Validate generated logging levels against the defined LogLevel member names before emission.

### DW-1944: Generated logging parameter names and type strings remain unvalidated before output mutation.
origin: spec-deferred 109b1834a076
location: src/Hexalith.FrontComposer.SourceTools/Emitters/GeneratedLogMethodEmitter.cs:126
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: Keywords, duplicate names, logger/exception collisions, or malformed type strings can still produce uncompilable generated members. Current call sites are internal controlled literals, and this broader pre-existing input contract was not part of DW-688.
status: done 2026-11-22
archived: 2026-11-23
resolution: Validate logging parameter names, collisions, and type syntax before writing any generated output.

### DW-1946: Concurrent SourceTypeNameFormatter changes retain top-level array nullability despite the documented non-nullable assignment-type contract.
origin: spec-deferred 50926467b839
location: src/Hexalith.FrontComposer.SourceTools/Parsing/SourceTypeNameFormatter.cs:35
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: Format passes includeNullableAnnotation:false, but the array branch ignores the flag and records the outer array annotation. DomainModel documents SourceTypeName as non-nullable; the formatter work was committed independently during this run.
status: done 2026-11-22
archived: 2026-11-23
resolution: Omit top-level array nullability while preserving nested nullable annotations and array ranks.

### DW-1947: Concurrent command-renderer changes suppress obsolete warnings across the entire generated file.
origin: spec-deferred e28ac3a5dba4
location: src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs:30
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: The new CS0612/CS0618 pragma begins after #nullable and restores at end of file, so unrelated obsolete API use in generated code can be hidden. This separately committed parser/renderer work is outside the four-entry bundle.
status: done 2026-11-23
archived: 2026-11-23
resolution: Scope CS0612 and CS0618 suppression to typed prefill in the generated command renderer.

### DW-1948: Generated OnStateChanged handlers have no disposed guard, so a state notification racing teardown can still reach InvokeAsync(StateHasChanged).
origin: spec-deferred 5039cc96e10a
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1060
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: Both the grid and non-grid OnStateChanged bodies call InvokeAsync unconditionally, and Dispose unsubscribes only after claiming the guard. The window predates this bundle: the unsubscribe order is unchanged and the discarded Task makes any ObjectDisposedException unobserved. Only OnNewItemIndicatorsChanged carries a Volatile.Read guard.
status: done 2026-11-23
archived: 2026-11-23
resolution: Guard grid and non-grid state change callbacks before scheduling and inside the renderer callback.

### DW-1949: The fail-closed render-tree gate's decrement arm is exercised by no test.
origin: spec-deferred 2c74f33ff97a
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:188
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: No SourceTools test feeds a decrement sequence argument through AssignLiteralsOrFail, so the '--' half of both the text gate and the Post/PreDecrementExpression walk is unpinned. This is pre-existing: the retired HasIncrementInFirstArgumentPosition prefilter also scanned '--' and was equally uncovered. One theory row on the existing AssignLiteralsOrFail tests would close it.
status: done 2026-11-23
archived: 2026-11-23
resolution: Verify prefix and postfix decrement sequence arguments both fail generation.

### DW-1950: Concurrent soft-fail arm assertions hardcode a bare LF and fail on a CRLF test host.
origin: spec-deferred 81de6011a523
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Integration/CommandRendererStaticAssignmentTests.cs:178
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: CommandRendererStaticAssignmentTests compares SliceCase(...).Trim() against a literal 'case "X":\n return false;', while CommandRendererEmitter builds that arm with StringBuilder.AppendLine (Environment.NewLine) and SliceCase does no normalization. Green on Linux, red on Windows. The assertions belong to the independently committed prefill refactor.
status: done 2026-11-22
archived: 2026-11-23
resolution: Normalize generated fallback arm line endings before exact assertions and verify LF and CRLF.

### DW-1951: Concurrent top-level nullable-annotation suppression in SourceTypeNameFormatter is pinned by no test.
origin: spec-deferred ee19f2780b9a
location: src/Hexalith.FrontComposer.SourceTools/Parsing/SourceTypeNameFormatter.cs:35
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: Format now passes includeNullableAnnotation:false, but every fixture asserting an annotated SourceTypeName is an array or inner-generic shape that routes around the flag, and no fixture declares a top-level annotated reference type. Restoring the previous default leaves the whole suite green. A 'public string? Note' property asserting SourceTypeName == "global::System.String" would settle it. Committed independently during this run.
status: done 2026-11-22
archived: 2026-11-23
resolution: Pin the unannotated assignment type for a nullable scalar in the parser and compiled renderer.

### DW-1952: The concurrent HFC1016 documentation shows one of three emitted message variants.
origin: spec-deferred ee258b6ac725
location: docs/diagnostics/HFC1016.md
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: CommandParser emits "has no public setter", "is declared with an 'init' accessor", and "has a non-public setter", but the corrected example documents only the first, and the page does not describe where the diagnostic points for a member that comes from metadata rather than source. The doc edit belongs to the independently committed prefill refactor.
status: done 2026-11-23
archived: 2026-11-23
resolution: Document all three HFC1016 messages and where inherited metadata diagnostics appear.

### DW-1953: The direct literal-sequence test gate recognizes only identifier postfix-increment arguments and can miss other runtime expressions.
origin: spec-deferred 44c1ff2eca18
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/RenderTreeSequenceRewriterTests.cs:505
source_spec: `spec-source-generator-regression-coverage.md`
severity: medium
reason: RenderTreeSequenceRewriterTests.RuntimeSequenceArgumentPattern matches an identifier followed by ++. Bare identifiers, prefix increments, decrements, arithmetic, and method calls can therefore pass this test-only gate. This limitation predates the bundle; production emission still runs AssignLiteralsOrFail, and every current badge/expand output passed the gate and Debug/Release parsing.
status: done 2026-11-22
archived: 2026-11-23
resolution: The direct generated-output guard checks parsed sequence arguments in Debug and Release. See `spec-five-render-tree-sequence-deferrals.md`.

### DW-1958: epics.md story-status prose is stale repo-wide for Epic 11 and the retro trail still lists the analyzer-seal finding
origin: code review of spec-11-26-analyzer-identifier-inventory-reconciliation.md (2026-09-15)
location: _bmad-output/planning-artifacts/epics.md:2392
source_spec: `_bmad-output/implementation-artifacts/spec-11-26-analyzer-identifier-inventory-reconciliation.md`
severity: low
reason: summary: `epics.md` carries `**Status:** backlog.` for Stories 11.20-11.26 while `sprint-status.yaml` records 11.20-11.25 as `done`, and `epic-11-retro-2026-09-10.md` still lists "analyzer identifier-seal drift" among the findings behind its Rejected acceptance verdict. evidence: a status comparison across Epic 11 shows `epics.md` says `backlog` for every story from 11.20 onward while sprint-status has 11.20-11.25 `done`; stories 11.0-11.19 carry no Status line at all. This is pre-existing repo-wide planning-snapshot staleness that Story 11.26 neither introduced nor worsened - 11.26 is consistent with its five completed predecessors - so `sprint-status.yaml` is the de facto single source of truth. Owned by E11R-AI-8 / Story 11.32 (Epic 11 artifact integrity enforcement), which exists to make exactly this class of metadata contradiction fail closed.
status: done 2026-09-22
archived: 2026-11-23
resolution: Story 11.32 synchronized the maintained Epic 11 planning statuses with the sprint ledger while preserving the rejected 2026-09-10 retrospective as immutable historical evidence.

### DW-1979: Reconcile Story 11.27 tracking to its owner-approved state
origin: code review of spec-update-latest-submodules-and-package-versions.md (2026-09-18)
location: _bmad-output/implementation-artifacts/sprint-status.yaml
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-submodules-and-package-versions.md`
severity: medium
reason: summary: The dependency-update baseline includes Story 11.27 changing from done/review to in-progress through externally advanced root commit f20a1fc73c6c9be184b6a10949b54799e978e3cb. evidence: The dependency-update worktree did not author that tracking change and could not overwrite concurrent user history; the Story 11.27 owner must reconcile it.
status: done 2026-09-18
archived: 2026-11-23
resolution: Story 11.27 completed its one-shot implementation and review workflow; its spec is done and sprint status is review.

### DW-1970: Reconcile the unchecked completion-patch checklist with its delivered state
origin: Blind Hunter review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-17)
location: _bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: The final Blind Hunter review confirmed the implementation and verification completed the listed patches while their historical checklist remains unchecked. evidence: The review workflow routes fixes to the spec under review to deferred work.
status: done 2026-09-22
archived: 2026-11-23
resolution: Story 11.32 checked the delivered Story 11.27 review patches against their recorded completion and verification evidence; no new delivery was claimed.

### DW-1981: Field DisplayName still treats whitespace as an explicit label
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18, chunk 1)
location: src/Hexalith.FrontComposer.SourceTools/Transforms/CommandFormTransform.cs:53
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: Command-level `[Display(Name)]` now uses `IsNullOrWhiteSpace` plus `Trim()`, but field mapping still uses `IsNullOrEmpty` for `hasExplicitDisplay` and `ResolveLabel`. evidence: `CommandFormTransform.cs:53-54` and `:88-90`; `RazorModelTransform.cs:343-344` is the same field path. Pre-existing; this story did not change field labels. Settled by applying the same trim/fallback to property display names, or by leaving field labels on the original empty-string rule.
status: done 2026-11-23
archived: 2026-11-23
resolution: Trim nonblank form-field and projection-column display names and fall back for blank values.

### DW-669: `ExceptionGuard.IsFatal` does not unwrap wrapped process-fatal exceptions

status: done 2026-11-24
archived: 2026-11-29
resolution: Duplicate heading for DW-1609, completed in the same change

### DW-670: Fatal-guard governance test does not flag a filterless `catch (Exception)`

status: done 2026-11-24
archived: 2026-11-29
resolution: Duplicate heading for DW-1610, completed in the same change

### DW-702: `FormatLabel` indexes `parts[0]`/`parts[1]` after a space-split with `RemoveEmptyEntries` and no length check; malformed public inputs (e.g. a lone space) can `IndexOutOfRangeException`. Normalize already enforces two chord parts for registered bindings.

origin: migrated from legacy ledger ("Deferred from: code review of 11-21-recommended-analyzer-product-and-generator-burndown.md chunk 2 (2026-08-08)"), 2026-08-27
location: FormatLabel
reason: `FormatLabel` indexes `parts[0]`/`parts[1]` after a space-split with `RemoveEmptyEntries` and no length check; malformed public inputs (e.g. a lone space) can `IndexOutOfRangeException`. Normalize already enforces two chord parts for registered bindings.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reject malformed chord labels with an argument error.

### DW-703: `CommandTestDataBuilder` / `ProjectionTestDataBuilder` `GetProperty` accepts any `MemberExpression` (nested access / boxed value-type Convert shapes fail opaquely); `Build` does not check `CanWrite`; `BuildMany` NREs on a null configure callback. File split + CA1000 SuppressMessage did not introduce these.

origin: migrated from legacy ledger ("Deferred from: code review of 11-21-recommended-analyzer-product-and-generator-burndown.md chunk 2 (2026-08-08)"), 2026-08-27
location: CommandTestDataBuilder
reason: `CommandTestDataBuilder` / `ProjectionTestDataBuilder` `GetProperty` accepts any `MemberExpression` (nested access / boxed value-type Convert shapes fail opaquely); `Build` does not check `CanWrite`; `BuildMany` NREs on a null configure callback. File split + CA1000 SuppressMessage did not introduce these.
status: done 2026-11-24
archived: 2026-11-29
resolution: Validate builder selectors, values, and batch callbacks.

### DW-704: `CommandServiceExtensions.DispatchAsync` CA1510-modernized only `commandService`; `command` remains unchecked at the extension boundary.

origin: migrated from legacy ledger ("Deferred from: code review of 11-21-recommended-analyzer-product-and-generator-burndown.md chunk 2 (2026-08-08)"), 2026-08-27
location: CommandServiceExtensions.DispatchAsync
reason: `CommandServiceExtensions.DispatchAsync` CA1510-modernized only `commandService`; `command` remains unchecked at the extension boundary.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reject null command arguments before lifecycle dispatch.

### DW-705: `FrontComposerRegistryExtensions.HasFullPageRoute` / `IsCommandWritable` gained `registry` null checks but still forward unchecked `commandTypeName`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-21-recommended-analyzer-product-and-generator-burndown.md chunk 2 (2026-08-08)"), 2026-08-27
location: FrontComposerRegistryExtensions.HasFullPageRoute
reason: `FrontComposerRegistryExtensions.HasFullPageRoute` / `IsCommandWritable` gained `registry` null checks but still forward unchecked `commandTypeName`.
status: done 2026-11-24
archived: 2026-11-29
resolution: Decline blank names before calling optional registry interfaces.

### DW-789: Contract-level `[Description]` not modeled in baseline schema [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs`] — Only property-level `Description` is compared today; type-level `[Description]` feeding MCP descriptor metadata would be silently ignored on change. Source: auditor. Reconciliation: Row: DW-0058; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs
reason: **DEF-9-1A-4 — Contract-level `[Description]` not modeled in baseline schema** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs`] — Only property-level `Description` is compared today; type-level `[Description]` feeding MCP descriptor metadata would be silently ignored on change. Source: auditor. Reconciliation: Row: DW-0058; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-29
archived: 2026-11-29
resolution: Opt-in v1 baseline descriptions detect type-level additions, changes, and removals without changing generated bytes or requiring legacy baselines to opt in. Implementation 3b2125f8.

### DW-798: Test name `Resolver_DefaultProviderReturnsFalseUntilD3MaterializesBaselines` leaks internal decision identifier D3 [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1041`] — Once D3 lands and the default provider materializes baselines, the inverted assertion needs flipping or the test rename. Should be expressed in behavioral terms (e.g. `Resolver_WithoutHostRegistration_ReturnsFalse`). Owner: Rename when D3 lands. Sources: blind+auditor. Reconciliation: Row: DW-0067; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1041
reason: **DEF-CK4-1 — Test name `Resolver_DefaultProviderReturnsFalseUntilD3MaterializesBaselines` leaks internal decision identifier D3** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaBaselineResolverTests.cs:1041`] — Once D3 lands and the default provider materializes baselines, the inverted assertion needs flipping or the test rename. Should be expressed in behavioral terms (e.g. `Resolver_WithoutHostRegistration_ReturnsFalse`). **Owner:** Rename when D3 lands. Sources: blind+auditor. Reconciliation: Row: DW-0067; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Verify unavailable snapshots without a host baseline provider

### DW-799: `RenderContractAdapterTests` asserts `MaxCharacters > 0` but does not pin the tied options member [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/RenderContractAdapterTests.cs:747-761`] — AC9 demands bounds pulled from `FrontComposerMcpOptions` / `SkillResourceReadOptions`. Already deferred via chunk-2 spec line 202 ("render-contract semantics follow-up"). Owner: v1.x render-contract semantics. Sources: blind+auditor. Reconciliation: Row: DW-0068; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/RenderContractAdapterTests.cs:747-761
reason: **DEF-CK4-2 — `RenderContractAdapterTests` asserts `MaxCharacters > 0` but does not pin the tied options member** [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/RenderContractAdapterTests.cs:747-761`] — AC9 demands bounds pulled from `FrontComposerMcpOptions` / `SkillResourceReadOptions`. Already deferred via chunk-2 spec line 202 ("render-contract semantics follow-up"). **Owner:** v1.x render-contract semantics. Sources: blind+auditor. Reconciliation: Row: DW-0068; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Verify all four Markdown bounds reflect the configured options.

### DW-800: `SchemaFixtureCatalogTests.LocateFixtureDirectory` walks `AppContext.BaseDirectory` upward [`tests/Hexalith.FrontComposer.SourceTools.Tests/Schema/SchemaFixtureCatalogTests.cs:2073-2084`] — Same fragility as chunk-1 lesson at story line 145. csproj does not declare `<Content Include="Schema/Fixtures/*.json" CopyToOutputDirectory="..."/>`. Works in CI today. Owner: Add `<Content Include>` when first packaged-test-run lands. Sources: blind+auditor. Reconciliation: Row: DW-0069; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Schema/SchemaFixtureCatalogTests.cs:2073-2084
reason: **DEF-CK4-3 — `SchemaFixtureCatalogTests.LocateFixtureDirectory` walks `AppContext.BaseDirectory` upward** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Schema/SchemaFixtureCatalogTests.cs:2073-2084`] — Same fragility as chunk-1 lesson at story line 145. csproj does not declare `<Content Include="Schema/Fixtures/*.json" CopyToOutputDirectory="..."/>`. Works in CI today. **Owner:** Add `<Content Include>` when first packaged-test-run lands. Sources: blind+auditor. Reconciliation: Row: DW-0069; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Copy the fixture catalog and load it directly from the test output

### DW-804: Truncation `[Theory]` covers budgets 1-3 but not 0 / 25 boundary [`tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/SchemaMigrationDeltaTruncationTests.cs:45-73`] — P-48 fired at `maxDeltaCount=1` (tested). No coverage for invalid `=0` (see DEF-C2) or boundary `=25`. Owner: Add when next budget bug class shows up. Sources: blind+edge. Reconciliation: Row: DW-0073; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/SchemaMigrationDeltaTruncationTests.cs:45-73
reason: **DEF-CK4-7 — Truncation `[Theory]` covers budgets 1-3 but not 0 / 25 boundary** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/SchemaMigrationDeltaTruncationTests.cs:45-73`] — P-48 fired at `maxDeltaCount=1` (tested). No coverage for invalid `=0` (see DEF-C2) or boundary `=25`. **Owner:** Add when next budget bug class shows up. Sources: blind+edge. Reconciliation: Row: DW-0073; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Assert zero is rejected and the default reports exactly 25 entries with the correct truncation boundary

### DW-812: `Manifest(...)` factory couples test fixture to literal hint prefix via `StartsWith` checks [`tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandInvokerSchemaGateTests.cs:113-117`, `ProjectionReaderSchemaGateTests.cs:417-422`] — Opaque indirection. Future readers must trace the prefix-matching logic. Owner: Refactor to explicit scenario enum / parameter on next test refactor cycle. Sources: blind+auditor. Reconciliation: Row: DW-0081; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandInvokerSchemaGateTests.cs:113-117
reason: **DEF-CK4-15 — `Manifest(...)` factory couples test fixture to literal hint prefix via `StartsWith` checks** [`tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandInvokerSchemaGateTests.cs:113-117`, `ProjectionReaderSchemaGateTests.cs:417-422`] — Opaque indirection. Future readers must trace the prefix-matching logic. **Owner:** Refactor to explicit scenario enum / parameter on next test refactor cycle. Sources: blind+auditor. Reconciliation: Row: DW-0081; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Set fingerprints independently and prove exact and host-baseline additive invocation paths

### DW-814: Partial P-8 application on `SchemaFingerprintTransform.Normalize` [`src/Hexalith.FrontComposer.SourceTools/Transforms/SchemaFingerprintTransform.cs:281-286`] — Parent P-8 ledger entry mandates BOM (U+FEFF) + ZWSP (U+200B) + ZWNJ (U+200C) + ZWJ (U+200D) stripping alongside U+2028/U+2029 normalization, applied symmetrically to both `Contracts/SchemaFingerprintContracts.NormalizeScalar` AND `SourceTools/SchemaFingerprintTransform.Normalize`. Chunk 3 added only the U+2028/U+2029 half to the SourceTools side; Contracts side has the full P-8 already. Practical risk is bounded — SourceTools inputs are C# attribute / type / docstring strings parsed by Roslyn syntax trees, where the C# lexer rules disallow BOM/ZWSP inside identifiers — but XML doc comments and attribute string-literal arguments could theoretically carry zero-width characters. Owner: extend Normalize when the next zero-width-related determinism finding lands, OR document the deferral rationale in a code comment. Sources: auditor. Reconciliation: Row: DW-0083; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 3 (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Transforms/SchemaFingerprintTransform.cs:281-286
reason: **DEF-CK3-1 — Partial P-8 application on `SchemaFingerprintTransform.Normalize`** [`src/Hexalith.FrontComposer.SourceTools/Transforms/SchemaFingerprintTransform.cs:281-286`] — Parent P-8 ledger entry mandates BOM (U+FEFF) + ZWSP (U+200B) + ZWNJ (U+200C) + ZWJ (U+200D) stripping alongside U+2028/U+2029 normalization, applied symmetrically to both `Contracts/SchemaFingerprintContracts.NormalizeScalar` AND `SourceTools/SchemaFingerprintTransform.Normalize`. Chunk 3 added only the U+2028/U+2029 half to the SourceTools side; Contracts side has the full P-8 already. Practical risk is bounded — SourceTools inputs are C# attribute / type / docstring strings parsed by Roslyn syntax trees, where the C# lexer rules disallow BOM/ZWSP inside identifiers — but XML doc comments and attribute string-literal arguments could theoretically carry zero-width characters. **Owner:** extend Normalize when the next zero-width-related determinism finding lands, OR document the deferral rationale in a code comment. Sources: auditor. Reconciliation: Row: DW-0083; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Document preservation of zero-width input under the published blob v1 algorithm

### DW-816: `TruncatePath` does not normalize lone low surrogates [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:255-257`] — Fix only handles a high surrogate at `path[cut - 1]`; a lone low surrogate (malformed UTF-16) at the same position passes through unchanged. Internal path values come from `nameof(...)` and field-name concatenation today and cannot contain malformed UTF-16. Defense-in-depth follow-up if path sources ever broaden to user input. Owner: v1.x defense-in-depth. Sources: blind. Reconciliation: Row: DW-0085; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group C (2026-05-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:255-257
reason: **DEF-C1 — `TruncatePath` does not normalize lone low surrogates** [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:255-257`] — Fix only handles a high surrogate at `path[cut - 1]`; a lone low surrogate (malformed UTF-16) at the same position passes through unchanged. Internal path values come from `nameof(...)` and field-name concatenation today and cannot contain malformed UTF-16. Defense-in-depth follow-up if path sources ever broaden to user input. **Owner:** v1.x defense-in-depth. Sources: blind. Reconciliation: Row: DW-0085; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Remove a malformed retained surrogate suffix and preserve complete pairs

### DW-817: `maxDeltaCount = 1` boundary loses all real findings [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:33,145`] — Validation rejects `<= 0` only. With `maxDeltaCount = 1`, `Take(0)` keeps no real deltas; result contains only the `Truncated` marker. Default is `25` and no production caller passes `1`; harden by adding a floor of `2`. Owner: v1.x hardening. Sources: blind+edge. Reconciliation: Row: DW-0086; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group C (2026-05-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:33
reason: **DEF-C2 — `maxDeltaCount = 1` boundary loses all real findings** [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:33,145`] — Validation rejects `<= 0` only. With `maxDeltaCount = 1`, `Take(0)` keeps no real deltas; result contains only the `Truncated` marker. Default is `25` and no production caller passes `1`; harden by adding a floor of `2`. **Owner:** v1.x hardening. Sources: blind+edge. Reconciliation: Row: DW-0086; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-29
archived: 2026-11-29
resolution: Small delta budgets retain a concrete finding and keep the overflow signal on IsTruncated. Larger budgets retain existing markers. Implementation 2fa9b203.

### DW-833: ReadInt overflow defensive test [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:1011-1022`] — `int.TryParse` already returns false on overflow and a diagnostic is emitted; add explicit unit test for `2147483648`. Owner: v1.x parser hardening. Sources: edge. Reconciliation: Row: DW-0102; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-5-skill-corpus-and-build-time-agent-support (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:1011-1022
reason: **DEF-4 — ReadInt overflow defensive test** [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:1011-1022`] — `int.TryParse` already returns false on overflow and a diagnostic is emitted; add explicit unit test for `2147483648`. **Owner:** v1.x parser hardening. Sources: edge. Reconciliation: Row: DW-0102; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Assert the parser accepts Int32.MaxValue and rejects the first overflowing value

### DW-835: Diagnostic message `Source` field carries raw paths; latent leakage if logged unsanitized [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:737-741`] — No current consumer logs `snapshot.Diagnostics` to a tenant-facing channel; document the contract. Owner: v1.x telemetry contract. Sources: edge. Reconciliation: Row: DW-0104; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-5-skill-corpus-and-build-time-agent-support (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:737-741
reason: **DEF-6 — Diagnostic message `Source` field carries raw paths; latent leakage if logged unsanitized** [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:737-741`] — No current consumer logs `snapshot.Diagnostics` to a tenant-facing channel; document the contract. **Owner:** v1.x telemetry contract. Sources: edge. Reconciliation: Row: DW-0104; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Document redaction at tenant and agent boundaries for diagnostic sources, messages, and startup exceptions

### DW-836: Frozen-set Ordinal trim contract [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:674-697`] — Lookup keys must be `.Trim()`'d before frozen-set comparison; document the parse-time-trim invariant. Owner: Story 8-5 follow-up doc. Sources: blind. Reconciliation: Row: DW-0105; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-5-skill-corpus-and-build-time-agent-support (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:674-697
reason: **DEF-7 — Frozen-set Ordinal trim contract** [`src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpus.cs:674-697`] — Lookup keys must be `.Trim()`'d before frozen-set comparison; document the parse-time-trim invariant. **Owner:** Story 8-5 follow-up doc. Sources: blind. Reconciliation: Row: DW-0105; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Documented why the parser normalizes whitespace before exact ordinal key validation and duplicate detection.

### DW-843: `IsMalformedResourceUri` validates only Scheme + Host [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:112-123`] — Percent-encoded control bytes and bidi overrides survive parsing; registry exact-match makes this safe today but the malformed-URI contract is narrower than docs imply. Owner: v1.x URI-parsing audit. Sources: blind+edge. Reconciliation: Row: DW-0112; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:112-123
reason: **R2-D5 — `IsMalformedResourceUri` validates only Scheme + Host** [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:112-123`] — Percent-encoded control bytes and bidi overrides survive parsing; registry exact-match makes this safe today but the malformed-URI contract is narrower than docs imply. **Owner:** v1.x URI-parsing audit. Sources: blind+edge. Reconciliation: Row: DW-0112; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reject literal and percent-encoded controls before lookup and omit unsafe descriptor URIs from discovery. Lookup uses the original URI without canonicalization.

### DW-844: `LooksLikeLinkOrCommand` does not detect bidi-prefixed slash commands [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:332-362`] — Inline-`/` check requires `char.IsWhiteSpace` on the preceding char; bidi formatters (`‎`, `‏`) bypass that. Suggestions still go through redaction so impact is limited. Owner: v1.x untrusted-text contract hardening. Sources: edge. Reconciliation: Row: DW-0113; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:332-362
reason: **R2-D6 — `LooksLikeLinkOrCommand` does not detect bidi-prefixed slash commands** [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:332-362`] — Inline-`/` check requires `char.IsWhiteSpace` on the preceding char; bidi formatters (`‎`, `‏`) bypass that. Suggestions still go through redaction so impact is limited. **Owner:** v1.x untrusted-text contract hardening. Sources: edge. Reconciliation: Row: DW-0113; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Account for bidi controls when identifying the start of a slash command in an empty-state suggestion. Ordinary labels with embedded slashes still render.

### DW-845: Bearer regex over-redacts plain prose like "Bearer authentication required" [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:436-439`] — Defense-in-depth false-positive; less harmful than a false-negative. Track as known trade-off. Owner: v1.x redaction policy review. Sources: edge. Reconciliation: Row: DW-0114; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:436-439
reason: **R2-D7 — Bearer regex over-redacts plain prose like "Bearer authentication required"** [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:436-439`] — Defense-in-depth false-positive; less harmful than a false-negative. Track as known trade-off. **Owner:** v1.x redaction policy review. Sources: edge. Reconciliation: Row: DW-0114; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Documented conservative bearer redaction and its effect on ordinary prose in the renderer API remarks.

### DW-846: `BoundDocument` defensive clamp may split a surrogate pair from an operator-supplied marker containing emoji at trim boundary [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:629-631`] — Extremely narrow edge case; requires hostile marker text. Owner: v1.x marker-validation hardening. Sources: edge. Reconciliation: Row: DW-0115; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:629-631
reason: **R2-D8 — `BoundDocument` defensive clamp may split a surrogate pair from an operator-supplied marker containing emoji at trim boundary** [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:629-631`] — Extremely narrow edge case; requires hostile marker text. **Owner:** v1.x marker-validation hardening. Sources: edge. Reconciliation: Row: DW-0115; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Bound the document before appending its complete marker. Tests cover a non-BMP marker and a surrogate cut in the heading, with and without a marker in the input document.

### DW-847: Visibility gate captive-dependency risk if reader is resolved from root scope [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:18,182-192`] — Reader is registered scoped (`TryAddScoped` line 38 of extensions); only triggers under host misconfiguration. Owner: v1.x hosting docs. Sources: blind. Reconciliation: Row: DW-0116; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:18
reason: **R2-D9 — Visibility gate captive-dependency risk if reader is resolved from root scope** [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpProjectionReader.cs:18,182-192`] — Reader is registered scoped (`TryAddScoped` line 38 of extensions); only triggers under host misconfiguration. **Owner:** v1.x hosting docs. Sources: blind. Reconciliation: Row: DW-0116; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Documented the reader's request scope and scope validation for custom hosts. Existing hosting tests cover scoped registration.

### DW-848: `Render_DocumentBudgetTooSmallForMarker` boundary at `budget == 1` not pinned [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs`] — Existing tests pin `budget <= 0` throws; an exact `budget == 1` regression test would tighten the contract. Owner: v1.x renderer-bounds hardening. Sources: edge. Reconciliation: Row: DW-0117; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4a-projection-rendering-sanitized-taxonomy-and-snapshot pass 2 (2026-05-04)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs
reason: **R2-D10 — `Render_DocumentBudgetTooSmallForMarker` boundary at `budget == 1` not pinned** [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs`] — Existing tests pin `budget <= 0` throws; an exact `budget == 1` regression test would tighten the contract. **Owner:** v1.x renderer-bounds hardening. Sources: edge. Reconciliation: Row: DW-0117; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Pinned a one-character configured document cap and the distinct case where exactly one character remains after budgeting for the marker.

### DW-850: `Humanize` doesn't preserve consecutive uppercase runs (`IDFraud` → `I D Fraud`) [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:329-345`] — Inserts a space before every uppercase char after non-whitespace; acronyms become space-separated. Quality-of-life rather than spec violation. Owner: v1.x label-quality polish. Sources: blind. Reconciliation: Row: DW-0119; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents (2026-05-03)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:329-345
reason: **DF8.4-1 — `Humanize` doesn't preserve consecutive uppercase runs (`IDFraud` → `I D Fraud`)** [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:329-345`] — Inserts a space before every uppercase char after non-whitespace; acronyms become space-separated. Quality-of-life rather than spec violation. **Owner:** v1.x label-quality polish. Sources: blind. Reconciliation: Row: DW-0119; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Preserve uppercase acronym runs in Markdown labels and split at the start of the following word. Regression tests cover acronyms, acronym plurals, and ordinary PascalCase.

### DW-854: `AppendEmptyState` lowercases plural label fallback via `ToLowerInvariant()` [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:234-237`] — "GDPR exports" → "gdpr exports"; an LLM may quote the lowered form back. Currently the only fallback is `descriptor.Title.ToLowerInvariant()`; correct fix is to either preserve case or require non-empty `EntityPluralLabel` upstream. Owner: Locale/proper-noun handling, paired with localization follow-up. Sources: edge. Reconciliation: Row: DW-0123; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents (2026-05-03)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:234-237
reason: **DF8.4-5 — `AppendEmptyState` lowercases plural label fallback via `ToLowerInvariant()`** [`src/Hexalith.FrontComposer.Mcp/Rendering/McpMarkdownProjectionRenderer.cs:234-237`] — "GDPR exports" → "gdpr exports"; an LLM may quote the lowered form back. Currently the only fallback is `descriptor.Title.ToLowerInvariant()`; correct fix is to either preserve case or require non-empty `EntityPluralLabel` upstream. **Owner:** Locale/proper-noun handling, paired with localization follow-up. Sources: edge. Reconciliation: Row: DW-0123; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Preserve title casing when the empty state falls back to the descriptor title, retaining sanitization and the existing explicit plural-label behavior.

### DW-864: AC4 bounded-history truncation behavior under synthetic-terminal append at history cap [`tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandLifecycleTests.cs`] — Synthetic terminal calls `AppendHistory` which honors `_maxHistory`, but no test pins the truncation flag/order under the new path. Pair with the broader bounded-state tests in Story 8-3 T8 line 139. Owner: Story 8-3a or v1.x bounded-state hardening. Sources: auditor. Reconciliation: Row: DW-0133; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics D2 follow-up (2026-05-03)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandLifecycleTests.cs
reason: **DF8.3-D2-2 — AC4 bounded-history truncation behavior under synthetic-terminal append at history cap** [`tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CommandLifecycleTests.cs`] — Synthetic terminal calls `AppendHistory` which honors `_maxHistory`, but no test pins the truncation flag/order under the new path. Pair with the broader bounded-state tests in Story 8-3 T8 line 139. **Owner:** Story 8-3a or v1.x bounded-state hardening. Sources: auditor. Reconciliation: Row: DW-0133; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: A fake-clock test fills the transition history, then proves synthetic timeout evicts the acknowledgment, retains syncing and terminal rows in sequence order, and sets historyTruncated.

### DW-866: `Math.Max(1, opts.MaxLifecycleInProgressMs)` belt-and-suspenders clamp masks any future validator regression [`Invocation/FrontComposerMcpLifecycleTracker.cs:168`] — Not a current correctness issue. Track as a clarity/hardening note alongside an `Monitor.IsEntered(_capacityGate)` assert in `EnforceTerminalRetention`. Owner: v1.x clarity hardening. Sources: blind. Reconciliation: Row: DW-0135; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics D2 follow-up (2026-05-03)"), 2026-08-27
location: FrontComposerMcpLifecycleTracker.cs:168
reason: **DF8.3-D2-4 — `Math.Max(1, opts.MaxLifecycleInProgressMs)` belt-and-suspenders clamp masks any future validator regression** [`Invocation/FrontComposerMcpLifecycleTracker.cs:168`] — Not a current correctness issue. Track as a clarity/hardening note alongside an `Monitor.IsEntered(_capacityGate)` assert in `EnforceTerminalRetention`. **Owner:** v1.x clarity hardening. Sources: blind. Reconciliation: Row: DW-0135; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Use the configured positive timeout without clamping, reject invalid timeout values, and assert the active-capacity gate is held.

### DW-868: AC13 MCP-side telemetry + redaction oracle test missing [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs`, `Invocation/FrontComposerMcpCommandInvoker.cs`] — Tracker and invoker emit no logs/activities/metrics of their own; vacuously safe but AC13's positive obligations (sanitized correlation/message id, descriptor kind, duration bucket, outcome category) are unmet. Owner: Broader Epic 8 telemetry hardening (T8 line 144). Sources: auditor F12. Reconciliation: Row: DW-0137; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics (2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs
reason: **DF8.3-1 — AC13 MCP-side telemetry + redaction oracle test missing** [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs`, `Invocation/FrontComposerMcpCommandInvoker.cs`] — Tracker and invoker emit no logs/activities/metrics of their own; vacuously safe but AC13's positive obligations (sanitized correlation/message id, descriptor kind, duration bucket, outcome category) are unmet. **Owner:** Broader Epic 8 telemetry hardening (T8 line 144). Sources: auditor F12. Reconciliation: Row: DW-0137; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Emit bounded debug outcomes and duration buckets for command invocation and lifecycle reads. Regression coverage verifies digested handles for successful calls, opaque misses, and absence of raw identifiers and payload values.

### DW-871: `_historyTruncated` is monotonic forever, never resets [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs:262`] — Once truncated, `historyTruncated: true` is sticky even if the cap is later raised. Document semantics or expose `transitionsObservedCount`. Owner: v1.x snapshot-shape hardening. Sources: blind 22. Reconciliation: Row: DW-0140; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics (2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs:262
reason: **DF8.3-4 — `_historyTruncated` is monotonic forever, never resets** [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpLifecycleTracker.cs:262`] — Once truncated, `historyTruncated: true` is sticky even if the cap is later raised. Document semantics or expose `transitionsObservedCount`. **Owner:** v1.x snapshot-shape hardening. Sources: blind 22. Reconciliation: Row: DW-0140; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Document the lifetime-sticky historyTruncated flag and verify that a larger configured limit does not change an existing entry or restore evicted history.

### DW-872: `CommandRejectedException` inner reason dropped without trace logging [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpCommandInvoker.cs:88-96`] — Operators lose forensic trail for repeat rejections; should be paired with redaction-oracle work. Owner: Telemetry follow-up. Sources: edge 27. Reconciliation: Row: DW-0141; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics (2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpCommandInvoker.cs:88-96
reason: **DF8.3-5 — `CommandRejectedException` inner reason dropped without trace logging** [`src/Hexalith.FrontComposer.Mcp/Invocation/FrontComposerMcpCommandInvoker.cs:88-96`] — Operators lose forensic trail for repeat rejections; should be paired with redaction-oracle work. **Owner:** Telemetry follow-up. Sources: edge 27. Reconciliation: Row: DW-0141; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Add an opt-in operator trace with a process-keyed rejection fingerprint for repeated domain outcomes. Keep raw reasons, resolution and exception data out of logs and agent responses.

### DW-873: Per-entry `_gate` reentrancy under recursive transitions [`Invocation/FrontComposerMcpLifecycleTracker.cs:230-265`] — Speculative; depends on whether `ILifecycleStateService` callback contract is reentrant. Document or harden. Owner: Concurrency hardening backlog. Sources: edge 40. Reconciliation: Row: DW-0142; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-3-two-call-lifecycle-and-agent-command-semantics (2026-05-02)"), 2026-08-27
location: FrontComposerMcpLifecycleTracker.cs:230-265
reason: **DF8.3-6 — Per-entry `_gate` reentrancy under recursive transitions** [`Invocation/FrontComposerMcpLifecycleTracker.cs:230-265`] — Speculative; depends on whether `ILifecycleStateService` callback contract is reentrant. Document or harden. **Owner:** Concurrency hardening backlog. Sources: edge 40. Reconciliation: Row: DW-0142; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reject synchronous recursion into an entry while its transition is being recorded. A fake-clock test verifies the nested observation cannot mutate history while the outer timeout completes.
decision: 2026-09-06 Declare non-reentrant — Fail fast on recursive callback re-entry and document the contract with focused tests.
decision: 2026-09-06 Declare non-reentrant — Fail fast on recursive callback re-entry and document the contract with focused tests.

### DW-875: Reserve runtime HFC21xx/HFC22xx diagnostic IDs for authorization-blocked logs [`src/Hexalith.FrontComposer.Shell/Services/Authorization/CommandAuthorizationEvaluator.cs:96-103`] — `LogBlocked` emits `LogWarning` without a structured diagnostic id. SIEM rules cannot filter security-domain entries by HFC family. Owner: Story 9-4 (Diagnostic ID System). Sources: A+E50. Reconciliation: Row: DW-0144; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/Authorization/CommandAuthorizationEvaluator.cs:96-103
reason: **DF2 — Reserve runtime HFC21xx/HFC22xx diagnostic IDs for authorization-blocked logs** [`src/Hexalith.FrontComposer.Shell/Services/Authorization/CommandAuthorizationEvaluator.cs:96-103`] — `LogBlocked` emits `LogWarning` without a structured diagnostic id. SIEM rules cannot filter security-domain entries by HFC family. **Owner:** Story 9-4 (Diagnostic ID System). Sources: A+E50. Reconciliation: Row: DW-0144; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reserve HFC2123 and attach it to the structured Shell AuthorizationBlocked event while preserving the existing event ID, bounded reason and identity redaction.

### DW-876: Multi-namespace identical-name `RequiresPolicyAttribute` collision [`src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs:497-503`] — A `using RequiresPolicy = MyApp.RequiresPolicyAttribute;` alias plus `[RequiresPolicy("X")]` syntax silently parses as unprotected because the parser matches by exact FQN string. Edge case requiring policy-FQN ambiguity check. Owner: v1.x policy hardening. Sources: E23. Reconciliation: Row: DW-0145; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs:497-503
reason: **DF3 — Multi-namespace identical-name `RequiresPolicyAttribute` collision** [`src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs:497-503`] — A `using RequiresPolicy = MyApp.RequiresPolicyAttribute;` alias plus `[RequiresPolicy("X")]` syntax silently parses as unprotected because the parser matches by exact FQN string. Edge case requiring policy-FQN ambiguity check. **Owner:** v1.x policy hardening. Sources: E23. Reconciliation: Row: DW-0145; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Use Roslyn symbol identity to detect a same-name policy declaration from outside FrontComposer Contracts. Report HFC1056 at the attribute, skip command generation, and preserve aliases to the real policy attribute.

### DW-877: Unicode/normalization for policy names [`CommandParser.cs:568-580`] — `char.IsLetterOrDigit` accepts non-ASCII letters/digits; mixed NFC/NFD comparisons are ordinal so the parser may accept names that fail catalog/handler lookup. Owner: v1.x policy hardening. Sources: E19+E20. Reconciliation: Row: DW-0146; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: CommandParser.cs:568-580
reason: **DF4 — Unicode/normalization for policy names** [`CommandParser.cs:568-580`] — `char.IsLetterOrDigit` accepts non-ASCII letters/digits; mixed NFC/NFD comparisons are ordinal so the parser may accept names that fail catalog/handler lookup. **Owner:** v1.x policy hardening. Sources: E19+E20. Reconciliation: Row: DW-0146; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Policy names outside Unicode Normalization Form C now fail generation with HFC1056 and throw in `RequiresPolicyAttribute`, so a non-NFC name cannot pass the parser and then fail ordinal lookup.

### DW-878: Re-entrant `OnInitializedAsync` race in SSR-to-interactive transition [`src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:147-152`] — Two evaluator runs in close sequence; brief window where button is enabled between runs (mitigated by submit-time check). Owner: Defer; submit-time check is authoritative. Sources: E55. Reconciliation: Row: DW-0147; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:147-152
reason: **DF5 — Re-entrant `OnInitializedAsync` race in SSR-to-interactive transition** [`src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs:147-152`] — Two evaluator runs in close sequence; brief window where button is enabled between runs (mitigated by submit-time check). **Owner:** Defer; submit-time check is authoritative. Sources: E55. Reconciliation: Row: DW-0147; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. The generated form sets `_authorizationPresentationReady = false` synchronously before awaiting, applies only the latest refresh through a sequence guard, and keeps submit disabled until the decision is ready, so no enabled window remains between runs.

### DW-881: Format string injection via `ButtonLabel` in localizer [`CommandFormEmitter.cs:180`] — `EscapeString` does not strip `{0}` placeholders. Latent risk if `ButtonLabel` becomes runtime-derived (currently compile-time only). Owner: v1.x sanitization hardening. Sources: E29. Reconciliation: Row: DW-0150; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: CommandFormEmitter.cs:180
reason: **DF8 — Format string injection via `ButtonLabel` in localizer** [`CommandFormEmitter.cs:180`] — `EscapeString` does not strip `{0}` placeholders. Latent risk if `ButtonLabel` becomes runtime-derived (currently compile-time only). **Owner:** v1.x sanitization hardening. Sources: E29. Reconciliation: Row: DW-0150; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `ButtonLabel` reaches localization and `string.Format` only as an argument, never as part of a format string, so placeholders in it stay inert.

### DW-882: RTL/control characters in display label leak into log directionality [`CommandFormEmitter.cs:174,180,628`] — Cosmetic log-injection vector. Owner: v1.x sanitization. Sources: E30. Reconciliation: Row: DW-0151; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: CommandFormEmitter.cs:174
reason: **DF9 — RTL/control characters in display label leak into log directionality** [`CommandFormEmitter.cs:174,180,628`] — Cosmetic log-injection vector. **Owner:** v1.x sanitization. Sources: E30. Reconciliation: Row: DW-0151; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. No generated form log template carries the display label; they log only correlation id, reason, status or the server problem title.

### DW-883: `CancellationTokenSource` leak on rapid denied submits [`CommandFormEmitter.cs:343-349`] — Each denied submit allocates a new CTS, bounded by form lifetime. Owner: Defer; bounded leak. Sources: E33. Reconciliation: Row: DW-0152; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: CommandFormEmitter.cs:343-349
reason: **DF10 — `CancellationTokenSource` leak on rapid denied submits** [`CommandFormEmitter.cs:343-349`] — Each denied submit allocates a new CTS, bounded by form lifetime. **Owner:** Defer; bounded leak. Sources: E33. Reconciliation: Row: DW-0152; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. Denied submits return before any `CancellationTokenSource` is created, and an admitted submit cancels and disposes the previous source.

### DW-886: EN/FR copy verb-vs-noun grammatical parity for `UnauthorizedCommandWarningMessage` [`src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx:191-194`, `FcShellResources.fr.resx:170-175`] — Pass-2 finding. EN `"You do not have permission to {0}."` reads naturally with verb labels; FR `"Vous n'avez pas l'autorisation d'exécuter {0}."` reads better with noun labels — a label that fits one locale jars in the other. Owner: UX/copy review. Sources: Pass2-Blind+Edge. Reconciliation: Row: DW-0155; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx:191-194
reason: **DF13 — EN/FR copy verb-vs-noun grammatical parity for `UnauthorizedCommandWarningMessage`** [`src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx:191-194`, `FcShellResources.fr.resx:170-175`] — Pass-2 finding. EN `"You do not have permission to {0}."` reads naturally with verb labels; FR `"Vous n'avez pas l'autorisation d'exécuter {0}."` reads better with noun labels — a label that fits one locale jars in the other. **Owner:** UX/copy review. Sources: Pass2-Blind+Edge. Reconciliation: Row: DW-0155; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: The French authorization messages that embed the command label now quote it as an action name in guillemets, so noun and verb labels both read correctly; English stays verb-oriented.

### DW-887: `ProjectionSubscriptionService` constructor fail-OPEN path [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs`] — Constructor still accepts `IUserContextAccessor? = null` and `IOptions<FcShellOptions>? = null`. DI always provides both in production hosts (default `NullUserContextAccessor`); the bypass exists only in test fixtures that construct the service directly. Refactoring the test matrix to require the accessor would touch ~15 fixtures with no behavior change to production paths. Owner: Story 7-3 cleanup pass when the auth bridge is consolidated. Sources: B12+B13+E15+A2. Reconciliation: Row: DW-0156; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs
reason: **D-DN3 — `ProjectionSubscriptionService` constructor fail-OPEN path** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs`] — Constructor still accepts `IUserContextAccessor? = null` and `IOptions<FcShellOptions>? = null`. DI always provides both in production hosts (default `NullUserContextAccessor`); the bypass exists only in test fixtures that construct the service directly. Refactoring the test matrix to require the accessor would touch ~15 fixtures with no behavior change to production paths. **Owner:** Story 7-3 cleanup pass when the auth bridge is consolidated. Sources: B12+B13+E15+A2. Reconciliation: Row: DW-0156; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. With no `IUserContextAccessor`, `ProjectionSubscriptionService` now fails closed: subscribe throws `TenantContextException(TenantMissing)` and reconnect marks groups `Blocked`. Only the optional constructor parameters remain, with no fail-open path.

### DW-888: Refactor command/query/subscription clients to consume `IFrontComposerTenantContextAccessor` [`EventStoreCommandClient.cs:48-55`, `EventStoreQueryClient.cs:46-53`, `ProjectionSubscriptionService.cs:415-461`] — Today the clients call the static `FrontComposerTenantContextAccessor.Resolve(...)` directly with the raw `IUserContextAccessor`. The injected `IFrontComposerTenantContextAccessor` interface is consumed only by `TenantScopedManifestGate`. Spec D1 (single canonical accessor) is satisfied at the implementation level (all paths share `Resolve`) but the interface seam is ornamental. Owner: Story 7-3 or Epic 8 (when MCP enumeration adapter consumes the interface). Sources: A7. Reconciliation: Row: DW-0157; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: EventStoreCommandClient.cs:48-55
reason: **D-DN4 — Refactor command/query/subscription clients to consume `IFrontComposerTenantContextAccessor`** [`EventStoreCommandClient.cs:48-55`, `EventStoreQueryClient.cs:46-53`, `ProjectionSubscriptionService.cs:415-461`] — Today the clients call the static `FrontComposerTenantContextAccessor.Resolve(...)` directly with the raw `IUserContextAccessor`. The injected `IFrontComposerTenantContextAccessor` interface is consumed only by `TenantScopedManifestGate`. Spec D1 (single canonical accessor) is satisfied at the implementation level (all paths share `Resolve`) but the interface seam is ornamental. **Owner:** Story 7-3 or Epic 8 (when MCP enumeration adapter consumes the interface). Sources: A7. Reconciliation: Row: DW-0157; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: EventStore dispatch, query, and subscription use the registered tenant accessor for initial and delayed effects. Existing constructors and failure categories are covered.

### DW-889: T5 SourceTools tenant-propagation snapshot tests and `GeneratedCallerTenantPropagationTests` fixture [`src/Hexalith.FrontComposer.SourceTools/`, `tests/Hexalith.FrontComposer.SourceTools.Tests/`] — Spec required generated DataGrid/Dashboard/StatusOverview/Timeline/DetailRecord/ActionQueue snapshots proving tenant flows through emit, plus a six-fixture-family addendum requirement. The Shell-side tenant propagation contract is satisfied (callers pass tenant via `QueryRequest.TenantId`/`SubscribeAsync(tenant)`; the Shell validates), but no SourceTools approval test currently locks this behavior. Owner: Follow-up SourceTools tenant-propagation story. Sources: A11. Reconciliation: Row: DW-0158; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/
reason: **D-DN5 — T5 SourceTools tenant-propagation snapshot tests and `GeneratedCallerTenantPropagationTests` fixture** [`src/Hexalith.FrontComposer.SourceTools/`, `tests/Hexalith.FrontComposer.SourceTools.Tests/`] — Spec required generated DataGrid/Dashboard/StatusOverview/Timeline/DetailRecord/ActionQueue snapshots proving tenant flows through emit, plus a six-fixture-family addendum requirement. The Shell-side tenant propagation contract is satisfied (callers pass tenant via `QueryRequest.TenantId`/`SubscribeAsync(tenant)`; the Shell validates), but no SourceTools approval test currently locks this behavior. **Owner:** Follow-up SourceTools tenant-propagation story. Sources: A11. Reconciliation: Row: DW-0158; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: The six generated projection families now have an explicit tenant-propagation fixture alongside their full approval snapshots.

### DW-890: `SubscribeAsync` resolves tenant context BEFORE `_gate.WaitAsync(...)` [`ProjectionSubscriptionService.cs:88-117`] — Small race window where snapshot can be stale by the time the gate is acquired. Production effect bounded by canonical Revalidate at side-effect boundaries; mid-gate revalidation would close the window completely. Owner: SignalR concurrency hardening backlog. Sources: B24. Reconciliation: Row: DW-0159; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: ProjectionSubscriptionService.cs:88-117
reason: **D-P10 — `SubscribeAsync` resolves tenant context BEFORE `_gate.WaitAsync(...)`** [`ProjectionSubscriptionService.cs:88-117`] — Small race window where snapshot can be stale by the time the gate is acquired. Production effect bounded by canonical Revalidate at side-effect boundaries; mid-gate revalidation would close the window completely. **Owner:** SignalR concurrency hardening backlog. Sources: B24. Reconciliation: Row: DW-0159; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `SubscribeAsync` calls `EnsureCapturedContextCurrent` right after acquiring the gate, which is the mid-gate revalidation this entry asked for.

### DW-891: Side-effect counter coverage for serializer, fallback driver, pending polling, reconciliation, and `_activeGroups` mutation [tenant-isolation tests] — Existing `CommandTenantIsolationTests`/`QueryAndCacheTenantIsolationTests`/`Subscribe_TenantMismatch_…` already cover token + HTTP send + `JoinedGroups`/`StartCount`. Addendum requires explicit zero-counters for serializer + fallback + pending + reconciliation + notifier. Owner: Test-oracle-tightening backlog. Sources: A5+A8+A15+A24+B27. Reconciliation: Row: DW-0160; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: _activeGroups
reason: **D-P11 — Side-effect counter coverage for serializer, fallback driver, pending polling, reconciliation, and `_activeGroups` mutation** [tenant-isolation tests] — Existing `CommandTenantIsolationTests`/`QueryAndCacheTenantIsolationTests`/`Subscribe_TenantMismatch_…` already cover token + HTTP send + `JoinedGroups`/`StartCount`. Addendum requires explicit zero-counters for serializer + fallback + pending + reconciliation + notifier. **Owner:** Test-oracle-tightening backlog. Sources: A5+A8+A15+A24+B27. Reconciliation: Row: DW-0160; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Explicit probes cover serialization, cache, transport, fallback refresh, pending polling, reconciliation, notification, and active group state.

### DW-892: Per-`HFC2015..HFC2019` emission test in `TenantContextValidationMatrixTests` — Mapping (TenantMissing/UserMissing→HFC2015, MalformedSegment→HFC2016, TenantMismatch→HFC2017, SyntheticTenantRejected→HFC2018, StaleTenantContext→HFC2019) is implemented but no test asserts each `logger.Entries.ShouldContain(<HFC>)` per category. Owner: Test-oracle-tightening backlog. Sources: A9. Reconciliation: Row: DW-0161; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: logger.Entries.Sh
reason: **D-P12 — Per-`HFC2015..HFC2019` emission test in `TenantContextValidationMatrixTests`** — Mapping (TenantMissing/UserMissing→HFC2015, MalformedSegment→HFC2016, TenantMismatch→HFC2017, SyntheticTenantRejected→HFC2018, StaleTenantContext→HFC2019) is implemented but no test asserts each `logger.Entries.ShouldContain(<HFC>)` per category. **Owner:** Test-oracle-tightening backlog. Sources: A9. Reconciliation: Row: DW-0161; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-24
archived: 2026-11-29
resolution: Tests now pin, for every tenant-context failure category, the single Warning (EventId 5650) logged under its HFC2015 to HFC2019 diagnostic id, with structured state, correlation id and redaction checks.

### DW-893: `TenantDiagnosticsRedactionTests` fixture with JWT/ETag/payload/filter/cache-key sentinels — Existing redaction test covers tenant/user sentinels only. Spec addendum (Test Oracle Tightening) requires the full sentinel matrix. Owner: Test-oracle-tightening backlog. Sources: A10. Reconciliation: Row: DW-0162; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-2-tenant-context-propagation-and-isolation (2026-05-01)"), 2026-08-27
location: TenantDiagnosticsRedactionTests
reason: **D-P13 — `TenantDiagnosticsRedactionTests` fixture with JWT/ETag/payload/filter/cache-key sentinels** — Existing redaction test covers tenant/user sentinels only. Spec addendum (Test Oracle Tightening) requires the full sentinel matrix. **Owner:** Test-oracle-tightening backlog. Sources: A10. Reconciliation: Row: DW-0162; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Delayed query diagnostics now have redaction tests for tenant, user, bearer token, ETag, payload, filter, and cache key.

### DW-900: Palette N×M authorization evaluation latency (no per-query cache, no batching) [`src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:387,737-765`] — Each protected command in a palette query incurs a sequential `EvaluateAsync` round-trip; no within-query memoization or `Task.WhenAll` batch. Spec permits memoization within a single render/evaluation cycle. Owner: Story 10-2 (perf benchmarks) or Epic 9-6 (cache hardening). Sources: B31 / E41 / A20. Reconciliation: Row: DW-0169; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:387
reason: **DF20 — Palette N×M authorization evaluation latency (no per-query cache, no batching)** [`src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:387,737-765`] — Each protected command in a palette query incurs a sequential `EvaluateAsync` round-trip; no within-query memoization or `Task.WhenAll` batch. Spec permits memoization within a single render/evaluation cycle. **Owner:** Story 10-2 (perf benchmarks) or Epic 9-6 (cache hardening). Sources: B31 / E41 / A20. Reconciliation: Row: DW-0169; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Palette searches reuse exact authorization decisions within one result computation, with coverage for policy and context isolation and query cancellation.

### DW-901: Tenant-context-changed subscription in generated form [`src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs`] — Today form subscribes only to `AuthenticationStateChanged`. Tenant switch without principal change leaves presentation flags stale. Submit-time check still fails closed (evaluator probes tenant fresh), so AC2 holds; AC10 partially affected (button stays enabled until next auth event). Owner: Awaits Story 7-2 / Epic 7 publishing a tenant-changed observable. Sources: A29. Reconciliation: Row: DW-0170; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs
reason: **DF21 — Tenant-context-changed subscription in generated form** [`src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs`] — Today form subscribes only to `AuthenticationStateChanged`. Tenant switch without principal change leaves presentation flags stale. Submit-time check still fails closed (evaluator probes tenant fresh), so AC2 holds; AC10 partially affected (button stays enabled until next auth event). **Owner:** Awaits Story 7-2 / Epic 7 publishing a tenant-changed observable. Sources: A29. Reconciliation: Row: DW-0170; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Protected forms refresh authorization on the scoped tenant-boundary event and remove the listener during disposal.

### DW-902: `OnParametersSetAsync` recheck for navigation-restoration freshness [`CommandFormEmitter.cs`] — Spec lists "navigation restoration" as a freshness boundary; today only `OnInitializedAsync` runs the probe. Submit-time check remains authoritative. Owner: Pass 4 alongside DF15. Sources: A30. Reconciliation: Row: DW-0171; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: CommandFormEmitter.cs
reason: **DF22 — `OnParametersSetAsync` recheck for navigation-restoration freshness** [`CommandFormEmitter.cs`] — Spec lists "navigation restoration" as a freshness boundary; today only `OnInitializedAsync` runs the probe. Submit-time check remains authoritative. **Owner:** Pass 4 alongside DF15. Sources: A30. Reconciliation: Row: DW-0171; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Protected forms revalidate after restored navigation or changed inputs, and preserve the server feedback and focus of ordinary rerenders.

### DW-903: AC9 anonymous-principal end-to-end integration test [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/`] — Spec wording "no anonymous backend dispatch" requires asserting at the dispatch-side-effect boundary that `ICommandService.DispatchAsync` is never called for anonymous + protected. Needs DF15 (form-level auth gating) to be testable end-to-end. Owner: Chained after DF15. Sources: A33. Reconciliation: Row: DW-0172; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/
reason: **DF23 — AC9 anonymous-principal end-to-end integration test** [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/`] — Spec wording "no anonymous backend dispatch" requires asserting at the dispatch-side-effect boundary that `ICommandService.DispatchAsync` is never called for anonymous + protected. Needs DF15 (form-level auth gating) to be testable end-to-end. **Owner:** Chained after DF15. Sources: A33. Reconciliation: Row: DW-0172; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Exercised the generated form with an anonymous principal and the real evaluator, and verified there were no command dispatches or pending entries.

### DW-904: AC16 contract test for `DomainManifest.CommandPolicies` MCP-future enumeration [`tests/Hexalith.FrontComposer.Contracts.Tests/Registration/`] — Spec wording is metadata-only commitment; Epic 8 stories will exercise the contract. Owner: Epic 8 (MCP & Agent Integration). Sources: A34. Reconciliation: Row: DW-0173; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Contracts.Tests/Registration/
reason: **DF24 — AC16 contract test for `DomainManifest.CommandPolicies` MCP-future enumeration** [`tests/Hexalith.FrontComposer.Contracts.Tests/Registration/`] — Spec wording is metadata-only commitment; Epic 8 stories will exercise the contract. **Owner:** Epic 8 (MCP & Agent Integration). Sources: A34. Reconciliation: Row: DW-0173; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Pinned fully qualified policy keys, the absence of unprotected commands from the map, and empty enumeration for legacy and null maps.

### DW-905: Snapshot tests for protected vs unprotected command form generation [`tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/`] — Pass 2 incidentally rebaselined two `verified.txt` files but no auth-specific snapshot fixture exists. Owner: Defer until DF15 changes the renderer emitter and rebaselines all consumers. Sources: A38. Reconciliation: Row: DW-0174; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/
reason: **DF25 — Snapshot tests for protected vs unprotected command form generation** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/`] — Pass 2 incidentally rebaselined two `verified.txt` files but no auth-specific snapshot fixture exists. **Owner:** Defer until DF15 changes the renderer emitter and rebaselines all consumers. Sources: A38. Reconciliation: Row: DW-0174; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Added paired Verify baselines for identical command forms with and without an authorization policy.

### DW-907: HFC1057 partial-class duplicate-attribute reachability fixture [`tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/`] — Roslyn CS0579 already errors on duplicate `[RequiresPolicy]` per type; HFC1057 may be unreachable for compiler-checked code. Add a partial-class fixture with one declaration per partial to test reachability. Owner: SourceTools test-completeness backlog. Sources: A18 / E33. Reconciliation: Row: DW-0176; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/
reason: **DF27 — HFC1057 partial-class duplicate-attribute reachability fixture** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/`] — Roslyn CS0579 already errors on duplicate `[RequiresPolicy]` per type; HFC1057 may be unreachable for compiler-checked code. Add a partial-class fixture with one declaration per partial to test reachability. **Owner:** SourceTools test-completeness backlog. Sources: A18 / E33. Reconciliation: Row: DW-0176; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Verified that the generator reports HFC1057 alongside CS0579 and suppresses command artifacts for duplicate policies split between source files.

### DW-908: Document `RequiresPolicyAttribute.Inherited=false` divergence from `[Authorize]` [docs site, when Diataxis lands per Story 9-5] — `[Authorize]` inherits to derived classes; `[RequiresPolicy]` does not. Adopters expect inheritance based on `[Authorize]` mental model. Document explicitly. Owner: Story 9-5 (Diataxis Documentation Site). Sources: E51. Reconciliation: Row: DW-0177; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: RequiresPolicyAttribute.Inherited=false
reason: **DF28 — Document `RequiresPolicyAttribute.Inherited=false` divergence from `[Authorize]`** [docs site, when Diataxis lands per Story 9-5] — `[Authorize]` inherits to derived classes; `[RequiresPolicy]` does not. Adopters expect inheritance based on `[Authorize]` mental model. Document explicitly. **Owner:** Story 9-5 (Diataxis Documentation Site). Sources: E51. Reconciliation: Row: DW-0177; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Documented that each derived command requiring authorization must declare its own policy attribute in both the adopter reference and public API remarks.

### DW-910: Service-locator pattern audit for `ICommandAuthorizationEvaluator` in palette [`CommandPaletteEffects.cs:743-746`] — Today the palette resolves the evaluator via `TryGetService<>`; if the palette effect is itself singleton-or-longer-lived than scope, scoped-evaluator lifetime is ambiguous and could carry stale auth/tenant state across users. Owner: DI-lifetime audit alongside Story 9-1. Sources: B65. Reconciliation: Row: DW-0179; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: CommandPaletteEffects.cs:743-746
reason: **DF30 — Service-locator pattern audit for `ICommandAuthorizationEvaluator` in palette** [`CommandPaletteEffects.cs:743-746`] — Today the palette resolves the evaluator via `TryGetService<>`; if the palette effect is itself singleton-or-longer-lived than scope, scoped-evaluator lifetime is ambiguous and could carry stale auth/tenant state across users. **Owner:** DI-lifetime audit alongside Story 9-1. Sources: B65. Reconciliation: Row: DW-0179; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Verified that separate Fluxor stores use their own scoped evaluators and publish different results for the same protected command when their policy decisions differ.

### DW-911: Optional Information-level audit log on `Allowed` decisions [`CommandAuthorizationEvaluator.cs:472-473`] — Compliance/forensics asymmetry: denied events log, allowed do not. Some compliance contexts (financial, medical) require successful authorization to be auditable. Owner: Telemetry roadmap (Epic 9-4 / Epic 9-5). Sources: B52. Reconciliation: Row: DW-0180; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: CommandAuthorizationEvaluator.cs:472-473
reason: **DF31 — Optional Information-level audit log on `Allowed` decisions** [`CommandAuthorizationEvaluator.cs:472-473`] — Compliance/forensics asymmetry: denied events log, allowed do not. Some compliance contexts (financial, medical) require successful authorization to be auditable. **Owner:** Telemetry roadmap (Epic 9-4 / Epic 9-5). Sources: B52. Reconciliation: Row: DW-0180; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Added opt-in Information logging for successful named-policy evaluations, with digested identifiers and final cancellation and principal checks.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-911, update affected contracts and consumers, and add focused regression evidence.

### DW-912: `IsValidSegment` no length cap [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs:105-117`] — Multi-MB tenant identifiers from a buggy or compromised `IUserContextAccessor` walk char-by-char on every operation. Pre-existing in `IUserContextAccessor` boundary; defer to v1.x identifier normalization story. Sources: B6+E9. Reconciliation: Row: DW-0181; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs:105-117
reason: **D1 — `IsValidSegment` no length cap** [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/FrontComposerTenantContextAccessor.cs:105-117`] — Multi-MB tenant identifiers from a buggy or compromised `IUserContextAccessor` walk char-by-char on every operation. Pre-existing in `IUserContextAccessor` boundary; defer to v1.x identifier normalization story. Sources: B6+E9. Reconciliation: Row: DW-0181; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Bound authenticated and requested tenant IDs at the EventStore limit and apply a separate 1024-code-unit user ID limit. Boundary tests cover every input.

### DW-914: Legacy `EventStoreIdentity.RequireUserContext(IUserContextAccessor, string?)` overload retained [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:20-40`] — Dead-but-public-internal API; weaker oracle than the snapshot-based version (no synthetic guard). Owner: Story 7-3 cleanup pass. Sources: A16. Reconciliation: Row: DW-0183; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:20-40
reason: **D3 — Legacy `EventStoreIdentity.RequireUserContext(IUserContextAccessor, string?)` overload retained** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:20-40`] — Dead-but-public-internal API; weaker oracle than the snapshot-based version (no synthetic guard). **Owner:** Story 7-3 cleanup pass. Sources: A16. Reconciliation: Row: DW-0183; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Removed the unused raw user-context overload. The command and query clients continue to use the validated snapshot overload.
decision: 2026-08-27 Keep open

### DW-915: `NewCorrelationId` uses 64 bits of entropy [`FrontComposerTenantContextAccessor.cs:156-160`] — 16-hex-char correlation handle; birthday-bound at ~2^32 events. Operationally fine for short-term tracing; W3C trace IDs are 128 bits. Owner: observability backlog. Sources: B23+E21. Reconciliation: Row: DW-0184; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: FrontComposerTenantContextAccessor.cs:156-160
reason: **D4 — `NewCorrelationId` uses 64 bits of entropy** [`FrontComposerTenantContextAccessor.cs:156-160`] — 16-hex-char correlation handle; birthday-bound at ~2^32 events. Operationally fine for short-term tracing; W3C trace IDs are 128 bits. **Owner:** observability backlog. Sources: B23+E21. Reconciliation: Row: DW-0184; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Tenant-context decisions now use 16 cryptographically random bytes per correlation ID. Tests cover propagation on success and failure.

### DW-916: Tenant-mismatch path has no `Activity` span [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs:48-65`] — Validation throws before `StartCommandDispatch` is called, so mismatch blocks appear only as log lines. Reorder Activity wiring later. Owner: Story 9-4 telemetry pass. Sources: E17. Reconciliation: Row: DW-0185; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs:48-65
reason: **D5 — Tenant-mismatch path has no `Activity` span** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs:48-65`] — Validation throws before `StartCommandDispatch` is called, so mismatch blocks appear only as log lines. Reorder Activity wiring later. **Owner:** Story 9-4 telemetry pass. Sources: E17. Reconciliation: Row: DW-0185; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Blocked command dispatches emit a redacted activity linked to the tenant diagnostic correlation ID. Telemetry tests verify the error outcome and absence of an HTTP request.

### DW-917: Per-nudge `Resolve` log flood under tenant loss [`ProjectionSubscriptionService.cs:188,425-447`] — N active groups × M nudges/sec each emits a fresh HFC2017/HFC2019 line with a fresh correlation. Tenant loss is generally short-lived; defer rate-limiting. Owner: observability backlog. Sources: E36. Reconciliation: Row: DW-0186; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: ProjectionSubscriptionService.cs:188
reason: **D6 — Per-nudge `Resolve` log flood under tenant loss** [`ProjectionSubscriptionService.cs:188,425-447`] — N active groups × M nudges/sec each emits a fresh HFC2017/HFC2019 line with a fresh correlation. Tenant loss is generally short-lived; defer rate-limiting. **Owner:** observability backlog. Sources: E36. Reconciliation: Row: DW-0186; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Rate-limit tenant warnings for projection nudges to one per scoped accessor every 30 seconds. Every nudge still revalidates and can recover a blocked group.

### DW-919: User-visible failure affordance for `TenantContextException` [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/TenantContextException.cs`] — Spec defers exact UI copy + placement to Product/UX (Advanced Elicitation Hardening Addendum Deferred Decisions table). Currently surfaces as raw `InvalidOperationException` to UI. Owner: Product/UX + Story 10-2. Sources: A12. Reconciliation: Row: DW-0188; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/TenantContextException.cs
reason: **D8 — User-visible failure affordance for `TenantContextException`** [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/TenantContextException.cs`] — Spec defers exact UI copy + placement to Product/UX (Advanced Elicitation Hardening Addendum Deferred Decisions table). Currently surfaces as raw `InvalidOperationException` to UI. **Owner:** Product/UX + Story 10-2. Sources: A12. Reconciliation: Row: DW-0188; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Generated command submissions catch tenant-context failures before dispatch returns, reset their lifecycle, and present the existing localized scope feedback.
decision: 2026-08-27 Implement the change — Implement the behavior requested by DW-919, update affected contracts and consumers, and add focused regression evidence.

### DW-920: Duplicate registration in `EventStoreServiceExtensions` and `ServiceCollectionExtensions` — `IFrontComposerTenantContextAccessor` and `ITenantScopedManifestGate` both declared in two extension methods. Idempotent via `TryAdd` but a refactor smell. Owner: consolidate into `AddHexalithTenancy()` later. Sources: B38. Reconciliation: Row: DW-0189; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: EventStoreServiceExtensions
reason: **D9 — Duplicate registration in `EventStoreServiceExtensions` and `ServiceCollectionExtensions`** — `IFrontComposerTenantContextAccessor` and `ITenantScopedManifestGate` both declared in two extension methods. Idempotent via `TryAdd` but a refactor smell. **Owner:** consolidate into `AddHexalithTenancy()` later. Sources: B38. Reconciliation: Row: DW-0189; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Shell and EventStore share a single idempotent registration for the two scoped tenancy services. The test covers either entry point and their combination.

### DW-921: `RevalidateSnapshot` not run between Resolve and HTTP send [`EventStoreQueryClient.cs:46,146`] — Tiny race window where response body materializes for old tenant before revalidation throws at 304/200 sites. Defer; revalidation is intentionally bracketed at side-effect boundaries. Sources: E11. Reconciliation: Row: DW-0190; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: EventStoreQueryClient.cs:46
reason: **D10 — `RevalidateSnapshot` not run between Resolve and HTTP send** [`EventStoreQueryClient.cs:46,146`] — Tiny race window where response body materializes for old tenant before revalidation throws at 304/200 sites. Defer; revalidation is intentionally bracketed at side-effect boundaries. Sources: E11. Reconciliation: Row: DW-0190; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Revalidate the captured identity immediately before each HTTP query send. The regression test changes the user during token acquisition and verifies that transport stays unused.

### DW-922: `OnProjectionChangedAsync` may notify after concurrent unsubscribe [`ProjectionSubscriptionService.cs:187-204`] — No re-check of `_activeGroups` between state read and notifier dispatch; subscribers may attempt to refresh disposed UI fragments. Subscribers expected to handle late callbacks. Sources: E18. Reconciliation: Row: DW-0191; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: ProjectionSubscriptionService.cs:187-204
reason: **D11 — `OnProjectionChangedAsync` may notify after concurrent unsubscribe** [`ProjectionSubscriptionService.cs:187-204`] — No re-check of `_activeGroups` between state read and notifier dispatch; subscribers may attempt to refresh disposed UI fragments. Subscribers expected to handle late callbacks. Sources: E18. Reconciliation: Row: DW-0191; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Nudge and detail callbacks recheck the exact subscription at delivery. A new membership for the same key cannot receive a retired callback. Tests pause revalidation through unsubscribe and resubscribe.

### DW-925: `Resolve` does not catch exceptions from `IUserContextAccessor` property getters [`FrontComposerTenantContextAccessor.cs:66-67`] — Disposed claims principal or unintialized HTTP context could throw; non-tenant exception leaks implementation detail. `IUserContextAccessor` adopters are expected to be safe. Sources: B35. Reconciliation: Row: DW-0194; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: FrontComposerTenantContextAccessor.cs:66-67
reason: **D14 — `Resolve` does not catch exceptions from `IUserContextAccessor` property getters** [`FrontComposerTenantContextAccessor.cs:66-67`] — Disposed claims principal or unintialized HTTP context could throw; non-tenant exception leaks implementation detail. `IUserContextAccessor` adopters are expected to be safe. Sources: B35. Reconciliation: Row: DW-0194; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Map nonfatal identity getter failures to the existing sanitized missing-context result and preserve storage accessor-fault diagnostics. Tests cover both getters, cancellation propagation, and both storage construction paths.

### DW-929: `https://hexalith.dev/frontcomposer/authentication` docs URL is aspirational [`Services/Auth/FrontComposerAuthenticationOptionsValidator.cs:101-105`] — Validator embeds a URL pointing to a page that does not yet exist. Owner: Story 9-5 (Diataxis docs site) — natural place to publish the auth bridge docs page including the `#oidc-authority`, `#github-broker`, `#saml-handler` anchors emitted by the teaching diagnostics. Sources: A26. Reconciliation: Row: DW-0198; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-1-oidc-saml-authentication-integration (2026-05-01)"), 2026-08-27
location: FrontComposerAuthenticationOptionsValidator.cs:101-105
reason: **D4 — `https://hexalith.dev/frontcomposer/authentication` docs URL is aspirational** [`Services/Auth/FrontComposerAuthenticationOptionsValidator.cs:101-105`] — Validator embeds a URL pointing to a page that does not yet exist. **Owner:** Story 9-5 (Diataxis docs site) — natural place to publish the auth bridge docs page including the `#oidc-authority`, `#github-broker`, `#saml-handler` anchors emitted by the teaching diagnostics. Sources: A26. Reconciliation: Row: DW-0198; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Authentication diagnostics link to a tracked guide with every emitted fragment. The guide is included in the documentation navigation and its anchors are verified.

### DW-933: Internal/public symmetry of `SelectedProviderKind` [`Options/FrontComposerAuthenticationOptions.cs:858-885`] — Internal accessor used through public DI registration. Cosmetic. Owner: Future API surface review. Sources: B45. Reconciliation: Row: DW-0202; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-1-oidc-saml-authentication-integration (2026-05-01)"), 2026-08-27
location: FrontComposerAuthenticationOptions.cs:858-885
reason: **D8 — Internal/public symmetry of `SelectedProviderKind`** [`Options/FrontComposerAuthenticationOptions.cs:858-885`] — Internal accessor used through public DI registration. Cosmetic. **Owner:** Future API surface review. Sources: B45. Reconciliation: Row: DW-0202; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-11-25
archived: 2026-11-29
resolution: Expose the existing read-only provider selection and its enum to consumers. Tests pin public visibility, selection order, and invalid configuration rejection.
decision: 2026-08-31 Implement the change — Define the chosen behavior for DW-933, update affected implementations and consumers, and add compatibility-focused regression evidence.

### DW-937: Counter sample fixtures for AC16 (valid path / contract drift / a11y warning / runtime fault) [`samples/Counter/Counter.Web/Components/`] — AC16 names four discrete fixtures (one valid Level 2/3/4 path, one stale-contract fixture, one accessibility-warning fixture, one runtime-fault fixture). Diff has none; T8 sub-bullets were checked `[x]` without evidence. Existing 6-2..6-5 sample evidence + regression test pass cover the customization gradient by construction. Owner: Counter-fixtures follow-up story, or absorb into Epic 6 retrospective close-out. Reconciliation: Row: DW-0206; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: samples/Counter/Counter.Web/Components/.

origin: migrated from legacy ledger ("Deferred from: code review of 6-6-build-time-validation-error-boundaries-and-diagnostics (2026-05-01)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/
reason: **D3 — Counter sample fixtures for AC16 (valid path / contract drift / a11y warning / runtime fault)** [`samples/Counter/Counter.Web/Components/`] — AC16 names four discrete fixtures (one valid Level 2/3/4 path, one stale-contract fixture, one accessibility-warning fixture, one runtime-fault fixture). Diff has none; T8 sub-bullets were checked `[x]` without evidence. Existing 6-2..6-5 sample evidence + regression test pass cover the customization gradient by construction. **Owner:** Counter-fixtures follow-up story, or absorb into Epic 6 retrospective close-out. Reconciliation: Row: DW-0206; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: samples/Counter/Counter.Web/Components/.
status: done 2026-11-25
archived: 2026-11-29
resolution: Counter now has an opt-in Level 4 render fault and compile-only HFC1050 specimen. Chromium covers the fault, fallback, and continued interactivity alongside the existing valid and stale-contract fixtures.

### DW-941: AC10 hot-reload proof artefacts [story Dev Agent Record] — T8 hot-reload subtasks (Razor body edit reload, registration/contract/component/generic rebuild matrix) are box-checked without a script, recording, or note documenting what was exercised. Add a Hot-Reload Verification subsection listing edit categories tried + observed outcome. Supporting evidence per spec, not a CI gate. Owner: dev follow-up before 6-4 closure or deferred indefinitely. Reconciliation: Row: DW-0210; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: section: code review of 6-4-level-4-full-component-replacement (2026-05-01).

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **W1 — AC10 hot-reload proof artefacts** [story Dev Agent Record] — T8 hot-reload subtasks (Razor body edit reload, registration/contract/component/generic rebuild matrix) are box-checked without a script, recording, or note documenting what was exercised. Add a Hot-Reload Verification subsection listing edit categories tried + observed outcome. Supporting evidence per spec, not a CI gate. **Owner:** dev follow-up before 6-4 closure or deferred indefinitely. Reconciliation: Row: DW-0210; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: section: code review of 6-4-level-4-full-component-replacement (2026-05-01).
status: done 2026-11-25
archived: 2026-11-29
resolution: The hot reload guide records observed in-place replacement markup refresh on .NET 11 and the rebuild-required registration, type, version, and descriptor categories.

### DW-942: Generic-closure compile-time enforcement for `AddViewOverride<TProjection, TComponent>` [`src/Hexalith.FrontComposer.Shell/Extensions/ProjectionViewOverrideServiceCollectionExtensions.cs:28-48`] — TComponent is constrained only as `IComponent`. A registration like `AddViewOverride<ProjectionA, ReplacementForProjectionB>()` compiles and is caught only at startup by `IsCompatibleComponent` (HFC1043). Behind a feature flag or tenant-conditional path, this can ship to production. Roslyn analyzer or tighter constraint needed. Owner: Story 9-1 (build-time drift detection) or Story 9-4 (diagnostic-id system / analyzer governance) — relocated 2026-05-01 from Story 6-6 during 6-6 code review (DN9 resolution); 6-6 scope is diagnostics catalog + runtime boundaries, not registration-shape analyzers. Reconciliation: Row: DW-0211; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2, Story 11.4; Evidence: src/Hexalith.FrontComposer.Shell/Extensions/ProjectionViewOverrideServiceCollectionExtensions.cs:28-48.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Extensions/ProjectionViewOverrideServiceCollectionExtensions.cs:28-48
reason: **W2 — Generic-closure compile-time enforcement for `AddViewOverride<TProjection, TComponent>`** [`src/Hexalith.FrontComposer.Shell/Extensions/ProjectionViewOverrideServiceCollectionExtensions.cs:28-48`] — TComponent is constrained only as `IComponent`. A registration like `AddViewOverride<ProjectionA, ReplacementForProjectionB>()` compiles and is caught only at startup by `IsCompatibleComponent` (HFC1043). Behind a feature flag or tenant-conditional path, this can ship to production. Roslyn analyzer or tighter constraint needed. **Owner:** Story 9-1 (build-time drift detection) or Story 9-4 (diagnostic-id system / analyzer governance) — relocated 2026-05-01 from Story 6-6 during 6-6 code review (DN9 resolution); 6-6 scope is diagnostics catalog + runtime boundaries, not registration-shape analyzers. Reconciliation: Row: DW-0211; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2, Story 11.4; Evidence: src/Hexalith.FrontComposer.Shell/Extensions/ProjectionViewOverrideServiceCollectionExtensions.cs:28-48.
status: done 2026-11-25
archived: 2026-11-29
resolution: SourceTools reports HFC1043 on statically incompatible typed registrations. Compiler tests cover wrong and missing Context contracts, inherited valid parameters, generic deferral, and unrelated methods. Runtime descriptor fallback stays covered.

### DW-943: `Context.DefaultBody` lambda captures stale render snapshot [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1190-1197`] — A replacement that stores `Context` across renders (forbidden but unenforced) and later invokes `Context.DefaultBody` reads the frozen snapshot of `state`, `gridSnapshot`, `hiddenColumns`. Doc warning + future analyzer / generation-token check. Owner: Story 9-1 (drift detection / generation-token check) or Story 9-5 (contract docs warning) — relocated 2026-05-01 from Story 6-6 during 6-6 code review (DN9 resolution). Reconciliation: Row: DW-0212; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1190-1197.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1190-1197
reason: **W3 — `Context.DefaultBody` lambda captures stale render snapshot** [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1190-1197`] — A replacement that stores `Context` across renders (forbidden but unenforced) and later invokes `Context.DefaultBody` reads the frozen snapshot of `state`, `gridSnapshot`, `hiddenColumns`. Doc warning + future analyzer / generation-token check. **Owner:** Story 9-1 (drift detection / generation-token check) or Story 9-5 (contract docs warning) — relocated 2026-05-01 from Story 6-6 during 6-6 code review (DN9 resolution). Reconciliation: Row: DW-0212; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1190-1197.
status: done 2026-11-25
archived: 2026-11-29
resolution: The Level 4 public contract and customization reference describe Current Context and DefaultBody snapshot lifetime. A generated-view bUnit test proves a state update supplies a fresh context and renders the updated row.

### DW-944: `IProjectionViewOverrideRegistry.Descriptors` exposes only valid non-ambiguous descriptors [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:40-50`] — Rejected/ambiguous descriptors are visible only via logs. Dev tooling (overlay, panel) cannot enumerate "you registered X but it was dropped because Y". Add a parallel `RejectedDescriptors` enumeration. Owner: Story 6-5 (dev mode overlay) / 6-6 (richer diagnostics panel). Reconciliation: Row: DW-0213; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:40-50.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:40-50
reason: **W4 — `IProjectionViewOverrideRegistry.Descriptors` exposes only valid non-ambiguous descriptors** [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:40-50`] — Rejected/ambiguous descriptors are visible only via logs. Dev tooling (overlay, panel) cannot enumerate "you registered X but it was dropped because Y". Add a parallel `RejectedDescriptors` enumeration. **Owner:** Story 6-5 (dev mode overlay) / 6-6 (richer diagnostics panel). Reconciliation: Row: DW-0213; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:40-50.
status: done 2026-11-25
archived: 2026-11-29
resolution: The default registry exposes a read-only rejection list through the optional IProjectionViewOverrideDiagnostics contract. Tests cover incompatible versions, missing Context, valid selection, and duplicate rejection.
decision: 2026-08-27 Implement the change — Implement the behavior requested by DW-944, update affected contracts and consumers, and add focused regression evidence.

### DW-945: Cross-story contract-version sharing helper [`src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionViewOverrideContractVersion.cs`] — Stories 6-2, 6-3, 6-4 each own parallel packed-version constants (`Major*1_000_000 + Minor*1_000 + Build`) with no shared helper, parser, or test fixture. T7 says "where practical." Extract `PackedContractVersion` static helper in Contracts and a shared cross-contract major-bump-policy test. Owner: Future refactor or Story 6-6. Reconciliation: Row: DW-0214; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionViewOverrideContractVersion.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionViewOverrideContractVersion.cs
reason: **W5 — Cross-story contract-version sharing helper** [`src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionViewOverrideContractVersion.cs`] — Stories 6-2, 6-3, 6-4 each own parallel packed-version constants (`Major*1_000_000 + Minor*1_000 + Build`) with no shared helper, parser, or test fixture. T7 says "where practical." Extract `PackedContractVersion` static helper in Contracts and a shared cross-contract major-bump-policy test. **Owner:** Future refactor or Story 6-6. Reconciliation: Row: DW-0214; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionViewOverrideContractVersion.cs.
status: done 2026-11-25
archived: 2026-11-29
resolution: Level 2, 3, and 4 version markers share the Contracts packing factors and keep their public constants. Cross-contract tests pin major-mismatch rejection, and compiler parity is checked before a version can drift.

### DW-946: Sibling-projection-surface usability after Level 4 fault is not test-exercised [`tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/`] — ErrorBoundary makes isolation plausible by construction, but no bUnit test composes two projection surfaces (Counter with throwing Level 4 + StatusProjection) and asserts the sibling continues rendering. Spec AC8/T10 require this evidence. Owner: Future test expansion; low ROI today since ErrorBoundary semantics are well-known. Reconciliation: Row: DW-0215; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/
reason: **W6 — Sibling-projection-surface usability after Level 4 fault is not test-exercised** [`tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/`] — ErrorBoundary makes isolation plausible by construction, but no bUnit test composes two projection surfaces (Counter with throwing Level 4 + StatusProjection) and asserts the sibling continues rendering. Spec AC8/T10 require this evidence. **Owner:** Future test expansion; low ROI today since ErrorBoundary semantics are well-known. Reconciliation: Row: DW-0215; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Components/Rendering/.
status: done 2026-11-25
archived: 2026-11-29
resolution: A bUnit test renders the Counter and Status views together. It observes HFC2121 and the Counter fallback, then verifies the generated Status grid still renders a new result.

### DW-947: `Context.FieldRenderer` contract for unknown field names is unspecified [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1232`; `samples/Counter/Counter.Web/Components/Replacements/CounterFullViewReplacement.razor:18-22`] — A replacement passing a typo'd or refactored-away field name silently renders empty or throws — undocumented and untested. Add contract clarification + targeted test. Owner: Story 9-5 (Diataxis docs) — relocated 2026-05-01 from "Story 6-6 (contract docs) or 9-5" during 6-6 code review (DN9 resolution). Reconciliation: Row: DW-0216; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1232.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1232
reason: **W7 — `Context.FieldRenderer` contract for unknown field names is unspecified** [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1232`; `samples/Counter/Counter.Web/Components/Replacements/CounterFullViewReplacement.razor:18-22`] — A replacement passing a typo'd or refactored-away field name silently renders empty or throws — undocumented and untested. Add contract clarification + targeted test. **Owner:** Story 9-5 (Diataxis docs) — relocated 2026-05-01 from "Story 6-6 (contract docs) or 9-5" during 6-6 code review (DN9 resolution). Reconciliation: Row: DW-0216; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:1232.
status: done 2026-11-25
archived: 2026-11-29
resolution: The field renderer contract documents case-sensitive generated property keys and empty output for unknown keys. A Level 4 bUnit test verifies unknown, wrong-case, and empty keys alongside a valid rendered field.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-947, update affected contracts and consumers, and add focused regression evidence.

### DW-948: `MakeGenericType` in registry validation has no try/catch [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:1019`] — A constraint-violating `descriptor.ProjectionType` would take down DI startup instead of failing the single descriptor. `ProjectionViewContext<TProjection>` has no generic constraint today, so unreachable in practice. Defensive hardening only. Owner: Future hardening pass; no live exposure. Reconciliation: Row: DW-0217; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:1019.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:1019
reason: **W8 — `MakeGenericType` in registry validation has no try/catch** [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:1019`] — A constraint-violating `descriptor.ProjectionType` would take down DI startup instead of failing the single descriptor. `ProjectionViewContext<TProjection>` has no generic constraint today, so unreachable in practice. Defensive hardening only. **Owner:** Future hardening pass; no live exposure. Reconciliation: Row: DW-0217; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:1019.
status: done 2026-11-25
archived: 2026-11-29
resolution: Registry validation compares the existing Context property type to the descriptor without closing a generic type. Regression tests reject void, byref-like, and open-generic projections with HFC1043 while preserving valid registrations.

### DW-949: Counter `InvalidViewMissingContext` fixture lives in test code only, not the live sample [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:404-446`] — T9 wording "in the same sample evidence" is fuzzy; the test fixture asserts the diagnostic, but the live `Counter.Web` doesn't surface HFC1043 once at startup. Could be moved into `Counter.Web` behind a build flag. Owner: Optional sample polish; test-fixture covers AC. Reconciliation: Row: DW-0218; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:404-446.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:404-446
reason: **W9 — Counter `InvalidViewMissingContext` fixture lives in test code only, not the live sample** [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:404-446`] — T9 wording "in the same sample evidence" is fuzzy; the test fixture asserts the diagnostic, but the live `Counter.Web` doesn't surface HFC1043 once at startup. Could be moved into `Counter.Web` behind a build flag. **Owner:** Optional sample polish; test-fixture covers AC. Reconciliation: Row: DW-0218; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:404-446.
status: done 2026-11-25
archived: 2026-11-29
resolution: Development and Test can opt into a Counter component without Context. The hosted registry logs HFC1043 during startup, and Chromium verifies that the lower-level template and count slot still handle a submitted command.

### DW-950: `IsCompatibleContractVersion` accepts structurally-malformed packed versions [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:989-990`] — Divisor-only check ignores Minor's 1000-budget; a packed version with Minor > 1000 still passes when Major matches. Internal pack/unpack only — would require malformed input. Add upper-bound assertions on `PackContractVersion` callers. Owner: Future hardening pass. Reconciliation: Row: DW-0219; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:989-990.

origin: migrated from legacy ledger ("Deferred from: code review of 6-4-level-4-full-component-replacement (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:989-990
reason: **W10 — `IsCompatibleContractVersion` accepts structurally-malformed packed versions** [`src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:989-990`] — Divisor-only check ignores Minor's 1000-budget; a packed version with Minor > 1000 still passes when Major matches. Internal pack/unpack only — would require malformed input. Add upper-bound assertions on `PackContractVersion` callers. **Owner:** Future hardening pass. Reconciliation: Row: DW-0219; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionViewOverrides/ProjectionViewOverrideRegistry.cs:989-990.
status: done 2026-11-25
archived: 2026-11-29
resolution: Packing validates the major, minor, and build components before checked arithmetic. Existing packed integers retain their wire format and drift policy. Tests cover aliasing inputs and the Int32 boundary.

### DW-958: Counter sample integration test only string-greps for `FormatRelativeTime`; verified.txt snapshot still shows absolute date (AC11 / T8) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting.verified.txt`] — adding a render-time assertion that produces "Xd ago" requires injecting a near-now `TimeProvider` into the bUnit context and updating the verified snapshot. Source-level verification (the integration test asserts the helper call appears in generated source) covers AC11 today; revisit if the demo evidence becomes adopter-facing documentation. Reconciliation: Row: DW-0227; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting.verified.txt.

origin: migrated from legacy ledger ("Deferred from: code review of 6-1-level-1-annotation-overrides (2026-04-29)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting.verified.txt
reason: **F26 — Counter sample integration test only string-greps for `FormatRelativeTime`; verified.txt snapshot still shows absolute date** (AC11 / T8) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting.verified.txt`] — adding a render-time assertion that produces "Xd ago" requires injecting a near-now `TimeProvider` into the bUnit context and updating the verified snapshot. Source-level verification (the integration test asserts the helper call appears in generated source) covers AC11 today; revisit if the demo evidence becomes adopter-facing documentation. Reconciliation: Row: DW-0227; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.CounterProjectionView_LoadedState_RendersColumnsAndFormatting.verified.txt.
status: done 2026-11-25
archived: 2026-11-29
resolution: The generated Counter grid renders “2d ago” with a fixed clock inside the relative-time window. The bUnit assertion and verified snapshot pin the displayed value.

### DW-960: T8 sample/host OpenTelemetry snippet OR docs deferred to Story 9-5 [`samples/Counter/Counter.Web/Program.cs` unchanged] — Pass-1 decision: ratify deferral (option a). The no-exporter governance proof exists in `InfrastructureGovernanceTests.FrameworkAssemblies_DoNotReferenceProviderAssemblies`; the OpenTelemetry exporter recipe doc is owned by Story 9-5 (Diataxis docs site) per the existing Known Gaps row. Reconciliation: Row: DW-0229; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: samples/Counter/Counter.Web/Program.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: samples/Counter/Counter.Web/Program.cs
reason: **F14 — T8 sample/host OpenTelemetry snippet OR docs deferred to Story 9-5** [`samples/Counter/Counter.Web/Program.cs` unchanged] — Pass-1 decision: ratify deferral (option a). The no-exporter governance proof exists in `InfrastructureGovernanceTests.FrameworkAssemblies_DoNotReferenceProviderAssemblies`; the OpenTelemetry exporter recipe doc is owned by Story 9-5 (Diataxis docs site) per the existing Known Gaps row. Reconciliation: Row: DW-0229; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: samples/Counter/Counter.Web/Program.cs.
status: done 2026-11-25
archived: 2026-11-29
resolution: The published how-to documents host-owned OTLP export using the FrontComposer activity source. Its snippet compiled in a disposable ASP.NET Core host.

### DW-961: `ProjectionConnectionTelemetryTests` shape-only assertion partially tightened, full structured-state rewrite outstanding [`tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs`] — Pass-1 added behavioural assertions via F38 (window-expiry) and tightened the original test's Connected-only check. The full rewrite to assert structured `ILogger.Log<TState>` payload values (not formatted strings) requires `BeginScope` plumbing or a custom `ILoggerProvider` capturing typed payloads. Reconciliation: Row: DW-0230; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs
reason: **F17 — `ProjectionConnectionTelemetryTests` shape-only assertion partially tightened, full structured-state rewrite outstanding** [`tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs`] — Pass-1 added behavioural assertions via F38 (window-expiry) and tightened the original test's Connected-only check. The full rewrite to assert structured `ILogger.Log<TState>` payload values (not formatted strings) requires `BeginScope` plumbing or a custom `ILoggerProvider` capturing typed payloads. Reconciliation: Row: DW-0230; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/State/ProjectionConnection/ProjectionConnectionTelemetryTests.cs.
status: done 2026-11-25
archived: 2026-11-29
resolution: Connection telemetry tests assert the event ID, level, and typed fields for recovery, exact window rollover during continuous reconnects, and disposal.

### DW-964: Full redaction-on-failure-paths test matrix [`tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/`] — Pass-1 added partial coverage: F36 (degenerate-input fail-open) and F39 (protocol_drift_retry outcome). The complete matrix (token-acquisition-failure / bad-JSON / lifecycle-failure / rejoin-failure / fallback-polling-failure span-tag-and-log redaction) needs a capturing `ILogger` with structured-state inspection; defer. Reconciliation: Row: DW-0233; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/
reason: **F40 — Full redaction-on-failure-paths test matrix** [`tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/`] — Pass-1 added partial coverage: F36 (degenerate-input fail-open) and F39 (protocol_drift_retry outcome). The complete matrix (token-acquisition-failure / bad-JSON / lifecycle-failure / rejoin-failure / fallback-polling-failure span-tag-and-log redaction) needs a capturing `ILogger` with structured-state inspection; defer. Reconciliation: Row: DW-0233; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/Telemetry/.
status: done 2026-11-25
archived: 2026-11-29
resolution: Failure-path tests verify structured logs and span redaction for access-token acquisition, bad query JSON, lifecycle observers, projection rejoin, and fallback refresh.

### DW-966: `SafeIdentifier` silently truncates correlation/message IDs at 64 chars without indicator [`src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs:127-167`] — ULIDs (26) / GUID-N (32) fit. UUIDv7+suffix or long correlation values silently lose discriminator. Revisit when upstream contract demands longer IDs. Reconciliation: Row: DW-0235; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs:127-167.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs:127-167
reason: **F43 — `SafeIdentifier` silently truncates correlation/message IDs at 64 chars without indicator** [`src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs:127-167`] — ULIDs (26) / GUID-N (32) fit. UUIDv7+suffix or long correlation values silently lose discriminator. Revisit when upstream contract demands longer IDs. Reconciliation: Row: DW-0235; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/Telemetry/FrontComposerTelemetry.cs:127-167.
status: done 2026-11-25
archived: 2026-11-29
resolution: Telemetry preserves supported identifiers through 128 characters and emits a fixed tilde for larger input, keeping the oversized path allocation bounded. Boundary tests and EventStore dispatch verify the log and activity format.

### DW-968: `ReadCorrelationIdAsync` raw `commandType` vs sanitized span tag [`EventStoreCommandClient.cs:163-184`] — `FullName` reflection-bounded so safe; consistency drift only. Reconciliation: Row: DW-0237; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4, Story 11.7; Evidence: EventStoreCommandClient.cs:163-184.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: EventStoreCommandClient.cs:163-184
reason: **F45 — `ReadCorrelationIdAsync` raw `commandType` vs sanitized span tag** [`EventStoreCommandClient.cs:163-184`] — `FullName` reflection-bounded so safe; consistency drift only. Reconciliation: Row: DW-0237; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4, Story 11.7; Evidence: EventStoreCommandClient.cs:163-184.
status: done 2026-11-25
archived: 2026-11-29
resolution: Accepted-response parse diagnostics use the same bounded command type as the activity. A closed-generic command verifies the log field matches the sanitized tag.

### DW-969: `ScanGeneratedBaselines` only walks `*.verified.txt` [`InfrastructureGovernanceTests.cs:308-318`] — `.g.cs` generator output under `obj/Generated/` excluded by `bin`/`obj` filter. Generator emit-stage forbidden namespace leak surface uncovered. Defer to source-tools-side governance test (Story 9-1 drift detection lane). Reconciliation: Row: DW-0238; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: InfrastructureGovernanceTests.cs:308-318.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: InfrastructureGovernanceTests.cs:308-318
reason: **F46 — `ScanGeneratedBaselines` only walks `*.verified.txt`** [`InfrastructureGovernanceTests.cs:308-318`] — `.g.cs` generator output under `obj/Generated/` excluded by `bin`/`obj` filter. Generator emit-stage forbidden namespace leak surface uncovered. Defer to source-tools-side governance test (Story 9-1 drift detection lane). Reconciliation: Row: DW-0238; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: InfrastructureGovernanceTests.cs:308-318.
status: done 2026-11-25
archived: 2026-11-29
resolution: SourceTools scans live projection, command, and template output across active conditional configurations using the shared provider namespace policy. Controls cover imports, qualified references, global aliases, conditional code, and benign names.

### DW-972: Cache write fire-and-forget swallows exceptions; no activity tag for cache-write failure [`EventStoreQueryClient.cs:217-228, 275-282`] — Outer query span already disposed by the time `PersistCacheEntryAsync` catches. Logged but invisible on origin span. Defer (write-failures are operationally rare). Reconciliation: Row: DW-0241; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: EventStoreQueryClient.cs:217-228, 275-282.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: EventStoreQueryClient.cs:217-228
reason: **F49 — Cache write fire-and-forget swallows exceptions; no activity tag for cache-write failure** [`EventStoreQueryClient.cs:217-228, 275-282`] — Outer query span already disposed by the time `PersistCacheEntryAsync` catches. Logged but invisible on origin span. Defer (write-failures are operationally rare). Reconciliation: Row: DW-0241; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: EventStoreQueryClient.cs:217-228, 275-282.
status: done 2026-11-25
archived: 2026-11-29
resolution: Detached cache failures now produce a redacted query child activity, including failures handled internally by the default cache.

### DW-974: Path normalization not directory-boundary-anchored [`InfrastructureGovernanceTests.cs:2156-2164`] — Substring checks like `Contains("/bin/")` could miss `myproj.bin/` directory layouts. Theoretical FN only. Reconciliation: Row: DW-0243; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: InfrastructureGovernanceTests.cs:2156-2164.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: InfrastructureGovernanceTests.cs:2156-2164
reason: **F51 — Path normalization not directory-boundary-anchored** [`InfrastructureGovernanceTests.cs:2156-2164`] — Substring checks like `Contains("/bin/")` could miss `myproj.bin/` directory layouts. Theoretical FN only. Reconciliation: Row: DW-0243; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: InfrastructureGovernanceTests.cs:2156-2164.
status: done 2026-11-25
archived: 2026-11-29
resolution: The source scanner recognizes exact build-directory segments at every depth and rejects paths that escape the repository root.

### DW-982: `EventStoreIdentity.GetAggregateId` allocates `new[]` per call and runs unmemoized reflection lookup [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:35-43`] — perf optimization in command-dispatch hot path. Address with Story 9-4 governance/AOT cleanup which already owns the existing `[UnconditionalSuppressMessage]` cluster on this seam. Reconciliation: Row: DW-0251; Split to Story 9.4 governance/AOT cleanup 2026-05-13; Disposition: split-to-named-story; Reason: hot-path reflection optimization is not required for EventStore release readiness; Residual release-gate risk: low.; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:35-43.

origin: migrated from legacy ledger ("Deferred from: code review of 5-1-eventstore-service-abstractions (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:35-43
reason: **DF4 — `EventStoreIdentity.GetAggregateId` allocates `new[]` per call and runs unmemoized reflection lookup** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:35-43`] — perf optimization in command-dispatch hot path. Address with Story 9-4 governance/AOT cleanup which already owns the existing `[UnconditionalSuppressMessage]` cluster on this seam. Reconciliation: Row: DW-0251; Split to Story 9.4 governance/AOT cleanup 2026-05-13; Disposition: split-to-named-story; Reason: hot-path reflection optimization is not required for EventStore release readiness; Residual release-gate risk: low.; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreIdentity.cs:35-43.
status: done 2026-11-25
archived: 2026-11-29
resolution: Memoized lazy property metadata by runtime type while preserving per-instance conversion, property precedence, and validation.

### DW-988: `HandlePaletteResultActivated` informational-shortcut early-return gives no UX feedback

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts — Pass 6 / Chunk 2 (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:HandlePaletteResultActivated
reason: **`HandlePaletteResultActivated` informational-shortcut early-return gives no UX feedback** [`src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:HandlePaletteResultActivated`] — User presses Enter on `Shortcut + RouteUrl=null` row, nothing happens visibly. v1.x polish (aria-live or row-flash). Reconciliation: Row: DW-0257; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC18, AC21-AC22, AC37; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs:HandlePaletteResultActivated.
status: done 2026-11-25
archived: 2026-11-29
resolution: Enter on an informational shortcut keeps the palette open and announces localized guidance through the existing live region.
decision: 2026-09-06 Localized live announcement — Add a palette feedback action and localized resources, render through the polite aria-live region, and test English and French activation without closing or navigation.
decision: 2026-09-06 Localized live announcement — Add a palette feedback action and localized resources, render through the polite aria-live region, and test English and French activation without closing or navigation.

### DW-990: Recent-route scoring uses raw URL not human label — long URLs dominate substring matches

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts — Pass 6 / Chunk 2 (2026-04-25 bmad-code-review)"), 2026-08-27
location: CommandPaletteEffects.cs
reason: **Recent-route scoring uses raw URL not human label — long URLs dominate substring matches** [`CommandPaletteEffects.cs` recent-route scoring branch] — Affects perceived ranking quality; v2 with persisted human labels alongside URLs in the ring buffer. Reconciliation: Row: DW-0259; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: CommandPaletteEffects.cs.
status: done 2026-11-25
archived: 2026-11-29
resolution: Stores URL and label pairs in a versioned scoped record, reads legacy URL arrays, and ranks labelled recent destinations by their display labels.
decision: 2026-09-06 Versioned URL-label records — Introduce a versioned persisted record containing URL and label, tolerate reads from the current string array, and score and display the stored label.
decision: 2026-09-06 Versioned URL-label records — Introduce a versioned persisted record containing URL and label, tolerate reads from the current string array, and score and display the stored label.

### DW-991: `_shortcutAliases` array has no FR-locale aliases (`aide`, `clés`, etc.)

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts — Pass 6 / Chunk 2 (2026-04-25 bmad-code-review)"), 2026-08-27
location: CommandPaletteEffects.cs:_shortcutAliases
reason: **`_shortcutAliases` array has no FR-locale aliases (`aide`, `clés`, etc.)** [`CommandPaletteEffects.cs:_shortcutAliases`] — French users discover help only via `?` (universal). Spec scope line 36 covers the v1 ASCII alias set; v2 i18n rolodex. Reconciliation: Row: DW-0260; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: CommandPaletteEffects.cs:_shortcutAliases.
status: done 2026-11-25
archived: 2026-11-29
resolution: French UI cultures recognize localized shortcut aliases and preserve the original query and existing aliases.

### DW-993: `LayoutComponentTestBase` JS module setup matcher cosmetic (`_ => true` for no-arg shape)

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts — Pass 6 / Chunk 2 (2026-04-25 bmad-code-review)"), 2026-08-27
location: tests/.../LayoutComponentTestBase.cs
reason: **`LayoutComponentTestBase` JS module setup matcher cosmetic (`_ => true` for no-arg shape)** [`tests/.../LayoutComponentTestBase.cs:~57`] — Misleading but functionally correct. Reconciliation: Row: DW-0262; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/LayoutComponentTestBase.cs.
status: done 2026-11-25
archived: 2026-11-29
resolution: Matched the keyboard interop setup against its declared ElementReference and zero-argument shapes.

### DW-994: `OnAfterRenderAsync` `RegisterLocationTracking` precedes `SyncCurrentBoundedContext` — race in CSR-prerender hand-off window

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts — Pass 6 / Chunk 2 (2026-04-25 bmad-code-review)"), 2026-08-27
location: FrontComposerShell.razor.cs:OnAfterRenderAsync
reason: **`OnAfterRenderAsync` `RegisterLocationTracking` precedes `SyncCurrentBoundedContext` — race in CSR-prerender hand-off window** [`FrontComposerShell.razor.cs:OnAfterRenderAsync`] — Both fire and race to dispatch. Action is idempotent in payload; observable only in narrow timing windows. Pre-existing. Reconciliation: Row: DW-0263; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: FrontComposerShell.razor.cs:OnAfterRenderAsync.
status: done 2026-11-25
archived: 2026-11-29
resolution: Serialized shell startup and location updates on the renderer and ignored superseded location notifications.

### DW-998: em-dash separator hardcoded English typography in `EmitHeaderDescription`

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 3 (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/ColumnEmitter.cs:1626-1630
reason: **em-dash separator hardcoded English typography in `EmitHeaderDescription`** [`src/Hexalith.FrontComposer.SourceTools/Emitters/ColumnEmitter.cs:1626-1630`] — Em-dash separator with no NBSP guard. Already tracked under "Story 4-7 (or follow-up) candidates" — French NBSP for `UnsupportedColumnHeaderSuffix` concatenation. Reconciliation: Row: DW-0267; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/ColumnEmitter.cs:1626-1630.
status: done 2026-11-25
archived: 2026-11-29
resolution: Localized the unsupported-column tooltip template with French nonbreaking spacing and preserved the default composition for custom localizers.

### DW-1000: `_expandedItemKey.Equals(key)` StatusOverview key fragility

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 3 (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs
reason: **`_expandedItemKey.Equals(key)` StatusOverview key fragility** [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs ~line 1761, 1970`] — Two enum values humanizing to the same `StatusLabel` (e.g., a localized override) collapse/expand the wrong group. Narrow edge case; revisit if surfaced by adopter. Reconciliation: Row: DW-0269; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs ~line 1761, 1970.
status: done 2026-11-25
archived: 2026-11-29
resolution: Used stable enum-value keys for StatusOverview rendering and expansion, including a distinct null group.

### DW-1002: Empty-state secondary-text resource key uses raw FQN with `+` (nested) / backtick (generics)

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 3 (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor.cs:128-131
reason: **Empty-state secondary-text resource key uses raw FQN with `+` (nested) / backtick (generics)** [`src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor.cs:128-131`] — `ProjectionType.FullName` for nested types contains `+`; for generic types contains backtick. `.resx` `<data name="">` cannot contain `+` → silent no-op for nested/generic projections. Reconciliation: Row: DW-0271; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor.cs:128-131.
status: done 2026-11-25
archived: 2026-11-29
resolution: Kept existing nested and constructed-name resources and added a stable generic-definition lookup.

### DW-1003: `<AuthorizeView>` flicker on prerender → interactive transition

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 3 (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor:11-29
reason: **`<AuthorizeView>` flicker on prerender → interactive transition** [`src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor:11-29`] — Static-SSR/prerender shows nothing; CTA pops in after hydration. Deliberate per AC2.5 but undocumented; tests don't cover prerender vs interactive timing. UX polish. Reconciliation: Row: DW-0272; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor:11-29.
status: done 2026-11-25
archived: 2026-11-29
resolution: Reserved space for eligible empty-state actions through prerender and authorization, with pending, allowed, and denied rendering coverage.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1003 at src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor:11-29, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1003 at src/Hexalith.FrontComposer.Shell/Components/Rendering/FcProjectionEmptyPlaceholder.razor:11-29, update affected contracts and consumers, and add focused compatibility and regression evidence.

### DW-1004: StatusOverview detail "first item" semantics misleading

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 2 (2026-04-25 human re-pass)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:108
reason: **StatusOverview detail "first item" semantics misleading** [`src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:108, 1308-1309, 1412-1435`] — `g.FirstOrDefault()` is cached at `groupedItems` construction. Expanding a status group shows an arbitrary representative entity with no count or "1 of N" affordance. Story 4-5 expand-in-row carry-over (StatusOverview snapshot grew +163 lines under 4-6 patch pass but the detail semantics originate from 4-5). Re-open if UX surfaces complaints; consider count-and-list affordance. Reconciliation: Row: DW-0273; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/ProjectionRoleBodyEmitter.cs:108, 1308-1309, 1412-1435.
status: done 2026-11-26
archived: 2026-11-29
resolution: Expanded status groups show the localized current-result count and detail for every loaded record in the group.
decision: 2026-08-28 Implement requested change — Implement DW-1004 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement requested change — Implement DW-1004 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.

### DW-1005: `_expandPanelId` Guid changes across component re-mounts — AT cache regression

origin: migrated from legacy ledger ("Deferred from: code review of 4-6-empty-states-field-descriptions-and-unsupported-types — Pass 2 (2026-04-25 human re-pass)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs
reason: **`_expandPanelId` Guid changes across component re-mounts — AT cache regression** [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs ~line 209 of generated emit`] — the per-instance Guid suffix introduced to fix duplicate-id WCAG 4.1.2 collisions also produces a fresh id on every component re-mount under `<Virtualize>` / NavigateTo cycling. AT consumers cached against the previous `aria-controls` will see stale ids. Story 4-5 carry-over. Narrow edge case; revisit if AT user reports surface. Reconciliation: Row: DW-0274; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs ~line 209 of generated emit.
status: done 2026-11-26
archived: 2026-11-29
resolution: Allocated reusable per-view panel slots and scoped generated detail IDs by view, slot, and active row.
decision: 2026-09-06 Stable scoped IDs — Introduce a deterministic view and row scoped panel-ID scheme with multi-instance collision and remount tests.
decision: 2026-09-06 Stable scoped IDs — Introduce a deterministic view and row scoped panel-ID scheme with multi-instance collision and remount tests.

### DW-1014: `BadgeCountService.TotalActionableItems = Sum()` overflow

origin: migrated from legacy ledger ("Deferred from: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22)"), 2026-08-27
location: 3-5-home-directory-badge-counts-and-new-capability-discovery.md
reason: **`BadgeCountService.TotalActionableItems = Sum()` overflow** — theoretical `int` overflow when aggregate exceeds `int.MaxValue`. Unreachable in realistic catalogs (< 50 projections). Reconciliation: Row: DW-0283; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood very low, impact low; Release risk: unrealistic projection counts required for int overflow; Downstream impact: home aggregate count; Owner: Shell runtime owner; Review by: 2026-06-30; Reopen trigger: manifests approach high-cardinality projection counts; Validation: manifest scale review.; Evidence: section: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22).
status: done 2026-11-26
archived: 2026-11-29
resolution: Capped the public badge count and preserved exact Home totals and urgency ordering with widened arithmetic.

### DW-1017: Duplicate FQN in `manifest.Projections` double-counts home card aggregate

origin: migrated from legacy ledger ("Deferred from: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22)"), 2026-08-27
location: 3-5-home-directory-badge-counts-and-new-capability-discovery.md
reason: **Duplicate FQN in `manifest.Projections` double-counts home card aggregate** — governance concern for adopter manifests; escalate to Story 9-4 build-time analyzer. Reconciliation: Row: DW-0286; Split to Story 9.4 manifest governance 2026-05-13; Disposition: split-to-named-story; Reason: duplicate projection FQN enforcement belongs to build-time diagnostics; Residual release-gate risk: low.; Evidence: section: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22).
status: done 2026-11-26
archived: 2026-11-29
resolution: Counts each projection FQN once per Home card and renders a single row for duplicate membership.

### DW-1020: `IActionQueueProjectionCatalogContractTests` reflection shape assertion brittle

origin: migrated from legacy ledger ("Deferred from: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22)"), 2026-08-27
location: 3-5-home-directory-badge-counts-and-new-capability-discovery.md
reason: **`IActionQueueProjectionCatalogContractTests` reflection shape assertion brittle** — `GetMembers(DeclaredOnly).Length == 2` relies on getter-accessor reflection detail. Reconciliation: Row: DW-0289; Split to Story 11.2/9.4 diagnostics governance 2026-05-13; Disposition: split-to-named-story; Reason: reflection-shape brittleness is contract-test governance, not EventStore runtime; Residual release-gate risk: low.; Evidence: section: code review of 3-5-home-directory-badge-counts-and-new-capability-discovery.md (2026-04-22).
status: done 2026-11-26
archived: 2026-11-29
resolution: Asserts the actual declared public property and excludes its accessor without relying on the reflection member count.

### DW-1033: `FrontComposerRegistry.HasFullPageRoute` duplicate-command ambiguity across manifests

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`FrontComposerRegistry.HasFullPageRoute` duplicate-command ambiguity across manifests** — returning `true` when the same command name appears in two bounded contexts is a build-time governance concern (Story 9-4 analyzer). Runtime routing already disambiguates via `{boundedContext}` segment. Reconciliation: Row: DW-0302; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4).
status: done 2026-11-26
archived: 2026-11-29
resolution: Rejects ambiguous command owners with HFC1601 at startup and during late registration, and reports all conflicting contexts.
decision: 2026-09-06 Reject duplicates — Keep the command-name API, detect cross-manifest duplicate full names during validation, and fail startup with a stable diagnostic naming every context.
decision: 2026-09-06 Reject duplicates — Keep the command-name API, detect cross-manifest duplicate full names during validation, and fail startup with a stable diagnostic naming every context.

### DW-1034: `BoundedContextRouteParser` protocol-relative `//evil/x/y`

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`BoundedContextRouteParser` protocol-relative `//evil/x/y`** — `NavigationManager` does not emit or consume protocol-relative URLs in v1; parser would technically resolve `evil` as BC, but there is no path for such input to arrive. Revisit if an adopter wires a custom navigation source. Reconciliation: Row: DW-0303; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4).
status: done 2026-11-26
archived: 2026-11-29
resolution: Rejects network-path references before extracting shell navigation context.

### DW-1035: `BoundedContextRouteParser` encoded-slash `%2F` in segment

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`BoundedContextRouteParser` encoded-slash `%2F` in segment** — low-likelihood in practice; `Uri.AbsolutePath` decoding already normalises `%2F` for absolute URIs. Relative paths carry the raw encoding through, but v1 routes are framework-generated and never emit `%2F`. Reconciliation: Row: DW-0304; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4).
status: done 2026-11-26
archived: 2026-11-29
resolution: Rejects encoded slash and backslash inside a bounded-context segment in absolute and app-relative paths.

### DW-1037: `CommandRouteBuilder.KebabCase` non-ASCII / embedded-whitespace / trailing-dot input

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`CommandRouteBuilder.KebabCase` non-ASCII / embedded-whitespace / trailing-dot input** — C# PascalCase type names are ASCII letters-only by language rules; inputs violating this are already a compiler error upstream. Guard is unnecessary for in-assembly types. Reconciliation: Row: DW-0306; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4).
status: done 2026-11-26
archived: 2026-11-29
resolution: Rejects whitespace and empty qualified-name segments, and applies invariant casing to Unicode identifiers.

### DW-1038: `CommandRouteBuilder.IsInternalRoute` unicode path separators (U+2044 fullwidth slash, etc.)

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`CommandRouteBuilder.IsInternalRoute` unicode path separators (U+2044 fullwidth slash, etc.)** — v1 out of scope; Story 9-4 or a dedicated route-safety analyzer. Reconciliation: Row: DW-0307; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 3 re-review (2026-04-21 pass 4).
status: done 2026-11-26
archived: 2026-11-29
resolution: Rejects Unicode slash and backslash lookalikes in raw and percent-encoded URL paths while preserving query and fragment text.

### DW-1041: `FrontComposerRegistry` constructor throw on `HFC1601` — latent, tied to Story 9-4

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Registration/FrontComposerRegistry.cs
reason: **`FrontComposerRegistry` constructor throw on `HFC1601` — latent, tied to Story 9-4** — `ValidateManifests()` runs in the ctor and can throw `InvalidOperationException` on a DI-resolved singleton, which would cascade-fail circuit startup rather than degrade gracefully. Inert today because `HasFullPageRoute` is tautological (see decision DN6). Revisit when Story 9-4 implements real routing-metadata enforcement; consider moving validation to `OnStart` to avoid DI-time fatals. `src/Hexalith.FrontComposer.Shell/Registration/FrontComposerRegistry.cs:~1325` Reconciliation: Row: DW-0310; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21).
status: done 2026-11-26
archived: 2026-11-29
resolution: The hosted startup validator reports HFC1601 while registry resolution remains available. Invalid late registrations still fail immediately.
decision: 2026-09-06 Hosted startup gate — Move HFC1601 validation to an idempotent hosted startup gate with DI-resolution and host-start tests.

### DW-1054: `ScheduleIdempotentDismiss`/`ScheduleConfirmedDismiss` structural duplication

origin: migrated from legacy ledger ("Deferred from: code review of story 2-5 full adversarial pass (2026-04-17)"), 2026-08-27
location: FcLifecycleWrapper.razor.cs
reason: **`ScheduleIdempotentDismiss`/`ScheduleConfirmedDismiss` structural duplication** — two methods share the same timer/dispose pattern; divergence risk on future changes. Maintenance-only, not a bug. `FcLifecycleWrapper.razor.cs` Reconciliation: Row: DW-0323; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC18, AC21-AC22, AC37; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-5 full adversarial pass (2026-04-17).
status: done 2026-11-26
archived: 2026-11-29
resolution: Uses one dismissal scheduler with outcome-specific deadlines and guards against callbacks from a previous outcome or binding.

### DW-1055: `LifecycleUiState.Idle` C# default property values

origin: migrated from legacy ledger ("Deferred from: code review of story 2-5 full adversarial pass (2026-04-17)"), 2026-08-27
location: LifecycleUiState.cs
reason: **`LifecycleUiState.Idle` C# default property values** — static singleton relies on language defaults for `bool`/`DateTimeOffset?`/`string?`; future property additions may silently default without an explicit entry. No bug today. `LifecycleUiState.cs` Reconciliation: Row: DW-0324; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC18, AC21-AC22, AC37; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-5 full adversarial pass (2026-04-17).
status: done 2026-11-26
archived: 2026-11-29
resolution: Initializes every field of the idle singleton and tests the absence of transition, rejection, and dismissal state.

### DW-1059: `BuildFcLifecycleRejectionCopy` trailing period from `reason` field

origin: migrated from legacy ledger ("Deferred from: code review of story 2-5 full adversarial pass (2026-04-17)"), 2026-08-27
location: CommandFormEmitter.cs
reason: **`BuildFcLifecycleRejectionCopy` trailing period from `reason` field** — `reason + ". " + resolution` may produce "Reason. Resolution." if `reason` already ends with a period. Cosmetic. `CommandFormEmitter.cs` Reconciliation: Row: DW-0328; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC18, AC21-AC22, AC37; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-5 full adversarial pass (2026-04-17).
status: done 2026-11-26
archived: 2026-11-29
resolution: Generated forms join the rejection reason and resolution without adding a second period and preserve existing sentence punctuation.

### DW-1062: HFC2103 diagnostic ID naming vs wrapper bypass log branch

origin: migrated from legacy ledger ("Deferred from: code review of tasks-subtasks.md (story 2-5) (2026-04-17)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **HFC2103 diagnostic ID naming vs wrapper bypass log branch** — `FcFormAbandonmentGuard` logs `HFC2103` when yielding for `WrapperInitiatedNavigation`; the constant name emphasizes Submitting-only suppression. Low-risk clarity follow-up, not a functional defect. Reconciliation: Row: DW-0331; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: section: code review of tasks-subtasks.md (story 2-5) (2026-04-17).
status: done 2026-11-26
archived: 2026-11-29
resolution: Uses a shared guard-suppression name for both HFC2103 events, preserves the published constant as an alias, and documents how to distinguish them.

### DW-1067: Conflicting DisplayLabels across BoundedContext

origin: migrated from legacy ledger ("Deferred from: code review of story 1-5 round 2 (2026-04-14)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-4-drift-detection-and-source-generator-coverage-hardening.md
reason: **Conflicting DisplayLabels across BoundedContext** — Two projections sharing the same `[BoundedContext]` but specifying different `DisplayLabel` values emit silently with no diagnostic. Deferred until bounded-context aggregation is implemented (likely Story 1-6 or later). Reconciliation: Row: DW-0336; Accepted constraint 2026-05-14; Decision owner: FrontComposer SourceTools maintainers; Evidence: DisplayLabel propagation tests and `_bmad-output/implementation-artifacts/11-4-drift-detection-and-source-generator-coverage-hardening.md`; Likelihood: low; Impact: low; Release risk: low because duplicate bounded-context label arbitration is aggregation/product policy, not generated-code validity; Downstream impact: consumers with conflicting labels receive per-declaration propagation but no single aggregate-label arbitration; Review trigger: bounded-context aggregation introduces a single shared descriptor label; Previous owner was Story 11.4.
status: done 2026-11-26
archived: 2026-11-29
resolution: Reports distinct explicit display labels when registrations merge into one bounded context. Keeps the first explicit label and merges both memberships.

### DW-1069: Hint name sanitization for exotic namespace formats

origin: migrated from legacy ledger ("Deferred from: code review of story 1-5 round 2 (2026-04-14)"), 2026-08-27
location: GetQualifiedHintPrefix
reason: **Hint name sanitization for exotic namespace formats** — `GetQualifiedHintPrefix` does not sanitize namespaces from `ToDisplayString()`. Theoretical risk with `global::` or generic types. Pre-existing. Reconciliation: Row: DW-0338; Split to Story 11.4 SourceTools hint-name diagnostics 2026-05-13; Disposition: split-to-named-story; Reason: namespace sanitization is source-generator governance; Residual release-gate risk: low.; Evidence: section: code review of story 1-5 round 2 (2026-04-14).
status: done 2026-11-26
archived: 2026-11-29
resolution: Removes C# keyword escapes from namespace-qualified generated hint names and verifies projection and command sources compile with escaped namespaces.

### DW-1076: Gate emit stage on clean parse of malformed `[Projection]` types

origin: migrated from legacy ledger ("Deferred from: Story 1-8 (Hot Reload & Fluent UI Contingency) — 2026-04-14"), 2026-08-27
location: MalformedProjection_ToleratedWithoutGeneratorException
reason: **Gate emit stage on clean parse of malformed `[Projection]` types** — Story 1.8 Task 2.3 expected contract (a) says "zero generated files for the malformed type". Actual behavior: the generator emits output for any `[Projection]`-decorated type based on Roslyn's error-recovered semantic model. Tolerance properties actually enforced by `MalformedProjection_ToleratedWithoutGeneratorException`: (b) Roslyn surfaces a CS* diagnostic, (c) generator does not throw, (c') generator emits no error-severity diagnostics, (c'') re-compiling the generator's output with the malformed source introduces no *new* CS* errors beyond the original pre-generation set. Together (b–c'') keep the inner loop usable even without (a). Closing (a) requires the emit stage to gate on "all properties parsed cleanly" and is out of Story 1.8 scope. Reconciliation: Row: DW-0345; Split to Story 11.4 SourceTools malformed projection gating 2026-05-13; Disposition: split-to-named-story; Reason: emit gating changes generated-output semantics; Residual release-gate risk: medium for malformed adopter source.; Related: Story 11.4, Story 11.6; Evidence: section: Story 1-8 (Hot Reload & Fluent UI Contingency) — 2026-04-14.
status: done 2026-11-26
archived: 2026-11-29
resolution: Suppresses generated views, registration and shared manifest entries for syntax-invalid projections while keeping compiler diagnostics, healthy siblings and recovery after repair.
decision: 2026-08-28 Implement requested change — Implement DW-1076 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement requested change — Implement DW-1076 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.

### DW-1079: NFR10 end-to-end latency deviation (harness-dominated) — non-harness re-measurement required

origin: migrated from legacy ledger ("Deferred from: code review of story 1-8 round 2 — NFR10 deviation (2026-04-14)"), 2026-08-27
location: docs/hot-reload-guide.md
reason: **NFR10 end-to-end latency deviation (harness-dominated) — non-harness re-measurement required** — Story 1.8 AC1 measurement via Aspire MCP + Claude browser recorded harness-level wall-clock latencies of **~38s** (scenario 1.2, add property) and **~23s** (scenario 1.3, add `[Display(Name=…)]`) on Windows 11 / AMD Ryzen 9 9950X3D / .NET SDK 10.0.104 / commit `6769092` (see `docs/hot-reload-guide.md` §3.1 environment block and §3.2). Both values exceed the NFR10 budget (<2s) by >10×, which per AC1 requires a deferred-work entry. **Caveat:** the `dotnet watch` log (`b4pvifrgb.output` lines 48–67) shows `Hot reload succeeded` within ~1s of every `File updated` event, so the rebuild itself is inside budget — the excess is MCP round-trip + Playwright settle overhead, not the thing under test. **Proposed revised threshold (action):** create a non-harness re-measurement task (stopwatch-in-code or minimal console harness timing file-save → assembly-reload) before the next major release. If the non-harness number is still >2s, escalate to an NFR revision or a generator-performance story; if <2s, retire this deferral and update AC1 to explicitly exclude harness-dominated measurements. Reconciliation: Row: DW-0348; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood medium, impact low; Release risk: harness latency remains non-release-performance evidence; Downstream impact: hot-reload NFR reporting only; Owner: release owner plus Story 11.6 UX/sample owner; Review by: 2026-06-30; Reopen trigger: non-harness measurement exceeds NFR10; Validation: docs/hot-reload-guide.md evidence caveat.; Related: Story 11.5, Story 11.6; Evidence: section: code review of story 1-8 round 2 — NFR10 deviation (2026-04-14).
status: done 2026-11-26
archived: 2026-11-29
resolution: Measured save-to-reload latency directly in Counter.Web and documented the SDK watcher crash and 3.457-3.924 s rebuild results. DW-1990 tracks the escalated performance gap.

### DW-1083: Task 8.3–8.7 test coverage gap

origin: migrated from legacy ledger ("Deferred from: code review of story 2-1 (2026-04-15)"), 2026-08-27
location: Directory.Packages.props
reason: **Task 8.3–8.7 test coverage gap** — 10 bUnit rendering tests, 9 numeric-converter edge-case tests, 5 FcFieldPlaceholder a11y tests, 3 FsCheck property tests all deferred. `FsCheck.Xunit.v3` was added to `Directory.Packages.props` but is unused. Pick up during story 2-2 or a dedicated test-hardening pass; parseability + Counter compile is not a substitute for per-field render/a11y correctness. Reconciliation: Row: DW-0352; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-11-26
archived: 2026-11-29
resolution: Added rendered form and real Range validation coverage, generated numeric converter edge cases, and the three FsCheck properties. The existing placeholder and abandonment tests cover the current contracts.

### DW-1087: `AddHexalithFrontComposer` duplicate `Configure` no-op

origin: migrated from legacy ledger ("Deferred from: code review of story 2-1 (2026-04-15)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`AddHexalithFrontComposer` duplicate `Configure` no-op** — Repeated calls accumulate no-op `services.Configure<StubCommandServiceOptions>(_ => { })` registrations. Low-impact; consider a `TryAdd*`-style guard later. Reconciliation: Row: DW-0356; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-11-26
archived: 2026-11-29
resolution: Registers stub options idempotently and preserves adopter configuration on repeated shell registration.

### DW-1089: CounterProjectionEffects increment race

origin: migrated from legacy ledger ("Deferred from: code review of story 2-1 (2026-04-15)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **CounterProjectionEffects increment race** — Concurrent `ConfirmedAction` events read `_state.Value.Items[0].Count` before the prior `LoadedAction` commits, dropping increments under rapid clicks. Sample code only; documented in Completion Notes. Reconciliation: Row: DW-0358; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-11-26
archived: 2026-11-29
resolution: Applies confirmed increment deltas inside the sample projection reducer and rejects queued deltas from a prior scope.

### DW-1090: DateOnly / DateOnly? `FluentDatePicker` emission

origin: migrated from legacy ledger ("Added during patch pass (2026-04-15)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **DateOnly / DateOnly? `FluentDatePicker` emission** — Fluent UI v5 `FluentDatePicker` is bound to `DateTime?`; `FluentDatePicker<DateOnly>` fails to compile at adopter time. Counter sample does not use `DateOnly`, so not blocking. Route via `FluentTextInput type="date"` with parse converter when the first real `DateOnly`-shaped command lands (or mark unsupported via HFC1004). Reconciliation: Row: DW-0359; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-11-26
archived: 2026-11-29
resolution: Verified the pinned Fluent 5.1 date picker's native DateOnly and nullable DateOnly binding in generated forms, including culture-sensitive input and nullable clearing.
decision: 2026-09-06 Support DateOnly — Emit a text or date conversion bridge and add culture, nullability, and round-trip tests.
decision: 2026-09-06 Support DateOnly — Emit a text or date conversion bridge and add culture, nullability, and round-trip tests.

### DW-1091: Enum without a zero-defined member

origin: migrated from legacy ledger ("Added during patch pass (2026-04-15)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Enum without a zero-defined member** — `FluentSelect` binds `_model.{Prop} = 0` by default and renders the literal `"0"`. Emit an initializer that picks the first declared value, or surface via `[Required]` selection. Revisit when the first command with a non-zero-default enum lands. Reconciliation: Row: DW-0360; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-11-26
archived: 2026-11-29
resolution: Forms and renderers initialize new nonnullable enum fields with the first declared member when zero is undefined. Constructor values, valid zero, nullable selections, and caller-provided models are preserved.

### DW-1102: CircuitHandler infrastructure for Inline popover state on reconnect (`Renderer_CircuitReconnect_WithOpenPopover_ClosesSilentlyAndLogs`)

origin: migrated from legacy ledger ("Deferred from: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **CircuitHandler infrastructure for Inline popover state on reconnect (`Renderer_CircuitReconnect_WithOpenPopover_ClosesSilentlyAndLogs`)** — Story 2-2 spec Task 10.1 #10. Renderer does not subscribe to Blazor's `CircuitHandler.OnConnectionUpAsync`; on a real circuit reconnect, popover state quietly survives but no warning is emitted. Decision-record contract was preserved (the popover _can_ be closed externally via `IInlinePopover.ClosePopoverAsync`), so Story 2-5's destructive-confirmation work can layer the reconnect-aware close on top. Reconciliation: Row: DW-0371; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: section: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap.
status: done 2026-11-26
archived: 2026-11-29
resolution: Scoped circuit handling dismisses generated inline popovers after reconnect without focus interop, logs the result, and preserves pending-open ordering.

### DW-1104: Form `Appearance.Primary` emission for Submit button (CompactInline / FullPage)

origin: migrated from legacy ledger ("Deferred from: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Form `Appearance.Primary` emission for Submit button (CompactInline / FullPage)** — Story 2-2 spec Tasks 10.2#2 + 10.3#6 expected the inner form's submit button to declare `Appearance="Appearance.Primary"`. The form emitter currently emits `<FluentButton Type=Submit>` without an explicit appearance attribute. AC8 hierarchy compliance is therefore observable only via custom CSS / Fluent defaults today; bringing it into the emitter requires re-approving 2-1 form regression tests and was deferred. Reconciliation: Row: DW-0373; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap.
status: done 2026-11-26
archived: 2026-11-29
resolution: Emits explicit Fluent primary appearance on the generated form submit button. Renderer tests exercise CompactInline and FullPage, and generator snapshots pin the output.

### DW-1108: Inline popover does not auto-close on Confirmed in the Counter sample. The renderer's `OnConfirmedAsync` calls `ClosePopoverAsync()`, and the inner Form's `OnConfirmed` callback is wired via `EventCallback.Factory.Create(this, OnConfirmedAsync)`. In bUnit the `Renderer_OneField_PopoverSubmit_InnerFormDispatchesSubmittedAction` test verifies the dispatch reaches `Idle → Submitting → Confirmed`, but the auto-close side-effect is not asserted. In the Counter sample, after submitting the popover stays `opened='true'`. Hypotheses: (a) `OnStateChanged` fires `OnConfirmed` _before_ the renderer's `_popoverOpen=true` re-render lands, so `ClosePopoverAsync()`'s `if (!_popoverOpen) return;` early-out fires; (b) the FluentPopover web component's `Opened` attribute does not honor a re-render flip from `true → false` after the initial mount. Investigate by adding a Counter.Web smoke that asserts popover closure on Confirmed; consider an explicit `await InvokeAsync(StateHasChanged)` in `OpenPopoverAsync` before yielding, or moving `OnConfirmedAsync` to dispatch via the popover registry's bookkeeping. Reconciliation: Row: DW-0377; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings.

origin: migrated from legacy ledger ("Deferred from: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-submodules-and-package-versions.md`
severity: medium
reason: **S3 — Inline popover does not auto-close on Confirmed in the Counter sample.** The renderer's `OnConfirmedAsync` calls `ClosePopoverAsync()`, and the inner Form's `OnConfirmed` callback is wired via `EventCallback.Factory.Create(this, OnConfirmedAsync)`. In bUnit the `Renderer_OneField_PopoverSubmit_InnerFormDispatchesSubmittedAction` test verifies the dispatch reaches `Idle → Submitting → Confirmed`, but the auto-close side-effect is not asserted. In the Counter sample, after submitting the popover stays `opened='true'`. Hypotheses: (a) `OnStateChanged` fires `OnConfirmed` _before_ the renderer's `_popoverOpen=true` re-render lands, so `ClosePopoverAsync()`'s `if (!_popoverOpen) return;` early-out fires; (b) the FluentPopover web component's `Opened` attribute does not honor a re-render flip from `true → false` after the initial mount. Investigate by adding a Counter.Web smoke that asserts popover closure on Confirmed; consider an explicit `await InvokeAsync(StateHasChanged)` in `OpenPopoverAsync` before yielding, or moving `OnConfirmedAsync` to dispatch via the popover registry's bookkeeping. Reconciliation: Row: DW-0377; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings.
status: done 2026-11-24
archived: 2026-11-29
resolution: Verify live popover closure and focus return after confirmation.

### DW-1109: LastUsedValueProvider prefill does not take effect in the Counter sample after Inline-popover submit + navigate-away/back. Submitting `Amount=7` from the Inline popover, navigating to `/domain` and back to `/counter`, then re-opening the popover shows `Amount = 1` (the constructor initializer) instead of the expected `7`. bUnit-side coverage in `DerivedValueProviderChainTests` + `LastUsedSubscriberRuntimeTests` + `LastUsedSubscriberEmitterTests` all pass — meaning the contract holds in isolation. The integration gap is most likely: (a) `LastUsedSubscriberRegistry.Ensure<T>()` is called by the Form's `OnValidSubmitAsync` but the per-command subscriber may not be active in time to observe the Submitted action's typed payload; (b) the `InMemoryStorageService` (Singleton) write is happening but the read on the next render is not finding the key because of the D39 storage-key canonicalization (verify the read side uses the same `FrontComposerStorageKey.Build` canonicalization); (c) the Confirmed action fires but `OnConfirmed` doesn't invoke `Record<TCommand>` on the typed pending entry. Trace by enabling structured logging on the LastUsed subscriber and re-running the S5 scenario; consider adding a Counter.Web integration test that exercises submit → reload → prefill on the StubCommandService path. Reconciliation: Row: DW-0378; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings.

origin: migrated from legacy ledger ("Deferred from: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-submodules-and-package-versions.md`
severity: medium
reason: **S5 — LastUsedValueProvider prefill does not take effect in the Counter sample after Inline-popover submit + navigate-away/back.** Submitting `Amount=7` from the Inline popover, navigating to `/domain` and back to `/counter`, then re-opening the popover shows `Amount = 1` (the constructor initializer) instead of the expected `7`. bUnit-side coverage in `DerivedValueProviderChainTests` + `LastUsedSubscriberRuntimeTests` + `LastUsedSubscriberEmitterTests` all pass — meaning the contract holds in isolation. The integration gap is most likely: (a) `LastUsedSubscriberRegistry.Ensure<T>()` is called by the Form's `OnValidSubmitAsync` but the per-command subscriber may not be active in time to observe the Submitted action's typed payload; (b) the `InMemoryStorageService` (Singleton) write is happening but the read on the next render is not finding the key because of the D39 storage-key canonicalization (verify the read side uses the same `FrontComposerStorageKey.Build` canonicalization); (c) the Confirmed action fires but `OnConfirmed` doesn't invoke `Record<TCommand>` on the typed pending entry. Trace by enabling structured logging on the LastUsed subscriber and re-running the S5 scenario; consider adding a Counter.Web integration test that exercises submit → reload → prefill on the StubCommandService path. Reconciliation: Row: DW-0378; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session E (2026-04-16) — Counter sample E2E findings.
status: done 2026-11-24
archived: 2026-11-29
resolution: Restore the confirmed Amount when reopening the Counter sample.

### DW-1110: Renderer init `LogInformation` volume

origin: migrated from legacy ledger ("Deferred from: code review of story 2-2-action-density-rules-and-rendering-modes/index.md (2026-04-16)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Renderer init `LogInformation` volume** — Generated renderers log `Rendering {CommandType} in {Mode} (density=…)` at Information level on every `OnInitializedAsync`. Low-risk noise in production; consider `LogDebug` or a shell option gate (tracked as low priority in Story 2-2 review findings). Reconciliation: Row: DW-0379; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-2-action-density-rules-and-rendering-modes/index.md (2026-04-16).
status: done 2026-11-26
archived: 2026-11-29
resolution: Generated renderer initialization logs at Debug under the existing event ID, name, and template. Emitter snapshots and a rendered component verify the level.

### DW-1112: `Task.Run` with pre-canceled token short-circuits lifecycle callbacks silently

origin: migrated from legacy ledger ("Deferred from: code review of story 2-1 (2026-04-16)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`Task.Run` with pre-canceled token short-circuits lifecycle callbacks silently** — `StubCommandService` caller receives a `CommandResult` but no `Syncing` / `Confirmed` callbacks ever run if the token was already tripped at schedule time. Low-probability (caller must cancel between `DispatchAsync` return and the Task.Run schedule). Document as a known limitation or defend with an early-exit branch. Reconciliation: Row: DW-0381; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-16).
status: done 2026-11-26
archived: 2026-11-29
resolution: Checks cancellation before acknowledging a stub command, including zero acknowledgment delay and cancellation during ID allocation. Existing legacy and typed post-acceptance behavior is covered.

### DW-1119: W5 [LOW] `InlinePopoverRegistry` per-circuit memory pinning

origin: migrated from legacy ledger ("Deferred from: code review of story 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group A (Contracts) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: low
reason: **W5 [LOW] `InlinePopoverRegistry` per-circuit memory pinning** — registry has no `IDisposable`; latest popover instance is rooted by `_currentlyOpen` until next `OpenAsync` or scope disposal. Small leak per long-lived circuit; verify Scoped DI scope correctly disposes the registry on circuit teardown. Reconciliation: Row: DW-0388; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group A (Contracts) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Allow detached renderers to be collected while the circuit registry remains alive.

### DW-1125: `GridViewSnapshot.FiltersEqual` ignores right-dict key-comparer

origin: migrated from legacy ledger ("Deferred from: code review of story 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group A (Contracts) second pass"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`GridViewSnapshot.FiltersEqual` ignores right-dict key-comparer** — if left and right filter dicts use different `IEqualityComparer<string>` instances, `left.Keys → right.TryGetValue(k)` can false-positive/negative. Requires a canonicalization decision (normalize at construction vs. at compare); revisit when Epic 4 DataGrid filtering lands and real producers exist. Reconciliation: Row: DW-0394; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group A (Contracts) second pass.
status: done 2026-11-26
archived: 2026-11-29
resolution: Compares stored filter entries using ordinal key and value semantics, including mixed comparers and repeated ordinal keys. Caller-supplied dictionary behavior is preserved.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1125, update affected contracts and consumers, and add focused regression evidence.

### DW-1127: `LastUsedValueProvider.TenantGuardTripped` single-fire diagnostic flag is not thread-safe

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group B (Shell + Tests + Counter sample) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`LastUsedValueProvider.TenantGuardTripped` single-fire diagnostic flag is not thread-safe** — the `if (!TenantGuardTripped) { TenantGuardTripped = true; … }` pattern can fire twice if two `RecordAsync` calls overlap on the same scoped instance (Blazor JS-interop callbacks can interleave awaits). Worst case: dev-mode diagnostic logs twice instead of once. Pre-existing, unchanged by Group B; revisit during a dedicated Shell-runtime thread-safety pass (Group C). Reconciliation: Row: DW-0396; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group B (Shell + Tests + Counter sample) chunk.
status: done 2026-11-26
archived: 2026-11-29
resolution: Uses an atomic per-circuit guard so concurrent invalid-scope reads and writes emit one D31 event and one warning without touching storage.

### DW-1130: [MED] Hardcoded English `Cancel` popover label + mixed-language `aria-label`

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: medium
reason: **[MED] Hardcoded English `Cancel` popover label + mixed-language `aria-label`** — no `IStringLocalizer` lookup anywhere in the emitted renderer/form. Out-of-scope for Epic 2. **Defer target:** Epic 3 (Shell & UX) i18n pass. Reconciliation: Row: DW-0399; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC18, AC21-AC22, AC37; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Localized the inline Cancel button and generated form names in English and French.

### DW-1133: [MED] `TimeOnly` end-to-end compile path not verified

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: medium
reason: **[MED] `TimeOnly` end-to-end compile path not verified** — `FormFieldTypeCategory.TimeInput` routes through `EmitTextInput` which binds `string?` to a `TimeOnly` property without a visible parse/format bridge. No integration-compile test exists for a `TimeOnly`-typed command property. **Defer target:** SourceTools integration-test expansion pass. Reconciliation: Row: DW-0402; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `TimeOnly` properties now render through `FluentTimePicker<TimeOnly>`, and `FluentTypedFieldRuntimeTests.TimeEditorPreservesTypedBindingAndFullDayRange` compiles and drives the generated form for nullable and non-nullable cases.

### DW-1136: [LOW] `NavigateToReturnPath` log template includes user-controlled `{ReturnPath}`

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: low
reason: **[LOW] `NavigateToReturnPath` log template includes user-controlled `{ReturnPath}`** — theoretical log-forging vector against sinks that do not escape CRLF. **Defer target:** Epic 9 log-audit pass. Reconciliation: Row: DW-0405; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Keep the structured correlation ID and omit rejected path input from the fallback event.

### DW-1139: [LOW → deferred] `Array.IndexOf(ShowFieldsOnly, ...)` per-field lookup (P39)

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: low
reason: **[LOW → deferred] `Array.IndexOf(ShowFieldsOnly, ...)` per-field lookup (P39)** — emitted form field-filter is O(n) per field render. HFC1011 caps commands at 200 properties and `ShowFieldsOnly` arrays are typically 1–5 items, so real-world impact is low. Pre-computing a `HashSet<string>` would require a state field + `OnParametersSet` hook + snapshot re-approval. Defer to next emitter polish pass. Reconciliation: Row: DW-0408; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2, Story 11.4; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group C (SourceTools layer) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Use ordinal membership for multi-field filters in generated forms.

### DW-1140: [MED] Static caches in `ConstructorDefaultValueProvider` / `ExplicitDefaultValueProvider` never invalidated on hot-reload

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: medium
reason: **[MED] Static caches in `ConstructorDefaultValueProvider` / `ExplicitDefaultValueProvider` never invalidated on hot-reload** — dev changes to `[DefaultValue(x)]` are masked until process restart. **Defer target:** Epic 9 hot-reload pass (companion to Story 1-8 contingency). Reconciliation: Row: DW-0409; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Invalidate both derived-value caches through the runtime metadata-update handler.

### DW-1142: [LOW] `FrontComposerStorageKey.Build` has no key-length cap

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: low
reason: **[LOW] `FrontComposerStorageKey.Build` has no key-length cap** — deeply-nested generic FQN + long email could exceed backend key-length limits (~5KB browser localStorage). **Defer target:** Story 5-2 (ETag caching + storage contract). Reconciliation: Row: DW-0411; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Keys over 512 characters now use a versioned `v2` format that SHA-256-hashes oversized segments. LastUsed reads fall back to the legacy key, and the next record migrates it.
decision: 2026-09-06 Versioned bounded hash — Define a maximum and versioned format that hashes oversized variable segments, retain legacy fallback reads, and add boundary and collision tests.

### DW-1145: [LOW] `LastUsedSubscriberRegistry` partial-init leak

origin: migrated from legacy ledger ("Deferred from: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
severity: low
reason: **[LOW] `LastUsedSubscriberRegistry` partial-init leak** — subscriber ctor that allocates then throws leaves the unmanaged resource undisposed. Low-likelihood given subscriber shapes (no unmanaged resources by convention). **Defer target:** Epic 9. Reconciliation: Row: DW-0414; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 2-2-action-density-rules-and-rendering-modes (2026-04-16) — Group D (Shell services + Fluxor state + JS module) chunk.
status: done 2026-11-24
archived: 2026-11-29
resolution: Release partial Fluxor subscriptions and cancellation state on activation failure.

### DW-1156: Decorative theme toggle icons

origin: migrated from legacy ledger ("Deferred from: story 3-1-shell-layout-theme-and-typography (2026-04-18)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Decorative theme toggle icons** — Story 3-1 D5 specified `Icons.Regular.Size20.WeatherSunny / WeatherMoon / DesktopMac` on the theme toggle menu. `Microsoft.FluentUI.AspNetCore.Components.Icons` is only available up to v4.14 (net8.0 only); no v5 RC2-compatible Icons package exists yet. Toggle ships text-only; labels carry the full accessible meaning and AC3 still holds. **Defer target:** swap icons back in when a v5-compatible Icons package ships (likely bundled with 5.0 GA). Reconciliation: Row: DW-0425; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: story 3-1-shell-layout-theme-and-typography (2026-04-18).
status: done 2026-11-27
archived: 2026-11-29
resolution: Light, Dark, and System use the requested decorative Fluent UI v5 menu icons and retain their localized labels and accessible names.

### DW-1160: `FcLifecycleWrapper` inline-copy → `IStringLocalizer<FcShellResources>` migration

origin: migrated from legacy ledger ("Deferred from: story 3-1-shell-layout-theme-and-typography (2026-04-18)"), 2026-08-27
location: FcShellResources.fr.resx
reason: **`FcLifecycleWrapper` inline-copy → `IStringLocalizer<FcShellResources>` migration** — 3-1 seeded the FR lifecycle labels in `FcShellResources.fr.resx` (closing Story 2-4 Known Gap G2). The wrapper itself still uses inline strings. Non-blocking follow-up PR. **Defer target:** Story 3-2 or dedicated follow-up PR. Reconciliation: Row: DW-0429; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: story 3-1-shell-layout-theme-and-typography (2026-04-18).
status: done 2026-11-27
archived: 2026-11-29
resolution: Command lifecycle badges, message bars, prompt and recovery copy now resolve from the English and French shell resources. Adopter-provided rejection text retains precedence.

### DW-1166: Missing `descriptionKey` resource fallback

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Missing `descriptionKey` resource fallback** — `IShortcutService.Register` accepts any string; missing resource key renders raw key in shortcut reference view. Validation (resource-key existence check or warning HFC diagnostic on Register) deferred. **Defer target:** v1.x. Reconciliation: Row: DW-0435; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3).
status: done 2026-11-27
archived: 2026-11-29
resolution: Optional shortcut descriptions render only when their resource resolves in the current culture. The binding remains available if the resource is missing.

### DW-1171: `FilterEffects.TimeProvider` only used for `CapturedAt` timestamp — D8 wording implies debounce-anchoring

origin: migrated from legacy ledger ("Deferred from: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`FilterEffects.TimeProvider` only used for `CapturedAt` timestamp — D8 wording implies debounce-anchoring** — Story 3-6 owns the 250 ms persistence debounce via its own TimeProvider; 4-3 does not need a second debounce. No behavioural defect, but the D8 text "TimeProvider-anchored" is misleading — clarify with a Known-Gap entry or reword D8 when the story is finalised. Reconciliation: Row: DW-0440; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2).
status: done 2026-11-27
archived: 2026-11-29
resolution: FilterEffects documentation now states that it timestamps and dispatches captures immediately. DataGridNavigationEffects owns the 250 ms storage debounce.

### DW-1172: `FcFilterEmptyState` does not guard against `TotalCount < 0`

origin: migrated from legacy ledger ("Deferred from: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`FcFilterEmptyState` does not guard against `TotalCount < 0`** — Contract-impossible in production, but an explicit `ArgumentOutOfRangeException` at the component boundary would catch buggy callers. Low priority; add alongside any future component-hardening pass. Reconciliation: Row: DW-0441; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2).
status: done 2026-11-27
archived: 2026-11-29
resolution: The filtered-empty component rejects negative total counts when applying parameters and continues to accept zero and positive values.

### DW-1174: `FcStatusFilterChips.HumanizeSlotName` returns raw `slot.ToString()`

origin: migrated from legacy ledger ("Deferred from: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`FcStatusFilterChips.HumanizeSlotName` returns raw `slot.ToString()`** — "InProgress" renders literally instead of "In progress" / "En cours". Already in the story's Known Gaps; logging here so the review record matches the gap ledger. Reconciliation: Row: DW-0443; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2).
status: done 2026-11-27
archived: 2026-11-29
resolution: Status chips use English and French slot resources for visible and accessible names, with deterministic sentence casing if a resource is missing. Filter keys and dispatch still use enum names.
decision: 2026-09-06 Localize enum keys — Resolve resources by BadgeSlot name, add English and French values, and fall back to deterministic sentence case.
decision: 2026-09-06 Localize enum keys — Resolve resources by BadgeSlot name, add English and French values, and fall back to deterministic sentence case.

### DW-1177: Generated command form preservation tests (AC4 / T9.5) — needs bUnit harness combining a generated `EditForm` with `IProjectionConnectionState` injection and field-edit simulation; the existing form preservation argument is structural ("connection UI is outside the form") but not test-witnessed. Reconciliation: Row: DW-0446; Split to Story 11.6 generated command form preservation coverage 2026-05-13; Disposition: split-to-named-story; Reason: bUnit generated form harness is Shell UX/sample coverage; Residual release-gate risk: low.; Related: Story 11.6; Evidence: section: code review of 5-3-signalr-connection-and-disconnection-handling Pass-1 (2026-04-26).

origin: migrated from legacy ledger ("Deferred from: code review of 5-3-signalr-connection-and-disconnection-handling Pass-1 (2026-04-26)"), 2026-08-27
location: EditForm
reason: **P4 — Generated command form preservation tests (AC4 / T9.5)** — needs bUnit harness combining a generated `EditForm` with `IProjectionConnectionState` injection and field-edit simulation; the existing form preservation argument is structural ("connection UI is outside the form") but not test-witnessed. Reconciliation: Row: DW-0446; Split to Story 11.6 generated command form preservation coverage 2026-05-13; Disposition: split-to-named-story; Reason: bUnit generated form harness is Shell UX/sample coverage; Residual release-gate risk: low.; Related: Story 11.6; Evidence: section: code review of 5-3-signalr-connection-and-disconnection-handling Pass-1 (2026-04-26).
status: done 2026-11-27
archived: 2026-11-29
resolution: A bUnit test edits a generated command form and verifies its model, EditContext, and modified state through rendered disconnect and reconnect transitions.

### DW-1184: `IState<LoadedPageState>` dependency in `ProjectionFallbackRefreshScheduler` is a Fluxor anti-pattern [`ProjectionFallbackRefreshScheduler.cs:8`] — Services should observe state via reducers/effects, not by holding `IState<>` directly. Refactor to dispatch a Compare action and let a reducer compute Changed. Defer target: Story 5-5 or 5-6 architectural cleanup. Reconciliation: Row: DW-0453; Split to Shell architecture cleanup 2026-05-13; Disposition: split-to-named-story; Reason: Fluxor service-state dependency refactor is architectural cleanup, not release blocker; Residual release-gate risk: low.; Evidence: ProjectionFallbackRefreshScheduler.cs:8.

origin: migrated from legacy ledger ("Deferred from: code review of 5-4-reconnection-reconciliation-and-batched-updates (2026-04-26 bmad-code-review Pass-1)"), 2026-08-27
location: ProjectionFallbackRefreshScheduler.cs:8
reason: **W3 — `IState<LoadedPageState>` dependency in `ProjectionFallbackRefreshScheduler` is a Fluxor anti-pattern** [`ProjectionFallbackRefreshScheduler.cs:8`] — Services should observe state via reducers/effects, not by holding `IState<>` directly. Refactor to dispatch a Compare action and let a reducer compute Changed. **Defer target:** Story 5-5 or 5-6 architectural cleanup. Reconciliation: Row: DW-0453; Split to Shell architecture cleanup 2026-05-13; Disposition: split-to-named-story; Reason: Fluxor service-state dependency refactor is architectural cleanup, not release blocker; Residual release-gate risk: low.; Evidence: ProjectionFallbackRefreshScheduler.cs:8.
status: done 2026-11-27
archived: 2026-11-29
resolution: The registered fallback scheduler dispatches a Fluxor comparison. The reducer classifies the current page and applies the response in one turn, with stale-admission checks.

### DW-1187: `ProjectionSchemaMismatchException` preserves payload-derived `JsonException.Message` on `InnerException` [`ProjectionSchemaMismatchException.cs`] — The diagnostic log site uses redacted exception type names only. The propagated exception carries inner-exception payload context that callers may log directly. Redaction policy is borderline; defer to T7/D12 hardening pass alongside Story 5-6 observability work. Reconciliation: Row: DW-0456; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact medium; Release risk: propagated inner exception could leak if a caller logs it raw; Downstream impact: consumer logging discipline; Owner: telemetry/redaction owner; Review by: 2026-06-30; Reopen trigger: public log sink captures raw ProjectionSchemaMismatchException.InnerException.Message; Validation: EventStoreDiagnosticsTests redacted log paths.; Evidence: ProjectionSchemaMismatchException.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 5-4-reconnection-reconciliation-and-batched-updates (2026-04-26 bmad-code-review Pass-1)"), 2026-08-27
location: ProjectionSchemaMismatchException.cs
reason: **W6 — `ProjectionSchemaMismatchException` preserves payload-derived `JsonException.Message` on `InnerException`** [`ProjectionSchemaMismatchException.cs`] — The diagnostic log site uses redacted exception type names only. The propagated exception carries inner-exception payload context that callers may log directly. Redaction policy is borderline; defer to T7/D12 hardening pass alongside Story 5-6 observability work. Reconciliation: Row: DW-0456; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact medium; Release risk: propagated inner exception could leak if a caller logs it raw; Downstream impact: consumer logging discipline; Owner: telemetry/redaction owner; Review by: 2026-06-30; Reopen trigger: public log sink captures raw ProjectionSchemaMismatchException.InnerException.Message; Validation: EventStoreDiagnosticsTests redacted log paths.; Evidence: ProjectionSchemaMismatchException.cs.
status: done 2026-11-27
archived: 2026-11-29
resolution: Schema mismatch exceptions retain the projection identity and safe message. Fresh query diagnostics still report the parser category without carrying the raw exception.
decision: 2026-08-28 Implement requested change — Implement DW-1187 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement requested change — Implement DW-1187 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.

### DW-1198: Adopter Singleton override of `NewItemIndicatorStateService` leaks timers [`Shell/Extensions/ServiceCollectionExtensions.cs:308-340`] — DI lifetime guard is broader than Story 5-5; track as Story 9-4 governance. Reconciliation: Row: DW-0467; Split to Story 9.4 DI lifetime governance 2026-05-13; Disposition: split-to-named-story; Reason: singleton override guard is cross-cutting DI policy; Residual release-gate risk: low.; Evidence: Shell/Extensions/ServiceCollectionExtensions.cs:308-340.

origin: migrated from legacy ledger ("Deferred from: code review of 5-5-command-idempotency-and-optimistic-updates (2026-04-26)"), 2026-08-27
location: ServiceCollectionExtensions.cs:308-340
reason: **D7 — Adopter Singleton override of `NewItemIndicatorStateService` leaks timers** [`Shell/Extensions/ServiceCollectionExtensions.cs:308-340`] — DI lifetime guard is broader than Story 5-5; track as Story 9-4 governance. Reconciliation: Row: DW-0467; Split to Story 9.4 DI lifetime governance 2026-05-13; Disposition: split-to-named-story; Reason: singleton override guard is cross-cutting DI policy; Residual release-gate risk: low.; Evidence: Shell/Extensions/ServiceCollectionExtensions.cs:308-340.
status: done 2026-11-27
archived: 2026-11-29
resolution: Quickstart checks indicator service lifetimes during registration and host startup. Scoped adopter implementations remain supported.

### DW-1213: `DispatchNeedsReviewLifecycle` lacks an explicit "evicted" reason flag for `FcLifecycleWrapper` [`State/PendingCommands/PendingCommandStateService.cs:DispatchNeedsReviewLifecycle`] — Both `Transition` overloads forward to the same path with `idempotencyResolved=false`; users see a generic Rejected outcome with no signal that this was a cap eviction. Meaningful fix requires extending `ILifecycleStateService.Transition` with an `eviction` reason flag — a contract change tracked under Story 9-4 governance. Reconciliation: Row: DW-0482; Split to Story 9.4 lifecycle contract governance 2026-05-13; Disposition: split-to-named-story; Reason: explicit eviction reason requires ILifecycleStateService contract change; Residual release-gate risk: medium.; Evidence: State/PendingCommands/PendingCommandStateService.cs:DispatchNeedsReviewLifecycle.

origin: migrated from legacy ledger ("Deferred from: code review of 5-5-command-idempotency-and-optimistic-updates Pass 2 (2026-04-26)"), 2026-08-27
location: PendingCommandStateService.cs:DispatchNeedsReviewLifecycle
reason: **P2-D14 — `DispatchNeedsReviewLifecycle` lacks an explicit "evicted" reason flag for `FcLifecycleWrapper`** [`State/PendingCommands/PendingCommandStateService.cs:DispatchNeedsReviewLifecycle`] — Both `Transition` overloads forward to the same path with `idempotencyResolved=false`; users see a generic Rejected outcome with no signal that this was a cap eviction. Meaningful fix requires extending `ILifecycleStateService.Transition` with an `eviction` reason flag — a contract change tracked under Story 9-4 governance. Reconciliation: Row: DW-0482; Split to Story 9.4 lifecycle contract governance 2026-05-13; Disposition: split-to-named-story; Reason: explicit eviction reason requires ILifecycleStateService contract change; Residual release-gate risk: medium.; Evidence: State/PendingCommands/PendingCommandStateService.cs:DispatchNeedsReviewLifecycle.
status: done 2026-11-27
archived: 2026-11-29
resolution: Capacity eviction marks the pending snapshot and lifecycle transition explicitly. The wrapper displays and announces localized capacity feedback, including on replay.
decision: 2026-08-27 Implement the change — Implement the behavior requested by DW-1213, update affected contracts and consumers, and add focused regression evidence.

### DW-1219: `ProjectionSlotSelectorException` `DocsLink` URL hard-coded. Defer to Story 6-6 (build-time validation, error boundaries & diagnostics) which owns canonical HFC docs URL governance. Reconciliation: Row: DW-0488; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: D5 — `ProjectionSlotSelectorException` `DocsLink` URL hard-coded. Defer to Story 6-6 (build-time validation, error boundaries & diagnostics) which owns canonical HFC docs URL governance. Reconciliation: Row: DW-0488; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).
status: done 2026-11-27
archived: 2026-11-29
resolution: The projection slot exception derives its HFC1038 help link from the same canonical diagnostic URL definition used by SourceTools.

### DW-1220: Group B carry-forward: `ProjectionSlotRegistry.Resolve` `RegistryKey.FieldName` is ordinal case-sensitive without explicit comparer or normalization at registration. Reconciliation: Row: DW-0489; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: B1 — Group B carry-forward: `ProjectionSlotRegistry.Resolve` `RegistryKey.FieldName` is ordinal case-sensitive without explicit comparer or normalization at registration. Reconciliation: Row: DW-0489; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).
status: done 2026-11-27
archived: 2026-11-29
resolution: Make field key comparison and hashing explicitly ordinal and case-sensitive. Cover independent case variants and unmatched casing.

### DW-1223: Group B carry-forward: `Resolve` does not validate `projectionType` (open generic, interface, abstract) and silently returns null. Reconciliation: Row: DW-0492; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: B4 — Group B carry-forward: `Resolve` does not validate `projectionType` (open generic, interface, abstract) and silently returns null. Reconciliation: Row: DW-0492; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-3-level-3-slot-level-field-replacement, Group A — Contracts (2026-04-30).
status: done 2026-11-27
archived: 2026-11-29
resolution: Validate that the lookup type can close the slot context. Preserve valid closed interface and abstract type registrations and generated fallback.

### DW-1229: `RenderDefault?.Invoke(context)(builder)` does not null-check the inner `RenderFragment<T>` return [`FcFieldSlotHost.cs:79`] — spec-compliant authors do not return null fragments; low real-world risk. Reconciliation: Row: DW-0498; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: FcFieldSlotHost.cs:79.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: FcFieldSlotHost.cs:79
reason: GB-D1 — `RenderDefault?.Invoke(context)(builder)` does not null-check the inner `RenderFragment<T>` return [`FcFieldSlotHost.cs:79`] — spec-compliant authors do not return null fragments; low real-world risk. Reconciliation: Row: DW-0498; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: FcFieldSlotHost.cs:79.
status: done 2026-11-27
archived: 2026-11-29
resolution: Treat a null default render fragment as empty output.

### DW-1230: Sequence-number stability across descriptor-present vs RenderDefault branches in `FcFieldSlotHost.BuildRenderTree` [`FcFieldSlotHost.cs:79,83-85`] — Blazor diff handles distinct subtree branches via the parent component boundary. Reconciliation: Row: DW-0499; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: FcFieldSlotHost.cs:79,83-85.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: FcFieldSlotHost.cs:79
reason: GB-D2 — Sequence-number stability across descriptor-present vs RenderDefault branches in `FcFieldSlotHost.BuildRenderTree` [`FcFieldSlotHost.cs:79,83-85`] — Blazor diff handles distinct subtree branches via the parent component boundary. Reconciliation: Row: DW-0499; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: FcFieldSlotHost.cs:79,83-85.
status: done 2026-11-27
archived: 2026-11-29
resolution: Give the generated fallback a dedicated render region. Verify that role switches isolate fallback and override error boundaries.

### DW-1233: `Resolve` does not log telemetry on null-return / ambiguous-flag fall-through [`ProjectionSlotRegistry.cs:202-216`] — defer to Story 6-6 rich runtime diagnostics per spec lines 461-462. Reconciliation: Row: DW-0502; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: ProjectionSlotRegistry.cs:202-216.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:202-216
reason: GB-D5 — `Resolve` does not log telemetry on null-return / ambiguous-flag fall-through [`ProjectionSlotRegistry.cs:202-216`] — defer to Story 6-6 rich runtime diagnostics per spec lines 461-462. Reconciliation: Row: DW-0502; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: ProjectionSlotRegistry.cs:202-216.
status: done 2026-11-27
archived: 2026-11-29
resolution: Emit bounded Debug reasons when lookup falls back while preserving exact-role and role-agnostic selection.

### DW-1238: `ProjectionRole?` not validated via `Enum.IsDefined` in `AddSlotOverride` [`ProjectionSlotServiceCollectionExtensions.cs:122`] — defensible; runtime resolve simply finds no entry on undefined enum value. Reconciliation: Row: DW-0507; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotServiceCollectionExtensions.cs:122.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotServiceCollectionExtensions.cs:122
reason: GB-D10 — `ProjectionRole?` not validated via `Enum.IsDefined` in `AddSlotOverride` [`ProjectionSlotServiceCollectionExtensions.cs:122`] — defensible; runtime resolve simply finds no entry on undefined enum value. Reconciliation: Row: DW-0507; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotServiceCollectionExtensions.cs:122.
status: done 2026-11-27
archived: 2026-11-29
resolution: Reject undefined projection roles at both AddSlotOverride overloads and during descriptor source hydration.

### DW-1265: `Field.DisplayName` is a compile-time English literal baked by source generator; runtime culture changes do not propagate to slot context labels [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:417,520`] — full localization of generated metadata is Story 6-6 / Story 9 scope; AC9 v1 promise is type-stable label channel. Reconciliation: Row: DW-0534; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:417,520.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:417
reason: GC-D2 — `Field.DisplayName` is a compile-time English literal baked by source generator; runtime culture changes do not propagate to slot context labels [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:417,520`] — full localization of generated metadata is Story 6-6 / Story 9 scope; AC9 v1 promise is type-stable label channel. Reconciliation: Row: DW-0534; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs:417,520.
status: done 2026-11-29
archived: 2026-11-29
resolution: Generated field slots resolve adopter translations on render, keep explicit display labels, and fall back when a resource is missing or blank. Implementation 7008bffd.

### DW-1303: DN1 (annotation seam expansion) — `EmitDevModeAnnotation` is wired only at the projection-view body and the unsupported-placeholder cell. Story 6-6 should expand to FcDataGrid columns, FcEmptyStateBody surfaces, Story 6-3 slot dispatch, and Story 6-4 view-override dispatch so AC9 ("overlay reveals at least one Story 6-1 annotation, one Story 6-3 slot override, one Story 6-4 full replacement") becomes enforceable in the Counter sample. Also populate `HasActiveOverride`, `DiagnosticId`, `Role`, and non-Default `CurrentLevel` at each seam. [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs`] Reconciliation: Row: DW-0572; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs.

origin: migrated from legacy ledger ("Patches deferred from Story 6-5 review (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs
reason: DN1 (annotation seam expansion) — `EmitDevModeAnnotation` is wired only at the projection-view body and the unsupported-placeholder cell. Story 6-6 should expand to FcDataGrid columns, FcEmptyStateBody surfaces, Story 6-3 slot dispatch, and Story 6-4 view-override dispatch so AC9 ("overlay reveals at least one Story 6-1 annotation, one Story 6-3 slot override, one Story 6-4 full replacement") becomes enforceable in the Counter sample. Also populate `HasActiveOverride`, `DiagnosticId`, `Role`, and non-Default `CurrentLevel` at each seam. [`src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs`] Reconciliation: Row: DW-0572; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.SourceTools/Emitters/RazorEmitter.cs.
status: done 2026-11-29
archived: 2026-11-29
resolution: The Debug overlay identifies generated grid columns and empty states and reports active or faulted Level 3 and Level 4 replacements. Implementation a53177c5.

### DW-1305: MSBuild symbol gate (`#if HEXALITH_FRONTCOMPOSER_SHELL` defined via Shell-package `.targets`) so headless adopters consuming Contracts + SourceTools without Shell can still compile the generated Razor. Important for Epic 8 MCP path. [`src/Hexalith.FrontComposer.SourceTools/`, `src/Hexalith.FrontComposer.Shell/build/`] Reconciliation: Row: DW-0574; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4, Story 11.5; Evidence: src/Hexalith.FrontComposer.SourceTools/.

origin: migrated from legacy ledger ("Patches deferred from Story 6-5 review (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/
reason: DN4 — MSBuild symbol gate (`#if HEXALITH_FRONTCOMPOSER_SHELL` defined via Shell-package `.targets`) so headless adopters consuming Contracts + SourceTools without Shell can still compile the generated Razor. Important for Epic 8 MCP path. [`src/Hexalith.FrontComposer.SourceTools/`, `src/Hexalith.FrontComposer.Shell/build/`] Reconciliation: Row: DW-0574; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4, Story 11.5; Evidence: src/Hexalith.FrontComposer.SourceTools/.
status: done 2026-11-29
archived: 2026-11-29
resolution: Headless compiler, project-reference, and NuGet consumers generate MCP and registration metadata without Shell-dependent artifacts or routes. Implementation 7e826405.

### DW-1306: Either split `Hexalith.FrontComposer.Contracts.DevMode` into a dedicated assembly OR mark dev-mode contract types `[EditorBrowsable(Never)]` + ship a Roslyn analyzer that flags production references. Story 6-6 / Story 9-4. [`src/Hexalith.FrontComposer.Contracts/DevMode/`] Reconciliation: Row: DW-0575; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.Contracts/DevMode/.

origin: migrated from legacy ledger ("Patches deferred from Story 6-5 review (2026-05-01)"), 2026-08-27
location: src/Hexalith.FrontComposer.Contracts/DevMode/
reason: DN5 — Either split `Hexalith.FrontComposer.Contracts.DevMode` into a dedicated assembly OR mark dev-mode contract types `[EditorBrowsable(Never)]` + ship a Roslyn analyzer that flags production references. Story 6-6 / Story 9-4. [`src/Hexalith.FrontComposer.Contracts/DevMode/`] Reconciliation: Row: DW-0575; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: src/Hexalith.FrontComposer.Contracts/DevMode/.
status: done 2026-11-29
archived: 2026-11-29
resolution: Overlay-only contracts are hidden from editor completion and HFC1072 flags direct references in production code. Packaged consumer and Contracts ApiCompat checks passed. Implementation 6e202c22.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1306, update affected contracts and consumers, and add focused regression evidence.

### DW-1421: AC5 FcDevModeAnnotation nested button traps: `FcDevModeAnnotation.razor` was not modified in Story 11.6; no executable bUnit test proves absence of nested interactive role traps when the annotation is injected inside a DataGrid cell or other interactive host. Split to Story 11.3/11.4 per row classification. Owner: Story 11.3/11.4.

origin: migrated from legacy ledger ("Deferred from: code review of 11-6-shell-ux-accessibility-and-sample-coverage-follow-ups (2026-05-13)"), 2026-08-27
location: FcDevModeAnnotation.razor
reason: **W1 — AC5 FcDevModeAnnotation nested button traps:** `FcDevModeAnnotation.razor` was not modified in Story 11.6; no executable bUnit test proves absence of nested interactive role traps when the annotation is injected inside a DataGrid cell or other interactive host. Split to Story 11.3/11.4 per row classification. Owner: Story 11.3/11.4.
status: done 2026-11-29
archived: 2026-11-29
resolution: A Debug bUnit regression exercises generated virtualized grid cells and proves annotation and interactive slot controls remain independent. Implementation 9cc6ff75.

### DW-1427: `RazorEmitter.AppendNode` blank-AnnotationKey dedup display: When `AnnotationKey` is blank, the cycle-detection key uses `SourceComponentIdentity` but the emitted Razor comment still shows empty parentheses. Cosmetic dev-tool output only. Owner: dev-mode overlay polish pass.

origin: migrated from legacy ledger ("Deferred from: code review of 11-6-shell-ux-accessibility-and-sample-coverage-follow-ups (2026-05-13)"), 2026-08-27
location: RazorEmitter.AppendNode
reason: **W7 — `RazorEmitter.AppendNode` blank-AnnotationKey dedup display:** When `AnnotationKey` is blank, the cycle-detection key uses `SourceComponentIdentity` but the emitted Razor comment still shows empty parentheses. Cosmetic dev-tool output only. Owner: dev-mode overlay polish pass.
status: done 2026-11-29
archived: 2026-11-29
resolution: Starter tree comments use the same escaped fallback source identity as duplicate notices when the annotation key is blank. Implementation cb4b9bc9.

### DW-1474: `classify_context` returns `rerun-review` for local-candidate evidence when `run_attempt > 1`: A developer running `python eng/release_evidence.py classify-release --run-attempt 2` locally is classified as `rerun-review` (never publish-authorized) with `next_owner_action="create a fresh dispatch or new tag"` — misleading for the local case where no real prior run exists. Deferred: low-impact UX issue; classification is still fail-closed. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:617-622`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 5 (2026-05-18)"), 2026-08-27
location: eng/release_evidence.py
reason: **CR-12-4-Def16 — `classify_context` returns `rerun-review` for local-candidate evidence when `run_attempt > 1`:** A developer running `python eng/release_evidence.py classify-release --run-attempt 2` locally is classified as `rerun-review` (never publish-authorized) with `next_owner_action="create a fresh dispatch or new tag"` — misleading for the local case where no real prior run exists. Deferred: low-impact UX issue; classification is still fail-closed. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:617-622`.
status: done 2026-11-23
archived: 2026-11-29
resolution: A local retry remains a local candidate and reports the hosted-event requirement. Hosted reruns, fork evidence and partial publication retain their existing precedence.

### DW-1495: `test_payload.get("status", args.test_status)` accepts `None`: Defaults via fallthrough; `BLOCKING_CHECKS` comparison fails-closed when status != "valid". Pick up alongside P204 (trx_present string-bool truthiness). Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1041`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1041
reason: **CR-12-4-Def52 — `test_payload.get("status", args.test_status)` accepts `None`:** Defaults via fallthrough; `BLOCKING_CHECKS` comparison fails-closed when status != "valid". Pick up alongside P204 (trx_present string-bool truthiness). Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1041`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Classification reports malformed test-result status as invalid, including explicit null, and uses the CLI fallback when status is absent. Regression covered by tests/eng/test_release_evidence_v2.py.

### DW-1520: `fallback_complete` evidence-root prefix detection uses `.name` (last component): Blind Hunter BH-013 — collides with directories sharing the leaf name (e.g., `work` dir + `work/foo.md`). Production evidence-root is conventionally `release-evidence`; collisions unlikely. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1566-1574`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: foo.md
reason: **CR-12-4-Def61 — `fallback_complete` evidence-root prefix detection uses `.name` (last component):** Blind Hunter BH-013 — collides with directories sharing the leaf name (e.g., `work` dir + `work/foo.md`). Production evidence-root is conventionally `release-evidence`; collisions unlikely. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1566-1574`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Fallback validation resolves the evidence file before reporting a duplicate root prefix, allowing a valid same-name child directory. Regression covered by tests/eng/test_release_evidence_v2.py.

### DW-1521: `project_property` does not handle `<Choose><When><PropertyGroup>` nested constructs: Blind Hunter BH-014 — MSBuild-conditional property declarations wrapped in `<Choose>` rather than on the PropertyGroup itself are read as unconditional. No current csproj uses this pattern. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:884-897`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:884-897
reason: **CR-12-4-Def62 — `project_property` does not handle `<Choose><When><PropertyGroup>` nested constructs:** Blind Hunter BH-014 — MSBuild-conditional property declarations wrapped in `<Choose>` rather than on the PropertyGroup itself are read as unconditional. No current csproj uses this pattern. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:884-897`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Package inventory reads unconditional project-level properties and ignores conditional and nested MSBuild groups. Regression covered by tests/eng/test_release_evidence_v2.py.

### DW-1527: `ReleaseBudgetUsesManifestTagWhenAppending` test doesn't exercise manifest-tag-missing fallback: Blind Hunter BH-036 + Edge Case Hunter EC-29 — coverage gap. Pick up alongside Def67. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2649-2680`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2649-2680
reason: **CR-12-4-Def68 — `ReleaseBudgetUsesManifestTagWhenAppending` test doesn't exercise manifest-tag-missing fallback:** Blind Hunter BH-036 + Edge Case Hunter EC-29 — coverage gap. Pick up alongside Def67. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2649-2680`.
status: done 2026-11-23
archived: 2026-11-29
resolution: The release-budget CLI regression checks a manifest without a tag that still supplies a package count, alongside the existing precedence and fallback cases.

### DW-1542: Attestation `status` fallthrough sanitize(None) yields empty string in diagnostic prose: Edge Case Hunter EC-34 — UX clarity only. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1567-1568`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:1567-1568
reason: **CR-12-4-Def83 — Attestation `status` fallthrough sanitize(None) yields empty string in diagnostic prose:** Edge Case Hunter EC-34 — UX clarity only. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1567-1568`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Readiness reports distinguish missing, null, blank and wrong-type attestation statuses. Regression covered by tests/eng/test_release_evidence_v2.py.

### DW-1543: Fallback required-field check uses truthy `not fallback.get(f)`; numeric/empty-string types slip past with different diagnostic later: Edge Case Hunter EC-39 — pick up alongside fallback-record schema validation. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1334-1337`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:1334-1337
reason: **CR-12-4-Def84 — Fallback required-field check uses truthy `not fallback.get(f)`; numeric/empty-string types slip past with different diagnostic later:** Edge Case Hunter EC-39 — pick up alongside fallback-record schema validation. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1334-1337`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Fallback validation requires nonblank strings for all required fields and names the fields with invalid types. Regression covered by tests/eng/test_release_evidence_v2.py.

### DW-1552: `release_budget` crashes on malformed `sealed-manifest.json` because `read_json` raises SystemExit; budget step exits opaquely instead of writing a typed budget-skipped marker: Edge Case Hunter EC-11 — P228 guards `packages` shape but not JSON parse. Pick up alongside P239's broader budget-skip taxonomy. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:2007-2009` + `.github/workflows/release.yml:609-630`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 10)"), 2026-08-27
location: sealed-manifest.json
reason: **CR-12-4-Def93 — `release_budget` crashes on malformed `sealed-manifest.json` because `read_json` raises SystemExit; budget step exits opaquely instead of writing a typed budget-skipped marker:** Edge Case Hunter EC-11 — P228 guards `packages` shape but not JSON parse. Pick up alongside P239's broader budget-skip taxonomy. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:2007-2009` + `.github/workflows/release.yml:609-630`.
status: done 2026-11-23
archived: 2026-11-29
resolution: Malformed manifest JSON returns a budget-specific failure and can emit the typed skipped record through `--diagnostics-output`. The prior summary survives.

### DW-1609: `ExceptionGuard.IsFatal` classifies only the outer exception type, so a process-fatal exception wrapped in `TargetInvocationException`/`AggregateException` is treated as non-fatal and swallowed.

origin: migrated from legacy ledger ("Deferred from: code review of story-11.16 (2026-07-13)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ExceptionGuard.cs:12-16
source_spec: `_bmad-output/implementation-artifacts/11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md`
reason: summary: `ExceptionGuard.IsFatal` classifies only the outer exception type, so a process-fatal exception wrapped in `TargetInvocationException`/`AggregateException` is treated as non-fatal and swallowed. evidence: `ExceptionGuard.IsFatal` (`src/Hexalith.FrontComposer.Shell/Services/ExceptionGuard.cs:12-16`) pattern-matches only the outer type against the four-type fatal set. A fatal one level down — e.g. an `OutOfMemoryException` as the `InnerException` of a `TargetInvocationException` from `type.GetCustomAttribute<...>()` in `Badges/ReflectionActionQueueProjectionCatalog.cs`, or aggregated in an `AggregateException` — returns `false` and is swallowed by the 35 `catch when (!ExceptionGuard.IsFatal(ex))` sites. Deferred: pre-existing — the baseline per-site `ex is not OutOfMemoryException` filters had the identical gap, so Story 11.16 centralizes but does not regress it; academic on .NET 10 where SO/TA/AV are effectively uncatchable. Centralization now makes an `InnerException` unwrap a one-line fix. Evidence: `src/Hexalith.FrontComposer.Shell/Services/ExceptionGuard.cs:12`.
status: done 2026-11-24
archived: 2026-11-29
resolution: Traverse exception causes and aggregate siblings with reference deduplication

### DW-1610: `FatalExceptionGuardGovernanceTests` skips catch clauses with no filter, so AC5's "cannot silently recur" guarantee does not cover a filterless swallow-all that could absorb cancellation.

origin: migrated from legacy ledger ("Deferred from: code review of story-11.16 (2026-07-13)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Architecture/FatalExceptionGuardGovernanceTests.cs:90
source_spec: `_bmad-output/implementation-artifacts/11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md`
reason: summary: `FatalExceptionGuardGovernanceTests` skips catch clauses with no filter, so AC5's "cannot silently recur" guarantee does not cover a filterless swallow-all that could absorb cancellation. evidence: `FatalExceptionGuardGovernanceTests.FindViolations` continues past any unfiltered catch (`if (filter is null) continue;`, `tests/Hexalith.FrontComposer.Shell.Tests/Architecture/FatalExceptionGuardGovernanceTests.cs:90`). A future `catch (Exception) { }` — including one that swallows `OperationCanceledException` — would be neither counted toward the ==35 `IsFatal`-invocation lock nor flagged as an ad-hoc taxonomy, and the synthetic negative only exercises a filtered catch. Deferred: low-priority hardening; existing cancellation/fault-injection tests at the migrated infra owners (`ProjectionSubscriptionServiceTests`/`...FaultTests`, `ReconnectionReconciliationCoordinatorTests`, `ProjectionFallbackPollingDriverTests`, `PendingCommandPollingDriverTests`) substantially mitigate the silent-cancellation-regression risk. Harden by adding a synthetic-negative row for a filterless catch-all. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Architecture/FatalExceptionGuardGovernanceTests.cs:90`.
status: done 2026-11-24
archived: 2026-11-29
resolution: Check broad catch types, rethrow paths, and Razor code blocks against method-scoped legacy counts

### DW-1641: Harden the SourceTools Drift organization guard against namespace nesting and multi-dot filenames (future-proofing).

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-sourcetools-package-split (2026-07-16)"), 2026-08-27
location: Foo.razor.cs
source_spec: `_bmad-output/implementation-artifacts/11-17-sourcetools-package-split.md`
reason: summary: Harden the SourceTools Drift organization guard against namespace nesting and multi-dot filenames (future-proofing). evidence: `GetDirectTopLevelDeclarations` flattens only one namespace level, so a type declared in a second-level block namespace escapes the one-type-per-file count; and `Path.GetFileNameWithoutExtension` does not normalize multi-dot names (`Foo.razor.cs`→`Foo.razor`), contradicting the maintained doc's normalization claim (`tests/Hexalith.FrontComposer.SourceTools.Tests/Architecture/SourceToolsTypeOrganizationGovernanceTests.cs:129-137,120`). Both are unreachable today — all 17 Drift files are flat file-scoped namespaces with single-dot names — so this is guard hardening only, not a current defect.
status: done 2026-11-29
archived: 2026-11-29
resolution: The Drift organization guard counts direct declarations through nested namespaces and recognizes the documented Razor code-behind suffix. Implementation f8046b8a.

### DW-1904: Follow-up review still recommended for 11-24-adopt-the-owner-approved-eventstore-runtime-identity after the damping cap was spent
origin: review-budget-followup
location: n/a
source_spec: `spec-11-24-adopt-the-owner-approved-eventstore-runtime-identity.md`
severity: low
reason: The follow-up-review damping cap (limits.max_followup_reviews = 1) was spent with the story finalized (status: done, verify green) while the review pass still recommended an independent follow-up. The work was committed by bmad-loop run 20260829-002159-feb7; this entry preserves the lingering recommendation for a deliberate later review.
status: done 2026-11-24
archived: 2026-11-29
resolution: No longer relevant. The Story 11.24 runtime-identity evidence this follow-up review would cover was removed by commit 83544c6b.

### DW-1907: The packaged-analyzer test's legacy dotnet helper still drains stdout and stderr sequentially and does not terminate the child on cancellation.
origin: spec-deferred a7b5ab90c27e
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Integration/PackagedAnalyzerConsumerTests.cs:315
source_spec: `spec-analyzer-governance-reliability.md`
severity: medium
reason: `RunDotnetAllowingFailureAsync` in `PackagedAnalyzerConsumerTests.cs` awaits stdout, then stderr, then `WaitForExitAsync` with the caller token. This pre-dates the Debug/Release matrix and can deadlock on a full stderr pipe or leave dotnet running when the test token is cancelled.
status: done 2026-11-24
archived: 2026-11-29
resolution: Drain both child-process pipes concurrently and terminate the active process tree on cancellation.

### DW-1908: The untraited hidden-control negative probe still runs two `--no-incremental` project rebuilds inside the solution-wide Governance lane.
origin: spec-deferred 70cb0d757d1c
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs:AnalyzerPolicy_Story1122HiddenControlNegativeProbes_RemainClean
source_spec: `spec-analyzer-governance-reliability.md`
severity: medium
reason: `AnalyzerPolicy_Story1122HiddenControlNegativeProbes_RemainClean` carries only `Category=Governance`, so `dotnet test Hexalith.FrontComposer.slnx --filter-trait "Category=Governance"` still rebuilds `Shell.Tests.csproj` and `Testing.Tests.csproj` non-incrementally while other solution test modules run. This predates the story and is the same contention class the `GovernanceBuild` trait isolated for the two solution builds; it was not reclassified here.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `AnalyzerPolicy_Story1122HiddenControlNegativeProbes_RemainClean` carries `Category=GovernanceBuild`, so the solution-wide Governance lane no longer runs its rebuilds.

### DW-1925: The browserless Playwright guards share `playwright-report/` and `test-results/` with the hosted `test:a11y` run, so a browserless failure leaves artifacts that the `if: always()` accessibility-artifa
origin: spec-deferred 7fe230957182
location: .github/workflows/quality.yml (accessibility-visual browserless steps)
source_spec: `spec-settings-persistence-ci.md`
severity: low
reason: `tests/e2e/playwright.config.ts` defaults `OUTPUT_DIR`/`HTML_REPORT_DIR`/`JUNIT_PATH` to the same paths for every run, and no browserless step in `accessibility-visual` overrides `FC_E2E_OUTPUT_DIR`/`FC_E2E_HTML_REPORT_DIR`/`FC_E2E_JUNIT_PATH`. Pre-existing: the `Run FC-NIP contract guards (browserless)` step has had this property since it landed; the settings guard follows the same established convention rather than introducing it.
status: done 2026-11-24
archived: 2026-11-29
resolution: Write the two browserless guards to scoped output directories within the CI upload trees.

### DW-1926: Three of the four `SettingsPage` storage-key mirror paths are still typechecked but never executed in CI.
origin: spec-deferred 748750670f4e
location: tests/e2e/page-objects/settings.page.ts:126-158
source_spec: `spec-settings-persistence-ci.md`
severity: low
reason: `tenantSegment`, the non-email branch of `userSegment`, and the `!'()*` re-encoding in `escapeDataString` mirror `FrontComposerStorageKey` with no executing CI lane, while the corresponding .NET paths are covered by `StorageKeysTests`. This bundle's intent scoped the fix to the single existing Unicode regression, so closing the remaining three is separate work.
status: done 2026-11-24
archived: 2026-11-29
resolution: Pin .NET tenant normalization, non-email user casing, and RFC 3986 escaping in the browserless lane.

### DW-1927: The seven browser-driven tests in `settings-persistence.spec.ts` -- the AC1 keyboard entry point and the AC2 persist-across-reload claims -- are executed by no CI lane at all.
origin: spec-deferred 5ffebe87c27f
location: tests/e2e/specs/settings-persistence.spec.ts:34-213
source_spec: `spec-settings-persistence-ci.md`
severity: low
reason: `test:a11y` resolves to `playwright test specs/specimen-accessibility.spec.ts --project=chromium`, and no other workflow step names this spec, so after this bundle the only executed test in the file is the pure storage-key helper. The file's own header presents AC1/AC2 as the gaps it exists to close. Pre-existing: no lane ever ran them; this bundle's intent scoped execution to the single Unicode regression and its Block If clause forbids starting the Counter web host.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `browser-regressions-linux` runs every `settings-persistence.spec.ts` test on all three engines, and the file has no skip markers.

### DW-1936: AssignLiteralsOrFail can miss runtime sequence increments that exist only in a disabled conditional branch.
origin: spec-deferred 07cc8345127a
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:182
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: AssignLiterals deliberately returns conditional documents unchanged, but FindRuntimeSequenceArgument parses only with DEBUG defined; a counter solely in an inactive #else or non-DEBUG branch remains DisabledTextTrivia. This predates the comment-trivia correction.
status: done 2026-11-24
archived: 2026-11-29
resolution: Validate render-tree sequences across reachable conditional branches before emission.

### DW-1940: Literal-sequence test helpers use a weaker postfix-increment regex than the production Roslyn check.
origin: spec-deferred 9738acb88aa5
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/RenderTreeSequenceRewriterTests.cs:505
source_spec: `spec-source-generator-boundary-hardening.md`
severity: low
reason: ShouldUseLiteralRenderTreeSequences and the packaged-consumer gate do not recognize prefix increments, decrements, arithmetic, method calls, or comment-separated expressions. Production AssignLiteralsOrFail still catches the increment/decrement forms addressed here; the duplicate test regex predates this bundle.
status: done 2026-11-24
archived: 2026-11-29
resolution: Inspect packaged generated calls for runtime sequences using the shared Roslyn check.

### DW-1941: The broader increment/decrement prefilter may add a second Roslyn parse for generated documents with ordinary loop increments.
origin: spec-deferred 42bfb7e0da3e
location: src/Hexalith.FrontComposer.SourceTools/Emitters/RenderTreeSequenceRewriter.cs:182
source_spec: `spec-source-generator-boundary-hardening.md`
reason: Rewritten output can retain unrelated i++ loops, which now pass the cheap text gate even without a surviving sequence counter. A representative generator/IDE benchmark is needed to establish whether the extra parse has material latency.
status: done 2026-11-29
archived: 2026-11-29
resolution: Unchanged sequence rewrites reuse the parsed DEBUG tree, preserving full validation for edits and reachable conditional configurations. The production raw-emitter benchmark measured 13.266 ms for rewrite and final verification, and the existing IDE/generator budgets passed. Implementation af68295e.

### DW-1945: Concurrent metadata hardening does not cover every compiler-unreferenceable property type.
origin: spec-deferred f048578199c5
location: tests/Hexalith.FrontComposer.SourceTools.Tests/MetadataAssignmentFixture.cs:13
source_spec: `spec-source-generator-boundary-hardening.md`
severity: medium
reason: The separately landed metadata fixture covers invalid identifiers/namespaces and non-SZ arrays, but not inaccessible referenced types or unresolved/error types. That work is outside this bundle and was already committed independently during the run.
status: done 2026-11-24
archived: 2026-11-29
resolution: Keep inaccessible and unresolved metadata types out of typed generated assignments.

### DW-1954: Canonical fingerprint golden coverage does not independently pin the public schema test-vector identifier.
origin: spec-deferred bd5939f7f5f0
location: src/Hexalith.FrontComposer.Contracts/Schema/SchemaFingerprintContracts.cs:364-387
source_spec: `spec-canonical-fingerprint-vector-coverage.md`
severity: medium
reason: SchemaFingerprint.TestVectorId defaults to SchemaFingerprintAlgorithm.TestVectorIdV1, and the reviewed tests do not assert the literal hfc-schema-v1 identity. A change to that shared constant could propagate without failing these vectors. This predates DW-695 and is separate from collection and EnumValues ordering.
status: done 2026-11-24
archived: 2026-11-29
resolution: Pin the literal identifier in the runtime canonical fingerprint.

### DW-1955: Six dependency gitlinks moved off the sealed active tuple between the Story 11.25 baseline and HEAD
origin: code review of spec-11-25-current-eventstore-release-identity-and-evidence.md (2026-09-14), chunk 1 of 5
location: references/Hexalith.EventStore
source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
severity: high
reason: summary: Six dependency gitlinks moved off the sealed active tuple inside the reviewed range, against the frozen Never "Change a gitlink". evidence: over `1b3608c9..HEAD`, `references/Hexalith.EventStore` moved `059f6a89… → 555c9047…` and `references/Hexalith.Builds` `a32cb422… → aee01323…` (commits `a9d844d4`, `ca0a5643`), with Commons, Memories, Parties, and Tenants also advanced, while `frontcomposer-eventstore-approved-runtime-identity-v2.json` still seals `activeTuple` `059f6a89… / 3.103.0 / a32cb422…` and `frontComposerRevision: 1b3608c9`. The spec's Verification block asserts "No gitlink … changed" and separately calls current `main` "a future dependency advance"; both cannot hold. Deferred from chunk 1 because the change is outside the two reviewed files.
status: done 2026-11-24
archived: 2026-11-29
resolution: No longer relevant. Commit 83544c6b removed the committed runtime-identity seal (`frontcomposer-eventstore-approved-runtime-identity-v2.json`) and its verification machinery, so no sealed active tuple remains to drift.

### DW-1956: Orphan-package-directory check may reject a real NuGet cache's internal entries
origin: code review of spec-11-25-current-eventstore-release-identity-and-evidence.md (2026-09-14), chunk 1 of 5
location: eng/eventstore_runtime_evidence.py:3196
source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
severity: unverified (medium if confirmed)
reason: summary: `actual_version_directories` is compared against `declared_directories` with no skip for NuGet-internal entries, so a legitimate restore could be reported as containing orphan package directories. evidence: `eng/eventstore_runtime_evidence.py:3196-3212` enumerates the package root and treats every unexpected directory as an orphan; CI creates a fresh empty root via `mktemp -d` and exports it as `NUGET_PACKAGES`, but NuGet may still create internal entries such as `.tools` alongside the package directories. Not reproduced in this pass. Settled by running a real restore into a fresh `NUGET_PACKAGES` root and listing its top-level entries.
status: done 2026-11-24
archived: 2026-11-29
resolution: No longer relevant. `eng/eventstore_runtime_evidence.py` and its orphan-package-directory check were removed with the committed evidence machinery.

### DW-1957: quality.yml deletes the stale provider-verification.json but not the stale apphost-smoke.json
origin: code review of spec-11-25-current-eventstore-release-identity-and-evidence.md (2026-09-14), chunk 1 of 5
location: .github/workflows/quality.yml:197
source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
severity: low
reason: summary: The Gate 2c provider step removes the previous `provider-verification.json` before the run so the current invocation must replace it, but no step removes the previous `apphost-smoke.json` before the AppHost smoke capture. evidence: `.github/workflows/quality.yml:197` runs `rm -f …/pact-provider-reconciliation/provider-verification.json`; the `Gate 2c: Authenticated AppHost smoke` step has no equivalent. Whether this matters depends on whether `eng/pact_provider_apphost_smoke.py` unconditionally overwrites its artifact, which is owned by the AppHost-smoke and CI review chunks.
status: done 2026-11-24
archived: 2026-11-29
resolution: No longer relevant. `quality.yml` no longer has an AppHost smoke capture or `apphost-smoke.json` artifact.

### DW-1959: The Story 11.7 route-contract acceptance proof runs in no automated lane
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/package.json:27
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: `test:route-contract` is invoked by no workflow, so the generated-command route contract Story 11.27 just repaired has no automated detector. evidence: grepping `.github/workflows/*.yml` for `npm run test:` returns exactly four invocations - `test:fc-nip` (quality.yml:698), `test:settings-persistence-storage-key` (:706), `test:a11y` (:714) and `test:epic-9-evidence` (:806); a grep for `route-contract` across `.github`, `eng`, `scripts`, `tests/e2e/scripts` and `docs` returns zero hits. CI's `npm run typecheck` (quality.yml:688) compiles the spec but never runs it. Delete or misgenerate the `/commands/Counter/ConfigureCounterCommand` route and every CI job stays green - `route-contract.spec.ts` is the only proof that pins the URL, generated route heading, navigation focus, and `.fc-command-form[aria-label="Configure Counter command form"]` element. Pre-existing: Story 11.7 left this lane ungated and Story 11.27 neither introduced nor worsened it. Settle this in Story 11.30 by adding the proof to a non-specimen host lane, or first fixing DW-1966 and then enabling it in the accessibility job. Do not add the current proof directly to that job while it sets `Hexalith__FrontComposer__Specimens__Enabled=true`: the resulting `/counter` request fails with the lifecycle-registration defect recorded in DW-1966. A Test-environment lane would catch route-contract regressions but would not reproduce the original Development-only banner collision because `AppTitle` falls back to `Hexalith FrontComposer`. quality.yml is not pinned by `evaluator_authorizations`, so editing it does not de-authorize the release chain. Natural owner: Story 11.30 (Testing and MCP Boundary Hardening).
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. The `browser-regressions-linux` job runs `npx playwright test --project=<engine>` over every spec, which includes `route-contract.spec.ts` on Chromium, Firefox and WebKit.

### DW-1960: The route-contract projection leg re-asserts the same DOM node and proves nothing projection-specific
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/specs/route-contract.spec.ts:28
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: `/counter` and `/counter/counter-projection` are served by one component, so re-asserting the module heading after the flyout click observes the same element and cannot witness projection rendering. evidence: `samples/Counter/Counter.Web/Components/Pages/CounterPage.razor:1-2` declares both `@page "/counter"` and `@page "/counter/counter-projection"` over a single `<h1>Counter</h1>` with no route-dependent branch; Blazor reuses the component instance when `RouteData.PageType` is unchanged, so `route-contract.spec.ts:28` re-checks the same DOM node as `:19`. It still catches the route disappearing (the router would render NotFound and the heading would vanish), so this is a proof-strength gap rather than a broken assertion. `sidebar-responsive.spec.ts:161,182` is the only other spec navigating to that URL and it asserts URL and nav-item state only; no spec asserts projection content there. Not actionable inside a locator-only story: the sample has no projection-specific content to assert, so settling this needs new sample markup or a projection-only test marker. Related: `exact: true` now couples this leg to a heading named literally `Counter`, so a future `Counter Projection` heading would fail the route test.
status: done 2026-11-24
archived: 2026-11-29
resolution: Assert projection selection and content inside the live Counter projection panel.

### DW-1961: The route-contract tenant assertion is a tautology and the fixture establishes no tenant in the app
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/specs/route-contract.spec.ts:13
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: `expect(tenant.tenantId).toBeTruthy()` can never fail, and the fixture behind it never touches the browser or the host. evidence: `tests/e2e/fixtures/tenant.fixture.ts:14-15` returns `process.env.DEFAULT_TENANT_ID ?? 'counter-demo'` and `process.env.DEFAULT_USER_ID ?? 'demo-user'` and hands them to the test process; it issues no navigation, no storage seeding and no host call. Pre-existing and unchanged by Story 11.27. The story's Review Triage Log correctly dispositions the "tenant context is not established" item as out of scope, but its stated rationale - "the unchanged fixture still supplies and asserts its tenant identity" - is not accurate and should not be reused as precedent. Settled by either establishing real tenant/session context in the fixture (a session-contract change well beyond a locator story) or by replacing the tautological assertion with an assertion about applied tenant state in the page.
status: done 2026-11-24
archived: 2026-11-29
resolution: Keep the Counter route suite focused on browser navigation and focus behavior.

### DW-1962: Fourteen e2e assertions keep the page-wide `Counter` heading locator that Story 11.27 replaced
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/specs/form-abandonment-guard.spec.ts:29
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: Fourteen inline e2e assertions still use the page-wide `getByRole('heading', { name: 'Counter' })` pattern after Story 11.27 centralized its route-contract proof on `CounterPage.heading`. evidence: `form-abandonment-guard.spec.ts:29,43,81,89`, `command-form-generation.spec.ts:83,139,178`, `lifecycle.spec.ts:14`, `command-lifecycle-budgets.spec.ts:75`, `one-at-a-time-execution-policy.spec.ts:77`, `retry-and-degraded-state-handling.spec.ts:86`, `level-3-field-slot-overrides.spec.ts:72`, `level-4-full-view-overrides.spec.ts:74`, `override-accessibility-safety-diagnostics.spec.ts:45`. The shared page object and Story 11.27 route-contract spec now use the same `main`-scoped exact level-one locator. These remaining sites are consistency debt rather than live breakage because `FrontComposerShell` overrides only its own banner rendering to `TextTag.Span`; the public `Typography.AppTitle` token correctly remains mapped to `TextTag.H1`. No lint rule or guard scans locator shapes anywhere under `tests/e2e/scripts`, `eng` or `scripts`, so nothing flags non-adoption. Settled by repointing the 14 sites at `CounterPage.heading`. Owner: Story 11.30 (Testing and MCP Boundary Hardening).
status: done 2026-11-24
archived: 2026-11-29
resolution: The remaining page-wide and non-exact Counter heading checks now use `CounterPage.heading`, and `smoke.spec.ts` asserts a single level-one heading on `/counter`.

### DW-1963: The visual-baseline governance gate is vacuous on push events
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/scripts/validate-visual-baseline-governance.mjs:6
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: On a `push` event `GITHUB_BASE_REF` is unset, so the validator falls back to `git diff --name-only HEAD` plus untracked files, which on a clean CI checkout is empty and the gate exits 0 with "No committed visual baseline changes detected." evidence: `validate-visual-baseline-governance.mjs:6-27` branches on `process.env.GITHUB_BASE_REF`; only the `pull_request` branch fetches a base ref and diffs `FETCH_HEAD...HEAD`. `.github/workflows/quality.yml:20-24` triggers on both `push: branches: [main]` and `pull_request: branches: [main]`, and the `accessibility-visual` job runs `npm run validate:visual-governance` unconditionally (`if: always()`). For any commit pushed directly to `main` - the established practice in this repository - regenerated baselines ship with no rationale requirement enforced. Pre-existing: the file is unchanged by Story 11.27, which neither introduced nor worsened it, but Story 11.27 is exactly the change the gate was supposed to govern. Settled by falling back to `git diff --name-only HEAD~1...HEAD` (or `${{ github.event.before }}...HEAD`) when `GITHUB_BASE_REF` is unset. Natural owner: Story 11.30 (Testing and MCP Boundary Hardening).
status: done 2026-11-24
archived: 2026-11-29
resolution: Check committed visual snapshots and rationale over the full GitHub push range.

### DW-1964: The regenerated Linux visual baselines are compared by no CI job while the enforced Windows matrix stays stale
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/e2e/specs/specimen-accessibility.spec.ts:14
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: Story 11.27 cites "six visual baselines" as one of three pins on the banner retag, but the only job that compares them runs on Windows against untouched `*-chromium-win32.png` files with a 76,000-pixel tolerance, so the regenerated Linux baselines gate nothing in CI. evidence: `npm run test:a11y` is invoked by exactly one job, `accessibility-visual`, which is `runs-on: windows-latest` (`.github/workflows/quality.yml:637-638`, step at :714). `specimen-accessibility.spec.ts:434` applies `maxDiffPixels: windowsVisualBaselineMaxDiffPixels` (`= 76_000`, line 14) only when `process.platform === 'win32'`; its inline comment states "Linux baselines are regenerated locally. Windows baselines come from CI artifacts". The story regenerated all six `*-chromium-linux.png` and left all six `*-chromium-win32.png` untouched. Empirically confirmed: the `accessibility-visual` job succeeded on `0122c53a` (run 35118098590) despite the recorded 13,009-pixel structural change, i.e. the tolerance absorbed the very delta the baselines were meant to pin. Consequence: banner typography and route-heading focus treatment can drift with CI green, and the win32 matrix now silently disagrees with shipped markup. Not actionable from a Linux workstation - refreshing the authoritative Windows artifacts requires the Windows lane. Settled by regenerating the six `*-chromium-win32.png` baselines from a CI artifact and re-calibrating `windowsVisualBaselineMaxDiffPixels` below the structural delta it must not hide. Related: the story separately rejected this as "negligible" on rasterization-tolerance grounds; that severity call is independent of the verification gap recorded here. Natural owner: Story 11.30 (Testing and MCP Boundary Hardening).
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved for the reported gap. `browser-regressions-linux` now compares the Linux visual baselines; `accessibility-visual` still compares the Windows baselines with its documented tolerance.

### DW-1965: Gate 2b is red on a pre-existing EventStore runtime-identity assertion unrelated to Story 11.27
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:3944
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: high
reason: summary: `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` asserts `eng/pact_provider_apphost_smoke.py` contains `ReferencePath`, but that string was removed from the script before Story 11.27 branched, so the Quality workflow is red independently of this story. evidence: `CiGovernanceTests.cs:3944` reads the script and calls `appHostSmokeSource.ShouldContain("ReferencePath")`; `grep -c ReferencePath eng/pact_provider_apphost_smoke.py` returns `0`. `git log -S "ReferencePath" -- eng/pact_provider_apphost_smoke.py` shows the string was introduced at `12523054` and removed at `a2592f3a`, and `git merge-base --is-ancestor a2592f3a aba29291` confirms the removal predates Story 11.27's baseline. The same "Gate 2b: Infrastructure governance and telemetry contracts" step failed on the pre-story run at `9843841b` (run 35003168322). Consequence: `build-and-test` cannot go green on Story 11.27's HEAD even after this story's own governance drift is resealed, so Story 11.27 must not be accepted on a green-CI basis. Settled by either restoring the `ReferencePath` capture in `eng/pact_provider_apphost_smoke.py` or updating the governance assertion to the current evidence contract - a decision owned by the EventStore runtime-evidence lane, not by a locator story.
status: done 2026-11-24
archived: 2026-11-29
resolution: No longer relevant. Commits c1803435 and 83544c6b removed both `eng/pact_provider_apphost_smoke.py` and the `EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` assertion.

### DW-1966: The specimen-enabled Counter host crashes on `/counter`
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: samples/Counter/Counter.Web/Program.cs
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: The specimen-enabled Counter host crashes on `/counter` because the base command lifecycle feature is not registered. evidence: Both Test and Development launches with `Hexalith:FrontComposer:Specimens:Enabled=true` returned HTTP 500 for `/counter`; the host log records `InvalidOperationException` resolving `IFeature<CreateCounterCommandLifecycleState>` while activating `State<CreateCounterCommandLifecycleState>`. This is a pre-existing specimen-registration defect outside the generated-route locator fix and blocks adding the route-contract proof directly to the current specimen-enabled accessibility job.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved by commit 932e5485. Specimen mode now scans `CreateCounterCommandLifecycleFeature` and the other Counter lifecycle features, and every specimen-enabled browser job loads `/counter`.

### DW-1967: The type specimen nests a `main` landmark inside the shell's page-level `main`
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-16)
location: samples/Counter/Counter.Specimens/FrontComposerTypeSpecimen.razor:13
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: The type specimen emits a nested `main` landmark inside the shell's page-level `main` landmark. evidence: `FrontComposerShell.razor` owns the page-level `role="main"`, while `samples/Counter/Counter.Specimens/FrontComposerTypeSpecimen.razor:13` renders another `<main>` as its route root. The specimen's scoped axe check starts at the inner landmark, so it does not detect the page-level duplication; a full-page accessibility scan or removal of the inner landmark would expose and settle the defect.
status: done 2026-11-24
archived: 2026-11-29
resolution: Keep the shell’s single main landmark and give the type specimen a named region.

### DW-1977: Restore Escape-key closure for the Inline Fluent popover and add live browser coverage
origin: code review of spec-update-latest-submodules-and-package-versions.md (2026-09-18)
location: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/run-story-2-2-e2e.cjs
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-submodules-and-package-versions.md`
severity: medium
reason: summary: Escape does not cross the FluentPopover web-component boundary to the Blazor handler. evidence: Historical Story 2.2 evidence demonstrates the pre-existing product event-propagation defect; the dependency-update gate preserves keyboard-accessible Cancel behavior but does not exercise Escape closure.
status: done 2026-11-24
archived: 2026-11-29
resolution: Add live Chromium coverage for Escape closure and return-to-trigger focus.

### DW-1978: Resolve shell-chrome nested-interactive Axe findings with owned full-shell coverage
origin: code review of spec-update-latest-submodules-and-package-versions.md (2026-09-18)
location: src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerShell.razor
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-submodules-and-package-versions.md`
severity: medium
reason: summary: Full-page scanning exposes shell-level nested-interactive findings outside the Story 2.2 command surfaces. evidence: The repaired dependency gate asserts and scans its exact declared surfaces, while shell header/navigation remediation needs a dedicated UI accessibility change.
status: done 2026-11-24
archived: 2026-11-29
resolution: Cover the desktop module flyout and mobile navigation drawer with full-page Axe scans.

### DW-1968: Run the generated-command route and focus proof in a compatible automated CI lane
origin: Blind Hunter review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-17)
location: tests/e2e/package.json:27
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: The final Blind Hunter review confirmed `test:route-contract` remains absent from every workflow, so generated heading, focus, URL, and form regressions can pass CI. evidence: Story 11.30 must add a non-specimen lane or first resolve DW-1966 before reusing the current specimen-enabled accessibility job.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved with DW-1959. `route-contract.spec.ts` runs in the specimen-enabled `browser-regressions-linux` job, which became possible once DW-1966 was fixed.

### DW-1969: Reconcile the historical locator-only implementation note with later route-generation patches
origin: Blind Hunter review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-17)
location: _bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: The initial implementation note says route generation and application markup did not change, while the later owner-approved completion patches intentionally add generated `FcPageHeader` markup. evidence: The review workflow routes fixes to the spec under review to deferred work.
status: done 2026-11-24
archived: 2026-11-29
resolution: The Story 11.27 note now scopes "no markup or route generation changed" to the initial locator pass and records the later generated-output, label and dependency changes.

### DW-1971: No visual snapshot covers a generated command route after the header/stack change
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18)
location: tests/e2e/specs/specimen-accessibility.spec.ts
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: Generated full-page command routes now emit `FcPageHeader` plus a 24 px `FluentStack`, but the only regenerated images in this range are the six type-specimen Linux files, which do not show `/commands/...` chrome. evidence: the unified diff updates `frontcomposer-type-*-chromium-linux.png` only; `S6`/`A11Y FullPage route` take screenshots into `artifacts/story-2-2-live` without a governed baseline compare. Settled by an owned command-route visual matrix or an explicit decision that Story 2.2 PNG evidence is enough. Natural owner: Story 11.30.
status: done 2026-11-24
archived: 2026-11-29
resolution: Compare the generated Configure Counter route in the three-engine Linux lane.

### DW-1972: accessibility-visual may exceed its unchanged 25-minute timeout after the live Story 2.2 suite was added
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18)
location: .github/workflows/quality.yml:639
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: Unverified. The job still has `timeout-minutes: 25` while this range adds a third `npm ci`, a second `playwright install --with-deps chromium`, `test:runner`, and a live `dotnet run` plus 13-scenario browser suite after `test:a11y`. evidence: `quality.yml:637-732`; timeout was not raised in the diff. A job cancellation would skip the live gate and can skip artifact upload. Settled by a Quality `accessibility-visual` duration on HEAD `c8beb9d9`, then raise the timeout or split `story2.2:e2e` into its own job.
status: done 2026-11-24
archived: 2026-11-29
resolution: Already resolved. `accessibility-visual` now has `timeout-minutes: 45`; its successful Quality runs on 2026-11-23 took 13.7 to 23.5 minutes.

### DW-1973: Unskipped S7 never submits, so post-submit ReturnPath navigation stays unproven
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18)
location: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/run-story-2-2-e2e.cjs:267
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: S7 was unskipped as ReturnPath-safe coverage but only asserts first-paint breadcrumb `href` `/` on an evil `returnPath` query. evidence: `run-story-2-2-e2e.cjs:267-280` never submits the generated form or waits for post-submit navigation, which was the original D32 gap behind the skip. Pre-existing product/harness work, not introduced by the locator fix. Settled by a submit-and-navigate assertion once ReturnPath behavior is stable under headless Playwright. Natural owner: leftover Story 2.2 D32 / testing hardening.
status: done 2026-11-24
archived: 2026-11-29
resolution: Submit the generated form and verify confirmation-driven local and fallback navigation.

### DW-1974: Live Story 2.2 scenarios fail closed on any console error or pageerror
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18)
location: tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/run-story-2-2-e2e.cjs:142
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: medium
reason: summary: Unverified. `runScenario` records `console` `error` and `pageerror` into `runtimeFailures` and marks the scenario `fail` with no allowlist. evidence: `run-story-2-2-e2e.cjs:142-195`. Fluent/Blazor Development-host noise could fail the new blocking quality step; that emission is not shown on this HEAD. Settled by one live `npm run story2.2:e2e` run's `consoleMatches` on `c8beb9d9`. If the host is quiet, reject; if not, add a narrow allowlist or fix the host.
status: done 2026-11-24
archived: 2026-11-29
resolution: Rejected under its settlement rule. The zero-tolerance `Run legacy Story 2.2 live browser gate` step passed in successful Quality runs such as 45229599959, so the host emits no console errors there.
### DW-1980: Generated command FcPageHeader does not name the shell main landmark
origin: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18, chunk 1)
location: src/Hexalith.FrontComposer.SourceTools/Emitters/CommandPageEmitter.cs:105
source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
severity: low
reason: summary: Generated full-page command routes now emit `FcPageHeader` without `HeadingId` and without `FcContentLabel`, so `#fc-main-content` keeps the implicit "main" name. evidence: `CommandPageEmitter.cs:105-109` sets `PageTitle`, `Heading`, and `HeadingTabIndex=-1` only; `FcPageHeader` docs require `HeadingId` plus `ContentLabelledBy`/`FcContentLabel` to name the landmark. Pre-existing unnamed-main default; AC2 requires one route heading, not an ID-contract. Settled by emitting a stable heading id and `FcContentLabel`, or by an explicit decision that generated command routes keep the implicit landmark name. Natural owner: a11y follow-up / Story 11.30.
status: done 2026-11-24
archived: 2026-11-29
resolution: Generated command pages now give the route heading a stable id and name `#fc-main-content` from it through `FcContentLabel`.

### DW-1982: Reject duplicate exact table headings before parsing FC-NIP semantic tables.
origin: spec-deferred d91cda565d3d
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/FcNipCommandTargetIdentityContractTests.cs:209; tests/e2e/specs/fc-nip-command-target-identity-contract.spec.ts:243
source_spec: `spec-11-28-fc-nip-semantic-fixture-alignment.md`
severity: medium
reason: Both shared-manifest consumers locate only the first exact heading and validate that table. A later conflicting duplicate heading would be ignored, allowing documentation contradiction to escape the governance guard. This behavior predates Story 11.28 and is not caused by its fixture alignment.
status: done 2026-11-24
archived: 2026-11-29
resolution: Reject ambiguous FC-NIP semantic table headings in both contract readers.

### DW-1983: `IProjectionFallbackRefreshScheduler` has no XML documentation on any member
origin: code review of spec-11-29-fallback-refresh-and-view-registration-correctness.md (2026-09-20, chunk 2)
location: src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/IProjectionFallbackRefreshScheduler.cs:1-16
source_spec: `_bmad-output/implementation-artifacts/spec-11-29-fallback-refresh-and-view-registration-correctness.md`
severity: medium
reason: The interface has only a type-level summary; none of its four members (including `RegisterLane`, which now throws `InvalidOperationException` on a conflicting registration) carry XML documentation. Pre-existing gap predating Story 11.29 — the file is unchanged by this diff. Settled by documenting all four members, including the new `RegisterLane` exception contract.
status: done 2026-11-24
archived: 2026-11-29
resolution: Document every scheduler member and its validation behavior.

