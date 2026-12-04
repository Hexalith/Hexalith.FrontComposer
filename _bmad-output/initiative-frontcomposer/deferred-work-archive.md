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

### DW-1239: Cross-field exact-role + role-agnostic coexistence not exercised by tests [`ProjectionSlotRegistryTests.cs`] — covered indirectly by `Resolve_DifferentField_ReturnsNull`. Reconciliation: Row: DW-0508; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistryTests.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistryTests.cs
reason: GB-D11 — Cross-field exact-role + role-agnostic coexistence not exercised by tests [`ProjectionSlotRegistryTests.cs`] — covered indirectly by `Resolve_DifferentField_ReturnsNull`. Reconciliation: Row: DW-0508; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistryTests.cs.
status: done 2026-11-29
archived: 2026-12-03
resolution: The registry test proves independent exact-role and role-agnostic resolution across two fields and descriptor sources. Implementation e6677bc31d0c70d3d57b3d42cbf8edba12f465c5.

### DW-1258: Test does not assert which validation gate rejects `OpenGenericSlot<>` [`ProjectionSlotRegistryTests.cs:67-73`] — refactor risk only; current test passes whether the open-generic check or the closed-generic context-type check rejects it. Reconciliation: Row: DW-0527; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistryTests.cs:67-73.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistryTests.cs:67-73
reason: GB-D30 — Test does not assert which validation gate rejects `OpenGenericSlot<>` [`ProjectionSlotRegistryTests.cs:67-73`] — refactor risk only; current test passes whether the open-generic check or the closed-generic context-type check rejects it. Reconciliation: Row: DW-0527; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistryTests.cs:67-73.
status: done 2026-11-29
archived: 2026-12-03
resolution: The registry test checks the structured HFC1039 reason for both open generic component forms and verifies fallback. Implementation eb76b6d36188887300625b24641da23235e46f15.

### DW-1269: `markup.ShouldNotContain("fluent-data-grid")` and `>Last changed<` text-anchored assertions are FluentUI-version brittle [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:174,259`] — defer to Story 10-2 visual specimen coverage which establishes a stable rendering harness. Reconciliation: Row: DW-0538; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:174,259.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: markup.Sh
reason: GC-D6 — `markup.ShouldNotContain("fluent-data-grid")` and `>Last changed<` text-anchored assertions are FluentUI-version brittle [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:174,259`] — defer to Story 10-2 visual specimen coverage which establishes a stable rendering harness. Reconciliation: Row: DW-0538; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:174,259.
status: done 2026-11-29
archived: 2026-12-03
resolution: Counter override tests use typed grid queries and semantic header labels while checking the seeded fallback row. Implementation d91ce1625630332d0c939237e16f73016536a360.

### DW-1270: `CounterCardLayoutTemplate.Context?.DefaultBody` null-conditional masks contract violations when `Context` is null [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:31`] — `[Parameter, EditorRequired]` should prevent null Context. Defensive `?.` matches Story 6-2 template pattern. Revisit alongside Story 6-6 runtime diagnostic policy. Reconciliation: Row: DW-0539; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:31.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:31
reason: GC-D7 — `CounterCardLayoutTemplate.Context?.DefaultBody` null-conditional masks contract violations when `Context` is null [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:31`] — `[Parameter, EditorRequired]` should prevent null Context. Defensive `?.` matches Story 6-2 template pattern. Revisit alongside Story 6-6 runtime diagnostic policy. Reconciliation: Row: DW-0539; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:31.
status: done 2026-11-29
archived: 2026-12-03
resolution: The Counter card template reports absent required context and renders the default body for a valid empty projection. Implementation 0bc5c4d91cfa09f54f2b56e5e34b61ad357fba06.

### DW-1271: `<FluentCard role="article">` lacks `aria-labelledby` [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:14`] — sample a11y polish; out of Story 6-3 contract scope; defer to Story 10-2 visual/a11y specimen pass. Reconciliation: Row: DW-0540; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:14.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:14
reason: GC-D8 — `<FluentCard role="article">` lacks `aria-labelledby` [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:14`] — sample a11y polish; out of Story 6-3 contract scope; defer to Story 10-2 visual/a11y specimen pass. Reconciliation: Row: DW-0540; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:14.
status: done 2026-11-29
archived: 2026-12-03
resolution: Counter articles take their accessible names from their own visible identifiers and use an explicit name when an identifier is blank. Implementation 3c910de2f5d8856a037700eaccd00743d194512f.

### DW-1272: Cross-projection slot-isolation negative test (slot for CounterProjection should not bleed into StatusProjection) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — isolation enforced by `RegistryKey.ProjectionType` reference equality; negative test would be combinatorial bloat. Reconciliation: Row: DW-0541; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs
reason: GC-D9 — Cross-projection slot-isolation negative test (slot for CounterProjection should not bleed into StatusProjection) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — isolation enforced by `RegistryKey.ProjectionType` reference equality; negative test would be combinatorial bloat. Reconciliation: Row: DW-0541; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.
status: done 2026-11-29
archived: 2026-12-03
resolution: A generated sibling fixture with the same bounded context, field and role verifies the Counter slot is isolated by projection type. Implementation b4d06e4a4e0f89dc0df17c908148e378f1ec1f65.

### DW-1273: Inline `Style="..."` on `FluentStack`/`FluentCard` violates strict CSP `style-src 'self'` [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:7,11,14`] — sample CSP discipline polish; not a Story 6-3 spec violation. Reconciliation: Row: DW-0542; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:7,11,14.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:7
reason: GC-D10 — Inline `Style="..."` on `FluentStack`/`FluentCard` violates strict CSP `style-src 'self'` [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:7,11,14`] — sample CSP discipline polish; not a Story 6-3 spec violation. Reconciliation: Row: DW-0542; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor:7,11,14.
status: done 2026-11-29
archived: 2026-12-03
resolution: Scoped Counter card styles preserve the layout without inline layout styles, verified through the Chromium fixture. Implementation 70d07ebc18669dbc6f6473cac45f637de66f0361.

### DW-1276: Throwing-slot scenario not exercised at Counter sample level (AC11) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — defer to Story 6-6; minimal isolation owned by Group B Dismissed item #1 (Blazor outer error boundary). Reconciliation: Row: DW-0545; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs
reason: GC-D13 — Throwing-slot scenario not exercised at Counter sample level (AC11) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — defer to Story 6-6; minimal isolation owned by Group B Dismissed item #1 (Blazor outer error boundary). Reconciliation: Row: DW-0545; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.
status: done 2026-11-29
archived: 2026-12-03
resolution: Exercise a throwing typed slot in the generated Counter view and verify HFC2115 plus recovery of the count and adjacent cells. Implementation d65245d3a6fbceedb346f108a26013118eba28f9.

### DW-1282: `ProjectionTemplateAssemblySource` does not defensive-copy adopter-supplied descriptors (parallel to GB-P7 `ProjectionSlotDescriptorSource`) [`src/Hexalith.FrontComposer.Shell/Services/ProjectionTemplates/ProjectionTemplateAssemblySource.cs:24-27`] — Story 6-2 follow-up; symmetric concern to GB-P7. Reconciliation: Row: DW-0551; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionTemplates/ProjectionTemplateAssemblySource.cs:24-27.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ProjectionTemplates/ProjectionTemplateAssemblySource.cs:24-27
reason: GC-D19 — `ProjectionTemplateAssemblySource` does not defensive-copy adopter-supplied descriptors (parallel to GB-P7 `ProjectionSlotDescriptorSource`) [`src/Hexalith.FrontComposer.Shell/Services/ProjectionTemplates/ProjectionTemplateAssemblySource.cs:24-27`] — Story 6-2 follow-up; symmetric concern to GB-P7. Reconciliation: Row: DW-0551; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionTemplates/ProjectionTemplateAssemblySource.cs:24-27.
status: done 2026-11-29
archived: 2026-12-03
resolution: Snapshot template descriptors in registration order and expose a read-only collection. Implementation 1bb1cd3785096106a04876c48308b96a8873ea96.

### DW-1285: `var(--neutral-foreground-hint)` Fluent design token may not exist in all FluentUI versions [`samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor.css:12`] — design-token stability is FluentUI Blazor scope, not Story 6-3. Reconciliation: Row: DW-0554; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor.css:12.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor.css:12
reason: GC-D22 — `var(--neutral-foreground-hint)` Fluent design token may not exist in all FluentUI versions [`samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor.css:12`] — design-token stability is FluentUI Blazor scope, not Story 6-3. Reconciliation: Row: DW-0554; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor.css:12.
status: done 2026-11-29
archived: 2026-12-03
resolution: Use the Fluent 2 secondary foreground role in the Counter count slot's compiled scoped stylesheet. Implementation 3dcb310c2f118e2480904675fc8883ac85d4a1a6.

### DW-1290: `[ProjectionTemplate(typeof(CounterProjection), Current)]` registers without role discriminator [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor.cs:17`] — only one template per projection in current sample; role discriminator is Story 6-2 concern. Reconciliation: Row: DW-0559; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor.cs:17.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor.cs:17
reason: GC-D27 — `[ProjectionTemplate(typeof(CounterProjection), Current)]` registers without role discriminator [`samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor.cs:17`] — only one template per projection in current sample; role discriminator is Story 6-2 concern. Reconciliation: Row: DW-0559; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Templates/CounterCardLayoutTemplate.razor.cs:17.
status: done 2026-12-03
archived: 2026-12-03
resolution: Pin omitted and explicit zero roles, duplicate-key isolation, and generated ActionQueue template behavior without changing the existing optional Role API.
decision: 2026-09-06 Optional role discriminator — Add a backward-compatible defaulted role discriminator and collision tests across parsing, registry, and generated consumers.
decision: 2026-09-06 Optional role discriminator — Add a backward-compatible defaulted role discriminator and collision tests across parsing, registry, and generated consumers.

### DW-1328: `McpResourceDescriptor.BadgeMappings` is `IReadOnlyDictionary<string, string>?` (nullable) on Contracts but `McpParameterDescriptorModel` defaults to an empty dict; same logical descriptor is `null` on hand-constructed paths and non-null on SourceTools-emitted paths. Owner: Contracts/Model alignment. [`src/Hexalith.FrontComposer.Contracts/Mcp/McpParameterDescriptor.cs`, `src/Hexalith.FrontComposer.SourceTools/Transforms/McpManifestTransform.cs`] Reconciliation: Row: DW-0597; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents re-review (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Contracts/Mcp/McpParameterDescriptor.cs
reason: `McpResourceDescriptor.BadgeMappings` is `IReadOnlyDictionary<string, string>?` (nullable) on Contracts but `McpParameterDescriptorModel` defaults to an empty dict; same logical descriptor is `null` on hand-constructed paths and non-null on SourceTools-emitted paths. **Owner:** Contracts/Model alignment. [`src/Hexalith.FrontComposer.Contracts/Mcp/McpParameterDescriptor.cs`, `src/Hexalith.FrontComposer.SourceTools/Transforms/McpManifestTransform.cs`] Reconciliation: Row: DW-0597; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Treat omitted and empty badge mappings as equal during retry while preserving the original descriptor and rejecting substantive conflicts.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1328, update affected contracts and consumers, and add focused regression evidence.

