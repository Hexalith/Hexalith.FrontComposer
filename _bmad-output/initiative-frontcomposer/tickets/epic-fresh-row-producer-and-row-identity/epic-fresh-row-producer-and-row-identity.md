---
type: "epic"
title: "Fresh-Row Producer and Row Identity *(post-MVP follow-up)*"
status: "done"
id: 9
parent: "initiative-frontcomposer"
covers: ["R13", "R27"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Fresh-Row Producer and Row Identity *(post-MVP follow-up)*

## Description

**Delivery status:** done. Stories 9.1–9.8, E9-AI-1 through E9-AI-6, and the retrospective are
completed delivery history. The live Story 9.8 proof passed 2026-08-27. G-5/E9-APP-1 remains an
open Product approval task and does not reopen this epic.

**Dated Product disposition (2026-10-20):** the [Story 13.8 decision receipt](../epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt) records acceptance by Administrator (git-author identity Jérôme Piquot) of historical candidate `7a5737630611b4d54b0180a3fa4c9c4ccd23a28c` and the Story 9.8 record at `4e9b2423c228d0f940884389ecf0bd90f0d4264b`. G-5/E9-APP-1/OI-1 are now closed. The preceding open-approval sentence is retained as historical delivery context; completed Epic 9 history and all excluded coverage, DW-679, the three fallback residuals and unrelated approvals remain unchanged. The accepted lifecycle-log limitation is tracked in DW-1984.

> **Source of record:** `../../sprint-change-proposal-2026-07-01/sprint-change-proposal-2026-07-01.md` (Correct Course, 2026-07-01). This epic
> resolves the accepted-deferred Story 2.6 AC1(b) gap by giving the row-level new-item producer a current
> backlog home. It does not reopen completed Epics 2 or 3, and it must not fabricate row identity from the
> current projection nudge seam.
> Story 9.1 is done as of 2026-07-05: the approved source is FrontComposer-owned pending-command row
> metadata populated from generated grid/command runtime context. Story 9.2 is also done as a historical
> delivery record, but the 2026-08-11 retrospective rejected its evidence as proof of composed behavior.
> Stories 9.3-9.8 own remediation, and Story 9.8 is the release regression gate. Approved remediation:
> `../../sprint-change-proposal-2026-08-12/sprint-change-proposal-2026-08-12.md` (Correct Course, 2026-08-12).

## Outcome

**Delivery status:** done. Stories 9.1–9.8, E9-AI-1 through E9-AI-6, and the retrospective are
completed delivery history. The live Story 9.8 proof passed 2026-08-27. G-5/E9-APP-1 remains an
open Product approval task and does not reopen this epic.

## Requirements

- R1 (parent R13, FR-13): The product must not infer row-level fresh indicators from projection nudges that lack row identity. FC-NIP owns the row identity payload and producer wiring.
- R2 (parent R27, FR-26): FrontComposer composes row-level fresh-item producer and consumer only through the approved and successor-amended FC-NIP contract.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-fresh-row-producer-and-row-identity-retrospective.md)
