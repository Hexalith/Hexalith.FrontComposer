---
title: 'Validate nested descriptor fingerprint integrity for un-fingerprinted manifests (DW-1350)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '204bf0877bd85d2b28c5c665dc9690b5c07d590c'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1350 in the active deferred-work ledger.

`FrontComposerMcpDescriptorRegistry.ValidateAggregateIntegrity` skipped `FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [])` whenever `manifest.Fingerprint is null` (and when `manifest.Fingerprint.AlgorithmId` was `Sha256SourceToolsBlobV1`), allowing un-fingerprinted or blob-stamped manifests carrying mixed null and non-null nested fingerprints, mixed nested fingerprint algorithms, blank fingerprint fields, or null descriptor entries to bypass startup `SchemaIntegrityMismatch` enforcement. Validate every manifest's nested descriptor fingerprint consistency unconditionally via `FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [])` while preserving legacy all-null un-fingerprinted manifests, uniformly fingerprinted un-fingerprinted manifests, valid `Sha256SourceToolsBlobV1` SourceTools-emitted manifests, and `_ = corpusFingerprints;` decoupling.

## Boundaries & Constraints

Preserve the public API, caller compatibility, legacy all-null manifest compatibility, `Sha256SourceToolsBlobV1` SourceTools-emitted manifest compatibility, and `_ = corpusFingerprints;` decoupling. Keep implementation and focused regression coverage scoped to DW-1350 (safety and continuity fix on retained migration-source `Hexalith.FrontComposer.Mcp`).

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Mcp/FrontComposerMcpDescriptorRegistry.cs` — `ValidateAggregateIntegrity` runs `FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [])` unconditionally per manifest before branching on `manifest.Fingerprint`, rejects blank aggregate fingerprint fields, and reuses the validated `SchemaContractDocument` for `Sha256CanonicalJsonV1` recomputation.
- `src/Hexalith.FrontComposer.Mcp/Schema/FrontComposerMcpRuntimeManifestAggregator.cs` — `CreateDocument` enforces null manifest/collection/entry rejection, non-blank fingerprint fields, no mixed null/non-null nested fingerprints, and single nested algorithm consistency, throwing `FrontComposerMcpException(FrontComposerMcpFailureCategory.SchemaIntegrityMismatch)`.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Schema/AggregateManifestIntegrityTests.cs` — regression tests covering mixed-null, mixed-algorithm, blank/null entries, all-null legacy, uniform valid un-fingerprinted, and `Sha256SourceToolsBlobV1` manifests.
- `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/McpSideEffectSpyHarness.cs` — updated synthetic test fixture to register command descriptors and resource descriptors in separate manifests so passing only `commandServerFingerprint` or only `resourceServerFingerprint` no longer creates an accidental mixed-null manifest.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Mcp/FrontComposerMcpDescriptorRegistry.cs` — unconditionally validate per-manifest nested descriptor consistency via `FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [])`, reject blank aggregate fingerprint algorithm/value, preserve legacy all-null and uniform un-fingerprinted manifests, preserve valid `Sha256SourceToolsBlobV1` manifests, and reuse `perManifestDocument` for `Sha256CanonicalJsonV1` recomputation.
- [x] `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/McpSideEffectSpyHarness.cs` — split synthetic command and resource manifests so independent `commandServerFingerprint` / `resourceServerFingerprint` fixture parameters stay internally consistent per manifest.
- [x] `tests/Hexalith.FrontComposer.Mcp.Tests/Schema/AggregateManifestIntegrityTests.cs` — add regression tests for mixed-null, mixed-algorithm, blank/null entries, all-null legacy, uniform valid un-fingerprinted, and `Sha256SourceToolsBlobV1` manifests.
- WHEN `FrontComposerMcpDescriptorRegistry` loads a manifest with `Fingerprint == null` (or `Sha256SourceToolsBlobV1`) containing mixed null/non-null nested fingerprints, mixed nested algorithms, blank fingerprint fields, or null entries, it shall fail closed with `FrontComposerMcpException(SchemaIntegrityMismatch)`; legacy all-null and uniform valid un-fingerprinted manifests shall continue to succeed.

## Implementation Notes

Leave Git staging, CA1707 inventory resealing, ledger closure, and commit to the coordinating agent. Modify only the product, test, and plan files owned by this plan.

## Plan Change Log

- Added `tests/Hexalith.FrontComposer.Mcp.Tests/Invocation/McpSideEffectSpyHarness.cs` after the initial Release test run exposed 6 failures in `McpSideEffectSpyHarnessTests` (`RejectedCommandSchemaNegotiationProducesZeroSideEffectsAsync` and `RejectedProjectionReadSchemaNegotiationProducesZeroSideEffectsAsync`), where the synthetic DW-1322 spy fixture placed fingerprinted commands alongside an un-fingerprinted resource (and vice versa) inside a single manifest while testing schema-negotiation rejection side effects rather than partial-fingerprint manifest acceptance.

## Review Triage Log

- Verified `FrontComposerMcpRuntimeManifestAggregator.CreateDocument([manifest], [])` throws `FrontComposerMcpException(SchemaIntegrityMismatch)` on every structural/fingerprint integrity violation (never `ArgumentException` for non-null lists) and permits empty, all-null legacy, and uniformly fingerprinted manifests.
- Self-review confirmed `Sha256SourceToolsBlobV1` manifests also benefit from upfront `CreateDocument` nested consistency checks plus non-blank aggregate `AlgorithmId`/`Value` validation, while reusing `perManifestDocument` avoids double document construction on the `Sha256CanonicalJsonV1` path.
- Confirmed Release build succeeded with 0 warnings and 0 errors and all 1,236 tests in `Hexalith.FrontComposer.Mcp.Tests` passed (0 failed, 0 skipped).

## Verification

- `dotnet build tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj --configuration Release` — succeeded (0 warnings, 0 errors).
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Mcp.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Mcp.Tests.dll` — Total: 1236, Passed: 1236, Errors: 0, Failed: 0, Skipped: 0.
