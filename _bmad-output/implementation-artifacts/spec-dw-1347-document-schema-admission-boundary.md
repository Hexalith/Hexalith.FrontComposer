---
title: 'DW-1347 document the runtime schema admission boundary'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The runtime schema adapter sets the negotiator's hidden and stale descriptor flags to false without explaining which caller owns those decisions. Its name alone does not distinguish an admitted descriptor from a stale client fingerprint.

**Approach:** Document the actual command and resource admission order at the adapter and verify that an epoch change detected around resource lookup takes precedence over an incompatible client fingerprint. Preserve the existing public failure envelopes and invocation behavior.

</frozen-after-approval>

## Implementation Notes

- Describe command resolution through an exact visible-catalog match and its accepted-only fallback. Commands have a host-lifetime registry, not a request-time epoch check. Resource reads reject lookup-time epoch drift and deny visibility before negotiation, then revalidate before query and render.
- The resource regression sends incompatible fingerprints on both paths where the sampled descriptor or catalog epoch changes around lookup. It verifies the stale-descriptor envelope without evaluating the baseline or issuing a query. Existing tests pin hidden command and resource parity.
- A `run-with-temp` Debug build of `Hexalith.FrontComposer.Mcp.Tests.csproj` with `-m:1 -p:ArtifactsPath="$TMPDIR/artifacts"` passed with zero warnings and errors. Direct xUnit execution passed all 80 cases across `ProjectionReaderSchemaGateTests`, `ProjectionReaderTaxonomyTests`, `ToolAdmissionTests`, `ToolAdmissionSchemaGateTests`, `CommandInvokerSchemaGateTests`, and `SchemaNegotiationPrecedenceMatrixTests`.
- After review, the same Debug build again passed without warnings or errors and all 80 focused tests passed.

## Review Triage Log

- Medium, fixed: describe the exact resource miss, lookup-epoch, context, visibility, negotiation and recheck sequence. Clarify that only accepted commands without an admission result use the fallback and that missing client hints yield no negotiation result.
- Medium, fixed: both lookup-epoch cases now assert that neither the resource visibility provider nor the schema baseline is invoked.
- Low, fixed: pin the lookup-stale failure code, retry and refresh flags, and absence of schema mismatch or fingerprint text.
