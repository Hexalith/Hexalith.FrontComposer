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

- Decision: 2026-12-24 Keep [17.32 integrated review](tickets/story-review-the-integrated-accessibility-corrections.md#24-december-2026-replan) blocked. The [December 24 recheck](tickets/story-review-the-integrated-accessibility-corrections-result.md#24-december-2026-recheck) found a stale row after an empty result, command focus failures, Metadata timeouts and an incomplete browser matrix. The successor `9f1432abf` needs its own verification. Retain the current requirements and dependencies. No story is dropped or rolled back.
- Decision: 2026-12-24 Use the [development prompts](tickets/story-review-the-integrated-accessibility-corrections.md#ready-to-run-prompts) in order. Fix 17.28 grid reconciliation first because the announcement contradicts the displayed data. Use that specimen for 17.29 terminal focus, then verify 17.31 Metadata after the command and navigation checks. Request publication, dependency governance and tool fixes from their owners in parallel. Require repeat verification and independent review on one unchanged pair before any separately authorized 17.33 Windows run. Keep OI-16 open, 17.25 Product acceptance pending and 17.16 final readiness pending.

- Decision: 2026-12-14 Settled entries 17.6 (`[I · GOV-E]`) and 17.13 (`[A · REL-LEDGER-1]`) as `done` as delivered on 2026-12-07 (`1280d7780`, `0f4130377`) without rewriting their built plan files; commits `d48a3c8aa` and `7e33b1bc0` intentionally removed `tests/eng/test_release_handoff_v3.py`, `tests/eng/test_release_attempt_ledger.py`, and `.github/workflows/quality.yml` as part of `Hexalith.CiCd` adoption while `eng/release_handoff_v3.py`, `eng/release_attempt_ledger.py`, and the `owner-decisions.md` `REL-LEDGER-1` receipt remain intact.

- Decision: 2026-12-18 Keep OI-16 open and Story 17.16 pending. The [native UX/QA receipt](https://github.com/Hexalith/Hexalith.FrontComposer/pull/137#issuecomment-7839095363) covers source `850f1419421b5519682ff8b71908c22297c27cf8` with Builds `53b8ac80c4758a8df5f472be36ec87771a4a5cef`. Its NVDA Speaking logs came from an agent-operated Windows run. AM-17, AM-24 and AM-32 met their scoped counts. The [successful main CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/50125851840) and [December 16 scoped acceptances](../../review-oi-16-ux-qa-2026-12-17.md) retain their original attribution.
- Decision: 2026-12-18 Add five follow-ups in [build order](tickets/tickets.toml). Start with 17.19 because Enter can activate an offscreen command. The focus-loss (17.20) and fresh-row (17.22) fixes can proceed independently. Whole-target geometry (17.21) uses 17.20’s surviving focus path. Investigate speech (17.23) against the original observations and the corrected palette, recovery and reveal paths. Review the integrated fixes, then run fresh native verification (17.24). Product with UX, Framework and QA decides OI-16 (17.25). A failed check returns to correction, review and a fresh candidate run. Final product readiness retains every existing prerequisite.

- Decision: 2026-12-18 Product Owner replan approved for pickup. The [17.24 native report](../../review-oi-16-story-17-24.md) withheld acceptance on source `2d2a135cfc749ae7ca920707bdab8073b2c98dcd` with Builds `3702ce2dfe9a505339def782e7c5871205cea3b4`. Its local evidence has no matching hosted review or CI. Preserve the report, manifest, [deferred work](../../deferred-work.md), prior scoped receipts and all built plans. Stories 17.19–17.24 stay in review. No rollback, drop, requirement change or transfer of acceptance.
- Decision: 2026-12-18 Start with the unconfirmed command because the operator can miss its terminal instruction. Follow the priorities below. After 17.28, command and navigation checks can proceed independently. Keep 17.29 changes to form and lifecycle cases separate from 17.30 navigation cases. Run 17.31 against both changes. Review precedes fresh native verification. Keep OI-16 open, [17.25 Product acceptance](tickets/story-decide-oi-16-accessibility-acceptance.md) pending and 17.16 final readiness pending.

| Priority | Story | Prerequisite | Scope and handoff |
| --- | --- | --- | --- |
| 1 | [17.26 Deadline speech](tickets/story-deliver-the-complete-deadline-instruction-once.md) | 17.24 | Only 2/16 complete AM-24 records. Establish shared observer controls for transient, inserted and in-place updates. |
| 2 | [17.27 Initial palette selection](tickets/story-show-the-full-initial-palette-selection-at-400-percent.md) | 17.26 | 12/12 clipped entries at 400%. Check opening races, first Escape and completed AM-28 searches using those observers. |
| 3 | [17.28 Filter results](tickets/story-announce-no-matches-and-hidden-details-after-filtering.md) | 17.27 | AM-27 absent at both sizes. Apply the settled-search checks to filters and reconcile AM-22 with UX. |
| 4 | [17.29 Command outcomes](tickets/story-verify-terminal-command-feedback-in-flight.md) | 17.26, 17.28 | Use the revised specimen to verify five in-flight outcomes, late Start over removal and whole-form validation through keyboard dismissal. |
| 5 | [17.30 Navigation and repeated context](tickets/story-restore-keyboard-access-and-explain-repeated-navigation-spee.md) | 17.28 | Check header stops, drawer routes, Settings and tab speech on corrected palette and grid paths. |
| 6 | [17.31 Projection recovery and help](tickets/story-verify-projection-recovery-and-diagnostic-help.md) | 17.29, 17.30 | Use the updated specimen and focus checks for Retry, AM-03/04, fallback, virtualization and the published HFC1002 page. |
| 7 | [17.32 Integrated code review](tickets/story-review-the-integrated-accessibility-corrections.md) | 17.26–17.31 | Review all six stories on one immutable candidate with matching hosted CI and a disposition for the outstanding npm audit report. |
| 8 | [17.33 Fresh native verification](tickets/story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md) | 17.32 | Independently replay on Windows, reconcile AE-01–09 and AM-01–32 and issue a new receipt. |

Framework owns reproduced product defects. Add a failing regression before each correction, preserve the successful 17.19–23 paths and seek code review of the product and test changes. QA records expected and actual results separately for application writes, accessibility events, NVDA queued speech and any human listening. UX and QA document each Medium finding, attribution, impact, owner and disposition. Escalate lost actionable feedback. A fixed-state mount alone leaves in-flight delivery unverified.

Review status only indicates that work is available for inspection. A failed or incomplete check returns to its owner for correction, renewed review and fresh verification on the replacement. Record commands, counts, full revisions, links and evidence digests. Keep raw logs and images outside the repository. No code review, native receipt or story status grants Product approval or publication authority.
