---
type: "epic"
title: "AI-Agent (MCP) Surface"
status: "done"
id: 5
parent: "initiative-frontcomposer"
covers: ["R6", "R17", "R18", "R19", "R24"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# AI-Agent (MCP) Surface

## Description

An AI agent can discover generated commands as MCP tools, read projections and skill docs as resources, poll lifecycle, and operate within fail-closed security with schema negotiation. Covers canonical FR-17–FR-19.

## Outcome

An AI agent can discover generated commands as MCP tools, read projections and skill docs as resources, poll lifecycle, and operate within fail-closed security with schema negotiation. Covers canonical FR-17–FR-19.

## Requirements

- R1 (parent R6, FR-6): FrontComposer must bind producer and consumers through Schema Fingerprints and opt-in drift baselines.
- R2 (parent R17, FR-17): In the legacy FrontComposer MCP host, each visible generated command appears as a tool with descriptor-derived JSON schema and bounded acknowledgement output. The `Hexalith.McpCli` replacement uses its generic tool set and must preserve approved command schema and acknowledgement semantics before this host retires.
- R3 (parent R18, FR-18): The legacy FrontComposer MCP surface exposes tenant-scoped projection resources and the embedded FrontComposer skill corpus. Adopted AD-23 withdraws K07 documentation and K08 synthetic lifecycle; eligible business-state reads require decorated Queries and owner evidence before the legacy host retires; McpCli v1 does not claim them.
- R4 (parent R19, FR-19): The legacy MCP host must retain tenant tool and resource visibility gates, schema fingerprint negotiation, and opaque admission failures until retirement. The `Hexalith.McpCli` replacement must pass equivalent authorization and disclosure evidence for each approved capability. The compatibility guarantee is specified below. The guarantee is exact but limited. **For tools, hidden and absent are indistinguishable for the same caller. For resources, reads of registered-but-hidden resources are indistinguishable from unauthorized reads. The resource catalog itself is disclosed, and the SDK answers unregistered URIs.**
- R5 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-ai-agent-mcp-surface-retrospective.md)
