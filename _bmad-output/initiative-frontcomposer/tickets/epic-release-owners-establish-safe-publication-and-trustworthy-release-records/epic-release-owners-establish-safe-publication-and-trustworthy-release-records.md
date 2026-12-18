---
type: "epic"
title: "Release Owners Establish Safe Publication and Trustworthy Release Records"
status: "in-progress"
id: 17
parent: "initiative-frontcomposer"
covers: ["R8", "R10", "R11", "R12", "R15", "R25"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Release Owners Establish Safe Publication and Trustworthy Release Records

## Description

Release owners can authorize and verify exact package bytes through a privilege-separated pipeline, maintain truthful append-only attempt records, preserve incidents, and support an independent evidence-backed Product readiness decision.

## Outcome

Release owners can authorize and verify exact package bytes through a privilege-separated pipeline, maintain truthful append-only attempt records, preserve incidents, and support an independent evidence-backed Product readiness decision.

## Requirements

- R1 (parent R8, FR-8): The FrontComposer Shell must render a complete Blazor application frame with Fluent layout, skip links, providers, header, navigation, content, footer, and keyboard shortcuts.
- R2 (parent R10, FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R3 (parent R11, FR-11): Generated projection pages must provide filtering, empty/loading states, status indicators, expand-in-row details, column prioritization, slow-query notices, and max-items notices.
- R4 (parent R12, FR-12): The Shell must query EventStore over HTTP, subscribe to projection changes over SignalR, and surface reconnect, disconnection, and reconciliation states.
- R5 (parent R15, FR-15): The Shell must surface Submitting, Acknowledged, Syncing, Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning, non-terminal Degraded, and terminal DegradedExhausted states.
- R6 (parent R25, FR-24): FrontComposer must publish only the expected NuGet package set (§11), using exact candidate bytes that were inventory-validated, consumer-validated, checksummed, manifest-bound, and classified as publishable before any NuGet or GitHub Release side effect.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)

## Notes

- Decision: 2026-12-14 Settled entries 17.6 (`[I · GOV-E]`) and 17.13 (`[A · REL-LEDGER-1]`) as `done` as delivered on 2026-12-07 (`1280d7780`, `0f4130377`) without rewriting their built plan files; commits `d48a3c8aa` and `7e33b1bc0` intentionally removed `tests/eng/test_release_handoff_v3.py`, `tests/eng/test_release_attempt_ledger.py`, and `.github/workflows/quality.yml` as part of `Hexalith.CiCd` adoption while `eng/release_handoff_v3.py`, `eng/release_attempt_ledger.py`, and the `owner-decisions.md` `REL-LEDGER-1` receipt remain intact.

- Decision: 2026-12-18 Keep OI-16 open and Story 17.16 pending. The [native UX/QA receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) covers source `850f1419421b5519682ff8b71908c22297c27cf8` with Builds `53b8ac80c4758a8df5f472be36ec87771a4a5cef`. Its NVDA Speaking logs came from an agent-operated Windows run. AM-17, AM-24 and AM-32 met their scoped counts. The [successful main CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50125851840) and [December 16 scoped acceptances](../../review-oi-16-ux-qa-2026-12-17.md) retain their original attribution.
- Decision: 2026-12-18 Add five follow-ups in [build order](tickets/tickets.toml). Start with 17.19 because Enter can activate an offscreen command. The focus-loss (17.20) and fresh-row (17.22) fixes can proceed independently. Whole-target geometry (17.21) uses 17.20’s surviving focus path. Investigate speech (17.23) against the original observations and the corrected palette, recovery and reveal paths. Review the integrated fixes, then run fresh native verification (17.24). Product with UX, Framework and QA decides OI-16 (17.25). A failed check returns to correction, review and a fresh candidate run. Final product readiness retains every existing prerequisite.
