---
title: "Source generation and MCP split"
description: "Why FrontComposer keeps human documentation and agent reference slices in one source model."
genre: concept
audience: adopter
ownerStory: 9-5-diataxis-documentation-site
status: published
reviewed: 2026-07-11
uid: frontcomposer.concepts.source-generation-and-mcp-split
slug: concepts/source-generation-and-mcp-split/
---

# Source generation and MCP split

FrontComposer uses domain attributes as the source of truth, then generates UI, state, diagnostics, CLI evidence, and MCP-safe reference material from that model.

The dependency direction is intentionally split:

- `Hexalith.FrontComposer.Contracts` is the UI-clean `net11.0;netstandard2.0` kernel for attributes,
  communication, registration, schema, MCP descriptors, diagnostics, and UI-neutral seams.
- `Hexalith.FrontComposer.Contracts.UI` is the net11-only package for Blazor/Fluent typography,
  render-fragment customization contexts, and keyboard-event shortcut contracts.
- `Hexalith.FrontComposer.SourceTools` is a netstandard2.0 analyzer that references and embeds only
  Contracts. The generator checks the compilation for Shell, so both NuGet and project references
  enable the same UI and Fluxor generation. A project using only Contracts and SourceTools still
  gets diagnostics, registration metadata, and the MCP manifest. Its registration lists commands
  without advertising full-page routes.
- `Hexalith.FrontComposer.Schema` targets `net11.0;netstandard2.0` and uses only framework APIs and
  Contracts directly. Contracts owns the compatibility packages it needs for `netstandard2.0`.
  Schema adds its own centrally managed package reference if it starts using a non-framework API
  directly on that target. The MCP adapter references Contracts and Schema. Schema and MCP stay
  on kernel contracts unless an explicitly approved contract changes that boundary.
- Shell owns runtime options, registries, and Fluxor actions. Testing owns adopter fakes.

Query criteria follow the same composition principle: `ProjectionQuery` owns projection criteria,
while `QueryRequest.Create` adds tenant, EventStore routing, ETags, and cache metadata. The v1.12
flattened source and JSON surface remains a migration shim; JSON stays flat.

Human documentation explains sequence and tradeoffs. Agent documentation needs stable reference sections, sanitized examples, and reproducible fingerprints. The single-source docs model keeps both needs in one Markdown source by validating narrative/reference markers and deriving MCP slices during docs validation.

The MCP loader preserves existing skill-resource fingerprints for ordinary reference and sample
lists. A list with an embedded pipe or a sole element that normalizes to empty selects v2 material
for the resource. Each list digest hashes the normalized elements in ordinal order, with a
four-byte big-endian UTF-8 byte count before each UTF-8 element. The two lowercase SHA-256 digests
enter the same canonical JSON fingerprint algorithm. A runtime aggregate that includes an affected
resource reflects its updated fingerprint.
