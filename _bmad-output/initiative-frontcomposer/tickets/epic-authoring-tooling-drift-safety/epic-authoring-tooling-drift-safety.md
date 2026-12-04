---
type: "epic"
title: "Authoring Tooling & Drift Safety"
status: "done"
id: 7
parent: "initiative-frontcomposer"
covers: ["R1", "R6", "R21", "R22", "R23", "R24"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Authoring Tooling & Drift Safety

## Description

An adopter developer can inspect generated output, migrate across version edges, test generated components, and catch drift before it ships. Covers canonical FR-6, FR-20–FR-22, and FR-25.

## Outcome

An adopter developer can inspect generated output, migrate across version edges, test generated components, and catch drift before it ships. Covers canonical FR-6, FR-20–FR-22, and FR-25.

## Requirements

- R1 (parent R1, FR-1): For each valid `[Projection]` type, the Source Generator must emit a projection view, Fluxor feature/actions/reducers, and registration artifacts.
- R2 (parent R6, FR-6): FrontComposer must bind producer and consumers through Schema Fingerprints and opt-in drift baselines.
- R3 (parent R21, FR-20): The installed local tool must inspect the selected project’s generated output and diagnostics sidecars. It reports forms, grids, registrations, MCP manifest files, warnings, and errors. Building requires an explicit `--build` choice. Inspection without a build reports the files present on disk, which may predate source changes.
- R4 (parent R22, FR-21): The supported local compiler CLI must plan and apply allowlisted Roslyn migrations across documented executable version edges.
- R5 (parent R23, FR-22): The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.
- R6 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-authoring-tooling-drift-safety-retrospective.md)
