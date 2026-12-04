---
type: "epic"
title: "Tooling Governance Follow-Through"
status: "done"
id: 10
parent: "initiative-frontcomposer"
covers: ["R21", "R22", "R23", "R24", "R28"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Tooling Governance Follow-Through

## Description

> **Source of record:** `../../sprint-change-proposal-2026-07-01-epic-7-retro-follow-through/sprint-change-proposal-2026-07-01-epic-7-retro-follow-through.md` (Correct
> Course, 2026-07-01). This epic carries forward Epic 7 retrospective actions without reopening
> completed Stories 7.1-7.5.

## Outcome

> **Source of record:** `../../sprint-change-proposal-2026-07-01-epic-7-retro-follow-through/sprint-change-proposal-2026-07-01-epic-7-retro-follow-through.md` (Correct
> Course, 2026-07-01). This epic carries forward Epic 7 retrospective actions without reopening
> completed Stories 7.1-7.5.

## Requirements

- R1 (parent R21, FR-20): The installed local tool must inspect the selected project’s generated output and diagnostics sidecars. It reports forms, grids, registrations, MCP manifest files, warnings, and errors. Building requires an explicit `--build` choice. Inspection without a build reports the files present on disk, which may predate source changes.
- R2 (parent R22, FR-21): The supported local compiler CLI must plan and apply allowlisted Roslyn migrations across documented executable version edges.
- R3 (parent R23, FR-22): The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.
- R4 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.
- R5 (parent R28, FR-27): This stable ID is a completed Epic 10 traceability record and creates no implementation work. Its enduring outcomes are enforced by FR-20–FR-23, NFR-6, NFR-10, and D-15.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-tooling-governance-follow-through-retrospective.md)
