---
type: "epic"
title: "Shell Foundation & Bootstrap"
status: "done"
id: 1
parent: "initiative-frontcomposer"
covers: ["R7", "R8", "R9", "R24"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Shell Foundation & Bootstrap

## Description

An adopter developer can stand up a FrontComposer admin shell that boots, lays out, and is accessible, localized, and documented from day one — delivering the read-only-MVP enabler (FC-LYT, FC-A11Y, FC-L10N, FC-DOC, the Shell-integration spike, and the bootstrap). Covers canonical FR-7–FR-9 and FR-23; AR1–AR5; ready-gated by canonical accessibility and scoped-lifetime NFRs.

## Outcome

An adopter developer can stand up a FrontComposer admin shell that boots, lays out, and is accessible, localized, and documented from day one — delivering the read-only-MVP enabler (FC-LYT, FC-A11Y, FC-L10N, FC-DOC, the Shell-integration spike, and the bootstrap). Covers canonical FR-7–FR-9 and FR-23; AR1–AR5; ready-gated by canonical accessibility and scoped-lifetime NFRs.

## Requirements

- R1 (parent R7, FR-7): Adopter apps can wire FrontComposer through `AddHexalithFrontComposerQuickstart()`, optional `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`.
- R2 (parent R8, FR-8): The FrontComposer Shell must render a complete Blazor application frame with Fluent layout, skip links, providers, header, navigation, content, footer, and keyboard shortcuts.
- R3 (parent R9, FR-9): The Shell must provide FC-LYT layout modes, shell-owned localized strings, and persisted theme/density preferences.
- R4 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-shell-foundation-bootstrap-retrospective.md)
