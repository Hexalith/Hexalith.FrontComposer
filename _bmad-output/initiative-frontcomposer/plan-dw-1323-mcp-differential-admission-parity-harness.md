---
title: 'Add deterministic MCP differential admission safety parity harness (DW-1323)'
type: test
ticket: 'DW-1323'
created: '2026-12-14'
status: built
baseline_revision: 'c58deb8a9a84a485f50f20e57b8f879aa31b43f8'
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

**Problem:** DW-1323 called for a differential oracle test harness across visible, hidden, cross-tenant, and policy-hidden near-miss tool-admission buckets. `Hexalith.FrontComposer.Mcp` is an obsolete migration source limited to safety and continuity fixes, `.csproj` files are sealed by `eng/dependency-graph-policy.json` (no BenchmarkDotNet or NuGet additions), and wall-clock microsecond timing thresholds flake on contended CI runners.

**Approach:** Audit the production MCP admission/invocation path (`FrontComposerMcpToolAdmissionService`, `FrontComposerMcpCommandInvoker`, `FrontComposerMcpDescriptorRegistry`, `SchemaNegotiationRuntimeGate`, `FrontComposerMcpProtocolMapper`, `FrontComposerMcpLog`) for any existence-oracle leak across denied/hidden/unknown/near-miss buckets, and build a deterministic differential safety parity harness in `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/` (single type per `.cs` file, PascalCase underscore-free public identifiers, zero `.csproj` edits, zero wall-clock thresholds). Verify byte-for-byte structural and wire-envelope indistinguishability, exact ordered tenant/policy gate evaluation trace parity, zero downstream schema/validator/ULID/dispatch/lifecycle work across every denied/hidden bucket, bounded telemetry parity, non-vacuous positive controls, and a meta-control proving drift detection.

</frozen-after-approval>

## Production Safety Audit

Audited `FrontComposerMcpToolAdmissionService`, `FrontComposerMcpCommandInvoker`, `FrontComposerMcpDescriptorRegistry`, `SchemaNegotiationRuntimeGate`, `FrontComposerMcpServiceCollectionExtensions`, `FrontComposerMcpProtocolMapper`, and `FrontComposerMcpLog`:

- `BuildVisibleCatalogAsync` iterates `registry.Commands` in sorted `StringComparer.Ordinal` order independently of `requestedName`, so tenant-gate, policy-gate, context-marker, and `MaxVisibleToolListItems` cutoff work is identical across every probe.
- `ResolveAsync` checks exact matches and computes `FindSuggestion` strictly against the already-filtered `catalog.Tools`, never querying `registry.TryGetCommand` or hidden descriptors.
- `SchemaNegotiationRuntimeGate.EvaluateCommand`, argument/raw-JSON validation, runtime command instantiation, `ApplyDerivableValues` (`IUlidFactory`), `ValidateCurrentCommandContract` (`DataAnnotations`/`IValidatableObject`), `ICommandService.DispatchAsync`, and `FrontComposerMcpLifecycleTracker.TrackAcknowledged` all run strictly after admission acceptance.
- `BuildUnknownToolStructuredContent` never echoes `requestedToolName`, and `FrontComposerMcpLog.OperationCompleted` emits identical bounded fields (`Operation=command`, `DescriptorKind=command`, `Outcome=UnknownTool`, `CorrelationIdDigest=unknown`, `MessageIdDigest=unknown`) across all denied/hidden/unknown buckets.
- **Finding:** Zero production existence-oracle leaks found; kept changes strictly test-only in compliance with `Hexalith.FrontComposer.Mcp` safety-and-continuity-only ownership policy.

## Code Map & Implementation Notes

All new C# files follow single-type-per-file organization, CRLF without UTF-8 BOM, no copyright headers, and PascalCase underscore-free public identifiers (CA1707 inventory unchanged):

- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/DifferentialProbeCounters.cs` (`internal sealed class`): thread-safe per-probe counters for command instantiation and `IValidatableObject.Validate` execution.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/DifferentialProbeCommand.cs` (`internal sealed class : IValidatableObject`): `AsyncLocal<DifferentialProbeCounters?>`-scoped probe command so parallel tests never interfere while proving zero command construction or DataAnnotations/`IValidatableObject` validation on denied probes.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/InstrumentedAgentContextAccessor.cs` (`internal sealed class : IFrontComposerMcpAgentContextAccessor`): counts exact `GetContext()` calls and `ClientFingerprintHint` property reads per probe.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/TracingTenantToolGate.cs` (`internal sealed class : IFrontComposerMcpTenantToolGate`): records the exact ordered `(ProtocolName, BoundedContext, Decision)` trace and supports bounded-context exception injection.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/TracingCommandPolicyGate.cs` (`internal sealed class : IFrontComposerMcpCommandPolicyGate`): records the exact ordered `(PolicyName, Decision)` trace and supports policy allow/deny toggling and exception injection.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/CountingSchemaBaselineProvider.cs` (`internal sealed class : ISchemaBaselineProvider`): counts `TryResolve` calls and supports optional `ResolutionFault` injection.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/DifferentialAdmissionObservation.cs` (`internal sealed record`): immutable snapshot of `FrontComposerMcpResult`, `StructuredContent` UTF-8 bytes, `CallToolResult` wire UTF-8 bytes, sorted top-level keys, accessor/schema/command/ULID/dispatch/lifecycle work counts, ordered tenant/policy gate traces, and normalized log signatures.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/DifferentialAdmissionParityHarness.cs` (`internal sealed class : IDisposable`): wires `AddFrontComposerMcp` with a 36-command multi-tenant/policy-hidden/context-sensitive/near-visible/overflow manifest (38 with faulting descriptors), all spies, `CapturingLogger<T>` sinks, `InvokeObservedAsync`, `AssertZeroDownstreamWork`, `AssertByteAndWorkParity`, and `AssertNoSensitiveLeakage`. Validates `DurationBucket` belongs to the bounded set and normalizes it in log signatures to eliminate wall-clock flakiness.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/DifferentialAdmissionParityTests.cs` (`public sealed class`, 8 test methods / 23 xUnit test cases):
  - `PositiveControlsVerifyAllInstrumentedSeamsAndHiddenCommandsAreActiveAsync`: proves every spy fires on authorized visible, stale-schema visible, invalid-contract visible, policy-granted, and `tenant-b`-owned executions.
  - `FarDeniedAndHiddenBucketsPreserveExactByteWorkAndTelemetryParityWithAbsentBaselineAsync`: proves byte-for-byte, wire, gate-trace, work-count, and telemetry parity across absent, cross-tenant exact/typo/kebab, policy-hidden exact/typo/kebab, context-sensitive, empty/whitespace, and control-character probes.
  - `AdversarialPayloadsAndStaleSchemaHintsPreserveHiddenAbsentParityAsync`: overlays stale/unsupported schema hints, throwing `SchemaIntegrityMismatch` baseline provider, spoofed derivable properties, invalid types, oversized payloads, and duplicate raw JSON-RPC properties across absent/cross-tenant/policy-hidden/context-sensitive buckets.
  - `NearVisibleHiddenBucketsPreserveExactParityWithVisibleNearMissesAsync`: proves visible typo/case/kebab variants, absent near-visible, and real policy-hidden/cross-tenant/context-sensitive tools within edit distance of `Billing.PayInvoiceCommand.Execute` produce identical envelopes, gate traces, and zero downstream work.
  - `TruncatedCatalogHiddenAndOverflowBucketsPreserveExactParityWithAbsentBaselineAsync`: verifies mid-scan `MaxVisibleToolListItems` truncation parity for hidden tools and both far-named and near-surviving overflow visible tools.
  - `ThrowingTenantAndPolicyGatesPreserveFailClosedParityAcrossAllBucketsAsync`: proves fail-closed parity and sanitized warning-log parity (`EventId 8313`/`8314`) when tenant or policy gates throw.
  - `AdmissionResolveAsyncPreservesExactResolutionAndWorkParityAcrossBucketsAsync`: proves resolution-level parity directly at `FrontComposerMcpToolAdmissionService.ResolveAsync`.
  - `AssertByteAndWorkParityDetectsStructuralOrWorkCountDriftAsync` (16 `[InlineData]` cases): meta-control proving parity assertions fail loudly if any structural, wire, trace, work-count, or log surface diverges.

## Review Triage Log

- Self-review & verification adjustments:
  1. Fixed raw interpolated string delimiter (`$$$"""..."""`) in `AdversarialPayloadsAndStaleSchemaHintsPreserveHiddenAbsentParityAsync` and tightened private helper `BuildLogSignatures` parameter/return types to `List<...>` to satisfy `CA1859` under `TreatWarningsAsErrors=true`.
  2. Refined positive control `ClientFingerprintHintReadCount` expectation from `1` to `2` on an accepted command with a `null` client hint (once in `FrontComposerMcpToolAdmissionService.ResolveAsync` and once in `FrontComposerMcpCommandInvoker.InvokeCoreAsync` fallback when `resolution.SchemaNegotiation` is `null`), contrasting sharply with `0` on every denied/hidden bucket.
  3. Split the truncated-catalog overflow check into both a far-named overflow visible tool (`Zeta.OverflowAction.Execute` matching `Absent.NeverRegistered.Execute` with `suggestion: null`) and a near-surviving overflow visible tool (`Visible.OrderAction009.Execute` matching `Visible.OrderAction999.Execute` with `suggestion: Visible.OrderAction000.Execute`).
  4. Hygiene verified: zero `.csproj` edits, zero production code edits, pure CRLF without UTF-8 BOM across all files, zero `Debugger.Launch()`, CA1707 inventory unchanged (`3767` / `e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`), unrelated working-tree changes preserved unstaged, and `bash eng/check-committed-files.sh --staged` passed.

## Verification

- Release build: `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release --no-restore` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- Targeted parity suite: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Mcp.Tests.dll -class Hexalith.FrontComposer.Mcp.Tests.Invocation.DifferentialAdmissionParityTests` — `Total: 23, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- Repeat determinism check (5x): `DifferentialAdmissionParityTests` — `23/23` passed on all 5 consecutive runs (`115/115`, `0` errors, `0` failed, `0` skipped).
- Full `Mcp.Tests` suite: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Mcp.Tests.dll` — `Total: 1259, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0` (`9.838s`).
- CA1707 inventory check: `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` — matched sealed values (`testPublicDeclarationIdentifiers: 3767`, `testInventorySha256: e1d5212eda15ced2d13195dbdd772e72c5115b9894a5c6a65897692bf151597d`).
- `AnalyzerPolicyGovernanceTests`: `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_GovernanceContract_FailsClosed` — `Total: 2, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
