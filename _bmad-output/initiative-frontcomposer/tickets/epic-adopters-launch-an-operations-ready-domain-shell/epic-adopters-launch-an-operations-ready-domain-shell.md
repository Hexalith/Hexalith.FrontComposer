---
type: "epic"
title: "Adopters Launch an Operations-Ready Domain Shell"
status: "done"
id: 12
parent: "initiative-frontcomposer"
covers: ["R1", "R2", "R3", "R4", "R7", "R8", "R9", "R10", "R32"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Adopters Launch an Operations-Ready Domain Shell

## Description

Adopter developers can turn annotated domain types into a coherent, accessible FrontComposer shell and prove a named domain-module adoption without bespoke framework plumbing.

## Outcome

Adopter developers can turn annotated domain types into a coherent, accessible FrontComposer shell and prove a named domain-module adoption without bespoke framework plumbing.

## Requirements

- R1 (parent R1, FR-1): For each valid `[Projection]` type, the Source Generator must emit a projection view, Fluxor feature/actions/reducers, and registration artifacts.
- R2 (parent R2, FR-2): For each valid `[Command]` type, the Source Generator must emit command form, lifecycle, renderer, registration, subscriber, bridge, and optional full-page route artifacts.
- R3 (parent R3, FR-3): FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.
- R4 (parent R4, FR-4): Command form density is determined by non-derivable property count: `Inline` for 0-1, `CompactInline` for 2-4, and `FullPage` for 5 or more.
- R5 (parent R7, FR-7): Adopter apps can wire FrontComposer through `AddHexalithFrontComposerQuickstart()`, optional `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`.
- R6 (parent R8, FR-8): The FrontComposer Shell must render a complete Blazor application frame with Fluent layout, skip links, providers, header, navigation, content, footer, and keyboard shortcuts.
- R7 (parent R9, FR-9): The Shell must provide FC-LYT layout modes, shell-owned localized strings, and persisted theme/density preferences.
- R8 (parent R10, FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R9 (parent R32, FR-29.1): Preserve authentication token lifecycle and scoped-lifetime safety.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-adopters-launch-an-operations-ready-domain-shell-retrospective.md)
