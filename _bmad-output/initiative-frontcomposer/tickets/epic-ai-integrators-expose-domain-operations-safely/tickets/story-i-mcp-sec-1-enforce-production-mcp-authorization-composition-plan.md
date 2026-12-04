---
type: "chore"
status: "done"
title: "[I · MCP-SEC-1] Enforce Production MCP Authorization Composition"
ticket: 1
story_id: "14.1"
story_key: "14-1-i-mcp-sec-1-enforce-production-mcp-authorization-composition"
---

# [I · MCP-SEC-1] Enforce Production MCP Authorization Composition


## Migration provenance

No numbered v6 build record was present for this tracked item..

**Traces:** R1, R2, R3, R4, R5. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As an AI-agent integrator,
I want production MCP hosting to reject permissive or incomplete authorization composition,
So that generated tools and resources cannot be exposed without tenant gates and host authentication.

**Acceptance Criteria:**

**Given** a non-Development host registers either shipped `AllowAllMcpTenantToolGate` or `AllowAllResourceVisibilityGate`
**When** FrontComposer MCP startup validation runs
**Then** startup fails closed with a support-safe error naming the invalid gate type
**And** no MCP endpoint becomes available. Custom host-supplied gate semantics remain the host's responsibility under FR-19.

**Given** either IFrontComposerMcpTenantToolGate or IFrontComposerMcpResourceVisibilityGate is missing
**When** the host starts
**Then** startup throws the documented InvalidOperationException naming the missing registration
**And** the error exposes no tenant, tool, fingerprint, token, or internal exception detail.

**Given** MapFrontComposerMcp is mapped in a production-like host
**When** endpoint metadata and unauthenticated access are inspected
**Then** host authorization is required through RequireAuthorization() or an equivalent policy before dispatch
**And** an unprotected mapping fails the focused production-composition assertion.

**Given** valid host authentication, both restrictive gates, a visible generated command, and a compatible schema class
**When** the caller lists and invokes the tool
**Then** the normal operation succeeds and TenantId, UserId, MessageId, and CorrelationId are injected server-side
**And** Exact, CompatibleAdditive, and CompatibleWarning are the only negotiation classes permitted to reach a side effect.