### DW-1372: AgentCategory wire-format change `"projection temporarily unavailable"` → `"projection_unavailable"`

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Chunk 2 re-review (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs:79
reason: **AgentCategory wire-format change `"projection temporarily unavailable"` → `"projection_unavailable"`**: any agent / dashboard keying on the prior literal silently breaks. 8-6a-only signal — adopters were unlikely to be keying on this string mid-story, but document the change explicitly in release notes. **Owner:** release-notes follow-up. [`src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs:79`] Reconciliation: Row: DW-0641; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Record the historical negotiation AgentCategory change and distinguish it from the ordinary MCP projection-read category.
decision: 2026-08-28 Implement change — Implement the requested change at src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs:79, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement change — Implement the requested change at src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs:79, update affected contracts and consumers, and add focused regression evidence.

### DW-1396: Suppression `expiresAfter` exactly equal to `targetRelease` yields `suppression-expired`; the equal-version semantics could be documented either way. Add a Theory inline if the behavior is confirmed. (edge)

origin: migrated from legacy ledger ("Deferred from: code review of story-11-2-diagnostic-registry-and-documentation-governance-follow-ups (2026-05-11)"), 2026-08-27
location: n/a
reason: Suppression `expiresAfter` exactly equal to `targetRelease` yields `suppression-expired`; the equal-version semantics could be documented either way. Add a Theory inline if the behavior is confirmed. (edge)
status: done 2026-11-29
archived: 2026-12-03
resolution: Pin the exclusive suppression-expiry boundary in both validators and document it. Implementation 46544829ff9dfd6fb1c0693e833c7b88232a7f84.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1396, update affected contracts and consumers, and add focused regression evidence.

### DW-1430: Empty `200 OK` body surfaces as `ProjectionSchemaMismatchException`: The new `ReadBoundedResponseBodyAsync` preserves the prior behavior of routing zero-length successful responses through `JsonDocument.Parse("")`, which then surfaces as a schema-mismatch failure rather than an empty `QueryResult<T>`. Pre-existing classifier behavior, not introduced by this diff. Consider an `EmptyOkBody` failure category in a future EventStore HTTP classifier pass. Owner: EventStore HTTP classifier owner (cf. DW-0252 accepted-with-risk).

origin: migrated from legacy ledger ("Deferred from: code review of 11-7-eventstore-reliability-and-ci-governance-follow-ups (2026-05-13)"), 2026-08-27
location: ProjectionSchemaMismatchException
reason: **W1 — Empty `200 OK` body surfaces as `ProjectionSchemaMismatchException`:** The new `ReadBoundedResponseBodyAsync` preserves the prior behavior of routing zero-length successful responses through `JsonDocument.Parse("")`, which then surfaces as a schema-mismatch failure rather than an empty `QueryResult<T>`. Pre-existing classifier behavior, not introduced by this diff. Consider an `EmptyOkBody` failure category in a future EventStore HTTP classifier pass. Owner: EventStore HTTP classifier owner (cf. DW-0252 accepted-with-risk).
status: done 2026-11-29
archived: 2026-12-03
resolution: Classify empty successful HTTP query responses in telemetry and verify redaction plus scoped cache-family invalidation. Implementation b71a758a812aaf1fd99a9fcf03dca829df2b4cf3.
decision: 2026-08-28 Implement change — Implement the requested change at ProjectionSchemaMismatchException, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-08-28 Implement change — Implement the requested change at ProjectionSchemaMismatchException, update affected contracts and consumers, and add focused regression evidence.

### DW-1438: 142 split rows route to target stories that are already `done`, so close triggers cannot fire: Targets are Story 11.2, 11.4, 11.6, 11.7, 10.6 — all `done` per `sprint-status.yaml`. Receiving story files do not contain the routed DW-* IDs (grep-verified for routed ID ranges). Rephrasing 142 close triggers to standalone backlog actions or creating named follow-up artifacts is the work. Owner: Story 12.2.1 follow-up.

origin: migrated from legacy ledger ("Deferred from: code review of 12-2-mcp-ledger-closure-and-contract-snapshot-decisions (2026-05-15)"), 2026-08-27
location: sprint-status.yaml
reason: **W3 — 142 split rows route to target stories that are already `done`, so close triggers cannot fire:** Targets are Story 11.2, 11.4, 11.6, 11.7, 10.6 — all `done` per `sprint-status.yaml`. Receiving story files do not contain the routed DW-* IDs (grep-verified for routed ID ranges). Rephrasing 142 close triggers to standalone backlog actions or creating named follow-up artifacts is the work. Owner: Story 12.2.1 follow-up.
status: done 2026-12-03
archived: 2026-12-03
resolution: Use the [split-row handoff](story-12-2-split-row-handoff.md) to map 142 historical IDs to current ledger items and verify each closure independently.
decision: 2026-08-28 Implement approved behavior — Implement the narrowest compatible behavior described by DW-1438 across affected contracts and consumers, then add focused regression evidence.
decision: 2026-08-28 Implement approved behavior — Implement the narrowest compatible behavior described by DW-1438 across affected contracts and consumers, then add focused regression evidence.

### DW-1459: `deep_merge` cannot remove keys or override-to-empty-dict: `override == {}` short-circuits back to base in the override branch, and there is no sentinel for key deletion in fixtures. Empty-dict override and missing-field cases cannot be expressed in `release-readiness-cases.json`. Deferred: fixture-design limitation, not a release-evidence correctness defect; pick up when a future fixture needs missing-field coverage. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:550-556, 157-177`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run (2026-05-16)"), 2026-08-27
location: release-readiness-cases.json
reason: **CR-12-4-Def1 — `deep_merge` cannot remove keys or override-to-empty-dict:** `override == {}` short-circuits back to base in the override branch, and there is no sentinel for key deletion in fixtures. Empty-dict override and missing-field cases cannot be expressed in `release-readiness-cases.json`. Deferred: fixture-design limitation, not a release-evidence correctness defect; pick up when a future fixture needs missing-field coverage. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:550-556, 157-177`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Allow offline readiness fixtures to delete inherited keys and replace nested maps with empty objects, and assert the resulting blockers.

### DW-1462: `next_owner_action` specialization only covers `rerun-review` and `fallback-approved`: `fork-pr`/`pr-same-repo`/`local-candidate` collapse into a generic "resolve blocking release gates" message even though remediation differs (fork PR needs maintainer-initiated re-run from a trusted ref). Deferred: UX polish; pick up after the broader concurrency/dry-run decisions land. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:587-591`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run (2026-05-17)"), 2026-08-27
location: eng/release_evidence.py:587-591
reason: **CR-12-4-Def4 — `next_owner_action` specialization only covers `rerun-review` and `fallback-approved`:** `fork-pr`/`pr-same-repo`/`local-candidate` collapse into a generic "resolve blocking release gates" message even though remediation differs (fork PR needs maintainer-initiated re-run from a trusted ref). Deferred: UX polish; pick up after the broader concurrency/dry-run decisions land. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:587-591`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Published distinct informational next actions for blocked PR and local/hosted candidate contexts without changing authorization.

### DW-1470: Null-manifest test does not assert specific diagnostic message: `nullPackageManifest.Error.ShouldBeEmpty()` checks exit code without binding to the diagnostic text `"package rows must be objects"`. A future code change that returns exit-1 for any reason still passes. Deferred: tighten the assertion when the test suite next gets a coverage-hardening pass. Owner: release governance test maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:962-963`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 4 (2026-05-17)"), 2026-08-27
location: nullPackageManifest.Error.Sh
reason: **CR-12-4-Def12 — Null-manifest test does not assert specific diagnostic message:** `nullPackageManifest.Error.ShouldBeEmpty()` checks exit code without binding to the diagnostic text `"package rows must be objects"`. A future code change that returns exit-1 for any reason still passes. Deferred: tighten the assertion when the test suite next gets a coverage-hardening pass. Owner: release governance test maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:962-963`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Assert invalid status and the exact null package row diagnostic in verify-manifest JSON, with a passing focused Shell regression.

### DW-1475: `parse_expiry` has no upper bound on accepted year (9999+): A fallback approval can be authored with effectively infinite expiry. Operationally low risk because fingerprint drift forces re-approval on real config changes regardless. Deferred: defense-in-depth; pick up if a future audit demands explicit max-expiry. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:911-922`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 5 (2026-05-18)"), 2026-08-27
location: eng/release_evidence.py:911-922
reason: **CR-12-4-Def17 — `parse_expiry` has no upper bound on accepted year (9999+):** A fallback approval can be authored with effectively infinite expiry. Operationally low risk because fingerprint drift forces re-approval on real config changes regardless. Deferred: defense-in-depth; pick up if a future audit demands explicit max-expiry. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:911-922`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Cap attestation fallback expiry at 365 days from approval, return typed UTC conversion diagnostics, and preserve the existing evidence and approval gates.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1475 at eng/release_evidence.py:911-922, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1475 at eng/release_evidence.py:911-922, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-08-31 Implement the change — Define the chosen behavior for DW-1475, update affected implementations and consumers, and add compatibility-focused regression evidence.

### DW-1515: Stakeholder YAML `sign_off_refs: []` is opaque; can't distinguish partial sign-off states: Edge Case Hunter EC-13, EC-14, EC-51 — the flat list cannot represent 3-of-4 sign-off vs 0-of-4. The schema does not require role labels, dates, or scope. Pick up alongside the first stakeholder sign-off. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:42,108-115`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-5-accessibility-and-stakeholder-acceptance-evidence-pack (2026-05-19)"), 2026-08-27
location: docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:42
reason: **CR-12-5-Def14 — Stakeholder YAML `sign_off_refs: []` is opaque; can't distinguish partial sign-off states:** Edge Case Hunter EC-13, EC-14, EC-51 — the flat list cannot represent 3-of-4 sign-off vs 0-of-4. The schema does not require role labels, dates, or scope. Pick up alongside the first stakeholder sign-off. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:42,108-115`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Record explicit per-gate sign-off state, candidate binding, scope and evidence while preserving legacy refs and the historical blocked classification.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1515 at docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:42, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1515 at docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:42, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-08-31 Implement the change — Define the chosen behavior for DW-1515, update affected implementations and consumers, and add compatibility-focused regression evidence.

### DW-1546: AC26 APPROVAL_MATRIX `attestation-fallback.evidence` field is prose, not structured array: Acceptance Auditor AA-004 — consumers must string-parse to enumerate required fallback_record subfields. Pick up alongside next APPROVAL_MATRIX schema bump. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:155-157`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:155-157
reason: **CR-12-4-Def87 — AC26 APPROVAL_MATRIX `attestation-fallback.evidence` field is prose, not structured array:** Acceptance Auditor AA-004 — consumers must string-parse to enumerate required fallback_record subfields. Pick up alongside next APPROVAL_MATRIX schema bump. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:155-157`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Expose ordered fallback evidence fields in classify JSON from the same declaration used by validation and projection while retaining the legacy evidence text.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1546 at eng/release_evidence.py:155-157, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1546 at eng/release_evidence.py:155-157, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-08-31 Implement the change — Define the chosen behavior for DW-1546, update affected implementations and consumers, and add compatibility-focused regression evidence.

### DW-1555: Carve-out coverage gap: no negative fixtures for `rerun-review + dry_run=true`, `local-candidate + dry_run=false + run_attempt=2`, `dry_run=true + extra blocker beyond candidate_blocker`: Edge Case Hunter EH-R10-12 — defense-in-depth for the `len(blocking) == 1` and `context_class == "local-candidate"` guards. P253 covers `local-candidate + dry_run=false`; the others remain. Pick up alongside P253 fixture expansion. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-20, round 11)"), 2026-08-27
location: tests/ci-governance/fixtures/release-readiness-cases.json
reason: **CR-12-4-Def96 — Carve-out coverage gap: no negative fixtures for `rerun-review + dry_run=true`, `local-candidate + dry_run=false + run_attempt=2`, `dry_run=true + extra blocker beyond candidate_blocker`:** Edge Case Hunter EH-R10-12 — defense-in-depth for the `len(blocking) == 1` and `context_class == "local-candidate"` guards. P253 covers `local-candidate + dry_run=false`; the others remain. Pick up alongside P253 fixture expansion. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Exercise isolated retry and extra-blocker cases against a complete dry-run control without allowing publication.

### DW-1571: Spurious indicator lingers ≤10s for an already-visible row / `IdempotentConfirmed` replay: the producer adds on any `Resolved`+`Confirmed`/`IdempotentConfirmed` outcome while dismissal is edge-triggered, so a badge can show for a row already on-screen until the 10s TTL. Self-heals; accepted (first-review Decision #2). Owner: Shell state maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:194`.

origin: migrated from legacy ledger ("Deferred from: code review of story-9.2 (2026-07-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:194
reason: **CR-9-2-Def03 — Spurious indicator lingers ≤10s for an already-visible row / `IdempotentConfirmed` replay:** the producer adds on any `Resolved`+`Confirmed`/`IdempotentConfirmed` outcome while dismissal is edge-triggered, so a badge can show for a row already on-screen until the 10s TTL. Self-heals; accepted (first-review Decision #2). Owner: Shell state maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:194`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Dismiss fresh-row cues already materialized in the default grid using scoped provider results, never cache-only rows; retain valid cues for custom bodies.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1571, update affected contracts and consumers, and add focused regression evidence.

### DW-1576: `ProjectionSubscriptionService.DisposeAsync` leaks the SignalR `HubConnection` (and its unbounded auto-reconnect loop) plus the disposal `CancellationTokenSource` when the operation gate cannot be acquired within the 2s bounded wait.

origin: migrated from legacy ledger ("Deferred from: code review of spec-11-2-projection-realtime-resilience.md (2026-07-06)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/FaultInjection/ProjectionSubscriptionServiceFaultTests.cs
source_spec: `_bmad-output/implementation-artifacts/spec-11-2-projection-realtime-resilience.md`
reason: summary: `ProjectionSubscriptionService.DisposeAsync` leaks the SignalR `HubConnection` (and its unbounded auto-reconnect loop) plus the disposal `CancellationTokenSource` when the operation gate cannot be acquired within the 2s bounded wait. evidence: DisposeAsync gates `_activeGroups.Clear()`, `_connection.StopAsync`/`DisposeAsync`, and `_disposalCts.Dispose()` behind `if (gateAcquired)`; a `SubscribeAsync`/`UnsubscribeAsync` blocked inside `StartAsync`/`JoinGroupAsync` on the caller's token (which `_disposalCts.Cancel()` does not cancel) holds the gate past `GateWaitTimeout`, so on a racing circuit teardown the connection keeps reconnecting forever and the CTS is never freed. Real but a DELIBERATE bounded-disposal tradeoff from the prior review pass (spec triage log 2026-07-06: "does not clear active groups or stop/dispose the hub connection unless the operation gate is owned"), backed by the `DisposeDuringBlockedSubscribe_CompletesWithinBoundedWait` 3s-bound test at `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/FaultInjection/ProjectionSubscriptionServiceFaultTests.cs`. A safe fix (e.g. best-effort background teardown once the gate frees, without breaking the bounded-wait guarantee) needs design attention, so it is deferred rather than reverting the prior decision. Evidence: `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs` DisposeAsync `if (gateAcquired)` block.
status: done 2026-11-29
archived: 2026-12-03
resolution: Finish projection hub teardown after the blocked subscription operation releases its gate. Implementation 7368bde8e8a69e565249900c3b6d1594b917fd9f.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1576 at tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/FaultInjection/ProjectionSubscriptionServiceFaultTests.cs, update affected contracts and consumers, and add focused compatibility and regression evidence.
decision: 2026-09-05 Implement bounded change — Implement the behavior described by DW-1576 at tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/FaultInjection/ProjectionSubscriptionServiceFaultTests.cs, update affected contracts and consumers, and add focused compatibility and regression evidence.

### DW-1577: A SignalR `Reconnected` event whose rejoin cannot acquire the operation gate within the 2s `GateWaitTimeout` applies `Disconnected`/`RejoinSkipped` and gives up with no retry, so a connection that is actually up can stay reported `Disconnected` with active groups never rejoined server-side (realtime nudges never resume; only slow fallback polling continues) until an unrelated next reconnect event — which is not guaranteed to arrive.

origin: migrated from legacy ledger ("Follow-up review pass (2026-07-06) — new entries"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs
source_spec: `_bmad-output/implementation-artifacts/spec-11-2-projection-realtime-resilience.md`
reason: summary: A SignalR `Reconnected` event whose rejoin cannot acquire the operation gate within the 2s `GateWaitTimeout` applies `Disconnected`/`RejoinSkipped` and gives up with no retry, so a connection that is actually up can stay reported `Disconnected` with active groups never rejoined server-side (realtime nudges never resume; only slow fallback polling continues) until an unrelated next reconnect event — which is not guaranteed to arrive. evidence: `RejoinActiveGroupsAsync` (`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/ProjectionSubscriptionService.cs`) now bounds the previously-unbounded gate wait to `GateWaitTimeout` (2s) and returns `false` on timeout; `HandleReconnectedEpochAsync` then applies `Disconnected`/`RejoinSkipped` and returns without any retry loop — unlike the closed-restart path which loops. Because the underlying transport is up, no further `Closed`/`Reconnected` fires to drive recovery. The clobber is aggravated by `ProjectionConnectionStateService.Apply` being unconditional last-writer-wins with no epoch/sequence guard (a pre-existing design characteristic): a late `RejoinSkipped` Apply can land after a concurrent restart's `Connected` Apply and strand the snapshot at `Disconnected`. Real but narrow (requires >2s gate contention coinciding with a `Reconnected`), and fallback polling provides graceful degradation, so a design fix (retry the reconnected rejoin like the closed path, and/or add an epoch/sequence guard to `Apply`) is deferred for focused attention rather than an inline unattended patch.
status: done 2026-11-29
archived: 2026-12-03
resolution: Retry reconnect gate contention within a ten-second admission window, preserve admitted joins, and suppress stale group-health and reconciliation updates. Implementation 0c15bb86fe77f8778893605e3ed4649d6854a2e2.
decision: 2026-09-05 Retry bounded rejoin — Schedule bounded disposal-aware rejoin retries using the established closed-restart policy and add prolonged-contention tests.
decision: 2026-09-05 Retry bounded rejoin — Schedule bounded disposal-aware rejoin retries using the established closed-restart policy and add prolonged-contention tests.

### DW-1578: A genuinely corrupt / permanently-unreadable persisted `:etag:` entry makes ETag LRU seeding re-run the full `GetKeysAsync` enumeration plus a per-key `GetAsync` on every subsequent `SetAsync`/invalidate forever, because the skip-one-bad-key patch keeps `_lruSeeded = 0` whenever any key read fails, with no cap, backoff, or give-up-after-N.

origin: migrated from legacy ledger ("Follow-up review pass (2026-07-06) — new entries"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/ETagCache/ETagCacheService.cs:340-371
source_spec: `_bmad-output/implementation-artifacts/spec-11-2-projection-realtime-resilience.md`
reason: summary: A genuinely corrupt / permanently-unreadable persisted `:etag:` entry makes ETag LRU seeding re-run the full `GetKeysAsync` enumeration plus a per-key `GetAsync` on every subsequent `SetAsync`/invalidate forever, because the skip-one-bad-key patch keeps `_lruSeeded = 0` whenever any key read fails, with no cap, backoff, or give-up-after-N. evidence: `TrySeedPersistedLruAsync` (`src/Hexalith.FrontComposer.Shell/State/ETagCache/ETagCacheService.cs:340-371`) returns `!anyFailed`, and `EnsurePersistedLruSeededAsync` writes `_lruSeeded = seeded ? 1 : 0`, so a permanent per-key fault never latches seeded and re-scans on every cache write (called at the top of `SetAsync`:179 and invalidate:259). The retry-on-failure itself is intended per the spec I/O matrix ("later caller retries seeding instead of treating the cache as permanently seeded"), but the spec did not distinguish a transient fault (should retry) from a permanent one (should give up), so the fix that honors the transient case regressed the permanent case relative to the pre-story one-way `_lruSeeded` flag. Bounded by `MaxETagCacheEntries` and only triggered by an unusual storage-corruption fault, so it is a low-consequence performance regression; a proper fix (per-key failure accounting / bounded seed attempts) is deferred for focused attention.
status: done 2026-11-29
archived: 2026-12-03
resolution: Enumerate persisted ETags once, bound unreadable keys to three attempts, and keep quarantined values out of cache reads until a successful repair write. Implementation 188230e2799128e1a909c013fa6815476377d123.
decision: 2026-09-05 Quarantine bad keys — Track bounded per-key failures, quarantine persistently unreadable entries, and complete seeding after the healthy set is loaded.
decision: 2026-09-05 Quarantine bad keys — Track bounded per-key failures, quarantine persistently unreadable entries, and complete seeding after the healthy set is loaded.

### DW-1587: The reflection-fallback manifest's fail-closed `FullPageCommands = []` (ServiceCollectionExtensions.AddHexalithDomain) has no regression test — every AddHexalithDomain test uses CounterDomain, whose commands all get generated registrations and are filtered out, so the fallback branch never executes under assertion.

origin: migrated from legacy ledger ("Deferred from: spec-11-7-command-projection-route-contract-implementation (2026-07-11) — follow-up review"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Extensions/ServiceCollectionExtensions.cs:137
source_spec: `_bmad-output/implementation-artifacts/spec-11-7-command-projection-route-contract-implementation.md`
reason: summary: The reflection-fallback manifest's fail-closed `FullPageCommands = []` (ServiceCollectionExtensions.AddHexalithDomain) has no regression test — every AddHexalithDomain test uses CounterDomain, whose commands all get generated registrations and are filtered out, so the fallback branch never executes under assertion. evidence: Reverting `FullPageCommands = []` back to omitted/null (legacy-reachable) at `src/Hexalith.FrontComposer.Shell/Extensions/ServiceCollectionExtensions.cs:137` leaves the entire suite green; the fail-closed contract that stops a reflection-only command from advertising a phantom `/commands/{bc}/{cmd}` page is therefore unpinned. Closing it needs a marker assembly compiled WITHOUT the source generator, because `Hexalith.FrontComposer.Shell.Tests.csproj` references SourceTools as an analyzer, so any in-project `[Command]` fixture gets a generated registration and is excluded from the fallback path. Behavior is correct today by inspection; only the automated regression pin is missing.
status: done 2026-11-29
archived: 2026-12-03
resolution: Exercise real reflection-only registration and prove the fallback explicitly excludes full-page route membership. Implementation 232c92c2649004cfff90a5d65d8ee99922b9d980.

### DW-1589: The palette activation re-check logs `FcDiagnosticIds.HFC2111_PaletteHydrationEmpty` when rejecting a command that has no generated full-page route, but that id denotes "palette hydration empty", not "activation blocked because unreachable", so operators grepping diagnostics conflate two unrelated conditions.

origin: migrated from legacy ledger ("Deferred from: spec-11-7-command-projection-route-contract-implementation (2026-07-11) — follow-up review"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs
source_spec: `_bmad-output/implementation-artifacts/spec-11-7-command-projection-route-contract-implementation.md`
reason: summary: The palette activation re-check logs `FcDiagnosticIds.HFC2111_PaletteHydrationEmpty` when rejecting a command that has no generated full-page route, but that id denotes "palette hydration empty", not "activation blocked because unreachable", so operators grepping diagnostics conflate two unrelated conditions. evidence: The activation re-check block in `src/Hexalith.FrontComposer.Shell/State/CommandPalette/CommandPaletteEffects.cs` reuses HFC2111 for a semantically different runtime condition. A dedicated, correctly-named HFC2xxx id would require the full new-diagnostic contract (FcDiagnosticIds const + DiagnosticDescriptor + `docs/diagnostics/HFCxxxx.md` per project rules), so this is a low-severity logging-clarity item, not a trivial in-place rename. Informational log only; no functional impact.
status: done 2026-11-29
archived: 2026-12-03
resolution: Use the dedicated missing-route event without attaching the palette hydration diagnostic. Implementation 3470e7609797387bec2924ac5b7b9fc0055a7a52.

### DW-1590: Add sanitized observability when the Shell-owned inline-popover registry suppresses a stale close failure.

origin: migrated from legacy ledger ("Deferred from: spec-11-7-command-projection-route-contract-implementation (2026-07-11) — follow-up review"), 2026-08-27
location: InlinePopoverRegistry.OpenAsync
source_spec: `_bmad-output/implementation-artifacts/spec-11-12-relocate-runtime-and-testing-owned-types-out-of-contracts.md`
reason: summary: Add sanitized observability when the Shell-owned inline-popover registry suppresses a stale close failure. evidence: `InlinePopoverRegistry.OpenAsync` intentionally preserves best-effort opening by swallowing non-cancellation close failures, but operators still receive no sanitized signal that a stale handle failed to close.
status: done 2026-11-29
archived: 2026-12-03
resolution: Emit a sanitized stale-close warning and preserve best-effort popover replacement when a logging provider fails. Implementation 03d46fb1b49798d8b76bee5aa47a9276a7665398.

### DW-1592: Replace the pre-existing solution-level test commands in generated project guidance with the repository-required per-project lanes.

origin: migrated from legacy ledger ("Deferred from: code review of 11-14-update-architecture-context-ux-and-package-compat-docs.md (2026-07-11)"), 2026-08-27
location: _bmad-output/project-docs/development-guide.md:56
source_spec: `_bmad-output/implementation-artifacts/11-14-update-architecture-context-ux-and-package-compat-docs.md`
reason: summary: Replace the pre-existing solution-level test commands in generated project guidance with the repository-required per-project lanes. evidence: `_bmad-output/project-docs/development-guide.md:56` and `_bmad-output/project-docs/index.md:30` still direct contributors to `dotnet test Hexalith.FrontComposer.slnx`, although the repository uses `.slnx` for restore/build only.
status: done 2026-11-29
archived: 2026-12-03
resolution: Document per-project Microsoft.Testing.Platform commands, distinct governance lanes, and the source-mode Debug UI lane. Implementation 7bd05ea4ad49ecb8ba2d6fd2409356264d2d9248.

### DW-1596: Close the scoped-CSS governance guard blind spot for dynamic `Class="@..."` values on Fluent component roots.

origin: migrated from legacy ledger ("Deferred from: code review of 11-5-dead-css-remediation-and-visual-conformance-guards.md (2026-07-12)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/FluentConformanceTests.cs:679
source_spec: `_bmad-output/implementation-artifacts/11-5-dead-css-remediation-and-visual-conformance-guards.md`
reason: summary: Close the scoped-CSS governance guard blind spot for dynamic `Class="@..."` values on Fluent component roots. evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/FluentConformanceTests.cs:679` — `FindDeadScopedCssOnFluentRoots` skips any Fluent-root class value containing `@`, so a genuinely dead interpolated class on a Fluent root is not flagged; AC3's drift guard therefore enforces only static `Class=`. Pre-existing guard behavior, not introduced by Story 11.5, and it does not affect the seven named surfaces (all `::deep`-reachable regardless). Skipping dynamic values is a defensible false-positive avoidance; a targeted enhancement would resolve the interpolated class against known safe patterns before deciding.
status: done 2026-11-29
archived: 2026-12-03
resolution: Resolve literal Razor class tokens in supported dynamic expressions and ignore commented-out markup in the scoped CSS guard. Implementation 30370d29eabec5415dc03baa8f45cfc0838e5b76.

### DW-1597: Extend browser/computed-style evidence to the four AC1 surfaces that currently have none (FcColumnPrioritizer, FcDevModeAnnotation, FcDevModeToggleButton, FcDevModeOverlay).

origin: migrated from legacy ledger ("Deferred from: code review of 11-5-dead-css-remediation-and-visual-conformance-guards.md (2026-07-12)"), 2026-08-27
location: css.Sh
source_spec: `_bmad-output/implementation-artifacts/11-5-dead-css-remediation-and-visual-conformance-guards.md`
reason: summary: Extend browser/computed-style evidence to the four AC1 surfaces that currently have none (FcColumnPrioritizer, FcDevModeAnnotation, FcDevModeToggleButton, FcDevModeOverlay). evidence: These four scoped-CSS surfaces are covered only by bUnit class-present (rendered-DOM) + CSS source-string (`css.ShouldContain("... ::deep ...")`) checks; the governance guard `continue`s past `::deep` selectors (`FluentConformanceTests.cs:704`). A dead-`::deep` regression (rule kept but descendant no longer reachable) regresses uncaught because source-string still matches, bUnit class-present still matches, and governance skips `::deep` — only computed-style detects it, which the pulse/density/settings surfaces got and these four did not. Follow-up: add one Playwright computed-style block per surface (or a shared parametrized one) reaching each real rendered element on its specimen route and asserting a load-bearing property from the `::deep` rule is non-default. Deferred per user decision on 2026-07-12: AC1 is literally met via bUnit rendered-DOM, so this is out-of-scope for a confirm-and-pin remediation story.
status: done 2026-11-29
archived: 2026-12-03
resolution: Verify scoped styles on the rendered column prioritizer and developer-mode controls, including keyboard focus and starter template preview. Implementation 4750e7425b3c88bc8bedf4d2d12accaa271da9a0.
decision: 2026-08-27 Implement requested change — Implement the behavior requested by DW-1597, update affected contracts and consumers, and add focused regression evidence.

### DW-1598: Move synthetic pulse insertion inside the cleanup scope. The Story 11.5 Playwright proof appends `fc-story-11-5-pulse-proof` before the outer `try/finally`; an exception inside the page evaluation after insertion but before it returns bypasses the cleanup. This is unrelated to Story 11.11 and should be corrected by the Story 11.5/e2e owner. Evidence: `tests/e2e/specs/specimen-accessibility.spec.ts:342-351`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface (2026-07-12)"), 2026-08-27
location: tests/e2e/specs/specimen-accessibility.spec.ts:342-351
reason: Move synthetic pulse insertion inside the cleanup scope. The Story 11.5 Playwright proof appends `fc-story-11-5-pulse-proof` before the outer `try/finally`; an exception inside the page evaluation after insertion but before it returns bypasses the cleanup. This is unrelated to Story 11.11 and should be corrected by the Story 11.5/e2e owner. Evidence: `tests/e2e/specs/specimen-accessibility.spec.ts:342-351`.
status: done 2026-11-29
archived: 2026-12-03
resolution: Move pulse fixture setup into its cleanup scope and verify cleanup after a controlled setup failure. Implementation 17b3388c76403d7a739efa6720d96d726e1f4b58.

### DW-1599: Harden projection-route construction against protocol-relative or non-internal routes in a dedicated behavior-changing security story.

origin: migrated from legacy ledger ("Deferred from: code review of 11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface (2026-07-12)"), 2026-08-27
location: FrontComposerNavigation.BuildRoute
source_spec: `_bmad-output/implementation-artifacts/spec-11-9-shell-layering-declaration-and-route-label-relocation.md`
reason: summary: Harden projection-route construction against protocol-relative or non-internal routes in a dedicated behavior-changing security story. evidence: The pre-existing `FrontComposerNavigation.BuildRoute` contract accepts arbitrary bounded-context text; Story 11.9 deliberately preserves its byte-for-byte 2.x behavior while moving ownership, so introducing `IsInternalRoute` rejection here would exceed the relocation intent.
status: done 2026-11-29
archived: 2026-12-03
resolution: Validate projection navigation with the shared internal-route predicate and preserve valid sibling links in the rail and palette. Implementation bc89cd649ce726913dba15fa62f3d381f185e521.
decision: 2026-08-29 Harden internal routes — Reject non-internal routes while preserving valid routes and adding compatibility tests.
decision: 2026-08-29 Harden internal routes — Reject non-internal routes while preserving valid routes and adding compatibility tests.

### DW-1602: Serialize concurrent state advance and fan-out so subscribers cannot observe a newer snapshot followed by an older one.

origin: migrated from legacy ledger ("Deferred from: code review of 11-15-storage-scope-and-snapshot-publisher-consolidation.md (2026-07-13)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs:104-129
source_spec: `_bmad-output/implementation-artifacts/11-15-storage-scope-and-snapshot-publisher-consolidation.md`
reason: summary: Serialize concurrent state advance and fan-out so subscribers cannot observe a newer snapshot followed by an older one. evidence: `SnapshotPublisher<T>.TryApply` advances `Current` and captures handlers under its lock, but owners call `Deliver` after releasing that lock. Two concurrent transitions can therefore advance S1 then S2 and deliver S2 before S1. Both pre-story owner implementations used the same mutate-under-lock/fan-out-after-lock shape, so this is real but pre-existing rather than a Story 11.15 regression. Evidence: `src/Hexalith.FrontComposer.Shell/Services/SnapshotPublisher.cs:104-129`.
status: done 2026-11-29
archived: 2026-12-03
resolution: Deliver snapshots in accepted state order while preserving immediate replay and fault isolation. Replay progress follow-up 50f0adcc056b6ddf2247142d1df65bd638bb2fd5. Implementation 5f311060887c887658e3eb97d886e1296ba93a03.

### DW-1603: `ProjectionConnectionStateService.Apply` has no `_disposed` guard — post-dispose transitions rebuild suppression buckets the completed one-shot F07 flush never emits.

origin: migrated from legacy ledger ("Deferred from: code review of 11-15-storage-scope-and-snapshot-publisher-consolidation.md (2026-07-13, round 2)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionState.cs
source_spec: `_bmad-output/implementation-artifacts/11-15-storage-scope-and-snapshot-publisher-consolidation.md`
reason: summary: `ProjectionConnectionStateService.Apply` has no `_disposed` guard — post-dispose transitions rebuild suppression buckets the completed one-shot F07 flush never emits. evidence: A connection transition arriving after `Dispose()` has run (a SignalR callback landing during/after circuit teardown) re-enters `ShouldLogConnectionTransition`, which rebuilds `_logBuckets` under `_logSync`. The one-shot F07 flush in `Dispose` has already completed, so those suppressed-transition counts are never emitted — the "1 reconnect log, then silence" pattern F07 exists to avoid. Pre-existing (the missing post-dispose guard predates Story 11.15; the rewritten `Apply` merely keeps it reachable). Evidence: `src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionState.cs` (`Apply` has no `_disposed` check; `Dispose` is one-shot).
status: done 2026-11-29
archived: 2026-12-03
resolution: Seal projection admission and suppression accounting at disposal, then flush once while allowing accepted updates to finish delivery. Implementation aa90efa3fc9d60702516b4f1deb38c098ecac24d.

### DW-1604: The Roslyn recurrence guard is name-coupled — it forbids only the exact identifier `TryResolveScope` under `State/`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-15-storage-scope-and-snapshot-publisher-consolidation.md (2026-07-13, round 2)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Architecture/ShellLayeringTests.cs:367
source_spec: `_bmad-output/implementation-artifacts/11-15-storage-scope-and-snapshot-publisher-consolidation.md`
reason: summary: The Roslyn recurrence guard is name-coupled — it forbids only the exact identifier `TryResolveScope` under `State/**`. evidence: `ShellLayeringTests.StorageScopeResolver_IsSoleScopeResolver…` collects method + local-function declarations named `TryResolveScope` under `State/**` and asserts zero. Re-inlined tenant/user resolution under any other method name, or placed outside `State/**`, passes the guard undetected. It does carry a real synthetic negative (method + local-function forms), so it is not vacuously green — this is a hardening opportunity (semantic detection of tenant/user accessor reads), not a defect. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Architecture/ShellLayeringTests.cs:367`.
status: done 2026-11-29
archived: 2026-12-03
resolution: Detect renamed or relocated resolver-shaped methods and local functions through their tenant and user symbols. Implementation dec83b875c8fe66a9fc099c48498a95d1fb1f45e.

### DW-1606: Partial `benchmark-summary.json` from a crashed `run-benchmark` is sealed into the manifest as valid evidence.

origin: migrated from legacy ledger ("Deferred from: code review of rel-2-align-frontcomposer-cicd-with-tenants (2026-07-13)"), 2026-08-27
location: benchmark-summary.json
source_spec: `_bmad-output/implementation-artifacts/rel-2-align-frontcomposer-cicd-with-tenants.md`
reason: summary: Partial `benchmark-summary.json` from a crashed `run-benchmark` is sealed into the manifest as valid evidence. evidence: In `release-evidence.yml` the "Record FR24 release evidence bundle" step computes `benchmark_hash=$(sha256sum release-evidence/benchmark-summary.json)` whenever the file exists. `run-benchmark`'s non-zero exit is intentionally swallowed by the `if …; then…else…fi` (the budget-blocked candidate path), so a crash that writes a *partial* file still yields a real (non-empty) sha256 of corrupt content. `prepare-manifest`/`verify-manifest` only assert the hash `looks_like_sha256` (`eng/release_evidence.py:832`) — the file's content is never validated — so garbage benchmark evidence seals as verified. A crash that writes *nothing* is caught (empty hash → verify-manifest fails closed). Deferred: requires a mid-write crash and the benchmark is offline candidate evidence with no provider spend. Evidence: `.github/workflows/release-evidence.yml:331`, `eng/release_evidence.py:826-834`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Staged fresh benchmark evidence and validated its exit, budget and prompt identity before publishing.

### DW-1608: `validate-consumer-package-references.py` uses a fixed `/tmp` work dir with no cleanup-on-failure, so concurrent local runs corrupt each other.

origin: migrated from legacy ledger ("Deferred from: code review of rel-2-align-frontcomposer-cicd-with-tenants (2026-07-13)"), 2026-08-27
location: validate-consumer-package-references.py
source_spec: `_bmad-output/implementation-artifacts/rel-2-align-frontcomposer-cicd-with-tenants.md`
reason: summary: `validate-consumer-package-references.py` uses a fixed `/tmp` work dir with no cleanup-on-failure, so concurrent local runs corrupt each other. evidence: `work_directory` (default `/tmp/hexalith-frontcomposer-consumer-package-smoke`) is wiped only at the *start* of a run (no `finally`/cleanup on exit). Two concurrent local invocations share the fixed path, so the second run's `shutil.rmtree` deletes the first run's in-flight build tree. Deferred: local-only — CI runners are isolated per job, so this has no CI impact. Evidence: `scripts/validate-consumer-package-references.py:248-251`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Isolated and cleaned each consumer smoke workspace without inheriting ancestor MSBuild configuration.

### DW-1613: Preserve SDK default compile items when a project also declares explicit linked sources.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/ProjectDocumentLoader.cs:20-37
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Preserve SDK default compile items when a project also declares explicit linked sources. evidence: `ProjectDocumentLoader.Load` uses the SDK-style default glob only when there are zero explicit `Compile Include` items; one linked source therefore suppresses discovery of ordinary default sources (`src/Hexalith.FrontComposer.Cli/ProjectDocumentLoader.cs:20-37`). The loader behavior predates the mechanical split.
status: done 2026-11-29
archived: 2026-12-03
resolution: Include ordinary SDK sources alongside explicit items while respecting the static SDK opt-outs and implicit-source exclusions. SDK exclusion follow-up 3f82eab879c7d2e3ddcb1054e7274a9954a9067f. Implementation 1b7926fac2baa22a42a56970ad33235d424a43d1.

### DW-1614: Honor wildcard `Compile Exclude` patterns beyond exact paths and trailing `/`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-cli-package-split.md (2026-07-14)"), 2026-08-27
location: .g.cs
source_spec: `_bmad-output/implementation-artifacts/11-17-cli-package-split.md`
reason: summary: Honor wildcard `Compile Exclude` patterns beyond exact paths and trailing `/**`. evidence: `ProjectDocumentLoader.IsExcluded` recognizes only exact paths and directory-prefix exclusions ending in `/**`; patterns such as `**/*.g.cs` are not evaluated (`src/Hexalith.FrontComposer.Cli/ProjectDocumentLoader.cs:137-151`). The README documents conservative MSBuild semantics, and this limitation predates the split.
status: done 2026-11-29
archived: 2026-12-03
resolution: Apply wildcard compile exclusions to root and nested source paths while keeping explicit item exclusions independent. SDK exclusion follow-up 3f82eab879c7d2e3ddcb1054e7274a9954a9067f. Implementation 62810463734879abb2b307fcc889162483108e59.

### DW-1689: `ShellTypeOrganizationGovernanceTests.FindOrganizationViolations` does not enforce namespace==folder for unpinned single-type Shell files — the organization guard checks filename==typename only, so a future file placed under a folder whose namespace it does not match would slip the guard.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split (2026-07-21)"), 2026-08-27
location: ShellTypeOrganizationGovernanceTests.FindOrganizationViolations
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: `ShellTypeOrganizationGovernanceTests.FindOrganizationViolations` does not enforce namespace==folder for unpinned single-type Shell files — the organization guard checks filename==typename only, so a future file placed under a folder whose namespace it does not match would slip the guard. evidence: `ShellTypeOrganizationGovernanceTests.FindOrganizationViolations` compares `NormalizeOwnerName(path)` to the declaration name but never compares the declaration namespace to `NamespaceFromPath(path)` for non-exception files; that namespace check exists only in the exact action-group exception validation loop. The 111 current targets are namespace-pinned via the manifest, so this is a durability gap beyond AC4's declaration/file-parity scope, not a current defect. Citations are symbol-based because earlier line coordinates in this ledger went stale within days. Reopen trigger: a Shell namespace=folder guard is scoped, or a namespace-drift regression is observed.
status: done 2026-12-03
archived: 2026-12-03
resolution: Enforce folder-matched namespaces for handwritten single-declaration Shell files, including Razor companions.

### DW-1717: Apply whatever condition-awareness the required-property check gains to `assert_guarded_imports` as well.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split (2026-08-01, catalog-policy promotion delta)"), 2026-08-27
location: eng/dependency_graph.py:441-446
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Apply whatever condition-awareness the required-property check gains to `assert_guarded_imports` as well. evidence: `eng/dependency_graph.py:441-446` performs the same `iter(prop_name)` lookup with no `Condition`/`Choose` handling and is exercised by the live `parties-catalog-v1` profile. It was untouched by this delta, and `tests/eng/test_dependency_graph.py:566-574` covers only an import-count mismatch. Reopen trigger: the required-property path becomes condition-aware, leaving this one inconsistent.
status: done 2026-12-03
archived: 2026-12-03
resolution: Require guarded import properties to be statically available during evaluation and cover conditional, Choose, and execution-time declarations.

### DW-1719: Collect semantic diagnostics instead of raising on the first offending edge.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split (2026-08-01, catalog-policy promotion delta)"), 2026-08-27
location: eng/dependency_graph.py:574
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Collect semantic diagnostics instead of raising on the first offending edge. evidence: `eng/dependency_graph.py:574` raises inside the per-edge loop, discarding diagnostics already accumulated, so a Builds bump invalidating several owners' expectations requires one full validate-fix-revalidate cycle per defect. The immediately preceding review pass applied the opposite principle to the action-group identity check ("collect instead of throw") in `ShellTypeOrganizationGovernanceTests`. Reopen trigger: a catalog bump that breaks more than one required property or selector at once.
status: done 2026-12-03
archived: 2026-12-03
resolution: Aggregate bounded, single-line semantic diagnostics after provenance validation succeeds. Continue checking independent selectors after malformed input, and fail without projections or partial success evidence.

### DW-1759: Approved census counts 4,070 / 2,958 / 2,959 are hardcoded in the governance test, duplicating the ledger the test is meant to treat as authoritative.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/11-20-recommended-analyzer-policy-and-exception-ledger.md`
reason: summary: Approved census counts 4,070 / 2,958 / 2,959 are hardcoded in the governance test, duplicating the ledger the test is meant to treat as authoritative. evidence: The count-drift negative case mutates only the ledger and never the repository, so it proves internal self-consistency rather than drift against a real analyzer census.
status: done 2026-12-03
archived: 2026-12-03
resolution: Derive approved and refreshed analyzer census counts from the ledger category, diagnostic and finding-row evidence and reject inconsistent or malformed inputs.

### DW-1760: No `eng/` tooling regenerates the identifier seal; the reseal procedure exists only as prose in a story change log.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/11-20-recommended-analyzer-policy-and-exception-ledger.md`
reason: summary: No `eng/` tooling regenerates the identifier seal; the reseal procedure exists only as prose in a story change log. evidence: `eng/` contains no script or MSBuild target emitting `testUnderscoreIdentifierTokens`/`testInventorySha256`. Any contributor adding an underscore-named test hits a red blocking Governance lane with no discoverable remedy.
status: done 2026-12-03
archived: 2026-12-03
resolution: Add a read-only contributor CLI sharing the governance census, document regeneration and review, reject incomplete inputs, and refresh the test seal after reconciling all three net declaration additions.

### DW-1764: The governance fact re-spawns `git ls-files` and re-reads/re-parses every tracked file several times per run, and builds `Regex` instances per invocation.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: Regex
source_spec: `_bmad-output/implementation-artifacts/11-20-recommended-analyzer-policy-and-exception-ledger.md`
reason: summary: The governance fact re-spawns `git ls-files` and re-reads/re-parses every tracked file several times per run, and builds `Regex` instances per invocation. evidence: `TrackedFiles` is called at least five times; `CanonicalSourceSummary` makes three full passes over tracked `.cs` files and `IdentifierInventory` a fourth. Cache the file list, contents and parsed documents; use `[GeneratedRegex]`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Share one tracked-file inventory and reusable test inputs while streaming one-use C# syntax trees.

### DW-1765: Ledger review dates (2027-01-17 and 2027-07-17) turn the blocking Governance lane red on a calendar date with no advance-warning signal or owner notification path.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/11-20-recommended-analyzer-policy-and-exception-ledger.md`
reason: summary: Ledger review dates (2027-01-17 and 2027-07-17) turn the blocking Governance lane red on a calendar date with no advance-warning signal or owner notification path. evidence: Expiry is the intended fail-closed design, but there is no warn-before-expire step, so the first signal is a repository-wide red. A scheduled pre-expiry reminder or a warning window would preserve the intent without the cliff.
status: done 2026-12-03
archived: 2026-12-03
resolution: Warn 30 UTC days before analyzer exception review dates through native xUnit and the GitHub step summary without weakening expiry checks.

### DW-1775: The Story 11.21 census records `totalWarnings: 1125` against `locatedDiagnostics: 1120`, and the five unlocated diagnostics are never dispositioned.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: analyzer-policy-exception-ledger-v1.json
source_spec: `_bmad-output/implementation-artifacts/11-21-recommended-analyzer-product-and-generator-burndown.md`
reason: summary: The Story 11.21 census records `totalWarnings: 1125` against `locatedDiagnostics: 1120`, and the five unlocated diagnostics are never dispositioned. evidence: `story1121Census` in `analyzer-policy-exception-ledger-v1.json`; `ownedTotal` 778 + `deferredToStory1122` 342 reconciles to 1120 exactly. Story 11.21 Task 1 required escalating any unmatched finding, so the five should either be enumerated or the census should state that project-level MSBuild diagnostics without a file location are out of scope.
status: done 2026-12-03
archived: 2026-12-03
resolution: Document the five unlocated historical warnings outside the file-based disposition scope without changing the historical counts.

### DW-1776: Annotate sprint-change-proposal-2026-08-03.md so every live-caller-freeze claim is marked historical/relocated.

origin: migrated from legacy ledger ("Deferred from: REL-4 supersession token split [S] (2026-08-09)"), 2026-08-27
location: sprint-change-proposal-2026-08-03.md
source_spec: `_bmad-output/implementation-artifacts/rel-4-enforce-temporary-release-freeze.md`
reason: summary: Annotate sprint-change-proposal-2026-08-03.md so every live-caller-freeze claim is marked historical/relocated. evidence: Split from REL-4 supersession closure to keep the implementable story under the token budget; proposal annotate is documentation-only and not required to land the Builds freeze pin.
status: done 2026-12-03
archived: 2026-12-03
resolution: Mark the August 3 caller freeze record historical and link the currently pinned publisher without changing historical approval or evidence.

### DW-1777: Align sprint-status.yaml REL-4 / REL-AI-1 release_control comments with Builds-hosted freeze supersession wording.

origin: migrated from legacy ledger ("Deferred from: REL-4 supersession token split [S] (2026-08-09)"), 2026-08-27
location: sprint-status.yaml
source_spec: `_bmad-output/implementation-artifacts/rel-4-enforce-temporary-release-freeze.md`
reason: summary: Align sprint-status.yaml REL-4 / REL-AI-1 release_control comments with Builds-hosted freeze supersession wording. evidence: Split from REL-4 supersession closure; tracking-comment honesty is secondary to the governance pin and deployment-guide operator contract.
status: done 2026-12-03
archived: 2026-12-03
resolution: Align release-control tracking with exact CI and Quality authentication and the active Builds-hosted default-deny gate without changing any status or historical evidence.

### DW-1778: Reconcile deployment-guide Builds execution SHA citations with the live release.yml pin (separate from freeze-row rewrite).

origin: migrated from legacy ledger ("Deferred from: REL-4 supersession token split [S] (2026-08-09)"), 2026-08-27
location: release.yml
source_spec: `_bmad-output/implementation-artifacts/rel-4-enforce-temporary-release-freeze.md`
reason: summary: Reconcile deployment-guide Builds execution SHA citations with the live release.yml pin (separate from freeze-row rewrite). evidence: Split from REL-4 supersession closure; SHA drift is adjacent docs hygiene, not the freeze-contract acceptance criterion.
status: done 2026-12-03
archived: 2026-12-03
resolution: Reconcile the deployment guide with the active Builds execution pin and distinguish catalog defaults from candidate-evaluated MSBuild versions.

### DW-1779: Restate Workflows_HaveNoPublishPathOutsideGatedReleaseWorkflow comment for Builds-hosted freeze supersession (still cites 2026-07-15 caller-freeze rationale).

origin: migrated from legacy ledger ("Deferred from: REL-4 supersession token split [S] (2026-08-09)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/rel-4-enforce-temporary-release-freeze.md`
reason: summary: Restate Workflows_HaveNoPublishPathOutsideGatedReleaseWorkflow comment for Builds-hosted freeze supersession (still cites 2026-07-15 caller-freeze rationale). evidence: Review patch triage 2026-08-09; comment-only drift does not weaken the executable no-publish-path pin.
status: done 2026-12-03
archived: 2026-12-03
resolution: Describe delegated default-deny publication in the no-alternate-path fact without changing any executable code.

### DW-1804: Restore or replace REL-5 `baseline_commit` `874fe13ba4d2a979898fc9b10451827bab94988c` so later reviews can diff against the declared baseline.

origin: migrated from legacy ledger ("Deferred from: Story 11.24 owner decision (2026-08-10)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/rel-5-provision-signing-identity-and-first-governed-release.md`
reason: summary: Restore or replace REL-5 `baseline_commit` `874fe13ba4d2a979898fc9b10451827bab94988c` so later reviews can diff against the declared baseline. evidence: `git diff` against that object fails with `bad object` in this clone; the 2026-08-14 review used a best-effort working-tree diff versus HEAD instead.
status: done 2026-12-03
archived: 2026-12-03
resolution: Restore the rel-5 baseline from the direct parent that matches the original hash prefix and preserve the historical review outcome.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1804, update affected contracts and consumers, and add focused regression evidence.

### DW-1812: Harden Builds execution-coordinate extraction against commented, duplicated, misplaced, or mutable YAML values.

origin: migrated from legacy ledger ("Deferred from: Story 11.24 owner decision (2026-08-10)"), 2026-08-27
location: eng/release_contract.py
source_spec: `_bmad-output/implementation-artifacts/spec-split-builds-catalog-gitlink-from-ci-cd-execution-sha.md`
reason: summary: Harden Builds execution-coordinate extraction against commented, duplicated, misplaced, or mutable YAML values. evidence: `eng/release_contract.py` and `CiGovernanceTests.cs` still use unanchored raw-text regular expressions, so an approved literal in a comment can mask an active mutable or mismatched coordinate; this parser behavior predates the catalog/execution split.
status: done 2026-12-03
archived: 2026-12-03
resolution: Validate active Builds coordinates at the expected caller mapping and publisher step, with focused structural pin regressions.

### DW-1813: Add JSDoc `@type` annotation to `commitlint.config.mjs` for IDE autocompletion and schema validation.

origin: migrated from legacy ledger ("Deferred from: code review of set-commitlint-max-lines-to-200 (2026-08-16)"), 2026-08-27
location: commitlint.config.mjs
source_spec: `_bmad-output/implementation-artifacts/spec-set-commitlint-max-lines-to-200.md`
reason: summary: Add JSDoc `@type` annotation to `commitlint.config.mjs` for IDE autocompletion and schema validation. evidence: Review of `commitlint.config.mjs` identified missing `@type {import('@commitlint/types').UserConfig}` JSDoc annotation.
status: done 2026-12-03
archived: 2026-12-03
resolution: Annotated the configuration with the installed public UserConfig type without changing effective rules.

### DW-1814: Execute the Release prepublish `phase_tests` path in an automated regression instead of validating it only through source-text assertions.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: eng/release_prepublish.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Execute the Release prepublish `phase_tests` path in an automated regression instead of validating it only through source-text assertions. evidence: `eng/release_prepublish.py` defines the blocking test phase, while the current governance coverage inspects its command text and cannot detect runtime orchestration failures.
status: done 2026-12-03
archived: 2026-12-03
resolution: Replace a source-text assertion with executable phase tests for stale TRX cleanup, all seven MTP invocations, environment sanitization, real TRX aggregation, and fail-closed exit handling.

### DW-1817: Constrain setup-skill scaffold output and replacement paths to the intended skill root before deleting or replacing any directory.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-module-builder/scripts/scaffold-setup-skill.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Constrain setup-skill scaffold output and replacement paths to the intended skill root before deleting or replacing any directory. evidence: `.agents/skills/bmad-module-builder/scripts/scaffold-setup-skill.py` accepts derived target paths without a resolved-path containment gate, so traversal-shaped identifiers can escape the scaffold root.
status: done 2026-12-03
archived: 2026-12-03
resolution: Validate setup-skill destinations before replacement and test all three supported mirrors.

### DW-1818: Make setup-skill scaffold replacement atomic so a generation or move failure cannot destroy the previously valid skill.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-module-builder/scripts/scaffold-setup-skill.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Make setup-skill scaffold replacement atomic so a generation or move failure cannot destroy the previously valid skill. evidence: `.agents/skills/bmad-module-builder/scripts/scaffold-setup-skill.py` removes the existing target before the replacement is durably installed.
status: done 2026-12-03
archived: 2026-12-03
resolution: Stage setup skills before replacing the live directory and preserve the prior skill on generation, promotion or rollback failure.

### DW-1819: Constrain cleanup-legacy removal candidates to the configured BMad and skills roots before performing deletion.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-bmb-setup/scripts/cleanup-legacy.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Constrain cleanup-legacy removal candidates to the configured BMad and skills roots before performing deletion. evidence: `.agents/skills/bmad-bmb-setup/scripts/cleanup-legacy.py` derives deletion targets from caller-controlled path arguments without a resolved containment check.
status: done 2026-12-03
archived: 2026-12-03
resolution: Preflight all candidate paths, preserve verified installed skills, and keep six cleanup mirrors synchronized.

### DW-1820: Identify legacy cleanup targets by validated module ownership rather than leaf-directory name alone.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-bmb-setup/scripts/cleanup-legacy.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Identify legacy cleanup targets by validated module ownership rather than leaf-directory name alone. evidence: `.agents/skills/bmad-bmb-setup/scripts/cleanup-legacy.py` can select unrelated directories whose final path component collides with a legacy module name.
status: done 2026-12-03
archived: 2026-12-03
resolution: Require registered installer ownership and exact file evidence before cleanup, and preserve shared metadata and installed skills.

### DW-1821: Preserve and merge an existing standalone-module marketplace instead of overwriting unrelated registrations.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-module-builder/scripts/scaffold-standalone-module.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Preserve and merge an existing standalone-module marketplace instead of overwriting unrelated registrations. evidence: `.agents/skills/bmad-module-builder/scripts/scaffold-standalone-module.py` writes the marketplace artifact as a replacement, so pre-existing entries can be lost.
status: done 2026-12-03
archived: 2026-12-03
resolution: Merge the standalone module registration without rewriting unrelated entries or marketplace metadata. Validate before scaffolding, replace changed manifests atomically, and leave an unchanged manifest byte-identical.

### DW-1822: Repair or fail an incomplete existing agent sanctum instead of reporting initialization success based on directory existence alone.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-agent-builder/assets/init-sanctum-template.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Repair or fail an incomplete existing agent sanctum instead of reporting initialization success based on directory existence alone. evidence: `.agents/skills/bmad-agent-builder/assets/init-sanctum-template.py` treats an existing sanctum directory as initialized without verifying all required memory files.
status: done 2026-12-03
archived: 2026-12-03
resolution: Reject incomplete or unreadable existing sanctums without touching saved memory. Require seed assets and claim new sanctum directories exclusively.

### DW-1823: Reject eval fixture paths that resolve outside the selected skill or evaluation root.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_evals.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Reject eval fixture paths that resolve outside the selected skill or evaluation root. evidence: `.agents/skills/bmad-eval-runner/scripts/run_evals.py` resolves fixture values without enforcing containment, allowing traversal or absolute-path escape.
status: done 2026-12-03
archived: 2026-12-03
resolution: Confine fixture sources and destinations, reject redirects and collisions, and finish staging all selected cases before executing adapters.

### DW-1824: Constrain eval adapter `skill_dir` values to the selected skill root before loading files or invoking adapters.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_evals.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Constrain eval adapter `skill_dir` values to the selected skill root before loading files or invoking adapters. evidence: `.agents/skills/bmad-eval-runner/scripts/run_evals.py` trusts adapter-provided skill directories without a resolved-path containment gate.
status: done 2026-12-03
archived: 2026-12-03
resolution: Reject invalid adapter skill directories and collisions before invocation. Stage isolated copies in fresh case workspaces without exposing the selected skill to adapter writes.

### DW-1825: Require unique, path-safe evaluation case identifiers before using them in result or artifact paths.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_evals.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Require unique, path-safe evaluation case identifiers before using them in result or artifact paths. evidence: `.agents/skills/bmad-eval-runner/scripts/run_evals.py` does not reject duplicate or traversal-shaped case IDs, allowing result collisions or path escape.
status: done 2026-12-03
archived: 2026-12-03
resolution: Reject missing, unsafe, or duplicate case IDs before output creation and require explicit selectors to match the validated manifest.

### DW-1827: Constrain trigger adapter `skill_dir` and cleanup targets to the selected skill root.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_triggers.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Constrain trigger adapter `skill_dir` and cleanup targets to the selected skill root. evidence: `.agents/skills/bmad-eval-runner/scripts/run_triggers.py` trusts adapter-provided directories and later cleanup paths without a resolved containment gate.
status: done 2026-12-03
archived: 2026-12-03
resolution: Confine trigger skill staging to fresh workspaces and remove only the unchanged synthetic manifest the runner owns.

### DW-1828: Fail trigger evaluation when execution fails, produces zero runs, or supplies incomplete evidence, including negative-query cases.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_triggers.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Fail trigger evaluation when execution fails, produces zero runs, or supplies incomplete evidence, including negative-query cases. evidence: `.agents/skills/bmad-eval-runner/scripts/run_triggers.py` can score a negative query as passing without proving a successful evaluator run.
status: done 2026-12-03
archived: 2026-12-03
resolution: Require successful and complete evidence for every trigger attempt. Report incomplete queries as failures without scoring their partial observations.

### DW-1829: Validate trigger score thresholds are finite values within the closed interval from zero to one.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: .agents/skills/bmad-eval-runner/scripts/run_triggers.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Validate trigger score thresholds are finite values within the closed interval from zero to one. evidence: `.agents/skills/bmad-eval-runner/scripts/run_triggers.py` accepts out-of-range threshold values, making pass/fail semantics nonsensical.
status: done 2026-12-03
archived: 2026-12-03
resolution: Validate threshold literals in the finite closed interval before running queries, while preserving the original default and inclusive comparison.

### DW-1830: Align nested-projection generated grid identity with the configured view key and entity projection type.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-converge-terminal-outcomes-on-one-producer-boundary (2026-08-16)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md`
reason: summary: Align nested-projection generated grid identity with the configured view key and entity projection type. evidence: Review of generated nested-projection output found the grid lookup identity and target snapshot view key can diverge; the behavior predates Story 9.4 and needs a dedicated generator contract change.
status: done 2026-12-03
archived: 2026-12-03
resolution: Use the generated nested-grid canonical key and CLR type for command targets, row snapshots and reconciliation.
decision: 2026-09-06 Implement the change — Implement the behavior described by DW-1830 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-09-06 Implement the change — Implement the behavior described by DW-1830 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.

### DW-1834: Create the new-item indicator TTL timer only after the per-row occupancy test instead of speculatively before it.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: Add
source_spec: `_bmad-output/implementation-artifacts/spec-9-6-enforce-atomic-per-row-first-wins.md`
reason: summary: Create the new-item indicator TTL timer only after the per-row occupancy test instead of speculatively before it. evidence: Every suppressed `Add` on an active row allocates an `ITimer` plus `TimerState`, burns a generation, and disposes the timer again under `_gate`. Lazy creation would remove the allocation, the `installed` flag, and the whole speculative try/finally, and would also make the armed-stale-timer path unreachable by construction. Not fixed in Story 9.6 because the approved spec's frozen I/O matrix explicitly expects a speculative timer to be created and disposed, so changing it requires renegotiating frozen intent.
status: done 2026-12-03
archived: 2026-12-03
resolution: Check row occupancy after scope reconciliation and before allocating a TTL timer. Verified first-wins, expiry, rollover, late callbacks and failure cleanup.
decision: 2026-08-27 Implement requested change — Implement the behavior requested by DW-1834, update affected contracts and consumers, and add focused regression evidence.

### DW-1835: Reconcile the stale last-wins prose in the FC-NIP row-identity producer contract with shipped first-wins behavior.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: _bmad-output/contracts/fc-nip-row-identity-producer-contract-2026-07-04.md:99
source_spec: `_bmad-output/implementation-artifacts/spec-9-6-enforce-atomic-per-row-first-wins.md`
reason: summary: Reconcile the stale last-wins prose in the FC-NIP row-identity producer contract with shipped first-wins behavior. evidence: `_bmad-output/contracts/fc-nip-row-identity-producer-contract-2026-07-04.md:99,108-110` still states in the present tense that "a repeat `Add(...)` for the same row ... resets the 10s auto-dismiss timer", which is false as of Story 9.6, while its successor-requirements section already states the first-wins rule. The doc guard at `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/FcNipRowIdentityProducerContractTests.cs:69` only checks that the string `first-wins` appears, so the contradiction survives. Left untouched because that section is a dated point-in-time seam verification inside a historical Story 9.1 decision record; a human should decide whether to annotate or supersede it rather than rewrite history.
status: done 2026-12-03
archived: 2026-12-03
resolution: Separate the historical last-wins seam from the shipped first-wins and message replay rules, with shared contract guards.
decision: 2026-08-27 Implement requested change — Implement the behavior requested by DW-1835, update affected contracts and consumers, and add focused regression evidence.

### DW-1836: Document per-row first-wins, indicator suppression, and the re-open conditions on the published DataGrid reference page.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: docs/reference/components/datagrid.md:83-99
source_spec: `_bmad-output/implementation-artifacts/spec-9-6-enforce-atomic-per-row-first-wins.md`
reason: summary: Document per-row first-wins, indicator suppression, and the re-open conditions on the published DataGrid reference page. evidence: `docs/reference/components/datagrid.md:83-99` describes the indicator producer rules including "at most once per accepted `MessageId`" but says nothing about per-row first-wins, the suppression event, or when a row re-opens. The page is not incorrect, only incomplete, so it was not a Story 9.6 blocker; adopters who relied on last-wins get a silent semantic change with no documented note.
status: done 2026-12-03
archived: 2026-12-03
resolution: Document the first-wins row key, the suppression event and digests, the five entry removal triggers, and resolver-specific no-replay behavior. Extend the shared FC-NIP documentation contract fixture.

### DW-1837: Add lane- or component-level coverage that a suppressed publication produces no re-render and no second aria-live announcement.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: FcNewItemIndicatorLaneIntegrationTests
source_spec: `_bmad-output/implementation-artifacts/spec-9-6-enforce-atomic-per-row-first-wins.md`
reason: summary: Add lane- or component-level coverage that a suppressed publication produces no re-render and no second aria-live announcement. evidence: `FcNewItemIndicatorLaneIntegrationTests` and `CounterStoryVerificationTests` drive the real service through a generated grid but only ever use distinct entity keys, so the user-visible consequence of first-wins is proven only at the service and resolver level, never end to end through the rendered grid.
status: done 2026-12-03
archived: 2026-12-03
resolution: Add a generated-grid integration test proving a same-row second publication preserves the first entry without a grid render, polite live-region update, or repeated speech.

### DW-1843: Add executable coverage for agent-builder template conditional evaluation and variable substitution.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: process-template.py
source_spec: `_bmad-output/implementation-artifacts/spec-bump-latest-hexalith-nuget-packages-2.md`
reason: summary: Add executable coverage for agent-builder template conditional evaluation and variable substitution. evidence: The post-baseline `process-template.py` implementation controls all emitted template content, but repository test searches found no fixtures for true, false, nested, malformed-marker, or unresolved-variable behavior.
status: done 2026-12-03
archived: 2026-12-03
resolution: Covered conditionals, nesting, variable substitution, malformed marker reporting and both CLI output modes.

### DW-1844: Add table-driven coverage for agent-builder stateless, memory, and autonomous classification.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: prepass.py
source_spec: `_bmad-output/implementation-artifacts/spec-bump-latest-hexalith-nuget-packages-2.md`
reason: summary: Add table-driven coverage for agent-builder stateless, memory, and autonomous classification. evidence: The post-baseline `prepass.py` classification selects analysis lenses through `is_memory_agent`, but repository test searches found no boundary fixtures that would detect a wrong classification.
status: done 2026-12-03
archived: 2026-12-03
resolution: Added executable fixtures for stateless, memory and autonomous classification and the sanctum lens flag.

### DW-1846: Make the compatibility baseline lifecycle protect patch releases after the first publication on a minor line.

origin: migrated from legacy ledger ("Deferred from: code review of spec-fix-current-release-compatibility-gates (2026-08-25)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
reason: summary: Make the compatibility baseline lifecycle protect patch releases after the first publication on a minor line. evidence: The release policy intentionally compares candidates by major/minor line, so a later `4.2.1` can still validate against `4.1.1` and would not detect removal of API first added in `4.2.0`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Required an earlier stable same-line baseline for nonzero-minor patches, including flagless packaging.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1846, update affected contracts and consumers, and add focused regression evidence.

### DW-1849: Reconcile accepted SemVer build metadata with the package filenames emitted by dotnet pack.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: 4.2.0-review.fixture+build.7
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Reconcile accepted SemVer build metadata with the package filenames emitted by dotnet pack. evidence: A real pack of version `4.2.0-review.fixture+build.7` emitted a filename without `+build.7`, while preparation and candidate verification search for the raw version in the filename, so an accepted version cannot complete the production preparation path.
status: done 2026-12-03
archived: 2026-12-03
resolution: Use NuGet-normalized archive names but verify and seal the exact local version. Preserve the AD-19 publication boundary.
decision: 2026-09-06 Implement the change — Implement the behavior described by DW-1849 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.
decision: 2026-09-06 Implement the change — Implement the behavior described by DW-1849 at its recorded touchpoint, update affected contracts and consumers, and add focused regression evidence.

### DW-1859: Bind intentional-major-break compatibility suppressions to an actual major-version transition.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: eng/release_compatibility.py
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Bind intentional-major-break compatibility suppressions to an actual major-version transition. evidence: `eng/release_compatibility.py` validates the `intentional-major-break` reason and target/expiry ordering but never proves the candidate crosses a major boundary, so a minor release can suppress a breaking ApiCompat diagnostic under the major-break policy.
status: done 2026-12-03
archived: 2026-12-03
resolution: Require intentional-major-break assertions to target the candidate's next major-opening line relative to the validated published baseline. Retain expiry, baseline, and ledger/XML parity requirements.

### DW-1863: Reconcile projection-grid header styling with the Fluent UI rc.5 rendered markup.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: fc-projection.cs
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Reconcile projection-grid header styling with the Fluent UI rc.5 rendered markup. evidence: The rc.5 verified snapshot no longer emits `class="column-header"`, while `fc-projection.css` still applies header padding only through `th.column-header`; the intended projection-header padding therefore has no matching element.
status: done 2026-12-03
archived: 2026-12-03
resolution: Restore density and overflow styles on actual generated Fluent headers without styling nested headers. Verified in Chromium, Firefox, and WebKit.

### DW-1865: Make skip-link tests prove same-document fragment targets.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Make skip-link tests prove same-document fragment targets. evidence: The current bUnit selectors accept any href ending in `#fc-main-content` or `#fc-nav`, including an off-origin or wrong-path URL. Tests claiming to prove shell skip targets should assert the target URI remains on the current document.
status: done 2026-12-03
archived: 2026-12-03
resolution: Resolve both rendered skip links against the application base and check their unique, focusable targets before and after navigation.

### DW-1866: Assert generated grids settle their loading state instead of removing it from snapshots.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: CounterStoryVerificationTests
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Assert generated grids settle their loading state instead of removing it from snapshots. evidence: `CounterStoryVerificationTests` deletes `loading="true"` before snapshot verification, so a grid permanently stuck in loading produces the same snapshot as a settled grid. The test should wait for and assert the settled state before normalization.
status: done 2026-12-03
archived: 2026-12-03
resolution: Verify the rendered grid has settled before snapshotting the same render. Existing golden markup is unchanged.

### DW-1868: Bound the cost and volume of the strict commit-scope report.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 5)"), 2026-08-27
location: baseline..candidate
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Bound the cost and volume of the strict commit-scope report. evidence: `collect_commit_scope_evidence` runs one `git diff-tree` subprocess per non-merge commit in `baseline..candidate` with no cap on range size, and `main` prints the entire commit-scope notice to stdout on every run including failures. A long-lived baseline yields hundreds of subprocesses and a report longer than the failure it explains; there is no `--quiet` or `--limit`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Batch strict commit path collection in one Git process. Bound text previews while retaining complete JSON and fail-closed classification.

### DW-1930: No automated FrontComposer test pins Release AppHost MSBuild graph to EventStore Aspire 3.102.0 with zero EventStore project edges.

origin: migrated from legacy ledger (""), 2026-09-05
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs
source_spec: `_bmad-output/implementation-artifacts/spec-bump-latest-submodules-and-hexalith-packages.md`
reason: `CiGovernanceTests` asserts the catalog `HexalithEventStoreVersion` and project condition shape only; prior EventStore bumps relied on the manual `msbuild -getItem` evaluation recorded in the spec. Add a governance fact that pins the Release AppHost graph to the EventStore Aspire 3.102.0 package with zero EventStore project edges.
status: done 2026-12-03
archived: 2026-12-03
resolution: Pin the package-only Release EventStore graph to the selected catalog version and verify there are no direct or transitive EventStore project references.

### DW-1932: Drop-published `StaticWebAssetEndpoint` matching may miss items whose Identity is a route rather than a nuget path.

origin: migrated from legacy ledger (""), 2026-09-05
location: src/Hexalith.FrontComposer.UI/DropPublishedFrontComposerAssemblies.targets
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-pact-provider-reconciliation-2.md`
reason: This unverified issue would be medium severity if confirmed. Settle it by inspecting a failing `GenerateStaticWebAssetsDevelopmentManifest` item Identity on Windows or in a nested portal and verify that route-shaped identities are matched correctly.
status: done 2026-12-03
archived: 2026-12-03
resolution: Join packaged endpoint files to published asset metadata without deleting same-route source endpoints. Verified with MSBuild regression and the Debug UI manifest.

### DW-1991: Record an incident when verification of a restored release manifest fails.

origin: migrated from legacy ledger (Deferred from review of release evidence outputs — 2026-11-23)
source_spec: `spec-five-deferred-release-evidence-followups.md`
reason: The existing `cmd_verify_prepared` passes `post-restore-verification` to `_record_incident`, and `_PARTIAL_PUBLISH_PHASES` rejects that value. Align the producer with the release evidence phase contract and verify that the failure path preserves the resulting incident.
status: done 2026-12-03
archived: 2026-12-03
resolution: Use the existing post-seal-verification incident phase, preserving the forensic file and a bounded seal identifier in the durable log.

### DW-1992: Preserve unowned legacy help CSVs during the earlier merge-help migration.

origin: migrated from legacy ledger (Deferred from: DW-1820 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1820-verify-legacy-installer-ownership.md`
reason: A scratch run of the existing merge-help-csv.py step removed an unregistered legacy CSV without migrating its custom row, before recursive cleanup could reject missing installer ownership. This separate merge step predates DW-1820.
status: done 2026-12-03
archived: 2026-12-03
resolution: Keep unverified legacy help files untouched by registry merge and let the existing ownership guard control cleanup.

### DW-1995: Publish fresh sanctum scaffolding after all copies and writes succeed.

origin: migrated from legacy ledger (Deferred from: DW-1822 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1822-validate-existing-sanctum.md`
reason: The initializer already populated the final directory incrementally. A later source or I/O error can leave a partial directory requiring manual repair.
status: done 2026-12-03
archived: 2026-12-03
resolution: Build a complete private tree before atomic publication, index staged references, and preserve existing populated memory on collisions.

### DW-1993: Reject ambiguous duplicate case ID properties in raw eval manifests.

origin: migrated from legacy ledger (Deferred from: DW-1825 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1825-validate-eval-case-ids.md`
reason: The existing JSON decoder silently keeps the last id member of one object before row-level policy runs. A separate raw decoding change needs a deliberate duplicate-property contract.
status: done 2026-12-03
archived: 2026-12-03
resolution: Reject duplicate decoded case id and top-level wrapper cases members before selection or adapter work, without changing unrelated JSON field decoding.

### DW-1994: Require Read-based trigger evidence to identify a file in the exact synthetic skill directory.

origin: migrated from legacy ledger (Deferred from: DW-1828 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1828-require-complete-trigger-evidence.md`
reason: The existing trigger detector checks whether the generated name occurs anywhere in a Read path. A separate detection-precision fix should resolve adapter-relative paths against the current query workspace.
status: done 2026-12-03
archived: 2026-12-03
resolution: Score Read evidence only for the staged manifest in the original query workspace, while preserving explicit skill-tool evidence.

### DW-714: Story 11.1 — ledger reconciliation, duplicate/superseded markers, and owner tightening.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.1** — ledger reconciliation, duplicate/superseded markers, and owner tightening.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-715: Story 11.2 — diagnostic registry, documentation governance, HFCM strategy, docs slug/schema/sample validation, and compatibility suppression policy.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.2** — diagnostic registry, documentation governance, HFCM strategy, docs slug/schema/sample validation, and compatibility suppression policy.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-716: Story 11.3 — CLI migration tooling, IDE parity, manifest parsing, path normalization, sidecar, and help/README edge cases.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.3** — CLI migration tooling, IDE parity, manifest parsing, path normalization, sidecar, and help/README edge cases.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-717: Story 11.4 — drift detection, source-generator coverage, metadata-drift tests, performance coverage, and deterministic generated-output safeguards.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.4** — drift detection, source-generator coverage, metadata-drift tests, performance coverage, and deterministic generated-output safeguards.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-718: Story 11.5 — MCP schema negotiation, skill corpus, agent contract, fingerprint, tenant-scope, and schema-rejection hardening.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.5** — MCP schema negotiation, skill corpus, agent contract, fingerprint, tenant-scope, and schema-rejection hardening.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-719: Story 11.6 — shell UX, accessibility, visual/localization/RTL, sample-domain, and customization-gradient follow-ups.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.6** — shell UX, accessibility, visual/localization/RTL, sample-domain, and customization-gradient follow-ups.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-720: Story 11.7 — EventStore reliability, realtime behavior, telemetry/exporter guidance, CI/release governance, and release-readiness blockers.

origin: migrated from legacy ledger ("Backlog Routing Status (2026-05-10)"), 2026-08-27
location: n/a
reason: **Story 11.7** — EventStore reliability, realtime behavior, telemetry/exporter guidance, CI/release governance, and release-readiness blockers.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Backlog Routing Status line only summarized the historical Story 11 owner route. Individual work remains tracked under its own ID.

### DW-721: Story 12.1 — ledger marker parity and the Epic 11 top-level status decision.

origin: migrated from legacy ledger ("Release Certification Routing Status (2026-05-13)"), 2026-08-27
location: n/a
reason: **Story 12.1** — ledger marker parity and the Epic 11 top-level status decision.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Release Certification Routing Status line only summarized the historical Story 12 owner route. story-12-2-split-row-handoff.md preserves the original routing context without closing any individual work.

### DW-722: Story 12.2 — MCP/Story 11.5 row-state reconciliation and contract snapshot decisions.

origin: migrated from legacy ledger ("Release Certification Routing Status (2026-05-13)"), 2026-08-27
location: n/a
reason: **Story 12.2** — MCP/Story 11.5 row-state reconciliation and contract snapshot decisions.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Release Certification Routing Status line only summarized the historical Story 12 owner route. story-12-2-split-row-handoff.md preserves the original routing context without closing any individual work.

### DW-723: Story 12.3 — provider-backed pending-command status release gating.

origin: migrated from legacy ledger ("Release Certification Routing Status (2026-05-13)"), 2026-08-27
location: n/a
reason: **Story 12.3** — provider-backed pending-command status release gating.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Release Certification Routing Status line only summarized the historical Story 12 owner route. story-12-2-split-row-handoff.md preserves the original routing context without closing any individual work.

### DW-724: Story 12.4 — trusted release evidence dry-run validation.

origin: migrated from legacy ledger ("Release Certification Routing Status (2026-05-13)"), 2026-08-27
location: n/a
reason: **Story 12.4** — trusted release evidence dry-run validation.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Release Certification Routing Status line only summarized the historical Story 12 owner route. story-12-2-split-row-handoff.md preserves the original routing context without closing any individual work.

### DW-725: Story 12.5 — manual accessibility and stakeholder acceptance evidence.

origin: migrated from legacy ledger ("Release Certification Routing Status (2026-05-13)"), 2026-08-27
location: n/a
reason: **Story 12.5** — manual accessibility and stakeholder acceptance evidence.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this migrated Release Certification Routing Status line only summarized the historical Story 12 owner route. story-12-2-split-row-handoff.md preserves the original routing context without closing any individual work.

### DW-726: Unresolved owned row: `Reconciliation: Row: DW-####; Owner: Story 11.x; Related: Story 11.y; Evidence: repo-relative path or source labels.`

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Unresolved owned row: `Reconciliation: Row: DW-####; Owner: Story 11.x; Related: Story 11.y; Evidence: repo-relative path or source labels.`
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-727: Resolved preserved row: `Reconciliation: Row: DW-####; Resolved YYYY-MM-DD; Evidence: repo-relative path or source labels; Original review source/date preserved.`

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Resolved preserved row: `Reconciliation: Row: DW-####; Resolved YYYY-MM-DD; Evidence: repo-relative path or source labels; Original review source/date preserved.`
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-728: Duplicate alias row: `Reconciliation: Row: DW-####; Duplicate of DEF-...; Evidence: repo-relative path or source labels; Alias preserves original source row.`

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Duplicate alias row: `Reconciliation: Row: DW-####; Duplicate of DEF-...; Evidence: repo-relative path or source labels; Alias preserves original source row.`
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-729: Non-action row: `Reconciliation: Row: DW-####; Non-action decision YYYY-MM-DD; Decision owner: Story 11.1 reconciliation; Rationale: existing row records no active fix required; Evidence: repo-relative path or source labels.`

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Non-action row: `Reconciliation: Row: DW-####; Non-action decision YYYY-MM-DD; Decision owner: Story 11.1 reconciliation; Rationale: existing row records no active fix required; Evidence: repo-relative path or source labels.`
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-730: Split or ambiguity row: `Split parent` or `Needs Product/Architecture decision` must include an ambiguity/evidence-gap note before later implementation work proceeds.

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Split or ambiguity row: `Split parent` or `Needs Product/Architecture decision` must include an ambiguity/evidence-gap note before later implementation work proceeds.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-731: Story 12.2+ Final classification row: `Reconciliation: Row: DW-####; Final classification YYYY-MM-DD: <bucket>; Decision owner: <named story or release artifact>; ...` where `<bucket>` is one of `resolved` (counted as `resolved-preserved` in the Reconciliation Summary), `accepted-constraint`, `split-to-named-story`, or `superseded-preserved`. Used by release-certification stories (Story 12.x onward) when reclassifying previously-routed rows. The bucket token `resolved` is an alias of summary-table bucket `resolved-preserved`; both refer to the same disposition.

origin: migrated from legacy ledger ("Marker Examples"), 2026-08-27
location: n/a
reason: Story 12.2+ Final classification row: `Reconciliation: Row: DW-####; Final classification YYYY-MM-DD: <bucket>; Decision owner: <named story or release artifact>; ...` where `<bucket>` is one of `resolved` (counted as `resolved-preserved` in the Reconciliation Summary), `accepted-constraint`, `split-to-named-story`, or `superseded-preserved`. Used by release-certification stories (Story 12.x onward) when reclassifying previously-routed rows. The bucket token `resolved` is an alias of summary-table bucket `resolved-preserved`; both refer to the same disposition.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the migration imported an illustrative Marker Examples entry, not a work item.

### DW-732: **DEF-9-4-C1** — Synthesized titles with PascalCase splits and ID-prefix duplication [~65 stubs: HFC0001, HFC1013, HFC1601, HFC2004, HFC2005, HFC2007, HFC2010–2019, HFC2100–2121, HFC4001] — already tracked as DEF-9-4-A16; reaffirmed in chunk C. Mechanical title authoring deferred to Story 9-5 prose pass. Sources: blind+edge. Reconciliation: Row: DW-0001; Duplicate of DEF-9-4-A16; Evidence: source labels: blind+edge; Alias preserves original source row.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-diagnostic-id-system-and-deprecation-policy — chunk C (2026-05-10)"), 2026-08-27
location: n/a
reason: **DEF-9-4-C1 — Synthesized titles with PascalCase splits and ID-prefix duplication** [~65 stubs: HFC0001, HFC1013, HFC1601, HFC2004, HFC2005, HFC2007, HFC2010–2019, HFC2100–2121, HFC4001] — already tracked as DEF-9-4-A16; reaffirmed in chunk C. Mechanical title authoring deferred to Story 9-5 prose pass. Sources: blind+edge. Reconciliation: Row: DW-0001; Duplicate of DEF-9-4-A16; Evidence: source labels: blind+edge; Alias preserves original source row.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1388 (legacy DEF-9-4-A16). The September archive records the disposition of diagnostic title authoring.

### DW-733: **DEF-9-4-C2** — `relatedIds: []` empty for every entry [all 106 stubs] — already tracked in chunk-A deferred. Concrete relations to seed: HFC1037/1040/1044 (duplicate-override family), HFC1058 (drift sample), HFC2015–2019 (tenant-context family), HFC0001 ↔ ColumnFilters consumer side. Authoring task for Story 9-5. Sources: blind+auditor. Reconciliation: Row: DW-0002; Duplicate of DEF-9-4-A5; Evidence: source labels: blind+auditor; Alias preserves original source row.

origin: migrated from legacy ledger ("Deferred from: code review of 9-4-diagnostic-id-system-and-deprecation-policy — chunk C (2026-05-10)"), 2026-08-27
location: n/a
reason: **DEF-9-4-C2 — `relatedIds: []` empty for every entry** [all 106 stubs] — already tracked in chunk-A deferred. Concrete relations to seed: HFC1037/1040/1044 (duplicate-override family), HFC1058 (drift sample), HFC2015–2019 (tenant-context family), HFC0001 ↔ ColumnFilters consumer side. Authoring task for Story 9-5. Sources: blind+auditor. Reconciliation: Row: DW-0002; Duplicate of DEF-9-4-A5; Evidence: source labels: blind+auditor; Alias preserves original source row.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1377 (legacy DEF-9-4-A5). The September archive records the diagnostic-registry.json evidence for relatedIds.

### DW-795: HFC1069 redaction precedence position not documented in spec precedence table [`_bmad-output/implementation-artifacts/9-1-build-time-drift-detection.md`] — Spec precedence table (1-10) does not assign a number for redaction failure; Story 9-4 owns final governance. Source: auditor. Reconciliation: Row: DW-0064; Accepted constraint 2026-05-14; Decision owner: FrontComposer diagnostic governance maintainers; Evidence: `DriftDiagnosticRedactionTests.RedactionFailure_EmitsRedactionFallbackDiagnostic_AndSuppressesOriginal`, HFC1069 redaction tests, and `_bmad-output/implementation-artifacts/11-2-diagnostic-registry-and-documentation-governance-follow-ups.md`; Likelihood: low; Impact: low; Release risk: low because executable tests pin redaction precedence; Downstream impact: narrative/spec precedence documentation can lag without changing fail-closed behavior; Expiry/review trigger: next diagnostic docs regeneration or HFC1069 precedence-text edit; Previous owner was Story 11.2.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: _bmad-output/implementation-artifacts/9-1-build-time-drift-detection.md
reason: **DEF-9-1A-10 — HFC1069 redaction precedence position not documented in spec precedence table** [`_bmad-output/implementation-artifacts/9-1-build-time-drift-detection.md`] — Spec precedence table (1-10) does not assign a number for redaction failure; Story 9-4 owns final governance. Source: auditor. Reconciliation: Row: DW-0064; Accepted constraint 2026-05-14; Decision owner: FrontComposer diagnostic governance maintainers; Evidence: `DriftDiagnosticRedactionTests.RedactionFailure_EmitsRedactionFallbackDiagnostic_AndSuppressesOriginal`, HFC1069 redaction tests, and `_bmad-output/implementation-artifacts/11-2-diagnostic-registry-and-documentation-governance-follow-ups.md`; Likelihood: low; Impact: low; Release risk: low because executable tests pin redaction precedence; Downstream impact: narrative/spec precedence documentation can lag without changing fail-closed behavior; Expiry/review trigger: next diagnostic docs regeneration or HFC1069 precedence-text edit; Previous owner was Story 11.2.
status: done 2026-12-03
archived: 2026-12-03
resolution: Superseded by _bmad-output/contracts/fc-drift-detection-baseline-contract-2026-06-05.md. DriftDiagnosticRedactionTests.RedactionFailure_EmitsRedactionFallbackDiagnostic_AndSuppressesOriginal pins HFC1069 precedence over HFC1065 and HFC1066.
decision: 2026-11-29 Skipped. The live drift baseline contract already documents that HFC1069 suppresses HFC1065 and HFC1066. Existing redaction tests pin the precedence.

### DW-807: `SchemaFingerprintCrossPackageTests` State row split on `|` brittle to future pipe-bearing payloads [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaFingerprintCrossPackageTests.cs:1190-1201`] — Future enum value containing `|` would silently split rows. C# enum identifier rules disallow `|` today. Owner: Revisit if cell format ever changes. Sources: edge. Reconciliation: Row: DW-0076; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate chunk 4 (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaFingerprintCrossPackageTests.cs:1190-1201
reason: **DEF-CK4-10 — `SchemaFingerprintCrossPackageTests` State row split on `|` brittle to future pipe-bearing payloads** [`tests/Hexalith.FrontComposer.Mcp.Tests/Schema/SchemaFingerprintCrossPackageTests.cs:1190-1201`] — Future enum value containing `|` would silently split rows. C# enum identifier rules disallow `|` today. **Owner:** Revisit if cell format ever changes. Sources: edge. Reconciliation: Row: DW-0076; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: SchemaFingerprintCrossPackageTests.LifecycleCatalog_StateEnumValues_MatchMcpLifecycleStateNames now rejoins the State cell before comparing it with the canonical names.
decision: 2026-11-29 Skipped. The current catalog test rejoins the State cell and compares it with the canonical state names. The documented format-change trigger has not occurred.

### DW-819: Group B deferred-list note misdescribes path-truncation marker length budget [`_bmad-output/implementation-artifacts/8-6a-schema-negotiation-runtime-gate.md:258`] — Group B note implies prior marker was single `…`; verified via `git show b115e11` that prior code already used `"..."` (3 ASCII dots), so marker length was always +3. Only surrogate-pair adjustment changed. Documentation accuracy only. Owner: Doc cleanup pass. Sources: auditor. Reconciliation: Row: DW-0088; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group C (2026-05-05)"), 2026-08-27
location: _bmad-output/implementation-artifacts/8-6a-schema-negotiation-runtime-gate.md:258
reason: **DEF-C4 — Group B deferred-list note misdescribes path-truncation marker length budget** [`_bmad-output/implementation-artifacts/8-6a-schema-negotiation-runtime-gate.md:258`] — Group B note implies prior marker was single `…`; verified via `git show b115e11` that prior code already used `"..."` (3 ASCII dots), so marker length was always +3. Only surrogate-pair adjustment changed. Documentation accuracy only. **Owner:** Doc cleanup pass. Sources: auditor. Reconciliation: Row: DW-0088; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.2 diagnostic/docs governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.2 diagnostic/docs governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Commit 06e361db removed the incorrect Group B note. Current truncation tests cover the three-ASCII-dot marker and surrogate boundaries.
decision: 2026-11-29 Skipped. Commit 06e361db deleted the obsolete note. The old and current marker is three ASCII dots, and current truncation tests cover its length and surrogate boundaries.

### DW-828: `CompilationHelper.ParseProjection`/`ParseCommand` test infrastructure not in 8-6 diff [`tests/Hexalith.FrontComposer.SourceTools.Tests/Transforms/SchemaFingerprintTransformTests.cs`,`tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/McpManifestEmitterTests.cs`] — Helper exists in repo from earlier stories; review noted reference but it is pre-existing infrastructure and not in scope. Owner: SourceTools test-helper consolidation. Sources: blind. Reconciliation: Row: DW-0097; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6-schema-versioning-and-multi-surface-abstraction (2026-05-05)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Transforms/SchemaFingerprintTransformTests.cs
reason: **DEF-1 — `CompilationHelper.ParseProjection`/`ParseCommand` test infrastructure not in 8-6 diff** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Transforms/SchemaFingerprintTransformTests.cs`,`tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/McpManifestEmitterTests.cs`] — Helper exists in repo from earlier stories; review noted reference but it is pre-existing infrastructure and not in scope. **Owner:** SourceTools test-helper consolidation. Sources: blind. Reconciliation: Row: DW-0097; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: The named fingerprint and emitter tests already use the shared CompilationHelper. Commit 6a3c2020535b1afc4dc59c1076d00161b196ee73 adds focused helper coverage.
decision: 2026-11-29 Skipped. The named tests use the shared helpers that predate Story 8.6. Shared test-helper coverage landed in 6a3c2020.

### DW-852: `EmitStringDictionary` does not null-check `values` [`src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs`] — Producer-side `McpParameterDescriptor.BadgeMappings` defaults to empty dictionary in primary ctor, so safe today. NRE-prone if a producer ever passes null. Owner: Defensive cleanup. Sources: blind. Reconciliation: Row: DW-0121; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents (2026-05-03)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs
reason: **DF8.4-3 — `EmitStringDictionary` does not null-check `values`** [`src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs`] — Producer-side `McpParameterDescriptor.BadgeMappings` defaults to empty dictionary in primary ctor, so safe today. NRE-prone if a producer ever passes null. **Owner:** Defensive cleanup. Sources: blind. Reconciliation: Row: DW-0121; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.4 SourceTools/schema-fingerprint follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.4 SourceTools/schema-fingerprint follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: McpManifestEmitter gets the dictionary only from McpParameterDescriptorModel, which normalizes null to an empty ordinal dictionary.
decision: 2026-11-24 Skipped. The only emitter caller receives a non-null map from McpParameterDescriptorModel, which already normalizes null input to an empty ordinal dictionary.

### DW-906: Aria-live / `role="alert"` assertion on `FluentMessageBar` warning [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/`] — Defense-in-depth: spec wording "screen readers receive the warning" (T7). Currently relies on Fluent UI Blazor intrinsic behavior. Owner: Add to bUnit suite alongside DF15. Sources: A39. Reconciliation: Row: DW-0175; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/
reason: **DF26 — Aria-live / `role="alert"` assertion on `FluentMessageBar` warning** [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/Authorization/`] — Defense-in-depth: spec wording "screen readers receive the warning" (T7). Currently relies on Fluent UI Blazor intrinsic behavior. **Owner:** Add to bUnit suite alongside DF15. Sources: A39. Reconciliation: Row: DW-0175; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Story 13.3 superseded the old FluentMessageBar warning with focusable linked denial semantics. CommandRendererWrapperIntegrationTests covers denial both on submit (ProtectedGeneratedForm_AllowedThenDeniedAtSubmit_ReplacesControlsAndFocusesTheDenialOnce) and after a forbidden dispatch (GeneratedFormDispatchForbiddenReplacesControlsAndFocusesDeniedHeading).
decision: 2026-11-29 Skipped. Story 13.3 replaced the warning with focusable, linked denial semantics covered by generated UI tests.

### DW-918: `ITenantScopedManifestGate` lacks "no tools" enumeration test [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/ITenantScopedManifestGate.cs`] — AC15 demands "returns no tools when context invalid" but only `TenantContextResult` is exposed; no enumeration adapter. Owner: Epic 8 (MCP server / tool enumeration). Sources: A21. Reconciliation: Row: DW-0187; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-3-command-authorization-policies (Pass 3, 2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/ITenantScopedManifestGate.cs
reason: **D7 — `ITenantScopedManifestGate` lacks "no tools" enumeration test** [`src/Hexalith.FrontComposer.Shell/Infrastructure/Tenancy/ITenantScopedManifestGate.cs`] — AC15 demands "returns no tools when context invalid" but only `TenantContextResult` is exposed; no enumeration adapter. **Owner:** Epic 8 (MCP server / tool enumeration). Sources: A21. Reconciliation: Row: DW-0187; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.6 Shell/sample/accessibility follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.6 Shell/sample/accessibility follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: McpSecurityGovernanceTests.SdkCallerWithoutUsableIdentityCannotTellARegisteredToolFromAnAbsentOne asserts that list-tools is empty with registered tools when tenant claims or HTTP context are absent.
decision: 2026-11-29 Skipped. The current MCP SDK handler test verifies a caller missing its tenant sees an empty tool list even with registered tools.

### DW-930: Lessons L01/L03/L06/L07/L08/L10 traceability annotations [`tests/.../`] — Spec references lessons but tests are not annotated with `[Trait("Lesson", "Lxx")]`. Process polish only. Owner: Future test-governance pass. Sources: B53. Reconciliation: Row: DW-0199; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-1-oidc-saml-authentication-integration (2026-05-01)"), 2026-08-27
location: tests/.../
reason: **D5 — Lessons L01/L03/L06/L07/L08/L10 traceability annotations** [`tests/.../`] — Spec references lessons but tests are not annotated with `[Trait("Lesson", "Lxx")]`. Process polish only. **Owner:** Future test-governance pass. Sources: B53. Reconciliation: Row: DW-0199; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: no test traits are required solely to preserve the retired story’s lesson numbering. Current behavior remains tested, including L03’s fail-closed claim handling in TenantContextValidationMatrixTests.TryGetContext_InvalidTenantOrUser_FailsClosed.
decision: 2026-11-29 Skipped. The original story was retired. Four of its six lesson IDs concern story authoring and have no truthful test mapping.

### DW-940: Carryover W2/W3/W7 relocations (originally `Owner: Story 6-6`) — Relocations applied to the deferred-work entries below: W2 (generic-closure constraint analyzer for `AddViewOverride`) → Story 9-1 (build-time drift detection) or 9-4 (analyzer governance); W3 (`Context.DefaultBody` lambda captures stale snapshot — analyzer/generation-token check) → Story 9-1 or 9-4; W7 (`Context.FieldRenderer` unknown-field contract docs) → Story 9-5 (Diataxis docs site). Story 6-6 ACs do not include them; relocation reflects the fact that 6-6 scope is diagnostics catalog + boundaries, not generator-emit governance or contract docs. Reconciliation: Row: DW-0209; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: section: code review of 6-6-build-time-validation-error-boundaries-and-diagnostics (2026-05-01).

origin: migrated from legacy ledger ("Deferred from: code review of 6-6-build-time-validation-error-boundaries-and-diagnostics (2026-05-01)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **D6 — Carryover W2/W3/W7 relocations (originally `Owner: Story 6-6`)** — Relocations applied to the deferred-work entries below: **W2** (generic-closure constraint analyzer for `AddViewOverride`) → Story 9-1 (build-time drift detection) or 9-4 (analyzer governance); **W3** (`Context.DefaultBody` lambda captures stale snapshot — analyzer/generation-token check) → Story 9-1 or 9-4; **W7** (`Context.FieldRenderer` unknown-field contract docs) → Story 9-5 (Diataxis docs site). Story 6-6 ACs do not include them; relocation reflects the fact that 6-6 scope is diagnostics catalog + boundaries, not generator-emit governance or contract docs. Reconciliation: Row: DW-0209; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: section: code review of 6-6-build-time-validation-error-boundaries-and-diagnostics (2026-05-01).
status: done 2026-12-03
archived: 2026-12-03
resolution: Historical routing memo only. DW-942, DW-943 and DW-947 track and record the disposition of the three distinct follow-ups.
decision: 2026-11-25 Skipped. The requested routing is historical and already recorded. DW-942, DW-943, and DW-947 track the actionable work.

### DW-957: "No runtime registry, template registration, DI-per-domain renderer, or custom component hook" negative tests are absent (T10 sub-bullet) — writing tests that prove a negative against an entire architectural surface is high-cost / low-ROI; the constraint is verifiable via static code review and is enforced primarily by the explicit absence of new DI registrations in this diff. Re-introduce the obligation when Story 6-3 / 6-4 surfaces start adding registry-shaped types. Reconciliation: Row: DW-0226; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-1-level-1-annotation-overrides (2026-04-29).

origin: migrated from legacy ledger ("Deferred from: code review of 6-1-level-1-annotation-overrides (2026-04-29)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **F22 — "No runtime registry, template registration, DI-per-domain renderer, or custom component hook" negative tests are absent** (T10 sub-bullet) — writing tests that prove a negative against an entire architectural surface is high-cost / low-ROI; the constraint is verifiable via static code review and is enforced primarily by the explicit absence of new DI registrations in this diff. Re-introduce the obligation when Story 6-3 / 6-4 surfaces start adding registry-shaped types. Reconciliation: Row: DW-0226; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 6-1-level-1-annotation-overrides (2026-04-29).
status: done 2026-12-03
archived: 2026-12-03
resolution: Superseded by the documented customization gradient. Level 1 remains generated output and the Shell deliberately supports explicit runtime registrations for the higher levels.
decision: 2026-11-25 Skipped. The historical requirement described Level 1 in isolation. The current shell deliberately includes registries for Levels 2 through 4, so the original surface-wide negative test no longer represents the architecture.

### DW-959: ETag cache write race: telemetry `cache_outcome=miss` may diverge from served payload under concurrent writes [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:39-58, 85`] — Pass-1 decision: accept eventual consistency (option b). Race window is small and observability-only; the served payload is correct. Re-tagging the activity at end-of-method based on resolved entry is the future fix if operator dashboards report confusion. Story 9-4 governance/AOT cleanup may revisit. Reconciliation: Row: DW-0228; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:39-58, 85.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:39-58
reason: **F11 — ETag cache write race: telemetry `cache_outcome=miss` may diverge from served payload under concurrent writes** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:39-58, 85`] — Pass-1 decision: accept eventual consistency (option b). Race window is small and observability-only; the served payload is correct. Re-tagging the activity at end-of-method based on resolved entry is the future fix if operator dashboards report confusion. Story 9-4 governance/AOT cleanup may revisit. Reconciliation: Row: DW-0228; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:39-58, 85.
status: done 2026-12-03
archived: 2026-12-03
resolution: EventStoreQueryClient captures one cache result for telemetry and response selection, with a separate served-from-cache result flag.
decision: 2026-11-25 Skipped. The query uses a single captured cache entry for both lookup telemetry and any cached response. The result separately reports whether it was served from cache.

### DW-965: Outer catch overwrites inner failure tag with wrapping exception type [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:200-210`] — `ProjectionSchemaMismatchException` outer catch tags `failure_category=ProjectionSchemaMismatchException` overwriting inner `JsonException`/`InvalidOperationException` cause. Operators see only the wrapping type. Defer to diagnostic-catalog tightening. Reconciliation: Row: DW-0234; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:200-210.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:200-210
reason: **F42 — Outer catch overwrites inner failure tag with wrapping exception type** [`src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:200-210`] — `ProjectionSchemaMismatchException` outer catch tags `failure_category=ProjectionSchemaMismatchException` overwriting inner `JsonException`/`InvalidOperationException` cause. Operators see only the wrapping type. Defer to diagnostic-catalog tightening. Reconciliation: Row: DW-0234; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs:200-210.
status: done 2026-12-03
archived: 2026-12-03
resolution: EventStoreQueryClient keeps the parser failure tag in its outer catch. EventStoreTelemetryTests.MalformedQueryJsonKeepsResponseDetailOutOfDiagnostics pins the original category.
decision: 2026-11-25 Skipped. The outer query catch already preserves the underlying cause set by the fresh HTTP 200 schema parser. DW-964 verifies that wrapping behavior.

### DW-967: `BoundCategory` returns null for inputs producing zero sanitized chars [`FrontComposerTelemetry.cs:130-145`] — `SetFailure(null)` returns silently without status. Real risk theoretical for type names; cosmetic edge. Reconciliation: Row: DW-0236; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: FrontComposerTelemetry.cs:130-145.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: FrontComposerTelemetry.cs:130-145
reason: **F44 — `BoundCategory` returns null for inputs producing zero sanitized chars** [`FrontComposerTelemetry.cs:130-145`] — `SetFailure(null)` returns silently without status. Real risk theoretical for type names; cosmetic edge. Reconciliation: Row: DW-0236; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: FrontComposerTelemetry.cs:130-145.
status: done 2026-12-03
archived: 2026-12-03
resolution: FrontComposerTelemetry.SanitizeBounded emits a sanitized character for nonblank input. Null and whitespace remain intentional absent values.
decision: 2026-11-25 Skipped. All nonblank input now produces at least one sanitized character. Null and whitespace still intentionally represent an absent category.

### DW-976: Generated baseline scanner FP risk on Verify snapshots referencing provider names [`InfrastructureGovernanceTests.cs:ScanGeneratedBaselines`] — No current snapshot references provider namespaces; tighten matcher to `using` line discipline if/when Verify fixtures legitimately quote them. Reconciliation: Row: DW-0245; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: InfrastructureGovernanceTests.cs:ScanGeneratedBaselines.

origin: migrated from legacy ledger ("Deferred from: code review of 5-6-build-time-infrastructure-enforcement-and-observability — Pass-1 follow-up (2026-04-27 bmad-code-review)"), 2026-08-27
location: InfrastructureGovernanceTests.cs:ScanGeneratedBaselines
reason: **F53 — Generated baseline scanner FP risk on Verify snapshots referencing provider names** [`InfrastructureGovernanceTests.cs:ScanGeneratedBaselines`] — No current snapshot references provider namespaces; tighten matcher to `using` line discipline if/when Verify fixtures legitimately quote them. Reconciliation: Row: DW-0245; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC12, AC23, AC29, AC34; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: InfrastructureGovernanceTests.cs:ScanGeneratedBaselines.
status: done 2026-12-03
archived: 2026-12-03
resolution: InfrastructureGovernance.ScanGeneratedBaselines now delegates to ContainsNamespaceUse, which restricts the snapshot scan to line prefixes for using and global using rather than blanket substrings. This is the requested line-based narrowing, not a syntax parse.
decision: 2026-11-25 Skipped. The snapshot check already examines using directives. A separate scanner checks generated C# directly and no current snapshot exhibits the proposed false positive.

### DW-986: `BadgeCountChangedArgs` property-shadowing pattern

origin: migrated from legacy ledger ("Deferred from: code review of 3-7-command-palette-e2e-and-scorer-bench (2026-04-25 bmad-code-review)"), 2026-08-27
location: src/Hexalith.FrontComposer.Contracts/Badges/BadgeCountChangedArgs.cs:781-786
reason: **`BadgeCountChangedArgs` property-shadowing pattern** [`src/Hexalith.FrontComposer.Contracts/Badges/BadgeCountChangedArgs.cs:781-786`] — Blind Hunter flagged as Critical structural-equality break, but the C# 12 idiom `record Foo(Type X) { public Type X { get; init; } = X ?? throw ...; }` is the documented canonical pattern for adding validation to record positional parameters (the explicit `init` body initializer references the primary-ctor parameter, not the property). Runtime behaviour change (null-now-throws) is captured separately as Patch P13/P14 — defer the structural concern. Reconciliation: Row: DW-0255; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the original review concern was rejected. The sealed BadgeCountChangedArgs positional record retains synthesized equality and initializes its property with the null guard.
decision: 2026-11-25 Skipped. The record initializer already preserves equality and provides the intended null guard. The original concern was rejected.

### DW-1025: Plural-unaware `"1 results"` live-region string

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 1 review (2026-04-21 pass 5)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:88
reason: **Plural-unaware `"1 results"` live-region string** — F-14 from Pass 3; v1.x resource polish (ICU message format or separate singular/plural keys). `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/FcCommandPaletteTests.cs:88` Reconciliation: Row: DW-0294; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts — Chunk 1 review (2026-04-21 pass 5).
status: done 2026-12-03
archived: 2026-12-03
resolution: Story 13.2 removed positive result-count announcements. FcCommandPaletteTests.LiveRegion_DoesNotAnnouncePositiveResultCount pins the replacement behavior.
decision: 2026-11-26 Skipped. Story 13.2 superseded the result-count announcement. The palette announces only the no-results case.

### DW-1046: `IsChordPrefix` linear `O(N)` per keystroke

origin: migrated from legacy ledger ("Deferred from: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-20)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Shortcuts/ShortcutService.cs:IsChordPrefix
reason: **`IsChordPrefix` linear `O(N)` per keystroke** — `ShortcutService.IsChordPrefix` scans `_entries.Keys` for any `StartsWith(prefix + " ")` on every bare-letter keystroke that reaches the service. Deferred because realistic adopter shortcut counts stay under 50, well below any perceptible keystroke budget. Revisit if an adopter registers hundreds of chord bindings or if profiler traces surface this as a hotspot. `src/Hexalith.FrontComposer.Shell/Shortcuts/ShortcutService.cs:IsChordPrefix` Reconciliation: Row: DW-0315; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-20).
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1029, which retains the shortcut-catalog profiling or growth trigger.
decision: 2026-11-26 Skipped. Duplicates DW-1029. No profile or large binding catalog meets the reopening condition.

### DW-1085: Task 7.2 `_Imports.razor`

origin: migrated from legacy ledger ("Deferred from: code review of story 2-1 (2026-04-15)"), 2026-08-27
location: _Imports.razor
reason: **Task 7.2 `_Imports.razor`** — Counter.Web should have `@using Counter.Domain` added so `<IncrementCommandForm />` can be used without a FQN. Cosmetic; current FQN usage works. Reconciliation: Row: DW-0354; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of story 2-1 (2026-04-15).
status: done 2026-12-03
archived: 2026-12-03
resolution: Counter.Web RememberedIncrementCommand.razor already uses local @using Counter.Domain and IncrementCommandRenderer. The earlier fully qualified component form is gone.
decision: 2026-11-26 Skipped. Counter.Web uses density-aware renderer components with local imports. The directly mounted fully qualified form was removed.

### DW-1106: PrefersReducedMotion bUnit assertion (`Renderer_CompactInline_PrefersReducedMotionHonored`)

origin: migrated from legacy ledger ("Deferred from: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap"), 2026-08-27
location: fc-expandinrow.js
reason: **PrefersReducedMotion bUnit assertion (`Renderer_CompactInline_PrefersReducedMotionHonored`)** — the renderer hands an `ElementReference` to `initializeExpandInRow`; the reduced-motion check happens inside the JS module and is not visible to bUnit. The contract is verified via the JS module file (`fc-expandinrow.js`); end-to-end behavior is exercised by the deferred Task 13.3 E2E pass. Reconciliation: Row: DW-0375; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: Story 2-2 Session D (2026-04-16) — bUnit-vs-spec gap.
status: done 2026-12-03
archived: 2026-12-03
resolution: Superseded by CommandRendererCompactInlineTests interop coverage and the reduced-motion JS tests in tests/e2e/scripts/expand-in-row.test.mjs.
decision: 2026-11-26 Skipped. The bUnit renderer test already verifies the interop boundary. The Quality JavaScript test exercises the actual reduced-motion behavior, which bUnit cannot run.

### DW-1158: `PersistencePrecedenceTests` deterministic channel-level hook (Task 10.13)

origin: migrated from legacy ledger ("Deferred from: story 3-1-shell-layout-theme-and-typography (2026-04-18)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`PersistencePrecedenceTests` deterministic channel-level hook (Task 10.13)** — needed `InternalsVisibleTo` + a test-only `ManualResetEventSlim` exposed by `LocalStorageService`. The spec design (Challenge-from-Critical-Perspective rewrite) is sound but the instrumentation has non-trivial footprint on the production type. **Defer target:** add the hook alongside the SignalR reconciliation work in Epic 5-4 where the same channel-test-harness pattern is needed. Reconciliation: Row: DW-0427; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.4; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.4.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4, Story 11.7; Evidence: section: story 3-1-shell-layout-theme-and-typography (2026-04-18).
status: done 2026-12-03
archived: 2026-12-03
resolution: LocalStorageServiceTests controls the real JS completion gates and checks persisted drain through FlushAsync. The proposed test-only ordering hook is unnecessary.
decision: 2026-11-27 Skipped. The proposed test and production hook are obsolete. LocalStorageServiceTests controls the real drain through JS completion gates and FlushAsync, covering write/remove ordering and persisted state.

### DW-1162: `PaletteResultCountTemplate` not plural-aware

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx
reason: **`PaletteResultCountTemplate` not plural-aware** — renders "1 results" / "1 résultats" for single-result case. v1.x a11y polish. `src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx + .fr.resx` Reconciliation: Row: DW-0431; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3).
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1025. Story 13.2 removed positive result-count announcements and the current live region handles only the no-results case.
decision: 2026-11-27 Skipped. The palette no longer renders or announces a positive result count. The current live region has a dedicated no-results announcement.

### DW-1168: Registrar / `ShortcutService` scoped test-fixture reuse hygiene

origin: migrated from legacy ledger ("Deferred from: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **Registrar / `ShortcutService` scoped test-fixture reuse hygiene** — bUnit fixtures reusing the same `Services` container see stale registrations across tests. Test-infrastructure concern. **Defer target:** `LayoutComponentTestBase` refresh when Shell.Tests fixtures are next revisited. Reconciliation: Row: DW-0437; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 3-4-fccommandpalette-and-keyboard-shortcuts (2026-04-21 pass 3).
status: done 2026-12-03
archived: 2026-12-03
resolution: LayoutComponentTestBase now provides a fresh BunitContext and scoped services per test instance. The shared-container premise no longer applies.
decision: 2026-11-27 Skipped. Layout component tests now construct a fresh BunitContext and scoped services per test case. The shared-container premise no longer applies.

### DW-1173: `FrontComposerShortcutRegistrar` slash handler does not wrap `DataGridFocusScope.IsFocusWithinDataGridAsync` in try/catch

origin: migrated from legacy ledger ("Deferred from: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2)"), 2026-08-27
location: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md
reason: **`FrontComposerShortcutRegistrar` slash handler does not wrap `DataGridFocusScope.IsFocusWithinDataGridAsync` in try/catch** — A JS-interop failure (disconnected circuit, disposed module) bubbles unhandled out of the shortcut pump. Defensive `try/catch` returning `false` would align with other shortcut handlers. Reconciliation: Row: DW-0442; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC1-AC4, AC24-AC25, AC36; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: section: code review of 4-3-datagrid-filtering-sorting-and-search (2026-04-24 pass 2).
status: done 2026-12-03
archived: 2026-12-03
resolution: The live shortcut registrar uses FocusSolePageSearchAsync with JS failure handling in DataGridFocusScope. The cited older call remains only on the obsolete compatibility path.
decision: 2026-11-27 Skipped. The current slash shortcut uses FocusSolePageSearchAsync with JS failure handling. The cited focus call remains only on an obsolete compatibility path.

### DW-1183: Handler added during `Apply` silently misses the in-flight transition [`ReconnectionReconciliationState.cs:90-103`] — Snapshot-iteration via `[.. _handlers]` follows the conventional concurrency tradeoff (don't invoke under lock). Mid-flight subscribers can miss a single Reconciling→Refreshed flip if mounting concurrently. Acceptable given the 3s message TTL and rarity of the race; revisit only if a UX regression surfaces. Reconciliation: Row: DW-0452; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact low; Release risk: mid-flight subscriber may miss one short-lived marker; Downstream impact: transient reconnect notice only; Owner: Shell runtime owner; Review by: 2026-06-30; Reopen trigger: UX report of missing reconnection marker; Validation: ReconnectionReconciliationState snapshot iteration review.; Evidence: ReconnectionReconciliationState.cs:90-103.

origin: migrated from legacy ledger ("Deferred from: code review of 5-4-reconnection-reconciliation-and-batched-updates (2026-04-26 bmad-code-review Pass-1)"), 2026-08-27
location: ReconnectionReconciliationState.cs:90-103
reason: **W2 — Handler added during `Apply` silently misses the in-flight transition** [`ReconnectionReconciliationState.cs:90-103`] — Snapshot-iteration via `[.. _handlers]` follows the conventional concurrency tradeoff (don't invoke under lock). Mid-flight subscribers can miss a single Reconciling→Refreshed flip if mounting concurrently. Acceptable given the 3s message TTL and rarity of the race; revisit only if a UX regression surfaces. Reconciliation: Row: DW-0452; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact low; Release risk: mid-flight subscriber may miss one short-lived marker; Downstream impact: transient reconnect notice only; Owner: Shell runtime owner; Review by: 2026-06-30; Reopen trigger: UX report of missing reconnection marker; Validation: ReconnectionReconciliationState snapshot iteration review.; Evidence: ReconnectionReconciliationState.cs:90-103.
status: done 2026-12-03
archived: 2026-12-03
resolution: ReconnectionReconciliationStateService uses SnapshotPublisher with replay on by default. Subscribe_ReplayRacingConcurrentPublish_NeverObservesFreshThenStale pins subscription during publication.
decision: 2026-11-27 Skipped. The current SnapshotPublisher already atomically registers and replays the current snapshot by default. Opting out of replay is explicit.

### DW-1194: `ProjectionFallbackPollingDriver` positional parameter ordering hazard [`ProjectionFallbackPollingDriver.cs:1147-1162`] — Optional trailing parameter is conventional; existing tests pass. Document in adopter migration notes. Reconciliation: Row: DW-0463; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact low; Release risk: optional trailing parameter remains conventional; Downstream impact: internal constructor readability only; Owner: Shell runtime owner; Review by: 2026-06-30; Reopen trigger: constructor parameter bug recurs; Validation: ProjectionFallbackPollingDriver tests.; Evidence: ProjectionFallbackPollingDriver.cs:1147-1162.

origin: migrated from legacy ledger ("Deferred from: code review of 5-5-command-idempotency-and-optimistic-updates (2026-04-26)"), 2026-08-27
location: ProjectionFallbackPollingDriver.cs:1147-1162
reason: **D3 — `ProjectionFallbackPollingDriver` positional parameter ordering hazard** [`ProjectionFallbackPollingDriver.cs:1147-1162`] — Optional trailing parameter is conventional; existing tests pass. Document in adopter migration notes. Reconciliation: Row: DW-0463; Accepted constraint 2026-05-13; Disposition: accepted-with-risk; Risk: likelihood low, impact low; Release risk: optional trailing parameter remains conventional; Downstream impact: internal constructor readability only; Owner: Shell runtime owner; Review by: 2026-06-30; Reopen trigger: constructor parameter bug recurs; Validation: ProjectionFallbackPollingDriver tests.; Evidence: ProjectionFallbackPollingDriver.cs:1147-1162.
status: done 2026-12-03
archived: 2026-12-03
resolution: ProjectionFallbackPollingDriver no longer has the cited optional argument. The internal overload takes an explicit TimeProvider.
decision: 2026-11-27 Skipped. The cited optional trailing parameter no longer exists. The public constructor uses the required arguments and the internal overload takes an explicit clock.

### DW-1232: `ProjectionSlotRegistry` constructor enumerates `IEnumerable<ProjectionSlotDescriptorSource>` once at startup; post-startup registrations invisible [`ProjectionSlotRegistry.cs:194-198`] — Story 6-3 explicitly scopes registration to startup wiring; runtime add/remove is anti-pattern. Reconciliation: Row: DW-0501; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:194-198.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:194-198
reason: GB-D4 — `ProjectionSlotRegistry` constructor enumerates `IEnumerable<ProjectionSlotDescriptorSource>` once at startup; post-startup registrations invisible [`ProjectionSlotRegistry.cs:194-198`] — Story 6-3 explicitly scopes registration to startup wiring; runtime add/remove is anti-pattern. Reconciliation: Row: DW-0501; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:194-198.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: the Level 3 startup contract explicitly freezes the descriptor snapshot. ProjectionSlotRegistry constructs it once, as documented.
decision: 2026-11-27 Skipped. The Level 3 registration contract explicitly builds and freezes the descriptor snapshot at startup.

### DW-1237: `ContainsGenericParameters` vs `IsGenericTypeDefinition` for open-generic detection [`ProjectionSlotRegistry.cs:290`] — both reject the same set of relevant cases for IComponent types. Reconciliation: Row: DW-0506; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:290.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:290
reason: GB-D9 — `ContainsGenericParameters` vs `IsGenericTypeDefinition` for open-generic detection [`ProjectionSlotRegistry.cs:290`] — both reject the same set of relevant cases for IComponent types. Reconciliation: Row: DW-0506; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:290.
status: done 2026-12-03
archived: 2026-12-03
resolution: ProjectionSlotRegistry rejects components with ContainsGenericParameters. Resolve_OpenGenericComponent_FallsBackToDefault covers both a generic definition and a partially open constructed generic.
decision: 2026-11-27 Skipped. ContainsGenericParameters already rejects both open definitions and partially open component types.

### DW-1245: `AddOrUpdate` factory may execute multiple times under contention, duplicating HFC1040 logs [`ProjectionSlotRegistry.cs:262-278`] — constructor-only registration so contention is process-rare; benign log noise if it ever fires twice. Reconciliation: Row: DW-0514; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: ProjectionSlotRegistry.cs:262-278.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:262-278
reason: GB-D17 — `AddOrUpdate` factory may execute multiple times under contention, duplicating HFC1040 logs [`ProjectionSlotRegistry.cs:262-278`] — constructor-only registration so contention is process-rare; benign log noise if it ever fires twice. Reconciliation: Row: DW-0514; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.2; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.2.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.2; Evidence: ProjectionSlotRegistry.cs:262-278.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: ProjectionSlotRegistry calls its private Register method only during single-constructor enumeration. There is no concurrent registration entry point.
decision: 2026-11-29 Skipped. Registration runs within one constructor and has no concurrent mutation entry point.

### DW-1246: `RegistryKey.FieldName` is ordinal case-sensitive without explicit comparer (Group A B1 carry-forward) [`ProjectionSlotRegistry.cs:325`] — generated `Field.Name` from generator metadata is canonical exact-case; risk only on hand-built descriptors which are out of v1 scope. Reconciliation: Row: DW-0515; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:325.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:325
reason: GB-D18 — `RegistryKey.FieldName` is ordinal case-sensitive without explicit comparer (Group A B1 carry-forward) [`ProjectionSlotRegistry.cs:325`] — generated `Field.Name` from generator metadata is canonical exact-case; risk only on hand-built descriptors which are out of v1 scope. Reconciliation: Row: DW-0515; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:325.
status: done 2026-12-03
archived: 2026-12-03
resolution: ProjectionSlotRegistry.RegistryKey explicitly uses ordinal equality. ProjectionSlotRegistryTests.FieldNamesUseOrdinalCaseSensitiveMatching pins it.
decision: 2026-11-29 Skipped. The key explicitly uses ordinal equality and tests verify case-sensitive matching.

### DW-1251: Identical descriptors emitted by two sources rely on record equality for dedupe (Group A B7 carry-forward) [`ProjectionSlotRegistry.cs:266`] — works for default record equality; subclass/derived-record adopters out of v1 scope. Reconciliation: Row: DW-0520; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:266.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotRegistry.cs:266
reason: GB-D23 — Identical descriptors emitted by two sources rely on record equality for dedupe (Group A B7 carry-forward) [`ProjectionSlotRegistry.cs:266`] — works for default record equality; subclass/derived-record adopters out of v1 scope. Reconciliation: Row: DW-0520; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotRegistry.cs:266.
status: done 2026-12-03
archived: 2026-12-03
resolution: ProjectionSlotDescriptor is sealed. AddSlotOverride_DuplicateIdenticalCall_DedupsViaRecordEquality_NoHfc1040 covers identical registration deduplication.
decision: 2026-11-29 Skipped. ProjectionSlotDescriptor is sealed and the existing equality check deduplicates identical descriptors.

### DW-1346: Hardcoded `DefaultFixtureId = "baseline-known-v1"` — every projection/command resolves the same fixture; rolled into existing D3 deferral. Owner: D3 follow-up story. [`src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:14`] Reconciliation: Row: DW-0615; Duplicate of DEF-D3 (DW-0089); Evidence: src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:14; Alias preserves original source row.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group A re-review (2026-05-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:14
reason: Hardcoded `DefaultFixtureId = "baseline-known-v1"` — every projection/command resolves the same fixture; rolled into existing D3 deferral. **Owner:** D3 follow-up story. [`src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:14`] Reconciliation: Row: DW-0615; Duplicate of DEF-D3 (DW-0089); Evidence: src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:14; Alias preserves original source row.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-820 (legacy DEF-D3/DW-0089), which retains the baseline-materialization work and fixed fixture trigger.

### DW-1410: Category A — Diagnostic registry / docs governance

origin: migrated from legacy ledger ("Accepted or Split by Story 11.5 — row-scoped closure matrix (revised 2026-05-12 to address DN16/DN22)"), 2026-08-27
location: DiagnosticRegistryTests
reason: **Category A — Diagnostic registry / docs governance**     - Rows: DW-0067, DW-0068, DW-0069, DW-0070, DW-0071, DW-0072, DW-0073, DW-0074, DW-0075, DW-0076, DW-0077, DW-0078, DW-0079, DW-0080, DW-0081, DW-0082, DW-0083, DW-0084, DW-0085, DW-0086, DW-0087, DW-0088, DW-0089, DW-0090, DW-0091, DW-0092, DW-0093, DW-0094, DW-0095, DW-0096, DW-0097, DW-0098, DW-0099, DW-0100, DW-0101, DW-0102, DW-0103, DW-0104, DW-0105, DW-0106, DW-0107, DW-0108, DW-0109, DW-0110, DW-0111, DW-0112, DW-0113, DW-0114, DW-0115, DW-0116, DW-0117, DW-0118, DW-0119, DW-0120, DW-0121, DW-0122, DW-0123, DW-0124, DW-0125, DW-0126, DW-0127, DW-0128, DW-0129, DW-0130, DW-0131, DW-0132, DW-0133, DW-0134, DW-0135, DW-0136, DW-0137, DW-0138, DW-0139, DW-0140, DW-0141, DW-0142, DW-0143, DW-0144, DW-0147, DW-0148, DW-0149, DW-0150, DW-0151, DW-0152, DW-0153, DW-0154, DW-0155, DW-0156, DW-0157, DW-0158, DW-0159, DW-0160, DW-0161, DW-0162, DW-0163, DW-0164, DW-0165, DW-0166, DW-0167, DW-0168, DW-0169, DW-0170, DW-0171, DW-0172, DW-0173, DW-0174, DW-0175, DW-0176, DW-0177, DW-0178, DW-0179, DW-0180, DW-0181, DW-0182, DW-0183, DW-0184, DW-0185, DW-0186, DW-0187, DW-0188, DW-0189, DW-0190, DW-0191, DW-0192, DW-0193, DW-0194, DW-0195, DW-0196, DW-0197, DW-0198, DW-0199, DW-0200, DW-0201, DW-0202, DW-0203, DW-0253, DW-0254, DW-0255, DW-0341, DW-0342, DW-0343, DW-0344.     - Disposition/date/rationale: split 2026-05-12 to Story 11.2 because these rows govern HFC diagnostic IDs, docs governance, registry validators, suppression schema, diagnostic prose, docs-stub formatting, or governance fixtures rather than MCP runtime behavior.     - Original owner: Story 11.2. Revalidation trigger: Story 11.5 introduces a new HFC diagnostic ID or changes MCP failure category docs. Downstream impact: none for MCP agent contract. Regression guard/evidence: `DiagnosticRegistryTests`, `RegistryValidator_DeterministicUnderShuffledInput`, Story 11.2 `PackableProjects_UsePackageValidationBaselinePolicy`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this is a migrated Story 11.5 closure-matrix category summary, not an independent task. Archived row references and individual dispositions remain authoritative.

### DW-1411: Category B — Schema/SourceTools drift hardening

origin: migrated from legacy ledger ("Accepted or Split by Story 11.5 — row-scoped closure matrix (revised 2026-05-12 to address DN16/DN22)"), 2026-08-27
location: SchemaFingerprintTransform
reason: **Category B — Schema/SourceTools drift hardening**     - Rows: DW-0576, DW-0577, DW-0578, DW-0579, DW-0580, DW-0581, DW-0582, DW-0583, DW-0584, DW-0585, DW-0586, DW-0587.     - Disposition/date/rationale: split 2026-05-12 to Story 11.4 because these rows affect SourceTools fingerprint normalization, Roslyn-host allocation, magic-number documentation, or typed schema drift helpers upstream of MCP.     - Original owner: Story 11.4. Revalidation trigger: `SchemaFingerprintTransform`, `CanonicalSchemaMaterial`, or `SchemaMigrationDeltaAnalyzer` changes. Downstream impact: none for MCP agent contract while MCP consumes canonicalized fingerprint values. Regression guard/evidence: `SchemaFingerprintCrossPackageTests`, `SchemaFingerprintReflectionTests`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this is a migrated Story 11.5 closure-matrix category summary, not an independent task. Archived row references and individual dispositions remain authoritative.

### DW-1412: Category C — Diagnostic UX / path-truncation polish

origin: migrated from legacy ledger ("Accepted or Split by Story 11.5 — row-scoped closure matrix (revised 2026-05-12 to address DN16/DN22)"), 2026-08-27
location: SchemaNegotiationPrecedenceMatrixTests.LeakageGuards_DocsCodeIsBoundedShortStableIdentifier
reason: **Category C — Diagnostic UX / path-truncation polish**     - Rows: DW-0590, DW-0591, DW-0592, DW-0593, DW-0594, DW-0595, DW-0596, DW-0597, DW-0598, DW-0599, DW-0600, DW-0601, DW-0602, DW-0603, DW-0604, DW-0605, DW-0606, DW-0607, DW-0608, DW-0609, DW-0610, DW-0611, DW-0612, DW-0613, DW-0614.     - Disposition/date/rationale: accepted 2026-05-12 as v1.x diagnostic defense-in-depth or split to Story 11.2 where strings affect agent-visible diagnostics; these rows are diagnostic-only and do not feed MCP fingerprint material.     - Original owner: Story 11.2 for diagnostic prose/governance, otherwise v1.x defense-in-depth. Revalidation trigger: a consumer parses JSONPath/truncation strings or relies on a specific SCHEMA-DELTA diagnostic ID. Downstream impact: none for v1 agents. Regression guard/evidence: `SchemaNegotiationPrecedenceMatrixTests.LeakageGuards_DocsCodeIsBoundedShortStableIdentifier`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this is a migrated Story 11.5 closure-matrix category summary, not an independent task. Archived row references and individual dispositions remain authoritative.

### DW-1413: Category D — Runtime gate hidden/stale + aggregator design verification

origin: migrated from legacy ledger ("Accepted or Split by Story 11.5 — row-scoped closure matrix (revised 2026-05-12 to address DN16/DN22)"), 2026-08-27
location: SchemaNegotiationPrecedenceMatrixTests
reason: **Category D — Runtime gate hidden/stale + aggregator design verification**     - Rows: DW-0616, DW-0619, DW-0620, DW-0622, DW-0623, DW-0624, DW-0625, DW-0626, DW-0627, DW-0628, DW-0629, DW-0630, DW-0631, DW-0632, DW-0633.     - Disposition/date/rationale: resolved or split 2026-05-12. Rows tied to Story 8-6/8-6a design are already in `done`; Story 11.5 pins the remaining runtime behavior through focused schema/admission tests.     - Owner: Story 8-6/8-6a for original design, Story 11.5 for the verification pass. Revalidation trigger: hidden-equivalent UI behavior changes, a new aggregate fingerprint source, or manifest hot-reload in Story 11.7. Downstream impact: bounded categories remain stable; hidden-equivalent failures remain indistinguishable. Regression guard/evidence: `SchemaNegotiationPrecedenceMatrixTests`, `AggregateManifestIntegrityTests`, `Story11_5ResolutionTests.DN8_*`, `DN10_*`, `DN13_*`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: this is a migrated Story 11.5 closure-matrix category summary, not an independent task. Archived row references and individual dispositions remain authoritative.

### DW-1416: Owner: Story 11.7 (EventStore/realtime reliability) or its successor architecture-decision row when build-time corpus signing / generated baseline materialization lands.

origin: migrated from legacy ledger ("D11 missing-claimed-fingerprint / corpus runtime aggregate — v1 release constraint (revised 2026-05-12 to address DN14)"), 2026-08-27
location: n/a
reason: **Owner:** Story 11.7 (EventStore/realtime reliability) or its successor architecture-decision row when build-time corpus signing / generated baseline materialization lands.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: historical owner metadata for the accepted constraint in DW-1415, not a second work item. DW-820 remains the substantive baseline-materialization follow-up.

### DW-1417: Revalidation trigger: any of (a) `ISkillCorpusFingerprintProvider` gaining a production caller beyond the registry's `ValidateAggregateIntegrity` (currently only test code computes the corpus aggregate), (b) the corpus aggregate participating in agent-contract response material (header, ETag, schema-negotiation result), (c) build-time corpus signing / baseline materialization landing (DW-0089 / DEF-D3).

origin: migrated from legacy ledger ("D11 missing-claimed-fingerprint / corpus runtime aggregate — v1 release constraint (revised 2026-05-12 to address DN14)"), 2026-08-27
location: ISkillCorpusFingerprintProvider
reason: **Revalidation trigger:** any of (a) `ISkillCorpusFingerprintProvider` gaining a production caller beyond the registry's `ValidateAggregateIntegrity` (currently only test code computes the corpus aggregate), (b) the corpus aggregate participating in agent-contract response material (header, ETag, schema-negotiation result), (c) build-time corpus signing / baseline materialization landing (DW-0089 / DEF-D3).
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: revalidation criteria for the constraint in DW-1415, not an independent implementation task. The archive retains the criteria and DW-820 remains open.

### DW-1418: Downstream consumer impact:

origin: migrated from legacy ledger ("D11 missing-claimed-fingerprint / corpus runtime aggregate — v1 release constraint (revised 2026-05-12 to address DN14)"), 2026-08-27
location: n/a
reason: **Downstream consumer impact:** hosts shipping no skill corpus continue to pass registry construction — no agent-observable difference. Hosts that ship a corpus today see the fingerprints collected and aggregated, but the aggregate is not surfaced in any public response.
status: done 2026-12-03
archived: 2026-12-03
resolution: Non-action: downstream-impact notes for the constraint in DW-1415, not an independent work item.

### DW-1575: Token relay hook still targets the hard-coded default OIDC scheme: `AddHexalithFrontComposerAuthentication` registers OIDC using `options.OpenIdConnect.ChallengeScheme`, but `AddHexalithFrontComposerTokenRelay` configures only `FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme`. A host that customizes the OIDC challenge scheme can sign in successfully while token capture attaches to an unused options instance. Deferred because the hard-coded scheme binding pre-existed Story 11.1; pick up in an owned auth-configuration compatibility story. Owner: Shell/auth maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs:254`, `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerTokenRelayServiceExtensions.cs:26`, `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerTokenRelayServiceExtensions.cs:47`.

origin: migrated from legacy ledger ("Deferred from: code review of 11-1-token-lifecycle-and-circuit-safe-eventstore-auth.md (2026-07-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs:254
reason: **CR-11-1-Def01 — Token relay hook still targets the hard-coded default OIDC scheme:** `AddHexalithFrontComposerAuthentication` registers OIDC using `options.OpenIdConnect.ChallengeScheme`, but `AddHexalithFrontComposerTokenRelay` configures only `FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme`. A host that customizes the OIDC challenge scheme can sign in successfully while token capture attaches to an unused options instance. Deferred because the hard-coded scheme binding pre-existed Story 11.1; pick up in an owned auth-configuration compatibility story. Owner: Shell/auth maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs:254`, `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerTokenRelayServiceExtensions.cs:26`, `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerTokenRelayServiceExtensions.cs:47`.
status: done 2026-12-03
archived: 2026-12-03
resolution: Commit f577f958 binds relay capture to the configured challenge scheme. TokenRelay_UsesConfiguredScheme_AndTenantAddedAtFinalTicketCallback pins the requested custom-scheme behavior.
decision: 2026-09-05 Use configured scheme — Bind token relay to FrontComposerAuthenticationOptions.OpenIdConnect.ChallengeScheme while preserving the default and add customized-scheme integration tests.
decision: 2026-09-05 Use configured scheme — Bind token relay to FrontComposerAuthenticationOptions.OpenIdConnect.ChallengeScheme while preserving the default and add customized-scheme integration tests.
decision: 2026-11-29 Skipped. The configured challenge scheme already owns relay capture, covered by the custom-scheme ticket test from f577f958.

### DW-1605: note: The advance-vs-advance fan-out race (fresh-then-stale delivery) re-surfaced by this round's Edge Case Hunter is the SAME item already recorded above under the round-1 `code review of 11-15-…` heading (`SnapshotPublisher.cs:104-129`) — not duplicated here.

origin: migrated from legacy ledger ("Deferred from: code review of 11-15-storage-scope-and-snapshot-publisher-consolidation.md (2026-07-13, round 2)"), 2026-08-27
location: SnapshotPublisher.cs:104-129
reason: note: The advance-vs-advance fan-out race (fresh-then-stale delivery) re-surfaced by this round's Edge Case Hunter is the SAME item already recorded above under the round-1 `code review of 11-15-…` heading (`SnapshotPublisher.cs:104-129`) — not duplicated here.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1602, which records the snapshot fan-out fix and its closure.
decision: 2026-11-29 Skipped. Duplicate of DW-1602, as recorded in the item. The implementation is tracked there.

### DW-1749: Historical done specs still cite the superseded Builds pin `a5316653…` and are not rewritten when the approved execution SHA advances.

origin: migrated from legacy ledger ("Deferred from: approve Builds execution SHA to current gitlink (2026-08-05)"), 2026-08-27
location: spec-align-production-release-with-tenants.md
source_spec: `_bmad-output/implementation-artifacts/spec-approve-builds-execution-sha-to-gitlink.md`
reason: summary: Historical done specs still cite the superseded Builds pin `a5316653…` and are not rewritten when the approved execution SHA advances. evidence: Blind-hunter review; `spec-align-production-release-with-tenants.md` Always rules and `spec-build-rel-1-governed-nuget-release-contract.md` still mention `a5316653…`. Reopen only if those become active operator instructions again.
status: done 2026-12-03
archived: 2026-12-03
resolution: Historical proofs keep their original pins. spec-dw-1778-reconcile-release-builds-pin-citations.md verifies the current deployment guide points to the authoritative workflow and publisher pins. Revisit only if the historical specs are reused as live instructions.

### DW-1840: Restore a passing full transitive Release AppHost build with the Parties and Tenants UI package graph enabled.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-6-enforce-atomic-per-row-first-wins.md (2026-08-18)"), 2026-08-27
location: CS0234
source_spec: `_bmad-output/implementation-artifacts/spec-bump-eventstore-to-3-97-0.md`
reason: summary: Restore a passing full transitive Release AppHost build with the Parties and Tenants UI package graph enabled. evidence: The focused package-mode AppHost compile passes, but the full transitive build fails with 23 pre-existing `CS0234` and `CS0103` errors for unavailable Parties and Tenants namespaces and symbols.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1902. The current Release AppHost graph gap and missing upstream Parties and Tenants UI packages remain tracked there.

### DW-1848: Reconcile paths introduced only by merge resolution in the strict story-scope gate.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Reconcile paths introduced only by merge resolution in the strict story-scope gate. evidence: Already recorded by this story; re-confirmed in review. `collect_commit_scope_evidence` returns before collecting paths when `len(parents) > 1`, so the in-range merge `f3552343` prints as a bare subject with no paths and the frozen "report all unlisted paths" sentence overstates what the report delivers.
status: done 2026-12-03
archived: 2026-12-03
resolution: Commit 496fe0e9 reconciles merge resolution paths in strict review evidence. CommitScopeEvidenceTests.test_merge_resolutions_use_commit_classification_in_text_and_json pins both report formats.

### DW-1892: `collect_commit_scope_evidence` returns at `len(parents) > 1` before path collection, so merges print bare subjects and never report their paths. The frozen Boundaries sentence "report all unlisted paths" therefore overstates delivered behaviour. Disclosed and filed twice already; coupled to merge reconciliation.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-26)"), 2026-08-27
location: n/a
reason: `collect_commit_scope_evidence` returns at `len(parents) > 1` before path collection, so merges print bare subjects and never report their paths. The frozen Boundaries sentence "report all unlisted paths" therefore overstates delivered behaviour. Disclosed and filed twice already; coupled to merge reconciliation.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1848. Commit 496fe0e9 resolves the early-return gap and tests merge path classification.

### DW-1893: `ReviewVerifierTests` (`eng/tests/test_validate_story_artifacts.py:3406`) is the only place asserting that a validator failure blocks story completion, and both its tests are gated on `.agents/skills/bmad-story-automator/story_automator/core/success_verifiers.py`, which does not exist in this repository. They therefore skip unconditionally, including in the new blocking Gate 2b lane, where they are the "2 optional skips" reported in every iteration's Test Evidence. The completion-blocking behaviour is verified nowhere that runs.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-26)"), 2026-08-27
location: eng/tests/test_validate_story_artifacts.py:3406
reason: `ReviewVerifierTests` (`eng/tests/test_validate_story_artifacts.py:3406`) is the only place asserting that a validator failure blocks story completion, and both its tests are gated on `.agents/skills/bmad-story-automator/story_automator/core/success_verifiers.py`, which does not exist in this repository. They therefore skip unconditionally, including in the new blocking Gate 2b lane, where they are the "2 optional skips" reported in every iteration's Test Evidence. The completion-blocking behaviour is verified nowhere that runs.
status: done 2026-12-03
archived: 2026-12-03
resolution: Duplicate of DW-1708, which keeps the missing story-automator verifier and skipped ReviewVerifierTests coverage open.

### DW-1935: `CommandFormEmitterTests` also contains HFC1016 parse-time rejection and DW-683 syntax-tree admission pins on the same review surface.

origin: migrated from legacy ledger (""), 2026-09-05
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Emitters/CommandFormEmitterTests.cs
source_spec: `_bmad-output/implementation-artifacts/spec-dw-671-675-harden-fc-nip-command-target-contract.md`
reason: The HFC1016 parse-time rejection and DW-683 syntax-tree admission assertions came from other stories in the same emitter test class since baseline. Separate or explicitly account for them because they are not the 5912/5913 closed-set or redaction pins owned by this bundle.
status: done 2026-12-03
archived: 2026-12-03
resolution: spec-test-provider-lifetime-cleanup.md records that 106f0392 and 8b38d7bb own the two assertions. The FC-NIP commit d254ecf5 touches different pins, so the review attribution concern is already accounted for.
decision: 2026-11-29 Skipped. The HFC1016 and DW-683 assertions are attributable to separate commits 106f0392 and 8b38d7bb. The FC-NIP commit d254ecf5 modifies different assertions in the same file.

### DW-1987: Reconcile Story 13.6 and UX alias tracker drift

status: done 2026-10-22
archived: 2026-12-03
origin: Story 13.9 Product Owner + Architect decision, 2026-10-21, residual (c)
source_spec: `_bmad-output/implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md#product-decision-receipt`
owner: Sprint tracking owner
reason: The Story 13.6 primary spec remains `in-review` while its development_status row says `done`; the UX-A..UX-F alias rows still say `proposed`. Story 13.9 must preserve those existing rows and the 13.2–13.8 evidence/statuses, so neither implementation completion nor accessibility/Fluent approval can be inferred from the drift.
closure: Reconcile each tracker against its owning story's actual reviewed evidence and completion policy in separately authorized tracking work, recording the dated rationale and any remaining verification or approval gap. Preserve immutable evidence and distinguish story delivery, OI-16 human accessibility approval, FLUENT-APP-1 and G-4; a row correction alone closes none of those approval gates.

resolution (2026-10-22): The approved Epic 13 follow-through decision supersedes only the 2026-10-21 storage amendment's status-preservation instruction. Historical delivery remains recorded; the primary 13.6 spec stays `in-review`, the sprint acceptance row is `review`, and UX-A/B/C/D/F reflect their owning delivered stories while UX-E stays `review`. The [dated reconciliation](spec-13-6-verify-responsive-and-assistive-accessibility.md#retrospective-tracking-reconciliation--2026-10-22) links each historical verification and its limits. OI-16, FLUENT-APP-1, G-4 and current identity revalidation remain open; no acceptance, baseline or historical evidence changed.

### DW-1933: The analyzer-policy exception ledger 1.0→1.1 identifier-algorithm rewrite is mixed into the DW-671-675 since-baseline diff.

origin: migrated from legacy ledger (""), 2026-09-05
location: _bmad-output/contracts/analyzer-policy-exception-ledger-v1.json
source_spec: `_bmad-output/implementation-artifacts/spec-dw-671-675-harden-fc-nip-command-target-contract.md`
reason: The DW spec required only an alternate-index rename reseal, but the since-baseline diff also contains the `schemaVersion` change, CA1707 public-declaration hashing, and `propertyValue` MSBuild scalars from Stories 11.23 and later. Separate or explicitly account for that analyzer-policy exception-ledger work because it is not part of this bundle's contract scope.
status: done 2026-12-03
archived: 2026-12-03
resolution: spec-test-provider-lifetime-cleanup.md records the separated analyzer-policy work. The FC-NIP diff at d254ecf5 changes only the identifier count and hash, not the schema or the hashing algorithm.

### DW-1934: `tests/e2e/package.json` accumulated Playwright, TypeScript, Node engines, axe-core, faker, and extra scripts besides retargeting `test:fc-nip`.

origin: migrated from legacy ledger (""), 2026-09-05
location: tests/e2e/package.json
source_spec: `_bmad-output/implementation-artifacts/spec-dw-671-675-harden-fc-nip-command-target-contract.md`
reason: The dependency and script hunks came from other stories since baseline `e5423273`; this bundle's file list required only retargeting `test:fc-nip` to the renamed spec. Separate or explicitly account for the unrelated package manifest changes on this review surface.
status: done 2026-12-03
archived: 2026-12-03
resolution: spec-test-provider-lifetime-cleanup.md records the separated package manifest changes. The test:fc-nip retarget landed in d928f5f7, and tests/e2e/package.json is absent from the follow-up d254ecf5.

### DW-750: `Distance` Levenshtein silent cap at 256 chars [`src/Hexalith.FrontComposer.Cli/InspectCommand.cs`] — Already accepted as DoS guard during second-pass; no caller-side comment. Sources: blind. Reconciliation: Row: DW-0019; Accepted constraint 2026-05-12; Evidence: InspectCommand.cs comment; User-visible behavior: closest-type suggestions are bounded hints; Risk: likelihood low, impact low because exact lookup still fails closed; Follow-up story: none.

origin: migrated from legacy ledger ("Deferred from: code review of 9-2-cli-inspection-and-migration-tools — third pass (2026-05-09)"), 2026-08-27
location: src/Hexalith.FrontComposer.Cli/InspectCommand.cs
reason: **DEF-9-2-20 — `Distance` Levenshtein silent cap at 256 chars** [`src/Hexalith.FrontComposer.Cli/InspectCommand.cs`] — Already accepted as DoS guard during second-pass; no caller-side comment. Sources: blind. Reconciliation: Row: DW-0019; Accepted constraint 2026-05-12; Evidence: InspectCommand.cs comment; User-visible behavior: closest-type suggestions are bounded hints; Risk: likelihood low, impact low because exact lookup still fails closed; Follow-up story: none.
status: done 2026-12-03
archived: 2026-12-04
resolution: Documented the advisory 256 UTF-16 code unit ranking bound at the CLI call site and in the reference, without changing exact matching.

### DW-781: `StripUtf8Bom` boundary at text length 1-2 [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:482-496`] — Defensive byte check requires length ≥3; a 1-byte string equal to `'﻿'` hits the char path and falls through correctly. Boundary "BOM-only baseline of length exactly 1 char" is unreachable via the trust-failure surface today. Owner: Add a fixture if a future codepath ever produces 1-2 byte baselines. Sources: edge. Reconciliation: Row: DW-0050; Accepted constraint 2026-05-12; Evidence: existing `Utf8Bom_OnValidBaseline_ParsesAsValid_NoTrustFailure` and `GeneratedOutput_BomVsNoBom_IsByteIdentical`; Risk: likelihood low, impact low because AdditionalText yields a .NET string where the one-character BOM path is already stripped; Decision owner: Story 11.4; Reopen trigger: a future byte-array baseline loader or non-AdditionalText baseline source is introduced.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk B (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:482-496
reason: **DEF-9-1B-3 — `StripUtf8Bom` boundary at text length 1-2** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:482-496`] — Defensive byte check requires length ≥3; a 1-byte string equal to `'﻿'` hits the char path and falls through correctly. Boundary "BOM-only baseline of length exactly 1 char" is unreachable via the trust-failure surface today. **Owner:** Add a fixture if a future codepath ever produces 1-2 byte baselines. Sources: edge. Reconciliation: Row: DW-0050; Accepted constraint 2026-05-12; Evidence: existing `Utf8Bom_OnValidBaseline_ParsesAsValid_NoTrustFailure` and `GeneratedOutput_BomVsNoBom_IsByteIdentical`; Risk: likelihood low, impact low because AdditionalText yields a .NET string where the one-character BOM path is already stripped; Decision owner: Story 11.4; Reopen trigger: a future byte-array baseline loader or non-AdditionalText baseline source is introduced.
status: done 2026-12-03
archived: 2026-12-04
resolution: Preserved both supported complete BOM forms, rejected incomplete and nonmatching Unicode prefixes, and covered the boundary through generator tests.

### DW-782: `maxBaselineBytesOverride` vs `maxBytes` parameter naming inconsistency [`tests/Hexalith.FrontComposer.SourceTools.Tests/Drift/Baseline/DriftBaselineTrustFailureTests.cs:142,171`, `tests/.../Diagnostics/DriftDiagnosticPrecedenceTests.cs:441,446`] — Same concept named two ways across files. Cosmetic readability only. Owner: Cleanup pass when next test refactor touches these helpers. Sources: blind. Reconciliation: Row: DW-0051; Accepted constraint 2026-05-12; Evidence: focused drift baseline tests passed; Risk: likelihood low, impact none to runtime because this is test-helper naming only; Decision owner: Story 11.4; Reopen trigger: next broad drift test-helper refactor.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk B (2026-05-07)"), 2026-08-27
location: tests/Hexalith.FrontComposer.SourceTools.Tests/Drift/Baseline/DriftBaselineTrustFailureTests.cs:142
reason: **DEF-9-1B-4 — `maxBaselineBytesOverride` vs `maxBytes` parameter naming inconsistency** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Drift/Baseline/DriftBaselineTrustFailureTests.cs:142,171`, `tests/.../Diagnostics/DriftDiagnosticPrecedenceTests.cs:441,446`] — Same concept named two ways across files. Cosmetic readability only. **Owner:** Cleanup pass when next test refactor touches these helpers. Sources: blind. Reconciliation: Row: DW-0051; Accepted constraint 2026-05-12; Evidence: focused drift baseline tests passed; Risk: likelihood low, impact none to runtime because this is test-helper naming only; Decision owner: Story 11.4; Reopen trigger: next broad drift test-helper refactor.
status: done 2026-12-03
archived: 2026-12-04
resolution: Standardized maxBaselineBytesOverride naming in both drift test fixtures without changing behavior or assertions.

### DW-787: `HfcDriftSeverity` descriptor cloning vs editorconfig [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs`] — `WithSeverity` clones a descriptor per-diagnostic; idiomatic Roslyn approach is `dotnet_diagnostic.HFCxxxx.severity = error` editorconfig key. Refactor candidate. Source: auditor. Reconciliation: Row: DW-0056; Accepted constraint 2026-05-12; Evidence: existing `DriftAnalyzerConfigOptionsTests` and descriptor contract tests pin severity behavior; Risk: likelihood low, impact medium only if descriptor allocation appears in perf evidence; Decision owner: Story 11.4; Reopen trigger: performance lane or analyzer host profiling shows descriptor cloning cost.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs
reason: **DEF-9-1A-2 — `HfcDriftSeverity` descriptor cloning vs editorconfig** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs`] — `WithSeverity` clones a descriptor per-diagnostic; idiomatic Roslyn approach is `dotnet_diagnostic.HFCxxxx.severity = error` editorconfig key. Refactor candidate. Source: auditor. Reconciliation: Row: DW-0056; Accepted constraint 2026-05-12; Evidence: existing `DriftAnalyzerConfigOptionsTests` and descriptor contract tests pin severity behavior; Risk: likelihood low, impact medium only if descriptor allocation appears in perf evidence; Decision owner: Story 11.4; Reopen trigger: performance lane or analyzer host profiling shows descriptor cloning cost.
status: done 2026-12-03
archived: 2026-12-04
resolution: Reused bounded severity-specific descriptors for structural and metadata drift while preserving descriptor metadata and configured severity.

### DW-790: Cross-file duplicate origin path detail in invariant diagnostic [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:654-674`] — When the same identity appears across two baseline files, only the second file's path is reported. Track the conflicting origin pair. Source: edge. Reconciliation: Row: DW-0059; Accepted constraint 2026-05-12; Evidence: `DuplicateIdentityAcrossBaselineFiles_FailsClosed_NoLastWriterWins` and structural diagnostic-shape comparison pin fail-closed behavior; Risk: likelihood low, impact low because the diagnostic still names the duplicate identity and one baseline path; Decision owner: Story 11.4; Reopen trigger: users report duplicate-baseline triage ambiguity in multi-baseline projects.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:654-674
reason: **DEF-9-1A-5 — Cross-file duplicate origin path detail in invariant diagnostic** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:654-674`] — When the same identity appears across two baseline files, only the second file's path is reported. Track the conflicting origin pair. Source: edge. Reconciliation: Row: DW-0059; Accepted constraint 2026-05-12; Evidence: `DuplicateIdentityAcrossBaselineFiles_FailsClosed_NoLastWriterWins` and structural diagnostic-shape comparison pin fail-closed behavior; Risk: likelihood low, impact low because the diagnostic still names the duplicate identity and one baseline path; Decision owner: Story 11.4; Reopen trigger: users report duplicate-baseline triage ambiguity in multi-baseline projects.
status: done 2026-12-03
archived: 2026-12-04
resolution: Reported both sanitized cross-file origins in HFC1064 while preserving deterministic fail-closed behavior and diagnostic property keys.

### DW-791: Truncation `sortKey: "~~~~|Truncation"` is misleading [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1380-1387`] — Truncation diagnostic is appended after sorting/capping; the ordering sentinel serves no purpose. Code clarity. Source: blind. Reconciliation: Row: DW-0060; Accepted constraint 2026-05-12; Evidence: `LoadPhaseDiagnostics_AreCappedAndTruncated` and existing ordering/truncation tests pin actual emitted behavior; Risk: likelihood low, impact none to users because sort key is internal; Decision owner: Story 11.4; Reopen trigger: truncation sort behavior becomes externally visible or confusing in future report output.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1380-1387
reason: **DEF-9-1A-6 — Truncation `sortKey: "~~~~|Truncation"` is misleading** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1380-1387`] — Truncation diagnostic is appended after sorting/capping; the ordering sentinel serves no purpose. Code clarity. Source: blind. Reconciliation: Row: DW-0060; Accepted constraint 2026-05-12; Evidence: `LoadPhaseDiagnostics_AreCappedAndTruncated` and existing ordering/truncation tests pin actual emitted behavior; Risk: likelihood low, impact none to users because sort key is internal; Decision owner: Story 11.4; Reopen trigger: truncation sort behavior becomes externally visible or confusing in future report output.
status: done 2026-12-03
archived: 2026-12-04
resolution: Removed the unused truncation sort override and verified summaries still follow capped diagnostics in both phases.

### DW-793: Dictionary allocation cost in `CompareContract` [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1055-1058`] — Builds two dictionaries plus enumerates both lists per contract; sorted-merge walk would avoid four allocations per contract. Source: blind. Reconciliation: Row: DW-0062; Accepted constraint 2026-05-12; Evidence: performance lane passed after enabling real drift options; Risk: likelihood low, impact low for bounded fixture sizes; Decision owner: Story 11.4; Reopen trigger: perf benchmark median/p95 exceeds the NFR budget or baseline max sizes are raised.

origin: migrated from legacy ledger ("Deferred from: code review of 9-1-build-time-drift-detection chunk A (2026-05-07)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1055-1058
reason: **DEF-9-1A-8 — Dictionary allocation cost in `CompareContract`** [`src/Hexalith.FrontComposer.SourceTools/Drift/DriftDetection.cs:1055-1058`] — Builds two dictionaries plus enumerates both lists per contract; sorted-merge walk would avoid four allocations per contract. Source: blind. Reconciliation: Row: DW-0062; Accepted constraint 2026-05-12; Evidence: performance lane passed after enabling real drift options; Risk: likelihood low, impact low for bounded fixture sizes; Decision owner: Story 11.4; Reopen trigger: perf benchmark median/p95 exceeds the NFR budget or baseline max sizes are raised.
status: done 2026-12-03
archived: 2026-12-04
resolution: Replaced two property dictionaries and eagerly allocated difference lists with one ordinal lookup and lazy removal tracking, preserving rename and diagnostic order.

### DW-822: `IsSafeIdentifier` accepts trailing dots/underscores [`src/Hexalith.FrontComposer.Mcp/Schema/InMemorySchemaBaselineProvider.cs:877-892`] — Identifiers like `a-.-.-.-...x` slip past the safe-identifier check; not exploitable since the static dictionary lookup will fail, but tighten in a defense-in-depth follow-up. Owner: v1.x identifier-policy hardening. Sources: blind. Reconciliation: Row: DW-0091; Final classification 2026-05-14: accepted-constraint; Decision owner: MCP v1.x contract-hardening owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate (2026-05-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Schema/InMemorySchemaBaselineProvider.cs:877-892
reason: **DEF-1 — `IsSafeIdentifier` accepts trailing dots/underscores** [`src/Hexalith.FrontComposer.Mcp/Schema/InMemorySchemaBaselineProvider.cs:877-892`] — Identifiers like `a-.-.-.-...x` slip past the safe-identifier check; not exploitable since the static dictionary lookup will fail, but tighten in a defense-in-depth follow-up. **Owner:** v1.x identifier-policy hardening. Sources: blind. Reconciliation: Row: DW-0091; Final classification 2026-05-14: accepted-constraint; Decision owner: MCP v1.x contract-hardening owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject edge and adjacent separators in local baseline lookup without changing runtime keys or public provenance.

### DW-927: Double token fetch on Subscribe [`Infrastructure/EventStore/ProjectionSubscriptionService.cs:369-379`] — Pre-flight + StartAsync each call the token provider. Performance optimization, not correctness. Owner: Epic 9 backlog. Sources: B09+E20. Reconciliation: Row: DW-0196; Final classification 2026-05-14: split-to-named-story; Target owner: Story 10.6 benchmark/release guard follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 10.6 benchmark/release guard follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 7-1-oidc-saml-authentication-integration (2026-05-01)"), 2026-08-27
location: ProjectionSubscriptionService.cs:369-379
reason: **D2 — Double token fetch on Subscribe** [`Infrastructure/EventStore/ProjectionSubscriptionService.cs:369-379`] — Pre-flight + StartAsync each call the token provider. Performance optimization, not correctness. **Owner:** Epic 9 backlog. Sources: B09+E20. Reconciliation: Row: DW-0196; Final classification 2026-05-14: split-to-named-story; Target owner: Story 10.6 benchmark/release guard follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 10.6 benchmark/release guard follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reuse the validated preflight bearer for the first transport callback only, preserving cancellation and fresh reconnect credentials.

### DW-1260: `AddSlotOverride` registers a separate `ProjectionSlotDescriptorSource` singleton per call rather than aggregating [`ProjectionSlotServiceCollectionExtensions.cs:135`] — descriptors are aggregation containers, not renderers; AC6 applies to renderer DI registrations, not configuration data. Aggregating via `ConfigureOptions<>` would be cleaner but is design polish. Reconciliation: Row: DW-0529; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotServiceCollectionExtensions.cs:135.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group B — Shell Runtime (2026-04-30)"), 2026-08-27
location: ProjectionSlotServiceCollectionExtensions.cs:135
reason: GB-D32 — `AddSlotOverride` registers a separate `ProjectionSlotDescriptorSource` singleton per call rather than aggregating [`ProjectionSlotServiceCollectionExtensions.cs:135`] — descriptors are aggregation containers, not renderers; AC6 applies to renderer DI registrations, not configuration data. Aggregating via `ConfigureOptions<>` would be cleaner but is design polish. Reconciliation: Row: DW-0529; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC14-AC16, AC30; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: ProjectionSlotServiceCollectionExtensions.cs:135.
status: done 2026-12-04
archived: 2026-12-04
resolution: Aggregate override registrations without changing explicit-source ordering or earlier provider snapshots.

### DW-1268: `markup.ShouldContain("04/14/2026")` couples to InvariantCulture date format string; brittle to FluentDataGrid markup changes [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:257`] — once GC-P5 lands FakeTimeProvider this becomes deterministic; format-specific assertion remains brittle but acceptable Story 6-3 scope. Reconciliation: Row: DW-0537; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:257.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: markup.Sh
reason: GC-D5 — `markup.ShouldContain("04/14/2026")` couples to InvariantCulture date format string; brittle to FluentDataGrid markup changes [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:257`] — once GC-P5 lands FakeTimeProvider this becomes deterministic; format-specific assertion remains brittle but acceptable Story 6-3 scope. Reconciliation: Row: DW-0537; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.4; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:257.
status: done 2026-12-04
archived: 2026-12-04
resolution: Assert the exact generated Last changed field in both the Counter grid row and the Level 4 replacement, using the fixed timestamp and invariant culture.

### DW-1274: `CounterCountSlot` uses `<span><strong>` instead of spec-recommended `FluentBadge` shape [`samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor:5-7`] — spec line 225 explicitly says recommended shapes are non-normative; current shape preserves typed-identity / default-callable / soft-fail invariants. Reconciliation: Row: DW-0543; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor:5-7.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor:5-7
reason: GC-D11 — `CounterCountSlot` uses `<span><strong>` instead of spec-recommended `FluentBadge` shape [`samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor:5-7`] — spec line 225 explicitly says recommended shapes are non-normative; current shape preserves typed-identity / default-callable / soft-fail invariants. Reconciliation: Row: DW-0543; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.3; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.3.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: samples/Counter/Counter.Web/Components/Slots/CounterCountSlot.razor:5-7.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use the Fluent count badge with stable per-instance accessible label references, preserving compact delegation; verify the sample in bUnit and Chromium.

### DW-1278: Repeated renders with different RenderContext / culture / density / read-only / parent values not exercised at sample (Testing Standards line 419) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — multi-render variations covered by Shell registry tests; sample-level multiplication would be combinatorial bloat. Reconciliation: Row: DW-0547; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs
reason: GC-D15 — Repeated renders with different RenderContext / culture / density / read-only / parent values not exercised at sample (Testing Standards line 419) [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs`] — multi-render variations covered by Shell registry tests; sample-level multiplication would be combinatorial bloat. Reconciliation: Row: DW-0547; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC14-AC16, AC30; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs.
status: done 2026-12-04
archived: 2026-12-04
resolution: Exercise the generated Counter slot across repeated renders, a fresh row and view context, density changes, and independent numeric and UI cultures.

### DW-1280: `ProjectionSlotRegistry` constructor enumerates sources eagerly; bUnit test ordering invariant (AddSlotOverride must precede first GetRequiredService<IProjectionSlotRegistry>) [`src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs:26-50`] — current behavior is correct and tests honor the ordering. Document the invariant alongside Story 6-5 dev-overlay UX. Reconciliation: Row: DW-0549; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs:26-50.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs:26-50
reason: GC-D17 — `ProjectionSlotRegistry` constructor enumerates sources eagerly; bUnit test ordering invariant (AddSlotOverride must precede first GetRequiredService<IProjectionSlotRegistry>) [`src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs:26-50`] — current behavior is correct and tests honor the ordering. Document the invariant alongside Story 6-5 dev-overlay UX. Reconciliation: Row: DW-0549; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC5-AC13, AC26-AC29, AC33-AC34; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: src/Hexalith.FrontComposer.Shell/Services/ProjectionSlots/ProjectionSlotRegistry.cs:26-50.
status: done 2026-12-03
archived: 2026-12-04
resolution: Documented host and bUnit registration before service resolution, the immutable registry snapshot, and Debug-only overlay annotations.

### DW-1286: Multiple `ShouldContain` calls inside one `WaitForAssertionAsync` callback hide which assertion fails first [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:213-223,251-260`] — bUnit polling pattern; failure diagnosis is degraded but acceptable test-quality polish. Reconciliation: Row: DW-0555; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:213-223,251-260.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:213-223
reason: GC-D23 — Multiple `ShouldContain` calls inside one `WaitForAssertionAsync` callback hide which assertion fails first [`tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:213-223,251-260`] — bUnit polling pattern; failure diagnosis is degraded but acceptable test-quality polish. Reconciliation: Row: DW-0555; Final classification 2026-05-13: accepted-with-risk; Decision owner: Story 11.6 release owner; AC coverage: AC17-AC20, AC35; Score: impact=low/medium; risk=low; cost=medium/high; adjacency=accepted; Rationale: Low release-readiness risk or existing lower-level evidence is sufficient for this release pass.; Validation/evidence: focused Story 11.6 Shell/Counter validation plus historical source row; revisit on matching regression or adopter request; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Evidence: tests/Hexalith.FrontComposer.Shell.Tests/Generated/CounterStoryVerificationTests.cs:213-223,251-260.
status: done 2026-12-04
archived: 2026-12-04
resolution: Aggregate independent failures in the original two Counter slot render waits without losing synchronization, row, field or HFC1039 checks.

### DW-1289: Sample teaches project-reference analyzer pattern instead of NuGet-style consumption [`samples/Counter/Counter.Web/Counter.Web.csproj:11-15`] — sample architectural pattern; documentation polish for adopter onboarding. Reconciliation: Row: DW-0558; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: samples/Counter/Counter.Web/Counter.Web.csproj:11-15.

origin: migrated from legacy ledger ("Deferred from: code review of 6-3-level-3-slot-level-field-replacement, Group C — Counter Sample (2026-04-30)"), 2026-08-27
location: samples/Counter/Counter.Web/Counter.Web.csproj:11-15
reason: GC-D26 — Sample teaches project-reference analyzer pattern instead of NuGet-style consumption [`samples/Counter/Counter.Web/Counter.Web.csproj:11-15`] — sample architectural pattern; documentation polish for adopter onboarding. Reconciliation: Row: DW-0558; Final classification 2026-05-13: split-to-named-story; Decision owner: Story 11.7; AC coverage: AC17-AC20, AC35; Score: impact=variable; risk=variable; cost=medium/high; adjacency=split; Rationale: Outside Story 11.6 bounded Shell/sample release-readiness scope; routed to Story 11.7.; Validation/evidence: not impacted in Story 11.6; historical source row preserved; Matrix: _bmad-output/implementation-artifacts/11-6-row-evidence-matrix.md; Previous owner was Story 11.6; Related: Story 11.7; Evidence: samples/Counter/Counter.Web/Counter.Web.csproj:11-15.
status: done 2026-12-04
archived: 2026-12-04
resolution: Document the private SourceTools NuGet reference in each adopting compilation while keeping the Counter source build unchanged.

### DW-1317: `Tool.Description = null` round-trip via SDK serializer — pre-existing pattern from Story 8-1 mapping; serializer behavior to be pinned by the future SDK adapter-boundary snapshot test. Owner: Patch P20 in this same story (boundary tests). [`src/Hexalith.FrontComposer.Mcp/FrontComposerMcpProtocolMapper.cs`] Reconciliation: Row: DW-0586; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-2-hallucination-rejection-and-tenant-scoped-tools (2026-05-02)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/FrontComposerMcpProtocolMapper.cs
reason: `Tool.Description = null` round-trip via SDK serializer — pre-existing pattern from Story 8-1 mapping; serializer behavior to be pinned by the future SDK adapter-boundary snapshot test. **Owner:** Patch P20 in this same story (boundary tests). [`src/Hexalith.FrontComposer.Mcp/FrontComposerMcpProtocolMapper.cs`] Reconciliation: Row: DW-0586; Final classification 2026-05-14: split-to-named-story; Target owner: Story 11.7 EventStore/release-governance follow-up; Decision owner: Story 12.2 release certification; Rationale: row is adjacent to MCP certification or non-runtime scope and is not required to block MCP v1 release after Story 11.5 evidence; Downstream MCP impact: none or contract-adjacent as recorded in the Story 12.2 release-owner summary; Close trigger: Story 11.7 EventStore/release-governance follow-up lands or explicitly accepts the row with its own evidence; Evidence: Story 11.5 row-scoped matrix, Story 12.1 routing update, and Story 12.2 inventory/validation; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Added an in-memory SDK tools/list regression for absent and present manifest command descriptions.

### DW-1329: `McpManifestEmitter` builds source via raw string concatenation; new positional record params are appended by hand-written `sb.AppendLine` calls with no compile-time check that emission and the Contracts record stay in sync. Owner: source-gen robustness. [`src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs`] Reconciliation: Row: DW-0598; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents re-review (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs
reason: `McpManifestEmitter` builds source via raw string concatenation; new positional record params are appended by hand-written `sb.AppendLine` calls with no compile-time check that emission and the Contracts record stay in sync. **Owner:** source-gen robustness. [`src/Hexalith.FrontComposer.SourceTools/Emitters/McpManifestEmitter.cs`] Reconciliation: Row: DW-0598; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Emit contract-anchored named arguments and compile the result to check full constructor bindings, deep descriptor values and unchanged fingerprints.

### DW-1332: `Render_StatusOverviewProjection_GroupsBySemanticBadgeSlot` uses full-text `ShouldBe` while sibling tests use `ShouldContain`; brittle on cosmetic changes. Owner: test-style alignment. [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs`] Reconciliation: Row: DW-0601; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents re-review (2026-05-04)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs
reason: `Render_StatusOverviewProjection_GroupsBySemanticBadgeSlot` uses full-text `ShouldBe` while sibling tests use `ShouldContain`; brittle on cosmetic changes. **Owner:** test-style alignment. [`tests/Hexalith.FrontComposer.Mcp.Tests/Rendering/McpMarkdownProjectionRendererTests.cs`] Reconciliation: Row: DW-0601; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Assert the exact nonblank status overview lines and grouping order without pinning blank lines or platform line endings.

### DW-1333: `McpProjectionRenderRequest.Items` is `IReadOnlyList<object>` of boxed values with no defensive copy; concurrent callers can mutate elements mid-render. Owner: request immutability. [`src/Hexalith.FrontComposer.Mcp/Rendering/McpProjectionRenderModels.cs`] Reconciliation: Row: DW-0602; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-4-projection-rendering-for-agents re-review (2026-05-04)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Rendering/McpProjectionRenderModels.cs
reason: `McpProjectionRenderRequest.Items` is `IReadOnlyList<object>` of boxed values with no defensive copy; concurrent callers can mutate elements mid-render. **Owner:** request immutability. [`src/Hexalith.FrontComposer.Mcp/Rendering/McpProjectionRenderModels.cs`] Reconciliation: Row: DW-0602; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Captured caller row membership before formatting without changing the public request or cloning projection objects.

### DW-1342: `.All(...)` perf scan over un-truncated input — `SchemaMigrationDeltaAnalyzer.cs:121-127` now does a 3-pass scan over the unbounded `deltas` list. Fine at `MaxDeltaCount=25`; perf trap if budget raised. Owner: v1.x perf hygiene. Reconciliation: Row: DW-0611; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group B re-review (2026-05-05)"), 2026-08-27
location: SchemaMigrationDeltaAnalyzer.cs:121-127
reason: `.All(...)` perf scan over un-truncated input — `SchemaMigrationDeltaAnalyzer.cs:121-127` now does a 3-pass scan over the unbounded `deltas` list. Fine at `MaxDeltaCount=25`; perf trap if budget raised. **Owner:** v1.x perf hygiene. Reconciliation: Row: DW-0611; Final classification 2026-05-14: accepted-constraint; Decision owner: Story 11.2 diagnostic/docs governance owner; Likelihood: low; Impact: low to medium; Release risk: non-blocking for v1 with documented trigger; Downstream impact: agent/adopter behavior remains stable for v1; Evidence: Story 11.5 D11/DN9/DN14/DN15 notes, row-scoped matrix, and Story 12.2 release-owner summary; Expiry/revalidation trigger: public MCP category/key changes, descriptor-registry mutability, build-time corpus signing/baseline materialization, or a consumer parsing diagnostic polish strings as contract input; Release-note requirement: required only if public machine keys/categories or corpus/fingerprint publication semantics change; Regression guard: Story11_5ResolutionTests, AggregateManifestIntegrityTests, SchemaNegotiationPrecedenceMatrixTests, AuthContextAccessorTests, and diagnostic docs governance tests as applicable; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Compute the full compatibility decision in one traversal and reuse it for markers, preserving ranking and output budgets with truncation regression tests.

### DW-1347: `IsHiddenOrUnknown` and `IsStaleDescriptor` hardcoded `false` at runtime gate — visibility/policy filtering happens upstream so hidden/stale precedence in the negotiator is unreachable from production paths. AC2/AC3 hold by flow ordering. Document the constraint. Owner: Story 8-6a doc update or unit-test-only invariant. [`src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:29-30,55-56`] Reconciliation: Row: DW-0616; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Group A re-review (2026-05-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:29-30
reason: `IsHiddenOrUnknown` and `IsStaleDescriptor` hardcoded `false` at runtime gate — visibility/policy filtering happens upstream so hidden/stale precedence in the negotiator is unreachable from production paths. AC2/AC3 hold by flow ordering. Document the constraint. **Owner:** Story 8-6a doc update or unit-test-only invariant. [`src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiationRuntimeGate.cs:29-30,55-56`] Reconciliation: Row: DW-0616; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Document where retained MCP admission rejects unknown, hidden, and stale descriptors and verify stale resources bypass schema negotiation.

### DW-1354: JSONPath ambiguity for field/metadata names containing `.` — `"$.Fields." + name` produces a structurally meaningless JSONPath when `name` contains a `.`. Diagnostic only, not fingerprint material per AC11. Owner: JSONPath escape / bracket-quote follow-up if a future consumer parses the path. [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:112,124,132,136,140,261`] Reconciliation: Row: DW-0623; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Chunk 1 re-review (2026-05-06)"), 2026-08-27
location: src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:112
reason: JSONPath ambiguity for field/metadata names containing `.` — `"$.Fields." + name` produces a structurally meaningless JSONPath when `name` contains a `.`. Diagnostic only, not fingerprint material per AC11. **Owner:** JSONPath escape / bracket-quote follow-up if a future consumer parses the path. [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:112,124,132,136,140,261`] Reconciliation: Row: DW-0623; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Quote literal field and metadata names without changing which findings survive the cap.

### DW-1355: `TruncatePath` cosmetic edge cases — final length is `MaxPathLength + 3` after `"..."` suffix; does not handle multi-boundary surrogates clustered at the cut, nor NFD combining marks straddling the boundary. Already partially deferred in Group B (line 297). Diagnostic only. Owner: future Unicode-aware truncation follow-up. Reconciliation: Row: DW-0624; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Chunk 1 re-review (2026-05-06)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj
reason: `TruncatePath` cosmetic edge cases — final length is `MaxPathLength + 3` after `"..."` suffix; does not handle multi-boundary surrogates clustered at the cut, nor NFD combining marks straddling the boundary. Already partially deferred in Group B (line 297). Diagnostic only. **Owner:** future Unicode-aware truncation follow-up. Reconciliation: Row: DW-0624; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Keep a combining sequence intact at the path cut without changing the prior path cap or fingerprint.

### DW-1359: LINQ allocation patterns in a Roslyn-analyzer-host-loaded library — repeated `OrderBy().ThenBy().ToList()` + collection-expression spreads create multiple intermediate lists. Acceptable at `MaxDeltaCount = 25`; perf trap if budget grows. Owner: v1.x perf hygiene. [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:195-213`] Reconciliation: Row: DW-0628; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Chunk 1 re-review (2026-05-06)"), 2026-08-27
location: src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:195-213
reason: LINQ allocation patterns in a Roslyn-analyzer-host-loaded library — repeated `OrderBy().ThenBy().ToList()` + collection-expression spreads create multiple intermediate lists. Acceptable at `MaxDeltaCount = 25`; perf trap if budget grows. **Owner:** v1.x perf hygiene. [`src/Hexalith.FrontComposer.Schema/Diagnostics/SchemaMigrationDeltaAnalyzer.cs:195-213`] Reconciliation: Row: DW-0628; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reduce sorting buffers for tiny and truncated migration results while preserving stable ordering and marker budgets; verify cross-target builds, tied paths and targeted allocation measurements.

### DW-1361: `Hexalith.FrontComposer.Schema.csproj` does NOT declare the netstandard2.0 polyfill packages that `Hexalith.FrontComposer.Contracts.csproj` declares — D9 spec line 240 cites Contracts as the reference pattern, but Contracts declares `System.Collections.Immutable`, `System.ComponentModel.Annotations`, `System.Text.Json`, `System.Threading.Tasks.Extensions` for the netstandard2.0 facet (Contracts.csproj:7-14); Schema declares none. Currently fine — analyzer source uses only BCL-resident types — but a future `System.Text.Json` use would silently break the netstandard2.0 facet. Owner: align with Contracts pattern when first JSON dependency lands, or document the divergence explicitly. Reconciliation: Row: DW-0630; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.

origin: migrated from legacy ledger ("Deferred from: code review of 8-6a-schema-negotiation-runtime-gate Chunk 1 re-review (2026-05-06)"), 2026-08-27
location: Hexalith.FrontComposer.Schema.cs
reason: `Hexalith.FrontComposer.Schema.csproj` does NOT declare the netstandard2.0 polyfill packages that `Hexalith.FrontComposer.Contracts.csproj` declares — D9 spec line 240 cites Contracts as the reference pattern, but Contracts declares `System.Collections.Immutable`, `System.ComponentModel.Annotations`, `System.Text.Json`, `System.Threading.Tasks.Extensions` for the netstandard2.0 facet (Contracts.csproj:7-14); Schema declares none. Currently fine — analyzer source uses only BCL-resident types — but a future `System.Text.Json` use would silently break the netstandard2.0 facet. **Owner:** align with Contracts pattern when first JSON dependency lands, or document the divergence explicitly. Reconciliation: Row: DW-0630; Final classification 2026-05-14: resolved; Decision owner: Story 12.2 release certification; Evidence: Story 11.5 source/tests and Story 12.2 MCP validation (`dotnet test tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release`, 291 passed); Negative cases covered: negotiation rejection, hidden/unknown precedence, tenant-gated admission, schema/fingerprint mismatch, descriptor stripping, redaction, culture-invariant public categories, memoized deterministic retry, and zero side effects before admission; Downstream impact: MCP v1 contract evidence closed; Release-note requirement: none unless public machine keys change; Regression guard: focused MCP tests named in Story 11.5 Dev Agent Record; Previous owner was Story 11.5.
status: done 2026-12-04
archived: 2026-12-04
resolution: Document Schema dependency ownership and verify the actual dependency graph on both targets.

### DW-1393: `baselinePolicy` long-prose field in `compatibility-suppressions.json` is unvalidated (length, forbidden tokens, abs paths). Pre-existing, not in Story 11.2 schema scope. (edge)

origin: migrated from legacy ledger ("Deferred from: code review of story-11-2-diagnostic-registry-and-documentation-governance-follow-ups (2026-05-11)"), 2026-08-27
location: compatibility-suppressions.json
reason: `baselinePolicy` long-prose field in `compatibility-suppressions.json` is unvalidated (length, forbidden tokens, abs paths). Pre-existing, not in Story 11.2 schema scope. (edge)
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject the obsolete baselinePolicy member at both live validation boundaries, including malformed duplicate-member input, without echoing its contents.

### DW-1483: `_file_matches_evidence_glob` recursive `` fallback over-broadens: P128 tightened the bespoke matcher but `` recursive walk still scans interior segments. Defensible because allowlist is narrow. Pick up alongside P162 (replace bespoke matcher with `pathspec`). Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:822-828` area.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:822-828
reason: **CR-12-4-Def40 — `_file_matches_evidence_glob` recursive `**` fallback over-broadens:** P128 tightened the bespoke matcher but `**` recursive walk still scans interior segments. Defensible because allowlist is narrow. Pick up alongside P162 (replace bespoke matcher with `pathspec`). Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:822-828` area.
status: done 2026-12-04
archived: 2026-12-04
resolution: Match the evidence allowlist by root-relative components, preserve recursive SBOMs and the exact selected attestation, and cover both boundaries with scanner and classifier regressions.

### DW-1487: Unbounded `unresolved_candidate.parents` walk on adversarial `artifact_path`: Depth-bomb scenario for `manifest_diagnostics` path inspection. Operator-controlled inputs are already constrained via `normalize_under_root`. Pick up if a depth-bomb threat surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1159-1167`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run round 8 verification (2026-05-19)"), 2026-08-27
location: eng/release_evidence.py:1159-1167
reason: **CR-12-4-Def44 — Unbounded `unresolved_candidate.parents` walk on adversarial `artifact_path`:** Depth-bomb scenario for `manifest_diagnostics` path inspection. Operator-controlled inputs are already constrained via `normalize_under_root`. Pick up if a depth-bomb threat surfaces. Owner: release-evidence helper maintainer. Evidence: `eng/release_evidence.py:1159-1167`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject malformed package paths before probing the filesystem and bound valid link checks to the package directory and leaf. Preserve symbol and checksum verification.

### DW-1504: `evidence_id` distinct from `gate_id` in manual-log template: Edge Case Hunter EC-68 — Evidence Status Contract requires `evidence_id` for `completed` rows; template has only `Stable gate id`. Pick up alongside the first manual `completed` row when the field's necessity is concretely tested. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/manual-log-template.md`, contract at `_bmad-output/implementation-artifacts/12-5-accessibility-and-stakeholder-acceptance-evidence-pack.md:55`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-5-accessibility-and-stakeholder-acceptance-evidence-pack (2026-05-19)"), 2026-08-27
location: docs/accessibility-verification/manual-log-template.md
reason: **CR-12-5-Def03 — `evidence_id` distinct from `gate_id` in manual-log template:** Edge Case Hunter EC-68 — Evidence Status Contract requires `evidence_id` for `completed` rows; template has only `Stable gate id`. Pick up alongside the first manual `completed` row when the field's necessity is concretely tested. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/manual-log-template.md`, contract at `_bmad-output/implementation-artifacts/12-5-accessibility-and-stakeholder-acceptance-evidence-pack.md:55`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Required candidate-scoped evidence IDs for completed manual runs and linked the canonical gate to the selected run while preserving prior runs in the manifest.

### DW-1505: `environment` object aggregation in manual evidence rows: Edge Case Hunter EC-69 — OS/Browser/AT/AT-version are scattered across template fields and matrix columns; a structured `environment: { os, browser, at, at_version }` object would simplify schema validation. Pick up when first `completed` row is recorded. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:63-67`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-5-accessibility-and-stakeholder-acceptance-evidence-pack (2026-05-19)"), 2026-08-27
location: docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:63-67
reason: **CR-12-5-Def04 — `environment` object aggregation in manual evidence rows:** Edge Case Hunter EC-69 — OS/Browser/AT/AT-version are scattered across template fields and matrix columns; a structured `environment: { os, browser, at, at_version }` object would simplify schema validation. Pick up when first `completed` row is recorded. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md:63-67`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Added a structured environment object keyed to each evidence record, with explicit AT version and no-AT real-device examples.

### DW-1506: Browser/OS/AT version format and date format constraints undefined: Edge Case Hunter EC-27, EC-28 — template fields are free-form; "NVDA 2025" vs "NVDA 2025.3.1" both pass, dates can be ISO or locale. AC32 freshness checks can't reliably compare versions/dates across rows. Pick up when first manual evidence row is recorded. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/manual-log-template.md:7,10-12`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-5-accessibility-and-stakeholder-acceptance-evidence-pack (2026-05-19)"), 2026-08-27
location: docs/accessibility-verification/manual-log-template.md:7
reason: **CR-12-5-Def05 — Browser/OS/AT version format and date format constraints undefined:** Edge Case Hunter EC-27, EC-28 — template fields are free-form; "NVDA 2025" vs "NVDA 2025.3.1" both pass, dates can be ISO or locale. AC32 freshness checks can't reliably compare versions/dates across rows. Pick up when first manual evidence row is recorded. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/manual-log-template.md:7,10-12`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Specified the local observation date and exact reported OS, browser and assistive-technology versions and builds, including bundled AT.

### DW-1510: Schema example for `ready` / `ready-with-accepted-constraints` packs: Edge Case Hunter EC-53 — README only shows the `blocked` shape; no exemplar YAML for the more restrictive classifications. A future operator producing a `ready` pack has no schema to validate against. Pick up when the first non-blocked pack is required. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/README.md:69-73`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-5-accessibility-and-stakeholder-acceptance-evidence-pack (2026-05-19)"), 2026-08-27
location: docs/accessibility-verification/README.md:69-73
reason: **CR-12-5-Def09 — Schema example for `ready` / `ready-with-accepted-constraints` packs:** Edge Case Hunter EC-53 — README only shows the `blocked` shape; no exemplar YAML for the more restrictive classifications. A future operator producing a `ready` pack has no schema to validate against. Pick up when the first non-blocked pack is required. Owner: accessibility-evidence-pack maintainer. Evidence: `docs/accessibility-verification/README.md:69-73`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Added fictional ready and ready-with-accepted-constraints YAML examples with canonical gate mapping, sign-offs and freshness rules.

### DW-1518: `parse_release_timestamp` 5-minute future-skew tolerance is silent: Blind Hunter BH-011 + Edge Case Hunter EC-38 — auditors cannot tell from logs that an approval timestamp was accepted within a 5-minute skew window. Pick up alongside diagnostic-clarity batch. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1069-1071`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:1069-1071
reason: **CR-12-4-Def59 — `parse_release_timestamp` 5-minute future-skew tolerance is silent:** Blind Hunter BH-011 + Edge Case Hunter EC-38 — auditors cannot tell from logs that an approval timestamp was accepted within a 5-minute skew window. Pick up alongside diagnostic-clarity batch. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1069-1071`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Accepted positive approval timestamp skew within the existing five-minute limit is recorded in readiness evidence and hosted logs. Approval and expiry use one UTC clock sample, and the authorization rules are unchanged.

### DW-1519: `parse_release_timestamp` date-only short-circuit relies on Python-version-specific parsing: Blind Hunter BH-012 — `dt.date.fromisoformat("20260519")` raises ValueError in Python <3.11. CI uses 3.12; pick up if Python downgrade is considered. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1057-1067`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: eng/release_evidence.py:1057-1067
reason: **CR-12-4-Def60 — `parse_release_timestamp` date-only short-circuit relies on Python-version-specific parsing:** Blind Hunter BH-012 — `dt.date.fromisoformat("20260519")` raises ValueError in Python <3.11. CI uses 3.12; pick up if Python downgrade is considered. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1057-1067`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Recognize ISO calendar and week dates consistently across Python versions, and verify date-only fallback timestamps block publication without changing valid datetime rules.

### DW-1526: `decisionJson.ShouldContain(...)` substring assertion weakness in CiGovernanceTests: Blind Hunter BH-035 — passes if blocking text appears anywhere in the JSON. Pick up alongside test-assertion strengthening batch. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2592-2647`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: decisionJson.Sh
reason: **CR-12-4-Def67 — `decisionJson.ShouldContain(...)` substring assertion weakness in CiGovernanceTests:** Blind Hunter BH-035 — passes if blocking text appears anywhere in the JSON. Pick up alongside test-assertion strengthening batch. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:2592-2647`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Asserted exact malformed-evidence reasons in the blocking array and proved fallback copies and substring look-alikes cannot satisfy the guard.

### DW-1528: `attested-without-bundle` fixture uses `attestation_bundle: false` instead of `null`/`{}`: Blind Hunter BH-038 + Edge Case Hunter EC-31 — fixture hygiene. Pick up alongside fixture-shape audit. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json:2862-2877`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: tests/ci-governance/fixtures/release-readiness-cases.json:2862-2877
reason: **CR-12-4-Def69 — `attested-without-bundle` fixture uses `attestation_bundle: false` instead of `null`/`{}`:** Blind Hunter BH-038 + Edge Case Hunter EC-31 — fixture hygiene. Pick up alongside fixture-shape audit. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json:2862-2877`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Delete the inherited attestation bundle member and reseal only the missing-bundle fixture. The Quality Python regression proves the base is populated, the merged member is absent, and the sole blocker is missing bundle evidence. The readiness fixture corpus passed all 58 cases.

### DW-1530: `release-manifest-valid.json` fixture uses placeholder `helper_version.content_sha256 = "ffffff...ffff"`: Blind Hunter BH-048 — name "valid" is misleading for a fixture that triggers the drift path. Pick up alongside fixture rename + helper-bytes-aware re-seal. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-manifest-valid.json:2695-2697`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 9)"), 2026-08-27
location: release-manifest-valid.json
reason: **CR-12-4-Def71 — `release-manifest-valid.json` fixture uses placeholder `helper_version.content_sha256 = "ffffff...ffff"`:** Blind Hunter BH-048 — name "valid" is misleading for a fixture that triggers the drift path. Pick up alongside fixture rename + helper-bytes-aware re-seal. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-manifest-valid.json:2695-2697`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Renamed the offline structural fixture, checked the exact helper byte digest on production prepare output, and proved typed stale-hash rejection for both live manifest schemas.

### DW-1551: P219 inverse `attestation_bundle` check fixture inheritance: any `approved-unsupported` fixture that doesn't explicitly override `attestation_bundle` inherits the populated bundle from base: Blind Hunter BH-F23 — tests only assert `classification=blocked` (still expected), so the new reason hides until reason-specific assertions land. Pick up alongside Def69 fixture-shape audit and Def67 exact-reasons-set strengthening. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json:base + per-case`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-19, round 10)"), 2026-08-27
location: tests/ci-governance/fixtures/release-readiness-cases.json:base
reason: **CR-12-4-Def92 — P219 inverse `attestation_bundle` check fixture inheritance: any `approved-unsupported` fixture that doesn't explicitly override `attestation_bundle` inherits the populated bundle from base:** Blind Hunter BH-F23 — tests only assert `classification=blocked` (still expected), so the new reason hides until reason-specific assertions land. Pick up alongside Def69 fixture-shape audit and Def67 exact-reasons-set strengthening. Owner: governance-tests maintainer. Evidence: `tests/ci-governance/fixtures/release-readiness-cases.json:base + per-case`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Remove the unintentionally inherited bundle from six fallback-negative cases, align their package statuses, and reseal. Preserve both deliberate inverse violations, deleting only the inherited digest from the intended no-digest bundle. Fixed-clock Quality tests pin the exact blockers and non-authorization; all 58 readiness cases passed.

### DW-1556: P246's immutable-spread refactor still mutates `decision["grouped_reasons"]["blocking"]` in place after `classify_release_payload` returns: Blind Hunter MEDIUM-3 — internal-only mutation; not externally observable today. Inconsistent with P246's "treat evidence as read-only" goal. Pick up alongside the next typed-contract refactor. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:2502-2512`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-20, round 11)"), 2026-08-27
location: eng/release_evidence.py:2502-2512
reason: **CR-12-4-Def97 — P246's immutable-spread refactor still mutates `decision["grouped_reasons"]["blocking"]` in place after `classify_release_payload` returns:** Blind Hunter MEDIUM-3 — internal-only mutation; not externally observable today. Inconsistent with P246's "treat evidence as read-only" goal. Pick up alongside the next typed-contract refactor. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:2502-2512`.
status: done 2026-12-03
archived: 2026-12-04
resolution: Degraded concurrency probes now replace the decision, grouped reasons, and blocker list without mutating the classifier result. Regression coverage preserves diagnostic order, the normal concurrent-run reason, and the CLI exit behavior.

### DW-1557: P247 carve-out tightly coupled to upstream diagnostic emission order in `classify_context`: Edge Case Hunter EH-R10-8 — a future refactor that defers the `dry_run` diagnostic in `classify_context` would create a window where the carve-out fires on missing `dry_run`. Defense intact via fail-closed today; fragile if upstream is reordered. Pick up alongside a typed-context refactor. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1238` + carve-out at `:1713-1722`.

origin: migrated from legacy ledger ("Deferred from: code review of 12-4-trusted-release-evidence-dry-run.md (2026-05-20, round 11)"), 2026-08-27
location: eng/release_evidence.py:1238
reason: **CR-12-4-Def98 — P247 carve-out tightly coupled to upstream diagnostic emission order in `classify_context`:** Edge Case Hunter EH-R10-8 — a future refactor that defers the `dry_run` diagnostic in `classify_context` would create a window where the carve-out fires on missing `dry_run`. Defense intact via fail-closed today; fragile if upstream is reordered. Pick up alongside a typed-context refactor. Owner: release-evidence maintainer. Evidence: `eng/release_evidence.py:1238` + carve-out at `:1713-1722`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Determine non-publishing dry-run readiness from validated context and independent blockers while preserving diagnostic order and the readiness contract.

### DW-1570: `CreatedAt` ordering mixes trusted server `ObservedAt` with local clock: indicators stamped from EventStore `ObservedAt` and indicators stamped from the local `TimeProvider` are sorted together in `Snapshot.OrderBy(CreatedAt)`; under EventStore↔host clock skew, badge display order can be slightly off. TTL is driven by the local timer regardless, so no correctness impact. Cosmetic. Owner: Shell state maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:182`.

origin: migrated from legacy ledger ("Deferred from: code review of story-9.2 (2026-07-05)"), 2026-08-27
location: src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:182
reason: **CR-9-2-Def02 — `CreatedAt` ordering mixes trusted server `ObservedAt` with local clock:** indicators stamped from EventStore `ObservedAt` and indicators stamped from the local `TimeProvider` are sorted together in `Snapshot.OrderBy(CreatedAt)`; under EventStore↔host clock skew, badge display order can be slightly off. TTL is driven by the local timer regardless, so no correctness impact. Cosmetic. Owner: Shell state maintainer. Evidence: `src/Hexalith.FrontComposer.Shell/State/PendingCommands/PendingCommandOutcomeResolver.cs:182`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Order active indicators by local acceptance while retaining original timestamps, scope, and expiry.

### DW-1574: Governance guard weakened from exact pin to presence-only: the `Hexalith.EventStore.Aspire` assertion no longer detects an unexpected version drift (only presence + non-empty). Intentional/documented and out of FC-NIP scope (first-review Decision #1 — accept the loosening). Consider restoring a drift signal (assert against the centrally-imported `Hexalith.Builds` pin rather than a hard-coded literal) in an owned governance story. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:135`.

origin: migrated from legacy ledger ("Deferred from: code review of story-9.2 (2026-07-05)"), 2026-08-27
location: tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:135
reason: **CR-9-2-Def06 — Governance guard weakened from exact pin to presence-only:** the `Hexalith.EventStore.Aspire` assertion no longer detects an unexpected version drift (only presence + non-empty). Intentional/documented and out of FC-NIP scope (first-review Decision #1 — accept the loosening). Consider restoring a drift signal (assert against the centrally-imported `Hexalith.Builds` pin rather than a hard-coded literal) in an owned governance story. Owner: governance-tests maintainer. Evidence: `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:135`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Verify that the Release AppHost naturally applies the exact independently evaluated Builds EventStore Aspire pin without direct reference overrides.
decision: 2026-08-27 Implement change — Implement the behavior requested by DW-1574, update affected contracts and consumers, and add focused regression evidence.

### DW-1649: Treat baseline resources missing from the current corpus as migration-governed breaking changes.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation (2026-07-16)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:52-71
source_spec: `_bmad-output/implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md`
reason: summary: Treat baseline resources missing from the current corpus as migration-governed breaking changes. evidence: `ValidateAgainstBaseline` iterates only current resources at `src/Hexalith.FrontComposer.Mcp/Skills/SkillCorpusReleaseGuard.cs:52-71`, so removals are not compared; the story preserves this release-guard behavior by design.
status: done 2026-12-04
archived: 2026-12-04
resolution: Treat absent baseline skill URIs as migration-governed removals in the opt-in guard without accepting historical owner metadata as proof.

### DW-1670: Test complete run-evidence artifacts with inconsistent test counts.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-mcp-runtime-split-and-benchmark-relocation — chunk 1 (2026-07-17)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/spec-actions-29585546315-fix-cicd-2.md`
reason: summary: Test complete run-evidence artifacts with inconsistent test counts. evidence: The updated Hexalith.Builds submodule rejects schema-only artifacts, but no test isolates malformed complete test-count semantics required for HXE148.
status: done 2026-12-04
archived: 2026-12-04
resolution: Run the pinned Builds validator against sealed complete evidence and prove that inconsistent or unreported nonzero counts fail specifically with HXE148.

### DW-1694: MCP `BoundedSchemaToken` returns its input verbatim when it is ≤64 chars and matches `[A-Za-z0-9._-]`, whereas the Shell `SanitizeIdentifier` pseudonymizes everything — an inconsistent redaction contract that would leak a short alphanumeric secret verbatim if the schema-decision fields ever became client/agent-sourced.

origin: migrated from legacy ledger ("Deferred from: code review of 11-18-fail-closed-security-log-sites (2026-07-21)"), 2026-08-27
location: src/Hexalith.FrontComposer.Mcp/FrontComposerMcpLog.cs:176-177
source_spec: `_bmad-output/implementation-artifacts/11-18-fail-closed-security-log-sites.md`
reason: summary: MCP `BoundedSchemaToken` returns its input verbatim when it is ≤64 chars and matches `[A-Za-z0-9._-]`, whereas the Shell `SanitizeIdentifier` pseudonymizes everything — an inconsistent redaction contract that would leak a short alphanumeric secret verbatim if the schema-decision fields ever became client/agent-sourced. evidence: `src/Hexalith.FrontComposer.Mcp/FrontComposerMcpLog.cs:176-177` (`SchemaNegotiationDecision` fields `AgentCategory`/`MessageKey`/`DocsCode`). No live leak: all three inputs are hardcoded static literals (`"schema.incompatible"`, `"HFC-SCHEMA-MISMATCH"`, …) verified at rev 3356ae7e, and `FrontComposerMcpLogTests` exercises only the coarse happy-path values. Latent only. Reopen trigger: any `SchemaNegotiationDecision` field becomes sourced from request/descriptor/agent input.
status: done 2026-12-04
archived: 2026-12-04
resolution: Emit only the canonical schema-decision tags for the logging decision kind, or a fixed unknown label, without changing protocol responses.

### DW-1727: Analyzer-policy ledger re-seal remains an opaque SHA paste with narrative-only token provenance.

origin: migrated from legacy ledger ("Deferred from: code review of 11-17-shell-bundle-split (2026-08-02, AC6 promotion chunk C)"), 2026-08-27
location: n/a
source_spec: `_bmad-output/implementation-artifacts/11-17-shell-bundle-split.md`
reason: summary: Analyzer-policy ledger re-seal remains an opaque SHA paste with narrative-only token provenance. evidence: Chunk C lands `6221→6226` / new `testInventorySha256` beside five new underscore-bearing facts without an inventory dump or delta assertion of which tokens moved. Same paste-back failure mode prior reviews deferred. Reopen trigger: ledger seal includes a mutation-verified token delta, or Governance pins the exact added identifiers.
status: done 2026-12-04
archived: 2026-12-04
resolution: Emit exact reviewed identifier deltas from a Git-bound prior seal and pin the historical reseal receipt.

### DW-1772: `SecurityLoggingGovernanceTests` lost its per-site, per-line inventory of the low-severity log calls when the remainder went from 73 to 0, so silently deleting a migrated diagnostic call now leaves the Governance lane green.

origin: migrated from legacy ledger ("Deferred from: build review of 11-20-recommended-analyzer-policy-and-exception-ledger.md (2026-08-07)"), 2026-08-27
location: SecurityLoggingGovernanceTests
source_spec: `_bmad-output/implementation-artifacts/11-21-recommended-analyzer-product-and-generator-burndown.md`
reason: summary: `SecurityLoggingGovernanceTests` lost its per-site, per-line inventory of the low-severity log calls when the remainder went from 73 to 0, so silently deleting a migrated diagnostic call now leaves the Governance lane green. evidence: `ExpectedIntentionalLowSeverityRemainderLocations` and `ExpectedDirectCallCounts` were removed and replaced by an empty-set assertion. An exact inventory over the `FrontComposerDiagnosticLog` wrapper call sites (path, member, event) would restore the deletion-detection the removed ledger provided.
status: done 2026-12-03
archived: 2026-12-04
resolution: Guarded the 73 migrated low-severity wrappers by Shell path, member and event, with a negative call-site deletion test.

### DW-1796: Document the two-phase AD-13 Builds pin pre-authorization pattern in architecture/project-context so future pin bumps do not soft-defer create-ci.

origin: migrated from legacy ledger ("Deferred from: Story 11.24 owner decision (2026-08-10)"), 2026-08-27
location: architecture.md
source_spec: `_bmad-output/implementation-artifacts/spec-actions-31716385563-fix-cicd.md`
reason: summary: Document the two-phase AD-13 Builds pin pre-authorization pattern in architecture/project-context so future pin bumps do not soft-defer create-ci. evidence: Review of the 31716385563 fix noted architecture.md/project-context.md only swap the SHA and omit the active-base policy pre-auth lesson that this incident required.
status: done 2026-12-04
archived: 2026-12-04
resolution: Record policy-first Builds execution pin activation, exact push-base verification, distinct evaluator authority, and current fail-closed behavior.

### DW-1854: Define a retirement path for the hard-coded Story 9.7 bootstrap authorization.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: BOOTSTRAP_OWNED_STORY_ID
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Define a retirement path for the hard-coded Story 9.7 bootstrap authorization. evidence: `BOOTSTRAP_OWNED_STORY_ID`, `_BASELINE`, `_COMMIT`, `_STORY_PATH`, `_GUARD_PATHS`, and the twelve-entry `_PATHS` frozenset are permanent constants in a general-purpose validator, with no expiry and no test asserting eventual removal. History-coupled tests now skip when the immutable commits are unavailable, but the production authorization still embeds repository-specific history without a retirement trigger.
status: done 2026-12-04
archived: 2026-12-04
resolution: Define a pinned historical replay, an explicit retirement trigger and post-retirement checks without changing the live grant.
decision: 2026-12-03 DW-1871 clarified the current retirement surface. The original twelve-entry count above is historical. The exact `BOOTSTRAP_OWNED_PATHS` set in `eng/validate-story-artifacts.py` has 13 entries, including the `references/Hexalith.Tenants` gitlink, which was added to the authorization set in review loop 5 (`bcc4d8ca340fc398d651791aa0e7c24fe234e53d`). DW-1854 remains open to define a trigger and retirement path for the full Story 9.7 `bootstrap-owned` authorization.

### DW-1856: Instruct the implementer to put the canonical story ID in implementation commit subjects.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: step-05-present.md
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Instruct the implementer to put the canonical story ID in implementation commit subjects. evidence: The exact-subject rule is stated only in `step-05-present.md`, and only for the final transition commit. `step-03-implement.md` captures `baseline_commit` and says nothing about commit subjects, so any commit made during implementation that touches a File List path is classified `unmapped` and hard-fails the step-04 gate.
status: done 2026-12-03
archived: 2026-12-04
resolution: BMad build resolves the canonical story ID independently of sprint status and uses it in story-owned Conventional Commit subjects on dispatch and one-shot routes. Renderer checks cover all three mirrors and a custom handoff; the focused renderer and commit-scope suite passed 68 tests.

### DW-1857: Constrain `shared` and `process` disposition authorization the way review loop 3 constrained `bootstrap-owned`.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25)"), 2026-08-27
location: quality.yml
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Constrain `shared` and `process` disposition authorization the way review loop 3 constrained `bootstrap-owned`. evidence: `extract_commit_scope_dispositions` accepts any in-range 40-character SHA with a non-empty reason and checks nothing else, and the resulting classification suppresses what would otherwise be a hard `unmapped` failure. Story 9.7 exercises this on itself: `2dcc43fe | shared` neutralizes a 22-path release-compatibility commit that edited three Story 9.7-owned files (`quality.yml`, `deferred-work.md`, `CiGovernanceTests.cs`). Human decision 2026-08-25 accepted the asymmetry for 9.7 because these two kinds only withhold ownership and never grant it, so mutable story text cannot broaden attribution; candidate constraints for a follow-up story are requiring the reason to name the owning spec, or requiring the commit to touch no listed path.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject new overlapping non-owning declarations and authorize exact historical replays from a pinned Git snapshot.
decision: 2026-08-27 Implement requested change — Implement the behavior requested by DW-1857, update affected contracts and consumers, and add focused regression evidence.

### DW-1871: Refresh the bootstrap-retirement entry to describe the thirteen-entry authorized path set.

origin: migrated from legacy ledger ("Deferred from: code review of spec-9-7-add-story-id-and-commit-scope-evidence (2026-08-25, loop 6)"), 2026-08-27
location: references/Hexalith.Tenants
source_spec: `_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md`
reason: summary: Refresh the bootstrap-retirement entry to describe the thirteen-entry authorized path set. evidence: The loop-4 retirement entry in this ledger still reads "the twelve-entry `_PATHS` frozenset", but review loop 5 expanded `BOOTSTRAP_OWNED_PATHS` to thirteen after claiming `references/Hexalith.Tenants`. The stale count understates the surface a future retirement story must remove.
status: done 2026-12-03
archived: 2026-12-04
resolution: Clarified the exact thirteen-path Story 9.7 authorization and the loop-5 Tenants addition while leaving DW-1854 open for a retirement trigger and path.

### DW-1996: Counter catch-up Publish swallows every subscriber Exception, including process-fatal failures.

origin: migrated from legacy deferred ledger
location: samples/Counter/Counter.Web/CounterCommandProjectionCatchUpChannel.cs
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
reason: CounterCommandProjectionCatchUpChannel.cs:104-107 empty-catches Exception so a live handler failure cannot abort later subscribers and fatal exceptions never surface.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use Shell's fatal classifier in Counter catch-up delivery while keeping ordinary subscriber isolation.

### DW-1997: Two source-generator files were saved with a UTF-8 BOM against charset=utf-8.

origin: migrated from legacy deferred ledger
location: src/Hexalith.FrontComposer.SourceTools/Emitters
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
reason: GeneratedLogMethodEmitter.cs and RenderTreeSequenceRewriter.cs begin with EF BB BF while .editorconfig sets charset = utf-8.
status: done 2026-12-04
archived: 2026-12-04
resolution: Remove precisely the two leading BOMs and preserve every remaining byte.

### DW-1998: Take:0 badge-count queries have no serialized-body test on EventStoreQueryClient.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
reason: EventStoreActionQueueCountReader sends Take:0, but tests never assert payload.take === 0; a HasMeaningfulQueryPayload regression to Take>0 would stay green.
status: done 2026-12-04
archived: 2026-12-04
resolution: Pin the actual HTTP JSON payload with numeric take equal to zero and verify a successful count with no rows.

### DW-2002: The cryptographic ULID test no longer observes NewUlid().

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
reason: UlidFactoryTests.NewUlid_EntropyIsCryptographic_NotPredictableFromPriorOutputs only asserts EntropySource is CSUlidRng; NewUlid() can stop using that source and still pass.
status: done 2026-12-04
archived: 2026-12-04
resolution: Prove each generated ULID encodes the supplied entropy bytes and that the production entry points retain one cryptographic singleton.

### DW-1999: FcPageTab registers into FcPageTabs and never unregisters, so recreate or dynamic tab lists leak or throw on duplicate ids.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
reason: FcPageTab.OnInitialized calls Owner.Register(this); Register throws when another instance already has the same Id; there is no Unregister or IDisposable path.
status: done 2026-12-04
archived: 2026-12-04
resolution: Unregister disposed tabs by instance, support keyed replacement and refuse delayed selection of removed tabs.

### DW-2033: Hide an orphan navigation context's flyout when all registered entries are policy-hidden.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
reason: The pre-existing orphan branch in `FrontComposerNavigation.razor` renders a flyout trigger without checking whether any of its entries pass authorization; a policy-only orphan context can open an empty menu.
status: done 2026-12-04
archived: 2026-12-04
resolution: Gate orphan menu, trigger and tooltip on the presence of a policy-visible entry. Preserve disabled explanations, mixed menus and the ungated direct-navigation path.

### DW-2032: Surface a server `detail` when a validation field map contains only allowlisted fields with empty message lists.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
reason: Review iteration 10, E10-15 (low). `ServerValidationApplicator.ApplyMap` adds `detail` only when `ValidationErrors.Count == 0`, so `{ "Amount": [] }` plus a detail yields no field or form-level message and an empty summary. The baseline `Apply` used the same condition.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use a nonblank validation detail as form-level feedback when no mapped or global message was emitted, including from an empty field-message list.

### DW-2014: `ReadCorrelationIdAsync` parses an optional accepted body without a byte cap, so a fast oversized body can allocate substantial memory even though acceptance is proven.

origin: migrated from legacy ledger (Deferred from: build review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 43))
source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
reason: BH32-01 (medium): `ReadCorrelationIdAsync` parses an optional accepted body without a byte cap, so a fast oversized body can allocate substantial memory even though acceptance is proven. The command-body reader and query-only `MaxResponseBytes` rule predate Story 13.4 (BH11-03 rejected the different claim that this violates the query limit); a command-body size policy needs separate work.
status: done 2026-12-04
archived: 2026-12-04
resolution: Bound optional accepted-body reads while preserving header-based acceptance, the original message ID, and the shared recovery deadline.
### DW-2011: `ReconnectionReconciliationStateService.Start` has no monotonic epoch check; concurrent coordinator calls can publish epoch 2 then delayed epoch 1, leaving epoch-2 completion ignored.

origin: migrated from legacy ledger (Deferred from: build review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 43))
source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
reason: BH32-07 (medium): `ReconnectionReconciliationStateService.Start` has no monotonic epoch check; concurrent coordinator calls can publish epoch 2 then delayed epoch 1, leaving epoch-2 completion ignored. This Start behavior predates the Story change and needs a separate concurrency correction.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject stale starts inside the atomic publisher and preserve equal-epoch deduplication and restart behavior.
### DW-2015: The unchanged release-evidence test has an ancestor acceptance fixture but lacks the matching nonancestor rejection fixture.

origin: migrated from legacy ledger (Deferred from: build review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 43))
source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
reason: BH38-10 (medium): The unchanged release-evidence test has an ancestor acceptance fixture but lacks the matching nonancestor rejection fixture. This is separate release-governance verification, outside the projection/command behavior.
status: done 2026-12-04
archived: 2026-12-04
resolution: Exercise an exact-byte publisher at a valid but unrelated Git commit and require rejection by the live provenance checker.
### DW-2006: Verify disposal prevents the command palette from focusing after interop resumes.

origin: migrated from legacy ledger (Deferred from: code review of spec-13-6-stabilize-remaining-automated-verification.md (2026-10-18))
source_spec: `_bmad-output/implementation-artifacts/spec-13-6-stabilize-remaining-automated-verification.md`
reason: Palette `OnAfterRenderAsync` `_disposed` guards (`FcCommandPalette.razor.cs:113,119`) have no test: add a bUnit case that holds keyboard/focus interop pending, disposes, releases, and asserts `focusElement` is not invoked. Narrow harm; ordering covered by the e2e palette-dismissal test.
status: done 2026-12-04
archived: 2026-12-04
resolution: Hold first-render containment, dispose the palette through bUnit, resume interop, and verify no search-focus invocation.
- Native-dialog listener registration race in `containDialogFocus` is already tracked above (Fluent native initialization after containment); no new entry.

### DW-2007: Derive the Testing PackageBoundaryTests dependency expectations from the central catalog instead of hard-coded version constants (pre-existing, low).

origin: migrated from legacy ledger (Deferred from: code review of spec-13-6-make-browser-accessibility-verification-repeatable (2026-10-18))
source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
reason: Review round 3 finding R3-B17. tests/Hexalith.FrontComposer.Testing.Tests/PackageBoundaryTests.cs pins Fluent, localization, test SDK, runner and xUnit versions as constants that predate Story 13.7. Story 13.7 had to re-pin them after the Builds catalog bump (5.0.1 / 10.0.13 / 18.11.0 / 4.0.1 / 4.0.2), and the next catalog bump will break them again. Reading the expected versions from references/Hexalith.Builds/Props/Directory.Packages.props, or asserting only package presence, would remove the drift.
status: done 2026-12-04
archived: 2026-12-04
resolution: Evaluate selected dependency versions from the Release catalog and assert the resulting detached consumer, packed nuspec, and restored assets.

### DW-2016: Document for Testing-package adopters that directly dispatched projection-loaded actions must carry ScopeTenantId and ScopeUserId from host.UserContext (pre-existing since the 13.1 scope gate, medium).

origin: migrated from legacy ledger (Deferred from: code review of spec-13-6-make-browser-accessibility-verification-repeatable (2026-10-18))
source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
reason: Review round 3 finding R3-B17. FrontComposerTestHostTests had to stamp ScopeTenantId/ScopeUserId on CounterProjectionLoadedAction before the projection view rendered its seed. Neither src/Hexalith.FrontComposer.Testing/README.md nor docs/how-to/test-generated-components.md mentions this, so an adopter who seeds Fluxor state directly gets a scope-filtered view with no explanation. Add the requirement and a host.UserContext example to the adopter docs.
status: done 2026-12-04
archived: 2026-12-04
resolution: Document the composed test host scope stamps and show the verified generated-projection seed pattern.

### DW-2012: Name the shell main landmark on module landing and aggregate list pages.

origin: migrated from legacy ledger (Deferred from review of release evidence outputs — 2026-11-23)
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1980.md`
reason: `FcModuleLandingPage.razor` renders `FcPageHeader` without `HeadingId` or `FcContentLabel`, and `FcAggregateListPage` accepts a `HeadingId` but never emits `FcContentLabel`, so those routes keep the implicit "main" name while generated command routes now name it from their heading.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use visible route headings as Shell main names while preserving explicit adopter labels and restoring the fallback after route replacement.

### DW-2000: Bound the media type emitted by the accepted command response parse warning.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-deferred-telemetry-and-generator-governance.md`
reason: EventStoreCommandClient passes the upstream response MediaType directly to structured event 5602. A provider-supplied subtype can encode upstream details.
status: done 2026-12-04
archived: 2026-12-04
resolution: Log only canonical recognized media types or absent/other for warning 5602, preserving accepted command behavior and correlation recovery.

### DW-2001: Report schema mismatch consistently on fresh and cached EventStore query responses.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-deferred-telemetry-and-generator-governance.md`
reason: The fresh HTTP 200 path tags the parse cause but leaves the earlier ok outcome. The HTTP 304 cache validation path logs the wrapper type and retries without recording the original failure category.
status: done 2026-12-04
archived: 2026-12-04
resolution: Record a schema-mismatch outcome and bounded cause on each rejected fresh or cached attempt, preserving the independent outcome of the single uncached retry.

### DW-2003: Broaden anchor and heading regexes in `DocsSiteValidationTests.AuthenticationGuideCoversEveryValidatorHelpAnchor` to accept digits, hyphens, and punctuation.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md`
reason: Pre-existing defect at `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs:52-61` introduced by unrelated commit `793b9566`; `\"#([a-z][a-z-]+)\"` and `(?m)^## ([A-Za-z ]+)\r?$` silently skip anchors or headings containing digits (e.g., `#saml2-handler`).
status: done 2026-12-04
archived: 2026-12-04
resolution: Validate actual authentication help arguments against visible heading slugs with digits, hyphens and punctuation. Report malformed and missing fragments instead of dropping them.

### DW-2013: Add negative end-to-end test coverage for `eng/validate-docs.ps1:1273` invoking `Build-DocsSite` without `-SkipDocFx`.

origin: migrated from legacy ledger (Deferred from: review pass 2 of spec-17-2-publish-and-exercise-the-release-incident-runbook.md (2026-11-28))
source_spec: `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md`
reason: Pre-verified verification gap (VG2-3): `DocsSiteValidationTests.RenderedReleaseRunbookRequiresPageAndBothNavigationLinksAsync` invokes `Build-DocsSite` via `RunDocsCheckAsync`, while `AssertFluentPublicationAsync` passes `-SkipDocFx`. Testing the non-`-SkipDocFx` script path negatively requires separating full Release solution build + `docfx metadata` from site rendering in `eng/validate-docs.ps1`.
status: done 2026-12-04
archived: 2026-12-04
resolution: Execute the actual DocFX-enabled validator against an isolated build fixture, prove fresh metadata and alternate site output, and require the specific stale-output rejection.

### DW-2008: Make wake consistently reject an incomplete runtime sanctum.

origin: migrated from legacy ledger (Deferred from: DW-1822 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1822-validate-existing-sanctum.md`
reason: The existing wake template checks only CREED.md and MEMORY.md and can report successful waking without the full identity inventory that the initializer now checks.
status: done 2026-12-04
archived: 2026-12-04
resolution: Validate the full UTF-8 identity before waking, require Pulse when requested, and stop the generated bootloader on failure.

### DW-2009: Verify autonomous agent generation always declares its required Pulse template.

origin: migrated from legacy ledger (Deferred from: DW-1822 review (2026-12-03))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1822-validate-existing-sanctum.md`
reason: Pulse is carried through the generated template declaration, so the initializer cannot infer that an entire omitted declaration was required for an autonomous archetype.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use the autonomous render flag to require a declared UTF-8 Pulse seed, preserving interactive and complete existing-memory behavior.

### DW-2004: Convert filesystem races during sealed artifact verification into package diagnostics without aborting validation of later rows.

origin: migrated from legacy ledger (Deferred from: DW-1487 review (2026-12-04))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1487-bound-manifest-artifact-path-checks.md`
reason: The validator can raise OSError if a valid artifact disappears or loses read access between the existence, stat, and hash operations. An invalid path is rejected before this stage.
status: done 2026-12-04
archived: 2026-12-04
resolution: Convert package and symbol I/O errors to blocking package diagnostics while continuing manifest checks.

### DW-2005: Remove the wall-clock assumption from the ULID timestamp ordering test.

origin: migrated from legacy ledger (Deferred from: DW-2002 review (2026-12-04))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-2002-observe-ulid-entropy.md`
reason: The existing test sleeps for two milliseconds before comparing identifiers. If timestamps do not advance, the cryptographic entropy suffix is not guaranteed to sort in generation order.
status: done 2026-12-04
archived: 2026-12-04
resolution: Use controlled UTC timestamps and opposing verified entropy in the public ULID generation test without sleeping.

### DW-2010: Align prepared attestation inputs with classification redaction coverage and require an explicit diagnostic for a missing selected bundle.

origin: migrated from legacy ledger (Deferred from: DW-2002 review (2026-12-04))
source_spec: `_bmad-output/implementation-artifacts/spec-dw-1483-anchor-release-evidence-matching.md`
reason: The preparation CLI accepts a normalized bundle path independently of scanner layout, and classification does not confirm that the selected file still exists. Separately reconcile eligible placement and verify read failures without relaxing existing bounds.
status: done 2026-12-04
archived: 2026-12-04
resolution: Require canonical, bounded selected-bundle coverage during preparation and both live classification routes, with explicit blockers for missing or unscannable bundles.

### DW-2017: Honor the fallback driver's per-read cancellation token in optimistic reconciliation

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
reason: R5-B4: TryReconcileAsync ignores its argument and always uses the operation token; an already-canceled read token still reaches Reconcile. External callback contract, not introduced by CI adoption.
status: done 2026-12-04
archived: 2026-12-04
resolution: Cancel a single fallback read without ending the optimistic operation. Fence read and witness results even if linked cancellation notification is delayed.

### DW-2018: Attempt browser-download module disposal even when operation cleanup times out

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
reason: R5-B7/E4: TaskCanceledException from cancelDownload bypasses the following DisposeAsync and can replace a transfer exception; copied-source reproduction records zero module disposals. External download implementation from813b9c70/b633c07e.
status: done 2026-12-04
archived: 2026-12-04
resolution: Preserve the original transfer failure or cancellation across later nonfatal cleanup and disposal failures, while surfacing standalone teardown faults and leaving the caller stream open.
prior-evidence: status: partially-resolved reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 guarantees disposal through nested finally. Remaining: cleanup TaskCanceledException still replaces an earlier transfer fault; exact-source reproduction verifies disposal once with original transfer failure lost."

### DW-2019: Refresh native description proxies when explicit references or external description text change

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
reason: R5-E5: the observer filters out aria-describedby and observes text only inside its root; external character-data changes are not covered by the document child-list observer. External fc-focus projection feature from5b6b55ca.
status: done 2026-12-04
archived: 2026-12-04
resolution: Keep the native input description in sync with IDREF and referenced-text changes. Rebind the external observer and prevent detached callbacks from reviving old subscriptions.
prior-evidence: status: partially-resolved reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 observes external description text present at registration. Remaining: aria-describedby changes and new/replaced referenced elements do not refresh synchronization/subscriptions; native browser proof remains absent."

### DW-2020: Verify and correct overlapping route-focus import ownership

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
reason: BH-1/EC-1: baseline and current awaited import can overwrite the first module when two renders overlap; compiled probe at /tmp/fc-edge-import-xyv699j0 observed disposal counts 0/1. Preserve the completed R-1 held-import/disposal fix; prove acquisition and cleanup across overlapping renders before changing ownership.
status: done 2026-12-04
archived: 2026-12-04
resolution: Keep one in-flight focus module import per renderer owner, focus the newest route, and preserve retries and balanced disposal.

### DW-2021: The unchanged release disposition classifier permits a historical `release / governed-release` name in job topology but excludes it from publisher detection

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
reason: BH38-03 (medium): The unchanged release disposition classifier permits a historical `release / governed-release` name in job topology but excludes it from publisher detection. Historical audit classification can be wrong; this is separate pre-existing release governance.
status: done 2026-12-04
archived: 2026-12-04
resolution: Recognize active historical governed publisher jobs with the existing AD-15 candidate check, preserve the skipped legacy sibling case, and reject competing publishers or malformed historic conclusions.

### DW-2022: Add the Shell extension namespace import to the 9.1-to-9.2 migration New Code snippet

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
reason: R2-BH-9 verified that AddFrontComposerDevMode is declared in Hexalith.FrontComposer.Shell.Extensions while the full New Code snippet imports only Microsoft.Extensions.DependencyInjection. That snippet is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc; include the missing using and validate the complete example under its documented host prerequisites.
status: done 2026-12-04
archived: 2026-12-04
resolution: Import the Shell extension on the published migration page, enroll the complete fence in docs snippet compilation, and keep the companion how-to and producer fingerprint in sync.

### DW-2023: Verify actual optimistic state application and rejection rollback in feedback helper tests

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
reason: R5-V1 pre-verified regression gap: all ApplyOptimistic fixtures are no-ops, so removing the production call leaves every assertion unchanged. Add observable mutable state and inspect it inside IssueCommand and after rejection; owning external feedback feature.
status: done 2026-12-04
archived: 2026-12-04
resolution: Check the displayed value changes before dispatch and is restored once before rejection or command-fault feedback. Both rows fail when either callback is omitted.

### DW-2024: Make `FcLifecycleWrapper` Start over deliver `WrapperInitiatedNavigation = true` to `FcFormAbandonmentGuard` before it navigates.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
reason: Round-6 review (R6-E7+B1) found `OnStartOverClicked` (src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:732-742) sets `_wrapperInitiatedNavigation = true` and calls `Nav.NavigateTo(Nav.Uri, forceLoad: true)` in the same handler, with no render in between. Microsoft's Blazor navigation docs state "Calling NavigateTo always invokes the handler" (forceLoad does not bypass `NavigationLock`), and the guard reads the cascaded flag before its first await (`FcFormAbandonmentGuard.razor.cs:165`). So an edited form past `FormAbandonmentThresholdSeconds` in Syncing gets the abandonment warning instead of a reload, and the wrapper comment "forceLoad:true bypasses NavigationLock anyway" is false. Pre-existing (Review 2026-04-17 P3) runtime behaviour outside the Story 15.2 documentation delta. Settle and fix it with a bUnit or Playwright Start-over case on an edited form past the threshold, for example by rendering the flag before navigating or by giving the guard a direct bypass.
status: done 2026-12-04
archived: 2026-12-04
resolution: Recognize only the correlated, one-use Start over reload in the owning guard, preserve other guards, and force a new document when the URL contains a fragment.

### DW-2031: Preserve the original navigation intent when Leave anyway follows a different form guard’s veto.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-dw-2024.md`
reason: The existing guard saves only the URL, then calls NavigateTo without the original navigation options. If an unrelated guard vetoes Start over, its ordinary continuation can still prompt the owning dirty form instead of completing the reload. Address intent preservation for multiple guards without weakening their protection.
status: done 2026-12-04
archived: 2026-12-04
resolution: Continue a vetoed Start over as the original forced reload, bind each consent to its form and edit revision, and invalidate stale or competing attempts.

### DW-2025: Preserve LoadPageEffects named-argument source compatibility while retaining the restored binary constructor.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
reason: R5-E4: supplying userContextAccessor while omitting the previously optional timeProvider/localizer now yields CS7036 because the seven-parameter overload requires them. This was introduced by an intervening Shell compatibility commit before this run. Owner: FrontComposer Shell maintainer; close after the old source call compiles and both constructor/DI compatibility tests pass.
status: done 2026-12-04
archived: 2026-12-04
resolution: Restore the optional clock and localizer for named-context consumers while preserving both binary signatures and fail-closed Shell activation.

### DW-2026: Localize the FrontComposer UI host's polite "Authorizing..." route status text.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
reason: `src/Hexalith.FrontComposer.UI/Components/Routes.razor` renders a hard-coded English `Authorizing...` live region during protected navigation; the literal predates Story 13.2, which only added the `data-fc-route-authorizing` marker.
status: done 2026-12-04
archived: 2026-12-04
resolution: Localize the pending route status in English and French and preserve the polite region, focus marker, and both completion paths.

### DW-2027: Verify and redact the pre-existing stock ErrorBoundary logging path for customization faults.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
reason: Baseline 099299cb5da4ec1ffa3b19cc0387f06d5bbb7634 already mounts stock ErrorBoundary in all three customization hosts; the framework default OnErrorAsync logs the original exception independently of sanitized host warnings. Existing tests capture host loggers only. Add IErrorBoundaryLogger coverage and a separately scoped logging correction; Story 15.2 panels remain payload-free.
status: done 2026-12-04
archived: 2026-12-04
resolution: Suppress raw stock-boundary exception logging in all customization hosts, including the nested Level 4 fallback, while preserving structured warnings and retry.

### DW-2028: The direct `LoadPageEffects` success path accepts a provider's negative `TotalCount`, unlike the fallback scheduler.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
reason: BH34-09 (medium): The direct `LoadPageEffects` success path accepts a provider's negative `TotalCount`, unlike the fallback scheduler. That path was already present at the baseline commit; malformed-provider validation is separate data-grid work.
status: done 2026-12-04
archived: 2026-12-04
resolution: Reject negative page totals before fresh or cached acceptance, show localized retry without crashing the grid, and retain only rows with verified request and scope ownership.

### DW-2029: Verify that fallback drivers observe terminal completion after reconciliation callback faults.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
reason: C2-V1, source-inspected verification gap in independent external feature work. New callback-fault tests use a one-shot RunFallback that ignores the documented completion predicate. A fallback fixture consuming the predicate must terminate after throwing ReadFailed or Degraded announcements. No mutant test execution or new production defect is claimed.
status: done 2026-12-04
archived: 2026-12-04
resolution: Drive the actual completion predicate through inline and in-flight ReadFailed and Degraded faults, preserving the original exception and verifying cleanup.

### DW-2030: Cover default values, nullability and property accessor/init contracts for feedback and download public APIs.

origin: normalized from the existing unnumbered legacy ledger entry
source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
reason: Full-history review B9; FcFeedbackPublicApiTests records parameter types and accessor existence only. Those source-compatibility aspects can change without changing the snapshot; existing ApiCompat remains independently required. Owner: existing public-surface verification work.
status: done 2026-12-04
archived: 2026-12-04
resolution: Pin source metadata for feedback and download callers separately from the shipped CLR shape, with focused default, nullability, and accessor controls.
