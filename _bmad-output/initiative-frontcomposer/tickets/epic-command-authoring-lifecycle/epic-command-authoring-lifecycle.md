---
type: "epic"
title: "Command Authoring & Lifecycle"
status: "done"
id: 3
parent: "initiative-frontcomposer"
covers: ["R2", "R4", "R14", "R15"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Command Authoring & Lifecycle

## Description

An operator can submit a command from a generated form and watch it through its full lifecycle, with form shape driven by the density rule and confirmation bound to the EventStore status endpoint. Covers canonical FR-2, FR-4, FR-14, and FR-15; AR6 (FC-CMD), AR8 (budgets), AR9 (status contract).

## Outcome

An operator can submit a command from a generated form and watch it through its full lifecycle, with form shape driven by the density rule and confirmation bound to the EventStore status endpoint. Covers canonical FR-2, FR-4, FR-14, and FR-15; AR6 (FC-CMD), AR8 (budgets), AR9 (status contract).

## Requirements

- R1 (parent R2, FR-2): For each valid `[Command]` type, the Source Generator must emit command form, lifecycle, renderer, registration, subscriber, bridge, and optional full-page route artifacts.
- R2 (parent R4, FR-4): Command form density is determined by non-derivable property count: `Inline` for 0-1, `CompactInline` for 2-4, and `FullPage` for 5 or more.
- R3 (parent R14, FR-14): Generated command forms must validate input, parse supported field types, dispatch commands, and preserve form state on retryable pre-accept failures (transport timeout, connection reset, HTTP 5xx before acknowledgement).
- R4 (parent R15, FR-15): The Shell must surface Submitting, Acknowledged, Syncing, Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning, non-terminal Degraded, and terminal DegradedExhausted states.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-command-authoring-lifecycle-retrospective.md)
