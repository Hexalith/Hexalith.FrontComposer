---
type: "epic"
title: "Maintainers Evolve FrontComposer Without Contract Drift"
status: "done"
id: 15
parent: "initiative-frontcomposer"
covers: ["R5", "R6", "R21", "R22", "R23", "R24", "R26", "R28", "R29", "R30", "R36", "R37"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Maintainers Evolve FrontComposer Without Contract Drift

## Description

Framework maintainers can customize, inspect, migrate, document, test, and upgrade FrontComposer while preserving public contracts and exact runtime identity.

## Outcome

Framework maintainers can customize, inspect, migrate, document, test, and upgrade FrontComposer while preserving public contracts and exact runtime identity.

## Requirements

- R1 (parent R5, FR-5): Adopters can override generated projection UI through Level-2 templates, Level-3 field slots, and Level-4 full-view overrides.
- R2 (parent R6, FR-6): FrontComposer must bind producer and consumers through Schema Fingerprints and opt-in drift baselines.
- R3 (parent R21, FR-20): The installed local tool must inspect the selected project’s generated output and diagnostics sidecars. It reports forms, grids, registrations, MCP manifest files, warnings, and errors. Building requires an explicit `--build` choice. Inspection without a build reports the files present on disk, which may predate source changes.
- R4 (parent R22, FR-21): The supported local compiler CLI must plan and apply allowlisted Roslyn migrations across documented executable version edges.
- R5 (parent R23, FR-22): The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.
- R6 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.
- R7 (parent R26, FR-25): Public API baselines, schema contracts, CLI JSON schemas, generated-output paths, HFC diagnostics, and analyzer policy must evolve intentionally.
- R8 (parent R28, FR-27): This stable ID is a completed Epic 10 traceability record and creates no implementation work. Its enduring outcomes are enforced by FR-20–FR-23, NFR-6, NFR-10, and D-15.
- R9 (parent R29, FR-28): This stable ID is a closed Epic 11 traceability record and creates no implementation work. Its enduring route and Contracts-boundary invariants are enforced by FR-2, FR-10, NFR-2, D-3, and D-5.
- R10 (parent R30, FR-29): Each defect class named by the 2026-07-04 architecture quality review must have an operator-visible or adopter-visible outcome, a fail-closed rule, and a verification artifact. Rows are the requirement; story IDs are references.
- R11 (parent R36, FR-29.5): Preserve generated-code hygiene.
- R12 (parent R37, FR-29.6): Preserve Contracts boundaries and enforcement.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md)
