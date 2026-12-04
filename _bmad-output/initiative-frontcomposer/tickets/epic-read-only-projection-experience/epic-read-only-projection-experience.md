---
type: "epic"
title: "Read-Only Projection Experience *(the read-only MVP)*"
status: "done"
id: 2
parent: "initiative-frontcomposer"
covers: ["R1", "R3", "R10", "R11", "R12", "R13"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Read-Only Projection Experience *(the read-only MVP)*

## Description

An operator can browse domain read-models through registry-driven navigation, an urgency-sorted home directory, the command palette, and projections rendered into a filterable, accessible `FluentDataGrid` fed live from EventStore, with row-level fresh-item indicators delegated to Epic 9 / FC-NIP. Covers canonical FR-1, FR-3, and FR-10–FR-13; UX-DR1, 2, 3, 5, 6, 7; confirms FC-TBL.

## Outcome

An operator can browse domain read-models through registry-driven navigation, an urgency-sorted home directory, the command palette, and projections rendered into a filterable, accessible `FluentDataGrid` fed live from EventStore, with row-level fresh-item indicators delegated to Epic 9 / FC-NIP. Covers canonical FR-1, FR-3, and FR-10–FR-13; UX-DR1, 2, 3, 5, 6, 7; confirms FC-TBL.

## Requirements

- R1 (parent R1, FR-1): For each valid `[Projection]` type, the Source Generator must emit a projection view, Fluxor feature/actions/reducers, and registration artifacts.
- R2 (parent R3, FR-3): FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.
- R3 (parent R10, FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R4 (parent R11, FR-11): Generated projection pages must provide filtering, empty/loading states, status indicators, expand-in-row details, column prioritization, slow-query notices, and max-items notices.
- R5 (parent R12, FR-12): The Shell must query EventStore over HTTP, subscribe to projection changes over SignalR, and surface reconnect, disconnection, and reconciliation states.
- R6 (parent R13, FR-13): The product must not infer row-level fresh indicators from projection nudges that lack row identity. FC-NIP owns the row identity payload and producer wiring.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-read-only-projection-experience-retrospective.md)
