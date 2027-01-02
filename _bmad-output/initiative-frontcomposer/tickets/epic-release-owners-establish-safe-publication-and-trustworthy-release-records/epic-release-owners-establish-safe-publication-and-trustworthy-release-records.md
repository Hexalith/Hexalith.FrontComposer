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

### 2 January 2027 replan for Builds v6.28.0 and EventStore 8.2.2 activation

- Decision: 2027-01-02 Keep [17.32 integrated review](tickets/story-review-the-integrated-accessibility-corrections.md#2-january-2027-replan-for-builds-v6280-and-eventstore-822-activation) blocked. Main advanced past the Dec 27–28 candidate (`97f09a0f2` / Builds v6.25.0, which received a Dec 31 independent F7 HOLD for an R3 test-overlap gap) to `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` with Builds `v6.28.0` (`50bc1e26ce3771775bb7be1ad49bb38692de382a`), including isolated AppHost readiness (`23950718b`), the R3 `CommandTargetGeneratedFormTests` overlap fix (`31feb1270`), Debug source-selection targets and 61-case AppHost tests (`c0d3d6057`), the GOV-1 spec fold (`fea5f123b`/`2669dfc9b`, moving `owner-decisions.md` to the initiative root without invalidating Epic 17 stories or companions), visual baseline copyright-year pinning and replay pump stabilization (`7c6fbd7f4`), browser workflow/helper and legacy `EndToEnd` Playwright `1.64.1` lockfile updates (`beaa21079`), and the activated EventStore `8.2.2` dependency seal (`0cdbfcc27` → `0d8a7a6fd`). The [2 January activation check](tickets/story-review-the-integrated-accessibility-corrections-result.md#2-january-2027-eventstore-822-activation-and-builds-v6280-replan) passed F13 replay from `0cdbfcc27` to `0d8a7a6fd` and matched green [Push CI 53299252235, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/53299252235/attempts/1) (6 jobs passed, 1 conditional skip; Firefox and WebKit each had 1 recovered retry under `--workers 4`, and seal CI `53297932384` failed WebKit on `0cdbfcc27`).
- Framework and QA can run the [refreshed verification prompt](tickets/story-review-the-integrated-accessibility-corrections.md#verification-prompt) on `0d8a7a6fd` + Builds `v6.28.0` now, challenging the R3 fix, `7c6fbd7f4` visual/replay changes, `beaa21079` workflow/helper changes (`--workers 4`, accessibility helper caching/batching, +19 Chromium-only MCP skips, `EndToEnd` Playwright `1.64.1`), and the `0cdbfcc27`/`0d8a7a6fd` hosted retries. Require fresh dated written F8 coverage from the dependency owner naming **both** lockfiles (`tests/e2e/package-lock.json` and the updated `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/package-lock.json`) on this exact pair, an exact-head hosted PR, and a favorable hosted independent F7 PR review (covering R3, `7c6fbd7f4`/`beaa21079`, and F34, F35, F39 and 17.27 timing; the Dec 31 local AI-reviewer exception applied only to `97f09a0f2`).
- Decision: 2027-01-02 Marked standalone [backlog/1](../../../backlog/bug-shell-guard-fails-lifecycle-allocation-under-parallel-listeners.md) `done` (`6ce7c6bc6` merged in `2f3e33125`, intact at `0d8a7a6fd` with a clean receipt). Keep `F27`, `F36`, `F38` and `F47` (`--max-parallel-test-modules 2`) open as individually non-blocking follow-ups under the Dec 27 owner decisions. Keep [17.33 native verification](tickets/story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md) held in the backlog until all blockers clear and separate authorization follows. Keep `OI-16` open, `17.25` awaiting a fresh passing native receipt, `17.16` pending Product readiness, and `16.3`/G-3 and GOV-1 owner gates separate. Preserve all historical receipts and prior owner decisions. No scope or ordering change, rollback, drop or self-approved gate.

### 27 December 2026 replan after EventStore 8.1.0 activation

- Decision: 2026-12-27 Keep [17.32 integrated review](tickets/story-review-the-integrated-accessibility-corrections.md#27-december-2026-replan-for-the-eventstore-810-activation) blocked. The [activation comparison](tickets/story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-eventstore-810-activation) passed F13 from `f060cf087` to `97f09a0f2`. [Push CI 52142735365, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365/attempts/1) passed with Builds v6.25.0. That catalog still selects EventStore 8.0.0. This supersedes the earlier activation request only.
- Framework and QA can [verify this pair](tickets/story-review-the-integrated-accessibility-corrections.md#verification-prompt) now. Require written F8 coverage from the dependency owner and a favorable independent hosted F7 review on this same pair, including F34, F35, F39 and 17.27 timing. Keep [17.33 native verification](tickets/story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md) blocked in the backlog until all prerequisites pass and separate authorization follows. Preserve the owner decisions below. OI-16 stays open, 17.25 awaits a fresh passing native receipt and 17.16 remains pending. No scope or ordering change, rollback, drop or release approval.

### 27 December 2026 replan for Builds v6.25.0

- Decision: 2026-12-27 Keep [17.32 integrated review](tickets/story-review-the-integrated-accessibility-corrections.md#27-december-2026-replan-for-builds-v6250) blocked. [Main at `c5452b1d3`](tickets/story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-main-and-builds-v6250) includes the Shell timeout and WebKit focus changes. [CI attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52123212819/attempts/1) passed. The push still fails F13 under the prior dependency policy. Require the governed activation, fresh verification, F8 owner coverage, green matching CI and favorable hosted F7 review on one unchanged pair. Preserve the decisions and evidence below. No scope, dependency order or review status changes.
- Keep [17.33 native verification](tickets/story-recheck-the-reviewed-candidate-with-native-nvda-and-firefox.md) in the backlog until all prerequisites pass and separate authorization is given. OI-16 stays open. [17.25 Product acceptance](tickets/story-decide-oi-16-accessibility-acceptance.md) awaits a passing native receipt and 17.16 final readiness remains pending. No release authorization.

### 27 December 2026 owner decisions

**[Hosted CI 52080233100, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/job/161034986592) failed.** Shell and QA own the Stage 3 timeout (6,797.71 s). All 9,480 local Release tests passed on rerun. Framework and QA must examine the [WebKit focus retry](tickets/story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-results-on-the-replacement) in 17.29. Require green CI on the verified pair before F7 can clear the hold. The independent reviewer must disposition F34, F35, F39 and the 17.27 timing comparison. Keep 17.33 in the backlog pending separate authorization.

[17.32 owner record](tickets/story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-owner-decisions) · Jérôme Piquot acknowledged F8 for both revisions, referred F34, F35, F39 and the 17.27 timing comparison for independent disposition, and retained F27, F36, F38 and F47 as open follow-ups. [F25](tickets/story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) passed on the replacement and both issues closed. See [replacement verification and F7](tickets/story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-replacement-verification) for the current gates on `2f3e33125`. Keep 17.32 blocked and 17.33 held.

### 26 December 2026 board reconciliation

- Decision: 2026-12-26 Keep [17.32 integrated review](tickets/story-review-the-integrated-accessibility-corrections.md#26-december-2026-replan) blocked. The [verified candidate](tickets/story-review-the-integrated-accessibility-corrections-result.md#26-december-2026-verification) cleared the December 24 local failures and passed hosted push CI. Route [F25 published help](tickets/story-review-the-integrated-accessibility-corrections.md#f25--documentation-owner-and-qa) and [owner responses](tickets/story-review-the-integrated-accessibility-corrections.md#owner-acknowledgements-and-dispositions) in parallel, then require [F7 independent hosted review](tickets/story-review-the-integrated-accessibility-corrections.md#f7--release-owner-qa-and-independent-pr-reviewer) on the same pair. This replaces the December 24 pickup order. No scope change, rollback, drop or closure.

**Twelve stories remain in review.** Eleven plans record `built` and 17.27 records `in-review`. Both count as review on the board. The six corrections meet the ordering prerequisites for 17.32. None confers acceptance.

| Stories | Review scope |
| --- | --- |
| 17.19–17.23 | Preserve palette selection, recovery focus, Metadata geometry, fresh-row and speech checks as regressions. |
| 17.24 native baseline | [Acceptance withheld](../../review-oi-16-story-17-24.md) for deadline speech, clipped initial selection and missing no-match feedback. Keep the original result. |
| 17.26 deadline and 17.27 palette | The [timer handoff](tickets/story-verify-terminal-command-feedback-in-flight-result.md#development-handoffs) confirms both callback orders. Palette input timing awaits Framework and QA. Native audibility and visibility remain unverified. |
| 17.28 filtering and 17.29 commands | [Grid recovery](tickets/story-announce-no-matches-and-hidden-details-after-filtering.md#notes) and [in-flight checks](tickets/story-verify-terminal-command-feedback-in-flight.md#notes) passed. Keep the residual grid cases with the reviewer. |
| 17.30 navigation and 17.31 recovery | Review the adopter veto and live transport gaps. [Metadata navigation passed](tickets/story-verify-projection-recovery-and-diagnostic-help.md#notes). Published help still fails. |

**Hold 17.33 native verification.** Keep it in the backlog behind 17.32 until separately authorized. [17.25 Product acceptance](tickets/story-decide-oi-16-accessibility-acceptance.md) stays in the backlog behind a fresh passing 17.33 receipt. Product decides OI-16 with UX, Framework and QA. Keep OI-16 open and 17.16 final readiness pending.

### Parallel approval handoffs

Route these decisions separately under the [readiness gates](../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) and [publication owner register](../../owner-decisions.md). They do not change the prerequisites for native verification or authorize publication.

| Decision | Owner and required return |
| --- | --- |
| [16.3 runtime migration](../epic-maintainers-verify-and-approve-exact-runtime-compatibility/epic-maintainers-verify-and-approve-exact-runtime-compatibility.md#notes) | EventStore and FrontComposer maintainers and Release Owner retain the separate G-3 evidence and decision process. |
| 17.3 and 17.7 split publication | Builds and Release owners must jointly accept the immutable Actions revision and lineage under [EXT-BUILDS-1](../../owner-decisions.md#od-3-builds-implementation-base-nomination). The Builds pin verified for push CI leaves this decision open. |
| 17.11 publication boundary and 17.12 governance sources | Product Owner, Release Owner and Architect record the dated accept or reject decision on the boundary, halt and incident posture. Product Owner and Release Owner separately reproduce and accept or reject the [nine source digests](tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation). |
| 17.8 incident preservation and 17.10 conformance | Release and Security independently verify preservation beyond the [closed 17.2 runbook](tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#product-owner-closure-receipt--2026-12-06). Architect, Release and Security review one unchanged candidate after 17.3–5 and 17.7–9 clear. |
| 17.14 ledger and 17.15 sample host | Release Owner returns protection and incident evidence, ledger rows based on downloaded bytes and sign-off under the [accepted model](../../owner-decisions.md#rel-ledger-1-release-ledger-state-model-acceptance). Separately accept, revise or reject the A3 container boundary. |
| 17.16 final readiness | Product Owner verifies the exact document digests and evidence for Epics 12–16. Stories 17.17 and 17.18 are done. The board still waits on 17.25. |

### Earlier decisions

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
