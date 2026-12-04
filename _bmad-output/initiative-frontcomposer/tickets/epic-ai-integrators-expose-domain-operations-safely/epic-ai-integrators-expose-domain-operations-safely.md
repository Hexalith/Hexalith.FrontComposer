---
type: "epic"
title: "AI Integrators Expose Domain Operations Safely"
status: "done"
id: 14
parent: "initiative-frontcomposer"
covers: ["R17", "R18", "R19", "R20", "R34"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# AI Integrators Expose Domain Operations Safely

## Description

AI integrators can expose generated commands, projections, skills, and lifecycle polling through a host-authenticated MCP surface with tested disclosure boundaries.

## Outcome

AI integrators can expose generated commands, projections, skills, and lifecycle polling through a host-authenticated MCP surface with tested disclosure boundaries.

## Requirements

- R1 (parent R17, FR-17): In the legacy FrontComposer MCP host, each visible generated command appears as a tool with descriptor-derived JSON schema and bounded acknowledgement output. The `Hexalith.McpCli` replacement uses its generic tool set and must preserve approved command schema and acknowledgement semantics before this host retires.
- R2 (parent R18, FR-18): The legacy FrontComposer MCP surface exposes tenant-scoped projection resources and the embedded FrontComposer skill corpus. Adopted AD-23 withdraws K07 documentation and K08 synthetic lifecycle; eligible business-state reads require decorated Queries and owner evidence before the legacy host retires; McpCli v1 does not claim them.
- R3 (parent R19, FR-19): The legacy MCP host must retain tenant tool and resource visibility gates, schema fingerprint negotiation, and opaque admission failures until retirement. The `Hexalith.McpCli` replacement must pass equivalent authorization and disclosure evidence for each approved capability. The compatibility guarantee is specified below. The guarantee is exact but limited. **For tools, hidden and absent are indistinguishable for the same caller. For resources, reads of registered-but-hidden resources are indistinguishable from unauthorized reads. The resource catalog itself is disclosed, and the SDK answers unregistered URIs.**
- R4 (parent R20, FR-19a): The lifecycle tool `frontcomposer.lifecycle.subscribe` is a polling read contract: an agent that invokes a command in one request must be able to observe its lifecycle in later requests and DI scopes.
- R5 (parent R34, FR-29.3): Preserve MCP cross-request lifecycle behavior.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-ai-integrators-expose-domain-operations-safely-retrospective.md)
