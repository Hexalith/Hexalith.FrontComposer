---
type: "epic"
title: "Aspire-grade Visual Refresh *(post-MVP chrome parity)*"
status: "done"
id: 8
parent: "initiative-frontcomposer"
covers: ["R9", "R10", "R11"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Aspire-grade Visual Refresh *(post-MVP chrome parity)*

## Description

> **Source of record:** `../../sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh/sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh.md` (Correct Course,
> 2026-06-25). Raises shell chrome to .NET Aspire Dashboard polish using **Fluent v5 components + Fluent 2
> tokens only** (Aspire's v4/FAST tokens are §4.1-banned, so every pattern is translated). **Framework-only;**
> Tenants.UI page-body adoption is a separate **Host-A** Tenants correct-course. Suggested order:
> 8.1 → 8.2 → 8.3 → 8.4 → 8.5 → 8.6 → 8.7. Each story keeps both light AND dark themes verified and the
> `FluentConformanceTests` Governance lane green (no legacy v4/FAST tokens).

## Outcome

> **Source of record:** `../../sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh/sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh.md` (Correct Course,
> 2026-06-25). Raises shell chrome to .NET Aspire Dashboard polish using **Fluent v5 components + Fluent 2
> tokens only** (Aspire's v4/FAST tokens are §4.1-banned, so every pattern is translated). **Framework-only;**
> Tenants.UI page-body adoption is a separate **Host-A** Tenants correct-course. Suggested order:
> 8.1 → 8.2 → 8.3 → 8.4 → 8.5 → 8.6 → 8.7. Each story keeps both light AND dark themes verified and the
> `FluentConformanceTests` Governance lane green (no legacy v4/FAST tokens).

## Requirements

- R1 (parent R9, FR-9): The Shell must provide FC-LYT layout modes, shell-owned localized strings, and persisted theme/density preferences.
- R2 (parent R10, FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R3 (parent R11, FR-11): Generated projection pages must provide filtering, empty/loading states, status indicators, expand-in-row details, column prioritization, slow-query notices, and max-items notices.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-aspire-grade-visual-refresh-retrospective.md)
