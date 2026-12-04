---
type: "epic"
title: "Safe & Concurrent Command Execution"
status: "done"
id: 4
parent: "initiative-frontcomposer"
covers: ["R3", "R14", "R16"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Safe & Concurrent Command Execution

## Description

An operator can run destructive and rapid command sequences safely — confirmation, abandonment guard, one-at-a-time execution, policy-gated authorization, and degraded/retry handling. Covers canonical FR-16; AR7 (FC-CNC), AR8 (retry/degraded).

## Outcome

An operator can run destructive and rapid command sequences safely — confirmation, abandonment guard, one-at-a-time execution, policy-gated authorization, and degraded/retry handling. Covers canonical FR-16; AR7 (FC-CNC), AR8 (retry/degraded).

## Requirements

- R1 (parent R3, FR-3): FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.
- R2 (parent R14, FR-14): Generated command forms must validate input, parse supported field types, dispatch commands, and preserve form state on retryable pre-accept failures (transport timeout, connection reset, HTTP 5xx before acknowledgement).
- R3 (parent R16, FR-16): Command execution must respect authorization, destructive confirmation, form-abandonment guard, and FC-CNC one-at-a-time execution.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-safe-concurrent-command-execution-retrospective.md)
