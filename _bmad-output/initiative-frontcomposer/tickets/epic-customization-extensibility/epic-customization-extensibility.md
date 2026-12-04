---
type: "epic"
title: "Customization & Extensibility"
status: "done"
id: 6
parent: "initiative-frontcomposer"
covers: ["R3", "R5"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Customization & Extensibility

## Description

An adopter developer can override the generated UI at three levels from external assemblies, with accessibility-safety diagnostics keeping overrides correct. Covers canonical FR-3 and FR-5 plus the canonical accessibility NFR.

## Outcome

An adopter developer can override the generated UI at three levels from external assemblies, with accessibility-safety diagnostics keeping overrides correct. Covers canonical FR-3 and FR-5 plus the canonical accessibility NFR.

## Requirements

- R1 (parent R3, FR-3): FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.
- R2 (parent R5, FR-5): Adopters can override generated projection UI through Level-2 templates, Level-3 field slots, and Level-4 full-view overrides.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-customization-extensibility-retrospective.md)
