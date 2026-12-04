---
type: "chore"
status: "done"
title: "[I · MCP-SEC-2] Prove MCP Leak and Oracle Resistance"
ticket: 2
story_id: "14.2"
story_key: "14-2-i-mcp-sec-2-prove-mcp-leak-and-oracle-resistance"
---

# [I · MCP-SEC-2] Prove MCP Leak and Oracle Resistance


## Migration provenance

No numbered v6 build record was present for this tracked item..

**Traces:** R1, R2, R3. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As a security QA maintainer,
I want one focused MCP audit to exercise every documented disclosure boundary,
So that hidden tools, tenant data, lifecycle state, and internal diagnostics do not leak through inconsistent public shapes.

**Acceptance Criteria:**

**Given** the same caller requests an absent, hidden, unauthorized, tenant-less, or policy-denied tool
**When** the named SM-4 audit class captures tools/call results
**Then** the hidden and absent shapes are byte-identical and use unknown_tool, HFC-MCP-UNKNOWN-TOOL, the bounded caller-visible tool list, and Request failed.
**And** the response does not echo the requested name, tenant, fingerprint, token, or internal exception.

**Given** unauthenticated, missing-tenant, and authenticated callers
**When** tools/list, resources/list, and resources/read are compared
**Then** tools/list fails closed to the documented empty collection, resources/list exposes only the intentionally static generated catalog, and registered hidden projection reads return unknown_resource
**And** the audit does not falsely claim that the disclosed catalog or credential-validity signal is secret.

**Given** a registered hidden resource, an unregistered URI dispatched through the SDK, a skill resource, and a visible incompatible projection
**When** each resource is read
**Then** registered hidden reads, SDK not-found behavior, bounded skill failures, and schema-mismatch behavior match their distinct documented contracts
**And** hidden-resource admission is evaluated before schema detail where required.

**Given** two tenants, two users, and command lifecycle state created in one request scope
**When** later scopes query tools, projections, or frontcomposer.lifecycle.subscribe
**Then** lifecycle remains available only to its authorized scope, cross-tenant and cross-user access fails through the opaque public shape, and normal same-scope polling still works
**And** singleton lifecycle storage with a scoped tracker remains covered as regression behavior.

**Given** existing ToolAdmissionTests, ProjectionReaderTaxonomyTests, SchemaNegotiationPrecedenceMatrixTests, and AuthRedactionStressTests already prove part of the matrix
**When** MCP-SEC-2 is implemented
**Then** the named audit reuses those focused results and adds only missing endpoint-authentication, allow-all, SDK-dispatch, isolation, and oracle cases
**And** one candidate-bound test result is referenced rather than copied into duplicate security packets or workflows.
